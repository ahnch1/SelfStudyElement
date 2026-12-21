using Android.Content;
using SelfStudy.Core.Classics;
using SelfStudy.Core.Hanja;
using SelfStudy.Core.Records;
using SelfStudy.Core.Vocab;

namespace SelfStudy.Droid;

/// <summary>
/// 화면들이 함께 쓰는 데이터 (Windows 의 AppServices 와 같은 역할): 단어장 · 한자 사전은 앱 Assets 에서,
/// 참고 자료는 Assets/reference/, 학습 기록 · 오답 노트는 앱 전용 폴더 FilesDir/log/study.json (Windows 의 reference\ · log\ 와 같은 구성). 읽기는 모두 SelfStudy.Core 로
/// </summary>
public sealed class AppData
{
    static AppData? instance;

    public static AppData Get(Context context) => instance ??= new AppData(context.ApplicationContext!);

    AppData(Context context)
    {
        this.context = context;
        Words = Load(context, WordBook.FileName, WordBook.Parse, WordBook.Empty, out var wordsError);
        Hanja = Load(context, HanjaDictionary.FileName, HanjaDictionary.Parse, HanjaDictionary.Empty, out var hanjaError);
        Error = wordsError ?? hanjaError;
        if (hanjaError is null)
            Hanja.Examples = Load(context, HanjaExamples.FileName, HanjaExamples.Parse, HanjaExamples.Empty, out _); // 낱말 예 (없어도 됨)
        var files = context.FilesDir!.AbsolutePath;
        RecordStore.MigrateLegacy(Path.Combine(files, "records", RecordStore.FileName), Path.Combine(files, "log", RecordStore.FileName));
        Records = new RecordStore(Path.Combine(files, "log", RecordStore.FileName));
    }

    public WordBook Words { get; }
    public HanjaDictionary Hanja { get; }
    public RecordStore Records { get; }
    public Random Rng { get; } = new();

    /// <summary>단어장 · 한자 사전을 못 읽었을 때 그 이유</summary>
    public string? Error { get; }

    static T Load<T>(Context context, string file, Func<string, T> parse, T empty, out string? error)
    {
        try
        {
            using var stream = context.Assets!.Open($"reference/{file}");
            using var reader = new StreamReader(stream);
            error = null;
            return parse(reader.ReadToEnd());
        }
        catch (Exception ex) when (ex is IOException or Java.IO.IOException or WordBookException or HanjaDictionaryException)
        {
            error = $"{file}: {ex.Message}";
            return empty;
        }
    }

    readonly Context context;
    readonly Dictionary<PhraseBookKind, (PhraseBook Book, string? Error)> phraseBooks = [];

    /// <summary>천자문 · 명심보감 · 사자성어 (Assets/reference/, 처음 쓸 때 읽음). 못 읽으면 빈 책 + 이유</summary>
    public (PhraseBook Book, string? Error) Phrases(PhraseBookKind kind)
    {
        if (phraseBooks.TryGetValue(kind, out var loaded)) return loaded;
        string file = PhraseBook.FileName(kind);
        try
        {
            using var stream = context.Assets!.Open($"reference/{file}");
            using var reader = new StreamReader(stream);
            loaded = (PhraseBook.Parse(kind, reader.ReadToEnd()), null);
        }
        catch (Exception ex) when (ex is IOException or Java.IO.IOException or PhraseBookException)
        {
            loaded = (PhraseBook.Empty(kind), $"{file}: {ex.Message}");
        }
        return phraseBooks[kind] = loaded;
    }

    /// <summary>학습 기록 저장 (실패하면 false)</summary>
    public bool SaveRecords()
    {
        try { Records.Save(); return true; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }
}
