using GrepWinUi.Core;

namespace GrepWinUi.Core.Tests;

/// <summary>Windows closed by File → Close search view / All searches / All but this search.</summary>
public sealed class CloseChoiceTests
{
    [Theory]
    [InlineData(CloseScope.Active, "b", "b")]
    [InlineData(CloseScope.All, "b", "a,b,c")]
    [InlineData(CloseScope.AllButActive, "b", "a,c")]
    [InlineData(CloseScope.Active, null, "")]
    [InlineData(CloseScope.All, null, "a,b,c")]
    [InlineData(CloseScope.AllButActive, null, "")]
    public void Of_WindowsOfTheScope(CloseScope scope, string? active, string expected)
    {
        List<string> open = ["a", "b", "c"];

        Assert.Equal(expected, string.Join(',', CloseChoice.Of(open, open.Find(window => window == active), scope)));
    }

    [Fact]
    public void Of_OpenListMayChangeWhileClosing()
    {
        List<string> open = ["a", "b", "c"];
        foreach (string window in CloseChoice.Of(open, "a", CloseScope.All))
        {
            open.Remove(window);
        }

        Assert.Empty(open);
    }
}
