# grepWinUi: developer documentation

How grepWinUi is built and why. Kept up to date with each step.

- Rules, technology, roadmap, conventions: [CLAUDE.md](../../CLAUDE.md)
- User-facing features: [README.md](../../README.md)
- Old program (netGrepWin, read only): [doc/netGrepWin/](../netGrepWin/) — `netGrepWin.code.md`,
  `searchForm.code.md`, `searchQuery.code.md` and the screenshots. Those files only describe the
  old program; decisions for grepWinUi are made here.
- Ideas not planned yet: [doc/ideas4later.md](../ideas4later.md)

## 1. Solution

| Project | Kind | Content |
|---|---|---|
| `src/GrepWinUi.App` | WinForms exe, `net10.0-windows` | Forms only: main window, menus, dialogs, WebView2 |
| `src/GrepWinUi.Core` | library, `net10.0` | All logic and data models (testable, no UI) |
| `src/lib_SaveAndLoad` | library, namespace `SaveAndLoad` | Save/load class objects as JSON |
| `src/lib_RecentList` | library, namespace `RecentLists` | Recent-first lists |
| `src/lib_CommandLine` | library, namespace `CommandLine` | Command line parsing (step 34; used from step 35) |
| `tests/*.Tests` | xUnit | One test project per library / Core |

References: App → Core → lib_RecentList → lib_SaveAndLoad.
No global "main" object: `Program.cs` creates the `ObjectStore` and loads `AppConfig`,
`MainForm` gets both and passes copies on.

**Setup (step 48):** `build\create_install.bat` publishes the App (Release, `win-x64`, self-contained, no pdb) into the
emptied `artifacts\publish` and compiles `installer\grepWinUi.iss` with Inno Setup (7, or 6.3+) to
`artifacts\installer\grepWinUi-<version>-setup.exe` (`artifacts` is not in git). The version is read from the published
exe, so it is set only in `GrepWinUi.App.csproj`. Per user (`PrivilegesRequired=lowest`); never change `AppId`, updates
find the installed version by it. Uninstall removes the WebView2 cache and keeps `%AppData%\GrepWinUi`. A missing WebView2
Runtime (registry value `pv`) gives a question with the download link. .NET security updates need a new setup.
Program file `grepWinUi.exe` since step 64 (`AssemblyName`; project, folder and namespace are still `GrepWinUi.App`); the setup
deletes the old `GrepWinUi.App.*`. **Explorer entry (step 64):** task `explorer` (ticked), per user in
`HKCU\Software\Classes\Directory\shell\grepWinUi` and `Directory\Background\shell\grepWinUi`, command `"grepWinUi.exe" "%V\."`
(`\.` because of drive roots); `CommandLineMapping.WithFolderWords` makes a word that is a folder to `/FolderName`.

## 2. Files on disk

| What | Where |
|---|---|
| User data (settings, lists, session) | `%AppData%\GrepWinUi\*.json` (written on first save) |
| Standard data files | `<exe>\Defaults\*.json` (read only, used when no user file exists) |
| Result pane style sheets | `%AppData%\GrepWinUi\FileList.css`, `MatchingLines.css`, `FileView.css` (user copies, optional) → `<exe>\Defaults\*.css` → built-in text in `ResultCss` |
| WebView2 cache | `%LocalAppData%\GrepWinUi\WebView2` (one shared environment in `MainForm`) |

No admin rights needed: nothing is written next to the exe.

| Class | File |
|---|---|
| `AppConfig` | `Config.json` (Defaults file: `src/GrepWinUi.App/Defaults/Config.json`, a test keeps it equal to the built-in defaults) |
| `LastUsedFiles` | `LastUsed.json` |
| `RecentFilesList` | `RecentFiles.json` (File → Last used search files) |
| `SearchTestData` | `SearchTest.json` (sample text of Tools → Test search string, at most 1 million characters) |
| `ReopenSearches` | `ReopenSearches.json` (windows to reopen) + their results in `Reopen\Search_<n>.result.json` |
| `SearchStringList` | `SearchStrings.json` (`Items` = used, `Fixed` = fixed tokens) |
| `FileNamesList` | `FileNames.json` (`Items` = used, `Fixed` = fixed tokens) |
| `FolderNameList` | `FolderNames.json` (`Items` = used, `Fixed` = fixed tokens) |
| `SearchQueryList` | `SearchQueries.json` |
| `ReplaceStringList` | `ReplaceStrings.json` (replace dialog, 30) |
| `BackupFolderList` | `BackupFolders.json` (replace dialog, 15) |
| `SearchQuery` (File → Save search query) | any `*.json` the user picks; header `Kind` = "grepWinUi search query", `Version` = 1, then `Query` |
| `SearchResult` (File → Save search result) | `*.result.json` the user picks; header `Kind` = "grepWinUi search result", `Version` = 1, `Saved` (date), then `Result` (query, files, lines with hits, counts, problems) |

## 3. Libraries

### lib_SaveAndLoad
- A stored class implements `IStorable` (`static string FileName`) and has only properties with defaults.
- Lists derive from `StoredList<TItem>` (`List<TItem> Items`).
- `ObjectStore(StorageFolders)`:
  - `Load<T>()`: user file → defaults file → `new T()`. Never throws; a problem text is in `LoadResult.Problem`.
  - `Save<T>()`: writes a temp file, then replaces the real one. Throws `IOException`.
- No UI: the App decides what to show.

### lib_CommandLine (step 34)
- The program only defines its items: a class with `[Option("help")]` properties (name = property name or
  `Name`; types string, bool, int, enum, best nullable = "not given"; `ValueName` for the help) and
  `[Command("Name", "help", ValueName = …)]` attributes on the class.
- `CommandLineParser.Parse<T>(args)` → `CommandLineResult<T>(Options, Commands, Files, HelpRequested, Errors)`,
  never throws. Syntax: `/Name`, `-Name`, `--Name`, `=value` (outer quotes removed), names ignore case; bool
  without value = true, else true/false, yes/no, on/off, 1/0; a bare word that is a declared command →
  `CommandCall(Name, Value)` in order (value required exactly when `ValueName` is set); any other word → file;
  `--` alone → all following words are files; `/?`, `/h`, `/help` → `HelpRequested`. Unknown options and bad
  values → `Errors` (the other words are still parsed).
- `CommandLineParser.OptionNames<T>()`, `CommandNames<T>()`, `IsGiven(items, name)` (for option tables).
- `CommandLineHelp.Rows<T>()` (step 36): `HelpRow(Kind, Name, Parameter, Description)` for the help options, the
  options ("/Name", "=text" / "[=true|false]") and the commands ("=file" only with a value); `SyntaxNote`.
- `CommandLineHelp.Text<T>()` (built from the rows): help options, options (`/Name=value`, bool `/Name[=true|false]`), commands, note
  on files and `--`, in two aligned columns.
- `CommandLineSplitter.Split(line)`: Windows quoting rules (for command files); `CommandFile.Lines(text)`:
  words per line, empty and `//` lines skipped. Running commands / command files: the program (step 35).

### lib_RecentList
- `RecentList<TItem> : StoredList<TItem>`; derived classes add `IStorable` + `FileName`.
- `Add`: new item on top; an equal item (comparer from the constructor) moves to the top;
  items beyond `MaxCount` drop out.
- `MaxCount`: default 15, set in the derived constructor, changeable at runtime (shrinking trims),
  not stored in the file.
- `PinnedRecentList<TItem> : RecentList<TItem>` (token lists as in the old program): a second stored
  list `Fixed` (pinned items) with `MaxFixedCount` (runtime, not stored). `Add` only changes the used
  items; fixed items never move. `Merged(preFixedCount, firstFixedCount)`: dropdown order = first
  *pre* used, then up to *first* fixed, then the other used, then the other fixed, each once.
  Static `Arrange(rows, pre, first, comparer)` puts `PinnedRow<TItem>(Item, IsFixed)` rows in that
  order (used and fixed rows each keep their order); `Merged` uses it.
  `EditRows(pre, first)` / `ReplaceAll(rows)` for an edit dialog: rows in dropdown order, each item
  once (fixed if in `Fixed`); replacing keeps row order, first of duplicates, and applies the limits.
  Old files without `Fixed` load with an empty fixed list.

## 4. Core

### AppData/Config
- `AppConfig` (`Config.json`):
  - On program start: `OpenSearchFormOnStart`, `RepeatLastSearchOnStart`, `ReopenLastSearchesOnStart`,
    `ShowLastResultOnStart`.
  - While searching: `ShowFileNamesWhileSearching`, `ShowProgressInPercent`.
  - `ResultView` (`ResultViewOptions`).
  - Token lists: `SearchStringTokens`, `FileNameTokens`, `FolderNameTokens` (`TokenListOptions`;
    folders with `MaxCount` 40 as in the old program).
  - `Copy()` (JSON round trip).
- `TokenListOptions` (record): start values (first start of the exe) `PreFixedCount` 7,
  `FirstFixedCount` 3, `MaxCount` 30, `MaxFixedCount` 15 (old program: 7 / 10 / 25 / 15). Old config files without the
  section get the defaults.
- `ResultViewOptions` (record): `KeepLinesBefore/After`, `ShowLinesBefore/After`, and the view
  checkboxes `ShowTitle`, `ShowLineNumbers`, `FixedFont`, `ShowFileNames`, `ShowFileContents`,
  `ShowWholeLine`, `ShowWhitespace`.

### AppData/CommandLine (step 35)
- `AppCommandLine`: items for lib_CommandLine. Search options = names of `SearchQuery` fields (only working
  ones), view options = `KeepLinesBefore/After`, `ShowLinesBefore/After`,
  program options `CloseAfterCommandsDone`, `ReopenLastSearches`; all nullable. Commands `OpenQuery=file`,
  `SaveQuery=file` (step 62b), `Search`, `Replace`, `SaveResult=file`,
  `SaveText` / `SaveHtml` / `SaveFileListHtml` / `SavePdf=file` (step 63), `CmdFile=file`. Old option names are not supported (decided in step 35).
- **Option table** `CommandLineMapping.OptionTable` (decided in step 35: explicit, one line per option, as easy to
  extend as the old `AssignOption`): option name → `(items, target) => target.… = items.…`, target
  `CommandLineTarget` (Query, View, CloseAtEnd, Reopen). `ApplyTo(items, target)` runs the line of each given option
  (`CommandLineParser.IsGiven`), then `View.LimitShowToKeep`. Tests: the table has exactly the options of
  `AppCommandLine`, and each search / view line writes the field of the same name (a sample value must arrive).
  A new option = property in `AppCommandLine` + one table line.
- `HasSearchOptions`, `HasWork` (commands, files or search / view options); `Reopen(reopenOption, hasWork,
  config)` (option → all / none; work → none; else the settings); `FullPath(path, baseFolder)`;
  `MaxCommandFileDepth` = 10; `ProgramOptions` (don't count as work).

### AppData/Session
- `LastUsedFiles` (`LastUsed.json`): last query / result / result HTML file and the newest one of
  them (`LastUsedFile`: full path of the last saved / opened / loaded file of any kind).
  `FileDialogFolder(appFolder)`: start folder of all file dialogs = folder of `LastUsedFile`,
  at the beginning the app's user folder. `StartFolder(lastFile, fallback)`: folder of the last
  file if it exists, else the fallback. `OrLastUsedFile(file)`: the file if set, else `LastUsedFile`.
- `RecentFilesList` (step 29, `RecentFiles.json`): File → Last used search files, `RecentList<string>`,
  at most 15, paths ignore case. One list for query and result files (as in the old program).
  `RecentList.Remove(item)` (lib, uses the list comparer) removes a missing file.
- `ReopenSearches` (step 30, `ReopenSearches.json`): result windows open on exit. `Entries` =
  `ReopenEntry(Query, ResultFile, View)` in window order (own query, as it may differ from the query of the
  result; view options of the header line), `ActiveIndex` / `Active`. `WriteWindows(folder, windows,
  activeIndex)`: deletes old `Search_*.json` in `folder`, writes `Search_<n>.result.json` per window with a
  result (none for a window without result: `ResultFile` empty). `ToOpen(reopenAll, activeOnly)`: all, only
  the active one, or none.
- `SearchFileLoader.Load(path)` (namespace `Search`, step 29): file of unknown kind → `LoadedSearchFile(Query,
  Result)`: first as result file, then as query file (kind from the file header, not the extension);
  neither → `InvalidDataException`; missing file → `IOException`.
- `SearchQueryComparer.FindSame(items, queryOf, query)` (step 29): first item with the same search
  (used for the open result forms).

### AppData/Search
- `SearchQuery`: all inputs of the search properties form.
  - Search string + options: `WholeWordsOnly`, `MatchCase`, `RegularExpression`,
    `FirstMatchPerFileOnly` (stops reading the current file), `ListFilesWithoutMatch`,
    `NonMatchingLines`, `OnlyInFilesOfCurrentResult`, `MatchWholeLine`, `FileNamesOnly`,
    `OnlyInColumns` + `Columns`, `OnlyInFields` + `Fields` + `FieldSeparator` (step 51; replaced the never used
    fixed-width / delimited values, which are ignored in old files),
    file date filter (`ModifiedWithinLast` value + `TimeUnit`, `ModifiedBetween` from/to).
  - File names (space separated patterns, default `*.*`) + options: `FileNamesAsRegex`,
    `SearchInsideZipArchives`, `SkipBinaryFiles`, `OnlyBinaryFiles`, `SkipByExtension` + list.
  - Folder name + options: `IncludeSubfolders` (default on), `LimitFolderDepth` + `MaxFolderDepth` (step 60), `FolderNamesAsRegex` with
    `RegularExpressionOn` (`RegexTarget.PathAndFileName` / `PathName`), `BaseNameAsRegex` + pattern,
    `SkipFolders` + list.
  - `CountFilesFirst`.
  - Enums are stored as text in JSON.
  - `CreateDefault(config)`: defaults, `CountFilesFirst` from `config.ShowProgressInPercent`.
  - `Copy()`: independent copy (JSON round trip).
- `SearchQueryComparer`: **same search = same search string, file names and folder name.**
  Options are not compared. Search string with case, file/folder names ignore case.
- Recent lists: `SearchStringList` (30 used + 15 fixed from the settings, case matters),
  `FileNamesList` (30 used + 15 fixed from the settings, ignore case),
  `FolderNameList` (40 used + 15 fixed from the settings, ignore case), `SearchQueryList` (15, `SearchQueryComparer`).
  Max counts as in the old program.
- `SearchLists`: the four lists together. `Load(store, out problems)` (never throws),
  `Save(store)` (throws `IOException` / `UnauthorizedAccessException`),
  `Remember(query, asPastQuery)` (non-empty search string / file names / folder on top of their
  lists; with `asPastQuery` also a copy of the whole query), `StartQuery(config)` (copy of the newest
  past query, else `SearchQuery.CreateDefault`).
  `ApplySettings(config)`: list limits from the settings (at start and after Settings → Save).
  `SearchStringTokens(config)` / `FileNameTokens(config)` / `FolderNameTokens(config)`: merged dropdown items.
- `SearchStringList`, `FileNamesList` and `FolderNameList` are `PinnedRecentList<string>` (token lists).
- `SearchQueryText`: `Title(query)` ("search :: files :: folder", folder over 32 characters →
  "..." + last 30), `DropDownItems(current, items, comparer)` (current value first, no duplicates),
  `HasFileNameOptions` / `HasFolderOptions` (an option differs from its default → `[+]` starts open).
- `ResultViewOptions.LimitShowToKeep()`: shown lines ≤ kept lines.
- `SearchQueryFile`: `Save(query, path)` (indented JSON with header, temp file then replace),
  `Load(path)` (throws `InvalidDataException` when the file is broken or no query file, e.g. another
  JSON file; `IOException` / `UnauthorizedAccessException` when unreadable). Extension `.json`.

### Search (namespace `GrepWinUi.Core.Search`, step 17: basic version)
- Result model (records): `SearchResult(Query, Files, FilesSearched, FoldersSearched, MatchCount,
  Duration, Cancelled, Problems)`, `FileResult(Path, Lines, ContextLines)`, `LineMatch(LineNumber, Text, Hits)`
  (line numbers from 1), `Hit(Start, Length)` (0-based, every hit of a line),
  `ContextLine(LineNumber, Text)` (step 22: non-matching line kept near a match; `ContextLines` null →
  empty list, so result files saved before step 22 still load), `KeepLines(Before, After)`,
  `SearchProgress(FilesSearched, FoldersSearched, FilesMatched, CurrentFile)`.
- `ZipFiles`, `FileSource` (step 49, "Search inside ZIP archives"): a ZIP file is a folder, path
  `d:\data\backup.zip\src\main.cs`. `ZipFiles.Split(path)` → archive (must be an existing file) and path inside;
  `IsInside` switches off Edit and Replace. `FileFinder.FindInZip` lists the files inside (filters applied to them; all
  folders, also without "Include subfolders"; damaged / password → one problem per archive; ".." paths and ZIP in ZIP left
  out). `FileSource` opens a path of either kind and keeps the last archive open; used by `SearchEngine` and
  `FileContent`. Names without UTF-8 mark are read with the OEM code page. Nothing is unpacked to disk.
- `FileFinder`: `Find(query, cancel)` (step 23; `Find(folder, fileNames, includeSubfolders, cancel)` builds
  a query) — start folders from `FolderList.Split(query.FolderName)`, filters from `FileFilter.Create(query)`
  (created at once, so an invalid RegEx throws `ArgumentException` before iterating). File names = space
  separated Win32 wildcards (`FileSystemName.MatchesWin32Expression`, case ignored, `*.*` = all, empty =
  all). Each file once (one pass per folder, all patterns checked; a `HashSet` across overlapping start
  folders), files of a folder before its subfolders, both sorted by name. Missing / unreadable folders →
  `Problems`, the search goes on. `FoldersSearched` counts. Returned paths are full paths. `SubfolderLevels` (step 60): levels below
  each start folder (0 = none, `int.MaxValue` = all), one less per subfolder; not applied inside ZIP files.
- `ResultMode` (step 24): `Of(query)` = FirstMatchOnly / NonMatchingLines / FilesWithoutMatch / FileNamesOnly;
  `NoLines`, `CountOf(file)` (hits, or lines with NonMatchingLines; `SearchResult.MatchCount` is their sum),
  `Counts(result)` ("12 matches in 3 files from 57 files searched", "… lines without match in …",
  "… files without match from …", "… files with matches from …"; used by `ResultPageHtml.Summary` and
  `SearchStatus.Done`). `SearchEngine.SearchFile(…, mode)`: found line = hit XOR NonMatchingLines (no hits
  stored then); FirstMatchOnly keeps the first found line, later found lines inside its "after" range
  become context lines, then stops reading (old program: stopped at once, no lines after);
  FilesWithoutMatch / FileNamesOnly stop at the first found line and give a `FileResult` without lines
  (FileNamesOnly like grep -l, user decision; FilesWithoutMatch wins when both are set).
  `ResultPageHtml`: column "Matches" / "Lines" / none, `LinesTitleKind(query)` ("Lines with" / "Lines
  without" / "Files without" / "Files with"), "Found no files / lines without match for …".
- `FileKind(IsBinary, Encoding)` (step 25): `Detect(first 8 KB)` in this order: byte order mark (UTF-8,
  UTF-32 LE/BE, UTF-16 LE/BE) → UTF-16 without BOM (≥ 70 % of the byte pairs have a 0 on one side, ≤ 10 %
  on the other) → a 0 byte = binary (Latin-1, each byte one char) → valid UTF-8 (strict decoder, a char
  cut at the end of the sample allowed) → `Ansi` = code page of `CultureInfo.CurrentCulture.TextInfo
  .ANSICodePage` (needs `CodePagesEncodingProvider`, registered when `Ansi` is first used; Latin-1 if not
  available). `ShowControlCharacters(line)`: control chars except tab (also 0x7F–0x9F) → '·', same length.
- `LongLines` (step 25): `MaxLength` 2000; `Cut(LineMatch)` keeps a window starting `KeepBeforeHit` (200)
  chars before the first hit, hits outside dropped, others moved, `…` at cut ends; `Cut(string)` for kept
  lines (first 2000 chars). Keeps the pages below WebView2's ~2 MB `NavigateToString` limit. A huge line
  is still read into memory once by `ReadLine`.
- `FileFilter.StartProblems(query)` (step 25): `RegexProblems` + both binary options set + (step 26)
  `FileDateFilter.Problem`; used by the dialog's Start search (message box "Search not started").
- `FileDateFilter` (step 26, new: the old program had only the controls): `Create(query, now)` only with
  `FilterByFileDate`; "Modified within last" → from `Subtract(now, N, unit)` (months / years as calendar
  units, `MinValue` before year 1), "Modified between" → from start day 00:00 to before the day after the
  end day; both → the later start and the end. `Accepts(modified)` on `File.GetLastWriteTime` (local time,
  read only when `IsActive`, in `FileFinder.FindInAll`). `FileFinder.Find(query, cancel, now)`: `now` is the
  search start (default `DateTime.Now`). `Problem(query)`: start day after end day.
- `FolderList.Split(text, folderExists)` (step 23): blanks separate, double quotes keep blanks (as the old
  `ExtractFolderListWithApostrophes`), duplicates (case ignored) dropped; a whole text with blanks that is
  an existing folder is one folder (old inputs without quotes keep working).
- `FolderRow(Path, IsSearched)` (step 47): `Create(text, recentTexts)` = current folders ticked, then last used ones up to
  `FilledRows` (10), each once; `Combine(rows)` = "Folder name" text of the ticked rows (quotes for blanks, none for a
  single existing folder).
- `FileFilter` (step 23), all case-insensitive, RegEx = `IsMatch` (part is enough), `CultureInvariant`,
  timeout `LineMatcher.RegexTimeout`:
  - `Accepts(relativeFolder, fileName)`: file names (wildcards, or one RegEx with `FileNamesAsRegex`),
    not skipped by extension (`ExtensionPatterns`: `*.exe` / `.exe` / `exe` → `*.exe`), and with
    `FolderNamesAsRegex` the new `SearchQuery.FolderNamePattern` on the path below the start folder:
    `RegexTarget.PathName` = relative folder ("" in the start folder), `PathAndFileName` = relative folder
    + file name. The start folder's own path is never matched (user decision).
  - `SkipsFolder(relativeFolder)`: "Skip folders" words as wildcards on the last name; not entered at all. With
    `SkipFoldersAsRegex` (step 59) one RegEx, skipped when it matches the last name **or** the path below the start folder
    (only the path would let `^bin$` skip just the top folder; user decision); an empty expression skips nothing.
  - `SearchesFilesIn(folder)`: "Base name as RegEx" on the folder's last name; all folders are still
    walked, only the files of non-matching folders are left out (user decision, also the start folder).
  - `RegexProblems(query)`: problems of all switched-on RegEx inputs ("Search string: …", "File names:
    …", "Folder names: …", "Base name: …"); the dialog's Start search shows them and stays open.
- `SearchStringLines(Lines, AreRegex)` (step 45, `...` of the search string): `Combine()` → (search string, regular
  expression needed): plain lines escaped, longest first, joined with "|"; one plain line stays plain; blank lines and
  duplicates dropped. `Split(searchString, regex)`: back to lines at "|" outside of brackets, plain when all parts are
  escaped text. `Problem()`: first invalid regex line. The search engine is unchanged. Limit: numbered back references
  (`\1`) in regex lines count the groups of all lines before.
- `FileNameLines` (step 46, `...` of the file names): `Split` at blanks / `Combine` with blanks (regex: "|", like
  `SearchStringLines`); ".cs" → "*.cs"; a line of words that all start with "*" or "." = several patterns, else blanks
  belong to the name and become "?".
- `SkippedFolderLines` (step 47b, `...` of Skip folders): one name per line, `CommonNames` to add, last name of a path,
  blank → "?". Regex lines (step 59) joined with "|"; `LineOf(name, regex)`: common name → `^\.git$`.
- `SkippedExtensionLines` (step 47c, `...` of Skip by extension): one per line, all written as `*.exe`
  (`FileFilter.ExtensionPatterns`), `CommonExtensions` to add, no regex. All of them implement `ILineList` (`Lines`, `AreRegex`, `Combine`, `Problem`).
- `LineParts` (step 51, "Only in columns" / "Only in fields"): `Of(line)` = start and length of the searched parts.
  Ranges `2, 4-5, 9-` (sorted, overlapping ones joined); fields with quotes as in CSV (one line only: no line break inside
  quotes), blank as separator = runs of blanks. `Problem(query)` for the dialog and `SearchEngine`.
  Text outside gets `span.NotSearched` (grey; `MarkHits(line, searched)`, computed again from the query when shown; not
  for lines cut by `LongLines`, their positions have moved). Hits have a yellow background since step 51, the current hit
  of the file view is orange. `LineMatcher.Create` wraps its matcher in a `PartsMatcher` that searches each part like a line, so search, file view and replace all use it.
- `LineMatcher` (step 21): abstract, `Find(line)` = all hits left to right, not overlapping.
  `Create(query)` picks one of two kinds (decided in step 21: regex only when asked for):
  - `PlainText(text, matchCase, wholeWords)`: `IndexOf` with `Ordinal` / `OrdinalIgnoreCase`; whole
    words = no `IsWordChar` (letter, digit, '_') directly before / after the hit (a rejected place
    retries one character further).
  - `RegularExpression(pattern, matchCase, wholeWords)`: `Regex` with `CultureInvariant`
    (+ `IgnoreCase` without Match case), whole words = `(?<!\w)(?:pattern)(?!\w)` (works for `.NET`, `C#`,
    `a|b`; old program: `\b…\b` without group), timeout `RegexTimeout` (2 s) per line. `Regex.Matches`
    moves on after a match of length 0 (`^$` gives a hit of length 0; old program looped forever).
  - `RegexError(pattern)`: problem text or null (used by the search dialog's Start search).
  - Step 24, `wholeLine` ("Match whole line", user decision: blanks around the line ignored): plain =
    `WholeLineMatcher` (trimmed line equals the text, hit = trimmed part); regex =
    `(?<=^\s*)(?:pattern)(?=\s*$)`. Whole words is not used then.
  - Test `PlainText_SameHitsAsEscapedRegex` keeps both kinds consistent (`IsWordChar` is close to `\w`,
    not equal for marks / connector punctuation other than '_').
- `SearchEngine.RunAsync(query, progress, cancel)`: `Task.Run` over `Run(...)` with a copy of the query.
  Empty search string → no search, problem "Search string is empty"; invalid regular expression →
  no search, problem "Invalid regular expression: …"; a regex timeout skips the file (problem). Files are read line by line
  (`StreamReader`) with the encoding of `FileKind.DetectFile(path)` (step 25). Unreadable file → `Problems`.
  Step 25: `Run` detects each file first; "Skip binary files" / "Only binary files" leave files out (they
  still count in `FilesSearched`); `SearchFile(…, kind)` replaces control characters of binary lines
  (`FileKind.ShowControlCharacters`) before matching and cuts long lines (`LongLines.Cut`). Progress at most every 100 ms and
  once at the end. Cancel → result so far with `Cancelled = true`, no exception.
  Step 22: `Run` / `RunAsync` / `SearchFile` take `KeepLines keep` (default none; the result form passes
  its `ViewOptions.KeepLinesBefore/After`). While reading a file the last `keep.Before` lines wait in a
  queue; a match moves them to the file's `ContextLines`, then the next `keep.After` non-matching lines
  are stored. Each line once, only for files with a match (old program: state machine with dictionaries).
- `SearchResultFile`: `Save(result, path)` (indented JSON with header, temp file then replace),
  `Load(path)` (throws `InvalidDataException` for broken files, query files or other JSON),
  `WithExtension(path)` (adds `.result.json`, replaces a plain `.json`). The result records are
  stored as they are (`System.Text.Json` fills the positional records through their constructors).
- `ResultCss` (step 18): one style sheet per pane, `FileListFileName` = `FileList.css`,
  `MatchingLinesFileName` = `MatchingLines.css`. `Load(folders, fileName)` → `CssText(Text, Source, Problem)`:
  user file → defaults file → built-in (`BuiltIn(fileName)`, constants `FileList` / `MatchingLines`);
  never throws, a file that can't be read is skipped (problem text). The Defaults files
  `src/GrepWinUi.App/Defaults/*.css` must equal the built-in texts (test, line endings ignored).
  The App reads the CSS for every page, so a changed user copy shows with the next search.
  Step 33: `Standard(folders, fileName)` (defaults file, else built-in; for "Reset to standard"),
  `SaveUser(folders, fileName, text)` (temp file + move; text equal to the standard, line ends ignored,
  removes the user copy instead, so later standard files apply again; throws IO exceptions).
- `ResultCssInfo` (step 33): fixed info for the CSS pages: `FileList` / `MatchingLines` = `CssClassInfo(Selector,
  Element, Meaning)` per selector the pages use; `Rules(css)` (simple parser: comments removed, selector lists
  split, same selector merged) and `Text(fileName, standardCss)` (selector, element, meaning, standard values or
  "(no standard rule)"). Tests keep the lists equal to the classes the generated HTML really uses.
- `ResultPageHtml` (step 18, replaces the interim `ResultListHtml`): pages with the CSS text inside
  `<style>`, after a rule `body { background: … }` (`SystemColors.Window` from the App, no WinForms in Core),
  so the CSS can override it; the standard CSS sets white like the old program (step 39; before: window grey). CSS class names from the old program:
  - `FileList(result, css, background)`: `div.HeaderFoundFiles` with h1 "Results for searched string: '…'"
    and h2 `Summary(result)`; `p.Problem` per problem; table File name / Folder / Matches
    (classes `FileName`, `Folder`, `Matches` on `th` and `td`; every column is as small as its content and
    left aligned, also columns added later; the file name
    is in a `div` with `title` = full name, cut with "…" beyond `max-width: 30em`) or `p.NotFound` "Found no matches for '…'".
  - `MatchingLines(result, view, css, background)`: `div.HeaderFoundToken` h1 "Lines with '…'"; per file
    `div.FileNameTitle` (full path), per line `div.Line` = `span.LineNumber` ("000012: ", `LineNumber(n)`,
    six digits as in the old program) + text with hits in `span.Token` (`MarkHits(line)`); or `p.NotFound`.
    Step 22: the lines come from `ShownLines(file, before, after)` (`view.ShowLinesBefore/After`): per match
    up to `before` kept lines not shown yet, the match, up to `after` kept lines before the next match;
    kept lines as `div.Line.ContextLine` (no hits); `div.Gap` before a line that doesn't follow the previous
    shown line, only when before/after > 0 (old program: `<br>` after every match line, post lines not
    cut at the next match). `MaxLines` counts all shown lines. CSS `.ContextLine` (grey), `.Gap` (0.8em).
    Step 27, view options (`ResultViewOptions`, only this pane, as in the old program): `ShowTitle` (header),
    `ShowFileNames` (`FileNameTitle`), `ShowFileContents` (all lines; off → list of paths),
    `ShowLineNumbers`; one line by `LineHtml(shown, view)`. `ShowWholeLine` off → `HitsOnly(line)`: only
    the hits, parted by `HitSeparator` " … " (old program: no separator); a line without hits and
    kept lines stay whole. `FixedFont` (new, old program: unused) → `<body class="FixedFont">`, the CSS
    sets Consolas only in `.FixedFont .Line` (Verdana otherwise). `ShowWhitespace` (step 38: on by default;
    until then `ShowDoubleBlanks`, off; the old name in saved files is ignored; old program: unused) off → `ReduceBlanks`: every run of spaces / tabs becomes one space, also the indent;
    the hits are moved to mark the same text (a hit that shrinks to nothing is dropped).
  - Step 28, clicks: file list rows carry `data-file` = index in `result.Files`, the page ends with the
    script `ResultPageScript.FileList` (only when there are files); each file in the matching lines page
    starts with id `ResultPageScript.FileId(i)` = `file-i` (on `div.FileNameTitle`, or an empty `span`
    without option File names).
  - `Hint(text, css, background)`; `Summary(result)` ("In files '…': found n matches in n files from n
    files searched in folder '…' (0.4 s)", plus " — cancelled").
  - All text HTML encoded; at most `MaxLines` (5000) lines; more (0.2.2): `p.TooManyLines` on top with the number of all
    lines and a button "Show all" (`ResultPageScript.ShowAll` posts `{"kind":"showAll"}`, `IsShowAll(json)`) →
    `MatchingLines(…, allLines: true)`, there each file is a `<section>` with `content-visibility: auto` (laid out only
    when visible; 355,000 lines in about 4 s instead of over 45 s). The file list is never cut.
  - Columns Size and Date/Time (step 42): `FileResult.Size` / `Modified` (nullable; null in older result files → empty
    cells), read by `SearchEngine` when a file is added to the result; Windows number / date format. Last change, not the
    creation time as in the old program (the file date filter uses the last change too).
- `ResultPageScript` (step 28): `FileList` script: a click on a row marks it (`tr.highlight`, other rows
  lose it; CSS rule in `FileList.css`) and posts `{"kind":"click","file":i}` (WebView2
  `chrome.webview.postMessage`). `ParseFileClick(json)` → index or null (other kind, broken JSON,
  negative / not whole number). `ScrollToFile(i)`: script that scrolls `file-i` to the top, nothing if
  it isn't on the page (e.g. cut after `MaxLines`).
- **Next / previous match and file** (step 53; old program: menu items without code): `MatchStops.Of(result, view, allLines)` counts
  the marked elements of the page per file, exactly as `ResultPageHtml.Lines` writes them (cut, reduced blanks, "Non matching
  lines" = lines). `ResultPosition(File, Match, Note)`: `MoveMatch`, `MoveFile`, `Text` (status bar info, `SearchStatus.At`).
  `ResultPageScript.ShowMatch(i, lines)` gives element i the class `Current`; `ShowFile(i)` marks the row in the file list.
  App: `ResultForm.Position.cs`; the place is kept when the page is built again (view options, Show all). File view:
  `FileViewPosition.StepHit` goes on into the next / previous file.
- **Save search result as ...** (step 54, `MainForm.Export.cs`; old program: only the two HTML entries worked, rtf removed):
  `ResultExport` = kinds, dialog filter, suggested name, `WriteText`, `WriteFileAsync` (temporary file, then replace). HTML: the
  pane pages (`FileList(withScript: false)`, `MatchingLines(allLines: true)`). PDF: `ResultPrintHtml.Page` in a
  `CoreWebView2Controller` that is never shown, `PrintToPdfAsync` (A4 in metric regions).
- **Print page** (step 50): `ResultPrintHtml.Page(result, view, printedAt)` = title, `Summary`, print time, problems,
  `ResultPageHtml.FileTable`, `ResultPageHtml.Lines` (same parts as in the panes; lines left out when there are none to
  show). Fixed style for paper, not the CSS of the panes; limit `ResultPageHtml.MaxLines` as in the pane.
- **File view** (step 40): `FileContent.Load(path, query, cancel)` reads the whole file again (`FileKind` encoding) and
  finds the hits again with `LineMatcher` (old program: stored positions); no hits for Non matching lines / List files
  without match; never throws except when cancelled, `Problem` = note (not readable, invalid / too slow RegEx, cut at
  `MaxLines` 100,000 or `MaxCharacters` 10 million). Long lines are not cut otherwise.
  `FileViewHtml.Page(content, css, background, currentHit)`: `div.Line` with `span.LineNumber` and `span.Token`, script
  `showHit(i)` moves the class `Current` and scrolls; `MaxDirectLength` = longest page for `NavigateToString`.
  `FileViewPosition(File, FileCount, Hit, HitCount)`: `MoveHit` / `MoveFile`, `Has…` for the buttons, `Text`.
  Style sheet `ResultCss.FileViewFileName` (`FileView.css`). Double click message: `ResultPageScript.ParseFileOpen`.
- `SearchScope` (step 31): `Of(query, current)` → `OnlyFiles` (paths of `current.Files` when
  `query.OnlyInFilesOfCurrentResult` and there are files, else null = folders) and `Problem`
  (`NoCurrentFilesProblem` when the option is set but there are no files: the folder is searched, as in
  the old program). `SearchEngine.Run(…, onlyFiles)`: those files in their order, each once, missing ones
  as problems ("File not found"), no folder walk and no file / folder / date filters (old program: same);
  `SearchResult.InFilesOfPreviousResult` (last record parameter, default false, so older result files load)
  → `Summary` "In the files of the previous result: found …".
- `SearchStatus` (step 19): status bar texts of one result form, record `(Title, Info, Folder, Files,
  Time, IsRunning, Percent)`. `Idle` (all empty), `Running(query, progress, elapsed, showFileNames)`
  ("Searching '…'", current file as Info only if `showFileNames`, Folder = last name of the current
  file's folder or of the search folder, Files "12 / ?"; with a known total (step 20) "12 / 57" and
  `Percent` = `PercentOf(read, all)`; while counting "Counting files for '…'" and Files = counted / ?;
  before the first report the query's `CountFilesFirst` decides), `Done(result)` ("Search done" / "Search cancelled", Info
  "154 matches in 48 files from 57 files searched", Files "57 / 57", cancelled "57 / ?"),
  `Failed(query, message, elapsed)`. Helpers `LastFolderName(folder)` (`e:\a\api_6x\` → `api_6x`, a
  drive root stays) and `TimeText(elapsed)` (`00:00:07`, hours beyond 24).

### Replace (namespace `GrepWinUi.Core.Replace`, step 32; dialog and menu: step 32b)
- Query fields (`SearchQuery`, saved with the query as in the old program): `ReplaceString` (with RegEx also
  `$1`, `${name}`, see `Replacement`), `ConfirmEachFile`, `CreateBackup` (default on), `ReplaceOriginalFile` (default on; off → `name.New.ext`),
  `UseBackupFolder` + `BackupFolder`.
- `Replacer.ReplaceAll(files, query, confirm, cancel, progress)` → `ReplaceReport(Files, Cancelled)`
  (`FilesChanged`, `HitsReplaced`, `Problems`); per file `FileReplaceOutcome(Path, Replaced, WrittenFile,
  BackupFile, Problem, Skipped)`. With `ConfirmEachFile` the `confirm` callback answers `ReplaceAnswer`
  Yes / No (skipped) / Cancel (stop); the cancel token stops between files.
- `ReplaceInFile(file, query, usedBackups)`: uses the **stored hits** of the result (old program, decided
  in step 32), never throws, leaves the file unchanged on any problem. Checks: no hits; binary file
  (`FileKind`); text can't be encoded back to the same bytes; a stored line differs from the file's line
  (file changed since the search, or the stored line was cut by `LongLines`). Keeps encoding, byte order mark
  and line ends (`SplitLines` splits like `StreamReader.ReadLine`, so line numbers fit). With
  `ReplaceOriginalFile` + `CreateBackup` first `File.Copy` to `BackupPath` (`name.ext.bk!` next to the file
  or in the backup folder, overwritten; a name used twice in one run gets `name.ext.2.bk!`), then the new
  text goes to `target.grepWinUi.tmp` and is moved over the target.
- `Replacement` (step 61): text for each hit. Marks `$1` `${1}` `${name}` `$0` `$$` only after a RegEx search; everything else is
  literal (decided: `$name` is common in PHP). The result stores no groups, so the line is searched again
  (`LineMatcher.FindWithGroups`, also for columns / fields) with the query **of the result** (`searched`), not the edited one;
  hits not found again → problem, file unchanged.
- `ReplacePreview.Of(result, replaceString)` (step 61): first line with a hit, before / after; shown in the dialog while typing.
- `ReplaceText` (step 32b): `Confirmation(query, result)` (what by what, hits and files, where the result
  and the backups go, "asked again before each file"), `FileQuestion(file)`, `Report(report, totalFiles)`
  (counts, skipped, cancelled, at most `MaxListedProblems` problems, hint "Restart search (Alt+R) shows the new
  state"), status bar `Running(searchString, done, files, elapsed)` / `Done(report, totalFiles, elapsed)`.
- Lists (in `SearchLists`, loaded and saved with the others): `ReplaceStrings` (`ReplaceStringList`) and
  `BackupFolders` (`BackupFolderList`); `RememberReplace(query)` (backup folder only with "Use backup folder").
- `CannotReplaceReason(query)`: result modes without hits (Non matching lines, List files without match,
  File names only). `ReplaceInLine(line, text)`, `NewFilePath(path)`.
- Old program differences: ANSI + CRLF for every file, backup name without extension, no check that the
  file is unchanged, no temp file.

### Other
- `AppInfo`: product name, main window title (`grepWinUi 1.2.3`).
- `MenuText.Display`: adds the `*` to menu items without a function. `MenuText.Literal`: text shown as is
  ("&" doubled), for list entries in menus.
- `FocusOrder`: tab order helpers (main inputs first).

## 5. App

### Command line (step 35, `Program.Main`, `MainForm.CommandLine.cs`)
- `Program.Main(args)`: `CommandLineParser.Parse<AppCommandLine>`; `/?` → `TextInfoForm` with
  `CommandLineHelp.Text<AppCommandLine>()`, then the program ends; errors → one message, the command line is not
  used (normal start). Else the result goes to `MainForm`.
- `OnFirstShown`: `CommandLineMapping.Reopen` decides the reopen; with work → `RunCommandLineAsync` instead of
  the normal start actions (the reopen option is read through the option table first). Run state `CommandLineRun`
  (`CommandLineTarget` from `SearchQuery.CreateDefault` + copy of the view settings, form of the last Search).
  **Command table** `CommandTable()`: command name → `CommandHandler(run, value, depth)` (file values already full
  paths); a command without a line → "No handler" message. A new command = `[Command]` in `AppCommandLine` + one
  table line + its method. `RunLineAsync`: option table onto the target, then commands in order via the table:
  Search (`CreateResultForm` + awaited `RunSearchAsync`), Replace (`ConfirmAndReplaceAsync`, shared with the
  menu), SaveResult (`SearchResultFile.Save`, remembered as recent file), CmdFile (all lines parsed first; errors →
  nothing of the file runs; relative names from the file's folder; files of a line opened after its commands).
  OpenQuery (step 62b): `CommandLineTarget.OpenQuery` replaces the query, then the options of the same line (`run.Items`) are
  applied again, so they win over the file; options of earlier lines of a command file do not. Not used by a Search or
  SaveQuery (`HasUnusedQuery`) → new form + dialog at the end (not with `/CloseAfterCommandsDone`). SaveQuery saves the query so
  far, an existing file is overwritten (as SaveResult). Both: ".json" added to a name without extension.
  SaveText … SavePdf (step 63): `ExportCommandAsync` → `SaveExportAsync`, shared with File → Save search result as ...
  (returns the problem; the menu and the command line show it their own way).
  A problem → message, the remaining commands stop. Top level: options without command → new form + dialog;
  then the file words (`OpenSearchFile`, shared with Last used search files); `/CloseAfterCommandsDone` →
  `Close()` without saving the reopen windows (`_closedByCommandLine`).

- Options → Command line search parameters (step 36): `CommandLineInfoForm.For<AppCommandLine>()`: `ListView`
  with groups Options / Commands, columns Name, Parameter, Description, the syntax note on top, Close.
  Old program: menu item without function.

### Program start
`Program.Main` loads `AppConfig`, the `SearchLists` (shows problem texts if any), `LastUsedFiles` and
`RecentFilesList`, and runs `MainForm`.
When `MainForm` is first shown (`OnFirstShown`), it reopens the result forms of the last exit
(`MainForm.Reopen.cs`, step 30): `ReopenLastSearches()` loads `ReopenSearches`, opens
`ToOpen(Config.ReopenLastSearchesOnStart, Config.ShowLastResultOnStart)` with `CreateResultForm(query, view)`
and `ShowResultAsync(result)` (no search; an unreadable result file → the form shows only its query) and
activates the form that was active (returns it, or the last opened one). Nothing reopened → a new result form
with `lists.StartQuery(config)`. Then `StartActions.Decide(config, reopened, searchString)` (Core,
`AppData/Config/StartAction.cs`, step 30b): "Repeat last search" with a search string → `RunSearchAsync` on
that form at once (no dialog; the query is not added to the past queries again); else `OpenDialog` (a new
form always, a reopened one only with "Open search form") or `None`.
On exit (`OnFormClosing`, only with "Reopen last open searches" or "Show last search result"):
`SaveOpenSearches()` → `ReopenSearches.WriteWindows(%AppData%\GrepWinUi\Reopen, …)` + `ReopenSearches.json`;
problems are ignored.

### MainForm (MDI container)
- `NewSearch()` (File → New search query, Ctrl+N): `OpenResultForm(lists.StartQuery(config))`. Ctrl+N in the file view:
  `FileViewForm.StartNewSearch` (menu item of the owner); in the search properties dialog: like Exit, then `NewSearch`
  (`NewSearchRequested`). Ctrl+W there: like Cancel.
- `OpenResultForm(query)`: new `ResultForm` with the query and a copy of `config.ResultView`,
  then the search properties dialog over it.
- `OpenSearchQuery()` (File → Open search query, Ctrl+O): query file → `OpenQuery(query)`.
- **Same search already open** (step 29, `FormWithSameSearch(query)` = `SearchQueryComparer.FindSame` over
  the open result forms): `OpenQuery(query)` and `ShowResult(result)` use that form instead of a new one:
  a running search is stopped, the form gets the opened query (`ApplySearch`, its view options stay) and is
  activated; a query keeps the shown result and opens the dialog, a result is shown with `ShowResultAsync`.
  Old program: closed the form and opened a new one, compared search string, file names and some options.
  Load search query is unchanged (always the active form).
- File → Last used search files (step 29, `MainForm.RecentFiles.cs`): menu item `MainMenu.RecentFilesName`,
  filled on `DropDownOpening` (full paths, "(empty)" without files). Click → `OpenRecentFile(path)`:
  missing file → message and removed from the list (old program: nothing happened);
  `SearchFileLoader.Load` → `ShowResult` or `OpenQuery`. `RememberQueryFile` / `RememberResultFile`
  (Save / Open / Load search query, Save / Open search result, menu) also put the file on top of the list
  and save `RecentFiles.json` (problems ignored).
- File → Last used search queries (step 29b, same file): menu item `MainMenu.RecentQueriesName`, filled on
  `DropDownOpening` from `SearchQueryList` (past queries, newest on top), text `SearchQueryText.Title(query)`.
  Click → `OpenQuery(query.Copy())` (form with the same search or a new one, then the dialog; old program:
  new empty form, no dialog, no search). Both submenus use `FillListMenu` with `MenuText.Literal`
  (doubles "&", else WinForms hides it as access key mark).
- `LoadSearchQuery()` (File → Load search query): query file → `form.ApplySearch(query, form.ViewOptions)`
  on the active result form (line counts stay), then the dialog; without one like Open.
- `CloseSearches(scope)` (step 52, `MainForm.Close.cs`; File → Close search view, Ctrl+W / Close All
  searches / Close All but this search): `CloseChoice.Of(open, active, CloseScope)` (Core) = windows to close, as a copy (old
  program: closed while going through `OpenForms`). The file view is no MDI child (`Show(owner)`); it closes with
  its result form, Ctrl+W in it closes only itself (`FileViewForm.ProcessCmdKey`). `ResultForm.OnFormClosing` asks while a replace runs (any way of
  closing, also program exit; not at Windows shutdown).
- `PrintResult()` (step 50, File → Print result, Ctrl+P; `MainForm.Print.cs`): `PrintForm` shows
  `ResultPrintHtml.Page(...)` and calls `ShowPrintUI` (browser dialog). It does not close by itself, so a running print job
  isn't cut off. `PageLoader` (shared with `FileViewForm`) shows long pages through a temporary file.
- `OpenSearchResult()` / `SaveSearchResult()` (File → Open / Save search result, in
  `MainForm.ResultFiles.cs`): Open loads a `*.result.json` with `ShowResult(result)` into a new result form
  (or the form with the same search; no dialog, no search);
  Save writes the active form's `Result` (greyed out without one; `ResultForm.ResultChanged` updates
  the menu). Both remember the file with `LastUsedFiles.RememberResultFile` (shared start folder).
- `RestartSearch()` (Search → Restart search, F5 or Alt+R, step 31): active form → `RunSearchAsync` without dialog
  (past queries unchanged); without one → `NewSearch()`.
- `SearchInFiles()` (Search → Search in Files, step 31, `MainMenu.SearchInFilesName`, enabled only when the
  active form's result has files, set in `UpdateMenuState`): `ShowSearchProperties(form, copy of the query
  with OnlyInFilesOfCurrentResult = true)`; the tick is kept only on Exit / Start search (old program: set
  before the dialog, kept on Cancel; without a form a message + New search).
- `Replace()` / `ReplaceAsync()` (Search → Replace, step 32b, `MainForm.Replace.cs`, `MainMenu.ReplaceName`,
  enabled when the active form has a result with files and nothing runs): `Replacer.CannotReplaceReason`
  → message; `ReplacePropertiesForm` (search string read-only, replace string with recent list, Confirm each
  file, Replace original file, Create backup, Use backup folder + folder with recent list and "..."; Replace /
  Exit / Cancel) → Exit and Replace keep the values in the form's query (`ApplySearch`) and the lists; Replace
  → `ReplaceText.Confirmation` (Yes / No, default No) → `RunReplaceAsync` with `AskFile` (Yes / No / Cancel
  on the UI thread via `Invoke`) → report box. Old program: no confirmation, no report.
- `SaveSearchQuery()` (File → Save search query, Alt+S): active form's `Query` → file.
  Greyed out without an active result form (`UpdateMenuState` on `MdiChildActivate` and after a
  result form closes).
- File dialogs: filter `SearchQueryFile.DialogFilter`, start in `LastUsedFiles.FileDialogFolder(appFolder)`
  (folder of `LastUsedFile` = last saved / opened / loaded file of any kind, at the beginning
  `%AppData%\GrepWinUi` from `ObjectStore.Folders.UserFolder`, created if missing; the search results
  will use the same folder). After save/open/load: `RememberSearchQueryFile`
  and save `LastUsed.json` (errors ignored: only a start folder). A broken file → warning box.
- `ShowSearchProperties(form)`: dialog with the form's `Query`, `ViewOptions` and the lists.
  On OK: `form.ApplySearch(...)`, `lists.Remember(...)`, `lists.Save(...)` (warning box on error).
- `EditSearch()` (Search → Search, Ctrl+F): dialog over the active result form; without one → `NewSearch()`.
- `OpenSettings()` (Options → Settings): `SettingsForm` on a copy; saves on OK, then
  `lists.ApplySettings(Config)`.
- `EditSearchStringTokens()`, `EditFileNameTokens()`, `EditFolderNameTokens()` (Options → Search string /
  File name / Folder name token) all call `EditTokenList(title, list, comparer, getOptions, setOptions)`:
  `TokenListForm` with `list.EditRows(pre, first)` and the list's `TokenListOptions`; Exit → settings
  into `Config.json`, `ApplySettings`, `ReplaceAll(rows)`, save the lists.
- Windows menu arranges the MDI children; File → Exit closes.

### Test search string (step 57)
- Core `SearchTest.Run(query, text)`: line by line with `LineMatcher.FindWithGroups` (same `Regex` as `Find`), at most 1000 hits;
  problems (not valid, timeout) in `SearchTestResult.Problem`. `CopySearchString`: search string and its four options.
  `Start`: active search and kept text, or without a text the example (`SearchTestExample.txt`, embedded, from Joomla).
- App `SearchTestForm` (not modal, one window, `MainForm.SearchTest.cs`): tests 200 ms after the last change in the background.
  `SampleTextBox` marks the hits through the text object model of the RichEdit control (`ITextDocument`), so cursor, scroll
  position and undo stay; pastes plain text. Old program: `doc/netGrepWin/searchTest.code.md` (two windows, Load / Save slots).

### Help menu (step 56)
- Core `Help/`: `HelpHtml.FromMarkdown` (package Markdig, only heading ids and tables switched on, HTML in the text is shown as
  text; links to the headings on top), `RegexReference` (tables; a test runs every example, the page marks the hits with
  `LineMatcher`), `InfoText`.
- App `Help/`: `HelpPageForm` (WebView2, one window per page, web links open in the normal browser through `WebLink`), `InfoForm`;
  opened by `MainForm.Help.cs`. Title bar icon: `AppIcon.Shared`, set in every window with a sizable frame (also in new ones). `README.md` is embedded in the exe, so it always fits the version.
- F1 in modal dialogs (steps 68–70): the dialog derives from `DialogWithHelp` with its section (`HelpSections`, a test checks the headings
  exist); who opens it sets `ShowHelp` (`MainForm.ShowHelpSection`; a dialog passes it on to its own dialogs) →
  `HelpPageForm.ShowFromDialog`. A modal dialog disables all open windows, so a help window opened before is enabled again;
  closing the help activates the dialog, or the one below it. `SearchTestForm` (not modal): F1 opens RegEx Info.
  `FileViewForm` (not modal): F1 in its `KeyAction` calls the same `ShowHelpSection`.
- Images in the README: Markdown only (no `<img>`), PNG in its final size (`doc/images/`). Each is also an `EmbeddedResource` in the
  App `.csproj` with its README path as `LogicalName`; `FromMarkdown` writes it into the page as `data:` address.
  Screenshots: `name-small.png` (300 px wide, embedded) links to the full `name.png` on GitHub (not embedded).
- `THIRD-PARTY-NOTICES.txt` (licenses of Markdig and WebView2) is copied next to the exe. Add new packages there.
- Old program: "Info" and a RegEx page copied from Microsoft (not taken over); Contents / Index / Search had no function.

### Copy search as command line (step 62)
- `CommandLineWriter` (lib_CommandLine): `Option(name, value)`, `Quote` (rules of `CommandLineSplitter` / Windows; a value with
  its own outer quotes gets one more pair, because the parser takes one off), `ForBatchFile` (`%` doubled; a word with a quote
  inside gets `^` before each special character, because cmd doesn't know `\"`).
- `CommandLineText` (Core): `Words(query, view, start)`: options that differ from the start values of a command line run
  (`NewCommandLineTarget`), without those whose owner is off (`BelongsTo`), then `Search`. Fields are read **by name**, not
  with a second direction in the option table: names are equal anyway (test), so a new option needs no extra line.
- Program = full path of the running file (`Environment.ProcessPath`); the program file is `grepWinUi.exe`.

### Last menu items (step 58)
- View → Matches in selected file: `ResultForm.OnlySelectedFile` (per window, not saved). The page holds one file
  (`MatchingLines(onlyFile)`, all its lines), `_pageFile` = its index; another file → page built again, `ShowPosition` runs when it
  is loaded. Match numbers stay those of the whole result; `MatchStops.IndexOnPage` gives the element on the page.
- View → File view (F4) = `OpenSelectedFile`; Tools → Copy search description = `SearchQueryText.Description` (a test checks that each
  option is named; old program: "Copy search ID" with short codes like `WwMc`); Help → Report a problem = `InfoText.ProblemUrl`.
- No item has a `*` now; `MenuText.Display` still adds it to new items without a handler.

### MainMenu
- Built in code from the screenshots (`*Menu.png`). Handlers come in `MainMenuActions`.
- File → "Load search query" is new (not in the old program).
- Items the main window must find get a name (`Named(...)`, e.g. `MainMenu.SaveSearchQueryName`).
- Items without a handler get `*` automatically (`MenuText`).
- Keys (step 52): F5, Ctrl+H, Ctrl+S, Ctrl+Shift+W, Ctrl+Shift+F; second key of an item in `Tag` (`WithSecondKey`, Alt+R beside
  F5) and Esc (only a running search, not a replace) in `MainForm.ProcessCmdKey`. `FindShortcut` also finds greyed out
  items, so their keys don't reach the browser in the pane (Ctrl+S = save page, F5 = reload).
- `HideWindowIcon` (step 43): hides the icon a maximized result window puts to the left of File.

### MainStatusBar
Fields Title, Info, Working (progress bar), Folder, Files, Time (see "UI spec: status bar" in CLAUDE.md).
`ShowStatus(SearchStatus)` writes "Title: …" etc.; Working while `IsRunning`: `Percent` as a normal bar
when known, else a marquee; empty when not running.
`MainForm.UpdateStatusBar()` shows the status of the active result form (`SearchStatus.Idle` without
one); called on `MdiChildActivate`, after a form is closed and on the active form's `StatusChanged`.

### Options/SettingsForm
- Page "Editor" (step 65, `EditorPage`): `AppConfig.Editor` (`EditorOptions`: Name = `Automatic`, a known name or `Other`; Program and
  Arguments count for `Other` only). `ExternalEditor.For` picks it, a chosen editor that is missing is reported, not replaced.
  The forms get a `Func<ExternalEditor>`, so a change counts at once. `OptionsPage.Check()` runs for all pages before anything is saved.
Page list on the left (`OptionsPage` subclasses): Search result view, While searching, On start of
program, Search string token, File name token, Folder name token. Works on `AppConfig.Copy()`;
`Result` is set on Save.
- `TokenListPage(title, select)`: the four `TokenListOptions` numbers of one list; reused for the
  file name and folder name token pages.

### Options/CssPage (step 33)
- Settings pages "File list CSS", "Matching lines CSS" and "File view CSS" (step 40): `TextBox` editor (monospace, no wrap, tabs),
  a line telling whether the user copy or the standard is shown (and its path), "Reset to standard"
  (puts `ResultCss.Standard` into the editor), "Classes and standard values..." (`TextInfoForm`: read-only
  window with `ResultCssInfo.Text` for the standard style sheet). `OptionsPage.SaveFiles()` (new, virtual, problem text or null):
  writes with `ResultCss.SaveUser` only when the text was changed. `SettingsForm(config, cssFolders)` calls it on
  Save; a problem keeps the dialog open. After Save `MainForm` calls `ResultForm.ShowPagesAgainAsync()` for all
  result forms (both panes again from the shown result, no search).

### Options/TokenListForm (token list dialog)
- `TokenListForm(title, rows, comparer, options)`: two `ListBox`es, **Standard entries** (used,
  newest first) on top and **Pre entries** (fixed) below, each about half the height. Only one entry
  is selected at a time (selecting in one list clears the other). **To pre ↓** / **To standard ↑**
  move the selected entry to the top of the other list; "New entry" + **Add** puts it on top of the
  standard entries (an existing equal entry is only selected). **Move up** / **Move down** /
  **Delete selected** work on the selected list. Bottom right: group "List settings" with the four
  `TokenListOptions` numbers. **Exit** sets `Rows` (standard rows, then pre rows, each in list order)
  and `Options`; **Cancel** (Esc) discards. Reused for file name and folder name tokens.
- Wording in the UI: "standard entries" = used items (`Items`), "pre entries" = fixed items (`Fixed`).
- `MainForm.EditTokenList(...)`: on Exit the options go into the list's section of the config
  (`Config.json` saved, same values as the Settings page), then `ApplySettings`, `ReplaceAll(rows)`,
  lists saved.

### Results/ResultForm (MDI child)
- Pages of any length (0.2.2): each pane has a `PageLoader`, because `NavigateToString` fails above about 2 MB (before,
  a result with thousands of files stayed at "Searching …"). A page that can't be shown: reason in the pane and in
  the status bar (`SearchStatus.NotShown`). "Show all" lasts until the next search; that page is built in the background.
- Header line `ViewOptionsBar` (pre/post lines + view checkboxes), file list pane on top,
  matching lines pane below (two WebView2 in a `SplitContainer`).
- Own `Query` and `ViewOptions` (copy of the settings). `ApplySearch(query, view)` takes over the
  dialog's values. Window title `[n] ` + `SearchQueryText.Title(Query)`.
- `ViewOptionsBar.Bind(view)`: shows the values and writes every change back into `view`
  (a `_loading` flag stops write-back while loading). Pre/post maximum = keep values.
  `ViewChanged` after each write-back: `ResultForm.ShowMatchingLinesAgainAsync()` builds only the
  matching lines pane again from `Result` (no search; nothing while searching). `ApplySearch` does the
  same when the dialog changed the show values.
- `InitPanesAsync()` (on `Load`, kept as `_panesReady`): starts both WebView2 panes with the shared
  environment and shows a hint ("No search yet …"); a missing WebView2 runtime → message box.
- `Result` (last finished or loaded result, null while searching) and `ResultChanged`;
  `ShowResultAsync(result)` shows a saved result without searching.
- `RunSearchAsync(showFileNames)`: cancels a running search of this form, shows "Searching …", awaits
  `SearchEngine.RunAsync(Query, progress, …)` and shows `ResultPageHtml.FileList` / `MatchingLines` with the CSS
  from `ResultCss.Load(cssFolders, …)` (`cssFolders` = `ObjectStore.Folders`, passed in by `MainForm`).
  Never throws (an unexpected error is shown in the pane); a newer search wins; closing the form cancels
  the search. Called by `MainForm.ShowSearchProperties` after Start search (fire and forget).
- `Status` / `StatusChanged` (step 19): `SearchStatus` of this form. While searching it is updated on
  each progress report (`Progress<T>` created on the UI thread, at most every 100 ms) and by a 250 ms
  WinForms timer (time); at the end `SearchStatus.Done` / `Failed`; `ShowResultAsync` sets `Done(result)`.
  `showFileNames` comes from Settings "Show file names in status bar" at search start.
- `IsSearching` / `CancelSearch()` (step 18): Search → Cancel Search stops the running search; the engine
  returns what it found so far (`Cancelled = true`) and the panes show it, marked "cancelled".
  `ResultChanged` is raised at search start and end, so `MainForm.UpdateMenuState` enables
  Search → Cancel Search (`MainMenu.CancelSearchName`) only while the active form searches.
- **Replace** (step 32b): `RunReplaceAsync(query, confirm)` → `Replacer.ReplaceAll` on a background thread
  with the stored hits of `Result` and the replace options of `query`; `IsReplacing`, status bar via
  `ReplaceText.Running` / `Done` (timer like the search), `CancelSearch` also stops the replace (after the
  current file), closing the form too. `Result` and the panes stay (no new search); `RunSearchAsync` does
  nothing while replacing.
- **Search in found files** (step 31): `RunSearchAsync` takes `SearchScope.Of(Query, Result)` at its start
  (before `Result` is cleared), passes `OnlyFiles` to the engine and puts `Problem` first in the result's
  problems; the "Searching …" hint names "the files of the previous result".
- **Click on a file** (step 28): `OnFileListMessage` (`WebMessageReceived` of the file list pane) →
  `ResultPageScript.ParseFileClick` → `ExecuteScriptAsync(ScrollToFile(i))` on the matching lines pane.
  The file list page is not built again on view changes, so the marked row stays.
- **Double click on a file** (step 40): `OpenFileView(i)` → `FileViewForm` (owned by the main window, one per result
  form, used again; closed with the result form). `ShowFile(result, i)` loads in the background (a newer call wins) and
  keeps that result, also when the form searches again. Pages above `MaxDirectLength` go through
  `%TEMP%\GrepWinUi\FileView_<guid>.html` (deleted on close). `ShowAgain()` after a CSS change.
  Edit: `ExternalEditor` (Core: `Standard` list, `FirstExisting`, `For(config.Editor)`, `ArgumentsFor` with `{file}` / `{line}`) at
  `FileContent.LineOfHit`; started by `EditorStarter.Open` (App), shared with the right click menu. Buttons are disabled at
  the first / last hit and file (old program: "End of file reached. Press again …").
- **Right click on a file** (steps 40b and 44): `OnFileListMenu` (`ContextMenuRequested` of the file list pane) asks the page
  for the clicked row (`ResultPageScript.GetMenuFile` / `ParseMenuFile`) and replaces the browser's menu items: File view,
  Edit (`FileResult.FirstLineNumber()`), `FileCopyEntry.All`. Beside the rows the browser's menu stays. A WinForms menu
  was not used: it doesn't close on a click inside a WebView2. The editor is not the
  Windows standard program (it would run a `.bat` or `.exe`).
- **Select all** (step 55, `ResultForm.Select.cs`): the focused text box, else the pane with the focus
  (`ResultPageScript.SelectAll`), so Ctrl+C copies from it. A click into a WebView2 page changes neither `ActiveControl` nor raises
  `Enter` when the focus was in the other pane or a field: ask `ContainsFocus`.
- **Copy file/folder names** (step 55): `CopyNamesForm` with `FileNameList.Create(paths, kind, withDuplicates)` (Core; whole names
  compared, case ignored; old program: `doc/netGrepWin/copyNames.code.md`). `ClipboardText.Copy` is shared with the right click menu.
- **Keys in the WebView2 panes:** the WinForms WebView2 control only raises its own `KeyDown` for
  shortcut keys and doesn't pass them to the window, so the main menu never sees them (Ctrl+F would
  open the browser's find bar). `OnPaneKeyDown` looks the key up with `MainMenu.FindShortcut`
  (items without `*` only, so e.g. Ctrl+A still selects text in the pane), marks it handled,
  and later (`BeginInvoke`, the item may open a modal dialog) activates this form and runs the item.

### Search/SearchPropertiesForm (modal dialog)
- Opened with `ShowDialog(resultForm)`, centered over the result form.
- Constructor `(query, view, lists)`: works on copies; `LoadFrom` / `SaveTo` map every control to
  `SearchQuery` / `ResultViewOptions`. After OK: `Query`, `ViewOptions`, `StartSearchRequested`.
- Dropdowns: current value first, then the list items. Show ≤ keep (`Maximum` follows keep).
- Layout (built in code, `SearchFormControls` helpers):
  green title bar; sections **Search string**, **File names**, **Folder name**, each with a bold
  title, a `[+]` toggle for its options, a combo box and a `...` button; then
  "Count files first (progress in %)", the lines before/after a match (show / keep),
  and the buttons Cancel, Start search, Exit.
- Search string options: four columns (3 × 4 checkboxes); the inputs of only in columns / only in
  fields / file date open on lines of their own below them, only when ticked. Always open at start; the other sections start open only
  when one of their options differs from its default.
- File names options: three columns, skip-by-extension list below.
- Folder options: two columns; the "Regular expression on:" line (path and file name / path name)
  directly below "Folder names as RegEx".
- Resizable: title bar, combo boxes and buttons follow the width; opening a section grows the
  dialog up to the screen height; scroll bars when smaller than the content.
- Tab order: `ProcessDialogKey` handles Tab / Shift+Tab with `TabOrder()` =
  `FocusOrder.FirstThenRest(inputs in layout order, [search string, file names, folder name])`,
  only visible and enabled inputs (`FocusOrder` in Core, tested). The three combo boxes sit in
  different sections, so normal `TabIndex` values can't give this order.
- Cancel (Esc) discards; Exit and Start search (Enter) keep the values; Start search also sets
  `StartSearchRequested` and the main window then starts the search. `...` of the search string and
  the file names open `LinesForm` (steps 45, 46; texts and functions per input: `LinesFormContent`), the one of the
  folder name `FolderListForm` (step 47: tick, path, folder dialog per row, drag & drop; always one empty row), the one of
  Skip folders and Skip by extension `LinesForm` again (steps 47b, 47c).
- All parameters work since step 51. "Only in columns" and "Only in fields" untick each other (`OnlyOneOf`).
- **`NoEffect(...)`**: parameter names without effect are struck through; remove it in the step
  that makes the parameter work.

## 6. Behaviour decisions

- **Search form opening** (old program: the dialog always belongs to a result form):
  - Search → Search: active result form, else a new one.
  - File → New and program start without a result form: new empty result form with the dialog.
  - Last forms reopened on start (step 30): the dialog opens for the last active result form if
    Settings "Open search form" is set.
  - Search in Files (step 31) = Search with "Only in files of current result" ticked.
- **Dialog buttons** (as in the old program): Exit writes back and puts search string, file names
  and folder on top of their lists; Start search (Enter) does the same and also adds the whole query
  to the past queries and starts the search; Cancel (Esc) discards. Lists are saved after each OK.
- **New result form** starts with a copy of the newest past query (old program: last used query),
  else the defaults.
- **Skip binary files / Only binary files** stay independent checkboxes (decided in step 14).
- **Query files** (step 15): own JSON format with a header, extension `.json`. Open → new result form,
  Load → replaces the active form's query; both open the search properties dialog. Save is greyed
  out without an active result form (old program: did nothing). Opening a query file does not
  add it to the past queries; the file goes on top of the last used files list
  (File → Last used search files, step 29).
- **Line counts** are not part of `SearchQuery`. They live in the result form's `ViewOptions`
  (copied from the settings when the form is created). The dialog's show/keep values and the
  header line's pre/post lines edit the same values. Shown lines can't exceed kept lines (as in the old program).
  Keep values act on the next search; show values only change the view (step 22).
- **Count files first** starts with the Settings value and can be changed per search.
  Step 20 (new, the old program had only an unused checkbox): `SearchEngine` first collects all found
  files in a list (`CountFiles`, progress with `Counting = true` and the files counted so far in
  `TotalFiles`), then searches that list (no second folder walk) with `TotalFiles` = all files.
  Without it one single pass, `TotalFiles` null. A cancelled search shows Files "n / ?" at the end
  (the result has no total; would need a field in `*.result.json`).
- **Reopen on start** (step 30): "Reopen last open searches" is on by default (old program: off; it then
  always showed the last result). Windows are saved only when one of the two options is on; old window files
  are replaced. Each window keeps its own query and view options. Two windows with the same search both
  come back (no merging). Old program: maximized a single form; not done.
- **Repeat last search** (step 30b): wins over "Open search form"; searches the active reopened form again
  (old program: only a new form, reopened forms were never searched again). An empty search string → as
  without the option (dialog / nothing).
- **Same search** = same search string + file names + folder name: the user only sees an
  abbreviation in the list, so variants with other options can't be told apart; the newest
  options replace the older entry.
- **`[+]`**: search string section always open; file names and folder sections open when one of
  their options differs from its default (as in the old program).
- **Search engine** (step 17): runs on a background thread (old program: UI thread, window froze);
  a file matching several patterns is searched once (old: once per pattern); inaccessible folders
  and unreadable files are noted and skipped (old: exception / message box); empty search string →
  no search (old: matched every line); encoding per file (step 25; old: ANSI code page for all files,
  BOM only); binary files detected (old: read like text).
- **Main window toolbar** (step 6): the old program's "Ctrl Shift F6" toolbar is left out on purpose.
- **Status bar** (step 19): one status bar in the main window showing the active result form's status
  (old: one per result form). Folder = last name of the folder being read (old: folder count);
  Files = read / all, "?" for all until files are counted first (step 20); Time = `hh:mm:ss`
  (old: `s7.123` at the end only).

## 7. Still to build (from the old program description)

Taken from `netGrepWin.code.md`; details per step in the roadmap.

- **File menu:** Open (select from last search queries), close this / all / all but this.
- **MDI commands and keys** act on the active result form.
- **Lists** are saved on each change.
- **Result form:**
  - Matching lines: styling details compared with the old program are open (font size 9pt vs. 8pt).
- **Old drawbacks to avoid:** UI freezes while searching (→ async), results lost after a popup
  question, admin rights for config (→ `%AppData%`).

## 8. Finished roadmap steps 1–60

"Step n" in the docs and code comments means these numbers. Finished steps are
removed from the roadmap in CLAUDE.md; the open ones are listed there.

| Step | Topic |
|---|---|
| 1–4 | Toolchain (C# WinForms, .NET 10, VS Code), SDK, VS Code extension, planning |
| 5 | Skeleton: solution, projects, empty window |
| 6 | Main MDI window: menus and status bar layout |
| 7 | `lib_SaveAndLoad` |
| 8 | Config model and standard data file |
| 9 | Settings dialog |
| 10 | `lib_RecentList` |
| 11 | Result form layout |
| 12 | Result form with two WebView2 panes |
| 13a / 13b | Search properties form (layout) / `SearchQuery` model and lists |
| 14 | Search form connected with the model |
| 15 | Save / open / load search query files |
| 16 / 16b / 16c | Token lists: search string / file name / folder name |
| 17 | Basic search engine; afterwards also save / open search result |
| 18 | Result HTML and CSS files, Cancel Search |
| 19 | Status bar fields while searching |
| 20 | Count files first (progress in %) |
| 21 | Match case, Whole words only, Regular expression |
| 22 | Lines before / after a match |
| 23 | File and folder filters |
| 24 | Result modes |
| 25 | Binary files and encodings |
| 26 | Filter by file date |
| 27 | Result view options |
| 28 | Click on a file in the file list |
| 29 / 29b | Last used search files, same search already open / Last used search queries |
| 30 / 30b | Reopen the last forms on start / Repeat last search on start |

Steps 31–60 with their decisions:

- **31:** Search in found files ("Only in files of current result", Search → Search in Files),
  "search again" key (Search → Restart search)
- **32:** Replace, Core part: query fields, `Replacer` (stored hits as in the old program, checks that the
  file is unchanged, keeps encoding and line ends, backup, temp file), tests; no UI
- **32b:** Replace, UI part: Search → Replace dialog (replace string with recent list, options, backup folder
  with recent list and "..."), one confirmation before writing, "Confirm each file" Yes / No / Cancel,
  runs in the background with status bar progress and Cancel Search, report at the end; no new search
- **33:** Settings: two pages "File list CSS" and "Matching lines CSS", each with a text editor
  control (fixed font) for its CSS file; Save writes the user copy, "Reset to standard"
  reloads the Defaults file
- **34:** `lib_CommandLine` library for command line parsing (program only defines its items)
- **35:** Command line
- **36:** Options menu: "Command line search parameters" (list of all options with parameter and all commands)
- **37:** Discuss int input from commandline for keep variable: how does the conversion from string to
  integer happen, for example: KeepLinesAfter. Done: `CommandLineParser.Convert` (`int.TryParse` for
  `int?` properties); decided: no range check
- **38:** Double blanks: Name it Whitespace and select at start
- **39:** Background color for both WebView2 like in old app
- **40:** File view (double click on a file in the file list): read-only window with the whole file (option A),
  line numbers, hits highlighted, `<` `>` previous / next hit, `<<` `>>` previous / next file, Edit (first
  existing of Notepad++, VS Code, Notepad, at the current hit), Exit at the right edge; own style
  sheet `FileView.css` with a Settings page
- **40b:** Right click on a file in the file list: File view, Edit (same editor as in the file view, at the first found
  line), copy entries of step 44; decided: one automatic editor, no Settings page
- **41:** Separator line after Menu - "Settings" and before "Command line search parameter"
- **42:** Time and size of file (columns Size and Date/Time in the file list; last change, not creation time)
- **43:** No icon on left of File menu (icon of a maximized result window)
- **44:** Right click in filename top: offer copy filename, path, complete path (done with 40b)
- **45:** Search string select button "[...]": window "Search for several strings" (one per line, combined with "|" into a
  regular expression; old project: button without code, unused form "One token per line")
- **46:** File names select button "[...]": window "File names" (one pattern per line, list of the last file names inputs;
  shared `LinesForm` with step 45; old project: text box "One file type per line")
- **47:** Folder name select button "[...]": window "Folders to search", one folder per row (ticked = searched, last used
  ones up to 10 rows, one empty row), each with a folder dialog button; drag & drop, missing folders red
- **47b:** Skip folders select button "[...]": same window as for the file names (`LinesForm`), one name per line, common
  names to add (`.git`, `.vs`, `.svn`, `bin`, `obj`, `node_modules`, `packages`); old project: hidden, no function
- **47c:** Skip by extension select button "[...]": same window, common endings to add (`*.exe`, `*.dll`, `*.zip`, …)
- **48:** Add Installer: Inno Setup, for the current user only, .NET included; `build\create_install.bat`, script
  `installer\grepWinUi.iss`
- **49:** Inside ZIP search: a ZIP file is searched like a folder (`x.zip\src\a.cs`), also file view and "only in files of
  current result"; no Edit, no Replace, no ZIP in ZIP, no Office files; old project: disabled checkbox
- **50:** Printing results: File → Print result... (Ctrl+P), file list and matching lines on one page for paper, print dialog
  of WebView2 (preview, PDF); old project: two menu entries without code
- **51:** fixed-width/delimited field search: "Only in columns" (`10-20, 35-`) and "Only in fields" (`2, 4-5` with separator,
  quotes as in CSV); old project: inputs without function. No field names from the first line (decided)
- **52:** File menu: Close search view (Ctrl+W), Close All searches, Close All but this search; question while a replace runs;
  keys Ctrl+N everywhere, F5, Ctrl+H, Ctrl+S, Ctrl+Shift+W, Ctrl+Shift+F, Esc
- **53:** View menu for the result window: Previous / Next match (Shift+F3 / F3), Previous / Next File (Ctrl+Shift+F3 / Ctrl+F3),
  also in the file view
- **54:** File → Save search result as ...: text, file list HTML, matching lines HTML, PDF; rtf removed
- **55:** Search → Select all (pane used last or input field) and Tools → Copy file/folder names to clipboard (window with
  preview, four kinds of names)
- **56:** Help menu: Help (F1, README as page, package Markdig), RegEx Info (own reference; Tools → Reference removed), Info...
- **57:** Tools → Test search string: hits and groups in a sample text while typing (one window instead of Test Text Search /
  Test Regular Search)
- **58:** Last `*` items: View → All matches / Matches in selected file / File view (F4), Tools → Copy search description to clipboard
  (was "Copy search ID"), Help → Report a problem ... (was "Feed back on error")
- **59:** Skip folders with regex: checkbox "Regular expression" (`SkipFoldersAsRegex`), checked against the folder name and the
  path below the start folder
- **60:** Limit the folder depth to a number of levels (`LimitFolderDepth`, `MaxFolderDepth`), Folder name section
- **61:** `$1` in Replace: `$1`, `${name}`, `$0`, `$$` after a RegEx search, all other text literal; preview in the replace dialog
- **62:** Tools → Copy search as command line ...: window with the line for a batch file or a command file, editable
- **64:** Explorer right-click entry "Search with grepWinUi" (setup), folders as command line words, program file renamed to `grepWinUi.exe`
- **65:** Editor of your choice: Settings page "Editor" (Automatic, known editors, other program with `{file}` / `{line}`, Test)
- **62b:** Command line commands `OpenQuery=file` (options on the same line win over the file) and `SaveQuery=file`
- **63:** Command line commands `SaveText`, `SaveHtml` (matching lines), `SaveFileListHtml`, `SavePdf`; nothing is written to the console
- **66:** README and F1 help with the program icon and three screenshots (`doc/images/`), written into the help page
- **67:** Program icon in the title bar of all windows with a sizable frame (`AppIcon.Shared`)
- **68:** F1 in the search properties dialog opens the help at "Searching"; keys of the dialog in the README
- **69:** F1 also in replace properties, settings, the `...` windows of the search form (help section) and Test search string (RegEx Info)
- **70:** F1 in the file view ("Results") and in Copy search as command line ("Command line")
