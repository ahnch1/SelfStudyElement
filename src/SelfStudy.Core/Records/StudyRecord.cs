using SelfStudy.Core.Arithmetic;
using SelfStudy.Core.Vocab;

namespace SelfStudy.Core.Records;

/// <summary>문제 하나의 풀이 기록 (문제, 입력값, 정답 여부, 힌트 사용 여부)</summary>
public sealed record ProblemLog(string Problem, int Answer, List<int> Inputs, bool FirstTry, bool Solved, bool HintUsed)
{
    public static ProblemLog From(ProblemRecord r) =>
        new(r.Problem.Text, r.Problem.Answer, [.. r.Inputs], r.FirstTry, r.Solved, r.HintUsed);
}

/// <summary>수학 연습 한 판의 기록</summary>
public sealed record MathSessionLog(DateTime When, string Options, int Total, int FirstTry, int Hints, List<ProblemLog> Problems)
{
    public static MathSessionLog From(MathSession s, DateTime when) =>
        new(when, s.Options.Describe(), s.Count, s.FirstTryCount, s.HintCount, s.Records.Select(ProblemLog.From).ToList());
}

/// <summary>단어 퀴즈 한 판의 기록</summary>
public sealed record QuizLog(DateTime When, int Total, int FirstTry);

/// <summary>학습 기록 전체 (exe 옆 records\study.json)</summary>
public sealed class StudyRecord
{
    /// <summary>오래된 기록부터 지워 이 개수만 남김</summary>
    public const int MaxLogs = 300;

    /// <summary>오늘의 학습은 이 개수까지 남김</summary>
    public const int MaxTasks = 1000;

    public Dictionary<string, WordMark> WordMarks { get; set; } = [];
    public List<MathSessionLog> MathLogs { get; set; } = [];
    public List<QuizLog> QuizLogs { get; set; } = [];
    public MathOptions? LastMathOptions { get; set; }

    /// <summary>배경 음악 끔 (설정 › 배경 음악)</summary>
    public bool MusicOff { get; set; }

    /// <summary>한자 공부에서 마지막으로 본 급수 코드 (예: 80 = 8급)</summary>
    public int? LastHanjaLevel { get; set; }

    /// <summary>오늘의 학습 (날짜별로 골라 봄)</summary>
    public List<StudyTask> Tasks { get; set; } = [];

    /// <summary>수학 오답 노트 (지우지 않고 쌓음)</summary>
    public List<WrongNoteItem> WrongNotes { get; set; } = [];

    public WordMark MarkOf(string word) => WordMarks.GetValueOrDefault(word);

    public void SetMark(string word, WordMark mark)
    {
        if (mark == WordMark.None) WordMarks.Remove(word);
        else WordMarks[word] = mark;
    }

    public void Add(MathSessionLog log) => AddCapped(MathLogs, log, MaxLogs);

    public void Add(QuizLog log) => AddCapped(QuizLogs, log, MaxLogs);

    public StudyTask StartTask(StudyKind kind, MathOptions options, IReadOnlyList<MathProblem> problems, DateTime when)
    {
        var task = StudyTask.Start(kind, options, problems, when);
        AddCapped(Tasks, task, MaxTasks);
        return task;
    }

    /// <summary>그날 시작한 학습 (시작한 순서)</summary>
    public IReadOnlyList<StudyTask> TasksOn(DateTime day) => Tasks.Where(t => t.Started.Date == day.Date).OrderBy(t => t.Started).ToList();

    /// <summary>그날 한 수학 세트 (수학 연습만, 시작한 순서)</summary>
    public IReadOnlyList<StudyTask> MathSetsOn(DateTime day) => TasksOn(day).Where(t => t.Kind == StudyKind.Math).ToList();

    /// <summary>그날 같은 설정으로 한 수학 세트 중 가장 늦게 시작한 것 (없으면 null)</summary>
    public StudyTask? FindMathSet(MathOptions options, DateTime day) =>
        MathSetsOn(day).LastOrDefault(t => t.IsSameSet(StudyKind.Math, options));

    /// <summary>같은 세트를 새 문제로 다시: 이전 기록을 덮어씀 (오답 노트 · 판 기록 MathLogs 는 그대로 둠)</summary>
    public StudyTask OverwriteTask(StudyTask task, IReadOnlyList<MathProblem> problems, DateTime when)
    {
        if (!Tasks.Contains(task)) throw new ArgumentException("기록에 없는 학습이에요.", nameof(task));
        task.Restart(problems, when);
        return task;
    }

    /// <summary>그날 학습 진행 상황 (완료 · 진행중 개수, 달력용)</summary>
    public (int Done, int InProgress) ProgressOn(DateTime day)
    {
        var tasks = TasksOn(day);
        int done = tasks.Count(t => t.Status == StudyStatus.Done);
        return (done, tasks.Count - done);
    }

    /// <summary>학습한 날 (최근 날부터)</summary>
    public IReadOnlyList<DateTime> StudyDays => Tasks.Select(t => t.Started.Date).Distinct().OrderDescending().ToList();

    /// <summary>
    /// 오늘의 학습 한 판을 기록: 학습에 판 결과를 더하고 (MathLogs 에도 남김),
    /// 계속 틀리는 문제는 오답 노트에, 오답 노트 풀기에서 한 번에 맞힌 문제는 익힘으로 표시
    /// </summary>
    public void RecordRound(StudyTask task, MathSession session, DateTime when)
    {
        Add(task.AddRound(session, when));
        foreach (var r in session.Records)
        {
            string text = r.Problem.Text;
            if (r.FirstTry)
            {
                if (task.Kind == StudyKind.WrongNote && FindNote(text) is { } done) done.Mastered ??= when;
                continue;
            }
            int misses = task.MissCount(text);
            if (task.Kind == StudyKind.WrongNote || misses >= WrongNote.RepeatThreshold)
                NoteWrong(r, misses, when);
        }
    }

    public WrongNoteItem? FindNote(string problemText) => WrongNotes.FirstOrDefault(n => n.Problem.Text == problemText);

    /// <summary>오답 노트에 넣음. 처음이면 이 학습에서 틀린 판 수로, 이미 있으면 한 번 더</summary>
    void NoteWrong(ProblemRecord r, int missesInTask, DateTime when)
    {
        var note = FindNote(r.Problem.Text);
        if (note is null)
        {
            WrongNotes.Add(note = new WrongNoteItem { Problem = r.Problem, FirstMissed = when, Misses = Math.Max(1, missesInTask) });
        }
        else note.Misses++;
        note.LastMissed = when;
        note.LastInputs = [.. r.Inputs];
        note.Mastered = null; // 다시 틀렸으니 아직 익히는 중
    }

    /// <summary>아직 익히지 못한 오답 노트 문제 (많이 틀린 것부터)</summary>
    public IReadOnlyList<WrongNoteItem> OpenNotes => WrongNotes.Where(n => !n.IsMastered).OrderByDescending(n => n.Misses).ToList();


    static void AddCapped<T>(List<T> list, T item, int max)
    {
        list.Add(item);
        if (list.Count > max) list.RemoveRange(0, list.Count - max);
    }


    /// <summary>그날 한 번에 맞힌 수학 문제 수 (시작 화면의 별)</summary>
    public int StarsOn(DateTime day) => MathLogs.Where(l => l.When.Date == day.Date).Sum(l => l.FirstTry);
}
