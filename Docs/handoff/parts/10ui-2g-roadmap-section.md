#### Phase 10ui-2g — a language deleted meanwhile, sitemap files and list, the Languages list's uses — DONE (2026-11-29)
Built on branch `phase-10ui-2g` from `ae3949aa` (rework-2026 after 10ui-2e), beside 10ui-2d (Editors and Media) and
10ui-2f (the Sort panel, Actions menus, the editing panels as forms). It fixes the language and sitemap items 10ui-2e
recorded, each decided Umbraco's way by the coordinator; behaviour changes allowed, the UI in the convention of
Docs/AdminUI.md "Typography and page layout" (the typography guard's list stays empty). No migration: the sitemap
file record is `GlobalData`. Recorded as D450–D453.
- **ZA-585 (Low), D453:** a page's language set to a language another admin deleted meanwhile (Culture & Domains
  open) failed on the foreign key with the database's message, and so did a version restore whose block snapshot had
  such a language. `StageContentAsync` (every page and block a save writes) refuses a new or changed `LanguageId`
  that is not a language: "Language not found", keyed `LanguageId`; the no-blocks save says the same when the
  language goes between the check and the save; Culture & Domains shows it under its language box and reads the
  languages again (a box that had the deleted one shows none, as it would save; a domain row's too). A restore keeps a
  block's own language when its snapshot's is gone (a block made again has none). Tests:
  `Languages/ContentLanguageTests` (5 for ZA-585, on SQLite, PostgreSQL and SQL Server: Culture & Domains' save, the
  editor's save with blocks, a kept language, a stale copy refused as changed by someone else, the restore; the three
  refusals fail without the fix, seen).
- **ZA-586 (Low), D451:** a deleted or renamed sitemap's file stayed in the web root and was served. The generator
  records the files it writes per server and web root (`GlobalData` `SeoSitemapFiles:{machine}:{hash}`, before each
  first write) and removes the recorded ones no sitemap names: at start-up, every six hours, and at once on the server
  where the Sitemaps page changed one (`RequestRun`, a bounded channel; the generator is one singleton, still the
  hosted service D61 switches). It never writes over or removes a file it did not write (a sitemaps.org file from
  before the record is taken on); a file name that is not plain is neither written nor removed; an unreadable stored
  list writes and removes nothing; one sitemap that fails leaves the others. Tests: `Seo/SitemapFilesTests` (5, on
  the three databases: rename and delete at once, the next run after a stop, a site's own file and one from before,
  an unreadable list, a name with a path).
- **ZA-587 (Low, older), D452:** the Sitemaps page saved its own copy of the whole list, so a second admin's save lost
  the first one's change. Each add, edit or delete is applied to the stored list (`SeoSitemapList`, internal), Umbraco's
  per-item save; a change that no longer fits is refused with a message; the stored list keeps no copy of each root
  page any more. The New sitemap panel refuses a name whose file another sitemap writes, or that makes no file name,
  under the name with the panel open. Checked: Redirects, Languages and Dictionary save rows one at a time; Global
  Settings is one item (ZA-601 recorded). Tests: `Admin/SitemapListTests` (two admins' changes both kept, an edit of a
  deleted one refused, a root page or file name taken, an unreadable list never saved over, the name checks, the
  page's wiring).
- **ZP-270 (adopted), D450:** the Languages list has a Default column (a tick, "The default language" for a screen
  reader) and a Used by column (pages, with those in the recycle bin, domains, dictionary texts; the default language
  "Pages with no other language" first; else "Not used"), from the new `ILanguageService.GetLanguageUsagesAsync`, one
  grouped query per kind for the rows shown; the fixed columns got widths so a name fits at 1280. Tests: the counts
  on the three databases (`ZP270_…`), the column text, the rendered grid.
- **`doublecheck`, then `/audit changed`** (a fresh diff reviewer and a unit reviewer of the language service, the
  content save and restore and the sitemaps, read-only, `audit-ae3949a-10ui2g`). Nothing Critical or High. Found and
  fixed: the name checks ran after the panel had closed, losing its input (Medium, ZA-421's pattern; now in the panel);
  a stale copy was told "Language not found" instead of "changed by someone else"; Culture & Domains' boxes kept a
  deleted language; an unreadable stored list read as none (the generator would have removed every file it wrote, and
  a change saved over it); the record was saved after the file was written; a sitemap named like a site's own file
  wrote over it and then removed it; a non-Latin name was told it needed "a letter"; one failing sitemap stopped the
  run; the default language's Used by overstated what it covers.
- **Recorded for Phase 12:** **ZA-600 (Low)** a sitemap file in the project's `wwwroot` when the site is built or
  published becomes a static web asset, so after the generator removes it `MapStaticAssets` answers 200 with an empty
  body (seen on the dev site: it had run before a rebuild); **ZA-601 (Low)** Global Settings saves the whole copy it
  loaded, so another admin's change, or the default language a culture change follows (D433), is undone by its next
  save; **ZA-602 (Low, older)** pages restricted to members (Public access) are listed in the public sitemap;
  **ZA-603 (Low, older)** a version whose block is of an element type deleted since cannot be restored (foreign key).
  Proposal **ZP-290** (Low/Small): the generator notices a sitemap change made on another server within minutes (a
  cheap check of the stored list's `DateUpdated`), not at its next six-hourly run.
- **Verification:** Release build 0 warnings; full suite (see the report's header line) on SQLite, PostgreSQL, SQL
  Server LocalDB and Redis; the localisation, accessibility, typography, grid-column and public-API guards pass (one
  new public type in the snapshot). Browser (the dev site on a scratch copy of the sample database, port 5690,
  Playwright, Chromium; `10ui2g-browser`): the Languages page in both themes at 1280, 1440 and 1920 (axe-core: none;
  Tab from Create reaches the first name with no new stop, the new columns have none; the tick's hidden text, the Used
  by texts); the Sitemaps page by keyboard in both themes with two tabs as two admins (a rename writes the new file and
  the old one answers 404 at once; a delete in the second tab survives the first tab's edit; an edit of a sitemap the
  other deleted is refused, the list then empty, the files gone); Culture & Domains with a language deleted in the
  other tab (the message under the box, `aria-invalid` and `aria-describedby` on it, the focus there, the list without
  the deleted language; axe none). axe on the refused sitemap: Radzen's error notification only (ZA-581). Not verified
  in the browser: the New sitemap panel's name refusals (tests on the check, the page's wiring scanned), a web farm
  (two servers; reasoned and the record's tests), a version restore (tests).
- **Shared files** outside this part's own: `ContentService.Save.cs`, `ContentVersioningService.cs`,
  `LanguageService.cs`, `ILanguageService.cs`, `LanguageUsage.cs`, `Languages.razor` (two columns, widths),
  `CultureDomains.razor` (the language box's message, a refresh helper), `SeoSitemaps.razor`, `NewSitemap.razor` (a
  `TakenFileNames` parameter and one check), `SitemapGeneratorService.cs`, `SeoSitemapStartUp.cs`, the resx files (keys
  appended: Components `Settings`, `Seo`), `PublicTypes.txt`, `ListDeleteAndOpenTests.cs`, Docs `AdminUI.md`
  ("Dialogs", the validation keys), `Services.md` ("Deletes", "Background jobs").
- **Release notes (D18):**
  - **Breaking:** `ILanguageService` has a new member, `GetLanguageUsagesAsync` (a site's own implementation adds it).
    A content save refuses a `LanguageId` that is not a language ("Language not found", keyed `LanguageId`; it failed
    with a database error).
  - Changed: the sitemap generator removes the sitemap files it wrote that no sitemap names any more (a sitemap
    deleted or renamed), runs at once on the server where a sitemap is changed, and never writes over a file in the
    web root that is not a sitemap; a sitemap deleted or renamed before this version leaves its file, to be removed by
    hand once. The Sitemaps page saves one change at a time on the stored list; a name whose file another sitemap
    writes is refused. A version restore keeps a block's language when the version's was deleted. The Languages list
    shows the default language and what uses each.
  - Added: `GetLanguageUsagesParameters`; a `GlobalData` row per server, `SeoSitemapFiles:…`, the generator's record.
  - Text: new keys `settings_languageDefault`, `settings_languageIsDefault`, `settings_languageUsedBy`,
    `settings_languageNotUsed`, `settings_languageUsage*`, `seo_sitemapDeletedMeanwhile`, `seo_sitemapFileNameTaken`,
    `seo_sitemapNameNoFileName`, `seo_sitemapsUnreadable`.
