using SelfStudy.Core.Vocab;

namespace SelfStudy.Core.Tests;

/// <summary>kice_dict.json 형식 (품사 · 뜻풀이 여럿) 읽기와 퀴즈 뜻 고르기</summary>
public class KiceEntryTests
{
    const string Json = """
    [
      { "word": "공부하다", "pos": "동사", "grade": 1, "no": 32, "senses": ["공부를 하다.", "학문이나 기술을 배우고 익히다."] },
      { "word": "짓다", "pos": "동사", "grade": 2, "no": 1, "senses": [" 재료를 들여 밥, 옷, 집 따위를 만들다. ", ""] },
      { "word": "공짜", "pos": "명사", "grade": 1, "no": 33, "senses": ["공짜로 얻은 것."] },
      { "word": "청진기", "pos": "명사", "grade": 2, "no": 9, "senses": ["몸 안의 소리를 듣는 의료 기구. 1816년에 만들었다."] },
      { "word": "가지다", "pos": "동사 · 보조 동사", "grade": 1, "no": 10, "senses": ["손이나 몸 따위에 있게 하다."] },
      { "word": "가지다", "pos": "동사 · 보조 동사", "grade": 3, "no": 5, "senses": ["손이나 몸 따위에 있게 하다."] }
    ]
    """;

    [Fact]
    public void ReadsPosAndSensesAndUsesFirstSenseAsMeaning()
    {
        var w = WordBook.Parse(Json).Words;
        Assert.Equal("동사", w[0].Pos);
        Assert.Equal(32, w[0].No);
        Assert.Equal("공부를 하다.", w[0].Meaning);
        Assert.Equal(["재료를 들여 밥, 옷, 집 따위를 만들다."], w[1].Senses); // 앞뒤 빈칸 · 빈 뜻 정리
        Assert.Equal("동사 · 보조 동사", w[4].Pos);
    }

    [Fact]
    public void QuizMeaningSkipsSensesThatContainTheWord()
    {
        var w = WordBook.Parse(Json).Words;
        Assert.Equal("학문이나 기술을 배우고 익히다.", w[0].QuizMeaning); // '공부를 하다' 는 답이 보임
        Assert.Null(w[2].QuizMeaning);
        Assert.False(w[2].Quizzable);
        Assert.Equal("재료를 들여 밥, 옷, 집 따위를 만들다.", w[1].QuizMeaning); // 줄기가 한 글자(짓)면 검사 안 함
        Assert.Equal("몸 안의 소리를 듣는 의료 기구.", w[3].QuizMeaning); // 설명 문장은 빼고

        var q = WordQuiz.Create(w, w, 10, new Random(1));
        Assert.DoesNotContain(q, x => x.Answer.Word == "공짜");
        Assert.All(q.Where(x => x.Kind == QuizKind.MeaningToWord), x => Assert.Equal(x.Answer.QuizMeaning, x.Clue));
    }

    [Fact]
    public void DictionaryShowsAWordOnceAndSearchesEverySense()
    {
        var d = new WordDictionary(WordBook.Parse(Json).Words);
        Assert.Single(d.Entries, e => e.Word == "가지다");
        Assert.Equal(1, d.Entries.Single(e => e.Word == "가지다").Grade);
        Assert.Equal(["공부하다"], d.Search("기술을").Select(e => e.Word));
    }
}
