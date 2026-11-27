# netGrepWin: Replace

Notes from reading the old code (read only), for steps 32 / 32b of grepWinUi.

## Menu and dialog
- Search → Replace (`replaceToolStripMenuItem_Click`): active result form →
  `RequestReplacePropertiesInputDoReplace()`; without one a message and New search.
- `frmReplaceProperties` ("Replace properties"): search string (shown, from the query), replace string
  (dropdown: current value + `Global.ReplaceStringTokens`), checkboxes "Replace in selected files" (ToDo, no
  effect), "Confirm each replace", "Create Backup", "Replace original file", "[+]" section "Use backup folder"
  with a folder dropdown (`Global.BackupFoldersToken`) and "...". Buttons Replace, Exit (keeps the values),
  Cancel. The values are stored in the query (`clsSearchProperties.ReplaceString`, `bConfirmEachReplace`,
  `bCreateBackup`, `bReplaceOriginalFile`, `bUseBackupFolder`, `BackupFolder`; a bug stores the checkbox
  text as backup folder).
- After the replace the result is not refreshed.

## Replace (`clsReplaceInFiles`, `clsReplaceInFile.DoReplaceInFile`)
- For every file of the current result, with the **stored hits** of the search (no new search).
- "Confirm each replace": Yes / No message per file.
- Backup name: `<folder or backup folder>\<name without extension>.bk!` (a.cs and a.txt share one name).
  Without "Create Backup" an existing `.bk!` leads to `.bk!2` … `.bk!5`; with it the old one is deleted.
- "Replace original file": the file is renamed to the backup name and written new; else the result goes to
  `name.New.ext`. Without "Create Backup" the renamed file is deleted at the end.
- Reads and writes with `Encoding.Default` (ANSI) and `WriteLine` (CRLF): UTF-8 / UTF-16 files and LF line
  ends get changed. Each stored matching line (`MatchingLineResult(index)`) is rebuilt from its stored text:
  text before a hit + replace string + … (literal, no RegEx groups).
