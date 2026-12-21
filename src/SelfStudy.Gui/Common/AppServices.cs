using SelfStudy.Core.Classics;
using SelfStudy.Core.Hanja;
using SelfStudy.Core.Records;
using SelfStudy.Core.Vocab;

namespace SelfStudy.Gui.Common;

/// <summary>화면들이 함께 쓰는 데이터: 단어장, 한자 사전, 학습 기록</summary>
public sealed class AppServices(string wordsPath, string hanjaPath, RecordStore records)
{
    public string WordsPath { get; } = wordsPath;
    public string HanjaPath { get; } = hanjaPath;
    public RecordStore Records { get; } = records;
    public Random Rng { get; } = new();

    public WordBook Words { get; private set; } = WordBook.Empty;

    /// <summary>단어장을 못 읽었을 때 그 이유 (읽었으면 null)</summary>
    public string? WordsError { get; private set; }

    /// <summary>단어장 파일을 (다시) 읽음</summary>
    public void LoadWords()
    {
        try { Words = WordBook.Load(WordsPath); WordsError = null; }
        catch (Exception ex) when (ex is WordBookException or IOException or UnauthorizedAccessException)
        {
            Words = WordBook.Empty;
            WordsError = ex.Message;
        }
    }

    public HanjaDictionary Hanja { get; private set; } = HanjaDictionary.Empty;

    /// <summary>한자 사전을 못 읽었을 때 그 이유 (읽었으면 null)</summary>
    public string? HanjaError { get; private set; }

    /// <summary>한자 사전 파일을 (다시) 읽음</summary>
    public void LoadHanja()
    {
        try
        {
            Hanja = HanjaDictionary.Load(HanjaPath);
            Hanja.Examples = HanjaExamples.LoadOrEmpty(Path.Combine(Path.GetDirectoryName(HanjaPath) ?? "", HanjaExamples.FileName));
            HanjaError = null;
        }
        catch (Exception ex) when (ex is HanjaDictionaryException or IOException or UnauthorizedAccessException)
        {
            Hanja = HanjaDictionary.Empty;
            HanjaError = ex.Message;
        }
    }

    readonly Dictionary<PhraseBookKind, (PhraseBook Book, string? Error)> phraseBooks = [];

    /// <summary>천자문 · 명심보감 · 사자성어 (한자 사전과 같은 reference 폴더, 처음 쓸 때 읽음). 못 읽으면 빈 책 + 이유</summary>
    public (PhraseBook Book, string? Error) Phrases(PhraseBookKind kind)
    {
        if (phraseBooks.TryGetValue(kind, out var loaded)) return loaded;
        string path = Path.Combine(Path.GetDirectoryName(HanjaPath) ?? "", PhraseBook.FileName(kind));
        try { loaded = (PhraseBook.Load(kind, path), null); }
        catch (Exception ex) when (ex is PhraseBookException or IOException or UnauthorizedAccessException)
        {
            loaded = (PhraseBook.Empty(kind), ex.Message);
        }
        return phraseBooks[kind] = loaded;
    }

    /// <summary>학습 기록 저장. 실패하면 알리고 계속</summary>
    public void SaveRecords()
    {
        try { Records.Save(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show($"학습 기록을 저장하지 못했어요.\n{ex.Message}", AppBranding.Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
