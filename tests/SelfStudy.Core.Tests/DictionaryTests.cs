using SelfStudy.Core.Arithmetic;
using SelfStudy.Core.Hanja;
using SelfStudy.Core.Vocab;
using Xunit;

namespace SelfStudy.Core.Tests;

public class DictionaryTests
{
    [Fact]
    public void OfExamTakesOnlyThatLevel()
    {
        var d = new HanjaDictionary([
            new HanjaEntry { Char = "人", Sound = "인", Level = "80" },
            new HanjaEntry { Char = "家", Sound = "가", Level = "72" },
            new HanjaEntry { Char = "江", Sound = "강", Level = "72" },
            new HanjaEntry { Char = "伽", Sound = "가", Level = "12" },
            new HanjaEntry { Char = "架", Sound = "가", Level = "20" },
        ]);
        Assert.Equal(["家", "江"], d.OfExam(new HanjaLevel(72)).Select(e => e.Char));
        Assert.Equal(["人"], d.OfExam(new HanjaLevel(80)).Select(e => e.Char));
        Assert.Equal(2, d.OfExam(new HanjaLevel(20)).Count); // 2급 = 20 + 인명 · 지명용 12
    }

    [Fact]
    public void WordSearchOrder()
    {
        var d = new WordDictionary([
            new WordEntry { Word = "학교 가는 길" },
            new WordEntry { Word = "방학" },
            new WordEntry { Word = "학교", Hanja = "學校" },
            new WordEntry { Word = "공부", Meaning = "학문이나 기술을 배움" },
            new WordEntry { Word = "학생", Hanja = "學生" },
            new WordEntry { Word = "3·1절" },
        ]);
        Assert.Equal(["공부", "방학", "학교", "학교 가는 길", "학생", "3·1절"], d.Entries.Select(w => w.Word));
        Assert.Equal(["학교", "학교 가는 길"], d.Search("학교").Select(w => w.Word));
        Assert.Equal(["학교", "학교 가는 길", "학생", "방학", "공부"], d.Search("학").Select(w => w.Word));
        Assert.Equal(["학교 가는 길"], d.Search("학교가는").Select(w => w.Word));
        Assert.Equal(["학교", "학생"], d.Search("學").Select(w => w.Word));
        Assert.Equal(6, d.Search(" ").Count);
    }

    [Fact]
    public void TimesTableRows()
    {
        var rows = TimesTable.Rows(3);
        Assert.Equal(9, rows.Count);
        Assert.Equal("3 × 4 = 12", rows[3].Text);
        Assert.Equal("3 + 3 + 3 + 3", rows[3].Addition);
        Assert.Equal([2, 3, 4, 5, 6, 7, 8, 9], TimesTable.Dans);
    }
}

public class InitialsQuizTests
{
    [Fact]
    public void InitialsOfWord()
    {
        Assert.Equal("ㅎㄱ", SelfStudy.Core.Text.Korean.Initials("학교"));
        Assert.Equal("ㄱㅈ ㅎㅅ", SelfStudy.Core.Text.Korean.Initials("가족 행사"));
        Assert.Equal("3·1ㅈ", SelfStudy.Core.Text.Korean.Initials("3·1절"));
    }

    [Fact]
    public void ChoicesHaveDifferentInitialsAndSameLength()
    {
        string[] words = ["학교", "학생", "하교", "호기", "가방", "나무", "바다", "사과", "학교 가는 길", "3·1절", "해"];
        var all = words.Select(w => new WordEntry { Word = w }).ToList();
        var qs = WordQuiz.CreateInitials(all, all, 20, new Random(3));
        Assert.Equal(9, qs.Count); // 해(한 글자) · 3·1절(숫자) 은 빠짐, 학교 가는 길(5글자)은 냄
        foreach (var q in qs)
        {
            Assert.Equal(QuizKind.InitialsToWord, q.Kind);
            Assert.Equal(4, q.Choices.Count);
            Assert.Contains(q.Answer.Word, q.Choices);
            Assert.Single(q.Choices, c => SelfStudy.Core.Text.Korean.Initials(c) == q.Clue);
            if (q.Answer.Word == "학교") Assert.DoesNotContain("하교", q.Choices); // ㅎㄱ 같음 → 보기에서 뺌
        }
    }
}
