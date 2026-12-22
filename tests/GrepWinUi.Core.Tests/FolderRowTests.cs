using GrepWinUi.Core.Search;

namespace GrepWinUi.Core.Tests;

/// <summary>Rows of the folder window ↔ "Folder name" text.</summary>
public sealed class FolderRowTests
{
    [Fact]
    public void Create_CurrentTicked_ThenLastUsedOnce()
    {
        IReadOnlyList<FolderRow> rows = FolderRow.Create(
            "d:\\src \"d:\\My Folder\"", [@"D:\SRC\", "e:\\www \"d:\\my folder\"", @"c:\temp"], Missing);

        Assert.Equal(
            [new(@"d:\src", true), new(@"d:\My Folder", true), new(@"e:\www", false), new(@"c:\temp", false)], rows);
    }

    [Fact]
    public void Create_LastUsedUpToTen_AllCurrentOnesKept()
    {
        string[] recent = [.. Enumerable.Range(1, 20).Select(i => $@"c:\r{i}")];
        string twelve = string.Join(' ', Enumerable.Range(1, 12).Select(i => $@"c:\f{i}"));

        Assert.Equal(10, FolderRow.Create(@"c:\a", recent, Missing).Count);
        Assert.Equal(12, FolderRow.Create(twelve, recent, Missing).Count(row => row.IsSearched));
        Assert.Equal(12, FolderRow.Create(twelve, recent, Missing).Count);
        Assert.Empty(FolderRow.Create("", [], Missing));
    }

    [Fact]
    public void Combine_TickedRows_QuotesAndDuplicates()
    {
        FolderRow[] rows = [new(@"d:\src", true), new(@"e:\www", false), new("\"d:\\My Folder\" ", true), new(" ", true), new(@"D:\src\", true)];

        Assert.Equal("d:\\src \"d:\\My Folder\"", FolderRow.Combine(rows, Missing));
        Assert.Equal("", FolderRow.Combine([new(@"d:\src", false)], Missing));
    }

    [Fact]
    public void Combine_OneFolderWithBlanks_QuotesOnlyWhenMissing()
    {
        FolderRow[] rows = [new(@"d:\My Folder", true)];

        Assert.Equal(@"d:\My Folder", FolderRow.Combine(rows, _ => true));
        Assert.Equal("\"d:\\My Folder\"", FolderRow.Combine(rows, Missing));
    }

    [Fact]
    public void CombineThenCreate_SameFolders()
    {
        FolderRow[] rows = [new(@"d:\My Folder", true), new(@"e:\a b\c", true), new(@"c:\x", true)];

        Assert.Equal(rows, FolderRow.Create(FolderRow.Combine(rows, Missing), [], Missing));
    }

    private static bool Missing(string folder) => false;
}
