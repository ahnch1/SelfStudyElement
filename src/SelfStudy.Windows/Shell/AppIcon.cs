using System.Reflection;

namespace SelfStudy.Windows.Shell;

/// <summary>프로그램 아이콘 (app.ico = smiling_study_book_01.ico, exe에 리소스로 들어 있음)</summary>
public static class AppIcon
{
    public const string ResourceName = "SelfStudy.Windows.app.ico";

    public static Icon? Load(int size = 0)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName);
        if (stream is null) return null;
        return size > 0 ? new Icon(stream, size, size) : new Icon(stream);
    }
}
