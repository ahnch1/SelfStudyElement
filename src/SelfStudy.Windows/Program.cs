using SelfStudy.Core.Records;
using SelfStudy.Gui.Common;
using SelfStudy.Windows.Shell;

namespace SelfStudy.Windows;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.ThreadException += (_, e) => ReportUnhandled(e.Exception);
        AppBranding.Icon = AppIcon.Load();

        RecordStore.MigrateLegacy(AppPaths.LegacyRecordPath, AppPaths.RecordPath);
        var services = new AppServices(AppPaths.WordsPath, AppPaths.HanjaPath, new RecordStore(AppPaths.RecordPath));
        services.LoadWords();
        services.LoadHanja();
        Application.Run(new MainForm(services));
    }

    /// <summary>처리되지 않은 오류: 알리고 전체 내용은 exe 옆 log\error.log에 덧붙임</summary>
    static void ReportUnhandled(Exception ex)
    {
        try
        {
            Directory.CreateDirectory(AppPaths.LogDir);
            File.AppendAllText(Path.Combine(AppPaths.LogDir, "error.log"),
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {AppBranding.Title}{Environment.NewLine}{ex}{Environment.NewLine}{Environment.NewLine}");
        }
        catch (IOException) { }
        MessageBox.Show($"처리되지 않은 오류: {ex.Message}\n(자세한 내용 log\\error.log)", AppBranding.Title, MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}
