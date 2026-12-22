using GrepWinUi.Core.Search;

namespace GrepWinUi.Core.Tests;

/// <summary>Names for Tools → Copy file/folder names to clipboard.</summary>
public sealed class FileNameListTests
{
    // "a.cs" is part of "data.cs" and "d:\src" part of "d:\src\app": the old program dropped such names.
    private static readonly string[] Paths = [@"d:\src\app\data.cs", @"d:\src\a.cs", @"d:\src\A.CS.txt", @"d:\SRC\x.zip\in\A.cs"];

    [Theory]
    [InlineData(FileNameKind.Name, "data.cs|a.cs|A.CS.txt")]
    [InlineData(FileNameKind.NameWithoutExtension, "data|a|A.CS")]
    [InlineData(FileNameKind.FullPath, @"d:\src\app\data.cs|d:\src\a.cs|d:\src\A.CS.txt|d:\SRC\x.zip\in\A.cs")]
    [InlineData(FileNameKind.Folder, @"d:\src\app|d:\src|d:\SRC\x.zip\in")]
    public void WithoutDuplicates_WholeNamesOnce_InOrder(FileNameKind kind, string expected) =>
        Assert.Equal(expected.Split('|'), FileNameList.Create(Paths, kind, withDuplicates: false));

    [Fact]
    public void WithDuplicates_OneNamePerFile()
    {
        Assert.Equal(["data.cs", "a.cs", "A.CS.txt", "A.cs"], FileNameList.Create(Paths, FileNameKind.Name, withDuplicates: true));
        Assert.Equal([@"d:\src\app", @"d:\src", @"d:\src", @"d:\SRC\x.zip\in"], FileNameList.Create(Paths, FileNameKind.Folder, withDuplicates: true));
    }

    [Fact]
    public void FileInDriveRoot_FolderIsTheDrive() =>
        Assert.Equal([@"d:\"], FileNameList.Create([@"d:\a.cs"], FileNameKind.Folder, withDuplicates: false));
}
