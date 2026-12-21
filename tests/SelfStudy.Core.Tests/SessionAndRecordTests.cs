using SelfStudy.Core.Arithmetic;
using SelfStudy.Core.Records;
using SelfStudy.Core.Vocab;

namespace SelfStudy.Core.Tests;

public class SessionAndRecordTests
{
    static MathSession NewSession() => new(MathOptions.Default,
        [new MathProblem(3, 4, MathOp.Add), new MathProblem(9, 2, MathOp.Subtract)]);

    [Fact]
    public void SessionFlow()
    {
        var s = NewSession();
        Assert.True(s.Submit(7));
        Assert.True(s.MoveNext());
        Assert.False(s.Submit(6));
        s.UseHint();
        Assert.False(s.CanSkip);
        Assert.False(s.Submit(5));
        Assert.False(s.Submit(8));
        Assert.True(s.CanSkip);
        Assert.True(s.Submit(7));
        Assert.False(s.MoveNext());
        Assert.True(s.IsFinished);
        Assert.Equal(1, s.FirstTryCount);
        Assert.Equal(1, s.HintCount);
        Assert.Equal([new MathProblem(9, 2, MathOp.Subtract)], s.Missed);
        Assert.Equal([6, 5, 8, 7], s.Records[1].Inputs);
    }

    [Fact]
    public void FreeNavigationAndNextOpenProblem()
    {
        var s = new MathSession(MathOptions.Default,
            [new MathProblem(1, 1, MathOp.Add), new MathProblem(2, 2, MathOp.Add), new MathProblem(3, 3, MathOp.Add)]);
        Assert.False(s.CanGoPrevious);
        s.Go(1);
        s.Go(1);
        Assert.Equal(2, s.Index);
        Assert.False(s.CanGoNext);
        s.Go(1);
        Assert.Equal(2, s.Index); // 끝에서는 그대로
        Assert.True(s.Submit(6));
        Assert.True(s.MoveNext()); // 앞에서부터 안 끝난 문제
        Assert.Equal(0, s.Index);
        s.Submit(2);
        Assert.True(s.MoveNext());
        Assert.Equal(1, s.Index);
        s.Go(-1);
        Assert.True(s.Current.Solved); // 맞힌 문제도 다시 볼 수 있음
        Assert.False(s.IsFinished);
        s.Go(1);
        s.Submit(4);
        Assert.False(s.MoveNext());
        Assert.True(s.IsFinished);
    }

    [Fact]
    public void RecordRoundTrip()
    {
        string dir = Path.Combine(Path.GetTempPath(), "selfstudy-test-" + Guid.NewGuid().ToString("N"));
        string path = Path.Combine(dir, RecordStore.FileName);
        try
        {
            var store = new RecordStore(path);
            var s = NewSession();
            s.Submit(7);
            store.Data.Add(MathSessionLog.From(s, new DateTime(2026, 12, 13, 9, 0, 0)));
            store.Data.SetMark("학교", WordMark.Known);
            store.Data.LastMathOptions = new MathOptions(MathOperation.Mixed, Count: 5);
            store.Save();

            var again = new RecordStore(path);
            Assert.Equal(WordMark.Known, again.Data.MarkOf("학교"));
            Assert.Equal(1, again.Data.StarsOn(new DateTime(2026, 12, 13)));
            Assert.Equal(MathOperation.Mixed, again.Data.LastMathOptions!.Operation);
            Assert.Equal("3 + 4", again.Data.MathLogs[0].Problems[0].Problem);

            File.WriteAllText(path, "{ broken");
            Assert.Empty(new RecordStore(path).Data.WordMarks);
            Assert.Single(Directory.GetFiles(dir, "*.bad-*"));
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public void StarsAddUpAndPersist()
    {
        string dir = Path.Combine(Path.GetTempPath(), "selfstudy-test-" + Guid.NewGuid().ToString("N"));
        string path = Path.Combine(dir, RecordStore.FileName);
        try
        {
            var day1 = new DateTime(2026, 12, 20, 9, 0, 0);
            var day2 = new DateTime(2026, 12, 21, 9, 0, 0);
            var store = new RecordStore(path);
            // 예전 파일: 별 장부 없이 수학 · 퀴즈 기록만 → 기록에서 만듦
            store.Data.Add(new QuizLog(day1, 10, 7));
            store.Data.Add(new MathSessionLog(day2, "", 10, 4, 0, []));
            Assert.Equal(7, store.Data.StarsOn(day1));
            Assert.Equal(11, store.Data.TotalStars);

            store.Data.AddStars(3, day2);
            store.Data.AddStars(0, day2);
            store.Save();

            var again = new RecordStore(path);
            Assert.Equal(7, again.Data.StarsOn(day2));
            Assert.Equal(14, again.Data.TotalStars);
            // 기록이 지워져도 별은 그대로
            again.Data.MathLogs.Clear();
            again.Data.QuizLogs.Clear();
            Assert.Equal(14, again.Data.TotalStars);
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }
}
