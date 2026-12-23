# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

# Code restart for a grep UI project grepWinUi with search forms 

This project will reimplement the functions in former project netGrepWin from scratch. 

## Repository state
- Solution `GrepWinUi.slnx` with `src/GrepWinUi.Core`, `src/GrepWinUi.App`, `src/lib_SaveAndLoad`
  and the test projects in `tests/` (see Architecture). Commands, run from the repo root:
  - Build: `dotnet build GrepWinUi.slnx`
  - Test: `dotnet test GrepWinUi.slnx`
  - Run: `dotnet run --project src/GrepWinUi.App`
  - Batch wrappers in `build\` (`build_debug.bat`, `build_release.bat`, …) all call `build\build.bat`.
  - Setup file: `build\create_install.bat` (needs Inno Setup) → `artifacts\installer\grepWinUi-<version>-setup.exe`.
  - A running grepWinUi window locks `bin\Debug`; close it before building.
- `doc/netGrepWin/` holds the description of the old program (`netGrepWin.code.md`)
  and UI screenshots (`*Menu.png`, `searchForm*.png`, `MdiFormWithResultsForm.png`).
  This is the main spec for the reimplementation.
- The old C# source (Visual Studio 2015) is in the sibling folder `..\netGrepWin`.
  Its central "god" object is `NetGrepWin\Program\MainGlobal\clsMainGlobal.cs`;
  config and command line definitions are in `NetGrepWin\Program`.
- Target design (from the old program): an MDI main window holding several search forms.
  Each search form shows HTML/CSS-styled results in two panes (file list and matching lines).
  Search queries and saved result files are kept in most-recent-first lists that are saved to disk.
  Config should be per user and must not need admin rights.

## Technology (decided 2026-11-25)
- **C# with WinForms on .NET 10 (LTS)**: free SDK, no Visual Studio license needed.
- Edit and debug in **VS Code** with the "C#" extension (`dotnet build`, `dotnet run`, F5).
- There is no WinForms designer in VS Code, so build forms in code
  (`Dock`, `TableLayoutPanel`, …) and don't use `*.Designer.cs` files.
- Use **WebView2** for the HTML/CSS result panes. The old project's `WebBrowser` control is based on IE and outdated.
  Its user data/cache folder is `%LocalAppData%\GrepWinUi\WebView2` (default next to the exe would need admin rights);
  one shared `CoreWebView2Environment` in `MainForm`. The App `.csproj` removes the package's unused WPF reference
  (it caused warning MSB3277).
- Run searches with `async/await` so the UI never freezes (a known problem of the old program).
- Store config in the user profile (`%AppData%`), never in the program folder, so no admin rights are needed.
- The new project does not reference the old project's code (.NET Framework 2.0 / 3.5 / 4.5);
  copy its logic over instead (search, regex, query lists).
  Development of the old project is finished: read its code, never change or run it.
- Target framework `net10.0-windows`. Any SDK ≥ 10 can build it; the dev PC has SDK 11.0.100
  plus the 10.0 and 11.0 WindowsDesktop runtimes. Also needed: the VS Code "C#" extension.

## Architecture (planned 2026-11-25)
```
GrepWinUi.slnx
src/GrepWinUi.Core/          class library (net10.0, no UI): search, query model,
                             recent-first lists, config, result files, HTML building
src/GrepWinUi.App/           WinForms (net10.0-windows): MDI window, forms, WebView2
src/lib_SaveAndLoad/         library (net10.0, namespace SaveAndLoad): save/load objects as JSON
src/lib_RecentList/          library (net10.0, namespace RecentLists): RecentList<TItem>, uses lib_SaveAndLoad
src/lib_CommandLine/         library (net10.0, namespace CommandLine): command line parsing
tests/GrepWinUi.Core.Tests/  xUnit tests for Core
tests/lib_SaveAndLoad.Tests/ xUnit tests for lib_SaveAndLoad (temp folders only)
tests/lib_RecentList.Tests/  xUnit tests for lib_RecentList
tests/lib_CommandLine.Tests/ xUnit tests for lib_CommandLine
```
- All logic lives in Core so it can be tested; App only wires up forms.
- Tests: **xUnit**.
- Config: JSON (`System.Text.Json`) in `%AppData%\GrepWinUi\`. Standard data files in a
  `Defaults` folder next to the exe (one per stored class) are read when no user file exists;
  they are not copied, the user file is written on the first save. No group configs for now.
- Result files: own new JSON format; no reading of old `*.Res` files (import maybe later).
- UI: classic MDI child windows, as in the old program.
- Reusable libraries live in their own projects in folders starting with `lib_`
  (`src/lib_SaveAndLoad/`, `src/lib_CommandLine/`):
  - **`lib_SaveAndLoad`, read/write of class objects:** many classes are written to and read from disk
    (config, query lists, results, …). A `lib_` library does the reading and writing;
    each such class derives from / uses it and only defines its content items.
    Design (done): a class implements `IStorable` (declares `static string FileName`) and has
    only properties with default values; lists derive from `StoredList<TItem>`.
    `ObjectStore(StorageFolders)` does `Load<T>()` (user file → defaults file → `new T()`, never
    throws, problem text in `LoadResult`) and `Save<T>()` (temp file then replace; throws `IOException`).
    No UI in the library: the App decides what to show. No ties to the old LibConfig.
  - **`lib_RecentList`:** `RecentList<TItem> : StoredList<TItem>`. `Add` puts an item on top; an equal item
    (comparer from the constructor) moves to the top; oldest items beyond `MaxCount` drop out.
    `MaxCount` default 15, set in the derived constructor, changeable at runtime (shrinking trims),
    not stored in the file. Derived classes add `IStorable` + `FileName`.
  - **`lib_CommandLine`:** same approach. A `lib_` library does the parsing; the program only
    defines its command line items. Design (done): an items class with `[Option]` properties (nullable =
    not given) and `[Command]` attributes; `CommandLineParser.Parse<T>(args)` → options, commands in order,
    files (all other words), help, errors; never throws. Syntax as in the old program (`/Name=value`, `-Name`,
    bare command words) plus `--` to end options. Help text, splitter and command file reader included.
    The program (step 35): items in `AppData/CommandLine/AppCommandLine.cs`; an explicit **option table**
    (`CommandLineMapping.OptionTable`, one line per option: where its value goes) and a **command table**
    (`MainForm.CommandTable()`, one line per command: its method). New option = property + table line;
    new command = `[Command]` + table line + method.
- Program-specific definition classes (only content items, no UI) live in Core under `AppData/`:
  - `AppData/Config/`: user settings (`AppConfig` → `Config.json`, with `ResultViewOptions`).
    Standard data file: `src/GrepWinUi.App/Defaults/Config.json` (copied to `<exe>\Defaults\`);
    a test checks it equals the built-in defaults, so keep both in sync.
  - `AppData/Session/`: state that changes often and must survive a restart
    (`LastUsedFiles` → `LastUsed.json`: last query/result/HTML file, fallback to the newest one;
    `RecentFilesList` → `RecentFiles.json`: File → Last used search files).
  - `AppData/Search/`: `SearchQuery` (all inputs of the search form, no line counts; `Copy()`,
    `CreateDefault(config)`), `SearchQueryComparer` (same search = same search string,
    file names and folder name; options not compared, so newer options replace older ones) and the recent-first lists
    `SearchStringList`, `FileNamesList`, `FolderNameList` (30/30/40, file and folder names ignore case)
    and `SearchQueryList` (past queries).
  - `AppData/CommandLine/`: command line item definitions.
- The search itself lives in Core under `Search/` (`SearchEngine`, `FileFinder`, `LineMatcher`,
  result records), the replace under `Replace/` (`Replacer`); details in `doc/dev/grepWinUicode.md`.
- A new result form starts with a **copy** of the current config settings
  (`config.ResultView with { }`), incl. the Keep lines (prepared lines before/after a match).
  The reusable mechanics stay in the `lib_` projects. No global "main" object: `Program.cs` / `MainForm`
  create the store and the config and pass them on.
- Before each feature step: read the matching code in `..\netGrepWin` (read only)
  and add short notes to `doc/netGrepWin/` (old program only).
- Developer documentation of grepWinUi: `doc/dev/grepWinUicode.md` (structure, classes, files on disk,
  behaviour decisions, what is still to build). Update it in every step that changes code or decisions.

## UI spec: status bar (main window)
Fields from left to right:
- **Title:** abbreviated info about the current task.
- **Info:** longer text about the current task or its result. Takes the remaining space.
- **Working:** progress bar (old name "Actual Info").
  - If enabled in config: shows in % how many files are done out of all files.
  - Otherwise: a running "up and down" animation (marquee) while an action runs.
- **Folder:** folder being searched, only its last name in the folder tree
  (e.g. `e:\wamp64\www\api_6x` shows `api_6x`).
- **Files:** count of files read so far / all files, e.g. `12 / 57`.
- **Time:** elapsed time, counting up while a search runs.

## Conventions
- Version number `a.b.c.d` (`<Version>` in `src/GrepWinUi.App/GrepWinUi.App.csproj`, raised when a step is committed):
  first digit = breaking change (b/c), second = release, third = fix, fourth = step. After 0.2.0 the steps count
  0.2.0.1, 0.2.0.2, … Digits after a raised one start at 0 again.
- Explicit types on public members, short XML doc comments (`///`).
- Keep functions small and pure where possible; no global state.
- Update README.md with each new feature, in the same step: a short user-facing description
  (what it does, where to find it: menu entry, key or command line option) under the matching `###` heading of the
  "Features" section. README is also the program's help page (F1).
- Menu items without a working function get a `*` in front of their text (e.g. `*Open...`).
  Remove the `*` in the step that makes the function work.
- Parameter names in forms (checkboxes, radio buttons, input labels) whose value has no effect yet are
  struck through with `NoEffect(...)` (`SearchFormControls`). Remove `NoEffect` in the step that makes
  the parameter work, without being asked.

## How to work with me
- I build this in small steps. Do ONE step at a time, then stop.
- Before changing multiple files or the structure, explain the plan briefly and wait.
- Don't add features I didn't ask for; list ideas at the end instead.
- Add or update a test for each new behavior.

## planning:
My ideas follow but roadmap may be different and better 
1. First you need to scan for a function overview of the old project save it  
1. Then general planning with update of this document, this section and roadmap
1. Second we want to check which code language it suits best and how i can compile 
   it without Visual Studio license. if needed i may find an old C# 2010 version
1. Then we want to start with the outer form just all the menu items without functionality
1. Then we start with configuration for all user/?group active
1. Naked search form with search input and start form with elements. 
1. Save / load search input lists in several positions

Then further planning 

## old netGrepWin exe doc files

See file doc\netGrepWin\netGrepWin.code.md and the other files in folder doc\netGrepWin

### Issues

* State: Most functions finished, not all features are programmed
* Config code tries to write into windows admin restricted area and 
  therefore needs admin rights to start


## Tasks

* Grasp functionality of old project and save to file there for further read. Update this file.
* Give Claude a command text example from another project, so `lib_CommandLine` can be adjusted to match both.
* 
* 

## Running the old program for tests

- When coded: A rerun of the exe starts with the last search window(s) open again (`ReopenFiles.txt`,
  `SearchResult.Res` in `%AppData%\NetGrepWin\Config`; the result file can be large, so the main window
  may take 10+ s to appear).
- Before testing menus: use **Exit** on that reopened search form. Then one form, the last search result
  form, is active in the MDI window, and all menus and functions can be used.


## Roadmap
One step = one session. Steps 1–58 (with 13a, 13b, 16b, 16c, 29b, 30b, 32b, 40b, 47b, 47c) and 59, 60 are done.
Steps 1–30b are removed here; what each number stood for: `doc/dev/grepWinUicode.md`, section 8.
31. [x] Search in found files ("Only in files of current result", Search → Search in Files),
       "search again" key (Search → Restart search)
32. [x] Replace, Core part: query fields, `Replacer` (stored hits as in the old program, checks that the
       file is unchanged, keeps encoding and line ends, backup, temp file), tests; no UI
32b. [x] Replace, UI part: Search → Replace dialog (replace string with recent list, options, backup folder
       with recent list and "..."), one confirmation before writing, "Confirm each file" Yes / No / Cancel,
       runs in the background with status bar progress and Cancel Search, report at the end; no new search
33. [x] Settings: two pages "File list CSS" and "Matching lines CSS", each with a text editor
       control (fixed font) for its CSS file; Save writes the user copy, "Reset to standard"
       reloads the Defaults file
34. [x] `lib_CommandLine` library for command line parsing (program only defines its items)
35. [x] Command line
36. [x] Options menu: "Command line search parameters" (list of all options with parameter and all commands)
37. [x] Discuss int input from commandline for keep variable: how does the conversion from string to
       integer happen, for example: KeepLinesAfter. Done: `CommandLineParser.Convert` (`int.TryParse` for
       `int?` properties); decided: no range check
38. [x] Double blanks: Name it Whitespace and select at start
39. [x] Background color for both WebView2 like in old app
40. [x] File view (double click on a file in the file list): read-only window with the whole file (option A),
       line numbers, hits highlighted, `<` `>` previous / next hit, `<<` `>>` previous / next file, Edit (first
       existing of Notepad++, VS Code, Notepad, at the current hit), Exit at the right edge; own style
       sheet `FileView.css` with a Settings page
40b. [x] Right click on a file in the file list: File view, Edit (same editor as in the file view, at the first found
       line), copy entries of step 44; decided: one automatic editor, no Settings page
41. [x] Separator line after Menu - "Settings" and before "Command line search parameter"
42. [x] Time and size of file (columns Size and Date/Time in the file list; last change, not creation time)
43. [x] No icon on left of File menu (icon of a maximized result window)
44. [x] Right click in filename top: offer copy filename, path, complete path (done with 40b)
45. [x] Search string select button "[...]": window "Search for several strings" (one per line, combined with "|" into a
       regular expression; old project: button without code, unused form "One token per line")
46. [x] File names select button "[...]": window "File names" (one pattern per line, list of the last file names inputs;
       shared `LinesForm` with step 45; old project: text box "One file type per line")
47. [x] Folder name select button "[...]": window "Folders to search", one folder per row (ticked = searched, last used
       ones up to 10 rows, one empty row), each with a folder dialog button; drag & drop, missing folders red
47b. [x] Skip folders select button "[...]": same window as for the file names (`LinesForm`), one name per line, common
       names to add (`.git`, `.vs`, `.svn`, `bin`, `obj`, `node_modules`, `packages`); old project: hidden, no function
47c. [x] Skip by extension select button "[...]": same window, common endings to add (`*.exe`, `*.dll`, `*.zip`, …)
48. [x] Add Installer: Inno Setup, for the current user only, .NET included; `build\create_install.bat`, script
       `installer\grepWinUi.iss`
49. [x] Inside ZIP search: a ZIP file is searched like a folder (`x.zip\src\a.cs`), also file view and "only in files of
       current result"; no Edit, no Replace, no ZIP in ZIP, no Office files; old project: disabled checkbox
50. [x] Printing results: File → Print result... (Ctrl+P), file list and matching lines on one page for paper, print dialog
       of WebView2 (preview, PDF); old project: two menu entries without code
51. [x] fixed-width/delimited field search: "Only in columns" (`10-20, 35-`) and "Only in fields" (`2, 4-5` with separator,
       quotes as in CSV); old project: inputs without function. No field names from the first line (decided)
52. [x] File menu: Close search view (Ctrl+W), Close All searches, Close All but this search; question while a replace runs;
       keys Ctrl+N everywhere, F5, Ctrl+H, Ctrl+S, Ctrl+Shift+W, Ctrl+Shift+F, Esc
53. [x] View menu for the result window: Previous / Next match (Shift+F3 / F3), Previous / Next File (Ctrl+Shift+F3 / Ctrl+F3),
       also in the file view
54. [x] File → Save search result as ...: text, file list HTML, matching lines HTML, PDF; rtf removed
55. [x] Search → Select all (pane used last or input field) and Tools → Copy file/folder names to clipboard (window with
       preview, four kinds of names)
56. [x] Help menu: Help (F1, README as page, package Markdig), RegEx Info (own reference; Tools → Reference removed), Info...
57. [x] Tools → Test search string: hits and groups in a sample text while typing (one window instead of Test Text Search /
       Test Regular Search)
58. [x] Last `*` items: View → All matches / Matches in selected file / File view (F4), Tools → Copy search description to clipboard
       (was "Copy search ID"), Help → Report a problem ... (was "Feed back on error")
59. [x] Skip folders with regex: checkbox "Regular expression" (`SkipFoldersAsRegex`), checked against the folder name and the
       path below the start folder
60. [x] Limit the folder depth to a number of levels (`LimitFolderDepth`, `MaxFolderDepth`), Folder name section
61. [ ] . 
62. [ ] . 
63. [ ] . 
64. [ ] . 
65. [ ] . 
66. [ ] . 
67. [ ] . 
68. [ ] . 
69. [ ] . 

Ideas for later (not planned): command line options to save the result as text, HTML or PDF, Explorer right-click entry, external editor of your choice in Settings (program and
parameters with `{file}` and `{line}`),
command line of the active search (window with "grepWinUi.exe /SearchString=… … Search" to copy; only options that
differ from the standard values; each option table line then gets both directions, field ↔ option).


## Current step
All steps up to 60 are done, no menu item has a `*` any more; 61 and later are empty: choose from the ideas above or new ones
