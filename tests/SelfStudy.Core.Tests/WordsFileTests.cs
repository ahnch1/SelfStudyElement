using System.Text.RegularExpressions;
using SelfStudy.Core.Vocab;

namespace SelfStudy.Core.Tests;

/// <summary>배포하는 단어장 reference/kice_dict.json (tools/build_kice.py 로 KICE 읽기 검사지 부록에서 만든 것) 검사</summary>
public class WordsFileTests
{
    static WordBook Load()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "SelfStudy.sln"))) dir = dir.Parent;
        Assert.NotNull(dir);
        return WordBook.Load(Path.Combine(dir!.FullName, "reference", WordBook.FileName));
    }

    /// <summary>학년별 개수 = 부록 학년 머리말 (1학년(416개) …), 6학년은 부록에 없음</summary>
    [Fact]
    public void GradeCountsMatchTheBook()
    {
        var counts = Load().Words.GroupBy(w => w.Grade).ToDictionary(g => g.Key, g => g.Count());
        Assert.Equal(new Dictionary<int, int> { [1] = 416, [2] = 329, [3] = 239, [4] = 88, [5] = 8 }, counts);
    }

    [Fact]
    public void NumbersRunInOrderWithinGrade()
    {
        foreach (var g in Load().Words.GroupBy(w => w.Grade))
            Assert.Equal(Enumerable.Range(1, g.Count()), g.Select(w => w.No));
    }

    [Fact]
    public void EveryWordHasPosAndCleanSenses()
    {
        string[] pos = ["명사", "대명사", "수사", "동사", "형용사", "관형사", "부사", "감탄사", "조사", "의존 명사", "보조 동사", "보조 형용사", "품사 없음"];
        foreach (var w in Load().Words)
        {
            Assert.Matches(@"^[가-힣]+( [가-힣]+)*$", w.Word);
            Assert.NotNull(w.Pos);
            Assert.All(w.Pos!.Split(" · "), p => Assert.Contains(p, pos));
            Assert.NotEmpty(w.Senses);
            Assert.Equal(w.Senses[0], w.Meaning);
            // OCR 찌꺼기: 한글에 붙은 로마자 (갈비B벼), 괄호 밖 한자 · 낱자 조각 (口 卜). Au · cm 같은 로마자와 괄호 안 한자 풀이는 괜찮음
            foreach (string s in w.Senses)
                Assert.False(Regex.IsMatch(s, @"[A-Z][가-힣]|[가-힣][A-Za-z]|[一-鿿](?![^()]*\))"), $"{w.Word}: {s}");
        }
    }

    [Fact]
    public void QuizHasEnoughWords() => Assert.True(Load().Words.Count(w => w.Quizzable) >= 1000);
}
