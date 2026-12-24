# ![](doc/images/grepWinUi-48.png) grepWinUi
In ancient times existed **"Windows Grep"** by Huw Millington which i used a lot. 
The program was a tool for searching files for text strings with a marvelous way 
to display the search results in a colored HTML view for Windows XP. 

Then it was not supported any more and i started with my own version. This is a 
redesign from start with the help of AI

## What makes it different

A classic grep prints a list of lines and forgets it. In grepWinUi a search is something you keep: it stays open in its own
window, you can refine it, save it, and continue tomorrow where you stopped today.

- **Many searches open at the same time:** each search has its own window with its own settings. Put them side by side to
  compare them; on the next start they come back with their results.
- **Save and load:** save a search to run it again later, or save the complete result and open it again without searching.
  Past searches, search strings, file names and folders are remembered.
- **Regular expressions not only for the text:** use them for file names, for the folder path, for the name of the folder,
  and for the folders to skip. So "only `.cs` files in folders named `tests`, but never below `bin` or `obj`" is one search.
- **Step by step to the hit:** search again only in the files just found, as often as you like.
- **Results you can read and use:** the file list on top, the matching lines below, hits in colour, with as many lines around
  them as you want. Jump from hit to hit, open the whole file, or replace the hits, with a backup if you like.
- **Looks into special files:** inside ZIP archives, or only in certain columns or CSV fields.
- **Your look, your way:** change the result styles with CSS, save results as text, HTML or PDF, or start searches and replaces from the
  command line.

## Features

| Search form | Result form | Two searches side by side |
|---|---|---|
| [![Search form](doc/images/searchForm-small.png)](https://github.com/ThomasFinnern/grepWinUi/blob/main/doc/images/searchForm.png) | [![Result form](doc/images/resultForm-small.png)](https://github.com/ThomasFinnern/grepWinUi/blob/main/doc/images/resultForm.png) | [![Two searches side by side](doc/images/twoSearches-small.png)](https://github.com/ThomasFinnern/grepWinUi/blob/main/doc/images/twoSearches.png) |

Click an image to see it in full size.

### Windows and start

- **Main window:** an MDI window titled "grepWinUi" plus version, which holds the search windows.
- **Menu bar:** File, Search, View, Options, Tools, Windows, Help (Help on the right).
- **Status bar:** shows the search of the active result window. While searching: **Title**
  "Searching '…'", **Info** the file being read (Options → Settings → While searching →
  "Show file names in status bar"), **Working** a running animation, **Folder** the last name of the
  folder being read (`e:\wamp64\www\api_6x` shows `api_6x`), **Files** files read / all files
  (`12 / ?` when all files are not known), **Time** counting up. After the search: "Search done" or
  "Search cancelled", the number of matches, files and searched files, and the search time.
  Switching to another result window shows its status.
- **Program start:** without an open result window, a new empty one opens together with its
  search properties dialog.
- **Reopen on start:** the search windows open when you close grepWinUi come back on the next start, with
  their results, search and header line settings (no new search); the window that was active is active
  again. Settings → On start of program: **Reopen last open searches** (on by default) reopens all windows,
  **Show last search result** only the active one, **Open search form** then opens the search properties
  dialog for it. Without windows to reopen a new window with your last search and its search properties
  dialog opens. **Repeat last search** searches the active window (or that new window) again at once,
  without the dialog.
- **File → New search query (Ctrl+N):** opens a new search result window inside the main window.
  Ctrl+N also works in the file view and in the search properties dialog (there it keeps the values, like Exit).
  It has a header line with view options (copied from the settings) and two panes, the file list on
  top and the matching lines below (drag the splitter between them).
  Needs the Microsoft Edge WebView2 Runtime (built into Windows 11).
  Then the search properties dialog opens over the new window. A new window starts with the
  newest search from the list of past searches (or the standard values).
  The window title shows `[number] search string :: file names :: folder`.
  The header line's pre/post lines can't be more than the lines kept (set in the dialog).
- **Same search already open:** opening a search (File → Open …, Last used search files / queries)
  whose search (search string, file names, folder) is already shown in a window uses that window
  instead of a new one. A query keeps the shown result until you search again.
- **Close search windows (File menu):** **Close search view** (Ctrl+W) closes the active search,
  **Close All searches** closes all of them, **Close All but this search** keeps the active one. A file view closes with
  its search; Ctrl+W in the file view closes only the file view, in the search properties
  dialog only the dialog (like Cancel). A running search is stopped; while a replace runs, the program asks first (also
  on exit), because stopping it leaves some files changed and others not.
- **Windows → Cascade / Tile horizontal / Tile vertical / Arrange Icons:** arranges the result windows.
- **File → Exit:** closes the program.
- **Help menu:** **Help** (F1) shows this text; a click on a heading at the top jumps there, Ctrl+F searches it. **RegEx Info** is a
  short reference of regular expressions with examples. Both windows can stay open while you work, Esc closes them.
  **F1 in a dialog** opens the help at the matching section, the dialog stays open: search form, its `...` windows, replace
  properties, settings, Copy search as command line, and also the file view. In "Test search string" F1 opens RegEx Info.
  **Info...** shows the versions and the license, **Copy text** copies them for an error report.
  **Report a problem ...** opens the page for problems and wishes of the project in your browser; nothing is sent automatically.

### Keys

* F1 :: help
* Ctrl+N :: new search
* Ctrl+F :: search properties
* F5 (or Alt+R) :: restart search
* Esc :: stop a running search
* Ctrl+Shift+F :: search in the found files
* Ctrl+H :: replace
* Ctrl+O :: open query
* Alt+S :: save query
* Ctrl+S :: save search result
* Ctrl+P :: print
* Ctrl+A :: select all
* F4 :: file view
* F3 :: next match
* Shift+F3 :: previous match
* Ctrl+F3 :: next file
* Ctrl+Shift+F3 :: previous file
* Ctrl+W :: close search
* Ctrl+Shift+W :: close all searches

The keys also work inside the result panes. In the search form (search properties dialog) only these keys work:

* F1 :: help, at the section "Searching"
* Enter :: start search
* Esc or Ctrl+W :: close the form without changes
* Ctrl+N :: keep the values and open a new search

### Searching

- **Search → Search (Ctrl+F):** opens the **Search properties** dialog over the active result window
  (without one, a new result window is created first). Ctrl+F (and the other menu shortcuts) also
  work while the cursor is inside one of the result panes; that window becomes the active one. Three sections: Search string, File names,
  Folder name, each with a text box with dropdown; `[+]` shows more options for the section
  (the search string options are shown from the start, in four columns). The dialog can be
  resized; the text boxes grow with its width, and opening a section makes the dialog taller.
  **Tab** jumps from the search string to the file names and the folder name first, then through
  the other inputs (Shift+Tab goes back).
  At the bottom: lines before / after a match to show and to keep (shown ≤ kept); they are the same
  values as the pre/post lines in the window's header line.
  The dialog shows the search of its result window; the dropdowns list the last used search strings,
  file names and folders (saved in `%AppData%\GrepWinUi\`).
  **Exit** keeps the changes for the window and remembers the texts in the dropdown lists;
  **Start search** (Enter) also adds the whole search to the list of past searches and searches;
  **Cancel** (Esc) discards the changes. **F1** opens this help here; the dialog stays open with your input.
- **Start search** (button of the search properties dialog, Enter) searches the folder from "Folder name" (with its
  subfolders when "Include subfolders" is ticked) for files matching "File names" (wildcards like
  `*.cs *.md`) and finds the search string in their lines. The window
  stays usable while searching. The file list pane shows a blue header with the search string and a
  summary, then a table of the files (file name, folder, number of matches). The matching lines pane
  shows each file's path, then its lines (`000012: text`, hits in green). Problems (missing folder,
  unreadable file) are listed too.
- **Search → Restart search (F5 or Alt+R):** searches the active window's search again at once, without the dialog
  (without a window: like New search query).
- **Search → Cancel Search:** stops the running search of the active result window. The panes show
  what was found until then, marked "cancelled". Greyed out while no search runs.
- **Search in found files:** tick **Only in files of current result** in the search properties dialog, or use
  **Search → Search in Files** (it ticks the option and opens the dialog; greyed out while the active window
  has no result with files). The next search reads only the files of the window's current result: folder,
  file names and other file filters are not used then. The option stays ticked, so each further search
  narrows the list. Without a current result the folder is searched (a note in the file list says so).
- **Count files first (progress in %):** tick it in the search properties dialog (below the Folder name
  section) to find all files before searching. The status bar then shows "Counting files for
  '…'", and while searching Files shows `12 / 57` and Working the progress in %. Without it, Working
  shows a running animation. New searches start with the value from Options → Settings → While
  searching → "Count files first and show progress in %".

### Search string

- **Search string options** (search properties dialog, Search string section):
  - **Match case:** upper and lower case must match; without it case is ignored.
  - **Whole words only:** a hit must not have a letter, digit or `_` directly before or after it
    (also works for `.NET` or `C#`).
  - **Regular expression:** the search string is a .NET regular expression, e.g.
    `(public|private) function` or `^$` for empty lines. Without it, characters like `.` `*` `(` are
    searched as they are. Start search checks the expression first and shows what is wrong; a line
    that takes the expression longer than 2 s skips its file (listed as a problem).
  - **Match whole line:** the search string must cover the whole line; blanks at the start and end of
    the line don't count (an indented `    return x;` matches `return x;`).
  - **Only in columns:** searches only these character positions of each line, e.g. `10-20, 35-` (`35-` = up to the
    end of the line; a tab counts as one character).
  - **Only in fields:** for files with a separator, e.g. CSV: searches only these fields, e.g. `2, 4-5`. **Separator:**
    `;` `,` `|` Tab, Blank (several blanks count as one) or any other character. A separator inside a field in double
    quotes doesn't count (`"Miller; John";Berlin` has two fields).
  - Only one of the two can be used. A column range or field is searched like a line of its own: "Match whole line" means
    the whole field, `^` and `$` its start and end. A line without the field has no match. Replace changes only
    the hits found there. The text outside of the searched columns / fields is shown in grey (matching lines, file view,
    printing).
- **Search for several strings** (search properties dialog, `...` button of the search string): enter one search
  string per line; a line is found when it contains at least one of them. A double click on a saved search string
  (right) adds it. **OK** combines the lines into one regular expression (`TODO|foo\(bar\)`; special characters are
  escaped for you) and ticks "Regular expression"; a single line stays a normal search string. Opened again, the
  window shows the lines again. Tick **Lines are regular expressions** to use expressions like `\d+` in the lines.
- **Result modes** (search properties dialog, Search string section):
  - **First match per file only:** each file shows only its first matching line (plus its lines after).
  - **List files without match:** lists only the files that do **not** contain the search string.
  - **Non matching lines:** shows the lines that do **not** contain the search string; the file list
    then counts lines ("Lines" column).
  - **File names only (no lines):** lists the files with a match, without lines (fast: each file is
    read only up to its first match).
  - The file list header and the status bar say what was found, e.g. "12 files without match from 57
    files searched".
- **Lines before / after a match:** in the search properties dialog, "keep" sets how many lines
  before / after each matching line the search keeps; "show" (same as **Pre. lines** / **Post. lines**
  in the window's header line) sets how many of them the matching lines pane shows, in grey. Changing
  Pre. / Post. lines shows the result again at once, without searching. Each line is shown once; groups
  of lines that don't follow each other get a small space between them. A bigger "keep" value takes
  effect with the next search. Saved results (`*.result.json`) include the kept lines.
- **Test search string ... (Tools menu):** try a search string on a sample text. The hits get a yellow background while you type;
  the table below lists each hit with its line and the text of its groups `( )`. Same options and same result as a
  real search, line by line ("Only in columns / fields" is not used). A wrong expression shows what is wrong, one that takes
  longer than 2 seconds for a line is stopped. At most 1,000 hits are shown. The window starts with the search string of the
  active search and keeps the sample text for the next time. **Clear sample text** empties it (Ctrl+Z brings it back). Without a
  sample text, as on the first start, the window opens with an example and the regular expression `P.*function`. **Use for search** opens the search properties with the
  tested search string and options, **RegEx Info** the reference.

### Files and folders

- **File names, one per line** (search properties dialog, `...` button of the file names): the same window for the
  file names; OK writes them as `*.cs *.md`. `.cs` becomes `*.cs`; a file name with blanks works too (`my file*.txt`
  is written as `my?file*.txt`, `?` = any one character). A saved entry with several names adds a line for each.
  With **Lines are regular expressions** the lines are combined with `|` and "File names as RegEx" is ticked.
- **Folders to search** (search properties dialog, `...` button of the folder name): one folder per row; the ticked
  ones are searched. The current folders are on top, then the last used ones (10 rows), then an empty row; filling it
  adds a new one. `...` opens the folder dialog, folders can be dropped from Explorer, missing folders are red.
  Quotes around folders with blanks are added for you.
- **File and folder filters** (search properties dialog, `[+]` of File names and Folder name):
  - **Several folders:** separate them with blanks in "Folder name"; put a folder with blanks in
    double quotes (`"d:\My Folder" e:\src`). A single folder with blanks also works without quotes.
    Each file is searched once, also when folders overlap; a missing folder is listed as a problem.
  - **Include subfolders:** search the subfolders too.
  - **Limit depth to … levels:** searches only so many levels below each start folder: 1 = the start folder and its direct
    subfolders, 2 = also their subfolders, and so on. Deeper folders are not opened. A ZIP file within the depth is
    searched completely. Command line: `/LimitFolderDepth=true /MaxFolderDepth=2`.
  - **File names as RegEx:** "File names" is one regular expression on the file name (upper / lower
    case ignored, a part of the name is enough), e.g. `\.(cs|md)$`.
  - **Skip by extension:** e.g. `*.exe .dll obj` skips files with these extensions. The `...` button opens a
    window with one extension per line and common ones to add (`*.exe`, `*.zip`, `*.png`, …).
  - **Search inside ZIP archives:** searches the files inside `*.zip` files too. A ZIP file is treated like a folder: a
    hit is shown as `d:\data\backup.zip\src\main.cs`, and File names and the other filters apply to the files inside
    (`*.cs` is enough, no `*.zip` needed). All folders of the ZIP file are searched. File view works; Edit and Replace
    don't. Damaged ZIP files and files with a password are listed as problems. ZIP files inside ZIP files and Office
    files (`.docx`, …) are not opened. `*.zip` in "Skip by extension" leaves all ZIP files out. Command line:
    `/SearchInsideZipArchives`.
  - **Skip folders:** e.g. `.git bin obj*` (wildcards allowed); these subfolders and everything below
    them are not searched. The `...` button opens a window with one name per line and common names to add
    (`.git`, `bin`, `node_modules`, …); of a pasted path only the last name is used.
    Tick **Regular expression** to use one regular expression instead. A folder is skipped when it matches the folder's
    **name** or its **path below the start folder** (upper / lower case ignored, a part is enough): `^(bin|obj)$` skips
    these names at any depth, `^test_\d+$` skips `test_1`, `^src\\old$` only the folder `src\old`. Common names added in
    the `...` window then become expressions like `^\.git$`. Command line: `/SkipFoldersAsRegex`.
  - **Folder names as RegEx:** a regular expression on the path **below** the start folder, either
    "path and file name" (`src\tests\a.cs`) or "path name" (`src\tests`, empty for files in the start
    folder). Example: `\\tests$` with "path name" searches only folders named `tests`.
  - **Base name as RegEx:** only files whose own folder's last name matches are searched, e.g.
    `^(src|tests)$`; all subfolders are still looked into.
  - Start search checks every regular expression that is switched on and shows what is wrong.
- **Filter by file date** (search properties dialog, Search string section, 4th column): only files
  whose last modified time fits are searched. **Modified within last** N seconds … years (counted from
  the start of the search), **Modified between** two days (both days included); both ticked: both must
  fit. Start search warns when the start day is after the end day.
- **Text encodings:** each file is read with its own encoding, found from its first 8 KB: byte order
  mark (UTF-8, UTF-16, UTF-32), UTF-16 without byte order mark, UTF-8, else the ANSI code page of the PC
  (e.g. Windows-1252), so umlauts show right in all of them.
- **Binary files** (search properties dialog, File names section): a file with a 0 byte in its first
  8 KB counts as binary. **Skip binary files** leaves them out, **Only binary files** searches only them;
  without both they are searched too. In binary files control characters are shown as `·`.
  Very long lines (binary or minified files) are cut to 2000 characters around the first hit (`…` marks
  a cut end).

### Results

- **View options** (header line of a result window, standard values in Settings → Search result view):
  change the matching lines pane at once, without searching again.
  **Title** shows the blue header, **Line numbers** the `000012:` numbers, **File names** the path above
  each file's lines, **File contents** the lines (off: only the list of paths). **Whole line** off shows
  only the found parts of a matching line, separated by ` … `. **Fixed font** shows the lines in
  Consolas instead of Verdana. **Whitespace** (on by default) shows
  indents and runs of spaces and tabs as in the file; off reduces them to one blank.
- **Too many lines:** the matching lines pane shows the first 5,000 lines; a grey note on top tells how many there are,
  and **Show all** loads the rest (takes some seconds for very large results). The file list always shows all files.
- **Click on a file** in the file list: the matching lines pane scrolls to that file's lines, and the
  file's row stays marked (light blue).
- **All matches / Matches in selected file (View menu):** choose what the matching lines pane shows: the lines of all files, or
  only those of the file selected in the file list (all of them, also when "All matches" shows only the first 5,000). A click on
  another file, F3 or Ctrl+F3 switches to that file. Each window has its own setting and starts with "All matches"; printing
  and saving always contain all files.
- **Next / Previous match (F3 / Shift+F3)** and **Next / Previous file (Ctrl+F3 / Ctrl+Shift+F3)** in the View menu: the
  current match gets an orange background and scrolls into view (also sideways), its file is marked in the file list, and
  the status bar shows e.g. `Match 12 / 3841     File 3 / 689`. F3 goes on into the next file; after a click on a file it
  starts at that file. At the last match it stops. With "Non matching lines" it goes from line to line.
- **Double click on a file** in the file list, or **View → File view (F4)** for the selected file: opens the **file view**, a window with the whole file (read-only) and
  line numbers. All hits are green and bold on yellow, the current one is orange. `<` / `>` (Shift+F3 / F3) go to the previous /
  next hit, also into the previous / next file, `<<` / `>>` to the previous / next file of the result; **Edit** opens the file in
  an external editor at the line of the current hit (Options → Settings → Editor; Windows Notepad opens it at the start); **Exit** (Esc) closes the window. The file is read
  again, so the hits are right even when it has changed since the search. Each result window has one file view, a
  double click on another file shows that file in it. Very large files are cut (note at the top).
- **Right click on a file** in the file list: menu with **File view** (same as a double click), **Edit** (opens the
  file in the external editor at its first found line, same editor as in the file view), **Copy file name**,
  **Copy path** (the folder) and **Copy complete path**.
- **Size and Date/Time** in the file list: size in bytes and the last change of each file at the time of the search.
  They are saved with the result; results saved by older versions show empty columns.
- **Select all (Search menu, Ctrl+A):** selects everything in the pane you used last (file list or matching lines), Ctrl+C
  copies it. With the cursor in an input field, only the text of that field is selected.
- **Copy search description to clipboard (Tools menu):** the active search as one line, e.g.
  `foo :: *.cs :: d:\src :: Match case, Skip folders (bin obj)`, to note it or send it to someone.
- **Copy search as command line ... (Tools menu):** window with the line that starts the active search from a batch file or from
  a command file (`CmdFile=file`), with only the options that differ from the standard. You can edit it, e.g. to add
  `SaveText=todo.txt`, and copy it. Characters like `%` are written the way each kind of file needs them.
- **Copy file/folder names to clipboard ... (Tools menu):** window with the names of all found files, one per line: file
  names, file names without extension, file names with path or folders. Duplicates are left out unless **Show duplicates**
  is ticked. **Copy to clipboard** copies the list and leaves the window open.

### Replace

- **Search → Replace:** replaces the hits shown in the active window (its current result, no new search)
  by a replace string, in the files of that result. The dialog has the replace string (with a list of the last
  used ones), a preview of the first line with a hit before and after the replace, and these options: **Confirm each file** (Yes / No / Cancel before each file), **Replace original
  file** (else a new file `name.New.ext` is written next to it), **Create backup** (`name.ext.bk!` next to the
  file, or in a **backup folder**). Before anything is written you confirm once (shows hits, files and where the
  backups go). The replace runs in the background (progress in the status bar, Search → Cancel Search stops it
  after the current file) and ends with a report. Files that changed since the search, binary files and
  read-only files are not touched; encoding and line ends stay as they are. The window still shows the old
  result: Search → Restart search (Alt+R) shows the new state. Exit keeps the replace values without replacing.
- **Text of groups:** after a search with "Regular expression", `$1` or `${name}` in the replace string is the text of that group
  `( )`, `$0` the whole hit and `$$` a dollar sign. `foo\((\d+)\)` replaced by `bar[$1]` makes `foo(12)` to `bar[12]`. All other
  text stays as typed, also `$name` or `$2` when there is no such group. For a digit directly after it write `${1}0`.

### Open, save and print

- **File → Open search query (Ctrl+O):** opens a saved search query file in a new result window,
  together with its search properties dialog.
- **File → Load search query:** loads a saved search query into the active result window
  (replaces its search; the lines before/after stay) and opens the search properties dialog.
  Without an active result window it works like Open.
- **File → Save search query (Alt+S):** saves the search of the active result window to a file
  (`*.json`). Greyed out while no result window is active.
  The file dialogs start in the folder of the last saved, opened or loaded file (kept between program
  starts); at the very beginning in `%AppData%\GrepWinUi`. Search results will use the same folder.
- **File → Save search result:** saves the result of the active window to a `*.result.json` file:
  the search parameters, the file list and the matching lines (with line numbers and hit positions),
  plus the counts and problems. Greyed out while the active window has no result.
- **File → Open search result:** opens a saved `*.result.json` file in a new result window and shows
  its lists without searching again. Both use the same start folder as the search query files.
- **File → Save search result as ...:** saves the result for other programs, with the view settings of the window (it can't
  be opened again in grepWinUi; use Save search result for that):
  - **Save as text:** summary, then each file with its lines (`000012: text`; a line before / after a match has `-` instead
    of `:`, `--` separates groups of lines).
  - **Save file list html / Save matching lines html:** the panes as web pages with your styles, one file each.
  - **Save as pdf:** the same page as printing.

  Text and HTML contain all lines, the PDF at most the first 5,000. The status bar shows the saved file.
- **File → Print result... (Ctrl+P):** prints the result of the active window: search details, the file list, then the
  matching lines with the view settings of the window (line numbers, lines before / after, fixed font, …). The print
  dialog has a preview, printer, page range, paper settings and **Save as PDF**. Long lines wrap, text is black on
  white. At most 5000 lines are printed (the page says so). **Exit** closes the print window. Greyed out while the
  active window has no result with files.
- **File → Last used search files:** the search query and search result files you saved, opened or
  loaded last (newest on top, up to 15). A click opens the file: a result shows its saved lists, a query
  opens with its search properties dialog. A file that no longer exists is removed from the list.
- **File → Last used search queries:** your past searches (newest on top, up to 15), shown as
  `search string :: file names :: folder`. A click opens the search with its search properties dialog;
  press Enter (Start search) to search.

### Settings and styles

- **Settings:** stored per user in `%AppData%\GrepWinUi\Config.json` (no admin rights needed).
  Until you change a setting, the standard values from `Defaults\Config.json` next to the exe are used.
- **Options → Settings:** edit the settings on ten pages (Search result view, While searching,
  On start of program, Editor, Search string token, File name token, Folder name token, File list CSS,
  Matching lines CSS, File view CSS). **Save** writes
  `Config.json`, **Cancel** discards all changes. New result forms start with a copy of these settings.
  The three token pages set their dropdown: how many newest standard entries come first, how many
  pre (fixed) entries follow, and how many standard / pre entries are kept
  (start values 7 / 3 / 30 / 15, for folders 7 / 3 / 40 / 15).
- **Editor (Settings → Editor):** the program that **Edit** starts. **Automatic** takes Notepad++, else VS Code, else Windows
  Notepad. Or choose one of them, or **Other program** with its path and parameters, e.g. `-n{line} "{file}"`: `{file}` is
  the path of the file, `{line}` the line number of the hit. **Test** opens a small text file at line 3.
- **Options → Search string token:** edit the search strings of the dropdown in two lists.
  **Standard entries** (top): newest first; a used entry moves to the top, the oldest drop out.
  **Pre entries** (below): fixed, they are kept and never move when a search string is used.
  **To pre ↓** / **To standard ↑** move the selected entry to the top of the other list;
  **Add** puts a new entry on top of the standard entries. **Move up** / **Move down**,
  **Delete selected**. Bottom right: the four list settings, the same values as on the Settings page.
  **Exit** saves lists and settings, **Cancel** discards.
  The dropdown shows the newest standard entries first, then the pre entries, then the rest.
- **Options → File name token:** the same for the file name patterns of the file names dropdown
  (e.g. `*.cs *.md`); upper and lower case count as the same.
- **Options → Folder name token:** the same for the folders of the folder name dropdown;
  upper and lower case count as the same.
- **Result styles (Settings → File list CSS / Matching lines CSS / File view CSS):** edit the style sheet of
  each result pane and of the file view in a text editor. Save writes your own copy (`%AppData%\GrepWinUi\FileList.css` / `MatchingLines.css` / `FileView.css`) and the
  open result windows show the change at once. **Reset to standard** puts the standard style sheet into the
  editor; saving the standard text removes your copy, so future standard changes apply again.
  **Classes and standard values...** shows which CSS classes the pane uses, what each one marks (and which view
  option shows it) and its standard values.
- **Result colours and fonts (CSS):** each pane has its own style sheet, `FileList.css` and
  `MatchingLines.css`. The standard files are in `Defaults\` next to the exe; to change the look,
  copy one to `%AppData%\GrepWinUi\` and edit it there. Your copy is used from the next search on.
  Both panes are white by default (`background-color` of `body`). Hits are bold green on yellow (`.Token`).

### Command line

- **Command line:** `grepWinUi.exe /?` (or **Options → Command line search parameters**, a list with name, parameter
  and description) shows all options and commands. Search options carry the names of the
  search dialog fields (`/SearchString=foo`, `/FileNames="*.cs *.md"`, `/FolderName="c:\my src"`, `/MatchCase`,
  `/RegularExpression=true`, `/IncludeSubfolders=false`, `/ModifiedFrom=2026-11-01`, `/ReplaceString=bar`, …), plus
  `/KeepLinesBefore` … `/ShowLinesAfter`. Commands run in order: **OpenQuery=file** (takes a saved search; options on the
  same line win over the file, so one saved search works for many folders; without a Search after it, it opens with the
  search dialog), **SaveQuery=file** (saves the search built so far as `*.json`, also without Search), **Search** (new result window, waits until done),
  **Replace** (in the result of the last Search; asks once), **SaveResult=file** (writes `*.result.json`, which grepWinUi can open again),
  **SaveText=file**, **SaveHtml=file** (matching lines), **SaveFileListHtml=file** and **SavePdf=file** (the same files as
  File → Save search result as ..., for other programs; an existing file is overwritten),
  **CmdFile=file** (runs the lines of a command file; `//` starts a comment line). Options always start from the
  standard values; options without a command open a new window with the search dialog. Other words are result or
  query files to open, or folders to search (`grepWinUi.exe d:\src` opens the search dialog with this folder). `/CloseAfterCommandsDone` ends the program at the end. When the command line has something to
  do, the windows of the last exit are not reopened (`/ReopenLastSearches=true` reopens them). A command line with
  errors is not used (the errors are shown). `grepWinUi.exe` stands for the full path of the program file, after the installation
  `%LocalAppData%\Programs\grepWinUi\grepWinUi.exe`; Tools → Copy search as command line ... writes it for you. Example:
  `grepWinUi.exe /SearchString=TODO /FileNames=*.cs /FolderName=d:\src Search SaveResult=todo /CloseAfterCommandsDone`
  or with a saved search: `grepWinUi.exe OpenQuery=todo.json /FolderName=d:\other Search SaveResult=todo`
  or for a batch file: `grepWinUi.exe OpenQuery=todo Search SaveText=todo.txt /CloseAfterCommandsDone`, then `type todo.txt`

## Install

Run `grepWinUi-<version>-setup.exe` (64-bit Windows 10 or 11). No admin rights and no other installation needed: .NET is
included. It installs for the current user in `%LocalAppData%\Programs\grepWinUi`, with a Start menu entry and, if
ticked, a desktop icon. **"Search with grepWinUi"** in the right-click menu of a folder, and of the empty area inside an open
folder, opens the search dialog with this folder (Windows 11: under "Show more options"); a checkbox in the setup turns it
off. A newer setup replaces the installed version. Your settings (`%AppData%\GrepWinUi`) are kept,
also when you uninstall (Windows Settings → Apps). If the Microsoft WebView2 Runtime is missing (a few Windows 10 PCs), the
setup offers its download. The setup is not signed, so Windows may warn about an unknown publisher.

To create the setup file: `build\create_install.bat` → `artifacts\installer\`. This needs
[Inno Setup](https://jrsoftware.org/isinfo.php) on the building PC only (`winget install --id JRSoftware.InnoSetup.7 -e`).

## Build and run

Needs the free .NET SDK 10 or newer (no Visual Studio needed). From the repository folder:

```
dotnet build GrepWinUi.slnx
dotnet test GrepWinUi.slnx
dotnet run --project src/GrepWinUi.App
```

Or use the batch files in `build\`: `build_debug.bat`, `build_release.bat`, plus `_rebuild`, `_clean`
and `_detailed` variants. All of them call `build.bat [Debug|Release] [extra args]`. 







