# netGrepWin: test windows for search strings

Notes from reading the old code (read only), for step 57 of grepWinUi.

- Tools → Test Text Search (`frmTestTextSearch`) and Test Regular Search (`frmTestTRegularExpressionSearch`): two almost equal
  windows, not modal. The second one starts with "Use Regular expression" ticked.
- Search string (list with the search string tokens), Whole words only, Match Case, Use Regular expression, Stop after first
  Match, Lines with no match; text to search in; result below as matching lines page (`clsSearchInLines.DoSearchInLines`).
- "Start search" searches; nothing happens while typing. Groups are not shown.
- Load / Save 01 to 03: search string and text in slots (`clsTestTextSearchData`, `clsTestRegExSearchData`); slot 0 = the last one.
