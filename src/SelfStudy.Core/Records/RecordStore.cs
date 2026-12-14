using System.Text.Json;
using System.Text.Json.Serialization;

namespace SelfStudy.Core.Records;

/// <summary>
/// 학습 기록 파일 저장/불러오기 (JSON).
/// 저장은 임시 파일에 쓴 뒤 바꿔치기 → 저장 중에 꺼져도 예전 기록은 남음.
/// 깨진 파일은 .bad-날짜 로 옮겨 두고 새로 시작
/// </summary>
public sealed class RecordStore
{
    public const string FileName = "study.json";

    static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() },
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>예전 위치(records\study.json)의 기록을 새 위치(log\study.json)로 옮겨 옴 — 새 기록이 없고 예전 기록이 있을 때만, 예전 파일은 그대로 둠</summary>
    public static void MigrateLegacy(string legacyPath, string path)
    {
        try
        {
            if (File.Exists(path) || !File.Exists(legacyPath)) return;
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(path))!);
            File.Copy(legacyPath, path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    public string Path { get; }
    public StudyRecord Data { get; private set; }

    public RecordStore(string path)
    {
        Path = path;
        Data = Load(path);
    }

    static StudyRecord Load(string path)
    {
        if (!File.Exists(path)) return new StudyRecord();
        try
        {
            return JsonSerializer.Deserialize<StudyRecord>(File.ReadAllText(path), Options) ?? new StudyRecord();
        }
        catch (JsonException)
        {
            File.Move(path, $"{path}.bad-{DateTime.Now:yyyyMMddHHmmss}", overwrite: true);
            return new StudyRecord();
        }
    }

    public void Save()
    {
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(Path))!);
        string tmp = Path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(Data, Options));
        File.Move(tmp, Path, overwrite: true);
    }
}
