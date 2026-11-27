# netGrepWin: command line

Notes from reading the old code (read only), for steps 34 – 36 of grepWinUi.

## Library `LibCmdLine` (namespace `CmdLine2005`, about 3000 lines)
- `clsCommandLine` (partial): the program "assigns" options (`AssignOption(name, help, delegate)`) and
  commands (`AssignCommand(new clsCommandsBase(name, help, delegate))`); after parsing the delegates of the
  given options run, then the commands in their order. `InOption` / `InCommand` keep the found token with its
  value (`Value`, `bValue`, `bIsOptionEnabled`). Left-over words: `FileListFromLeftOverCommands()` (files).
- `clsCmdLineToken.ParseCmdLineIntoTokens`: splits a line (quotes); a token starting with `-` or `/` is an
  option, `key=value` split at `=`; other tokens are commands or files.
- Standard items (`AssignStandardCommandsOptions`): `/?`, `/h` (help text, written to `/OutHelpFile`),
  `/NoAutoExit` (command form stays open), `/CloseAfterCommandsDone` (exit when done), `/DontShowMessageBox`
  (errors only to the log), `/CmdPath`, command `CmdFile="file"` (runs the lines of a command file).
- `frmCommandLine`: debug window showing the parsed and executed commands (opened when there are arguments).
- ToDo list in the code: `--` to end options, `/` and `-` interchangeable, own classes per option / command.

## Program definitions (`NetGrepWin\Program\CmdLine\clsCommandLineCmdDefinition.cs`)
- About 60 options, most mapped 1:1 to `clsSearchProperties` (`SearchString`, `FileSpecification`, `Folders`,
  `RegularExpressions`, `WholeWordsOnly`, `MatchCase`, `LinesWithNoMatch`, `StopAfterFirstMatch`,
  `FilesWithNoMatch`, `SearchInFoundFiles`, `ReplaceString`, `NeedsCompleteLine`, delimited / fixed width,
  `UseFileRegularExpression`, `SkipFileTypes(String)`, `UseFolderRegularExpression`, `DoRecourseFolders`, replace
  options, view options `ViewDoShow…`, `ViewShow/KeepLineNbr…`), start options (`DoOpenLastUsedSearch`,
  `DontOpenLastUsedSearch`, `DoLoadLastOpenSearchesOnStart`, `DontLoad…`, `DoPopUpSearchOnStart`,
  `bDoRepeatLastSearchOnStart`), file options (`InPath`, `InFile`, `OutPath`, `OutFile`, `FolderFile…`).
  Several have an empty delegate or are commented out.
- Commands: `Search`, `Replace`, `ShowSearchResult`, `*ReadSearchQueryFromFile`, write result as text / HTML,
  and prepared ones (folder lists, config files).
- `Cmds\HelpCommands.txt`: generated help (two columns). `Cmds\*.cmd`: command files, e.g.
  `/SearchString="token" /FileSpecification="*.cs" /Folders="d:\…" Find … ShowResult` with `//` comment lines.

## Options → "Command line search parameters" (step 36)
- Only the menu item exists (`commandlineToolStripMenuItem` in `frmNetGrepWinProgram.Designer.cs`); no click
  handler, no function.
