using Android.Content;
using SelfStudy.Core.Hanja;
using SelfStudy.Core.Records;
using SelfStudy.Core.Vocab;

namespace SelfStudy.Droid;

/// <summary>
/// 화면들이 함께 쓰는 데이터 (Windows 의 AppServices 와 같은 역할): 단어장 · 한자 사전은 앱 Assets 에서,
/// 학습 기록은 앱 전용 폴더 (FilesDir/records/study.json). 읽기는 모두 SelfStudy.Core 로
/// </summary>
public sealed class AppData
{
    static AppData? instance;

    public static AppData Get(Context context) => instance ??= new AppData(context.ApplicationContext!);

    AppData(Context context)
    {
        Words = Load(context, WordBook.FileName, WordBook.Parse, WordBook.Empty, out var wordsError);
        Hanja = Load(context, HanjaDictionary.FileName, HanjaDictionary.Parse, HanjaDictionary.Empty, out var hanjaError);
        Error = wordsError ?? hanjaError;
        Records = new RecordStore(Path.Combine(context.FilesDir!.AbsolutePath, "records", RecordStore.FileName));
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
            using var stream = context.Assets!.Open(file);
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

    /// <summary>학습 기록 저장 (실패하면 false)</summary>
    public bool SaveRecords()
    {
        try { Records.Save(); return true; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }
}
