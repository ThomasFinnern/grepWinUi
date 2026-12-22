using GrepWinUi.Core;

namespace GrepWinUi.Core.Tests;

public class AppInfoTests
{
    [Theory]
    [InlineData("0.2.0", "grepWinUi 0.2.0")]
    [InlineData("0.2.0.0", "grepWinUi 0.2.0")]
    [InlineData("0.2.0.1", "grepWinUi 0.2.0.1")]
    public void MainWindowTitle_ShowsProductNameAndVersion_FourthDigitOnlyWhenUsed(string version, string expected) =>
        Assert.Equal(expected, AppInfo.MainWindowTitle(new Version(version)));
}
