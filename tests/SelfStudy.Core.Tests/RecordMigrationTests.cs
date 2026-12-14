using SelfStudy.Core.Records;

namespace SelfStudy.Core.Tests;

/// <summary>예전 records\study.json → log\study.json 옮겨 오기</summary>
public class RecordMigrationTests : IDisposable
{
    readonly string dir = Path.Combine(Path.GetTempPath(), "selfstudy-" + Guid.NewGuid().ToString("N"));

    public RecordMigrationTests() => Directory.CreateDirectory(dir);

    public void Dispose() => Directory.Delete(dir, recursive: true);

    string Legacy => Path.Combine(dir, "records", RecordStore.FileName);
    string Current => Path.Combine(dir, "log", RecordStore.FileName);

    void Write(string path, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    [Fact]
    public void CopiesLegacyWhenNewIsMissing()
    {
        Write(Legacy, "{}");
        RecordStore.MigrateLegacy(Legacy, Current);
        Assert.True(File.Exists(Current));
        Assert.True(File.Exists(Legacy)); // 예전 파일은 그대로
    }

    [Fact]
    public void KeepsNewRecordWhenItExists()
    {
        Write(Legacy, "old");
        Write(Current, "new");
        RecordStore.MigrateLegacy(Legacy, Current);
        Assert.Equal("new", File.ReadAllText(Current));
    }

    [Fact]
    public void DoesNothingWithoutLegacy()
    {
        RecordStore.MigrateLegacy(Legacy, Current);
        Assert.False(File.Exists(Current));
    }
}
