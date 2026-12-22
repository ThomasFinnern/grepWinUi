# netGrepWin: Select all and copy file/folder names

Notes from reading the old code (read only), for step 55 of grepWinUi.

- Search → Select all (Ctrl+A): menu entry without code.
- Tools → Copy result file/folder names 2 clipboard: `frmSearchResultView.CopyFileNames2Clipboard` opens
  `frmCopyFileNames2ClipBoard` (modal) with the paths of all found files.
  - Radio buttons: file names (standard), file names without extension, file names with path, path of all files.
  - Checkboxes "View doubles" and "Word Wrap"; preview text box; buttons "Copy 2 clip board" (window stays open) and Exit.
  - The choice is not remembered (only a "todo" comment).
  - Bug: without doubles it checks `OutPathFileNames.Contains(name)` on the whole text, so a name that is part of an
    earlier one is dropped (`a.cs` after `data.cs`, `d:\src` after `d:\src\app`).
- Tools → Copy search ID 2 clipboard: copies `SearchProperties.IdSearchQueryDistinguishView()` (for step 58).
