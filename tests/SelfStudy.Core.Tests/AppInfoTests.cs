using SelfStudy.Core;

namespace SelfStudy.Core.Tests;

public class AppInfoTests
{
    [Fact]
    public void Title_HasNameAndVersion()
    {
        Assert.False(string.IsNullOrEmpty(AppInfo.Version));
        Assert.Equal($"SelfStudy v{AppInfo.Version}", AppInfo.Title);
    }
}
