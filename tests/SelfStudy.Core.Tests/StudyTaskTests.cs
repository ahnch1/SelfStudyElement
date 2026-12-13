using SelfStudy.Core.Arithmetic;
using SelfStudy.Core.Records;

namespace SelfStudy.Core.Tests;

public class StudyTaskTests
{
    static readonly MathProblem P1 = new(3, 4, MathOp.Add);
    static readonly MathProblem P2 = new(9, 2, MathOp.Subtract);
    static readonly MathProblem P3 = new(5, 5, MathOp.Add);
    static readonly DateTime Day = new(2026, 12, 14, 9, 0, 0);

    /// <summary>pending 문제를 차례로 풀어 한 판을 끝냄. wrong 에 든 문제는 한 번 틀린 뒤 맞힘</summary>
    static MathSession Play(StudyTask task, params MathProblem[] wrong)
    {
        var s = new MathSession(MathOptions.Default, task.Pending);
        do
        {
            var p = s.Current.Problem;
            if (wrong.Contains(p)) s.Submit(p.Answer + 1);
            s.Submit(p.Answer);
        } while (s.MoveNext());
        return s;
    }

    [Fact]
    public void RepeatsMissedUntilAllCorrect()
    {
        var data = new StudyRecord();
        var task = data.StartTask(StudyKind.Math, MathOptions.Default, [P1, P2, P3], Day);
        Assert.Equal("수학 연습 3문제 진행중", task.Summary);
        Assert.Null(task.Score);

        data.RecordRound(task, Play(task, P2, P3), Day.AddMinutes(5));
        Assert.Equal(StudyStatus.InProgress, task.Status);
        Assert.Equal([P2, P3], task.Pending);
        Assert.Equal(33, task.Score);
        Assert.Empty(data.WrongNotes); // 한 판만 틀림 → 아직 오답 노트 아님

        data.RecordRound(task, Play(task, P3), Day.AddMinutes(8));
        Assert.Equal([P3], task.Pending);
        var note = Assert.Single(data.WrongNotes); // P3 은 두 판 계속 틀림
        Assert.Equal("5 + 5", note.Problem.Text);
        Assert.Equal(2, note.Misses);
        Assert.Equal([11, 10], note.LastInputs);

        data.RecordRound(task, Play(task), Day.AddMinutes(10));
        Assert.Equal(StudyStatus.Done, task.Status);
        Assert.Equal("수학 연습 3문제 완료 (33점)", task.Summary);
        Assert.Equal("1/3 → 1/2 → 1/1", task.RoundsText);
        Assert.Equal(3, data.MathLogs.Count); // 판마다 기록
        var extra = new MathSession(MathOptions.Default, [P1]);
        Assert.Throws<InvalidOperationException>(() => task.AddRound(extra, Day)); // 끝난 학습엔 더하지 않음
    }

    [Fact]
    public void WrongNotePracticeMastersAndReopens()
    {
        var data = new StudyRecord();
        data.WrongNotes.Add(new WrongNoteItem { Problem = P1, Misses = 2, FirstMissed = Day, LastMissed = Day });
        data.WrongNotes.Add(new WrongNoteItem { Problem = P2, Misses = 3, FirstMissed = Day, LastMissed = Day });
        Assert.Equal([P2, P1], data.OpenNotes.Select(n => n.Problem));

        var task = data.StartTask(StudyKind.WrongNote, MathOptions.Default, [P1, P2], Day);
        data.RecordRound(task, Play(task, P2), Day);
        Assert.True(data.FindNote("3 + 4")!.IsMastered);
        Assert.Equal(4, data.FindNote("9 − 2")!.Misses); // 오답 노트 풀기에서 틀리면 바로 한 번 더
        Assert.Equal([P2], data.OpenNotes.Select(n => n.Problem));

        var again = data.StartTask(StudyKind.Math, MathOptions.Default, [P1], Day);
        data.RecordRound(again, Play(again, P1), Day);
        data.RecordRound(again, Play(again, P1), Day);
        Assert.False(data.FindNote("3 + 4")!.IsMastered); // 다시 계속 틀리면 연습 중으로
    }

    [Fact]
    public void TasksByDayAndRoundTrip()
    {
        string dir = Path.Combine(Path.GetTempPath(), "selfstudy-test-" + Guid.NewGuid().ToString("N"));
        string path = Path.Combine(dir, RecordStore.FileName);
        try
        {
            var store = new RecordStore(path);
            var task = store.Data.StartTask(StudyKind.Math, MathOptions.Default, [P1, P2], Day);
            store.Data.RecordRound(task, Play(task, P2), Day);
            store.Data.RecordRound(task, Play(task, P2), Day);
            store.Data.StartTask(StudyKind.Math, MathOptions.Default, [P3], Day.AddDays(-1));
            store.Save();

            var data = new RecordStore(path).Data;
            var today = Assert.Single(data.TasksOn(Day));
            Assert.Equal(task.Id, today.Id);
            Assert.Equal([P2], today.Pending);
            Assert.Equal(2, today.Rounds.Count);
            Assert.Equal(StudyStatus.InProgress, today.Status);
            Assert.Equal([Day.Date, Day.Date.AddDays(-1)], data.StudyDays);
            Assert.Equal((0, 1), data.ProgressOn(Day));
            Assert.Equal((0, 0), data.ProgressOn(Day.AddDays(1)));
            Assert.Equal("9 − 2", Assert.Single(data.WrongNotes).Problem.Text);
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public void FindsSameSetAndOverwrites()
    {
        var data = new StudyRecord();
        var vertical = MathOptions.Default with { Layout = LayoutMode.Vertical };
        var first = data.StartTask(StudyKind.Math, MathOptions.Default, [P1, P2], Day);
        var other = data.StartTask(StudyKind.Math, vertical, [P3], Day.AddMinutes(1)); // 설정을 바꾸면 따로 기록
        data.RecordRound(first, Play(first, P2), Day.AddMinutes(2));

        Assert.Same(first, data.FindMathSet(MathOptions.Default, Day));
        Assert.Same(other, data.FindMathSet(vertical, Day));
        Assert.Null(data.FindMathSet(MathOptions.Default, Day.AddDays(1)));
        Assert.Null(data.FindMathSet(MathOptions.Default with { Count = 20 }, Day));
        Assert.Equal([first, other], data.MathSetsOn(Day));

        var again = data.OverwriteTask(first, [P3, P1, P2], Day.AddMinutes(30));
        Assert.Same(first, again);
        Assert.Equal(2, data.Tasks.Count); // 새 기록을 더하지 않고 덮어씀
        Assert.Equal(StudyStatus.InProgress, first.Status);
        Assert.Empty(first.Rounds);
        Assert.Null(first.Score);
        Assert.Equal(3, first.Total);
        Assert.Equal([P3, P1, P2], first.Pending);
        Assert.Equal(Day.AddMinutes(30), first.Started);
        Assert.Equal([other, first], data.MathSetsOn(Day)); // 다시 시작한 시각 순
        Assert.Single(data.MathLogs); // 지난 판 기록은 남김

        Assert.Throws<ArgumentException>(() => data.OverwriteTask(StudyTask.Start(StudyKind.Math, vertical, [P1], Day), [P1], Day));
    }
}
