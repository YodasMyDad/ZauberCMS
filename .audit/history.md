# ZauberCMS Audit History

Append-only record of what each audit run and Roadmap phase fixed, resolved, closed or declined, newest first,
with how it was verified. Open items are in [report.md](report.md); IDs are never reused. Until 2026-11-27 this
was the "Fixed" section of `report.md`, so older Roadmap notes that say "Details: audit report" mean this file.

Each run adds one section at the top of "Fixed, resolved, closed and declined" (see the audit skill, §9), and
one line at the top of the run log.

## Run log

Sample database FK fix (2026-12-03, on `rework-2026`; ZA-1572; not an audit run): cleared 53 dangling `LastUpdatedById` references (`ZauberContent` 37, `ZauberContentTypes` 16) in tracked `ZauberCMS.Web/app.db` so fresh clones migrate cleanly through `20261201221444_AddContentCreatedById` without `SQLite Error 19: FOREIGN KEY constraint failed`; added failing-first `MigrationTests.Sample_site_database_migrates_cleanly_with_no_broken_foreign_keys` (6/6 passing in Release, 0 warnings). Used: ZA-1572. Next free: **ZA-1573, RV-567, D509**.
Post-P9 user feedback fixes (2026-12-03, on `rework-2026`, `14b92b02`, `8aeb3262`; ZA-1570, ZA-1571; not an audit run): fixed Radzen context-menu toggle reopening across all 11 admin menu triggers (`ZA-1570`), fixed Block List expanded-preview Shadow DOM unmount flash on edit/reload, hardened `BlockPreview`/`block-preview.js` stylesheet handling, added opt-in `BlockListEditorSettingsModel.ExpandPreviewsByDefault` (`ZA-1571`), and wrote `Docs/UpgradingToV5.md` linked from `ReadMe.md`. Verified in Release: `dotnet build ZauberCMS.sln -c Release` 0 warnings / 0 errors; `build_tokens.py --check` ok; `ZauberCMS.Components.Tests` 1,411 passed / 2 skipped (`ZA-472`) / 0 failed; `ZauberCMS.Core.Tests` 2,357 passed / 596 skipped (SQL Server env not set) / 0 failed; full `ZauberCMS.Admin.E2E` 551 passed / 51 skipped / 0 failed (0 axe WCAG 2.2 AA violations). Used: ZA-1570, ZA-1571. Next free: **ZA-1572, RV-567, D509**.
UI programme P9 (2026-12-02, lanes p9a–p9c + fresh 2-part review + fix lanes p9f1–p9f2 + final verification on `rework-2026`, `34e81daa`…`803423f5`, D508, RV-565–RV-566; not an audit run): completed the final accessibility and polish sweep (`R9.1`–`R9.6`). Built `Wcag22SweepTests`, `KeyboardJourneyTests`, `MotionTests.Reduced_motion_disables_transitions`, `DarkThemeSweepTests`, `TreeKeyboardTests.Focus_survives_expand_and_refresh`, WCAG 2.1 → 2.2 AA docs + `D508`, `.resx` wording pass (23 keys refined in place across 11 files, 0 added/removed, 0 duplicates; `C:/Projects/ZauberCMS-artifacts/r9.4-wording-diff.md`), `ZP-340` adopted in part (`RV-566`, `Screens.cs` 35 → 40), and final `after-p9/` (40/40 snapshots, 0 axe violations across 160 runs, 0 keyboard traps across 80 walks) + 100 side-by-side before/after pairs (`C:/Projects/ZauberCMS-artifacts/pairs-p9/`). Fixed **ZA-1507…ZA-1509**, **ZA-1525…ZA-1526**, **ZA-1550…ZA-1569** (all 18 fresh-review findings fixed failing-first + 2 full-suite E2E fixes). Final verification at `803423f5`: Release build 0 warnings; `build_tokens.py --check` ok; `contrast.py --check` 58 pairs/mode ok; CSS balance 0; 0 `.resx` duplicates; `ZauberCMS.Components.Tests` 1,408 passed / 2 skipped (`ZA-472`) / 0 failed; `ZauberCMS.Core.Tests` (SQLite, PostgreSQL, SQL Server `MORPHEUS`, Redis) 2,953 passed / 0 skipped / 0 failed; whole `ZauberCMS.Admin.E2E` run alone 549 passed / 51 skipped / 0 failed (grand total: **4,963 tests: 4,910 passed, 53 skipped, 0 failed**; + **40/40** gated `BaselineSnapshotTests` = **4,950 passed**). Sole open finding: **`ZA-472`** (held on Radzen 13.4.0, no upstream issue raised). Used: ZA-1507…ZA-1509, ZA-1525…ZA-1526, ZA-1550…ZA-1569, RV-565, RV-566, D508 (ZA-1510…ZA-1524, ZA-1527…ZA-1549, RV-555…RV-564 unused, skipped). Next free: **ZA-1570, RV-567, D509**.
UI programme P8 final verification (2026-12-02, lead on `rework-2026`, `5b6fda6a`; not an audit run): fixed 3 defects surfaced by the first whole-suite E2E run on `b7a3aa62` — **ZA-1504** (4 P8 dashboard filter inputs switched from controlled `RadzenTextBox` to `@bind`/`@bind:event="oninput"` so fast typing never drops characters, matching ZA-1350), **ZA-1505** (hand-rolled `getAnimations()` waits in `TypeFlowsTests`/`TypeStructureTests`/`TypeFlowsShots` switched to `AxeReport.SettledAsync` so `.zauber-ws-head` scroll-timeline animations on `/admin/structure` never time out), and **ZA-1506** (`BlazoredModal.razor.js` `take()`/`panelOpened()` guarded by `isTopPanel(dialog)` so a lower panel's animation end never steals focus from a newly stacked upper panel). Final verification at `5b6fda6a`: Release build 0 warnings; `build_tokens.py --check` ok; `cssbalance.py` 0 (`zauber-components.css`, `zauber-theme.css`, `account.css`); 0 `.resx` duplicates; `ZauberCMS.Components.Tests` 1,408 passed / 2 skipped (ZA-472) / 0 failed (incl. `TypographyGuardTests` 167/167); `ZauberCMS.Core.Tests` on SQLite, PostgreSQL, SQL Server and Redis 2,953 passed / 0 skipped / 0 failed; whole `ZauberCMS.Admin.E2E` run alone 536 passed / 46 skipped (gated snapshots/shots) / 0 failed (grand total: **4,945 tests: 4,897 passed, 48 skipped, 0 failed**). Open findings: **ZA-472** only (ZA-713 and ZA-1351 closed in P8). Used: ZA-1504…ZA-1506. Next free: **ZA-1507, RV-555**.
UI programme p8x (2026-12-02, lane `p8x` on `ui-p8x` from `b014e3a0`, `87d98a19`, `e98cf3ef`; not an audit run): after-P8 visual comparison against all 109 approved P8 mock-up pairs (`C:/Projects/ZauberCMS-artifacts/pairs-p8/`, 58 screen/state combinations across R8.1–R8.6 at 1440 light/dark and 390 light), WCAG 2.2 AA axe sweep across all 111 initial captures + 15 fixed re-captures (126 runs, **0 violations**), and 3 end-to-end P8 keyboard journeys (`P8KeyboardJourneyTests`). Fixed all 4 `(a)` visual defects across 15 pairs (**ZA-1500…ZA-1503**, `87d98a19`), each with failing-first regression tests (`P8MockupPairsTests` 7 cases, `DashboardReviewFixesTests.ZA1501_*`), re-captured and visually verified clean in `pairs-p8/fixed/` (**0 open `(a)` defects**). Release build 0 warnings; `build_tokens.py --check` ok; `cssbalance.py` 0 (`zauber-components.css`, `account.css`, `zauber-theme.css`); `ZauberCMS.Components.Tests` 1,408 passed / 2 skipped (ZA-472) / 0 failed (incl. `TypographyGuardTests` 167/167); Core guards (`ZauberTextResourceTests`, `PublicApiTests`) 17/17; targeted P8 E2E (8 classes) 36 passed / 2 skipped (gated shot runners) / 0 failed. Used: ZA-1500…ZA-1503 (ZA-1504…ZA-1506 later used by P8 final verification `5b6fda6a`; ZA-1507…ZA-1519 and RV-545…RV-554 unused).
UI programme p8f3 (2026-12-02, lane `p8f3` on `ui-p8f3` from `5fcb2ccd`, `c5adef95`, `a3beb3ea`, `986893cb`; not an audit run): fixed all 9 findings from the fresh Phase P8 system-states/ZA-1351/cross-cutting review (`review-p8/system-states-and-crosscutting-findings.md`, plus `r8b` #1–#2 on `AdminAddressRefused`), **ZA-1490…ZA-1498**, each code fix verified failing-first (L-10). Release build 0 warnings; `ZauberCMS.Components.Tests` 1,381 passed / 2 skipped (ZA-472) / 0 failed (incl. `TypographyGuardTests`, `CircuitNavigationDeferralTests` 11/11, `AdminErrorBoundaryTests`, `RedirectNotAuthorizedTests`); Core `AdminAccessTests` + `ZauberTextResourceTests` + `PublicApiTests` 76/76; targeted E2E (`SystemStatesTests`, `UsersTests`, `PreviewTests`, `SmokeTests`) 21 passed / 1 skipped (gated shots) / 0 failed. Used: ZA-1490…ZA-1498 (ZA-1499 and RV-540…RV-544 unused, skipped, not to be filled).
UI programme p8f1 (2026-12-02, lane `p8f1` on `ui-p8f1` from `5fcb2ccd`, `17c178da`, `89040ef1`, `e7861b52`, `37b3b9f6`; ZA-1465–ZA-1478, RV-530; not an audit run): fixed all 14 findings (4 High, 5 Medium, 5 Low) from the fresh P8a review (`dashboards-and-empty-states-findings.md`), each with failing-first regression tests (L-10). Release build 0 warnings; CSS brace balance 0; `ZauberCMS.Components.Tests` 1,398 passed / 2 skipped (ZA-472) / 0 failed (incl. `TypographyGuardTests`, `DashboardReviewFixesTests`, `ContentDashboardLayoutTests`, `SectionDashboardsTests`); Core 3-DB (`DashboardQueryTests*`, `ZauberTextResourceTests`, `PublicApiTests`, `*Role*`, `*Membership*`) 37/37 + 215/215 passed on SQLite, PostgreSQL & SQL Server; targeted E2E (`ContentDashboardTests`, `DashboardsTests`, `EmptyStatesTests`, `SmokeTests`) 13/13 passed with 0 axe WCAG 2.2 AA & 0 `landmark-unique` violations. Used: ZA-1465…ZA-1478, RV-530 (ZA-1479, RV-531…RV-534 unused, skipped, not to be filled).
UI programme p8f2 (2026-12-02, lane `p8f2` on `ui-p8f2` from `5fcb2ccd`, `728ac3b2`, `00f9d719`; RV-535–RV-536; not an audit run): fixed Phase P8 fresh-review (`review-p8/account-and-installer-findings.md`) findings #3–#7 across R8.4 account/fallback pages and R8.5 installer — **ZA-1480** (`account-password.js` idempotency + `/Account/*` stripping `blazor-enhanced-nav`), **ZA-1481** (`s11-h` `"Log out"` 44px touch target via `.zauber-account-linklist`), **ZA-1482** (`prefers-color-scheme: dark` fallback without `ZauberAdminTheme` cookie on SSR account/fallback pages while honouring an explicit light cookie), **ZA-1483** (`InstallerAssets` `--zauber-font-mono` token alignment + `DescribePasswordRules` disclosing `RequiredUniqueChars > 1` via `installer_passwordUniqueChars_{one,other}`), and **ZA-1484** (expanded `AccountTests`, `AccountPagesTests`, `InstallerTests` coverage). Every bug fix verified failing-first (L-10). Release build 0 warnings; `cssbalance.py` 0 (`account.css`, `zauber-theme.css`); `build_tokens.py --check` ok; `ZauberCMS.Components.Tests` 1,378 passed / 2 skipped (ZA-472) / 0 failed (incl. `TypographyGuardTests`, `ThemeGuardTests`, `AccountPagesTests`, `InstallerPageTests`); Core filtered (`InstallerMiddlewareTests`, `ZauberTextResourceTests`, `PublicApiTests`, `AdminAccessTests`) 107/107; targeted E2E (`AccountTests`, `InstallerTests`, `ThemeTests`, `SmokeTests`) 34 passed / 1 skipped (gated shots) / 0 failed. Used: ZA-1480…ZA-1484, RV-535, RV-536 (ZA-1485…ZA-1489, RV-537…RV-539 unused, skipped, not to be filled).
UI programme p8c (2026-12-02, lane p8c on `ui-p8c` from `3deed80e`, RV-510–RV-511; not an audit run): R8.5 installer redesign (`account/j05-a`–`j05-o`) on inline design tokens and SVG icons (preserving ZA-1400 with new real-browser E2E coverage) plus **ZA-1435** (`InstallerPage.PaneState` wrong rail step states on "Installed with warnings" and "Too many attempts", verified failing-first in `InstallerPageTests.Message_pages_show_the_right_step_states`). Release build 0 warnings; `ZauberCMS.Components.Tests` (incl. `TypographyGuardTests` and `InstallerPageTests`) passing; Core Installer/Resource/PublicApi on SQLite, PostgreSQL & SQL Server 141/141; E2E `InstallerTests` + `SmokeTests` passing with 0 axe WCAG 2.2 AA violations across light/dark/390. Used: ZA-1435, RV-510–RV-511 (ZA-1436…ZA-1449, RV-512…RV-519 unused, skipped, not to be filled).
UI programme p8d (2026-12-02, lane `p8d` on `ui-p8d` from `3deed80e`, RV-520–RV-523; not an audit run): R8.6 admin system states (`AdminNotFound` `j06-a`, `AdminNoAccess` `j06-b`, static SSR `AdminAddressRefused` `j07-a`, `AdminErrorBoundary` `s12-c`, `#blazor-error-ui` `s12-a`) and **ZA-1351** fixed (`5195540d`, failing-first `CircuitNavigationDeferralTests`). Release build 0 warnings; `ZauberCMS.Components.Tests` 1,360 passed / 2 skipped (ZA-472) / 0 failed (incl. `TypographyGuardTests`, `AdminErrorBoundaryTests`, `CircuitNavigationDeferralTests`); Core `AdminAccessTests` + `ZauberTextResourceTests` + `PublicApiTests` 76/76; targeted E2E (`SystemStatesTests`, `SmokeTests`, `PreviewTests`) 15 passed / 1 skipped (gated shots) / 0 failed (16/16 with `ZAUBER_P8D_SHOTS=1`, 0 axe WCAG 2.2 AA violations across 1440 light/dark and 390 light). Used: ZA-1351 closed (none of ZA-1450…ZA-1464 needed), RV-520…RV-523 (RV-524…RV-529 unused, skipped, not to be filled).
UI programme p8b (2026-12-02, lane p8b on `ui-p8b` from `3deed80e`, RV-500–RV-501; not an audit run): R8.4 account pages (J01–J04) and site fallback pages (J08), split `BlankLayout` with bundled `hat.jpg`, SSR Show password toggle (`account-password.js`), and **ZA-1420** fixed (static SSR password inputs no longer echo posted plaintext passwords back into HTML on refused POSTs; failing-first test `AccountTests.Refused_post_does_not_send_the_password_back`). Release build 0 warnings; `build_tokens.py --check` ok; Components 1,361/1,363 (2 skipped: ZA-472); Core filtered on SQLite, PostgreSQL & SQL Server 232/232; E2E `AccountTests`, `SmokeTests`, `PreviewTests`, `ThemeTests` 36/36 (0 axe violations across all account & fallback states at 1440 light/dark and 390 light). Used: ZA-1420, RV-500, RV-501 (ZA-1421…ZA-1434, RV-502…RV-509 unused, skipped, not to be filled).
UI programme p8a (2026-12-02, lane p8a on `ui-p8a`, `1efc153c`, `96931b9a`, `3e47a965`, RV-490–RV-491; not an audit run): R8.1 (empty states & closed-section links), R8.2 (`SectionDashboards` tabs only for ≥2 dashboards, Content dashboard card stack, C13 `UnpublishedContentList` side panel, closing **ZA-713** with failing-first axe `landmark-unique` regression test), and R8.3 (Media, Structure, Settings, Users landings on shared card/list pattern). Also fixed ZA-1401 (100-item unpublished count cap & `PropertyData` over-fetch), ZA-1402 (stray "Create content type" on Settings & `perm_media` icon on Media), and ZA-1403 (unguarded cross-section links in `ContentTypeDeleteRefusal`, `MediaPickerProperty`, `ContentPickerProperty`, and missing empty state on `Languages`). Release build 0 warnings; bUnit 1,356/1,358 (2 skipped: ZA-472; incl. `TypographyGuardTests` & `SectionDashboardsTests`); Core guards + 3-DB `DashboardQueryTests` 23/23 (SQLite, PostgreSQL, SQL Server); targeted E2E 13/13 (0 axe WCAG 2.2 AA & 0 `landmark-unique` violations; 24 after-shots in `C:/Projects/ZauberCMS-artifacts/after-p8/p8a/`). Used: ZA-713 (closed), ZA-1401…ZA-1403, RV-490, RV-491 (ZA-1404…ZA-1419, RV-492…RV-499 unused, skipped, not to be filled).
Installer fix ZA-1400 (2026-12-02, on `rework-2026`; not an audit run): validated configured `IdentityOptions.Password` rules directly on the installer's **Create the administrator** step before advancing past Continue/Enter, showing the localised `membership_identityPassword*` error inline under `#admin-password` (`role="alert"`, `aria-invalid="true"`, live re-check on input) while keeping server-side Identity validation as the backstop. Release build 0 warnings; `InstallerMiddlewareTests` + `InstallServiceTests` + `PublicApiTests` + `ZauberTextResourceTests` 64/64 passed (two new `ZA1400_*` tests, first seen failing before the fix); `TypographyGuardTests` 167/167 passed. Used: ZA-1400. Next free: ZA-1401, RV-490.
UI programme p4x (2026-12-02, lane p4x on `ui-p4x` from `194d468c`, RV-476; not an audit run): after-P4 visual comparison against all 69 approved P4 mock-up pairs (`C:/Projects/ZauberCMS-artifacts/pairs-p4/`, 42 screen/state combinations at 1440 light/dark and 390 light), WCAG 2.2 AA axe sweep on all 69 shots plus P4 snapshot screens (`D01`, `D02`, `D04`, `D06`), and end-to-end P4 keyboard journeys (`BlockListKeyboardJourneyTests`). Fixed all 3 `(a)` visual/axe defects across 9 pairs (**ZA-1385**, **ZA-1386**, **ZA-1387**, `f4b6c341`), each with a failing-first regression test (`P4MockupPairsTests`) and re-shot clean in `pairs-p4/fixed/`, plus updated `NestedBlocksTests.Nested_list_under_min_joins_page_summary` for RV-475's empty block list text. Release build 0 warnings; bUnit 1353/1355 (2 skipped: ZA-472); Core guards (`PublicApiTests`, `ZauberTextResourceTests`) 17/17; targeted P4 E2E 92/92; axe 0 violations across all 69 pair shots and 4 snapshot screens. Used: ZA-1385…ZA-1387, RV-476 (ZA-1388…ZA-1399, RV-477…RV-489 unused, skipped, not to be filled). Next free: ZA-1400, RV-490.
UI programme p4f1–p4f3 (2026-12-02, parallel fix lanes `ui-p4f1`, `ui-p4f2`, `ui-p4f3` + glue `c7d7cf17`, RV-475; not an audit run): ZA-1350 (catalogue search losing typed letters) and all 33 deduplicated findings of the fresh three-part P4 review (`review-p4/*.md`: Core & data, block list UI & settings, block panels & scopes), ZA-1352…ZA-1384, each fixed with a regression test seen failing first (L-10). Release build 0 warnings; bUnit 1353/1355 (2 skipped: ZA-472); Core guards 17/17; Core 3-provider block suites 169/169; targeted P4 E2E 64/64. Used: ZA-1350, ZA-1352…ZA-1384, RV-475. Next free: ZA-1385, RV-476.
UI programme p5g (2026-12-02, lane p5g on `ui-p5g`, RV-473–RV-474; not an audit run): the rest of ZA-1299, the after-P5 pairs' (a)s lane p5f left open (`pairs-p5`), fixed, each with its regression test; ZA-1340 (a focused text box had no 2px ring) ZA-1341 (the footer's current crumb) and ZA-1342 (a drop-down's and a colour box's keyboard ring) found and fixed in the lane. Used: ZA-1340…ZA-1342, RV-473, RV-474 (ZA-1343…ZA-1349 unused, skipped, not to be filled).
UI programme P7x (2026-12-02, lane p7x on `ui-p7x`, RV-430–RV-436; not an audit run): the after-P7 comparison with the approved mock-ups (`pairs-p7`): ZA-1240 (the snapshot suite's users list at 768px and below), ZA-1243…ZA-1257 (the pairs' defects), and the lead's items ZA-1241, ZA-1242 (a role property's panels) and ZA-1258 (a confirm took a moved-on focus back to Cancel: the SEO redirect test's flake), each fixed with its regression test. Used: ZA-1240…ZA-1258, RV-430…RV-436 (ZA-1259 and RV-437…RV-439 unused, skipped, not to be filled).
UI programme p5f (2026-12-02, lane p5f on `ui-p5f`, RV-450–RV-455; not an audit run): the P5 review's fixes, ZA-1280…ZA-1298 (the import's pages, access at the write, null shapes, parent kinds, the unpublished badge, the second copy, live reads, the folder flip, Used by reads, the empty alias, the type page's focus, Enter in the tags, one confirm, Change tab with one tab, a describedby, Change alias's tests), and ZA-1299, the after-P5 comparison with the approved mock-ups (`pairs-p5`), its (a)s in part (the rest open in `report.md`). Used: ZA-1280…ZA-1299, RV-450…RV-455 (RV-456…RV-459 unused, skipped, not to be filled).
UI programme p6f (2026-12-02, lane p6f on `ui-p6f`, RV-440–RV-447; not an audit run): P6's fix lane. The fresh P6 review's 14 findings (ZA-1260…ZA-1273, among them a replaced media file left on disk and served, ZA-1260, and a Folder-only picker taking files, ZA-1261), ZA-1165 (one Tab leaves every view bar), ZA-1274 and ZA-1275 (axe on every P6 screen) and ZA-1276…ZA-1279 (the after-P6 comparison with the mock-ups, `pairs-p6`), each fixed with its regression test seen failing first. Used: ZA-1165, ZA-1260…ZA-1279, RV-440…RV-447 (RV-448, RV-449 unused, skipped, not to be filled).
UI programme p7f (2026-12-02, lane p7f on `ui-p7f`, RV-410–RV-415; not an audit run): the P7 review's fixes, ZA-1210…ZA-1220 (the D68 check asked again at the write, the users list's stale role and Show more, Delete on a role you may delete, the users' paging test, the sitemaps' repeated root, Show more after an edit or a delete, the SEO Stop's focus, the confirm's alert, AdminUI.md) and ZA-1221 (a flaky axe run, the same as ZA-1207), each with its regression test. Used: ZA-1210…ZA-1221, RV-410…RV-415 (ZA-1222…ZA-1229 and RV-416…RV-419 unused, skipped, not to be filled).
UI programme p6b (2026-12-02, lane p6b on `ui-p6b`, RV-380–RV-385; not an audit run): R6.3, the media item workspace, and R6.4's last part (the old Create folder addresses). ZA-1166 (a media use inside a block named the block) fixed with its test; ZA-1165 (a view bar keeps the first Tab) found and left open in `report.md` (its fix is shared by every workspace). A fresh review of the lane's diff found its own slips (Details removed while Info showed, Info given the unsaved item, the focus after Remove, a binned image with no file, the "first 100" line at exactly 100, a block no page holds dropped), fixed in `11798142` with tests. Used: ZA-1165, ZA-1166, RV-380…RV-385 (ZA-1167…ZA-1179 and RV-386…RV-389 unused, skipped, not to be filled).
UI programme p5d (2026-12-02, lane p5d on `ui-p5d`, RV-400–RV-404; not an audit run): R5.6, R5.7, R5.12 and R5.16's last part, the type page's Structure and Settings views, a composition's Used by, create, copy and folders. ZA-1195 and ZA-1196 (lane p5a's two leftovers) recorded and fixed, each with a regression test seen failing first. Used: ZA-1195, ZA-1196, RV-400…RV-404 (ZA-1197…ZA-1204 unused, skipped, not to be filled).
UI programme P4, lane p4c (2026-12-02, on `ui-p4c`, RV-360–RV-365; not an audit run): the block catalogue in its own panel and the block panel stack (R4.3, R4.4, R4.12, R4.14). ZA-1135 found checking lane p4b's note (the list reloading after a move) and fixed with its test. Used: ZA-1135, RV-360…RV-365 (ZA-1136…ZA-1149 and RV-366…RV-369 unused).
UI programme p5c (2026-12-02, lane p5c on `ui-p5c`, RV-370–RV-375; not an audit run): R5.13, R5.16 (the Move panel and the delete refusals; its property and tab confirms left), R5.18, the type deletes, Move, Export and Import. ZA-1150 (a file that isn't JSON threw out of the type import, named in R5.18) and ZA-1151 (a merge left a 768px block of zauber-components.css open, met while taking the lane's shots) fixed, each with its regression test. Used: ZA-1150, ZA-1151, RV-370…RV-375 (ZA-1152…ZA-1164 and RV-376…RV-379 unused, skipped, not to be filled).
UI programme P4, merge lane p4m (2026-12-02, on `ui-p4m`, RV-405–RV-407; not an audit run): lanes p4b and p4a brought together, with the integration they left (R4.7 on the redesigned rows, the Not allowed row, the settings form on R5.5's pattern). ZA-1205 (nested rows read only the ids format) and ZA-1206 (the sample FAQ preview read its list as ids) found in the merge and fixed with their tests. ZA-1207 (a flaky axe check on the languages page, also on the base) fixed in its test. Used: ZA-1205…ZA-1207, RV-405…RV-407 (ZA-1208, ZA-1209 and RV-408, RV-409 unused, skipped, not to be filled)
UI programme P5b (2026-12-02, lane p5b on `ui-p5b`, RV-320–RV-328; not an audit run): the editor picker and the property settings panels (R5.4, R5.5, R5.11, R5.14, R5.15). ZA-1075 found by the lane's axe test and fixed with it. Used: ZA-1075, RV-320…RV-328 (ZA-1076…ZA-1089 and RV-329 unused).
UI programme p7b (2026-12-02, on `ui-p7b`, RV-390–RV-398; not an audit run): Roadmap R7.5, the SEO checker page, panel and property tab, the redirects and sitemaps lists and panels. ZA-1180 (the panel never ran), ZA-1181 (every SEO check given no page), ZA-1182 (the word count check vanished for a long page) and ZA-1183 (a sitemap offered element types, compositions and folders) found and fixed. Tests: see the section below. Used: ZA-1180…ZA-1183, RV-390…RV-398 (ZA-1184…ZA-1194 and RV-399 unused, skipped, not to be filled).
UI programme p7c (2026-12-02, on `ui-p7c`, RV-350–RV-356; not an audit run): R7.6–R7.8, the users list, the user page and the role page. ZA-1120…ZA-1123 found on the way and fixed, each with its test. Tests: see the section below. Used: ZA-1120…ZA-1123, RV-350…RV-356 (ZA-1124…ZA-1134 and RV-357…RV-359 unused, skipped, not to be filled).
UI programme P7a (2026-12-02, on `ui-p7a`, RV-340–RV-344; not an audit run): R7.1–R7.4, Global settings on the one editor surface and Languages, Dictionary and the audit log on the list pattern. ZA-1105 (a list editor's new value box kept the value added) found and fixed with its regression test. ZA-801 (named in the lane's brief) was already fixed in P3l (`5a9e84e0`, below). Tests: see the section below. Used: ZA-1105, RV-340…RV-344 (ZA-1106…ZA-1119 and RV-345…RV-349 unused, skipped, not to be filled).
UI programme p5a (2026-12-02, on `ui-p5a`, RV-310–RV-313; not an audit run): the content type workspace (R5.1–R5.3, R5.17, R5.19). ZA-1060 found while building R5.1 and fixed; ZA-1061…ZA-1066 found by the lane's fresh review of its diff and fixed before merge. Tests: see the section below. Used: ZA-1060…ZA-1066, RV-310…RV-313 (ZA-1067…ZA-1074 and RV-314…RV-319 unused, skipped, not to be filled).
UI programme P6a (2026-12-02, on `ui-p6a`, RV-330–RV-338; not an audit run): R6.1, R6.2, R6.4, R6.6, the Media section. A fresh review of the lane's diff found ZA-1090 (a defect from before the lane, recorded and fixed with its test) and the lane's own slips, fixed before it ended. Used: ZA-1090, RV-330…RV-338 (ZA-1091…ZA-1104 and RV-339 unused).
UI programme P4, lane p4b (2026-12-02, on `ui-p4b`, RV-300–RV-307; not an audit run): the block list's rows (R4.1, R4.2, R4.5, R4.13, R4.15). ZA-1045, ZA-1046 recorded and fixed with their tests. Used: ZA-1045, ZA-1046, RV-300…RV-307 (ZA-1047…ZA-1059 and RV-308, RV-309 unused).
UI programme P3x (2026-12-02, on `ui-p3x`, RV-280–RV-286; not an audit run): the after-P3 comparison with the approved mock-ups (`pairs-p3`): ZA-1005…ZA-1018 (a1–a14) recorded, then fixed, each with its regression test; its notes N1–N5 decided the Umbraco way (RV-280–RV-284); RV-285 and RV-286 are two fixes' calls. Tests: see the section below. Used: ZA-1005…ZA-1018, RV-280…RV-286 (ZA-1019…ZA-1024 and RV-287…RV-289 unused, skipped, not to be filled).
UI programme P3w (2026-12-02, on `ui-p3w`; not an audit run): P3's docs pass. ZA-987 (AdminUI.md and Services.md against the code: the content page's toasts, the user page's roles refusal, the audit rows' writers) and ZA-988 (P3's release notes: `ContentListView`'s break, new public parameters, the 230 text keys P3 added) fixed; the duplicates ZA-890 and ZA-900, and ZA-891, ZA-870 and ZA-840, noted. Tests: see the section below. Used: ZA-987, ZA-988 (ZA-1000…ZA-1004 unused, skipped, not to be filled).
UI programme P3v (2026-12-02, on `ui-p3v`, RV-275, RV-276; not an audit run): the P3 review's editor fixes, ZA-985, ZA-986, ZA-989, ZA-990, ZA-992 and ZA-993 fixed. Tests: see the section below. Used: RV-275, RV-276 (ZA-994…ZA-999 and RV-277…RV-279 unused, skipped, not to be filled).
UI programme P3t (2026-12-02, on `ui-p3t`, RV-265–RV-267; not an audit run): the P3 review's ZA-960 (a page under an unpublished page stayed live), ZA-961 (an unpublished page's restore: a block made again by the version's author), ZA-962 (a type alias change read every version whole) and ZA-963 (the preview asked a page's member roles) fixed. Tests: see the section below. Used: ZA-960…ZA-963, RV-265…RV-267 (ZA-975…ZA-979, RV-268 and RV-269 unused, skipped, not to be filled).
UI programme P3s (2026-12-02, on `ui-p3s`, RV-255–RV-259; not an audit run): R3.17's follow-up and the toast copy pass: ZA-868 (a required List, Dictionary or component picker passed empty), ZA-940 (a navigation row left selected), ZA-941 (a page item stored as `home`, not `/home`) and ZA-781 (toast wording, and a guard over the calls) fixed; ZA-942 decided the Umbraco way (the label stays above SEO's tabs). Tests: see the section below. Used: RV-255…RV-259 (ZA-950…ZA-959 and RV-260…RV-264 unused).
UI programme P3u (2026-12-02, on `ui-p3u`, RV-270–RV-272; not an audit run): the P3 review's ZA-964 (a reload's content kept while it waits), ZA-965 (the list view's failed move said), ZA-966 (Empty recycle bin busy once confirmed), ZA-967 and ZA-968 (Save and preview's keys), ZA-969 (a focused toast replaced), ZA-970 (the confirm's busy bar), ZA-971 (a failed content load inline), ZA-972 (JS teardown catches), ZA-973 (the history loads once a save), ZA-974 (discarded edits dropped only once the action worked) and ZA-991 (a bin row opened during a reload) recorded, then fixed. Tests: see the section below. Used: ZA-964…ZA-974, ZA-991, RV-270…RV-272 (ZA-980…ZA-984 and RV-273, RV-274 unused, skipped, not to be filled).
UI programme P3r (2026-12-02, on `ui-p3r`, RV-250; not an audit run): ZA-921 (a new page, a move or a copy under a page in the recycle bin) fixed. Tests: see the section below. Used: RV-250 (ZA-930…ZA-934 and RV-251…RV-254 unused, skipped, not to be filled).
UI programme P3q (2026-12-02, on `ui-p3q`, RV-245–RV-248; not an audit run): R3.22's rest (a binned page read-only in the content workspace, Back to the bin's page); ZA-915 (a new page where its type isn't allowed is refused), ZA-916 (Restore to another place greys out refusing places), ZA-917 (the preview test's waits) and ZA-920 (an unpublished page's restore writes a version) fixed; ZA-921 (a new page or a move under a binned page) found and left open. Used: ZA-920, ZA-921, RV-245…RV-248 (ZA-922…ZA-929 and RV-249 unused, skipped, not to be filled).
UI programme P3o (2026-12-02, on `ui-p3o`, RV-235; not an audit run): ZA-902, Unpublish takes the stored page off the site with no validation and no save of the editor's edits. Tests at `6585867f`: release build 0 warnings; the full Core suite on SQLite, PostgreSQL and SQL Server, 2550 passed, 0 skipped, 0 failed; Components 940 passed, 2 skipped (ZA-472); E2E `ContentWorkspaceTests`, `TreeActionsTests`, `PublishTests`, `ContentActionsMenuTests` 51 passed. ZA-902 fixed. Used: none of ZA-910…ZA-914 (unused, skipped, not to be filled); RV-235 (RV-236…RV-239 unused).
UI programme P3p (2026-12-02, on `ui-p3p`, RV-240; not an audit run): ZA-842 (the content service refuses a move or copy to a place that doesn't take the page's type) and ZA-845 (the Ctrl+[ under a side panel test's waits) fixed; ZA-915 (a new page isn't checked) and ZA-916 (Restore to another place doesn't grey out refusing places) found and left open; ZA-917 (a preview test failed once in a full E2E run) recorded. Tests: see the section below. Used: ZA-915…ZA-917, RV-240 (ZA-918, ZA-919 and RV-241…RV-244 unused, skipped, not to be filled).
UI programme P3i (2026-12-01, on `ui-p3i`, RV-200–RV-207; not an audit run): R3.22, the recycle bin link and pages; R3.16's C14 (the recycled-item notice, Restore to a chosen place) and C15 (the Delete confirm). ZA-783 and ZA-870 fixed; ZA-871 open. Tests at `8096e579`: release build 0 warnings; E2E 205 (172 passed, 33 skipped: the gated snapshot screens and the wave-2 test), 0 failed. Used: ZA-870, ZA-871.
UI programme P3n (2026-12-01, on `ui-p3n`, RV-225–RV-229; not an audit run): R3.8 (the content page's validation summary), R3.6's last parts, R3.12's Save and preview, R3.13's Publish with descendants dialog. Tests at `f0b6db5e`: release build 0 warnings; the full solution run: Core 2051 passed, 487 skipped (the SQL Server and PostgreSQL variants: no server here), Components 940 passed, 2 skipped (ZA-472), E2E 180 passed, 32 skipped (the gated `BaselineSnapshotTests`), 0 failed. ZA-900 and ZA-901 fixed; ZA-902 open. Used: ZA-900…ZA-902 (ZA-903…ZA-909 unused, skipped, not to be filled).
UI programme P3f (2026-12-01, on `ui-p3f`, RV-170–RV-177; not an audit run): R3.16, the content flows (Create, Copy, Move, Sort children, Public access, Culture and hostnames, the list view) apart from Restore and Delete permanently (`ui-p3i`). ZA-840, ZA-843 and ZA-844 fixed, ZA-841 fixed in part, ZA-842 and ZA-845 open. Used: ZA-840…ZA-845, RV-170…RV-177. Tests: see the section below
UI programme P3m (2026-12-01, on `ui-p3m`, RV-215–RV-224; not an audit run): R3.10 (the content workspace's Info view and the version comparison), R3.11 (Created … by), R3.20 (Info's page fields) and RV-94 (Your account on the shared card and row). Tests: release build 0 warnings; Core 2538 (2051 passed, 487 skipped: the providers this machine was not given), Components 947 (945 passed, 2 skipped: ZA-472) and the E2E 212 (178 passed, 34 skipped: the gated snapshots and SQL Server), 0 failed. Fixed ZA-890 and ZA-891; ZA-892…ZA-899 unused, skipped, not to be filled.

UI programme P3g (2026-12-01/02, on `ui-p3g`, RV-180–RV-186; not an audit run): R3.17 for E01–E06 (the property editors' states and the one picked-item card) and R3.19 (the content picker panel). Tests at `cf7b3fa9`: release build 0 warnings; Components 1017 (1015 passed, 2 skipped: ZA-472), the E2E suite 201 (168 passed, 33 skipped: the gated snapshot screens and R3.4 wave 2's not-found test), Core 2514 on SQLite (2034 passed, 479 skipped: the providers this machine was not given, 1 failed: `ZauberTextResourceTests.D94_the_converted_folders_keep_no_hard_coded_text`, for `ContentEditor.razor` only, as on the base); screenshots of E01–E06 and the two panels at 1440 and 390, light and dark, compared with the mock-ups. ZA-850–ZA-856 found and fixed. Used: ZA-850…ZA-856. Next free in the P3g range: ZA-857.
UI programme P3h (2026-12-01, on `ui-p3h`, RV-190–RV-199; not an audit run): R3.17 for E07–E14 and R3.18, the property editors E07–E14 and the rich text toolbar and its panels. Tests: release build 0 warnings; Components 1051 passed, 2 skipped; the admin E2E suite 210 tests, 177 passed, 33 skipped (the gated snapshot screens and the ZA-472 test), 0 failed (at `5aa00d75`). ZA-654 fixed; ZA-860…ZA-867 and ZA-869 found and fixed; ZA-868 open. Used: ZA-860…ZA-869, RV-190…RV-199
UI programme P3j (2026-12-01, on `ui-p3j`, RV-140–RV-145; not an audit run): the backend of R3.6 (a publish needs every page above it published), R3.10 (Restore saves, never publishes; the redirects that point to a page) and R3.13 (publish with descendants, SB2). Tests: the full Core suite on SQLite, PostgreSQL and SQL Server, 2481 passed, 0 failed, 0 skipped; E2E `TreeActionsTests` 31 passed; release build 0 warnings; the template smoke test passed. ZA-800 fixed; ZA-801 open. Next free IDs in this range: ZA-802, RV-146
UI programme P3k (2026-12-01, on `ui-p3k`, RV-150–RV-156; not an audit run): SB1, the preview of a page's saved draft at `/admin/content/preview/{id}` (R3.12's route and tab; the footer's button is R3.6's lane). Tests at `efe9be3f`: release build 0 warnings; Core 2421 (1973 passed, 448 skipped: the providers this machine was not given), Components 904 (902 passed, 2 skipped: ZA-472) and the E2E suite 191 (159 passed, 32 skipped: the gated snapshot screens), 0 failed; the template smoke test passed (at `963119bb`). ZA-810 found and fixed. Used: ZA-810. Next free in the P3k range: ZA-811
UI programme P3d (2026-12-01, on `ui-p3d`, RV-130–RV-133; not an audit run): RB.8, a type's alias change reaches its pages, blocks, drafts and versions; R3.11's backend, `Content.CreatedById` with the migration `AddContentCreatedById`. Tests: the full Core suite at `4054dc05` on SQLite, PostgreSQL and SQL Server, 2389 passed, 0 failed, 0 skipped; release build 0 warnings; the template smoke test passed. ZA-790 fixed. Next free IDs in this range: ZA-791, RV-134
UI programme P3a (2026-12-01, on `ui-p3a`, beside the other P3 parts, RV-100–RV-106; not an audit run): R3.4 in part (the content workspace's header band) and R3.5 (a card per tab, `EditorRow` as the property row). Tests: release build 0 warnings; Components 908 passed, 2 skipped; E2E 156 passed, 33 skipped (the 32 gated snapshot screens and `Unknown_page_shows_not_found_in_place`, waiting for R3.4's wave 2), 0 failed, on SQLite. ZA-752 found and fixed. This part's range: ZA-752…ZA-769, RV-100…RV-109; used ZA-752, RV-100…RV-106.
UI programme P3, part c (2026-12-01, on `ui-p3c`, RV-120–RV-124; not an audit run): R3.2, one toast helper. ZA-780 and ZA-782 found and fixed; ZA-781 and ZA-783 open. Used: ZA-780…ZA-783.
UI programme P2 part 2 (2026-12-01, on `ui-int` / `rework-2026`, RV-82–RV-99; not an audit run): the trees (R2.5–R2.8, R2.14, R2.15), the account menu and Your account (R2.10), the integrated P2 review's fixes, the after-P2 pairs' fixes. Tests: the fix pass at `234cdb5a`, release build 0 warnings, Components 898, Core 1906 and E2E 115 passed, 0 failed; the full run after P2, on `ui-int` at `3c7fedd2` (SQLite, PostgreSQL and SQL Server), 3426 tests: 3392 passed, 34 skipped (the 32 gated snapshot screens and the two ZA-472 tests), 0 failed. ZA-651, ZA-702…ZA-705 and ZA-715…ZA-751 fixed; ZA-654, ZA-713 and ZA-472 open; ZP-340 proposed. Next free IDs: ZA-752, ZP-341, D508; RV-100
UI programme P2 part 1 (2026-12-01, on `ui-int` / `rework-2026`, RV-62–RV-81; not an audit run): R3.1, the one side-panel shell; R2.1–R2.4 and R2.13, the header, landmarks, the sidebar's frame and the drawer; the status colours from the P1 review. Tests: the full suite at `dfdacf97` on SQLite, PostgreSQL and SQL Server, 3259 passed, 29 skipped, 0 failed; release build 0 warnings. ZA-657, ZA-706…ZA-712 and ZA-714 fixed; ZA-713 (Low) recorded for R8.2. Next free IDs: ZA-715, ZP-340, D508 (ZA-702…ZA-705 held by P2b)
UI programme P0, PB and P1 (2026-12-01, on `ui-int` / `rework-2026`, L-9, L-10, D505–D507; not an audit run): the admin E2E harness and the "before" set; RB.1–RB.7 with three review rounds; the theme, the copy pass, every admin folder on the tokens, Tailwind out and the guard with no allow-list. Tests: the final P1 run on SQLite, PostgreSQL and SQL Server (`51a11385`), 3189 passed, 27 skipped, 0 failed; its review found ZA-699…ZA-701, fixed. ZA-650…ZA-701: 49 fixed; ZA-651, ZA-654, ZA-657 open. Next free IDs: ZA-702, ZP-340, D508
Phase 12, .NET 11 (2026-11-29, on `rework-2026`, D501–D504; not an audit run): retarget to net11.0, SDK 11.0.100, Microsoft/EF/Npgsql 11.0.0, Serilog.AspNetCore 11.0.0, Radzen.Blazor 13.4.0. Runtime Async stays off. Release build 0 warnings. Tests 2856 passed, 2 skipped (ZA-472), SQLite, SQL Server LocalDB, PostgreSQL and Redis. Template smoke test passed. No pending EF model change. ZA-472 stays open (13.4.0 does not fix the tree focus). Next free IDs: ZA-650, ZP-340, D505
Installer, existing site (2026-11-29, `ada1c299` on `rework-2026`, D500; not an audit run): a database that already has pages asks only for the administrator. The installer suite passed, 132 tests, 0 skipped, on SQLite, SQL Server LocalDB and PostgreSQL. Release build 0 warnings. No new finding. Next free IDs: ZA-650, ZP-340, D501
After Roadmap Phase 10ui-3 (2026-11-29, on its own branch `phase-10ui-3` from 7df8775c, `doublecheck` and `/audit changed` over 7df8775c+wt): Build PASS · Warnings: 0 · Tests: 2836 (2834 pass, 2 skipped: the ZA-472 tests), SQLite, SQL Server (LocalDB), PostgreSQL and Redis · Template smoke test passes · the browser walk (Playwright, both themes, 1280/1440/1920, keyboard, axe-core) on a scratch copy of the sample database and the empty-database installer, port 5640 · D400–D406 · ZA-519, ZA-525, ZA-532…ZA-534, ZA-580, ZA-581, ZA-593 fixed; ZP-210 adopted and built. No new finding. ZA-472 stays open for Phase 12 (Radzen). Used: D400…D406 (ZA-550…ZA-559, ZP-240…ZP-249, D407…D409 unused, skipped, not to be filled). Next free IDs: ZA-650, ZP-340, D500
After Roadmap Phase 10ui-2j (2026-11-29, on its own branch `phase-10ui-2j` from 71cacacc, `doublecheck` and `/audit changed` over 71cacacc+wt): Build PASS · Warnings: 0 · Tests: 2829 (2827 pass, 2 skipped: the ZA-472 tests), SQLite, SQL Server (LocalDB), PostgreSQL and Redis · Template smoke test passes · a read of the diff and the browser on Global Settings · D480–D484 · ZA-600…ZA-603 fixed; ZP-290 adopted and built; no new finding. Used: D480…D484 (ZA-630…ZA-639, ZP-320…ZP-329, D485…D489 unused, skipped, not to be filled)
After Roadmap Phase 10ui-2k (2026-11-29, on its own branch `phase-10ui-2k` from 71cacacc, `doublecheck` and `/audit changed` over the phase's diff): Build PASS · Warnings: 0 · Tests: 2821 (2819 pass, 2 skipped: the ZA-472 tests), SQLite, SQL Server (LocalDB), PostgreSQL and Redis · a read of the diff and the browser walk (both themes, the keyboard, axe where it ran) on a scratch copy of the sample database, port 5730 · D490, D491; ZA-611 and ZA-612 (Medium) fixed. No new finding. Used: D490, D491 (ZA-640…ZA-649, ZP-330…ZP-339, D492…D499 unused, skipped, not to be filled)
After Roadmap Phase 10ui-2h (2026-11-29, on its own branch `phase-10ui-2h` from 2e0a607c, `doublecheck` and `/audit changed` over 2e0a607c+wt): Build PASS · Warnings: 0 · Tests: 2728 (2726 pass, 2 skipped: the ZA-472 tests), SQLite, SQL Server (LocalDB), PostgreSQL and Redis · the builder's browser walk (Playwright, both themes, keyboard, axe-core) on a scratch copy of the sample database · D460–D465; ZA-571 (Medium, as Phase 10ui-2d recorded it) fixed; ZP-260 and ZP-281 adopted and built; the remainder of ZP-231 built; ZA-610 (Low, older) found and fixed while building; the Block List Open control, a button the disabled fieldset could not press, found in the browser and fixed; ZA-611 and ZA-612 (Medium) recorded, open for the next part, not Phase 12. Used: ZA-610…ZA-612, D460…D465 (ZA-613…ZA-619, ZP-300…ZP-309, D466…D469 unused, skipped, not to be filled)
After Roadmap Phase 10ui-2i (2026-11-29, on its own branch `phase-10ui-2i` from 2e0a607c, `doublecheck` and `/audit changed` over 2e0a607c+wt, beside 10ui-2g and 10ui-2h): Build PASS · Warnings: 0 · Tests: 2705 (2703 pass, 2 skipped: the ZA-472 tests), SQL Server (LocalDB), PostgreSQL and Redis (2659 at 2e0a607c) · the finisher's review of the diff and the browser walk (Playwright, the dark theme, axe-core, the keyboard, ZA-598 in two sessions): D470–D473; ZP-262 and ZP-280 adopted and built; ZA-597 and ZA-598 fixed; ZA-620, ZA-622 (Medium) and ZA-621 (Low) found and fixed while building. Used: ZA-620…ZA-622, D470…D473 (ZA-623…ZA-629, ZP-310…ZP-319, D474…D479 unused, skipped, not to be filled). Next free IDs: held ranges in the report's header
After Roadmap Phase 10ui-2g (2026-11-29, on its own branch `phase-10ui-2g` from ae3949aa, `doublecheck` and `/audit changed` over ae3949aa+wt, beside 10ui-2d and 10ui-2f): Build PASS · Warnings: 0 · Tests: 2626 (2624 pass, 2 skipped: the ZA-472 tests), SQL Server (LocalDB), PostgreSQL and Redis · Template smoke test passes · a fresh diff reviewer and a unit reviewer (read-only), the builder's browser walk (both themes, three widths, axe-core, the keyboard, two tabs as two admins) · D450–D453 · ZA-585…ZA-587 fixed; ZP-270 adopted and built; the audit's Medium and nine Lows in the phase's own work fixed before the commit; ZA-600…ZA-603 recorded for Phase 12; ZP-290 proposed
After Roadmap Phase 10ui-2f (2026-11-29, on its own branch `phase-10ui-2f` from d800898e, `doublecheck` and `/audit changed` over d800898e+wt, beside 10ui-2d and 10ui-2e, merged after 10ui-2d): Build PASS · Warnings: 0 · Tests: 2659 (2657 pass, 2 skipped: the ZA-472 tests), SQL Server (LocalDB), PostgreSQL and Redis (2578 on its own branch, 2614 before) · Template smoke test passes (at the merge) · a fresh diff reviewer and a unit reviewer (read-only), the builder's browser walk (Playwright, both themes, axe-core, the keyboard): D440–D445; ZA-546 (Medium) and ZA-549 (Low), as Phase 10ui-2c recorded them, fixed; ZP-230 and ZP-231 adopted and built; ZA-590…ZA-592 found and fixed while building, ZA-594…ZA-596 found by the audit and fixed; ZA-593, ZA-597, ZA-598 recorded for Phase 12; ZP-280, ZP-281 proposed. Next free IDs: held ranges in the report's header
After Roadmap Phase 10ui-2d (2026-11-29, on its own branch `phase-10ui-2d` from d800898e, `doublecheck` and `/audit changed` over d800898e+wt, beside 10ui-2e and 10ui-2f, merged after 10ui-2e): Build PASS · Warnings: 0 · Tests: 2614 (2612 pass, 2 skipped: the ZA-472 tests), SQL Server (LocalDB), PostgreSQL and Redis (2565 on its own branch, 2582 before) · Template smoke test passes (at the merge) · a fresh diff reviewer, a U11–U14 unit reviewer, the builder's browser walk (Playwright, both themes, 1280/1440/1920, keyboard, axe-core): ZA-524, ZA-531, ZA-537…ZA-539 fixed, ZP-211 built (D420–D425); ZA-570, ZA-577 (Low, older) found and fixed while building; ZA-572 (High, older, reproduced: stored script in the Radzen editor, D426) and ZA-573…ZA-576 (Low, older) found by the audit and fixed; ZA-571 (Medium, older) recorded for Phase 12; ZP-260, ZP-262 proposed, ZP-261 adopted and built; the phase's own edges fixed before the commit. Used: ZA-570…ZA-577, ZP-260…ZP-262, D420…D426 (ZA-578, ZA-579, ZP-263…ZP-269, D427…D429 unused, skipped, not to be filled)
After Roadmap Phase 10ui-2e (2026-11-29, on its own branch `phase-10ui-2e` from d800898e, `doublecheck` and `/audit changed` over d800898e+wt, beside 10ui-2d and 10ui-2f): Build PASS · Warnings: 0 · Tests: 2582 (2580 pass, 2 skipped: the ZA-472 tests), SQL Server (LocalDB), PostgreSQL and Redis · a fresh diff reviewer and a unit reviewer (read-only), the builder's browser walk (both themes, three widths, axe-core, the keyboard) · D430–D433 · ZA-545, ZA-548 fixed; ZP-232 adopted and built; ZA-582…ZA-584, ZA-588 found by the audit and fixed; ZA-580, ZA-581, ZA-585…ZA-587 recorded for Phase 12; ZP-270 proposed
After Roadmap Phase 10ui-2a (2026-11-29, on its own branch `phase-10ui-2a` from 41b81275, `doublecheck` and `/audit changed` over 41b81275+wt, beside 10ui-2b, 10ui-2c and 10y-3, merged after 10ui-2c): Build PASS · Warnings: 0 · Tests: 2533 (2531 pass, 2 skipped: the ZA-472 tests), SQL Server (LocalDB), PostgreSQL and Redis (2498 on its own branch, 2526 before) · Template smoke test passes (at the merge) · a fresh diff reviewer, a Content and Media unit reviewer, the builder's browser walk (Playwright, both themes, 1280/1440/1920, axe-core): D370–D372; ZA-520…ZA-523 fixed (ZA-522 Medium); ZA-524, ZA-525 recorded for Phase 12; ZP-210, ZP-211 proposed
After Roadmap Phase 10ui-2c (2026-11-28, on its own branch `phase-10ui-2c` from 41b81275, `doublecheck` and `/audit changed` over 41b81275+wt, beside 10ui-2a, 10ui-2b and 10y-3, merged after 10ui-2b): Build PASS · Warnings: 0 · Tests: 2526 (2524 pass, 2 skipped: the ZA-472 tests), SQL Server (LocalDB), PostgreSQL and Redis (2498 on its own branch, 2519 before) · Template smoke test passes (at the merge) · a fresh diff reviewer and a unit reviewer of the screens (read-only), the builder's browser walk (Playwright, both themes, three widths, 85 screen states, axe-core, the keyboard on the three editors): D390–D393 (Structure, Users, Settings, SEO, the dashboards and the layout in the convention; 45 lines out of the typography guard's list, 0 left in these folders); ZA-540…ZA-542 (Low, older) found and fixed while building; ZA-543, ZA-544 (Medium) and ZA-547 (Low), all older, found by the audit and fixed; ZA-545, ZA-546, ZA-548 (Medium) and ZA-549 (Low, two of its items fixed) recorded for Phase 12; ZP-230…ZP-232 proposed. Used: ZA-540…ZA-549, ZP-230…ZP-232, D390…D393 (ZP-233…ZP-239, D394…D399 unused, skipped, not to be filled). Next free IDs: held ranges in the line above (ZA-570, ZP-260, D420 once 10ui-2a, 10ui-2b, 10ui-3 and 10y-3 land)
After Roadmap Phase 10ui-2b (2026-11-29, on its own branch `phase-10ui-2b` from 41b81275, `doublecheck` and `/audit changed` over 41b81275+wt, beside 10ui-2a, 10ui-2c and 10y-3, merged after 10y-3): Build PASS · Warnings: 0 · Tests: 2519 (2517 pass, 2 skipped: the ZA-472 tests), SQL Server (LocalDB), PostgreSQL and Redis (2496 on its own branch, 2514 before) · Template smoke test passes (at the merge) · D380–D382; ZA-530, ZA-535, ZA-536 fixed; ZA-531…ZA-534, ZA-537…ZA-539 recorded for Phase 12.
After Roadmap Phase 10y-3 (2026-11-28, on branch `phase-10y-3` from a6cddccf, `doublecheck` and `/audit changed` over a6cddccf+wt, beside 10z-2 and 10ui-1, merged after 10ui-1): Build PASS · Warnings: 0 · Tests: 2514 (2512 pass, 2 skipped: the ZA-472 tests), SQL Server (LocalDB), PostgreSQL and Redis (2455 on its own branch, 2491 before) · Template smoke test passes (at the merge) · a fresh diff reviewer and a unit reviewer of the trees and the level query (read-only), the builder's browser walk (Playwright, keyboard, axe-core; the docs' example compiled into the dev site): ZP-180, ZP-181 adopted and built (D410, D411); the phase's own edges (one Medium) fixed; ZA-560…ZA-562 (Low, older) found by the audit and fixed; no proposals. Used: ZA-560…ZA-562, D410, D411 (ZA-563…ZA-569, ZP-250…ZP-259, D412…D419 unused, skipped, not to be filled)
After Roadmap Phase 10ui-1 (2026-11-28, on its own branch `phase-10ui-1` from 0ecb465b, `doublecheck` and `/audit changed` over 0ecb465b+wt, beside 10y-2 and 10z-2, merged after 10z-2): Build PASS · Warnings: 0 · Tests: 2491 (2489 pass, 2 skipped: the ZA-472 tests), SQL Server (LocalDB), PostgreSQL and Redis (2458 on its own branch, 2445 before) · Template smoke test passes · a fresh diff reviewer, an installer and account unit reviewer, the builder's browser walk (Playwright, both themes, three widths, every installer step but the message step, axe-core): D360–D366 (consistent fonts and UI: the foundation, the owner's request); ZA-510 (Critical), ZA-511 (Medium), ZA-512…ZA-517 (Low), all older, found and fixed while building; ZA-518 (Medium) found by the audit and fixed; ZA-519 (Medium, older) recorded for Phase 12; the phase's own edges fixed before the commit. Used: ZA-510…ZA-519, D360…D366 (ZP-200…ZP-209, D367…D369 unused, skipped, not to be filled)
After Roadmap Phase 10z-2 (2026-11-28, on its own branch `phase-10z-2` from 0ecb465b, `doublecheck` and `/audit changed` over 0ecb465b+wt, beside 10y-2, merged after 10y-2): Build PASS · Warnings: 0 · Tests: 2445 (2443 pass, 2 skipped: the ZA-472 tests), SQL Server (LocalDB), PostgreSQL and Redis (2425 on its own branch, 2432 before) · Template smoke test passes (at the merge) · ZP-170 built (D350); nothing older found; the phase's own edges fixed before the commit. Used: D350 (ZA-500…ZA-509, ZP-190…ZP-199, D351…D359 unused, skipped, not to be filled)
After Roadmap Phase 10y-2 (2026-11-28, on branch `phase-10y-2` from 7efed56b, `doublecheck` and `/audit changed` over 7efed56b+wt, beside 10z, merged after 10z): Build PASS · Warnings: 0 · Tests: 2432 (2430 pass, 2 skipped: the ZA-472 tests), SQL Server (LocalDB), PostgreSQL and Redis (2414 on its own branch, 2412 before) · Template smoke test passes (at the merge) · a fresh diff reviewer and a unit reviewer of the trees (read-only, each then verifying the other's fixed finding), the builder's browser walk (Playwright, keyboard, axe-core; the docs' example compiled into the dev site): ZP-160 adopted and built (D340); ZA-472 kept for Radzen with the upstream report (D341); ZA-490…ZA-492 (Low, older) found by the audit and fixed; ZP-180, ZP-181 proposed. Used: ZA-490…ZA-492, ZP-180, ZP-181, D340, D341 (ZA-493…ZA-499, ZP-182…ZP-189, D342…D349 unused, skipped, not to be filled). Next free IDs: held ranges in the line above (ZA-500, ZP-190, D350 once 10z lands)
After Roadmap Phase 10z (2026-11-28, on its own branch `phase-10z` from a22b41aa, `doublecheck` and `/audit changed` over a22b41aa+wt, beside 10x and 10y, merged after 10y): Build PASS · Warnings: 0 · Tests: 2412 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis (2358 on its own branch, 2394 before) · Template smoke test passes (at the merge) · ZP-140, ZP-141 built (D330, D331); ZA-480 found and fixed while building; ZA-481…ZA-484, ZA-486 (Low) and ZA-485 (Medium) found by the audit and fixed, all older; ZP-170 proposed. Used: ZA-480…ZA-486, ZP-170 (ZA-487…ZA-489, ZP-171…ZP-179, D332…D339 unused, skipped, not to be filled)
After Roadmap Phase 10y (2026-11-28, on branch `phase-10y` from 539758f0, `doublecheck` and `/audit changed` over 539758f0+wt, beside 10w and 10x, merged after 10x): Build PASS · Warnings: 0 · Tests: 2394 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis (2358 on its own branch, 2350 before) · Template smoke test passes (at the merge) · a fresh diff reviewer and a unit reviewer of the trees and the query (read-only), the builder's browser walk (Playwright, keyboard, axe-core): ZA-417 fixed (D320–D322); ZA-470, ZA-471 (Low, older) found and fixed while building; ZA-473 (Medium, older) found by the audit and fixed, with the phase's own edges; ZA-472 (Low, Radzen) recorded for Phase 12; ZP-160 proposed. Used: ZA-470…ZA-473, ZP-160 (ZA-474…ZA-479, ZP-161…ZP-169 unused, skipped, not to be filled). Next free IDs: held ranges in the line above (ZA-500, ZP-190, D350 once 10z and 10y-2 land)
After Roadmap Phase 10x (2026-11-28, on its own branch `phase-10x` from 539758f0, `doublecheck` and `/audit changed` over 539758f0+wt, beside 10w and 10y, merged after 10w): Build PASS · Warnings: 0 · Tests: 2350 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis (2324 on its own branch, 2340 before) · Template smoke test passes · a fresh diff and unit reviewer, the builder's browser walk (keyboard, axe-core): ZP-120 adopted in part and built (D310); ZA-460 and ZA-461 (Low, older) found and fixed. Used: ZA-460, ZA-461 (ZA-462…ZA-469 and ZP-150…ZP-159 unused, skipped, not to be filled)
After Roadmap Phase 10w (2026-11-28, on its own branch `phase-10w` from 20d926e2, `doublecheck` and `/audit changed` over 20d926e2+wt, beside 10s, 10u and 10v, merged after 10s): Build PASS · Warnings: 0 · Tests: 2340 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis (2185 on its own branch, 2314 before) · Template smoke test passes (at the merge) · ZA-429 fixed (D300); ZA-450…ZA-459 found and fixed (four Medium, older; six Low); ZP-140, ZP-141 proposed
After Roadmap Phase 10s (2026-11-28, on branch `phase-10s`, `/audit changed` over ecc42d80+wt, in parallel with 10r, 10t and 10u, merged after 10u): Build PASS · Warnings: 0 · Tests: 2314 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis (2074 on its own branch, 2279 before) · Template smoke test passes · ZP-040 adopted and built (D260, D261); ZA-351, ZA-360, ZA-369 fixed (D261–D263); ZA-410 found and fixed while building; a fresh diff reviewer and a unit reviewer: ZA-411…ZA-415 and the phase's edges fixed; ZA-417 recorded (Low, Phase 12). Used: ZA-410…ZA-417 (ZA-418, ZA-419 unused, skipped, not to be filled); ZP-100…ZP-109 unused (skipped, not to be filled)
After Roadmap Phase 10u (2026-11-28, on branch `phase-10u`, `/audit changed` over ecc42d80+wt, beside 10r, 10s and 10t, merged after 10v): Build PASS · Warnings: 0 · Tests: 2279 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis (2124 on its own branch, 2194 before) · Template smoke test passes · ZA-350, ZA-361, ZA-387 fixed, ZP-041 built (D280–D289); ZA-430…ZA-432 found and fixed while building; a diff reviewer, a Core and a Components unit reviewer, the builder's browser walk: ZA-433 (High), ZA-435…ZA-438 (Medium), ZA-434, ZA-439 (Low) found and fixed; ZP-120 proposed (ZP-121…ZP-129 unused, skipped, not to be filled). Next free IDs: ZA-400, ZP-090
After Roadmap Phase 10v (2026-11-28, on its own branch `phase-10v` from 2f7cca4, `doublecheck` and `/audit changed` over 2f7cca4+wt, beside 10s, 10t and 10u, merged after 10t): Build PASS · Warnings: 0 · Tests: 2194 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis (2128 on its own branch, 2160 before) · Template smoke test passes · ZA-405 fixed (D290, D291); ZA-440 (Low) found by the audit and ZA-441 (Low) by the full test run, both fixed. ZA-442…ZA-449, ZP-130…ZP-139 unused (skipped, not to be filled)
After Roadmap Phase 10t (2026-11-28, on its own branch `phase-10t` from ecc42d80, `/audit changed` over ecc42d80+wt, beside 10r, 10s and 10u, merged after 10r): Build PASS · Warnings: 0 · Tests: 2160 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis (2105 on its own branch, 2094 before) · Template smoke test passes (at the merge) · a fresh diff reviewer, a Core and a Components unit reviewer, a browser walk in three rounds (Playwright, keyboard, axe-core): ZP-070…ZP-072 adopted and built (D270–D274); ZA-383 reproduced (a test seen failing) and fixed (D275); ZA-420…ZA-422 (Low) found and fixed while building; ZA-423, ZA-425, ZA-426, ZA-427 (Medium) and ZA-424, ZA-428 (Low) found by the audit and fixed; ZA-429 (Low) recorded (Phase 12). Used: ZA-420…ZA-429; ZP-110…ZP-119 unused (skipped, not to be filled)
After Roadmap Phase 10r (2026-11-28, on its own branch `phase-10r` from 176f0f7, `doublecheck` and `/audit changed` over 176f0f7+wt, in parallel with 10m, 10n, 10p, merged after 10p, 10n and 10m): Build PASS · Warnings: 0 · Tests: 2094 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis (1956 on its own branch, 2039 before) · Template smoke test passes · ZA-390 fixed; ZP-080, ZP-081 built (D250–D256); ZA-400…ZA-404, ZA-406…ZA-409 found and fixed; ZA-405 recorded (Phase 12). Next free IDs: ZA-410, ZP-100
After Roadmap Phase 10m (2026-11-28, on branch `phase-10m`, `/audit changed` over 16d98f3+wt, beside 10n–10q, merged after 10o, 10q, 10p and 10n): Build PASS · Warnings: 0 · Tests: 2039 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis (1849 on its own branch, 1781 before) · Template smoke test passes · ZA-311, ZA-316, ZA-317, ZA-319, ZA-333 fixed, ZP-022, ZP-024, ZP-026 built (D200–D209); ZA-372, ZA-378 (from Phase 10o) fixed; a diff reviewer and two unit reviewers: their findings fixed; ZA-350, ZA-351 recorded (Phase 12); ZP-040, ZP-041 proposed. Used: ZA-350, ZA-351 (ZA-352…ZA-359 unused, skipped, not to be filled), ZP-040, ZP-041 (ZP-042…ZP-049 unused). Next free IDs: ZA-400, ZP-090
After Roadmap Phase 10n (2026-11-28, on branch `phase-10n`, `/audit changed` over 16d98f3+wt, in parallel with 10m, 10o, 10p and 10q, merged after 10o, 10q and 10p): Build PASS · Warnings: 0 · Vulnerable packages: 0 · Tests: 1971 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis (1819 on its own branch) · Template smoke test passes · a fresh diff reviewer, two unit reviewers (Core, Components), a browser walk: ZA-318 fixed, ZP-025 adopted and built (D210–D216); ZA-362…ZA-368 found by the audit and fixed; ZA-360, ZA-361, ZA-369 recorded (Low, Phase 12); ZP-050…ZP-059 unused (skipped, not to be filled). Next free IDs: ZA-400, ZP-090
After Roadmap Phase 10p (2026-11-28, on its own branch `phase-10p`, `/audit changed` over 16d98f3+wt, in parallel with 10m, 10n, 10o and 10q, merged after 10o and 10q): Build PASS · Warnings: 0 · Tests: 1933 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis (1812 on its own branch) · Template smoke test passes · agent K, a diff reviewer, two unit reviewers; a browser walk (Playwright, axe-core) in two rounds: ZP-023 adopted and built (D230–D234); ZA-380, ZA-381 (Low) and ZA-382 (Medium) found and fixed while building; ZA-384, ZA-385 (Medium) and ZA-386 (Low) found by the audit and fixed; ZA-383 and ZA-387 (Low) recorded (Phase 12); ZP-070…ZP-072 proposed. Used: ZA-380…ZA-387 (ZA-388, ZA-389 unused, skipped, not to be filled), ZP-070…ZP-072 (ZP-073…ZP-079 unused, skipped, not to be filled). Next free IDs: ZA-400, ZP-090
After Roadmap Phase 10q (2026-11-28, on its own branch `phase-10q`, `/audit changed` over 16d98f3+wt, in parallel with 10m–10p, merged after 10o): Build PASS · Warnings: 0 · Vulnerable packages: 0 · Tests: 1901 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis (1872 on its own branch) · Template smoke test passes · commit-back step test 55 checks pass · a diff reviewer and a unit reviewer, the builder's browser walk (keyboard, axe-core, the front end): ZP-020 built (D240–D244); ZA-390 (Medium) found while building and recorded for Phase 12; ZA-391 (High, older: restricted media through `..%5C`), ZA-394, ZA-395 (Medium) and ZA-392, ZA-393, ZA-396, ZA-397 (Low) found by the audit and fixed; ZP-080, ZP-081 proposed; ZA-398, ZA-399 unused (skipped, not to be filled). Next free IDs: ZA-400, ZP-090 (ZA-350…ZA-399 held by the five parts of this round; 10q used ZA-390…ZA-397, ZP-080, ZP-081)
After Roadmap Phase 10o (2026-11-28, on its own branch `phase-10o`, `/audit changed` over 16d98f3+wt, in parallel with 10m, 10n, 10p, 10q): Build PASS · Warnings: 0 · Tests: 1810 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis · a diff reviewer and a unit reviewer, the orchestrator's browser walk: ZP-021 built (D220–D224); ZA-370 found and fixed while building, ZA-371 dropped; ZA-373…ZA-377, ZA-379 found by the audit and fixed; ZA-372, ZA-378 recorded (Phase 12)
After Roadmap Phase 10k (2026-11-28, on its own branch `phase-10k`, `/audit changed` over 65af181+wt, merged after 10i): Build PASS · Warnings: 0 · Vulnerable packages: 0 · Tests: 1781 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis (1669 on its own branch) · Template smoke test passes · a diff reviewer and two unit reviewers, the orchestrator's browser walk: ZP-010 built (D180–D185); ZA-330 (Medium) found and fixed while building; ZA-331 (Medium), ZA-332, ZA-334, ZA-335 (Low) found by the audit and fixed; ZA-333 (Low, needs repro) recorded for Phase 12. Used: ZA-330…ZA-335 (ZA-336…ZA-339 unused, skipped, not to be filled). **Phase 10 complete** (10–10l). Next free IDs: ZA-350, ZP-034
After Roadmap Phase 10i (2026-11-28, on branch `phase-10i`, merged after 10l): Build PASS · Warnings: 0 · Vulnerable packages: 0 · Tests: 1732 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis (1631 on its own branch) · Template smoke test passes · commit-back step test passes · ZA-128, ZA-194, ZA-261…ZA-264, ZA-270 fixed (D150–D156; ZA-270's text in plural forms at the merge, D170); ZA-310, ZA-312 found and fixed while building; ZA-311 recorded (Phase 12); ZP-020 proposed; `/audit changed` a diff reviewer and a product agent with the keyboard and axe, after two `doublecheck` reviewers: ZA-313 (High), ZA-314, ZA-315 (Medium) found and fixed; ZA-316…ZA-318 (Medium), ZA-319 (Low) recorded for Phase 12; ZP-021…ZP-026 proposed; ZP-027…ZP-029 unused. Phase 10 complete (10–10l; 10k, each back-office user's admin language, in progress). Next free IDs: ZA-350, ZP-034
After Roadmap Phase 10l (2026-11-28, on branch `phase-10l`, in parallel with 10i and 10k): Build PASS · Warnings: 0 · Vulnerable packages: 0 · Tests: 1682 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis · Template smoke test passes · ZP-032, ZP-033 adopted and built (D190, D191) · ZA-340 found and fixed while building (Low); ZA-341…ZA-349 unused (skipped, not to be filled); `doublecheck` self-review. Next free IDs: ZA-350, ZP-034
After Roadmap Phase 10j (2026-11-28, on branch `phase-10j`, in parallel with 10i): Build PASS · Warnings: 0 · Vulnerable packages: 0 · Tests: 1676 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis · Template smoke test passes · ZP-030, ZP-031 adopted and built (D170–D173) · `/audit changed` (two unit reviewers, a diff reviewer): ZA-320, ZA-322…ZA-329 found and fixed (Low), ZA-321 dropped; ZP-032, ZP-033 proposed. Next free IDs: ZA-330 (ZA-310…ZA-319 held by 10i), ZP-034
After the Phase 10h audit (2026-11-28, `/audit changed` over f7c38f2..b50f841, the whole of 10h and 11i's merge, branch `audit-10h`, merged after 11j): Build PASS · Warnings: 0 · Vulnerable packages: 0 · Tests: 1621 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis (1599 on its own branch) · Template smoke test passes (a new check, ZA-306) · K, four unit reviewers, a diff reviewer, a verifier: ZA-300, ZA-301 (Medium), ZA-302…ZA-309 (Low) found and fixed (D160–D162); ZP-030, ZP-031 proposed; ZA-128's roll-up extended (10i). Next free IDs: ZA-320 (ZA-310…ZA-319 held by 10i), ZP-032
After Roadmap Phase 11j (2026-11-28, merged after 10h): Build PASS · Warnings: 0 · Vulnerable packages: 0 · Tests: 1603 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis (1559 on its own branch) · Template smoke test passes · commit-back step test 55 checks pass · `/audit changed` over the phase (a diff reviewer and two unit reviewers): ZA-251, ZA-252 fixed (D140–D143); ZA-290 found and fixed while building; ZA-291 (Medium) and ZA-292…ZA-298 (Low) found by the audit and fixed. Next free ID: ZA-300 (ZA-299 unused, skipped, not to be filled; ZA-300…ZA-309 held by the Phase 10h audit, ZA-310…ZA-319 by Phase 10i, both in progress)
After Roadmap Phase 11i (2026-11-28, merged after 10h): Build PASS · Warnings: 0 · Vulnerable packages: 0 · Tests: 1581 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis (1537 on its own branch) · Template smoke test passes · commit-back step test 55 checks pass · `/audit changed` over the phase (a diff reviewer and a unit reviewer): ZA-217, ZA-219, ZA-235 fixed (D100–D102); ZP-002, ZP-003 adopted and built (D103, D104); ZA-250 found and fixed while building; ZA-253 found by the audit and fixed (Low); ZA-251, ZA-252 recorded (Low, Phase 11j). Next free ID: ZA-300, numbering going on above every used and held ID (ZA-236…ZA-249, ZA-254…ZA-259, ZA-265…ZA-269, ZA-272…ZA-279, ZA-285…ZA-289 unused, skipped, not to be filled; ZA-290…ZA-299 held by Phase 11j, in progress)
After Roadmap Phase 10h-4 (2026-11-28, merged after 10h-2 and 10h-3): Build PASS · Warnings: 0 · Vulnerable packages: 0 · Tests: 1533 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis (1521 on its own branch) · Template smoke test passes (with a new check, ZA-284); `doublecheck` self-review on the part. ZA-129 fixed (with 10h-1 to 10h-3 and the leftovers converted at the merge; Phase 10h done); ZA-271 fixed (D131); ZA-280…ZA-284 found and fixed (ZA-284 High). Next free ID: ZA-236 (ZA-285…ZA-289 unused, skipped, not to be filled; ZA-250…ZA-259 held by Phase 11i, in progress)
After Roadmap Phase 10h-3 (2026-11-28, merged after 10h-2): Build PASS · Warnings: 0 · Tests: 1510 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis (1505 on its own branch) · Template smoke test passes; `doublecheck` self-review with an independent review of the editors. ZA-129 in progress (the property editors, the installer and Core's generic messages converted, D120–D122; it closes with 10h-4); ZA-270, ZA-271 recorded (Low, 10i); ZA-264 moved from Phase 12 to 10i (owner). Next free ID: ZA-236 (ZA-265…ZA-269 and ZA-272…ZA-279 unused, skipped, not to be filled; ZA-250…ZA-259 held by Phase 11i, ZA-280…ZA-289 by Phase 10h-4, both in progress)
After Roadmap Phase 10h-2 (2026-11-28, on its own branch): Build PASS · Warnings: 0 · Vulnerable packages: 0 · Tests: 1505 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis · `doublecheck` self-review on the part (three independent diff reviewers); verified in the browser. ZA-129 in progress (Content, Media, the editor dialogs and SEO converted, D110, D111; it closes with 10h-4); ZA-260 found and fixed (Low); ZA-261…ZA-263 recorded (Low, Phase 10i), ZA-264 (Low, Phase 12). ZA-265…ZA-269 unused (Phase 10h-2's range; skipped, not to be filled)
After Roadmap Phase 10h-1 (2026-11-28, merged after 10g-2 and 11h): Build PASS · Warnings: 0 · Vulnerable packages: 0 · Tests: 1500 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis (1377 on its own branch) · Template smoke test passes; `doublecheck` self-review on the part. ZA-129 in progress (the mechanism and the first screens, D90–D97; it closes with 10h-4); ZP-010 proposed. Next free ID: ZA-236 (ZA-240…ZA-249, this part's range, unused; ZA-250…ZA-259 held by Phase 11i, in progress); proposals ZP-004 (ZP-010 used, ZP-011…ZP-019 unused)
After Roadmap Phase 11h (2026-11-28, merged after 10g-2): Build PASS · Warnings: 0 · Vulnerable packages: 0 · Tests: 1489 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis (1400 on its own branch) · Template smoke test passes · `/audit changed` over the phase (a diff reviewer and a unit reviewer): ZA-191, ZA-192, ZA-195, ZA-196 fixed (D80–D83); ZA-230 found and fixed while building; ZA-231…ZA-234 found by the audit and fixed (Low); ZA-235 recorded (Low, Phase 12); ZP-002, ZP-003 proposed. Next free ID: ZA-236 (ZA-220…ZA-229 unused; ZA-240…ZA-249 held by a part in progress)
After Roadmap Phase 10g-2 (2026-11-28): Build PASS · Warnings: 0 · Vulnerable packages: 0 · Tests: 1455 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis · Template smoke test passes · `/audit changed` over the part (a diff reviewer and two unit reviewers): ZP-001 built (D72); ZA-214, ZA-215 fixed (D73); ZA-216, ZA-197 found while building and fixed; ZA-218 (Medium) found by the audit and fixed; ZA-217, ZA-219 recorded (Low, Phase 12). Next free ID: ZA-220
After Roadmap Phase 10g (2026-11-28): Build PASS · Warnings: 0 · Vulnerable packages: 0 · Tests: 1366 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis · Template smoke test passes · `/audit changed` over the phase (a diff reviewer and two unit reviewers): ZA-188 fixed (D38 phase, D66–D71); ZA-199…ZA-201 found and fixed while building; ZA-202…ZA-213 found by the audit and fixed (3 High, 4 Medium, 5 Low); ZA-214, ZA-215 recorded (Low, Phase 12); ZP-001 proposed. Next free ID: ZA-216
After Roadmap Phase 10f-2 (2026-11-27): Build PASS · Warnings: 0 · Vulnerable packages: 0 · Tests: 1221 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis · `doublecheck` self-review on the part. ZA-187, ZA-189, ZA-190 fixed (D64, D65); Phase 10f done. Next free ID: ZA-199
After Roadmap Phase 10f-1 (2026-11-27): Build PASS · Warnings: 0 · Vulnerable packages: 0 · Tests: 1205 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis · Template smoke test passes; `doublecheck` self-review on the part. ZA-155, ZA-163, ZA-193 fixed (D62, D63). Next free ID: ZA-199
After the Phase 11 audit follow-ups (2026-11-27): Build PASS · Warnings: 0 · Vulnerable packages: 0 · Tests: 1175 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis · `doublecheck` self-review. ZA-185 (behaviour, D60) and ZA-198 (D61) fixed. Next free ID: ZA-199
After Roadmap Phase 11 (audit, 2026-11-27): Build PASS · Warnings: 0 · Vulnerable packages: 0 · Tests: 1165 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis · `/audit changed` over 2f4dc41..773505c (deterministic checks; unit reviewers for the front-end path, bootstrap and the public surface; two independent diff reviewers given only the code; two verifiers). Nothing Critical or High from Phase 11. ZA-169…ZA-186 found and fixed (7 Medium, 11 Low); ZA-187…ZA-198 recorded (1 Medium, 11 Low, all older than Phase 11) and assigned to 10f, 10g, 10i and 12; owner questions ZA-185, ZA-198
After Roadmap Phase 11g (2026-11-27): Build PASS · Warnings: 0 · Vulnerable packages: 0 · Tests: 1122 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis · Template smoke test passes; `doublecheck` self-review on the part. ZA-125, ZA-126 fixed; content finders added at the owner's request (D55). Phase 11 done. Next free ID: ZA-169
After Roadmap Phase 11f (2026-11-27): Build PASS · Warnings: 0 · Vulnerable packages: 0 · Tests: 1109 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis · Template smoke test passes; `doublecheck` self-review on the part. ZA-092, ZA-124 fixed. Next free ID: ZA-169
After Roadmap Phase 11e (2026-11-27): Build PASS · Warnings: 0 · Vulnerable packages: 0 · Tests: 1071 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis · Template smoke test passes; `doublecheck` self-review on the part. ZA-090, ZA-091 fixed. Next free ID: ZA-169
After Roadmap Phase 11d (2026-11-27): Build PASS · Warnings: 0 · Vulnerable packages: 0 · Tests: 1050 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis; `doublecheck` self-review on the part. ZA-120, ZA-121, ZA-167 fixed; the failing CI test of 11c (a Windows path separator) fixed. Next free ID: ZA-169
After Roadmap Phase 11c (2026-11-27): Build PASS · Warnings: 0 · Vulnerable packages: 0 · Tests: 1034 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis · Template smoke test passes (Windows PowerShell 5.1; PowerShell 7 in the Linux SDK container), now a CI step; `doublecheck` self-review on the part. ZA-087, ZA-094, ZA-118, ZA-119, ZA-123 fixed; ZA-168 found and fixed; ZA-167 new (Phase 11d). Next free ID: ZA-169
After Roadmap Phase 11b (2026-11-27): Build PASS · Warnings: 0 (now errors; analysers D43) · Vulnerable packages: 0 (CI scans) · Tests: 1026 (1025 pass, 1 skipped for open finding ZA-118), SQL Server (LocalDB), PostgreSQL and Redis; `doublecheck` self-review on the part; CI not run (GitHub only; checked with actionlint/shellcheck and a scratch-repository run of its steps). ZA-089, ZA-109, ZA-131 fixed. Next free ID: ZA-167
After Roadmap Phase 11a (2026-11-27): Build PASS · Warnings: 0 · Vulnerable packages: 0 · Tests: 1016 (1015 pass, 1 skipped for open finding ZA-118), SQL Server (LocalDB), PostgreSQL and Redis; `doublecheck` self-review on the part. ZA-164, ZA-165 fixed; ZA-166 found and fixed. Next free ID: ZA-167
After Roadmap Phase 10e (2026-11-27): Build PASS · Warnings: 0 · Vulnerable packages: 0 · Tests: 993 (992 pass, 1 skipped for open finding ZA-118), SQL Server (LocalDB), PostgreSQL and Redis; `/audit changed` run on the phase (two reviewers: their three Highs — password guessing on unconfirmed accounts, the single-load cache scoped per request, the 404 that counted as the error page — their Mediums and Lows fixed; slow regex redirects, per-server throttles and users deleted before v5 noted). ZA-030, ZA-031, ZA-032, ZA-033, ZA-095, ZA-098, ZA-104, ZA-105, ZA-106, ZA-107, ZA-110, ZA-111, ZA-114, ZA-115, ZA-116, ZA-149, ZA-150 fixed; ZA-164 and ZA-165 new (Phase 11). Next free ID: ZA-166
After Roadmap Phase 10d (2026-11-27): Build PASS · Warnings: 0 · Vulnerable packages: 0 · Tests: 912 (911 pass, 1 skipped for open finding ZA-118), SQL Server (LocalDB), PostgreSQL and Redis; `/audit changed` run on the phase (two reviewers, nothing High: the Medium — Radzen dialogs outside every error boundary — and the Lows fixed; the bins reloading on any save noted). ZA-025, ZA-085, ZA-096, ZA-097, ZA-101, ZA-108, ZA-156, ZA-161 fixed; ZA-026 and ZA-160 resolved. Next free ID: ZA-164
After Roadmap Phase 10c (2026-11-26): Build PASS · Warnings: 0 · Tests: 897 (896 pass, 1 skipped for open finding ZA-118), SQL Server (LocalDB), PostgreSQL and Redis; `/audit changed` run on the phase (one reviewer, nothing High; its two Mediums — a second pick during staging could end the circuit, a new validator instance per render cleared the errors — and its Lows fixed). ZA-015, ZA-027, ZA-028, ZA-029, ZA-078, ZA-100, ZA-112, ZA-127 fixed. Next free ID: ZA-164
After Roadmap Phase 10b (2026-11-26): Build PASS · Warnings: 0 · Tests: 876 (875 pass, 1 skipped for open finding ZA-118), SQL Server (LocalDB), PostgreSQL and Redis; `/audit changed` run on the phase. ZA-012, ZA-018, ZA-077, ZA-099, ZA-117, ZA-144, ZA-145, ZA-146, ZA-157, ZA-159 fixed; ZA-162 found and fixed; ZA-163 new (Backlog). Next free ID: ZA-164
After Roadmap Phase 10a (2026-11-26): Build PASS · Warnings: 0 · Tests: 837 (836 pass, 1 skipped for open finding ZA-118), SQL Server (LocalDB), PostgreSQL and Redis; `/audit changed` run on the phase (one reviewer: its two Mediums — a request id that is not ours threw, `RunAs` reached other circuits' event handlers — and its Lows fixed). ZA-093 fixed, ZA-140 closed (D27), ZA-152 resolved. Next free ID: ZA-162
After Roadmap Phase 10 (2026-11-26): Build PASS · Warnings: 0 · Tests: 828 (827 pass, 1 skipped for open finding ZA-118), SQL Server (LocalDB), PostgreSQL and Redis; `/audit changed` run on the phase (two reviewers: their High and Mediums fixed — tree flags wiped by the bin trees, a front-end cache that never expired on busy pages or kept misses — the rest fixed or recorded as ZA-161). Next free ID: ZA-162
After Roadmap Phase 9 (2026-11-26): Build PASS · Warnings: 0 · Tests: 768 (766 pass, 2 skipped for open findings ZA-011, ZA-118), SQL Server (LocalDB), PostgreSQL and Redis; `/audit changed` run on the phase (two reviewers and a git-history search). Next free ID: ZA-160
After Roadmap Phase 8 (2026-11-26): Build PASS · Warnings: 0 · Tests: 700 (697 pass, 3 skipped for open findings ZA-011, ZA-036, ZA-118), all SQL Server variants run for the first time (LocalDB via `ZAUBER_TEST_SQLSERVER`), PostgreSQL and Redis in Docker; `/audit changed` run on the phase (two reviewers). Next free ID: ZA-158
After Roadmap Phase 7 (2026-11-26): Build PASS · Warnings: 0 · Vulnerable packages: 0 · Tests: 628 (528 pass, 100 skipped: 97 SQL Server variants without `ZAUBER_TEST_SQLSERVER`, 3 for open findings ZA-011, ZA-036, ZA-118), PostgreSQL and Redis tests in Docker; `/audit changed` run on the phase (three reviewers). Next free ID: ZA-153
After Roadmap Phase 6 (2026-11-25): Build PASS · Warnings: 0 · Tests: 428 (425 pass, 3 skipped for open findings ZA-011, ZA-036, ZA-118), PostgreSQL and Redis tests in Docker; `/audit changed` run on the phase
After Roadmap Phase 5 (2026-11-25): Build PASS · Warnings: 0 · Tests: 315 (312 pass, 3 skipped for open findings ZA-011, ZA-036, ZA-118); `/audit changed` run on the phase
After the Phase 4 follow-ups (2026-11-25, RTE 4.0.0): Build PASS · Warnings: 0 · Tests: 259 (256 pass, 3 skipped for open findings ZA-011, ZA-036, ZA-118)
After Roadmap Phase 4 (2026-11-25): Build PASS · Warnings: 0 · Tests: 231 (228 pass, 3 skipped for open findings ZA-011, ZA-036, ZA-118)
After Roadmap Phase 3 (2026-11-25): Build PASS · Warnings: 0 · Tests: 65 (62 pass, 3 skipped for open findings ZA-011, ZA-036, ZA-118)
After Roadmap Phase 1 (2026-11-25, working tree): Build PASS · Warnings: 0 · Vulnerable packages: 0 · Outdated majors: 1 held on purpose (Serilog.AspNetCore 11, needs .NET 11 packages)

## Fixed, resolved, closed and declined

- **Sample database FK fix (`ZauberCMS.Web/app.db`, 2026-12-03, on `rework-2026`; ZA-1572).** Not an audit run.
  - **ZA-1572 (High, fixed)**: Tracked `ZauberCMS.Web/app.db` retained 53 dangling `LastUpdatedById` references (`ZauberContent` 37 rows, `ZauberContentTypes` 16 rows) after `ZauberUsers` was emptied in `07b5d56f`. Starting `ZauberCMS.Web` on a fresh clone crashed on EF Core's SQLite table rebuild in `20261201221444_AddContentCreatedById` with `SQLite Error 19: 'FOREIGN KEY constraint failed'`. Cleared those dangling `LastUpdatedById` columns to `NULL` and ran `VACUUM` (keeping 0 accounts and all sample content/types intact, `PRAGMA foreign_key_check` empty), and added failing-first regression test `MigrationTests.Sample_site_database_migrates_cleanly_with_no_broken_foreign_keys` (verified failing before the fix and 6/6 passing in Release after).

- **Post-P9 user feedback fixes — Context menu toggle, Block List Shadow DOM previews & v4→v5 upgrade guide (2026-12-03, on `rework-2026`, `14b92b02`, `8aeb3262`; ZA-1570, ZA-1571).** Not an audit run.
  - **ZA-1570 (Medium, fixed, `14b92b02`)**: Clicking an already-open Actions menu, sidebar tree `…`/`+` menu, nav group `…`/`+` menu, row menu, or account button flashed closed on `mousedown` and reopened on `click` because Radzen's `RadzenContextMenu` closed on `mousedown` before Blazor's `click` ran. Added capture-phase open-trigger suppression in `ZauberCMS.Components/wwwroot/js/admin-accessibility.js` §8g (ignoring buttons with a live `aria-controls` target such as the publish split button) plus C# toggle guards across all 11 callers (`EntityActionsMenu`, `BaseTree`, `SectionNavGroupActions`, `BlockRowMenu`, `ContentInfoRowMenu`, `ContentListView`, `SettingsRowMenu`, `RecycleBinList`, `NavigationProperty`, `TreeEmptyState` with new `aria-expanded`/`.is-open`, and `UserProfile` replacing its 300 ms timer). Verified by `EntityActionsMenuTests.ZA1570_clicking_an_expanded_actions_menu_closes_it_instead_of_reopening` and E2E `ContentActionsMenuTests.ZA1570_clicking_an_open_menu_button_closes_it_instead_of_reopening`.
  - **ZA-1571 (Medium, fixed, `8aeb3262`)**: Editing an expanded block in `BlockListEditorProperty` removed the block's `_children` entry before `NotifyChanges`, briefly setting `ShowsPreview` to `false` and unmounting `<BlockPreview>` (destroying its Shadow DOM host and reloading custom `<link rel="stylesheet">` stylesheets on every edit); blank `Stylesheets` entries also activated shadow-root mode, and `block-preview.js` did not sync stylesheet changes on an existing host. Kept `_children` populated for expanded blocks across `NotifyChanges` and refreshed with `LoadNestedBlocksAsync(..., force: true)`, filtered blank `Stylesheets` entries in `BlockPreview.razor`, synced `<link>` tags cleanly in `block-preview.js`, and added opt-in `BlockListEditorSettingsModel.ExpandPreviewsByDefault` (`editors_blockExpandPreviews` / `editors_blockExpandPreviewsInfo` switch in `BlockListEditorSettings`). Verified by `BlockListEditorSettingsTests.Expand_previews_by_default_defaults_off_and_round_trips`, `BlockPreviewTests.Blank_stylesheets_render_inline_and_valid_stylesheets_update_shadow_root`, and E2E `BlockListTests.Custom_stylesheets_render_in_shadow_dom_and_live_edits_preserve_shadow_root` (0 axe WCAG 2.2 AA violations).

- **UI programme P9 — Accessibility (WCAG 2.2 AA), reduced motion, dark theme, wording pass, final pairs and ZA-472 (2026-12-02, lanes p9a–p9c + fresh 2-part review + fix lanes p9f1–p9f2 + final verification on `rework-2026`, `34e81daa`…`803423f5`; ZA-1507…ZA-1509, ZA-1525…ZA-1526, ZA-1550…ZA-1569, RV-565–RV-566, D508).** Not an audit run. Every bug fix had a failing-first regression test (L-10).
  - **ZA-1507 (Medium, fixed, `34e81daa`, `4e601711`, `1220667a`)**: Reduced-motion gaps in Radzen `--rz-*` transition/animation variables, hard-coded Radzen transitions/shimmers (`.rz-switch`, `.rz-tooltip`, `.rz-skeleton-wave`, `.rz-skeleton-pulse`, `.rz-progressbar-indeterminate`), `.zauber-spin`, `.zauber-ws-head` scroll animation, side panels, Installer tokens, and SortableJS. Fixed in `layer.css`, `overrides.css`, `zauber-theme.css`, `zauber-components.css`, `BlazoredModalInstance.razor.css`, `InstallerAssets.cs`, `ContentTypeReorder.razor.js`, and `SortableList.razor.js`. Verified failing-first by `MotionTests.Reduced_motion_disables_transitions`.
  - **ZA-1508 (Medium, fixed, `7f0aaf9b`)**: WCAG 2.5.8 target size failures (<24px desktop, <44px ≤768px) across dashboard row links, breadcrumbs, Info links, list sort headers/names, recycle bin links, mobile header brand, Type editor Validation button, and Installer checkbox label. Fixed with token `min-height` rules across `zauber-components.css`, `zauber-theme.css`, `layer.css`, `BlazoredModalInstance.razor.css` (also adding `scroll-padding-top`), `RecycleBinList.razor.css`, and `InstallerAssets.cs`. Verified failing-first by `Wcag22SweepTests.Target_sizes_meet_wcag_2_5_8_desktop_and_mobile`.
  - **ZA-1509 (Medium, fixed, `ebff23c5`)**: `BlazoredModal.razor.js` `escapeIsTheControls()` swallowed `Escape` on `<input readonly>` / `<textarea readonly>` inside read-only side panels (e.g. binned blocks). Excluded `[readonly]` inputs and textareas. Verified failing-first by `BlockListKeyboardJourneyTests` (3/3) and `KeyboardJourneyTests` (3/3).
  - **ZA-1525 (Low, fixed, `c0be1ac9`)**: Workspace name input (`ContentTypeEditor`, `ContentEditor`, `UpdateMediaForm`) rendered 8px wider than its container (`t35-d` P5 minor note) because `.zauber-name-field`'s `flex: 1 1 auto` combined with `-8px` inline-start margin grew the input to `container + 8px`. Added `.zauber-ws-name-box > .rz-textbox.zauber-name-input { flex: 0 1 auto; }`. Verified failing-first in `TypeEditorTests.PairsP5g.cs` (`554.0625px` → `546.0625px`).
  - **ZA-1526 (Medium, fixed, `3c0d8d07`, `b730f140`)**: `zauber-theme.css` lacked `color-scheme: dark` (unlike `account.css` and `InstallerAssets.cs`), leaving light native scrollbars and UA controls on dark admin screens. Added `:root[data-zauber-theme="dark"] { color-scheme: dark; }` and `@media (prefers-color-scheme: dark) { :root:not([data-zauber-theme="light"]) { color-scheme: dark; } }` to `zauber-theme.css` and `layer.css`. Verified failing-first by `DarkThemeSweepTests.ZA1526_dark_theme_sets_dark_color_scheme_for_native_scrollbars_and_controls`.
  - **ZA-1550 (High, fixed, `7e8aed7a`, `87fcff7e`)**: P9 review found `Wcag22SweepTests.CheckReflowAsync` only checked `documentElement`/`body` (blind behind Radzen `.rz-layout { overflow: hidden }`), masking 3 real 320px overflows (`ContentEditor` `.zauber-footer-actions`, `.zauber-zrte .rte-toolbar-block`, and Info General `"Published · draft changes"` `.rz-badge`). Extended `CheckReflowAsync` to check internal scroll/layout containers and visible overflowing children, and fixed all 3 overflows with token CSS. Verified failing-first in `Wcag22SweepTests.Reflow_at_320px_has_no_horizontal_page_overflow`.
  - **ZA-1551 (High, fixed, `1220667a`)**: P9 review found Radzen 13.4.0's `:root:has(>body>*>.rz-layout) { scroll-behavior: smooth; }` beat `html { scroll-behavior: auto; }` under `prefers-reduced-motion: reduce`. Raised specificity to `html:root:has(body .rz-layout), html { scroll-behavior: auto; }` (zero `!important`) in `layer.css`/`zauber-theme.css`. Verified failing-first in `MotionTests.Reduced_motion_disables_transitions`.
  - **ZA-1552 (High, fixed, `1220667a`)**: P9 review found `InstallerAssets.cs` `html` reduced-motion token override lost to `:root` specificity, leaving `--zauber-motion-fast`/`--zauber-motion-spin` non-zero on Installer. Restored `:root` inside `@media (prefers-reduced-motion: reduce)` and excluded that media block in `InstallerPageTests.ZA1483_*`. Verified failing-first in `MotionTests.Reduced_motion_disables_transitions`.
  - **ZA-1553 (Medium, fixed, `2bcc315f`)**: P9 review found mobile `line-height: var(--zauber-size-touch-target)` inflated stacked list/recycle bin/dashboard row heights and subtitle gaps. Replaced with `display: inline-flex; align-items: center; min-height: var(--zauber-size-touch-target)` keeping body `line-height`. Verified failing-first in `Wcag22SweepTests`.
  - **ZA-1554 (Medium, fixed, `2bcc315f`)**: P9 review found missed WCAG 2.5.8 targets `.zauber-unpub-link` (20px) and root `/` `.zauber-link-row .rz-link` (6px wide). Added token `min-width`/`min-height` rules and covered `HomeId` Info view + `UnpublishedContentList` in `Wcag22SweepTests` (verified failing-first).
  - **ZA-1555 (Medium, fixed, `5161bf96`)**: P9 review extended WCAG 2.4.11 focus-not-obscured check to mobile `390×568`, `.zauber-toasts`, and viewport bounds, catching a real 37px overlap of `textarea "Intro"` under `.zauber-footer-actions` on mobile Tab. Added section `8f` in `admin-accessibility.js` to scroll partially clipped controls' full box into view on Tab focus. Verified failing-first in `Wcag22SweepTests`.
  - **ZA-1556 (Medium, fixed, `d137ffd1`)**: Replaced racy `WaitForLoadStateAsync(LoadState.NetworkIdle)` after Install click in `DarkThemeSweepTests.cs` with `AdminPage.WaitForUrlAsync`.
  - **ZA-1557 (Low, fixed, `d137ffd1`)**: Tightened `KeyboardJourneyTests` (removed no-op `.zauber-ws-head.FocusAsync()`, added tree-menu `ArrowDown` active-item change assertion, tightened `AssertFocusVisibleAsync`, and added post-navigation focus assertion), fixing a real post-navigation focus gap in `SectionLayout.OnLocationChanged` + `admin-accessibility.js` (`window.zauberFocusMainIfOutside`) so route changes move focus to `#zauber-main` when focus is outside `main` and no dialog is open (guide §9).
  - **ZA-1558 (Low, fixed, `d137ffd1`)**: Made Structure `Info` and Users `Latest roles` tab assertions unconditional in `DarkThemeSweepTests` and covered both no-cookie and explicit-light-cookie `prefers-color-scheme: dark` branches on `/Account/Login`.
  - **ZA-1559 (Low, fixed, `1220667a`)**: Added RTL specificity selectors (`*[dir=rtl] .rz-progressbar-indeterminate ...`) under `@media (prefers-reduced-motion: reduce)` in `layer.css`/`zauber-theme.css`, verified failing-first in `MotionTests`.
  - **ZA-1560 (Medium, fixed, `ec6dcf24`)**: Fixed async child-load race after Refresh in `TreeKeyboardTests.Focus_survives_expand_and_refresh` by waiting for the rebuilt `Home` node's `aria-expanded="true"` and rendered child `.rz-treenode-content` before `ArrowDown` (3/3 consecutive runs green).
  - **ZA-1561 (Medium, fixed, `eaf08550`)**: Added consolidated `### UI redesign P9` v5 upgrader release-notes section to `Docs/Roadmap.md`.
  - **ZA-1562 & ZA-1563 (Low, fixed, `64ae9adf`)**: Added missing trailing full stops to 3 SEO check messages in Core `Seo.resx` and 3 multi-sentence messages in Core `Membership.resx` (updated `r9.4-wording-diff.md` to 23 total refined keys across 11 files).
  - **ZA-1564, ZA-1565, ZA-1566 (Low, fixed, `eaf08550`)**: Added `DarkThemeSweepTests` refs to `Docs/Roadmap.md` (`D508`), `Docs/AdminUI.md`, and `Docs/Standards.md`; documented `ZA-1509` in `Docs/AdminUI.md`; added `D150` → `D508` supersession cross-reference in `Docs/Roadmap.md`.
  - **ZA-1567 (Low, fixed, `ec6dcf24`)**: Updated stale `Radzen 13.3.0` / `Phase 12` comment and skip text on `TreeRevealTests.ZA472_*` to `Radzen 13.4.0` (both tests stay intentionally skipped).
  - **ZA-1568 & ZA-1569 (Low, fixed, `803423f5`)**: Full-suite E2E run surfaced 2 isolation/timing failures — `DarkThemeSweepTests` now seeds and cleans up its own temporary binned content page and media folder so earlier `RecycleBinPageTests` emptying the shared bin cannot fail it (`ZA-1568`), and `UsersTests.CloseActionsAsync` now waits for focus inside `.rz-context-menu` before sending `Escape`, matching `UsersKeyboardTests` (`ZA-1569`). Whole `ZauberCMS.Admin.E2E` run alone passed **549/549** (51 skipped, 0 failed).
- **UI programme P8 final verification (2026-12-02, lead on `rework-2026`, `5b6fda6a`; ZA-1504…ZA-1506).** Not an audit run. Three defects caught by the first full-suite `ZauberCMS.Admin.E2E` run on `b7a3aa62` and fixed before P8 sign-off.
  - **ZA-1504 (Medium, fixed, `5b6fda6a`)**: All four P8 dashboard filter inputs (`MainContentDashboard.razor`, `MainMediaDashboard.razor`, `MainStructureDashboard.razor`, `LatestUsersDashboard.razor`) used controlled `<RadzenTextBox Value="@_filter" @oninput="OnFilterInput" />`, dropping or scrambling fast typed characters across Blazor Server round-trips (same root cause as ZA-1350; caught by `P8KeyboardJourneyTests.Journey1_dashboards_and_C13_keyboard_walk`). Replaced with `<input type="text" class="rz-textbox zauber-full-width" @bind="..." @bind:event="oninput" @bind:after="Schedule*Filter" ... />`. Verified by `ZauberCMS.Components.Tests` (1,408/1,410) and `P8KeyboardJourneyTests` (3/3).
  - **ZA-1505 (Low, fixed, `5b6fda6a`)**: `TypeFlowsTests.cs`, `TypeStructureTests.cs`, and `TypeFlowsShots.cs` waited on hand-rolled `document.getAnimations().some(a => a.playState === 'running')`, which timed out after 20s once `/admin/structure` adopted `.zauber-ws-head`'s scroll-driven animation (`a.timeline !== document.timeline`). Made `AxeReport.SettledAsync` `public` and replaced the hand-rolled waits with it. Verified by whole `ZauberCMS.Admin.E2E` run (536/582 passed, 0 failed).
  - **ZA-1506 (Medium, fixed, `5b6fda6a`)**: `BlazoredModal.razor.js`'s `take()` and `panelOpened()` focused a modal's `dialog` without checking `isTopPanel(dialog)`. When a two-level side-panel stack opened back-to-back, Panel 1's `panelOpened` animation-end callback stole focus from Panel 2 (dropping focus to `document.body` because Panel 1's frame was already `inert`), causing `Escape` to miss Panel 2's keydown listener (caught by `BlockListKeyboardJourneyTests.Block_list_settings_and_binned_read_only_blocks_by_keyboard`). Guarded both `take()` and `panelOpened()` with `if (!isTopPanel(dialog)) return;`. Verified 3/3 consecutive runs of `BlockListKeyboardJourneyTests` and full `ZauberCMS.Admin.E2E` run (536/582 passed, 0 failed).
- **UI programme p8x (2026-12-02, lane `p8x` on `ui-p8x`, `87d98a19`, `e98cf3ef`; ZA-1500…ZA-1503).** Not an audit run. Fresh after-P8 captures (`C:/Projects/ZauberCMS-artifacts/after-p8/final/`), side-by-side mock-up pairs (`C:/Projects/ZauberCMS-artifacts/pairs-p8/`, 109 pairs across 58 states: 94 ok/(b)/(c) on first pass, 15 pairs with 4 `(a)` defects fixed and verified clean in `pairs-p8/fixed/`, 0 open `(a)`s), WCAG 2.2 AA axe sweep (126 runs, 0 violations), and 3 end-to-end keyboard journeys (`P8KeyboardJourneyTests`). Every defect fix had a regression test verified to fail before the fix and pass after (L-10).
  - **ZA-1500 (Medium, fixed, `87d98a19`)**: Content dashboard Welcome block (`MainContentDashboard.razor`, `zauber-components.css`; `s08-a` light/dark, `s08-c` light, `s10-b` light/dark — 5 pairs) rendered inside a bordered `<AdminBox>` card with 15px `AdminHeadingRole.Box` instead of directly on the canvas with 18px `type-title` (`AdminHeadingRole.Page`, `Level="2"`). Moved onto `<div class="zauber-dash-welcome">` directly on the canvas with `AdminHeadingRole.Page`. Verified failing-first in `P8MockupPairsTests.ZA1500_Content_dashboard_welcome_sits_on_canvas_with_title_typography` (light & dark).
  - **ZA-1501 (Medium, fixed, `87d98a19`)**: C13 `UnpublishedContentList` page links (`zauber-components.css`; `c13-a`, `c13-b`, `c13-d` — 5 pairs) rendered in blue `color-accent-text` at rest instead of `color-text-title` (turning accent on hover), and load failure (`UnpublishedContentList.razor`; `c13-c` light/dark — 2 pairs) left the initial `"1 page"` subtitle in the panel header. Set `.zauber-unpub-link` to `color: var(--zauber-color-text-title)` (`:hover` `color-accent-text`) and called `BlazoredModal?.SetSubtitle(null)` in the load error catch block. Verified failing-first in `P8MockupPairsTests.ZA1501_Unpublished_panel_links_use_title_colour_at_rest` (light & dark) and `DashboardReviewFixesTests.ZA1501_UnpublishedContentList_clears_panel_subtitle_when_load_fails`.
  - **ZA-1502 (Low, fixed, `87d98a19`)**: Media dashboard desktop non-image file icons (`zauber-components.css`; `p09-a` light/dark — 2 pairs) rendered inside `.zauber-dash-row-icon` with no border, visually floating next to 36×36 `.zauber-dash-media-thumb` thumbnails. Added `.zauber-media-dash-table .zauber-dash-row-icon` with `border-radius: var(--zauber-radius-sm)` and `border: var(--rz-border-width) solid var(--zauber-color-divider)`. Verified failing-first in `P8MockupPairsTests.ZA1502_Media_dashboard_desktop_file_icons_render_in_bordered_tiles` (light & dark).
  - **ZA-1503 (Medium, fixed, `87d98a19`)**: Account mobile (`≤768px`) Show/Hide password toggle (`account.css`; `s11-g` light — 1 pair) had `44×44px` at `top: 0; inset-inline-end: 0` with no border, causing its hover/active fill to paint over the password input's 1px border. Added `border: var(--rz-border-width) solid transparent; background-clip: padding-box; border-radius: var(--zauber-radius-md);` so the 44×44 touch target stays intact while hover/active fill clips cleanly inside the input border. Verified failing-first in `P8MockupPairsTests.ZA1503_Account_mobile_password_toggle_keeps_44px_target_inside_input_border`.
- **UI programme p8f3 (2026-12-02, lane `p8f3` on `ui-p8f3`, `c5adef95`, `a3beb3ea`, `986893cb`; ZA-1490…ZA-1498).** Not an audit run. Fresh Phase P8 review fixes for R8.6 system states, ZA-1351, `AdminAddressRefused` integration (`r8b` #1–#2), and P8 docs/release notes (`review-p8/system-states-and-crosscutting-findings.md`). Every code fix had a regression test verified to fail before the fix and pass after (L-10).
  - **ZA-1490 (High, fixed, `c5adef95`)**: `UsersList.razor`'s `HandleUsersChanged` called `NavigationManager.NavigateTo(...)` directly on out-of-band role deletion with no `_disposed` guard and no disposal cancellation, bypassing ZA-1351 deferral. Injected `UnsavedChangesNavigation`, added `_disposed` guards around every `await`, routed deletion leave through `NavigateOutOfBandWithoutAskingAsync(..., this)`, and called `CancelPendingNavigation(this)` in `Dispose()`. Verified failing-first with `CircuitNavigationDeferralTests.ZA1490_UsersList_defers_role_delete_navigation_while_disconnected_and_drops_on_dispose`.
  - **ZA-1491 (Medium, fixed, `a3beb3ea`)**: `AdminAddressRefused.razor` used pre-`p8b` `.zauber-account-links` on `<ul>` (rendering a browser bullet + 40px indent) and component-local `.zauber-refused-lede`, while `AdminAddressRefused.razor.css` used raw `1px` border and lacked `flex-wrap`/`overflow-wrap: anywhere` for IPv6 addresses at 320–390px. Switched to `.zauber-account-lede` and `.zauber-account-linklist`, removed `.zauber-refused-lede`, updated `.zauber-refused-address` to `border: var(--rz-border-width) solid var(--zauber-color-divider)`, `flex-wrap: wrap`, `max-width: min(100%, calc(var(--zauber-space-8) * 10))`, and added `overflow-wrap: anywhere` on `.zauber-refused-address-value`. Verified failing-first in `SystemStatesTests.Ip_refusal_shows_page` (computed `list-style-type: none`, `padding-left: 0px`, and 39-char IPv6 reflow at 390px and 320px).
  - **ZA-1492 (Medium, fixed, `c5adef95`)**: `CircuitConnectionState` and `UnsavedChangesNavigation` used separate locks (`_gate` vs `_pendingGate`), allowing TOCTOU races on disconnect/reconnect/close, unsynchronized `_leavingFor`, dropped `_pending` when a reconnect dropped mid-handler, and post-disposal navigation during `forceLoad`. Unified both under `CircuitConnectionState.Gate`, added monotonic `ConnectionGeneration` for catch-path reconnect detection, tracked cancelled owners in a `ConditionalWeakTable` (checked atomically under `_gate`), and synchronized all `_leavingFor` accesses. Verified failing-first with 4 new tests in `CircuitNavigationDeferralTests` (`ZA1492_*`).
  - **ZA-1493 (Medium, fixed, `a3beb3ea`)**: `RedirectNotAuthorized.razor` cleared `_showAdminNoAccess = false` before `await BackOfficeAccess.GetSectionsAsync(User)`, unmounting `SectionLayout` on every parameter re-set; `SystemStatesTests` also lacked assertions for in-circuit URL, RV-520 admin-only page copy, and RV-521 inaccessible-section 404. Deferred `_showAdminNoAccess`/`_refusedPath` mutation until after `await` completes (or when redirecting away), verified failing-first with `RedirectNotAuthorizedTests.ZA1493_Parameter_reset_while_showing_AdminNoAccess_keeps_SectionLayout_mounted_during_await`, and added all three missing E2E assertions in `SystemStatesTests`.
  - **ZA-1494 (Medium, fixed, `a3beb3ea`)**: `AdminErrorBoundary`'s `Try again` button (`ButtonSize.Small`, 32px) lacked a `<= 768px` rule raising it to `--zauber-size-touch-target` (44px, guide §10). Added `@media (max-width: 768px)` rule in `AdminErrorBoundary.razor.css` and verified failing-first (`32px` → `>= 44px`) in `SystemStatesTests.Error_boundary_and_error_bar_pass_axe_and_recover`.
  - **ZA-1495 (Medium, fixed, `986893cb`)**: Updated `Docs/AdminUI.md` account layout and installer documentation to reflect R8.4's split layout and completed R8.5 installer, and fixed the custom `IAccountLayout` example snippet to include `ZauberCMS.Components.bundle.scp.css`, `js/account-password.js`, and `.zauber-account` > `.zauber-account-art` + `.zauber-account-card`.
  - **ZA-1496 (Low, fixed, `986893cb`)**: Aligned IP-refusal `Cache-Control` docs in `Docs/AdminUI.md`, `Docs/Roadmap.md`, and `Docs/ui-ux/ROADMAP.md` (RV-523) to `Cache-Control: no-store`, matching `AdminAccessMiddleware`, `AdminAddressRefused`, and `AdminAccessTests`.
  - **ZA-1497 (Low, fixed, `a3beb3ea`)**: Added matching `title="@L["general_close"]"` to `#blazor-error-ui .dismiss` in `SectionLayout.razor` (guide §9) and verified failing-first in `SystemStatesTests.Error_boundary_and_error_bar_pass_axe_and_recover`.
  - **ZA-1498 (Low, fixed, `986893cb`)**: Normalized all four P8 release-note sections in `Docs/Roadmap.md` to sibling `### UI redesign P8a`…`P8d` headings in order (`P8a`, `P8b`, `P8c`, `P8d`) with blank lines between sections.
- **UI programme p8f1 (2026-12-02, lane `p8f1` on `ui-p8f1`, `17c178da`, `89040ef1`, `e7861b52`, `37b3b9f6`; ZA-1465–ZA-1478, RV-530).** Not an audit run. Fixed all 14 findings from the fresh Phase P8a review (`C:/Projects/ZauberCMS-artifacts/review-p8/dashboards-and-empty-states-findings.md`), each with failing-first regression tests (L-10).
  - **ZA-1465 (High, fixed, `17c178da`)**: `MembershipService.QueryRolesAsync` had no switch arms for `GetRolesOrderBy.DateUpdated` or `DateUpdatedDescending` (both fell through to `DateCreated DESC`) and lacked `.ThenBy(p => p.Id)` tie-breakers, breaking `LatestRolesDashboard`'s "Last updated" sort. Added both arms and `.ThenBy(p => p.Id)` on every arm. Verified failing-first by `DashboardQueryTests.ZA1465_QueryRoles_orders_by_DateUpdated_and_DateUpdatedDescending` across SQLite, PostgreSQL, and SQL Server.
  - **ZA-1466 (High, fixed, `e7861b52`)**: `.zauber-list-table th:first-child { width: 48%; }` gave `MainMediaDashboard`'s 36px `Type` thumbnail column 48% width on desktop. Added `zauber-media-dash-table` (`th:first-child { width: var(--zauber-space-10); }` and `th:nth-child(2) { width: 48%; }`). Verified failing-first by `DashboardReviewFixesTests.ZA1466_MainMediaDashboard_uses_media_dash_table_class_with_narrow_type_column` and E2E bounding-box assertion in `DashboardsTests.Each_section_landing_links_work`.
  - **ZA-1467 (High, fixed, `89040ef1`)**: Retry in `AdminLoadRegion` never set `_loading = true` (`_yourLoading`/`_recentLoading`) in `MainContentDashboard`, `UnpublishedContentList`, `MainMediaDashboard`, `MainStructureDashboard`, `LatestUsersDashboard`, and `LatestRolesDashboard`, preventing `aria-busy="true"`/skeleton and flashing `AdminEmptyState` during retries. Set loading flags at the start of every reload method. Verified failing-first by three `ZA1467_*` bUnit tests in `DashboardReviewFixesTests`.
  - **ZA-1468 (High, fixed, `89040ef1`)**: Mobile `ShowMoreAsync` lacked a re-entrancy guard and `Disabled` state in `UnpublishedContentList`, `MainMediaDashboard`, `MainStructureDashboard`, `LatestUsersDashboard`, and `LatestRolesDashboard`, risking duplicate `@key` crashes on double-tap. Added `_loadingMore` guard, `Disabled="@_loadingMore"`, and row-Id deduplication across all five (and deduplication on `MainContentDashboard`). Verified failing-first by two `ZA1468_*` bUnit tests in `DashboardReviewFixesTests`.
  - **ZA-1469 (Medium, fixed, `17c178da`)**: `MainContentDashboard.LoadUnpublishedCountAsync` still called `QueryContentAsync` (eagerly including `PropertyData` and `UnpublishedContent`). Short-circuited `ContentService.GetDataGridContentAsync` when `parameters.Take <= 0` (`Items = []`, COUNT only) and switched `LoadUnpublishedCountAsync` to `GetDataGridContentAsync(new() { OnlyUnpublished = true, Take = 0 })`. Verified failing-first by `DashboardQueryTests.ZA1469_GetDataGridContent_TakeZero_OnlyUnpublished_returns_exact_count_with_empty_items` (3 DBs) and `ContentAndMediaTests.The_content_dashboards_unpublished_count_is_a_button_described_by_its_help`.
  - **ZA-1470 (Medium, fixed, `e7861b52`, RV-530)**: `MainContentDashboard` stacked `Your activity` and `Recent activity` in 1 column on desktop instead of the approved 2-column grid (`s08-a`, `s10-b`, guide §7.7). Wrapped both activity cards in `.zauber-dash-grid` (2 equal `minmax(0, 1fr)` columns above 768px, 1 column at ≤768px, zeroed `.zauber-box + .zauber-box` top margin inside `.zauber-dash`/`.zauber-dash-grid`). Verified failing-first by `ContentDashboardLayoutTests` and E2E `ContentDashboardTests.ZA1470_activity_cards_are_two_columns_at_1440_and_stacked_at_768_and_390`.
  - **ZA-1471 (Medium, fixed, `89040ef1`)**: Unbounded `@for (var p = 1; p <= TotalPages; p++)` pager loops in `UnpublishedContentList`, `MainMediaDashboard`, `MainStructureDashboard`, `LatestUsersDashboard`, and `LatestRolesDashboard` overflowed on large datasets. Added shared `ListPages.Window(currentPage, totalPages, maxButtons = 7)` and wired all five pagers. Verified failing-first by two `ZA1471_*` bUnit tests in `DashboardReviewFixesTests`.
  - **ZA-1472 (Medium, fixed, `17c178da`)**: `DashboardQueryTests` tested `PropertyData` omission against a zero-property type and never asserted `LastUpdatedBy`, `UnpublishedContentId != null`, or soft-delete exclusion. Strengthened both tests with persisted property values, a published-with-changes draft, a recycled draft, and an explicit author asserting `LastUpdatedBy` true/false across all 3 DB providers.
  - **ZA-1473 (Medium, fixed, `89040ef1`)**: Added `_yourVersion` to `MainContentDashboard`, `_disposed` guards across all 5 dashboards' `AppState` and debounce continuations, and `ListPages.ReloadTake` / `ListPages.PagesQuery` on `AppState`-triggered reloads so mobile "Show more" rows are preserved (RV-412). Verified failing-first by three `ZA1473_*` bUnit tests in `DashboardReviewFixesTests`.
  - **ZA-1474 (Low, fixed, `37b3b9f6`)**: Defaulted `_mayOpenContent`/`_mayOpenMedia` to `false` in `ContentTypeDeleteRefusal`, `ContentPickerProperty`, and `MediaPickerProperty` (with `OnInitialized` fallback to `true` only when auth/access services are unregistered) so links/Open buttons never flash before `CanOpenSectionAsync` completes. Verified failing-first by three `ZA1474_*` bUnit tests in `SectionDashboardsTests`.
  - **ZA-1475 (Low, fixed, `e7861b52`)**: Hid the filter toolbar on `MainContentDashboard`, `MainMediaDashboard`, `MainStructureDashboard`, and `LatestUsersDashboard` when the list has zero items and no filter is active (`s10-b`, RV-344, RV-392). Verified failing-first by `DashboardReviewFixesTests.ZA1475_Empty_dashboards_hide_filter_toolbar` and E2E `EmptyStatesTests.Every_empty_list_shows_a_working_action`.
  - **ZA-1476 (Low, fixed, `37b3b9f6`)**: Added `_loaded` guard to `SectionDashboards` so `EmptyContent` does not flash before `OnInitializedAsync` completes. Verified failing-first by `SectionDashboardsTests.ZA1476_SectionDashboards_does_not_flash_EmptyContent_while_auth_is_pending`.
  - **ZA-1477 (Low, fixed, `e7861b52`)**: Fixed `MainStructureDashboard` null `DateUpdated` handling in `MobileMeta` and `<time>` (avoiding Humanizer `"never"` / dangling `" · "`), changed `.zauber-dash-list > li:hover` to `var(--zauber-color-surface-hover)`, lowered `MainMediaDashboard.BuildFilter` via `ToLowerInvariant()` in C# (ZA-017 Turkish locale), and rendered a separate right-aligned `<time datetime="...">` element on `UnpublishedContentList` mobile rows (`c13-d`). Verified failing-first by four `ZA1477_*` bUnit tests in `DashboardReviewFixesTests`.
  - **ZA-1478 (Low, fixed, `37b3b9f6`)**: Added automated bUnit coverage in `SectionDashboardsTests` (`ZA1478_*`, 3 facts) for the R8.1 closed-section gates in `MediaPickerProperty`, `ContentPickerProperty`, and `MainContentDashboard`.
- **UI programme p8f2 (2026-12-02, lane `p8f2` on `ui-p8f2` from `5fcb2ccd`, `728ac3b2`, `00f9d719`; ZA-1480…ZA-1484, RV-535–RV-536).** Not an audit run. Fixed findings #3–#7 of the P8 fresh review (`C:/Projects/ZauberCMS-artifacts/review-p8/account-and-installer-findings.md`); every bug fix verified with a failing-first regression test (L-10).
  - **ZA-1480 (Medium, fixed, `728ac3b2`, RV-535)**: `account-password.js` `bindEnhancedLoad()` lacked an idempotency guard (binding `enhancedload` twice when `window.Blazor` existed before `load`), and arriving at `/Account/Login` from a public non-`BlankLayout` page via Blazor enhanced navigation skipped executing `<HeadContent>` `<script>` tags so no Show password toggle rendered. Added `enhancedBound` guard in `account-password.js`, stripped `blazor-enhanced-nav` on `/Account/*` in `AdminAccessMiddleware`, and added `data-enhance-nav="false"` on `<main class="zauber-account">` in `BlankLayout.razor`. Verified failing-first by `AdminAccessTests.ZA1480_An_account_response_refuses_enhanced_navigation_so_account_scripts_run` and `AccountTests.Show_password_toggles_type` (navigating from `/e2e-public-page` → `/Account/Login` → `/Account/Register`).
  - **ZA-1481 (Low, fixed, `728ac3b2`)**: Already-signed-in `"Log out"` link on `Login.razor` and `Register.razor` (`s11-h`) rendered as a bare inline `<a>` in `<p class="zauber-account-text">` (~17px tall, below WCAG 2.5.8 24px and guide §10 44px). Switched both to `<ul class="zauber-account-linklist">` (matching `AccessDenied` and `NotFound404`, `min-height: var(--zauber-size-touch-target)`). Verified failing-first in `AccountTests.Sign_in_wrong_password_then_right` (`Height >= 44`).
  - **ZA-1482 (Low, fixed, `728ac3b2`, RV-536)**: SSR account and fallback pages ignored `prefers-color-scheme: dark` when no `ZauberAdminTheme` cookie was present, unlike the installer. Added `@media (prefers-color-scheme: dark) { :root:not([data-zauber-theme="light"]) { ... } }` to `build_tokens.py` / `zauber-theme.css` (and `color-scheme: dark` in `account.css`), updated `App.razor` to emit `data-zauber-theme` whenever an explicit cookie is present (omitting it when absent outside `/admin`), and added conditional `standard-dark-base.css` with `media="(prefers-color-scheme: dark)"` in `BlankLayout.razor` when no cookie is present. Verified failing-first by `AccountTests.Account_pages_follow_system_dark_scheme_without_cookie` (system dark without cookie + explicit light cookie override, axe 0) and updated `ThemeGuardTests`.
  - **ZA-1483 (Low, fixed, `728ac3b2`)**: `InstallerAssets.Css` `--zauber-font-mono` listed `Consolas` instead of `tokens.json`'s `"Segoe UI Mono"`, and `InstallerMiddleware.DescribePasswordRules` omitted `RequiredUniqueChars > 1` despite ZA-1400 enforcing it. Aligned `--zauber-font-mono` to `tokens.json`, added `installer_passwordUniqueChars_one`/`_other` to `Installer.resx`, and appended it in `DescribePasswordRules`. Verified failing-first by `InstallerPageTests.ZA1483_installer_css_tokens_match_tokens_json` and `InstallerMiddlewareTests.ZA1400_administrator_step_reflects_custom_identity_password_rules`.
  - **ZA-1484 (Low, fixed, `00f9d719`)**: Closed R8.4/R8.5 test coverage gaps: `AccountTests.Refused_post_does_not_send_the_password_back` now also covers `ResetPassword` `OnValidSubmit` invalid-token refusal and `Register` `OnValidSubmit` `FormProtection` (`TooFast`) + ASP.NET Identity password-policy refusals; `AccountPagesTests` now covers `ExternalLoginPicker` (0 vs 2 providers, `aria-hidden` `"or"`, sentence buttons without icons) and `ExternalLogin` (`j03-f` `"Log in with GitHub"` heading, error alert, back link); `InstallerTests` now covers `#db-password` Show/Hide toggle and `"Installing…"` busy submit state (`aria-busy="true"`, no `disabled`) in `Fresh_install_completes_on_empty_db`, real-browser custom-rules ZA-1400 (`RequireNonAlphanumeric=true`, `RequiredUniqueChars=6`), and `JavaScriptEnabled = false` fallback (`:has()` provider toggle + single-page setup submission).
- **UI programme p8c (2026-12-02, lane `p8c` on `ui-p8c`, `66ffeb37`, `1b1b55ed`; ZA-1435, RV-510–RV-511).** Not an audit run. R8.5 installer redesign (`account/j05-a`–`j05-o`), preserving ZA-1400 and adding real-browser E2E coverage (`InstallerTests`).
  - **ZA-1435 (Medium, fixed, `66ffeb37`, RV-511)**: `InstallerPage.PaneState` inferred installation completion from `Step == InstallerStep.Message && ConfiguredDatabase != null && !MessageIsProblem`. That caused `"Installed with warnings"` (`j05-l`, which sets `MessageIsProblem = true`) to show Administrator–Review as still to do on an installed site, and `"Too many attempts"` (`j05-n`, HTTP 429 with a configured database and `MessageIsProblem = false`) to mark every step done although nothing was installed. Added internal `InstallerPageModel.IsInstalled` (set only on `PostSetupAsync`'s installed-with-warnings response) and updated `DatabaseState`/`PaneState` to follow it. Verified failing-first with `InstallerPageTests.Message_pages_show_the_right_step_states` and `InstallerMiddlewareTests.R85_too_many_attempts_with_configured_database_keeps_setup_steps_todo`.
- **UI programme p8d (2026-12-02, lane `p8d` on `ui-p8d`, `5195540d`…`eff54da9`; ZA-1351 closed, RV-520–RV-523).** Not an audit run. R8.6 admin system states (`j06-a`, `j06-b`, `j07-a`, `s12-a`, `s12-c`) and Blazor out-of-band delete navigation crash fix.
  - **ZA-1351 (Medium, fixed, `5195540d`)**: `EditContent.HandleContentDeleted` and sibling `AppState.On*Deleted` navigation handlers (`UpdateMedia.razor`, `Folder.razor`, `ContentTypeEditor.razor`, `RoleEditor.razor`, `UserEditor.razor`) called `NavigationManager.NavigateTo(...)` while a circuit was disconnecting or disconnected, and lacked `_disposed` guards after `await`s, causing Blazor's `RemoteNavigationManager` to throw unhandled `TaskCanceledException` into `CircuitHost`. Added a scoped `CircuitHandler` (`CircuitConnectionHandler` + `CircuitConnectionState`, internal, registered in `AdminUiStartup`), added `UnsavedChangesNavigation.NavigateOutOfBandWithoutAskingAsync` and `CancelPendingNavigation` (deferring out-of-band navigations while disconnected until `OnConnectionUpAsync`, executing only the latest deferred URI on reconnect, dropping pending navigations on `OnCircuitClosedAsync` or component disposal, and catching `TaskCanceledException`/`JSDisconnectedException`/`ObjectDisposedException` in the disconnect race window), and wired all 6 delete handlers with `_disposed` checks after every `await` and cancellation on dispose. Verified with failing-first bUnit/unit regression suite `CircuitNavigationDeferralTests` (6 cases: disconnected deferral & reconnect replay, latest-wins coalescing, circuit close drop, owner disposal drop, `UpdateMedia` disposed mid-`await` — seen failing before the fix — and `EditContent` disconnected delete deferral); `PreviewTests` 0 `SiteLog` errors.
- **UI programme p8b (2026-12-02, lane `p8b` on `ui-p8b`, `86ffe41d`, `5f7c2df9`; ZA-1420, RV-500–RV-501).** Not an audit run. R8.4 account pages (J01–J04) and site fallback pages (J08).
  - **ZA-1420 (Medium, fixed, `86ffe41d`, RV-501)**: Static SSR `<InputText type="password">` on `Login.razor`, `Register.razor`, and `ResetPassword.razor` echoed the posted plaintext password back into the HTML `value="..."` attribute whenever a POST was refused (wrong credentials, validation error, or lockout). Added internal `AccountField` (which always renders `value=""` for password inputs) and cleared `Password` / `ConfirmPassword` in model state on both `OnValidSubmit` and `OnInvalidSubmit`. Verified failing-first with `AccountTests.Refused_post_does_not_send_the_password_back` (initially failed seeing `value="Secret-Sentinel-P8b-98765!"` in the HTML response on `Login`, `Register`, and `ResetPassword`, then passed across all three pages after the fix).
- **UI programme p8a (2026-12-02, lane `p8a` on `ui-p8a`, `1efc153c`, `96931b9a`, `3e47a965`; ZA-713 closed, ZA-1401…ZA-1403, RV-490–RV-491).** Not an audit run. Rebuilt all five section landings, `SectionDashboards`, and C13 `UnpublishedContentList` to approved mock-ups (`s08-a`, `s08-b`, `s08-c`, `s10-a`, `s10-b`, `c13-a`–`c13-e`, `p04-a`, `p09-a`, `p09-b`, `p40-a`, `p40-b`, `t09-structure-info`), audited empty states and cross-section links across the admin, and verified on 1440 light/dark and 390 light (24 shots in `C:/Projects/ZauberCMS-artifacts/after-p8/p8a/`).
  - **ZA-713 (Low, closed, `96931b9a`, `3e47a965`, RV-491)**: `MainContentDashboard` rendered two `RadzenDataGrid`s whose pagers both used the accessible name `"Pagination"` (axe best-practice `landmark-unique`). Replaced the two grids with card lists using 5-row Skip/Take `"Show more"` (`s08-a`/`s08-c`) and gave every remaining dashboard/C13 pager a unique accessible name (`dashboards_*PagesNav`). Verified with `ContentDashboardTests.ZA713_content_dashboard_has_unique_landmarks` (axe `best-practice` `landmark-unique` on C01, seen failing before the fix and passing after).
  - **ZA-1401 (Medium, fixed, `1efc153c`, `96931b9a`, `3e47a965`)**: `MainContentDashboard` previously counted unpublished pages by fetching a 100-row page via `QueryContentAsync` (loading `PropertyData`) and taking `Items.Count`, capping the count at 100 and over-fetching property values. Switched the count to `QueryContentAsync(new() { OnlyUnpublished = true, AmountPerPage = 1 }).TotalItems` and added `DataGridContentParameters.IncludeParent` and `OnlyUnpublished` (with deterministic `.ThenBy(p => p.Id)`) so dashboard lists and C13 load `Parent` and `LastUpdatedBy` without `PropertyData`. Verified by `ContentDashboardTests.Unpublished_count_is_not_capped_at_100` and `DashboardQueryTests` on SQLite, PostgreSQL, and SQL Server.
  - **ZA-1402 (Low, fixed, `96931b9a`, `3e47a965`)**: `SettingsIndex` rendered a stray "Create content type" button and Structure access check, and `MediaIndex` used `perm_media` instead of `photo_library`. Removed the button/check on `SettingsIndex` (non-admins now see the `p40-a`/`p40-b` `AdminEmptyState` card; admins still redirect to Global settings per D444) and updated `MediaIndex` to `photo_library`. Verified by `EmptyStatesTests.Links_to_closed_sections_are_text` and `DashboardsTests.Each_section_landing_links_work`.
  - **ZA-1403 (Low, fixed, `96931b9a`, `3e47a965`)**: Cross-section links/actions remained active for closed sections in `ContentTypeDeleteRefusal`, `MediaPickerProperty`, and `ContentPickerProperty`, and `Languages` had no empty state when empty. Gated cross-section links/actions via `IBackOfficeAccessService.CanOpenSectionAsync` (rendering plain text or omitting `Open` when closed) and added `AdminEmptyState` with `"Create language"` to `Languages`. Verified by `SectionDashboardsTests.Closed_section_pages_in_delete_refusal_render_as_plain_text` and `EmptyStatesTests`.

- **Installer fix ZA-1400 (2026-12-02, on `rework-2026`).** Not an audit run. Spotted by Lee during the post-P4 walkthrough.
  - **ZA-1400 (Medium, fixed)**: On the installer's **Create the administrator** step (`InstallerSetupStep.razor`, `InstallerMiddleware.cs`, `InstallerPageModel.cs`, `InstallerAssets.cs`), pressing Continue or Enter previously only ran HTML5 `required` and advanced to Site/Review, leaving `Zauber:Identity:Password*` failures to bounce back after final submit with an empty password field. Passed `IdentityOptions.Password` on `InstallerPageModel` (internal), emitted `data-pw-*` rule and localised `membership_identityPassword*` message attributes on `#admin-password` with an inline `<p class="field-error" id="admin-password-error" role="alert" hidden>` slot (`aria-describedby="admin-password-error admin-password-rules"`), and validated all six ASP.NET Identity password rules (`RequiredLength`, `RequireDigit`, `RequireLowercase`, `RequireUppercase`, `RequireNonAlphanumeric`, `RequiredUniqueChars`) inside `paneIsValid` on Continue/Enter (setting `aria-invalid="true"`, focusing `#admin-password`, and clearing/re-checking live on input) while keeping server-side Identity validation as the backstop. Verified with `InstallerMiddlewareTests.ZA1400_administrator_step_emits_password_rules_and_inline_error_slot` (seen failing before the fix) and `ZA1400_administrator_step_reflects_custom_identity_password_rules`; `PublicApiTests`, `ZauberTextResourceTests`, `InstallServiceTests` (64/64) and `TypographyGuardTests` (167/167) pass; Release build 0 warnings.

- **UI programme p4x (2026-12-02, lane `p4x` on `ui-p4x`, `f4b6c341`, `b64a7154`; ZA-1385…ZA-1387, RV-476).** Not an audit run. After-P4 comparison against all 69 approved P4 mock-ups (`C:/Projects/ZauberCMS-artifacts/pairs-p4/`, 60 ok/(b)/(c) on first pass, 9 pairs with 3 `(a)` defects, all fixed and re-shot in `pairs-p4/fixed/`, 0 open), WCAG 2.2 AA axe sweep across all 69 shots + 4 P4 snapshot screens (`D01`, `D02`, `D04`, `D06`, 0 violations), and P4 keyboard journeys (`BlockListKeyboardJourneyTests`, 3 end-to-end tests). Every fix had a regression test seen failing first (`P4MockupPairsTests`, 4 cases, L-10).
  - **ZA-1385 (Medium, fixed, `f4b6c341`, RV-476)**: `.block-list-item.is-dragsource` (`bl-08` light and dark) applied `opacity: var(--zauber-opacity-drag)` (0.4) to the whole row, dropping label and meta text contrast below WCAG 2.2 AA 4.5:1 (serious axe `color-contrast` violation in both themes). Replaced whole-row opacity with a dashed `color-border-control` border on `color-surface-alt`, muted AA text tokens (`color-text-secondary` / `color-text-tertiary`), and `opacity: var(--zauber-opacity-drag)` only on the decorative `aria-hidden` `.block-list-item-icon`. Verified with `P4MockupPairsTests.ZA1385_drag_source_row_passes_axe_contrast_in_both_themes` (light and dark, axe 0).
  - **ZA-1386 (Medium, fixed, `f4b6c341`)**: `BlockListEditorProperty` lacked `.zauber-editor-states` on its root `div`, causing `DynamicContentProperty` (`zauber-components.css`) to draw a fallback 3px vertical red bar + 8px left padding beside the whole block list when a list-level validation error fired (`bl-29` light and dark). Added `zauber-editor-states` to `ListClass` and styled `[data-zauber-invalid="true"] > .block-list-editor .block-list-empty` with `border-color: var(--zauber-color-danger)`. Verified with `P4MockupPairsTests.ZA1386_invalid_block_list_draws_no_fallback_left_bar`.
  - **ZA-1387 (Low, fixed, `f4b6c341`)**: `ListContentTypes.razor.css` did not override `.zauber-group-title`'s 15px `type-heading` / `color-text-title` on `.zauber-catalogue-heading` (`bl-02`, `bl-02x`, `bl-18`). Styled `.zauber-catalogue-group ::deep .zauber-catalogue-heading` with `font: var(--zauber-type-caption) var(--zauber-font-sans); letter-spacing: 0.01em; color: var(--zauber-color-text-secondary);`, matching `bl-02`/`bl-18` and `ItemChooser.razor.css`. Verified with `P4MockupPairsTests.ZA1387_catalogue_folder_headings_use_caption_type_and_secondary_colour`.
  - Also updated `NestedBlocksTests.Nested_list_under_min_joins_page_summary` (`f4b6c341`) from pre-ZA-1374 `.block-list-min` `"At least 1"` to RV-475's `.block-list-empty-text` `"Add at least 1 block."`.

- **UI programme P4 review fixes (2026-12-02, lanes `p4f1`, `p4f2`, `p4f3` + lead glue `c7d7cf17`; ZA-1350, ZA-1352…ZA-1384, RV-475).** Not an audit run. Fresh three-part review of P4 at `3ee9b887` (`C:/Projects/ZauberCMS-artifacts/review-p4/{core-and-data,block-list-ui,block-panels}-findings.md`). Every bug fix had a regression test seen failing first (L-10).
  - **ZA-1350 (High, fixed, `e3990d3d`)**: `ListContentTypes` used manual `value="@_search" @oninput` without `@bind` (`SetUpdatesAttributeName`), letting InteractiveServer overwrite fast keystrokes ("quo" → "qo"), and fetched cover media in an N+1 loop while flashing `"Search 0 block types"`. Switched to `@bind="_search" @bind:event="oninput"`, batched covers in one `QueryMediaAsync`, and guarded load placeholder/focus.
  - **ZA-1352…ZA-1355 (High, fixed, `8f544185`, `79f70f09`)**: hardened `BlockClipboardService.PasteBlockAsync` and `BrowserBlockClipboardStore.GetEntriesAsync` as an untrusted JSON boundary — refuse null rows/dictionaries/`Guid.Empty` ids, deduplicate entry ids (preventing `@key` circuit crash), coalesce null property values, require `IsElementType && !IsComposition && !IsFolder` on all pasted rows, refuse cycles/duplicate refs/dangling foreign block ids, and enforce `MaxDepth`/`MaxBlocks` bounds early with lazy per-level conversion.
  - **ZA-1356, ZA-1357 (High, fixed, `4596fd21`, `c7d7cf17`)**: enforced `MinBlocks` on save and paste even when a Block List `PropertyData` row is absent or has a malformed non-empty value (still warn-only on unchanged legacy lists); added `PasteBlockParameters.RootContent` and `ContentEditScope.CurrentItem` so `CountPageBlocksAsync` counts unsaved page-level and open-panel block edits (including brand-new unsaved pages) against the 5,000-block cap.
  - **ZA-1358 (Medium, fixed, `a1da829e`)**: `ContentVersioningService.RestoreBlockListContentAsync` now cascades omitted deleted-type blocks across `RelatedContentId`, paired `SettingsId`s, and nested lists on unpublished-page version restores so zero orphan rows remain.
  - **ZA-1359 (Medium, fixed, `c9791e5a`, `79f70f09`)**: made `BlockClipboardService` and `BrowserBlockClipboardStore` `public class` (D53), updated `PublicTypes.txt`, and added a DI decoration test.
  - **ZA-1360, ZA-1361 (Low/Medium, fixed, `a1da829e`, `c9791e5a` + docs commit)**: fixed `IBlockClipboardService.PasteBlockAsync` XML doc (RV-468), copied `ContentType` on `includePendingChanges: true` draft overlays in `GetBlocks`/`GetBlockItems`, fixed minor R4.17 doc discrepancies (`Docs/Roadmap.md`, `Docs/Services.md`, `Docs/BlockListEditor.md`, `UI-UX-GUIDE.md` §8/§9), and added Core test coverage (`BlockItemsTests`, `BlockTreeValidationTests`, `NestedContentTreeTests` on all 3 DBs).
  - **ZA-1362 (High, fixed, `6b1561fd`)**: settled child side-panel scope before un-inerting the lower panel and respected `prefers-reduced-motion: reduce`, eliminating the 400ms panel-close data-loss race.
  - **ZA-1363 (High, fixed, `6fede8d5`, `5a30a3c3`)**: tracked `_listProblemsAtLoad` when reopening a block with a nested list count problem so Done/Back still enforces `MinBlocks`/`MaxBlocks` until fixed while keeping unchanged legacy lists warn-only.
  - **ZA-1364 (High, fixed, `a1da829e`, `fc4417f2`, `c7d7cf17`)**: added `ValidationFields.BlockSettingsPropertyValue` + 4-arg `TryParseBlockPropertyValue(..., out bool inSettings)` and `InSettings` on `BlockProblem`/`BlockTarget`, separating Content vs Settings validation routing and summary paths when both types share a composition.
  - **ZA-1365…ZA-1371 (Medium/Low, fixed, `f6a7c3c8`…`ed97525f`)**: scoped Content `<FormErrorSummary/>` inside Content view on block panels; normalized empty/whitespace `RootName` and preserved Level 1 chip; added focus containment and return-to-`×` on `"Close all block panels?"` (`CloseAllBlockPanelsConfirm`); pruned stale page `<FormErrorSummary>` block links when blocks are fixed or deleted; prioritized `.block-list-add button` in `FormErrorSummary.razor.js`; omitted `"keeping changes"` labels on read-only binned panels; tightened `BlockSettingsTests.Views_switch_from_the_keyboard` to assert single-Tab exit (ZA-1165).
  - **ZA-1372…ZA-1384 (High/Medium/Low, fixed, `e3990d3d`…`36523ecb`)**: added synchronous JS `dataTransfer.setData` for Firefox drag and parent-driven `BlockListItem.IsDragSource` so `.is-dragsource` never sticks after drop; populated `_settingsRows` on paste and bound `SettingsRowOf` for immediate preview settings; added `bl-09`/`bl-09x` empty block list box and read-only empty text (RV-475); raised `.block-list-child` to 44px at ≤768px; moved clipboard live region into `ListContentTypes` with `\u00A0` re-announce; kept `Alt+↑/↓` focus on Settings button; added warning lead icon to `f10-b-6` remove confirm; wired `ElementTypePickerPanel` `AriaDescribedBy`, search focus, and `"For {property}"` subtitle (`PropertySettingsContext`) plus Stylesheets `role="group"`; deduplicated concurrent `BrowserBlockClipboardStore` JS imports; fixed clipboard meta leading dot when type missing; raised `LoadTypesAsync` `AmountPerPage` to `int.MaxValue`; prevented Space scrolling page on read-only `Open`/child links; guarded `BlockPreview.ShowSkeletonLaterAsync` disposal.

- **UI programme p5g (2026-12-02, the rest of the P5 pairs and two shared items: ZA-1299, ZA-1340, ZA-1341; on
  `ui-p5g`, rebased on `bede0de4`).** Not an audit run. Each fix's test was seen failing before it. Decisions RV-473,
  RV-474 (`Docs/ui-ux/ROADMAP.md`); release notes in `Docs/Roadmap.md` ("UI redesign P5g"); the pairs again in
  `C:/Projects/ZauberCMS-artifacts/pairs-p5/fixed/`, the verdicts in its README.
  - **ZA-1299 (Medium, fixed)**: the after-P5 pairs' (a)s lane p5f left open or fixed in part. `t35-c`: saving a
    composition whose alias another composition on a type that uses both has said the own-property sentence; it says
    `content_propertyAliasUsedByTwoTypes`, naming both and the type (Core; test
    `TypeValidationMessageTests.ZA1299_a_clash_between_two_compositions_names_both_and_the_type_they_are_on`, all three
    providers). The type page (`TypeEditorTests.ZA1299_*` in `TypeEditorTests.PairsP5g.cs`, 6): no browser "×" in
    a search box (`t02-b`, an element screenshot with and without any cancel button); at 390 the picker's 32px tiles
    and 56px rows and the description box's 54px (`t10-a`, `t10-b`); the alias-taken message under the alias in the
    name's column (`t35-d`); "Required message" and "Pattern message" (`t03-b`); Change alias's old alias in the
    code face (`t03-c`, `EmphasisedText.Mono`); "Preview image" and its line, the block label's help (`t07-b`,
    RV-473); a composition's row's visible "Sort order" (`t08-a`). The settings panels
    (`PropertySettingsPairsTests`, 9 cases): the pickers' lists on their label's line, 38px a row (`f10-a`,
    `f10-k`); the colour theme's 52px swatches, 10px apart, framed in the divider, the cross on a dark disc (`f10-d`,
    light and dark); the editor note's six tools on the rich text frame, its 160px text, the colour box with Clear
    beside it (`f10-f`, RV-474); each crop on its own card (`f10-h`); the rich text settings' tight rows under their
    own line (`f10-n`, RV-473); TinyMCE's API key drop-down 320px (`f10-q`). Commits `ce97ec23`, `afa4d117`,
    `99240a51`, `0dc6dd4b`.
  - **ZA-1340 (Medium)**: a focused text box, text area, number box, password box, date picker's box or list box
    filter drew its accent edge and a 1px shadow, no 2px ring at a 2px offset (guide §4.8, §6.2), in every section
    (4 P5 pairs; lane p6f's pairs): Radzen's focus rules draw `--rz-input-focus-outline`, none in the Standard
    theme. `zauber-theme.css` sets it (and its offset) on those inputs and rings a list box's filter. Test:
    `TextInputFocusRingTests.ZA1340_every_text_type_input_draws_the_2px_ring_at_a_2px_offset` (eleven boxes in
    Structure, Content, Media, Settings, Users and Your account; all failed before). `4678ac1d`.
  - **ZA-1341 (Low)**: the workspace footer's current crumb. Radzen's breadcrumb marked the last crumb's `li`, so
    its label (the mock-ups' `span.rz-label[aria-current="page"]`) was drawn at 400 in the text colour, not the
    theme's 500 in the title colour; the type page's tree caption, given as `Text`, was marked as a second current
    page; lane p6f's media crumb carried the mark twice. Each footer gives its last crumb as `Text` (Radzen marks
    its label), the caption as the item's content, the last label in the title colour. Test:
    `FooterBreadcrumbTests.ZA1341_every_workspace_footer_marks_its_last_crumb_the_current_page` (a page, a type, a
    media item, Global settings, a role, a user; failed on all six before). `0328386e`.
  - **ZA-1342 (Low)**: found by the lane's keyboard pass of the panels it changed: a drop-down's, a multi-select's and
    a colour box's keyboard focus drew no ring (Radzen's focus rules for them draw `--rz-input-focus-outline` too, and
    the colour picker's outranks the colour editor's own ring). Set on them while the focus is the keyboard's
    (`:focus-visible`). Test: `TextInputFocusRingTests.ZA1342_a_drop_down_and_a_colour_box_draw_the_ring_on_keyboard_focus`
    (both failed before). `27e0b658`.
  - **The fresh re-measure** of the re-shot pairs (a new agent, `pairs-p5/detail-p5g/`) found four more, fixed in
    `db63d753`, each test seen failing first: the 1px focus shadow sat in the ring's 2px gap (ZA-1340, ZA-1342; the
    tests read the gap); the editor note's first line 30px under its area's top (`f10-f`, 10px drawn); the settings
    line bolded the type as well as the property (every `f10-*`; `EmphasisedText.FormatFirst`); Add crop outlined,
    drawn a small text button (`f10-h`, `f10-k`). The text guard's follow-up: `b19304b6`.
- **Lead, P4 merge (2026-12-02, after lane p4c: ZA-1330; after lanes p4e and p4g: ZA-1315).** Not an audit run.
  - **ZA-1330 (Low, tests)**: every axe run (`AxeReport.RunAsync`, page or part) measured the page at once, so a
    dialog or popup still fading in failed color-contrast. ZA-1207 had fixed it in one test (`LanguagesTests`);
    after lane p4c's side-panel shell, `TypeEditorTests.Delete_empty_tab_asks_first` failed it every run (the
    confirm's danger Delete over the Edit tab panel). `AxeReport` now waits for every timed animation on the page
    to end first (not a spinner's, which runs for ever, nor a scroll-driven one). Test: that test, 3 runs, and the
    accessibility, languages and nested block classes.
  - **ZA-1315 (Low, tests)**: two `SitemapFilesTests` (`ZA586_a_file_name_that_is_not_a_plain_name_…` and
    `ZA586_a_file_of_the_site_s_own_is_never_written_over_…`) timed out on every provider since the P7 merge (found by
    lane p4g, failing at `4bc91588`, passing at `a6820366`). Each saved two sitemaps on one website root, and ZA-1216
    (P7) keeps the first sitemap of each root in every read, the generator's included, so the second was never
    written. The behaviour is the decided one (a site has a sitemap a root); the tests now give each sitemap its
    own root. Test: the class, 9 of 9, on the three providers.
- **UI programme P7x (2026-12-02, the after-P7 comparison with the mock-ups: ZA-1240…ZA-1258; on `ui-p7x`).** Not an
  audit run. Every P7 screen (R7.1–R7.8's mock-ups, 71 states, light and dark) was shot from the base `e9ce38b8` and
  paired with its mock-up (`C:/Projects/ZauberCMS-artifacts/pairs-p7`, README with each pair's verdict); the
  differences no decision covered were fixed, each with a test that failed before its fix (`P7MockupPairsTests`
  16 of 16, `RolesTests` and `ConfirmTests` one each), the open calls decided as RV-430–RV-436
  (`Docs/ui-ux/ROADMAP.md`); the release notes in `Docs/Roadmap.md` ("UI redesign P7x"); the confirm's focus in
  `Docs/AdminUI.md`; the row in `Docs/ui-ux/UI-UX-GUIDE.md` §17. The findings were fixed in the lane, not left open. The fixed pairs (`pairs-p7/fixed/`) were measured again by a
  fresh agent, whose two finds were fixed too (`f34e45b6`, `20a4c3f3`). Tests: release build 0 warnings; bUnit 1274 (1272 passed, 2 skipped: ZA-472); Core `ZauberTextResourceTests` and `PublicApiTests` 17 passed; the whole E2E project at `e91b7a7e` 425 tests: 385 passed, 39 skipped, 1 failed (`ImageCropperTests.ZA854_…`, "the test's data was not all removed: the media folder", under the full run's load; passed 3 of 3 alone; not P7, for the lead); after `f34e45b6`, `20a4c3f3`, `064d9cab` the users, settings, SEO, confirm, editor and pairs classes again: all passed; the gated snapshot suite 35 screens passed, axe 0; the capture class 286 axe runs, 0 violations; 84 keyboard journeys clean but the list box's ring the walk does not read (RV-435).
  - **ZA-1240 (Low)**: the gated snapshot suite's I02 (a role's users) waited for the table's rows, which R7.6 hides
    at 768px and below: it timed out at 390 and 768 and shot nothing there. It waits for the table's visible rows or
    the stacked list's. Test: the gated suite's I02 at 390 and 768. `d847a1d2`.
  - **ZA-1241 (Low)**: a role property's Move to another tab panel was "Change tab" with the tabs only: no property
    name under the title, no lede naming the role, the property's own tab choosable. `RoleEditor.ChangeTab` passes what
    the type editor's does (title, sub line, icon, `CurrentTabAlias` by the property's tab, `PropertyName`,
    `TypeName`). **ZA-1242 (Low)**: its Settings panel named no owner; it passes `OwnerName` (the role's name).
    Test: `RolesTests.A_role_property_s_move_and_settings_panels_name_the_property_and_the_role` (failed before:
    "Change tab"). `5be1145d`.
  - **ZA-1243 (Low)**: Global settings' two numbers were bare `RadzenNumeric`, not the one stepper (`zauber-num`;
    `p06-a`, guide §6.2). Test: `P7MockupPairsTests.ZA1243_…` (1440 and 390). `7442c2c2`.
  - **ZA-1244 (Low)**: the dictionary key was 14px; `p03-d`, `p03-e` draw 13px. Test: `ZA1244_…`. `7442c2c2`.
  - **ZA-1245 (Low)**: at 768px and below a card's first row started 4px high (`p06-c`, `p20-e`, `p04-h`), and a row's
    two-line text area was 56px against 58 (`p03-e`). Test: `ZA1245_…`. `7442c2c2`.
  - **ZA-1246 (Low)**: at 768px and below the selected tab's 2px underline showed one pixel: the tab strip scrolls and
    so clips it, and the tab overhangs it by 1px. Test: `ZA1246_…`. `7442c2c2`.
  - **ZA-1247 (Low)**: the list pager padded 8px with its pages 4px apart (drawn 10 and 2); a stacked row's "…" was
    space-2 from the card's edge (drawn space-4); the audit log's stacked rows overrode the shared 64px row. Test:
    `ZA1247_…`. `7442c2c2`.
  - **ZA-1248 (Low)**: a settings list's row "…" menu was anchored on the row's inline wrapper (its foot 9px above
    the button's) at the button's start, and Radzen pushed it left past the card; it opens a step under the button,
    its end on the button's end (`p20-c`; `EntityActionsMenu.razor.js` `anchorEnd`, additive). Test: `ZA1248_…`.
    `7442c2c2`; at 768px and below it answered for the table's hidden button too and opened the menu off the window:
    a button with no box has no anchor (the test at 390 too), `f34e45b6`.
  - **ZA-1249 (Low)**: the sidebar's first group caption sat 12px high and each later one 8px low (the mock-ups'
    `.zauber-group-title` is a space-3 step under what is above it). Every section with captions. Test: `ZA1249_…`.
    `7442c2c2`.
  - **ZA-1250 (Low)**: a side panel's summary sat space-4 above its card (guide §6.6: space-5) and its footer's
    buttons were 8px apart (the panel shell's `.zp-foot`: 12, 8 at 768px). Every side panel. Test: `ZA1250_…`.
    `7442c2c2`.
  - **ZA-1251 (Low)**: the redirect panel's regex note sat 8px under its switch (drawn 12) and the redirects table's
    To URL 9px from its arrow (drawn 12). Test: `ZA1251_…`. `7442c2c2`.
  - **ZA-1252 (Low)**: the sitemap's content types had Radzen's bare filter in a 38px head (`p25-b`), and the keyboard
    pass found the filter showing its focus by its border's colour alone; it is the checkbox list, whose filter takes
    the text box's ring. Test: `ZA1252_…`. `7442c2c2`.
  - **ZA-1253 (Low)**: in the SEO property's checker tab the address row sat 16px low (the tab strip's step on top of
    the row's) and its label 8px high (the full-width row's `padding-top: 0` reached the rows inside it; `p26-b`).
    Test: `ZA1253_…`. `7442c2c2`; the self-review found the fix outranking the stacking rules (8px over a stacked
    label at 390): it goes there too, the test at 390 as well, `064d9cab`.
  - **ZA-1254 (Low)**: the user page's "Last updated" icon was 20px, its band 2px taller than drawn. Test:
    `ZA1254_…`. `7442c2c2`.
  - **ZA-1255 (Low)**: the section and role checkboxes kept Radzen's inner stack's gap (16px between sections, a 36px
    pitch, boxes 8px above their names), a section the editor can't give was in the text colour, and the Update roles
    and Change password cards were plain boxes (`p04-c`, `p04-d`, `p04-f`, `p12-d`). Test: `ZA1255_…`. `7442c2c2`;
    the 36px items then sat 8px under the "Sections" label (the list's space-2 top, for 20px boxes): no top, the
    limit line a space-2 step under them, the test checking the row on the label's line, `20a4c3f3`.
  - **ZA-1256 (Low)**: a role's tab tools were md buttons (36px; at 390 they wrapped), and "User not found" showed
    `search_off` where `p11-c` draws `person_off` ("Role not found" copies it). Test: `ZA1256_…`. `7442c2c2`.
  - **ZA-1257 (Low)**: on a role's tab the first property's Move up and the last's Move down were live and did nothing
    (dead UI, guide §2.1); the type editor's bounds are passed. Test: `ZA1257_…`. `7442c2c2`.
  - **ZA-1258 (Medium)**: `AdminConfirm` focuses Cancel as it is drawn, then loads and starts its focus-holding
    script, which took the focus back to Cancel whenever it was elsewhere: a keyboard user who had already pressed Tab
    to the verb on a slow circuit was moved back, and their Enter cancelled. Under the full E2E run's load,
    `SeoTests.Redirect_deleted_by_keyboard_gives_the_focus_to_the_next_row` saw its row stay (rework-2026 `8c57ae11`).
    The script leaves a focus already in the confirm where it is. Test:
    `ConfirmTests.ZA1258_a_focus_moved_on_before_the_confirm_s_script_comes_stays_where_it_is` (the script's request
    held until after the Tab; failed before); SeoTests run several times beside other E2E classes, passed.
    `d7f260ad`.
- **UI programme p5f (2026-12-02, the P5 review's fixes and the P5 pairs: ZA-1280…ZA-1299; on `ui-p5f`).** Not an
  audit run. The fresh review of P5 (`review-p5/structure-flows-findings.md`, `type-workspace-findings.md`, read at
  `8c57ae11`): all nineteen findings confirmed in the code and recorded (`cda927f2`), then fixed, each with a regression
  test seen failing without its fix (a temporary mutation, or the sources reverted), except where said. The decisions
  are RV-450–RV-455 in `Docs/ui-ux/ROADMAP.md`, the release notes in `Docs/Roadmap.md` ("UI redesign P5f"), the row in
  `Docs/ui-ux/UI-UX-GUIDE.md` §17 (tests run).
  - **ZA-1280 (High)**: Structure's import imported a package's pages too, published as the file said, with no word of
    them and no Content access asked. The import brings in the type alone unless `ImportContentTypeParameters.IncludeContent`
    is set (the panel never sets it) and says how many pages it left out (RV-450: Umbraco's import creates types, never
    content; no starter kit or installer imports a package, so the page import stays for code, opt-in). Tests:
    `ContentTypeImportExportTests.ZA1280_an_import_brings_in_the_type_alone_unless_asked_for_its_pages`, E2E
    `TypeFlowsTests.ZA1280_import_brings_in_the_type_alone_and_says_the_pages_were_left_out`. `00ac8707`.
  - **ZA-1281 (Medium)**: Move, Create folder and Import wrote with no Structure access check. Each panel asks right
    before its save, the Move and Create folder menus before they open (as Delete and Export). Tests:
    `StructureReviewFixesTests.ZA1281_*` (4: the menus refuse; each panel allowed as it opened, refused at the write,
    nothing written). `65684101`.
  - **ZA-1282 (Medium)**: a package with a `null` list or a nameless tab passed `ContentTypePackage.Read` and threw in
    the import. `Read` reads null lists as empty, drops nulls, refuses a tab with no name and a property with neither
    alias nor name. Tests: `Import_of_a_non_json_file_is_refused` (3 more shapes),
    `ZA1282_a_package_with_null_lists_imports_without_throwing` (2). `00ac8707`.
  - **ZA-1283 (Medium)**: an import's parent alias matched any type, so a type could land in another tree's folder (or
    under a page type) and show in no tree; allowed children took any kind. The parent is a folder of the package's own
    kind, allowed children page types only. Test: `ZA1283_an_import_goes_only_into_a_folder_of_its_own_kind`. `00ac8707`.
  - **ZA-1284 (Low)**: the element type's delete refusal badged a page that is not published "Published".
    `ContentTypeUsageState.NotPublished`, badged "Not published" (RV-454). Test:
    `ContentTypeUsageTests.Element_type_usage_names_its_pages_with_their_state` (an unpublished page added). `00ac8707`.
  - **ZA-1285 (Low)**: a second copy of a type had the first's alias, so its save was refused. Numbered: "Copy of
    Article (2)" (RV-451). Test: `TypeFlowsTests.ZA1285_a_second_copy_of_a_type_is_numbered_and_saves`. `7a2d0a98`.
  - **ZA-1286 (Low)**: the type page's live reads (Used by, the compositions) landed on another type opened meanwhile,
    and a composition refresh remembered an edit made while it read as saved. A load stamp is checked after each await,
    and clean is read again right before it is remembered. Tests:
    `StructureReviewFixesTests.ZA1286_a_used_by_read_that_ends_after_another_composition_opened_is_not_shown_there`,
    `ZA1286_an_edit_made_while_a_composition_is_read_again_is_not_remembered_as_saved`. `7a2d0a98`.
  - **ZA-1287 (Low)**: an update over an existing alias could turn a type with pages into a folder. A save that changes
    `IsFolder` is refused (RV-453). Test: `ZA1287_a_type_never_becomes_a_folder`. `00ac8707`.
  - **ZA-1288 (Low)**: every type save re-read an open composition's whole Used by. Only for a type that uses it now or
    was listed. Test: `ZA1288_a_compositions_used_by_is_read_again_only_for_a_type_that_uses_it_or_was_listed`. `7a2d0a98`.
  - **ZA-1289 (Medium)**: Change alias took an empty alias (or one that cleans to nothing); the property then had no
    alias and no button to give it one. Refused under the box; the validator refuses a named property with no alias;
    the row shows "Change alias" when it has none. Tests:
    `FieldValidationTests.ZA1289_a_property_with_a_name_and_no_alias_is_refused_under_its_name`, E2E
    `TypeEditorTests.ZA1289_change_alias_keeps_cleans_and_refuses_an_empty_alias`. `00ac8707`, `7a2d0a98`.
  - **ZA-1290 (Low)**: Reorder and Done reordering were two buttons, and the data source's and the note colour's Clear
    went as they cleared: the focus fell to the page. One Reorder button; Clear focuses the control it cleared. Tests:
    `TypeEditorTests.ZA1290_reorder_and_done_reordering_keep_the_focus`,
    `ZA1290_clear_hands_the_focus_to_the_data_source_it_cleared` (`document.activeElement` after a key press). `7a2d0a98`.
  - **ZA-1291 (Low)**: after Move to another tab the focus fell to the page and the row was on a hidden tab. That tab is
    shown and Change tab has an id the panel's close finds. Test:
    `ZA1291_move_to_another_tab_shows_it_and_the_focus_comes_back`. `7a2d0a98`.
  - **ZA-1292 (Low)**: a tab's delete dropped the focus. It goes to the tab now shown, else Add tab (from the Edit tab
    panel with tabs left, the panel gives it back to Edit tab). Test:
    `ZA1292_deleting_a_tab_moves_the_focus_to_the_tab_shown_or_add_tab`. `7a2d0a98`.
  - **ZA-1293 (Low)**: Enter in the unlocked alias box saved and dropped the focus. The lock button takes it. Test:
    `ZA1293_enter_in_the_unlocked_alias_box_leaves_the_focus_on_the_lock`. `7a2d0a98`. **Added at the lead's request**
    (no ZA number was left in the lane's range, so it is recorded here): the whole E2E run on `rework-2026` at
    `4bc91588` failed `TypeEditorTests.ZA1195_enter_in_the_unlocked_alias_box_saves` once under load (stored "ast").
    Both causes were real. The test's race: the box still had the focus while that Enter's save ran (its render not
    back), so the test's next edit and Enter landed during the save, the Enter ignored as a save runs (by design: the
    footer shows it busy); the test now waits for the save to finish. The editor's: a name, alias or description typed
    while a save ran was remembered as saved, so the page looked clean and leaving dropped it without asking; it now
    stays unsaved when it differs from what the save stored. Test:
    `StructureReviewFixesTests.ZA1293_a_name_typed_while_the_save_runs_stays_unsaved` (the save held at the service;
    fails without the fix).
  - **ZA-1294 (Low)**: Enter in the Tags settings' new-tag box saved and closed the panel, the tag not added. Enter
    adds it (`data-zauber-enter-adds`). Test: `ZA1294_enter_in_the_new_tag_box_adds_the_tag_and_keeps_the_panel`. `7a2d0a98`.
  - **ZA-1295 (Low)**: a double click on a property's or tab's Delete could open two confirms. One removal at a time (a
    guard in the row and in the page). **Test downgraded:** neither harness overlaps the second click with the dry run
    (a bUnit test with a held read, and the E2E `ZA1295_a_double_click_on_delete_opens_one_confirm`, both pass on the
    base), so the E2E test stays as a check, not a regression test; the guard stays as defence. `7a2d0a98`.
  - **ZA-1296 (Low)**: on a type with one tab, Change tab opened a panel with nowhere to go (dead UI). Left out, its slot
    kept (RV-452, `PropertyEditor.CanChangeTab`). Test: in `ZA1291_…` (a one-tab type has no Change tab). `7a2d0a98`.
  - **ZA-1297 (Low)**: the data source drop-down named a help id that is not drawn when a source has no description.
    One condition for both. Test:
    `StructureReviewFixesTests.ZA1297_the_data_source_is_described_by_its_help_only_when_the_help_is_drawn`. `7a2d0a98`.
  - **ZA-1298 (Low)**: Change alias had no test (ZA-1061's property half), nor did "Change alias stops the following".
    Tests: `ZA1289_…` (kept as it is; `Meta Title` gives `MetaTitle`),
    `ZA1298_change_alias_on_a_new_property_stops_it_following_its_name`: tests of behaviour already there, so they pass
    on the base and fail under the review's mutation. `7a2d0a98`.
  - **ZA-1299 (Medium, in part)**: the after-P5 pairs (`C:/Projects/ZauberCMS-artifacts/pairs-p5`, 141 pairs, four
    reviewers). Fixed (`a351165d`; tests `TypeEditorTests.ZA1299_*`, 5, each failed on the base): the alias lock at 24px
    (the band as drawn) and the unlocked box 128px; the list boxes' filter with its edge; the Templates card's line; the
    block label in the code face; Is element type read only across its field; the tab panels' and a composition's row
    sort order as the short stepper; Move to another tab's lede; Change alias's notice tone; the reorder hint; the
    confirms' names in bold and listed "A, B and C", the composition removal's `link_off` and one closing line; settings
    fields at their drawn width; date-only Min and Max dates; full stops on three source descriptions. The rest is open
    in `report.md` (ZA-1299).

- **UI programme p6f (2026-12-02, P6's review fixes and the view bar's Tab: ZA-1165, ZA-1260…ZA-1273; on `ui-p6f`).**
  Not an audit run. A fresh review of P6 at `e5bee3d1` (two reviewers, reading only) found 14 defects; each was
  confirmed in the code (and in a test seen failing first) and fixed with its regression test. Release notes in
  `Docs/Roadmap.md` ("UI redesign P6f"); decisions RV-440–RV-445 in `Docs/ui-ux/ROADMAP.md`.
  - **ZA-1165 (Low)**: every view bar held the first Tab, and the first after an arrow key: Radzen's `RadzenSelectBar`
    (13.4) prevents the key's default by a flag (`preventKeyPress`) that starts true and is cleared only on the server.
    `admin-accessibility.js` section 6 moves a Tab prevented on `.rz-selectbar` to the next Tab stop, as it does for
    the grid and the tree (RV-440). Fixed in `cda165e8`; E2E `ViewBarKeyboardTests.ZA1165_one_tab_goes_into_a_view_bar_and_one_out_of_it`
    (content page, content type, media item, media folder), seen failing first on all four.
  - **ZA-1260 (Medium, security)**: replacing a media item's file left the old file on disk, served at its old address
    outside the restricted list, never removed by a delete; a save that failed after the file was written left the new
    file with no row and the form showing it as stored. `SaveMediaAsync` removes the replaced file and its copies with
    the change, removes a file written for a failed save and gives the item handed in its file fields back (RV-441).
    Fixed in `420663da`, `67d067f9` and `eacc1fd2` (the lane's self-review: a file a stored row points at stays, the commit is not cancelled once files go); Core `MediaReplaceFileTests` (six, SQLite, PostgreSQL, SQL Server; four seen failing first),
    E2E `MediaItemTests.Remove_image_without_new_file_is_refused` (the old address is 404).
  - **ZA-1261 (Medium)**: a Media Picker whose Allowed media types is Folder alone let any file be chosen (Folder alone
    left no file type, read as "any"). Fixed in `55a12975`; bUnit `MediaTreeWithUploadVisualStateTests.ZA1261_a_property_that_takes_folders_only_greys_out_every_file`.
  - **ZA-1262 (Medium, a11y)**: in the media picker, opening a folder (its card, the path) or the last Show more lost
    the focus to the page. The focus goes to the first card, else the place in the path (RV-442). Fixed in `75ee7987` and `eacc1fd2` (a waiting focus dropped when a search is typed or the tab changes);
    bUnit `MediaPickerFixesTests.ZA1262_show_more_hands_the_focus_to_the_first_card_it_added`, E2E
    `MediaAccessibilityTests.The_folder_and_the_picker_work_by_keyboard` (document.activeElement after Enter, no
    focus by hand).
  - **ZA-1263 (Low)**: the picker's Show more pressed while a folder or a search loaded mixed two lists. Fixed in
    `75ee7987`; bUnit `MediaPickerFixesTests.ZA1263_show_more_waits_while_a_folder_loads`.
  - **ZA-1264 (Low)**: Create folder ▾ on a folder page acted on the folder before while the next loaded, and a late
    answer for a folder left behind won. Fixed in `dd603314`; bUnit `CreateMediaButtonsTests` (two).
  - **ZA-1265 (Low)**: an upload's every file waited for the folder page's reload (every circuit's). The handler is no
    longer awaited by the save (RV-445). Fixed in `dd603314`; E2E `MediaFolderFixesTests.ZA1265_an_upload_is_not_held_up_by_the_folder_s_reload`.
  - **ZA-1266 (Low)**: after moving to another folder during an upload, the queue named the new folder. Fixed in
    `dd603314`; E2E `MediaFolderFixesTests.ZA1266_the_queue_names_its_folder_after_the_page_moves_and_the_upload_buttons_wait`.
  - **ZA-1267 (Low)**: a rename of a folder above left the meta line and Back stale. Fixed in `dd603314`; E2E
    `MediaFolderFixesTests.ZA1267_a_folder_renamed_above_updates_the_place_and_back`.
  - **ZA-1268 (Low, a11y)**: the Upload buttons stayed enabled and did nothing while a queue ran; now aria-disabled
    with their reason (RV-443). Fixed in `dd603314`; E2E the ZA1266 test above.
  - **ZA-1269 (Medium, a11y)**: choosing a file in the item's drop zone hid the focused input, so the focus fell to the
    page; it goes to the chosen file's Remove. Fixed in `50b899d5`; E2E `MediaItemTests.Remove_image_without_new_file_is_refused`.
  - **ZA-1270 (Low)**: a save refused for a Details field while Info showed left the field hidden; Details shows.
    Fixed in `50b899d5`; bUnit `MediaItemWorkspaceTests.ZA1270_a_save_refused_for_a_details_field_while_info_shows_shows_details`.
  - **ZA-1271 (Low)**: `/admin/media/createfolder/{id}` with a file's, a binned folder's or an unknown id opened the
    item's page with no panel and no reason; it says why and goes to the Media start (RV-444). Fixed in `50b899d5`; bUnit
    `MediaItemWorkspaceTests.ZA1271_an_old_create_folder_address_under_no_live_folder_says_why_and_goes_to_the_start` (three).
  - **ZA-1272 (Low, docs)**: Services.md, `IMediaService.GetMediaUsageAsync` and `MediaUsage` did not say a use inside
    a block is its page's. Fixed in the docs commit. The `ui-p6b` hashes cited in ROADMAP R6.3 and the guide's p6b row
    are left for the lead's remap at the end, as briefed.
  - **ZA-1273 (Low, tests)**: three claims unchecked: the cropper's value after a focal point move and a view switch
    (bUnit `MediaItemWorkspaceTests.ZA1273_a_focal_point_moved_stays_through_info_and_is_saved`), Info asked for its
    uses once (`R63_info_shows_the_item_as_stored_and_details_stay_drawn_while_it_shows` now counts the calls), the
    switch's place in the Tab order (`MediaItemTests.The_keyboard_reaches_every_part_in_order_and_saves_with_Ctrl_S`).
    In `50b899d5`.
  - **ZA-1274 (Low, a11y)**: while files uploaded, the panel's and the picker's drop zone was drawn at the disabled
    opacity, which `editors/e05-d` and `media/g06-c` do not draw, and its text failed the contrast (axe
    color-contrast, found by axe on lane p6f's shots). It stays as drawn. Fixed in `69d36796`; E2E
    `MediaFolderFixesTests.ZA1274_the_upload_panel_s_drop_zone_keeps_its_contrast_while_files_upload` (seen failing first).
  - **ZA-1275 (Low, a11y)**: the picker's folder card was labelled "Open {name}", leaving its shown "Folder" out of its
    name (WCAG 2.5.3, axe label-content-name-mismatch); it is named by its text (RV-446). Fixed in `69d36796`; E2E
    `MediaAccessibilityTests.The_folder_and_the_picker_work_by_keyboard` (axe in a folder with a folder in it, seen
    failing first), bUnit `MediaTreeWithUploadVisualStateTests`.
  - **ZA-1276 (Low)** (after-P6 pairs): a media card's picture grew past 4:3 for an image of another shape, so its row
    stretched (`s07-a`, `e05-b`). Fixed in `906466e8`; E2E `MediaMockupPairsTests.ZA1276_a_card_s_picture_is_4_by_3_whatever_the_image_s_shape`.
  - **ZA-1277 (Low)** (after-P6 pairs): the folder's band and toolbar against `s07-a`, `s07-f`, `s07-h`: the order's
    menu cut at five and a half of its seven orders (Radzen's 200px popup), Create folder ▾ with Radzen's caret
    instead of `expand_more`, at 390 the band's actions running off the page with a 36px ▾, Filter by name 280px
    where 320px is drawn. Fixed in `906466e8`; E2E `MediaMockupPairsTests.ZA1277_the_folder_band_and_toolbar_are_as_s07_draws_them`.
  - **ZA-1278 (Low)** (after-P6 pairs): the media item against `g05-b`, `g05-f`, `k07-b`: Referenced by without its
    body's step above and below, the single-file drop zone's padding and icon smaller than drawn, a binned item's Info
    40px under the notice where 20px is drawn, and the footer's current crumb without `aria-current` (so not in the
    title colour the theme gives it). Fixed in `906466e8`; E2E `MediaMockupPairsTests.ZA1278_the_media_item_is_as_g05_and_k07_draw_it`.
    The same footer crumb in the content, type, role, user and Global settings pages is left to their lanes (reported).
  - **ZA-1279 (Low)** (after-P6 pairs): the panels against `g06-b`, `g06-c`, `g06-d`, `g07-b`, `e05-b`, `e05-d`,
    `e05-g`: the upload zone 210px where 160px is drawn, its notice spacing (16px, 36px in a panel, where 12px is
    drawn), a panel's error summary 16px over its card (guide §6.6: 20px), Move's chosen "The top level" without its
    accent bar, greyed files keeping their full-strength pictures, the picker's search 36px at 390 (44px), Select
    folder disabled with no reason while files upload (guide §2.1), the path's slash 4px from the names (8px), and
    the browser's own focus ring round a panel opened from an address. Fixed in `906466e8`; E2E
    `MediaMockupPairsTests.ZA1279_…` (two). Every pair and its verdict: `C:/Projects/ZauberCMS-artifacts/pairs-p6/README.md`.
- **UI programme p7f (2026-12-02, the P7 review's fixes: ZA-1210…ZA-1221; on `ui-p7f`).** Not an audit run. The
  fresh review of P7 (`review-p7/users-findings.md`, `settings-seo-findings.md`): all eleven findings checked in the
  code at `af009fbf` and found as written (ZA-1214's cause is more than the review saw, below), recorded (`73e96dd0`),
  then fixed, each with a regression test that fails without its fix; ZA-1221 is a flaky test the lanes met (the P4
  merge lane fixed the same as ZA-1207: the lead keeps one). The decisions are RV-410–RV-415 in
  `Docs/ui-ux/ROADMAP.md`, the release notes in `Docs/Roadmap.md` ("UI redesign p7f"), the behaviour in
  `Docs/AdminUI.md`, the row in `Docs/ui-ux/UI-UX-GUIDE.md` §17. Tests: release build 0 warnings; Components (bUnit) 1254: 1252 passed, 2 skipped (ZA-472); Core `ProviderQueryTests`, `PublicApiTests`, `ZauberTextResourceTests`, `SectionAccessTests` on SQLite, PostgreSQL (Docker) and SQL Server (MORPHEUS), 161 passed; the whole E2E project after the rebase on `971713d2`, 394: 358 passed, 35 skipped (the gated snapshot suite), 1 failed once (`UsersTreeTests.Role_opens_users_list_and_admin_has_no_menu`, the run's first test, its menu not shown within 20 s under the other lanes' load) and passed on three reruns with the Users and Roles classes.
  - **ZA-1210 (Medium)**: Change password asked `CanEditUserAsync` only when its panel opened, and both Deletes only
    before their confirm, then wrote with no fresh check: a user made an administrator (or given a section the editor
    lacks, or the editor's Users taken away) while it was open was changed or deleted anyway. The panel asks right
    before the reset and both delete items again once confirmed (RV-410). Tests:
    `UsersReviewFixesTests.ZA1210_a_role_delete_…`, `ZA1210_a_user_delete_…`, `ZA1210_a_password_whose_access_goes_…`
    (allowed when opened, refused at the write: nothing written). `ac738b02`.
  - **ZA-1211 (Medium)**: the users list set the role after its awaits whoever was at the address then: two roles chosen
    quickly in the tree, the first one's read ending last, showed its name, users and Edit role at the second's address
    for good. A read for an address no longer shown is dropped, and a page of users is kept only for the role shown.
    Test: `UsersReviewFixesTests.ZA1211_a_role_read_that_ends_after_another_role_was_opened_is_not_shown`. `23b293fd`.
  - **ZA-1212 (Low)**: Delete was offered on every role but Admin, so a non-administrator on a role they are not in had
    an item that always refused (dead UI, RV-350), in the Users tree and the users list's Actions. Shown only where the
    access service's rule for what is shown allows (`CanGiveRole`, RV-411). Tests:
    `UsersReviewFixesTests.ZA1212_delete_is_offered_on_a_role_the_signed_in_user_is_in_or_to_an_administrator_only`,
    `RestoreAndDeleteActionsTests.ZP280_…` (an administrator's). `ac738b02`.
  - **ZA-1213 (Low)**: a change anywhere reloaded only the users list's first page shown, dropping the rows Show more
    added (and a focused link in them). A reload reads every page shown in one query (`ListPages.PagesQuery`, RV-412).
    Tests: `UsersReviewFixesTests.ZA1213_a_change_made_anywhere_keeps_the_users_show_more_added`, `…pages_shown_are_read_…`.
    `23b293fd`.
  - **ZA-1214 (Low)**: the users' paging test passed with `MembershipService`'s `.ThenBy(p => p.Id)` removed. Two causes:
    it compared sets, and the default users query includes the roles in split-query mode, for which EF orders by the
    id after the date anyway. The users are saved in the reverse of the database's id order, the pages compared with
    that order exactly, and a site's own query (`QueryUsersParameters.Query`, nothing included) is paged too, where only
    the `ThenBy` orders the ties. Fails without it on SQLite and PostgreSQL (SQL Server's clustered key orders it
    regardless). Test: itself (`ProviderQueryTests.R7_6_…`, three providers). `718ec709`.
  - **ZA-1215 (Low)**: a users test was named for an access-service call it did not check; renamed
    `R7_7_RolesOf_is_the_user_signed_in_with_their_stored_roles_and_id`. `718ec709`.
  - **ZA-1216 (Medium)**: a stored sitemap list with two sitemaps for one website root (ZA-427's leftover) could not be
    drawn on the Sitemaps page (rows keyed by the root: "More than one sibling … has the same key value") and the repeat
    could not be deleted. Every read keeps the first for each root (`SeoSitemapList.OnePerRoot`, RV-413). Tests:
    `SitemapListTests.ZA1216_a_repeated_website_root_is_read_once_…`, `ZA1216_the_sitemaps_page_draws_…`. `87d390d0`.
  - **ZA-1217 (Medium)**: after "Show N more", an edit or a delete reloaded one page in the dictionary, the redirects and
    the list view (P3's), so the rows went and the focus went to the wrong row or to Create. A reload reads the whole
    pages shown (`ListPages.ReloadTake`, RV-412). Tests: `ListReloadTests.ZA1217_a_redirect_deleted_…` (the next row's
    "…" given to the focus), `ZA1217_a_dictionary_item_deleted_or_edited_…`,
    `ContentListViewTests.ZA1217_a_change_after_show_more_keeps_the_rows_it_added`. `fa6b389c`.
  - **ZA-1218 (Low)**: pressing the SEO checker's Stop, or the run ending while it had the focus, dropped the focus.
    Run takes it (`AdminStateButton.FocusAsync`, RV-414). Tests: `SeoCheckerTests.ZA1218_…` (three ways), E2E
    `SeoTests.Page_checker_stop_by_keyboard_gives_the_focus_to_run` (with `HeldSeoCheck`). `f7ed2d99`.
  - **ZA-1219 (Low)**: an `AdminConfirmOptions.Alert` with `Danger` or `RunAsync` had no focused button (red, or run as
    a confirm that stays open). An alert reads neither (RV-415; public API, a release note). Test:
    `ConfirmDialogTests.ZA1219_…` (three cases). `ef7d0f85`.
  - **ZA-1220 (Low)**: `Docs/AdminUI.md` still named Redirects and Sitemaps as lists not yet redrawn; they are with the
    list pattern now, and no list is left on the old shape. The docs commit.
  - **ZA-1221 (Low)**: `LanguagesTests` ran axe while the confirm was still fading in (Radzen's `rz-dialog-open-opacity`),
    so under load a different test failed each rerun on a part-transparent button's contrast; it waits for the
    dialog's animations to end, as the classes that run axe over a popup do. **Closed as a duplicate of ZA-1207** (the
    P4 merge lane's fix of the same test reached `rework-2026` first; at the merge the lead kept ZA-1207's code and
    dropped `b0ab54ec`).
- **UI programme p6b (2026-12-02, R6.3, the media item workspace: ZA-1166; on `ui-p6b`).** Not an audit run. Release
  notes in `Docs/Roadmap.md` ("UI redesign P6b"); decisions RV-380–RV-385 in `Docs/ui-ux/ROADMAP.md`.
  - **ZA-1166 (Low)**: `IMediaService.GetMediaUsageAsync` found a use inside a block as the block's own row, so
    Referenced by (R6.3) and the media bin's Delete and Empty recycle bin confirms named a block (its stored name, the
    label's fallback) and linked to it as a page. It follows the block's `RelatedContentId` to the page
    (`ContentService.ClimbToPagesAsync`) and lists the page once with its name and bin state; a block whose chain
    reaches no page is named as itself, as before. Fixed in `e56b5d78` and `11798142`; test `MediaRecycleBinTests.Usage_inside_a_block_names_the_page_that_holds_it_once`
    (SQLite, PostgreSQL, SQL Server), and E2E `MediaItemTests.Usage_in_block_names_its_page`.
- **UI programme p5d (2026-12-02, R5.6, R5.7, R5.12, R5.16: ZA-1195, ZA-1196; on `ui-p5d`).** Not an audit run. Lane
  p5a's two leftovers from R5.1 and R5.17; the decisions are RV-400–RV-404 in `Docs/ui-ux/ROADMAP.md`, the release
  notes in `Docs/Roadmap.md` ("UI redesign P5d"), the behaviour in `Docs/AdminUI.md`.
  - **ZA-1195 (Low)**: on the type page, Enter in the unlocked alias box did not save when the keys came straight after
    Unlock: the box got the focus only after its script was imported (a round trip, a fetch the first time), so the
    keys reached the lock button, and its Enter locked the box again, unsaved (Ctrl S, a page-wide key, still saved).
    The script is imported when the page is drawn, and the lock button ignores a press until the box it opened has the
    focus (`ContentTypeEditor.razor`, `_aliasFocusPending`). Test: E2E
    `TypeEditorTests.ZA1195_enter_in_the_unlocked_alias_box_saves` (Unlock by Enter with keys straight after it, then
    Enter in the box saves), which failed before the fix. `19a16744`.
  - **ZA-1196 (Medium)**: a property, tab or composition removal on the type page runs RB.5's dry run on the stored
    type without it; when the service refused that run (a stored type it can't save now, such as two properties with
    one alias left from before ZA-028), the page read no count and the confirm said "No page has a value for it yet",
    though the property had values. The confirm now says nothing could be counted and gives the service's reason
    (`structure_removalNotCounted`). Test: E2E `TypeEditorTests.ZA1196_a_removal_the_service_refuses_to_count_says_why`,
    which failed before the fix. `19a16744`.
- **UI programme P4, lane p4c (2026-12-02, R4.3, R4.4, R4.12, R4.14: ZA-1135; on `ui-p4c`).** Not an audit run. The
  decisions are RV-360–RV-365 in `Docs/ui-ux/ROADMAP.md`, the release notes in `Docs/Roadmap.md` ("UI redesign P4c"),
  the behaviour in `Docs/BlockListEditor.md` §3, §5, §10.
  - **ZA-1135 (Medium)**: after every move (Alt+↑/↓, the ⋮ menu, grab mode, a drop) the Block List read its blocks
    from the database twice and drew the old order between (lane p4b's note). The move writes the list's value and
    the page's editor draws again; its `CascadingValue` of the edit scope (not fixed: the scope is replaced on a
    reload) gave the list its parameters again, with the value its host had given before the move, which the list
    took for a new one and loaded, then the row gave the new value and it loaded again. The list now loads only a
    value it has not been given before, or a new scope, decided before any wait (so parameters given again while
    its first read runs read nothing more), and a newer read wins over an older one. Test:
    `BlockListReloadTests.ZA1135_a_move_given_back_by_the_host_reads_nothing_again` (3 reads before, 1 now). `3268b86c`.
- **UI programme p5c (2026-12-02, R5.13, R5.16, R5.18: ZA-1150, ZA-1151; on `ui-p5c`).** Not an audit run. The
  decisions are RV-370–RV-375 in `Docs/ui-ux/ROADMAP.md`, the release notes in `Docs/Roadmap.md` ("UI redesign P5c"),
  the behaviour in `Docs/AdminUI.md` "Structure: delete, move, export and import" and `Docs/Services.md`.
  - **ZA-1150 (Medium)**: `ImportContentTypeAsync` threw a `JsonException` on a file that isn't JSON
    (`JsonSerializer.Deserialize`, `ContentService.ImportExport.cs`), and JSON of another shape (`{}`) imported a
    nameless type, as the package's `Type` defaults to an empty one. `ContentTypePackage.Read` (new) returns null for
    both and for a type with neither name nor alias; the import says `content_importInvalidJson`, and the import panel
    says it as the file is chosen. Tests: `ContentTypeImportExportTests.Import_of_a_non_json_file_is_refused` (four
    cases, which threw or imported before), E2E `TypeFlowsTests.Import_with_existing_alias_is_refused`. `06ef627f`.
  - **ZA-1151 (Medium)**: a merge onto `rework-2026` (P5b's settings form rules, then P7c's Users rules) left the
    settings form's `@media (max-width: 768px)` block in `zauber-components.css` without its closing brace, so every
    rule after it, the Users pages' and the type delete refusals', applied only at 768px and below. The block is closed
    after its last rule. Test: `TypographyGuardTests.ZA1151_every_stylesheet_closes_every_block_it_opens` (every
    stylesheet in `wwwroot/css` and every `.razor.css`), which failed before the fix. `1b122b61`.
- **UI programme P4, merge lane p4m (2026-12-02, the P4 merge: ZA-1205…ZA-1207; on `ui-p4m`).** Not an audit run.
  Found while bringing lanes p4b and p4a together; release notes in `Docs/Roadmap.md` ("UI redesign P4m").
  - **ZA-1205 (Low)**: an open block's list of the blocks inside it (lane p4b's `ReadBlockIds`, `NestedIdsOf` in
    `BlockListEditorProperty.razor`) read a list only as JSON ids, so a list stored as pairs (lane p4a's settings rows,
    R4.10a) listed nothing inside the block. It reads through `BlockListValue`: both formats, the blocks only, never a
    settings row. Test: `BlockListRulesTests.Nested_rows_read_pairs_and_leave_out_settings_rows`.
  - **ZA-1206 (Low)**: the sample site's FAQ preview (`ZauberCMS.Web/ContentBlockPreviews/FAQ.razor`) counted its list
    with `GetValue<List<Guid>>`, which reads nothing from a list stored as pairs. It reads
    `BlockListValue.Parse(...).ContentIds`, as `Docs/FrontEnd.md` "Blocks" now says. The template's starter kit reads no
    block list. Verified by the release build (the sample site has no tests).
  - **ZA-1207 (Low)**: `LanguagesTests` (P7a's) ran axe as soon as Radzen's confirm opened, while it was still
    fading in, so a primary or danger button's text failed color-contrast now and then
    (`Default_has_no_delete_and_used_language_says_why`, `Delete_language_with_texts_asks_with_count`); it failed on
    the base `af009fbf` too (1 run in 5). The two checks wait for the page's timed animations to end first (not a
    spinner's, nor the workspace band's scroll-driven one). Test: `LanguagesTests`, 5 runs in a row, 15 of 15 passed.

- **UI programme P5b (2026-12-02, lane p5b: ZA-1075; on `ui-p5b`).** Not an audit run. Found by the lane's axe test
  of every property settings panel (`PropertySettingsAxeTests`, 1440 light and dark and 390) and fixed in the same
  change; the behaviour in `Docs/Editors.md`, the release notes in `Docs/Roadmap.md` ("UI redesign P5b").
  - **ZA-1075 (Low)**: at 768px and below the filter box of a list box of choices (`RadzenListBox AllowFiltering`,
    `zauber-listbox`: TinyMCE's menu bar and toolbar items, `f10-q`) was a target under 24px beside the select-all box
    (axe `target-size`, serious). It is a 44px target there, as every box at that width (guide §10). Test:
    `PropertySettingsAxeTests.Panel_has_no_axe_violations(screen: "f10-q")`, which failed before the fix. `a7c823f2`.
- **UI programme p7b (2026-12-02, R7.5, the SEO pages: ZA-1180…ZA-1183; on `ui-p7b`).** Not an audit run. Found
  while building R7.5 (the row names the first three) and fixed in the lane, each with its regression test; the
  decisions are RV-390–RV-398 in `Docs/ui-ux/ROADMAP.md`, the release notes in `Docs/Roadmap.md` ("UI redesign P7b"),
  the behaviour in `Docs/AdminUI.md` "SEO pages", the row in `Docs/ui-ux/UI-UX-GUIDE.md` §17. Tests: release build 0 warnings; Components 1198 (1196 passed, 2 skipped: ZA-472); Core on SQLite, PostgreSQL and SQL Server 2686 (2682 passed; 4 SQL Server tests failed creating their database, "Could not obtain exclusive lock on database 'model'" while other lanes ran theirs, and passed when run again, 12 of 12 on the three providers); `ZauberTextResourceTests`, `PublicApiTests`, `WordCountCheckTests` 21 passed; the whole E2E project 290 tests: 257 passed, 33 skipped (the gated snapshot screens and ZA-472), 0 failed, `SeoTests` 8 of 8 with axe 0 violations on every SEO screen and panel (1440 and 390) and the keyboard flows (delete by keyboard, the checker run by keyboard, a panel's focus returned).
  - **ZA-1180 (Medium)**: the tree's "SEO checker" panel opened with the page's address and did nothing until Run was
    pressed: `SeoChecker.RunNow` was set by the menu and never read (its `OnInitializedAsync` was commented out). The
    checker runs once it is first drawn when `RunNow` is set. Tests: bUnit `SeoCheckerTests.Panel_passes_the_page_to_checks`,
    E2E `SeoTests.SeoChecker_panel_runs_on_open`. `83f4490d`.
  - **ZA-1181 (Medium)**: every `ISeoCheck` was given `null` for its page (`Content!`): the panel and the page passed
    none, so a site's check that read the page threw (shown as a failed check). The panel passes the page as stored
    (`SeoCheckerContextMenu` reads it through `IContentService`), the SEO property's tab its page, and `ISeoCheck`
    documents that the SEO checker page gives none (RV-396). Tests: `SeoCheckerTests.Panel_passes_the_page_to_checks`,
    `The_page_checker_gives_the_checks_no_page_and_runs_only_when_asked`. `83f4490d`.
  - **ZA-1182 (Low)**: `WordCountCheck` added no item for a page of 500 words or more, so the check vanished from the
    results while every other check says it passed; it adds a success item, "Page contains {0} words."
    (`seo_wordCountGood`). Test: Core `WordCountCheckTests.Long_page_reports_success` (no item before). `f47514a1`.
  - **ZA-1183 (Low)**: the sitemap panel's Content types listed every type, element types (blocks), compositions and
    folders among them, none of which is a page with an address; it lists page types only (`NewSitemap.PageTypes`).
    Tests: bUnit `SeoListsTests.ZA1183_a_sitemap_lists_page_types_only`, E2E `SeoTests.New_sitemap_lists_page` (a
    block type and the SEO composition not offered). `679ec139`, `7e7861fd`.

- **UI programme p7c (2026-12-02, R7.6–R7.8: the Users section; on `ui-p7c`).** Not an audit run. Found while building
  the users list, the user page and the role page on the one editor surface, and fixed in the lane (L-10); the
  decisions RV-350–RV-356 in `Docs/ui-ux/ROADMAP.md`, the release notes in `Docs/Roadmap.md` ("UI redesign p7c"), the
  pages in `Docs/AdminUI.md`. Tests: release build 0 warnings; Core 2685 on SQLite, PostgreSQL and SQL Server, all
  passed (7 SQL Server cases first hit `CREATE DATABASE` lock contention on the shared server and passed on a re-run of
  their classes, 106 of 106); Components 1194 (1192 passed, 2 skipped: ZA-472); E2E, the whole project at `9e0ed42a`: 294, 261 passed, 33 skipped (the gated snapshot suite), 0 failed.
  - **ZA-1120 (Low)**: a user's role tabs were ordered by the tabs' own `SortOrder` alone (`UserEditor.razor:452` at
    `3aedef0e`), so two roles' tabs were mixed. By role name, then each role's tab order (RV-354). Tests:
    `UsersPagesTests.R7_7_a_user_s_role_tabs_are_by_role_name_then_each_role_s_tab_order`,
    `UsersTests.Member_has_no_admin_language` (Account, Billing, Profile, Preferences). `6d0f280a`.
  - **ZA-1121 (Low)**: Delete was offered in the Actions of your own user, which the service refuses: dead UI.
    `DeleteUserContextMenu.CanShowContextMenu` is false for the signed-in user. Tests:
    `RestoreAndDeleteActionsTests.ZP280_delete_is_offered_on_content_types_and_folders_on_every_role_but_admin_and_on_users`,
    `UsersTests.Own_page_has_no_delete_and_change_password_opens_your_account`. `6d0f280a`.
  - **ZA-1122 (Low)**: a page's Actions menu (`EntityActionsMenu`) was Radzen's plain item list: no title row, no
    separator between parts, the destructive item not red, unlike every other entity menu (guide §6.13, RV-23). It is
    drawn with `ActionMenu.Content` as a tree's menu (RV-353). Tests: `UsersTests.Edit_user_roles_and_password` (the red
    Delete after Change password…), `ContentActionsMenuTests.ZA747_the_Actions_button_s_keys_work_before_its_script_came`
    (the menu's box under the button). `6d0f280a`.
  - **ZA-1123 (Low)**: the role page took every role to have tabs (`Role.Tabs.Count > 0`, `RoleEditor.razor:119` at
    `3aedef0e`): every role holds the hidden system tab. `RoleEditor.OwnTabs` leaves it out, so a role with no tab of its
    own shows "Add a tab first" in Add property's place. Tests:
    `UsersPagesTests.ZA1123_a_role_s_own_tabs_leave_out_the_hidden_system_tab`,
    `RolesTests.Role_without_tabs_asks_for_a_tab_first`. `184b5480`.
- **UI programme P7a (2026-12-02, R7.1–R7.4: ZA-1105; on `ui-p7a`).** Not an audit run. Release notes in
  `Docs/Roadmap.md` ("UI redesign P7a"), the behaviour in `Docs/AdminUI.md`, the calls RV-340–RV-344 in
  `Docs/ui-ux/ROADMAP.md`, the row in `Docs/ui-ux/UI-UX-GUIDE.md` §17. Tests: release build 0 warnings; Components (bUnit) 1194: 1192 passed, 2 skipped (ZA-472); the whole Core suite on SQLite, PostgreSQL (Docker) and SQL Server (MORPHEUS), 2682 tests: 2675 passed, 7 SQL Server tests failed to create their database ("Could not obtain exclusive lock on database 'model'": the shared server busy with the other lanes), and their seven classes run again on SQL Server passed, 74 of 74; the whole E2E project at `05bbf31c`, 286 tests: 253 passed, 33 skipped (the gated snapshot screens and ZA-472), 0 failed; after `f69761d0` the Settings E2E classes (`GlobalSettingsTests`, `LanguagesTests`, `DictionaryTests`, `AuditLogTests`) 7 of 7; the gated snapshot suite (`ZAUBER_E2E_SNAPSHOTS=1`, into `C:/Projects/ZauberCMS-artifacts/after-p4p7/p7a-snapshots`) 33 screens passed, axe 0 violations on every screen in both themes at 390 and 1440 (H02–H05 included), the keyboard walk with no stop without a focus indicator; axe 0 on every state the Settings E2E tests open (panels, menus, dialogs, 390).
  - **ZA-1105 (Low)**: a `ListEditor`'s new value box (Global settings' lists, the List manager editor, the block
    list's Stylesheets) and Global settings' new API key boxes kept the value just added when they had been empty
    before it was typed: Radzen's text box draws the value it was last given, and typing in an `Immediate` box does not
    change what the page last drew, so going back to empty was no change to draw (the box emptied only when a refusal
    had drawn the typed value first). The boxes are drawn anew (`@key`, a version bumped by each add), and the new box
    takes the focus when Enter added the value. Tests: `GlobalSettingsTests.Ip_list_without_own_address_warns` (the IP
    list) and `Change_setting_saves_and_reloads` (the API keys), each failing before the fix (the box kept
    "203.0.113.7", "secret-e2e"). `DictionaryEditor`'s new pair was checked the same way and empties as it should.
    `267f8c86`.
- **UI programme p5a (2026-12-02, the content type workspace: ZA-1060…ZA-1066; on `ui-p5a`).** Not an audit run.
  ZA-1060 was found building R5.1 (the mock-ups' aliases are camel case); ZA-1061…ZA-1066 by a fresh review of the
  lane's whole diff, in code the lane added, fixed before the merge. Decisions RV-310…RV-313 in `Docs/ui-ux/ROADMAP.md`;
  release notes in `Docs/Roadmap.md` ("UI redesign p5a"); behaviour in `Docs/AdminUI.md` ("The content type workspace").
  - **ZA-1060 (Low)**: `SlugHelper` with `UseCamelCase` only ran the words together ("Social sharing" was
    `Socialsharing`), so a type's or property's alias made from its name was not camel case, where the type mock-ups and
    Umbraco's `generateAlias` are. It camel-cases now, after taking off diacritics, the words split at anything not a
    letter or digit. Test: Core `SlugHelperTests.ZA1060_Camel_case_makes_an_alias_as_Umbraco_does` (12 cases).
  - **ZA-1061 (High)**: locking the type's alias again, or confirming Change alias, ran the alias through the camel-case
    helper even when it was left as it was, so an alias made before (the name's case, `Homepage`) became `homepage` and
    the save carried it to the type's pages, where block views match it exactly. An alias left as it was is kept; a
    typed one loses spaces and characters an alias can't have, its case kept. Test: E2E
    `TypeEditorTests.ZA1061_unlocking_an_alias_and_leaving_it_keeps_it_and_a_save_cleans_a_typed_one`.
  - **ZA-1062 (Medium)**: a save while the type's alias was unlocked (Ctrl S in its box) stored it as typed, spaces and
    all: only the box's blur cleaned it. A save locks it first. Test: the same E2E test (Ctrl S from the box).
  - **ZA-1063 (Medium)**: Move to another tab, opened by the role page with its tabs only, read "Move  to another tab on
    ." and chose a tab that could be the property's own. Without the property and type names it has no lede, and without
    the property's own tab nothing is chosen until one is. Test: bUnit
    `ChangeTabTests.ZA1063_without_its_tab_said_nothing_is_chosen_and_there_is_no_lede`.
  - **ZA-1064 (Medium)**: the type page showing its stored type again (a save elsewhere, or "Show stored type") on the
    Settings view dropped Is element type's lock: the usage was read only when Settings was chosen. It is read again.
    Test: E2E `TypeEditorTests.Element_type_flip_refused_when_in_use` (a save elsewhere, still locked).
  - **ZA-1065 (Low)**: the alias lock was two buttons, one per state, so locking or unlocking lost the keyboard focus
    (WCAG 2.4.3). It is one button across both states, and a press that locks puts the focus on it. Test: the ZA-1061
    E2E test (the button focused after it locks).
  - **ZA-1066 (Low)**: Is element type's lock counted only an element type's blocks, or only a page type's pages, where
    the service refuses on any content of the type. It counts every row of the type either way. Test: by the code and
    `TypeEditorTests.Element_type_flip_refused_when_in_use`.
- **UI programme P6a (2026-12-02, the Media section: ZA-1090; on `ui-p6a`).** Not an audit run.
  - **ZA-1090 (Low)**: the upload's Select folder choice was undone by the next render of the page round it (the media
    picker's Upload tab, re-drawn as its count changed): `MultipleMediaUpload` compared the `ParentId` given with the
    folder last chosen, so the same `ParentId` given again counted as a new folder and the files went to it, not to
    the one chosen (ZA-127's check). It keeps the `ParentId` given apart from the folder the files go to, and saves
    to that id even while its folder loads. Fixed in `328a391f`; test
    `MultipleMediaUploadFolderTests.ZA1090_select_folder_s_choice_stays_when_the_page_round_it_renders_again`, which
    fails with the old comparison (run).
- **UI programme P4, lane p4b (2026-12-02, the block list's rows: ZA-1045, ZA-1046; on `ui-p4b`).** Not an audit
  run. Two bugs ROADMAP R4.1 names, found and fixed with the row redesign (`c60d1999`).
  - **ZA-1045 (Low)**: a new block's default name counted the list plus one, not the place it was added at
    (`BlockListEditorProperty.razor`, `OpenContentEditor`), so a block added before the others could be "Block three"
    at the top. It is named by its place ("Block two" between the first and the second). Test:
    `BlockListTests.Drag_block_to_new_position_and_insert_between` (an insert between two blocks names the new one
    "Block two") and `Add_edit_move_delete_block_and_save_page` ("Block three" at the end).
  - **ZA-1046 (Low)**: `LabelOf` gave "Add New Block" for a place with no block, the text an insert point's name could
    fall back to ("Add a block before Add New Block"). It gives nothing, and every insert point is before a real block
    (none after the last, RV-35). Test: `BlockListKeyboardTests.ZA318_the_places_between_blocks_are_buttons_named_by_the_block_they_come_before`
    (two blocks, two insert points, each named by its block).

- **UI programme P3x (2026-12-02, the after-P3 comparison with the mock-ups: ZA-1005…ZA-1018; on `ui-p3x`).** Not an
  audit run. The comparison of every P3 screen with its approved mock-up (`C:/Projects/ZauberCMS-artifacts/pairs-p3`,
  defects a1–a14 and notes N1–N5) found them; they were recorded open in `report.md` (`b257041a`), then fixed, each in
  its own commit with its test. Its notes were decided the Umbraco way (RV-280–RV-284), and two fixes made a call
  (RV-285, RV-286), in `Docs/ui-ux/ROADMAP.md`; the release notes in `Docs/Roadmap.md` ("UI redesign P3x"); the
  behaviour in `Docs/Editors.md` and `Docs/AdminUI.md`; the row in `Docs/ui-ux/UI-UX-GUIDE.md` §17. Every E2E test
  below is in `MockupPairsTests` and was run against the code before its fix (the fixed files swapped for their
  committed copies, ZA-1005…ZA-1018 and RV-283, RV-284 together; RV-281 with the picker's icon mode taken out) and
  failed, 18 of 18. The fixed pairs are in `pairs-p3/fixed/`. Tests: release build 0 warnings; Components 1188 (1186 passed, 2 skipped: ZA-472); Core `ZauberTextResourceTests` (the toast guard with them) and `PublicApiTests` 17 passed; the whole E2E project at `97592acd` 282 tests: 249 passed, 33 skipped (the gated snapshot screens and ZA-472), 0 failed; the gated snapshot suite (`ZAUBER_E2E_SNAPSHOTS=1`) 33 screens passed, axe 0 violations (132 runs) and the keyboard walk clean; the re-shot P3 states axe 0 violations (64 runs, E08 TinyMCE and the code editor included); `contrast.py --check` 116 pairs, 0 failures; `build_tokens.py --check` ok.
  - **ZA-1005 (Low)**: a destructive item of every `ActionMenu` menu drew its icon in text-secondary: Radzen 13.4's
    context menu rule (0,6,0) outranked `.zauber-menu-item--danger … .rzi` (0,3,0). The item sets Radzen's menu item
    colour variables (`--rz-menu-item-icon-color` and the hover ones) to `color-danger-text`, so Radzen's own rule
    draws it red at rest and under the pointer. Test: `ZA1005_a_destructive_menu_item_s_icon_is_in_the_danger_colour`
    (light and dark). `b62b6fb6`.
  - **ZA-1006 (Low)**: at 768px and below a property's text box and drop-down were 36px and its text area 96px; the
    44px rule was the current-user card's only. The EditorRow block at 768px and below gives `.zauber-prop-editor`'s
    text box and drop-down `size-touch-target` and its text area 128px (a value to read keeps its height), as
    `zauber-surface.css` draws them; the card's own rule goes. Test:
    `ZA1006_at_390_a_property_s_fields_are_44px_and_its_text_area_128px` (36px before). `f95ff4f1`; the review's
    follow-up centres a drop-down's text in the taller box (Radzen lays it out as a column from the top; 4px high
    before), `94b96d8d`.
  - **ZA-1007 (Low)**: at 768px and below the workspace header's first line was 44px, everything under it 4px high:
    Back takes its `space-1` top margin. Test: `ZA1007_at_390_Back_sits_4px_down` (8px before). `7bc01438`.
  - **ZA-1008 (Low)**: every closed RadzenDropDown drew Radzen's `arrow_drop_down` triangle in the value's colour.
    `.rz-dropdown-trigger` (and `.rz-multiselect-trigger`) draws `expand_more` in `color-text-secondary`, its end
    `space-3` in from the border, the chips' too; the rich text toolbar's in the tool's colour, `space-2` in (`e07-a`).
    Test: `ZA1008_a_closed_drop_down_s_arrow_is_the_grey_chevron_13px_from_its_end`. `23756fc5`.
  - **ZA-1009 (Low)**: the Save and publish menu's icon sat 8px before its text and the menu was 240px: the item's gap
    is `space-4`, and the menu's minimum is its items' width (`box-sizing: content-box`), 248px with its padding. Test:
    `ZA1009_the_publish_menu_s_icons_sit_16px_before_their_text` (240px before). `a9503b32`.
  - **ZA-1010 (Low)**: inline notices padded 12px (the small one 8px) where the mock-ups draw 14px (10px), the bin
    notice's title had no 2px under it, and `TailwindAlert`'s icons were filled Heroicons paths. `.zauber-alert` and
    the validation summary pad `space-3` and half a `space-1`, the compact notice 10px with a 10px gap, the bin
    notice's title has 2px under it, and `TailwindAlert` draws the tone's Material Symbols glyph (`error`,
    `check_circle`, `warning`, `info`; a release note). Tests: bUnit
    `AdminTypographyComponentsTests.ZA1010_a_notice_s_icon_is_the_outlined_glyph_of_its_tone`; E2E
    `ZA1010_a_notice_is_padded_as_drawn` (12px before). `dceac822`.
  - **ZA-1011 (Low)**: Sort children's "Sort by" bar was 57px: `.zauber-flow-head` pads as `.zauber-box-head`, so 61px,
    and Culture and hostnames' Domains head 52px, as `c10-c` and `c12-a` draw them. Test:
    `ZA1011_the_sort_by_bar_is_61px` (57px before). `d4819cdc`.
  - **ZA-1012 (Low)**: Publish with descendants' title sat at the top of its 36px lead, 5px above its centre, and the
    summary's banner 4px low. The run dialog's title is 5px down (c19-a; at 390 the body moves with the two-line title,
    c19-e) and the banner has no top margin (c19-c, c19-f). Test:
    `ZA1012_the_publish_dialog_s_title_is_centred_on_its_lead_and_the_summary_sits_at_the_top` (at 390 and 1440).
    `3e5c573b`.
  - **ZA-1013 (Medium)**: Monaco's `vs` drew an HTML attribute's name #FF0000 on #FFFFFE, 4.0:1 (axe `color-contrast`),
    and `vs-dark` its HTML delimiters 4.22:1 on #1E1E1E. The editor's script defines `zauber-vs` and `zauber-vs-dark`,
    Monaco's themes with the tokens they drew under 4.5:1 in a design token's colour read from the page, and switches
    every Monaco when the admin's mode changes; `contrast.py` measures them on Monaco's backgrounds (116 pairs, 0
    failures; RV-286). Tests: bUnit `CodeEditorVisualStateTests.ZA1013_monaco_is_made_in_our_theme_once_the_script_has_defined_it`;
    E2E `ZA1013_the_code_editor_s_text_is_at_least_4_5_to_1` (light 4.00:1 and dark 4.22:1 before). `6471c96d`;
    the review's follow-up takes our theme only once the script follows the switch, `97592acd`.
  - **ZA-1014 (Low)**: at 390 the numeric stepper's buttons were the up then the down chevron, 42px high. At 768px and
    below the decrease comes first with `remove`, then the increase with `add`, and the box is 46px so its buttons are
    44×44 inside its border (`e01-b`; RV-285). Test: `ZA1014_at_390_the_stepper_is_minus_then_plus_44px_each`.
    `f1161fd6`.
  - **ZA-1015 (Low)**: the navigation item panel's Sort order was a bare RadzenNumeric, 228px wide: it takes
    `zauber-num`, 120px (`e09-b`), the stepper's 200px and 44px buttons at 390. Test:
    `ZA1015_the_navigation_item_s_sort_order_is_the_stepper`. `37e7070b`.
  - **ZA-1016 (Low)**: the picker panels' cards had no edge (Radzen 13.4 draws `--rz-card-border` on an outlined card
    only; the kind of ZA-870): `.rz-card.zauber-picker-box` draws it. Test:
    `ZA1016_the_picker_panels_boxes_have_their_edge`. `4eb97e4e`.
  - **ZA-1017 (Low)**: the content picker's search box showed Chromium's own clear button (#3D68AE, the same in dark):
    `.rz-textbox[type="search"]` draws none (Escape still clears it). Test:
    `ZA1017_the_search_box_draws_no_clear_button_of_the_browser_s` (74 pixels off the box's background before).
    `a74af309`.
  - **ZA-1018 (Low)**: the media picker drew a 2px line under its tabs, the band's and the tab strip's: the strip draws
    none there. Test: `ZA1018_the_media_picker_has_one_line_under_its_tabs`. `f82e5c68`.
  - **The notes** (RV-280–RV-284): N1, the footer breadcrumb's empty last crumb, kept as Umbraco draws it (RV-280); N2,
    the media picker's tree shows icons (`MediaTree.Thumbnails`, RV-281, `81f8bc77`; test
    `RV281_the_media_picker_s_tree_shows_icons_not_thumbnails`); N3, the side panel's head tile neutral everywhere,
    unchanged (RV-282); N4, a pressed tool of the ZauberCMS editor outlined (RV-283, `032e780e`; test
    `RV283_a_pressed_tool_of_the_ZauberCMS_editor_is_outlined_not_filled`); N5, TinyMCE's fallback text area named by
    its property, no could-not-load state (RV-284, `e03909a7`, its id one per editor made in `97592acd`; test
    `RV284_the_TinyMCE_fallback_text_area_is_named_by_its_property`).
- **UI programme P3w (2026-12-02, P3's docs pass: ZA-987, ZA-988; on `ui-p3w`).** Not an audit run. Found by the
  fresh review of P3 at `a78a6384`, recorded in `report.md` (`2c924c21`) and fixed here: docs, two code summaries and
  a test comment, no behaviour. The release notes in `Docs/Roadmap.md` ("UI redesign P3w"), `Docs/AdminUI.md`,
  `Docs/Services.md`, the UI guide's §6.7 rule and its §17 row. Tests: release build 0 warnings; Core
  `ZauberTextResourceTests` and `PublicApiTests` 17 passed; Components `ToastHelperTests` 21 passed.
  - **ZA-987 (Low)**: AdminUI.md said the content page still used `NotificationServiceExtensions` "until its
    rebuild"; it calls `AdminToast` (`ToastNotSaved`, `ToastMessages`, the four kinds) since R3.8, and the only call
    left into the older helpers is `ShowSaveRefused`, from the two-argument `ValidateService<T>.CanSave(item,
    validation)`. That call is the user page's roles save (`UserEditor.UpdateRoles`), which toasts on purpose: the
    roles just chosen are dropped with a refusal and nothing else says so. It is named as the one exception to "no
    toast for a refusal the form shows" in AdminUI.md "Validation next to the field", Services.md "Validation", the
    UI guide's §6.7 rule and P3c's release note, which still said the content page kept the toast. Services.md
    "Audit": `ContentPublishingService.UnpublishContentAsync` stages its row with `StageAudit`, and
    `ContentVersioningService.PublishVersionAsync` (the restore, also through `SaveContentParameters.DraftAuditDescription`)
    stages its row inline, naming `PublishContentVersionParameters.PublishedByUserId` and writing "Unknown …" with
    none, so "with nobody signed in no audit row is written" names it as the exception (the restore's part is older
    than P3). `ValidateService`'s summaries and a `ToastHelperTests` comment no longer say the content page uses the
    toasting overload. Verified: each claim against `git grep` of the callers at `aef188f3`; the release build.
    `350dcb7f`.
  - **ZA-988 (Low)**: P3's release notes left out `ContentListView`'s break (`IAsyncDisposable` in place of
    `IDisposable`, its `Dispose()` gone), the new parameters `AdminFooterActions.SaveText`/`SaveBusyText`,
    `MediaPickerItemCrops.PropertyName` and `MultipleMediaUpload.AdditionalAttributes`, and 87 of the 230 text keys
    P3 added. The new section "UI redesign P3w" has the break, those parameters and the others the check found
    (`EditContent.ContentTypeId`, the editors' cascading `Host`, `AdminFooterActions` now `IAsyncDisposable`,
    `ContentEditor`'s two `[JSInvokable]` methods), and every key P3 added, by English `.resx` file; P3h's section
    moved out of "Open questions for the owner". Verified: the keys with git, every `<data name>` of the English
    files of Components and Core at `098d5b05` against `aef188f3` (230 added; 80 removed, each already named in a
    note); `PublicTypes.txt` at both commits (42 types added, each named in a note, none removed); the added and
    removed `public` lines and `@implements` of the existing public types in the diff, read one by one. `a79e968e`.
  - The duplicates: P3's parallel lanes fixed two defects more than once, and each pair became one CSS rule whose
    comment names both; a note under ZA-900 and ZA-890 (the empty summary's step), and under ZA-840, ZA-870 and
    ZA-891 (the card's 1px edge), below. ZA-841 and ZA-871 stay closed as duplicates of ZA-822.
  - `Docs/ui-ux/ROADMAP.md`: every P3 row, R3.1–R3.22, is Done, but R3.14 and R3.15, struck (not in this programme).
- **UI programme P3v (2026-12-02, the P3 review's editor fixes: ZA-985, ZA-986, ZA-989, ZA-990, ZA-992, ZA-993; on
  `ui-p3v`).** Not an audit run. Found by the fresh review of P3 at `a78a6384`, recorded in `report.md` (`d76fd9c4`)
  and fixed here. The decisions (RV-275, RV-276) in `Docs/ui-ux/ROADMAP.md`, the release notes in `Docs/Roadmap.md`
  ("UI redesign P3v"), `Docs/Editors.md` (the pickers, the navigation item panel), `Docs/AdminUI.md` "Localisation" (a
  count of a total), the row in `Docs/ui-ux/UI-UX-GUIDE.md` §17. Tests at `908c7f41`: release build 0 warnings;
  Components 1151 (1149 passed, 2 skipped: ZA-472); Core `ZauberTextResourceTests` and `PublicApiTests` 16 passed;
  the full E2E suite 261 (228 passed, 33 skipped: the gated snapshot screens and the ZA-472 test), 0 failed.
  - **ZA-990 (Medium)**: in a content picker of one, `ContentPickerPanel.Toggle` set the choice but not the tree's
    value, so after a page chosen from the search the tree came back on the old pick, which a click couldn't choose
    again (a click on the selected node is no change, `BaseTree`), while Choose stored the search's. Every choice sets
    the tree's value (`ShowChoiceInTree`). Test: E2E
    `ContentPickerTests.ZA990_a_picker_of_one_s_tree_follows_a_choice_from_the_search`, failing before the fix (the
    tree kept the old pick selected). `d1330775`.
  - **ZA-992 (Low)**: a read-only navigation item drew "Open in new window" as a switch that couldn't be changed; it is
    "On" or "Off" in a `zauber-ro` box labelled by its row and described by its help, as `SwitchProperty`'s read-only
    state (guide §6.2, RV-199). Test: bUnit `EditorReviewFixesTests.ZA992_*` (3), failing before (the switch was drawn).
    `77c46704`.
  - **ZA-993 (Low)**: a folder clicked in the media panel (to open it, or to choose the Upload tab's folder, ZA-854)
    was picked by a Media Picker of any type, and refused with "type not allowed" by an images-only one. It is skipped
    unless Allowed media types ticks Folder, as the Image Cropper skips it (RV-276). Test: bUnit
    `EditorReviewFixesTests.ZA993_*` (3), the two refusals failing before (a pick, a toast). `5658278a`.
  - **ZA-986 (Low)**: `content_publishDescendantsProgressValue`, `editors_characterCountLabel` and `editors_ratingValue`
    ("{0} of {1} pages", "characters", "stars") were read with the indexer, so "1 of 1 pages". Each is `_one`/`_other`
    forms read with `L.Plural`, the total the count (`{0}`) and the other number `{1}` (RV-275; the bare keys removed,
    a release note). The localisation guard (`ZauberTextResourceTests`) refuses an English key, not a plural form, that
    writes "{0} of {1} <noun>s"; a placeholder before any word in s can't be told from a verb ("{0} was"), so only this
    shape is refused (the English files' other counted sentences were read: a size in px, a constant maximum, a length
    always above one). Tests: bUnit `EditorReviewFixesTests.ZA986_*` (4: "0 of 1 character", "1 of 1 character", "1 of
    1 star", "1 of 1 page" and "4 of 13 pages") and the guard, failing on the three keys, each failing before.
    `6ce107ad`.
  - **ZA-985 (Medium)**: the list view's `.zauber-avatar.is-small` rule and its dark copy, unscoped and after the
    history's tones, gave every history avatar the accent's tint. It is scoped to `.zauber-list-who >`. Fixing it showed
    that in dark the positive and warning tones were under the plain dark avatar's more specific rule (only the
    accent had a dark rule); they get dark selectors too, as the mock-up's `c2` and `c3` (`04-workspace-info`). Test:
    E2E `InfoViewTests.ZA985_history_avatars_keep_their_tones_in_both_themes` (the real history avatar given each tone,
    measured against the tokens; the list's avatar the accent's), failing before in light (every tone the accent's),
    then in dark (positive and warning neutral). `ed27b511`.
  - **ZA-989 (Low)**: E11's "Enter adds the value and does not save the page" counted the toasts as the new row was
    drawn, before a save it started could show one; it now counts the page's versions after the reload (every save
    writes one, RV-248: one, the footer's Save), `EditorTestPage.VersionCountAsync`. ZA902's "one toast" slept 600 ms
    and counted the toasts once, the success among them (which closes after 6 s); it now expects no toast but the
    success once the ▾ is drawn open, a round trip after the reload's render. Checked against mutations, not kept: the
    content page's form saving on submit with Enter submitting it 400 ms later (the version count failed, 3 against
    2, where the old toast count passed), and the own reload's "changed elsewhere" warning with the test's first toast
    checks taken out (the new check failed alone). `908c7f41`.
- **UI programme P3t (2026-12-02, ZA-960–ZA-963, the P3 review's fixes; on `ui-p3t`).** Not an audit run. The
  decisions (RV-265–RV-267) in `Docs/ui-ux/ROADMAP.md`, the release note in `Docs/Roadmap.md` ("UI redesign P3t"),
  the rules in `Docs/FrontEnd.md` "Request flow" and "Preview of a saved draft", `Docs/Services.md` (the front-end hot
  path, "Unpublishing", versions, the type alias change, the sitemap job) and `Docs/AdminUI.md`, the row in
  `Docs/ui-ux/UI-UX-GUIDE.md` §17. Tests: release build 0 warnings; the full Core suite at `10861948` on SQLite, PostgreSQL (Docker) and SQL Server (local),
  2659 passed, 0 skipped, 0 failed (PostgreSQL 524, SQL Server 524, SQLite and the provider-free rest 1611), and
  `LivePathTests` again after `541426f6`, 27 passed; Components 1139 passed, 2 skipped (ZA-472); E2E `PreviewTests`,
  `SmokeTests`, `PublishTests`, `ContentWorkspaceTests`, `TreeActionsTests`, `ContentActionsMenuTests` and
  `InfoViewTests` 67 passed; `tests/template-smoke.ps1` passed.
  - **ZA-960 (Medium)**: `UnpublishContentAsync` takes one row off, and the live lookup checked only the page's own
    `Published && !Deleted`, so every published page under an unpublished one stayed live, in the sitemap and in the
    content picker helpers. A page is now served only when every page above it is published and not in the recycle
    bin, as Umbraco's published cache (`DocumentCacheService.GetContentCacheNodeFromRepo`,
    `PublishStatusService.HasPublishedAncestorPath`; RV-265): `GetContentFromRequestAsync` takes the pages that may be
    live at the address and serves the first whose path is live (`FirstOnLivePathAsync`, one query over the
    ancestors' ids, `ContentPublishRules.FindNotLiveAsync`), cached with the entry under the Content prefix that every
    content save clears; an internal redirect's target and a content finder's page by the same rule; the sitemap
    leaves such pages out (one query for the run) and `GetContentItems` / `GetContent` (a user's too) drop them. The
    pages keep their own state, so publishing the page again brings them back; the preview is unchanged. Not changed:
    `QueryContentAsync`, `GetContentAsync`, `NavigationItems`, `ToSiteUrl` (RV-265 says why). Tests: `LivePathTests`
    (9 a provider: a child, a grandchild, back once republished, a cached entry cleared by the parent's unpublish, a
    parent in the bin, an internal redirect, a content finder, two pages with one URL, the preview unchanged, the
    picker helpers) and `SitemapFilesTests.ZA960_*` (1 a provider), all failing before the fix on SQLite. `08ae39b3`.
  - **ZA-961 (Low)**: a restore of an unpublished page that made a block again recorded the version's author as its
    `CreatedById`; it is the user who restores now (the scope's `ICurrentUserAccessor`, as the published page's
    restore saves it). Its `LastUpdatedById` stays the version's author: its values are the version's. Test:
    `ContentCreatedByTests.ZA961_*` (published and not, each provider), the unpublished case failing before the fix.
    `a43d2d41`.
  - **ZA-962 (Low)**: a type alias change loaded every version naming the type whole (its property snapshots) and
    tracked, in one list, inside the type save's transaction. It now reads the ids, then a batch of 200 at a time as
    the id, page, number and the one snapshot column a pass rewrites, and writes that column alone (an attached row
    with only it modified, through `SaveChangesAndLog`, so the save hooks still see each version; RV-266). Test:
    `TypeAliasRenameTests.ZA962_*` (each provider: 206 versions, every one takes the new aliases and keeps its other
    columns, the hooks see rows with no property snapshots read; that last part failing before the fix), and RB.8's
    tests green. `7f9c8f87`.
  - **ZA-963 (Low)**: the preview ran the page's member check (`EntryPage.MayView`), so an Editor not in a page's
    member role saw "access denied" in the frame; with `PreviewContentId` set it is not asked (the route already lets
    only Content's users in; RV-267, a difference from Umbraco, kept). Test:
    `RestrictedPageViewTests.ZA963_*` (an Editor sees the protected page's preview and is still sent to access denied
    on the live page), failing before the fix. `10861948`.
  - Not a finding: while the work was under way, a `git stash` in this worktree and one in `ui-p3u`'s at the same
    moment swapped their entries (`refs/stash` is shared by every worktree). Restored from the stash commit and checked
    against the lead's saved patch; no `git stash` from then on.

- **UI programme P3s (2026-12-02, ZA-868, ZA-940, ZA-941, ZA-942, ZA-781; on `ui-p3s`).** Not an audit run. The
  decisions (RV-255–RV-259) in `Docs/ui-ux/ROADMAP.md`, the release notes in `Docs/Roadmap.md` ("UI redesign P3s"),
  the rules in `Docs/Editors.md` ("Value required", navigation, List and Dictionary), `Docs/FrontEnd.md`
  (`NavigationItems`) and `Docs/AdminUI.md`, the guide's §6.14 full-width row and its §17 row. Tests: release build 0
  warnings; Components 1152 (1150 passed, 2 skipped: ZA-472); Core on SQLite, the content classes
  (`ZauberCMS.Core.Tests.Content.*`, the provider variants left out: no query changed) 340 passed and
  `ZauberTextResourceTests`, `PublicApiTests`, `PropertyPatternTests`, `FieldValidationTests` and `PluralTests` 130
  passed; the whole E2E project at `bf59fb72`, 259 tests: 226 passed, 33 skipped (the gated snapshot screens and
  ZA-472), 0 failed.
  - **ZA-940 (Low)**: a navigation row that opened its item stayed `aria-selected="true"` with Radzen's selected class
    after its panel closed, when the panel's result came back at once: the editor cleared the tree's value, but
    Radzen's node keeps its own selected state until its `Selected` changes. The row is drawn chosen once more, then
    with none, so Radzen unselects the node however soon the panel closed (RV-258; Umbraco's link items are not
    selectable). Tests: bUnit `NavigationVisualStateTests.ZA940_*` (4: a click and Enter, a panel that closes at once
    and one that closes later, twice each), the click closing at once failing before the fix; the E2E
    `PropertyEditorsE08E14Tests.Navigation_saves_and_reloads` checks no row is selected after each close. `c7c00a8b`.
  - **ZA-941 (Medium)**: a page chosen in the navigation editor was stored, and shown, as its stored URL (`home`), not
    its link (`/home`), and only the top level was re-synced from its page; a site writing `item.Url` into an `href`
    got a relative link. `ContentUrl.NavigationItemUrl(item, page)` (new, public) is the one rule: a linked page's
    link, with the page not found its stored URL as a link on this site, a typed address as typed. The item panel's
    Choose content stores it, the editor re-syncs every level as it opens and `NavigationItems()` returns it, so a
    value stored before without the slash reads as `/home` and is stored with it when the editor next sends its value
    (RV-255, Umbraco's multi URL picker links a page by its key; release note). Tests: Core `NavigationItemUrlTests`
    (11: old and new stored values, a page gone, typed addresses, `NavigationItems()` at every level, which failed
    before), bUnit `NavigationVisualStateTests.ZA941_*` (the pick, the re-sync of old values at every level and the
    value sent next; both failed before), E2E `Navigation_saves_and_reloads` reads Home's stored URL `/home` (it read
    `home` before). `8164bbda`.
  - **ZA-868 (Medium)**: a required List, Dictionary or component picker passed the page's check while empty: each
    stores `[]` or `{}` once its last entry goes, and the required check read that as a value; the component picker's
    Clear stored `"null"`. `PropertyPatterns.IsMissing` counts an empty JSON list or object (white space ignored) as
    no value for every editor, as Umbraco's `RequiredValidator` does with `DetectIsEmptyJson` (RV-257); the editors
    keep storing `[]`/`{}` (a site reading a list keeps an empty one); the picker's Clear stores `[]`. Tests: Core
    `PropertyPatternTests.ZA868_*` (the values, and a page with the three editors empty refused under each, passing
    with an entry each), bUnit `ListManagerVisualStateTests`, `DictionaryManagerVisualStateTests` and
    `CustomComponentPickerVisualStateTests` `.ZA868_*` (the last entry removed by Remove, a chip's remove and Clear is
    missing to the check), each failing before the fix. `da853d7b`.
  - **ZA-942 (Low)**: decided, not changed: a full-width SEO row shows the property's label above SEO's own tabs, as
    the guide's §6.14 rule says and `editors/e13-a` does not draw. Umbraco 17's property layout always draws the
    label, above the editor with label on top, and no property editor can hide it (its editor manifest has no such
    option; v13's `HideLabel` is gone), so the label stays and no `HideLabel` member is added to `IContentProperty`
    (RV-256; the guide's row says where the build differs from `e13-a`). Test: E2E
    `PropertyEditorsE08E14Tests.Seo_saves_and_reloads` pins the row (the label first, "SEO", then the editor with its
    tabs across the card). `5c8f57c0`.
  - **ZA-781 (Low)**: toasts whose words broke the toast rule (guide §6.7): a title that said nothing of what
    (`general_success`/`general_error` as a call's own title, "Saved", "Deleted", "Hmmmm"), a service's or Identity's
    message as the title, a title of two sentences or a question, texts of two sentences, and "{0} Saved". One copy
    pass (RV-259): each title says what happened to what, the item's name quoted where the call has it ("'Shop' not
    sorted", "'boss' not deleted", "'{0}' saved"), else the thing ("Global settings saved", "Recycle bin emptied",
    "Password not updated"); a refusal or a service's message is the text under it (several one a line, as "Not
    saved"); every text one sentence; an empty media folder's Sort is Info, "Nothing to sort in '{0}'". 37 new keys,
    25 removed once unused, the quote and case fixes in place (release note). The guard
    `ZauberTextResourceTests.ZA781_a_toast_says_what_happened_to_what_in_a_title_of_one_line_and_at_most_one_sentence`
    reads every `Toast*` call's keys from Components' source and holds their English to the rule, with a short
    allow-list of approved texts, each with its reason; with the 37 changed files put back as they were it failed on
    every case the finding lists, and it fails on an excuse nothing needs any more. Tests: the guard; Core
    `EmptyRecycleBinMenuTests.ZA781_emptying_the_content_bin_says_recycle_bin_emptied_and_how_many`; bUnit
    `EditorPanelFixesTests.ZA781_a_page_the_sort_could_not_save_is_named_in_the_toast_with_the_reason`; E2E
    `WorkspaceKeysTests` reads "'…' saved" for a user, role and content type and "Global settings saved";
    `EditorAndMediaFixesTests` and `RestoreAndDeleteActionsTests` updated for the new words. `487a9078`, `14ff26c0`.
- **UI programme P3u (2026-12-02, the P3 review's ZA-964…ZA-974 and ZA-991; on `ui-p3u`).** Not an audit run. The
  findings were recorded open in `report.md` (`b39680dd`), then fixed. The decisions (RV-270–RV-272) in
  `Docs/ui-ux/ROADMAP.md`, the release notes in `Docs/Roadmap.md` ("UI redesign P3u"), the behaviour in
  `Docs/AdminUI.md`, the row in `Docs/ui-ux/UI-UX-GUIDE.md` §17. Each regression test below was run against the code
  before its fix (the fixed files swapped for their committed copies) and failed, unless it says otherwise. Tests:
  release build 0 warnings; Components 1161 (1159 passed, 2 skipped: ZA-472); Core `ZauberTextResourceTests` and `PublicApiTests` 16 passed; the
  whole E2E project 261 tests at `2369d432`: 228 passed, 33 skipped (the gated snapshot screens and ZA-472), 0 failed; after the review fix (`4f0e0670`) the content workspace, footer, preview, flows, bin and restore classes again, 42 passed.
  - **ZA-964 (Medium)**: `AdminLoadRegion` drew its hidden skeleton in place of content already shown for the first
    300 ms of every load that yields (SQL Server, PostgreSQL), so a list's sort header, its pager, the bin's pager and
    the rows went, and the focus fell to the page. A reload (the region drew its content when the load started) keeps
    the content drawn while it waits; when the bars come after 300 ms and the focus is in the content, the region takes
    it first (`AdminLoadRegion.razor.js`, `holdFocus`); a first load is unchanged (RV-270). New optional `Id`. Tests:
    bUnit `StatesKitTests.ZA964_a_reload_keeps_the_content_while_it_waits_then_the_region_takes_the_focus` (a host
    whose sort's load yields until released), `RecycleBinListTests.ZA964_the_bin_s_pager_stays_through_a_page_turn_that_yields`,
    `ContentListViewTests.ZA964_a_sort_whose_load_yields_keeps_the_rows_and_the_header`. `c3569d01` (the bin's and the
    list view's tests in `07d9ad1e`, `ecaf95af`).
  - **ZA-965 (Medium)**: the list view's Move to recycle bin ran from the menu's callback, `_ = InvokeAsync(…)`, never
    observed: a service that threw was neither logged with the page nor said. It catches, logs and shows "Action
    failed", as `ContentInfoRowMenu.RunAsync` does (ZA-081). Test: bUnit
    `ContentListViewTests.ZA965_a_move_to_the_recycle_bin_that_throws_is_logged_and_said` (the menu, our confirm,
    a service that throws). `ecaf95af`.
  - **ZA-966 (Low)**: Empty recycle bin, confirmed, ran with no busy state: a second press asked again and deleted the
    same items again; when the bin was empty the button went and the focus with it. The header button is an
    `AdminStateButton` (new `BusyOnClick="false"`: no busy face while the confirm asks), busy "Emptying…"
    (`contextMenus_emptyingRecycleBin`) from the confirm's yes (`RecycleBinEmpty`'s new `emptying` callback) until the
    deletes end, a press meanwhile ignored; the bin's region takes the lost focus (`RemovalFocus.KeepAsync`). The
    confirm stays `p08-n` (RV-271). Test: bUnit
    `RecycleBinListTests.ZA966_Empty_recycle_bin_is_busy_once_confirmed_ignores_a_second_press_and_gives_the_focus_to_the_region`.
    `07d9ad1e`.
  - **ZA-967 (Low)**: Save and preview in the list view's Edit panel said and showed Ctrl Shift P, which does nothing
    under a panel. `aria-keyshortcuts` and the tooltip's keys are the page's only (`IsPage`, as Save's). Test: E2E
    `ContentFlowsTests.ZA967_Save_and_preview_in_the_list_view_s_Edit_panel_has_no_keys`. `4c322a5c`.
  - **ZA-968 (Low)**: Ctrl Shift P in a property's field lost the focus when the save drew the fields again. It calls
    the footer script's `keepFocus` (now exported, imported by `ContentEditor.razor.js`), as Ctrl S does (ZA-821).
    Test: E2E `PreviewTests.ZA968_Ctrl_Shift_P_keeps_the_focus_in_the_field_it_was_pressed_in`. `4c322a5c`.
  - **ZA-969 (Low)**: a toast replaced by the same toast while the focus was on it went with no `focusout`, so the
    hold stuck and success and info toasts stopped closing while any toast stayed. The host knows which toast the focus
    is in; one taken away elsewhere with it lets go. Tests: bUnit
    `ToastHelperTests.ZA969_a_focused_toast_taken_away_by_the_same_toast_again_lets_go_of_the_hold` (a warning stays,
    so the stack never empties, which let go before) and `ZA969_a_toast_taken_away_elsewhere_without_the_focus_keeps_the_hold`
    (passed before, kept as the other side). `82670238`.
  - **ZA-970 (Low)**: the running confirm's polite progress sat inside an `aria-busy="true"` body; only the progress bar
    is busy now. Test: bUnit `ConfirmDialogTests.ZA970_while_it_runs_only_the_progress_bar_is_busy_not_the_status_round_it`.
    `93dab7c8`.
  - **ZA-971 (Low)**: a content page or block whose load threw went to the page's error boundary. The load is caught and
    logged, nothing half loaded is kept, and the region shows "Content could not be loaded" with Retry (the band keeps
    Back, no footer; a block's panel the same), waiting for Retry even when a change elsewhere reads the page (RV-272).
    Test: bUnit `ContentEditorFailureTests.ZA971_a_page_whose_load_throws_shows_the_inline_error_and_Retry_loads_it`.
    `25be9993`, with the review's `4f0e0670`.
  - **ZA-972 (Low)**: the confirm's and the form summary's module disposes missed `TaskCanceledException` and
    `ObjectDisposedException`; caught now, and in the confirm's and the load region's focus calls too (those were safe
    already: Blazor ignores a canceled lifecycle task, and `ObjectDisposedException` is an `InvalidOperationException`,
    which they caught). Test: bUnit `TeardownJsTests` (6: the confirm's and the summary's failed before; the region's
    passed before, kept as a guard). `93baa1a1`.
  - **ZA-973 (Low)**: the version history handled `OnContentSaved` and `OnContentChanged`, both raised by every save,
    so it ran its queries twice. `OnContentChanged` only. Test: bUnit `ContentVersionsTests.ZA973_a_save_loads_the_history_once`.
    `216d8b9f`.
  - **ZA-974 (Low)**: `DiscardChangesFirstAsync` marked unsaved edits as saved before Clear changes or a version
    restore ran, so a refused one left them on screen unflagged for the next Save to write. It only asks now; the edits
    go once the action has worked (`DropDiscardedChangesAsync`, called after Clear changes succeeds and through the new
    `ContentVersions.RestoredAsync` / `ContentInfoView.RestoredAsync` before the editors reload). Tests: bUnit
    `ContentEditorFailureTests.ZA974_a_refused_Clear_changes_keeps_the_edits_marked_unsaved` and
    `ZA974_a_refused_version_restore_keeps_the_edits_marked_unsaved`. `2369d432`.
  - **ZA-991 (Low, from the lead's second reviewer)**: a bin row opened while a quiet reload ran closed by itself when
    its children came after the reload had passed it (the reload's `IntersectWith` dropped it). The reload keeps a row
    opened meanwhile with what its own load read (`KeepOpenedMeanwhile`), and the toggle no longer drops a load that a
    reload overtook. Test: bUnit `RecycleBinListTests.ZA991_a_row_opened_while_the_bin_reloads_stays_open`. `07d9ad1e`.
- **UI programme P3r (2026-12-02, ZA-921; on `ui-p3r`).** Not an audit run. The decision (RV-250) in
  `Docs/ui-ux/ROADMAP.md`, the release note in `Docs/Roadmap.md` ("UI redesign P3r"), the rule in `Docs/Services.md`
  "Deletes" (where a page may go), the row in `Docs/ui-ux/UI-UX-GUIDE.md` §17. Tests: release build 0 warnings; the
  Core content classes (`ZauberCMS.Core.Tests.Content.*`) on SQLite, PostgreSQL (Docker) and SQL Server (local), 734
  passed, 0 skipped; of them `ContentPlaceTests` 21, `ContentIntegrityTests` 37, `ContentRestorePlaceTests` 2 and
  `ContentVersionRestoreTests` 6 passed on each provider; `ZauberTextResourceTests` and `PublicApiTests` 16 passed; E2E
  `ContentFlowsTests`, `ContentRestoreFlowTests` and `RecycleBinPageTests` 20 passed.
  - **ZA-921 (Low)**: `SaveContentAsync` saved a new page, or a move, under a page in the recycle bin, and
    `CopyContentAsync` copied there (in place too, for a page binned with its parent), so a plugin's or a site's code
    could put a page live under one that is not, in neither the content tree nor the bin's page (only a restore was
    checked, ZA-048). The place rule (`ContentPlaceRules.RefusalAsync`, which the create, the move and the copy share)
    refuses a binned parent first, as Umbraco's `ContentEditingServiceBase.TryGetAndValidateParentIdAsync` (`InTrash`,
    before `NotAllowed`; its create, move, restore and copy), with `content_placeRefusedParentInBin` ("{page} can't go
    under {place}, because {place} is in the recycle bin: restore it first"); nothing is saved (no page, version or
    audit row; RV-250). A block is not checked (as ZA-915: not in the tree, only pages ask the rule); a restore in place
    under a binned parent is not a move and keeps the restore's "Restore the parent page first". Tests:
    `ContentPlaceTests.ZA921_*` (5 a provider: a new page, draft and published, a move, and a copy to the binned page
    and in place, each refused with nothing saved; the bin's restore in place, to another place, of the parent, and
    the permanent delete still work; a binned page's new block saved), the three refusals failing before the fix on
    SQLite, PostgreSQL and SQL Server (they saved; the published new page was refused by RV-140's rule instead).
    `ef6cfd02`.
- **UI programme P3q (2026-12-02, R3.22, ZA-915, ZA-916, ZA-917, ZA-920; on `ui-p3q`).** Not an audit run. The
  account in `Docs/ui-ux/UI-UX-GUIDE.md` §17, the decisions (RV-245–RV-248) in `Docs/ui-ux/ROADMAP.md`, the release
  notes in `Docs/Roadmap.md` ("UI redesign P3q"), the rules in `Docs/Services.md` ("Deletes", "Versions") and
  `Docs/AdminUI.md`. Tests: release build 0 warnings; the Core content classes (`ZauberCMS.Core.Tests.Content.*`) with
  `ContentLanguageTests`, `CurrentUserAccessorTests` and `SaveHookTests` on SQLite, PostgreSQL (Docker) and SQL Server
  (local), 776 passed, 0 skipped; of them `ContentPlaceTests` with `ContentVersionRestoreTests` 22 passed on each
  provider; `ZauberTextResourceTests`, `PublicApiTests` and `AsyncQueryGuardTests` 18 passed; Components 947 passed,
  2 skipped (ZA-472); the full E2E suite on `2784dbfb`, 242 tests: 209 passed, 33 skipped (the gated snapshot screens),
  0 failed; `PreviewTests` ten times in a row (below); after the review (`d4f02dcd`, Back after Restore)
  `ContentRestoreFlowTests`, `RecycleBinPageTests` and `ContentFlowsTests` again, 20 passed.
  - **ZA-915 (Low)**: `SaveContentAsync` saved a new page under any parent and at the top level whatever its type, so
    a plugin or a site's code could put one where Create never offers it and Copy and Move are refused (ZA-842). A new
    page (not a block) is refused under a page whose type names allowed child types without the page's, and with no
    parent for a type not `AllowAtRoot`, with the move's messages; nothing is saved (no page, version or audit row), as
    Umbraco's create (`TryGetAndValidateParentIdAsync`, `NotAllowed`; RV-246). The callers were checked first: the
    admin's Create, the template's starter kit (and the installer that runs it), the E2E sample site and Core's test
    sites make pages where allowed; `ContentFlowsTests.PageOfTypeAsync` now makes a page where its type isn't allowed
    as a site gets one (saved as a Content page, its type changed in the database), the cropper test's page goes under
    Features, and `ContentPlaceTests`' unmoved-save test makes its loose article while articles are allowed at the
    root. Tests: `ContentPlaceTests.ZA915_*` (4 a provider: the two refusals, the allowed places, a block not
    checked), the two refusals failing before the fix on SQLite and PostgreSQL (they saved). `a6068a02`.
  - **ZA-916 (Low)**: Restore to another place listed every live page, so an editor could choose one whose type
    doesn't allow the page and meet the service's refusal. The panel is given the page (`RestoreToPlace.Page`) and
    greys out the places `ContentPlaces.CanTake` refuses (`ContentTree.Selectable`, `aria-disabled`, choosing one
    chooses nothing), with one line under where it was that says why (`shared_restorePlacesGreyedOut`; RV-245). Test:
    E2E `ContentRestoreFlowTests.Restore_to_a_place_greys_out_pages_whose_type_refuses_the_page` (News, an Article
    list, greyed out and not chosen when clicked; Legal restores). `1e7a602a`.
  - **ZA-917 (Low)**: `PreviewTests.Preview_shows_saved_draft_not_published` measured the bar and the frame right
    after the tab's load, through no wait, so a layout still settling under a full run's load could fail it (its
    failure kept no message; the reads it made at once were the only steps that could fail in under a second). It
    waits for the frame to show the draft, the bar's and Exit's 40px (`Expect`) and the bar at the bottom with the
    frame ending on it (`WaitForFunctionAsync`), then reads the boxes. Test: `PreviewTests` ten times in a row,
    7 of 7 each time, and the full E2E run. `ContentFlowsTests.Move_picker_disables_places_that_refuse_the_page` read
    a greyed row's `aria-selected` at once after the click, before the tree was drawn again, and failed once in this
    work's first targeted run: it waits for it (`a6068a02`). `2784dbfb`.
  - **ZA-920 (Low)**: restoring a version of a page never published wrote the version's values on its row with an
    audit row but no version, so the history (versions only, RV-25) kept Current on a version the page no longer held
    and showed no restore (the Info view lane's report). Every save writes a version and a published page's restore
    writes its draft version (RV-141); the unpublished page's restore now writes a draft version "Restored from version
    N" by the user who restored it, once committed (RV-248; Umbraco's draft save rewrites the current version in
    place, so its current version is always the page). Test: `ContentVersionRestoreTests.ZA920_restoring_an_unpublished_page_adds_a_draft_version`
    on the three providers, failing before the fix on SQLite and PostgreSQL. `32b07c1e`.
  - **R3.22's rest** (not a finding): a binned page's Back goes to the bin's page ("Back to Recycle bin") and its
    canvas has no footer's room (`.no-foot`; RV-247). E2E `RecycleBinPageTests.Binned_page_opens_read_only_with_Back_to_the_bin`.
    `003aa74e`.
  - ZA-921 (open, `report.md`): a new page or a move under a page in the recycle bin is not refused (Umbraco's
    `InTrash`), found with ZA-915 and left out of it.
- **UI programme P3o (2026-12-02, ZA-902; on `ui-p3o`, for the lead's merge into `rework-2026`).** Not an audit run.
  The account in `Docs/ui-ux/UI-UX-GUIDE.md` §17, the decision (RV-235) in `Docs/ui-ux/ROADMAP.md`, the release notes
  in `Docs/Roadmap.md` ("UI redesign P3o"). Used: none of ZA-910…ZA-914.
  - **ZA-902 (Medium)** the content page's Unpublish was the editor's save with `Published = false`: it saved the
    edits not saved yet and ran the field validators, so a page with an empty required field could not be taken off
    the site; the tree's Unpublish validated the stored page too, and folded a saved draft into the page. Now both
    call `IContentPublishingService.UnpublishContentAsync` (new), as Umbraco's `ContentService.Unpublish`: the stored
    row's published state alone with its audit row ("… Unpublished …") in one `SaveChangesAndLog`, no validation, a
    saved draft kept, no version, the save hooks run. The editor keeps its edits on top, still unsaved. Tests: Core
    `ContentUnpublishTests` (an empty required field, nothing else saved and the draft kept, a veto leaves no audit
    row, the tree's helper) on SQLite, PostgreSQL and SQL Server, 12 passed; E2E
    `ContentWorkspaceTests.ZA902_an_edited_invalid_page_unpublishes_and_keeps_its_edits_unsaved` and
    `TreeActionsTests.ZA902_unpublish_from_tree_takes_a_stored_page_with_an_empty_required_field_off_the_site`; each
    failed before (on the old path: refused by validation, the draft folded in, the audit "Updated"). `6585867f`.

- **UI programme P3p (2026-12-02, ZA-842 and ZA-845; on `ui-p3p`).** Not an audit run. The decision (RV-240) in
  `Docs/ui-ux/ROADMAP.md`, the release note in `Docs/Roadmap.md` ("UI redesign P3 — the content flows"), the rule in
  `Docs/Services.md` "Deletes" (where a page may go), `Docs/AdminUI.md` "Content flows". Tests: release build 0 warnings; `ContentPlaceTests` 12 passed on each of SQLite, PostgreSQL (Docker) and SQL Server
  (local), `ContentIntegrityTests` with `ContentRestorePlaceTests` 39 passed on each; `ZauberTextResourceTests` and
  `PublicApiTests` 16 passed; Components 941 passed, 2 skipped (ZA-472); before the outdated-copy guard, the Core
  content classes with `ContentLanguageTests`, `CurrentUserAccessorTests` and `SaveHookTests` on the three providers,
  746 passed; E2E `MobileShellTests` ten times in a row, 6 of 6 each time; the full E2E suite twice, 231 tests: 198
  passed, 32 skipped (the gated snapshot screens), 1 failed (`PreviewTests.Preview_shows_saved_draft_not_published`,
  ZA-917, 7 of 7 alone), then 199 passed, 32 skipped, 0 failed; `ContentFlowsTests` 11 passed.
  - **ZA-842 (Medium)**: `SaveContentAsync` saved any parent a page was given and `CopyContentAsync` copied to any
    place, so a plugin, an API or a panel opened before a type changed could put a page where its type isn't allowed
    (the admin's picker greys those places out, R3.16). A save that moves a page (a new parent, or the top level; the
    bin's restore to another place too) and a copy (in place too) are refused under a page whose type names allowed
    child types without the page's, and at the top level for a type not `AllowAtRoot`, with a message that names the
    page and the place; nothing is saved. As Umbraco's `ContentEditingServiceBase.TryGetAndValidateParentIdAsync`
    (`NotAllowed`), but a type that names no allowed child types takes every type, the picker's rule, now one rule
    (`ContentType.AllowsChildContentType`, internal `ContentPlaceRules`; RV-240). A save that leaves a page where it
    is, a block, a new page (ZA-915) and an outdated copy (refused as changed by someone else) are not checked. Tests:
    `ContentPlaceTests` (12 a provider: the refused move under a page and to the top level, the allowed moves, the
    "no allowed child types" rule, a save that doesn't move, an outdated copy, the restore, Copy the same way), the six
    refusals failing before the fix on SQLite (they saved); E2E
    `ContentFlowsTests.Move_to_a_place_that_refuses_the_page_since_the_panel_opened_says_why_in_the_error_toast` (the
    error toast with the reason, `c10-e`). `28cfbd13`, `346c1245`.
  - **ZA-845 (Low)**: `MobileShellTests.ZA718_ctrl_bracket_leaves_the_navigation_alone_while_a_side_panel_is_open`
    chose "Your account" right after the avatar's click, so under a full run's load it could wait for an item the
    menu hadn't opened yet, and the panel never came (20 s). It waits for the avatar's `aria-expanded`, the menu shown
    and still, then chooses the item, and reads the panel, the focus (`:focus-within`) and the menu button's click
    count (on the page's root) through `Expect` waits. Test: the class run ten times in a row, 6 of 6 each time, and
    both full E2E runs. `f01fd76c`.
  - ZA-915, ZA-916 and ZA-917 (open, `report.md`): a new page isn't checked by the rule; Restore to another place
    doesn't grey out the places that refuse the page, so the service's refusal is the editor's first sign; a preview
    test failed once in a full E2E run.
- **UI programme P3n (2026-12-01, R3.8, R3.6, R3.12, R3.13; on `ui-p3n`, for the lead's merge into `rework-2026`;
  L-10).** Not an audit run. The account in `Docs/ui-ux/UI-UX-GUIDE.md` §17, the decisions (RV-225–RV-229) in
  `Docs/ui-ux/ROADMAP.md`, the release notes in `Docs/Roadmap.md` ("UI redesign P3n"). Used: ZA-900…ZA-902.
  - **ZA-900 (Low)** since the content page's cards moved into its form (a flex column with a space-5 gap, P3a/P3e),
    the summary, a live region with nothing to say, was a flex item there: every page's first card sat 44px under the
    canvas's top instead of space-6 (24px), and a shown summary was 36px above the card instead of space-5 (20px).
    The form's summary takes no room while empty and has no margin of its own. Test: E2E
    `ContentWorkspaceTests.Required_field_blocks_publish_and_summary_link_focuses_field` (failed before: 44, not 24).
    `80e37089`.
    Duplicate, noted in P3w: ZA-890 (P3m) is this defect again, fixed by a parallel lane; one rule, whose comment
    names both (`251c51b6`).
  - **ZA-901 (Medium)** Publish with descendants showed no progress on SQLite: its calls complete at once, so the run
    never yielded and the dialog kept its question (no running title, bar or busy verb) until the summary. The confirm
    yields once running, and the publish runs off the circuit's thread with its progress marshalled back; the bar is
    named through `RadzenProgressBar.AriaLabel` (an `aria-label` attribute was dropped). Test: E2E
    `PublishTests.Publish_with_descendants_shows_its_progress`, which records every state the dialog draws (failed
    before: none while running). `f0b6db5e`.
  - ZA-902 (open, `report.md`): the content page's Unpublish saves the editor's unsaved edits and is refused by field
    validation.
- **UI programme P3m (2026-12-01, R3.10, R3.11, R3.20, RV-94; on `ui-p3m`, for the lead's merge into `rework-2026`).**
  Not an audit run. The account in `Docs/ui-ux/UI-UX-GUIDE.md` §17, the decisions (RV-215–RV-224) in
  `Docs/ui-ux/ROADMAP.md`, the release notes in `Docs/Roadmap.md` ("UI redesign P3m"). Used: ZA-890, ZA-891 (ZA-892…ZA-899
  unused, skipped, not to be filled).
  - **ZA-890 (Low)** the content workspace's cards sat space-5 (20px) lower than drawn (`03`, `04`: 24px under the
    band): the empty error summary (`.zauber-form-errors-empty`, a live region with no content) is a flex item of the
    page's form, which P3e moved inside the load region, so the rule that took it out of the flow
    (`.zauber-ws-inner > .zauber-form-errors-empty`) no longer matched and the form's gap ran over it. The rule covers
    `.zauber-ws-form` too. Test: E2E `InfoViewTests.Shows_created_by` (the first card 24px under the canvas's top;
    failed before at 44px).
    Duplicate, noted in P3w: the same defect as ZA-900 (P3n, the empty summary's step), which P3's parallel lanes
    fixed twice; merged into one rule, both selectors, whose comment names both (`251c51b6`).
  - **ZA-891 (Low)** no admin card had its 1px divider edge (guide §6.13, every mock-up's `.rz-card.zauber-box`):
    Radzen draws a card's border (`--rz-card-border`) only on its outlined variant, so the tab cards, `AdminBox` and the
    Info cards sat on the canvas with none. `.rz-card.zauber-box` takes `--rz-card-border`. Test: E2E
    `InfoViewTests.Shows_created_by` (the Info cards' and a tab card's border is 1px; it was 0px).
    Duplicate, noted in P3w: the same defect as ZA-870 (P3i) and ZA-840 (P3f), which P3's parallel lanes had
    fixed already; merged into one rule whose comment names all three (`f8d7ece5`).

- **ZA-801 and the audit rows of the other services (2026-12-01, P3l; on `ui-p3l`).** Not an audit run. Release notes
  in `Docs/Roadmap.md` ("Audit rows in the change's own save"), the patterns in `Docs/Services.md` "Audit". Tests:
  release build 0 warnings; the full Core suite at `79bdf32e` on SQLite, PostgreSQL (Docker) and SQL Server (local),
  2538: 2537 passed, 0 skipped, 1 failed, `ZauberTextResourceTests.D94_the_converted_folders_keep_no_hard_coded_text`
  on `ZauberCMS.Components/Admin/ContentSection/ContentEditor.razor` (from R3.4/R3.5, `d2276441`; failing at the base
  `bfc4dff3`, not touched here); at `1e9e7688` `LanguageAuditTests`, `ChangeAuditTests`, `LanguageDeleteTests`,
  `LanguageDictionaryTests`, `ContentLanguageTests`, `RedirectAuditTests` and `SaveHookTests`, 49 passed on each of
  the three.
  - **ZA-801 (Medium)**: `LanguageService.SaveLanguageAsync`, the dictionary save and the dictionary delete wrote the
    audit row through `IAuditService` in a save of its own before the change, so a change a save hook vetoed, or one
    that failed, still read as done in the audit (rule 5, as ZA-800). The row is staged on the change's context by
    the new internal `AuditExtensions.StageAudit` (the text `AddAudit` writes) and written by its one save. Tests:
    `LanguageAuditTests.ZA801_a_vetoed_language_save_writes_no_audit_row`, `ZA801_a_vetoed_dictionary_save_writes_no_audit_row`,
    `ZA801_a_vetoed_dictionary_delete_writes_no_audit_row` and `ZA801_a_hook_that_refuses_the_audit_row_stops_the_change_it_belongs_to`
    (3 DBs), each failing before the fix. `5a9e84e0`.
  - **ZA-880 (Medium)** found checking `MediaService` for ZA-801, whose note had it writing after the save:
    `SaveMediaAsync` (create and update) wrote its row the same way, before the change. Staged. Test:
    `ChangeAuditTests.ZA880_a_vetoed_media_save_writes_no_audit_row` (3 DBs), failing before (3 rows for 1). `79bdf32e`.
  - **ZA-881 (Medium)** found beside it: `TagService`'s tag save and delete and tag link delete (`DeleteTagItemAsync`)
    the same. Staged. Test: `ChangeAuditTests.ZA881_a_vetoed_tag_save_or_delete_writes_no_audit_row` (3 DBs), failing
    before (7 rows for 4). `79bdf32e`.
  - Moved with them, not a defect (ZA-801's note): the media bin, restore, permanent delete and emptied bin and
    `MembershipService.DeleteUserAsync` wrote theirs after the change, in a save of their own; now staged in the
    change (in the media transaction), so a hook that refuses the row stops the change. Tests:
    `ChangeAuditTests.A_hook_that_refuses_the_audit_row_stops_the_media_change_it_belongs_to` and
    `A_hook_that_refuses_the_audit_row_stops_the_user_delete_it_belongs_to` (3 DBs), failing before. `79bdf32e`. Left
    as they are: the account changes in `MembershipService.Profile.cs`, which Identity's `UserManager` saves, not
    `SaveChangesAndLog`, so their row follows the stored change in a save of its own.
- **UI programme P3i (2026-12-01, R3.22 and R3.16's C14 and C15; on `ui-p3i`).** Not an audit run. The account in
  `Docs/ui-ux/UI-UX-GUIDE.md` §17, the decisions (RV-200–RV-207) in `Docs/ui-ux/ROADMAP.md`, the release notes in
  `Docs/Roadmap.md` ("UI redesign P3 — the recycle bin's link and pages"), `Docs/AdminUI.md` "Recycle bins". Tests at
  `8096e579`: release build 0 warnings; E2E 205, 172 passed, 33 skipped (the gated snapshot screens, the wave-2
  test), 0 failed, with `RecycleBinPageTests` (5), `ContentRestoreFlowTests` (2) and
  `TreeTests.Bin_count_updates_after_delete_and_restore` in it.
  - **ZA-783 (Low)**: `TreeTests.Each_section_has_its_actions_where_the_mock_ups_put_them` counted the sidebar head's
    and captions' buttons once, as soon as one of its parts was drawn. Each count is now an
    `Assertions.Expect(...).ToHaveCountAsync` (or `ToHaveTextAsync`), which waits. Test: the test itself, run ten
    times in a row on its own and in the full E2E run. `23fc92e4`.
  - **ZA-870 (Low)** found comparing the bin pages with `p08-h` and `p08-b`: an `AdminBox` (a filled `RadzenCard`) had
    no edge, since Radzen 13.4 draws `--rz-card-border` on an outlined card only, against guide §6.13 and the mock-ups'
    `.rz-card.zauber-box` (1px `color-divider`); every box in the admin (the content workspace's tab cards,
    dashboards, settings, side panels' boxes) was edgeless. `.rz-card.zauber-box` draws it. Test:
    `RecycleBinPageTests.Lists_nested_restores_and_empties` reads the empty bin card's border, 0px before the fix.
    `730c510c`.
    Duplicate, noted in P3w: the same defect as ZA-840 (P3f) and ZA-891 (P3m), fixed again by a parallel lane;
    one rule, whose comment names all three (`f8d7ece5`).
  - **ZA-871 (Low)** closed as a duplicate of ZA-822: the D94 guard's failure on `ContentEditor.razor`, which
    P3i saw on its base (`bfc4dff3`), was fixed by P3e in `ba149476` (the field names in `NotText`; R3.6's footer
    replaced the breadcrumb's `"..."`), merged before P3i. `ZauberTextResourceTests` passes on `rework-2026`.
  - **ZA-841 (Low)** closed as a duplicate of ZA-822: P3f's account of the D94 guard failing on the content
    workspace's render fragments, seen on its base (`bfc4dff3`) before P3e's fix merged. At the merge, P3f's and P3i's
    `shared_pagerRange` were one key twice (MSB3568 and three `ZauberTextResourceTests` failures); one copy removed.
    `ZauberTextResourceTests` passes on `rework-2026`.
- **UI programme P3f (2026-12-01, R3.16 the content flows; on `ui-p3f`).** Not an audit run. The account in
  `Docs/ui-ux/UI-UX-GUIDE.md` §17, the decisions (RV-170–RV-177) in `Docs/ui-ux/ROADMAP.md`, the release notes in
  `Docs/Roadmap.md` ("UI redesign P3 — the content flows"), `Docs/AdminUI.md` "Content flows". Tests at `a479d81e`:
  release build 0 warnings; Components 938 passed (2 skipped, ZA-472); Core 2036 passed, 480 skipped (no SQL Server
  given), 1 failed (ZA-841's last line, `ui-p3e`'s); E2E 173 passed, 33 skipped (the gated snapshots), 1 failed
  (ZA-845, which passes alone); `ContentFlowsTests` 10 passed.
  - **ZA-840 (Low)** found comparing the panels with their mock-ups: no card had its hairline. The theme sets
    `--rz-card-border`, but Radzen's filled card draws no border, so every `zauber-box` card (the side panels', the
    workspace's tab cards, `AdminBox`) sat on the canvas with no edge, where guide §6.13 and the mock-ups'
    `.rz-card.zauber-box` give it a 1px `color-divider` one. `.rz-card.zauber-box { border: var(--rz-card-border) }`
    in `zauber-components.css`. Test: `ContentFlowsTests.Create_offers_the_types_allowed_here_and_opens_the_editor_of_the_one_chosen`
    reads the card's computed border (`0px none` before, `1px solid` after).
    Duplicate, noted in P3w: ZA-870 (P3i) and ZA-891 (P3m) are this defect again; P3's parallel lanes fixed one
    defect three times, and the merge kept one rule, `.rz-card.zauber-box`, whose comment names all three
    (`f8d7ece5`).
  - **ZA-843 (Low)** found rewriting Sort children's menu: a page deleted for good in another admin since the tree drew
    it threw a `NullReferenceException` (`dbContent!.Children`, `SortContentContextMenu.cs:43` at `bfc4dff3`). It says
    the action failed and opens nothing. Test: `EditorPanelFixesTests.ZA843_sort_children_of_a_page_deleted_meanwhile_says_so_and_opens_nothing`,
    failing before the fix (the exception).
  - **ZA-844 (Medium)** found in the review of the Copy panel: a copy took the original's `IsRootContent`, so a root
    page copied under another page was still a root page (Culture and hostnames offered it domains, and what reads root
    pages counted it), and nothing could copy a page to the top level. `CreateCopyAsync` sets `IsRootContent` from where
    the copy goes, and `CopyContentParameters.CopyToTopLevel` (new) puts a copy at the top level. Test:
    `ContentIntegrityTests.ZA844_A_copy_is_a_root_page_only_at_the_top_level` (3 DBs), failing before the fix.
  - **ZA-841 (Low), in part**: the seven texts of the workspace's render fragments that are not for a reader are in
    the guard's `NotText`; the breadcrumb's hard-coded ellipsis goes with R3.6's footer (`ui-p3e`), so the finding
    stays open in `report.md` until both are merged.
- **UI programme P3g (2026-12-01/02, R3.17 E01–E06 and R3.19; on `ui-p3g`).** Not an audit run. The account in
  `Docs/ui-ux/UI-UX-GUIDE.md` §17, the decisions (RV-180–RV-186) in `Docs/ui-ux/ROADMAP.md`, the release notes in
  `Docs/Roadmap.md` ("UI redesign P3g"), `Docs/Editors.md` (states, "Value required", the picked-item card, Content
  Picker). Tests at `cf7b3fa9`: release build 0 warnings; Components 1017 (1015 passed, 2 skipped: ZA-472), the E2E suite 201 (168 passed, 33 skipped: the gated snapshot screens and R3.4 wave 2's not-found test), Core 2514 on SQLite (2034 passed, 479 skipped: the providers this machine was not given, 1 failed: `ZauberTextResourceTests.D94_the_converted_folders_keep_no_hard_coded_text`, for `ContentEditor.razor` only, as on the base); screenshots of E01–E06 and the two panels at 1440 and 390, light and dark, compared with the mock-ups. Each test below failed before its fix.
  - **ZA-850 (Low)** `NumericProperty` showed 0 for an empty value (`TValue="double"`, `?? 0`) while the save still
    found it empty, so a required number looked filled in and was refused. It is a `double?`: empty stays empty and
    shows the settings' placeholder; cleared it reports an empty value. Test:
    `NumericPropertyTests.Empty_value_stays_empty`.
  - **ZA-851 (Medium)** a required switch passed once it had been turned off: its value "False" is not empty, the only
    check `ValidateContent` and `ValidateUser` made. `PropertyPatterns.IsMissing` reads off as empty for the switch's
    editor alias, as Umbraco's `TrueFalseValueRequiredValidator` (RV-181). Test:
    `SwitchPropertyTests.Required_switch_must_be_on`.
  - **ZA-852 (Low)** a rating cleared with its first button stored "0", which is not empty, so a required rating passed
    with no stars. No stars is an empty value. Test:
    `RatingPropertyVisualStateTests.Cleared_is_empty_so_a_required_rating_needs_a_star`.
  - **ZA-853 (Low)** a media item already picked, clicked again in the media panel, was added a second time. A pick
    is a set (Umbraco's picker). Test: `MediaPickerPropertyVisualStateTests.ZA853_a_media_item_picked_again_is_not_added_twice`.
  - **ZA-854 (Medium)** the media panel's Upload tab uploaded to the top level whatever folder was clicked in its
    tree: the folder was never passed on. Tests: `MediaTreeWithUploadVisualStateTests.ZA854_the_upload_tab_uploads_into_the_folder_clicked_in_the_tree`,
    E2E `ImageCropperTests` (the upload into the folder clicked).
  - **ZA-855 (Low)** the drop-down showed "2 items selected" in place of its chips once its maximum was chosen
    (Radzen's `MaxSelectedLabels`, set to the maximum), and Tags past four (Radzen's default). Every chosen one is a
    chip. Tests: `DropdownListPropertyVisualStateTests.Default_shows_every_chosen_one_as_a_chip_and_the_most_allowed_under_the_box`,
    `TagsPropertyVisualStateTests.Every_chosen_tag_is_a_chip_however_many`.
  - **ZA-856 (Low)** the date picker showed every date with a time, "12/11/2026 00:00:00": with no format Radzen adds
    it. The admin language's short date, the time only when the settings ask for it. Test:
    `DatePickerPropertyVisualStateTests.Default_is_the_admin_language_s_short_date_and_the_calendar_button`.
  - **At the merge into `rework-2026` (2 Dec, lead's merge agent):** `ContentTree` had the same feature twice, P3f's
    `Selectable` (R3.16: a refused node marked `data-zauber-tree-off`, its row `aria-disabled` by the tree's script, a
    click refused by the tree) and P3g's `Choosable` (the class `zauber-tree-unchoosable` and ", can't be chosen").
    `Selectable` is the one rule, as `ui-p3q` builds on it: `Choosable` and its class and CSS are gone, and every
    picker's refused node is greyed out, `aria-disabled` and said ", can't be chosen" (Copy and Move now say it too).
    P3g's `Chosen` (the tick) stays. The content picker panel passes `CanToggle` (choosable, or already chosen), so a
    pick the settings no longer allow can still be unchosen. P3m's dashed Add (`.rz-button.zauber-add`, RV-224) moved
    onto `PickerAddButton`; P3g's read-only checklist class became `zauber-ro-lines` (P3f's Public access already
    owns `zauber-ro-list`). Tests: release build 0 warnings; Components 1027 (1025 passed, 2 skipped: ZA-472);
    `ZauberTextResourceTests` and `PublicApiTests` 16 passed; E2E `ContentPickerTests`, `PropertyEditorsTests`,
    `ContentFlowsTests`, `InfoViewTests`, `ImageCropperTests`, `RecycleBinPageTests`, `TreeTests`, `SidePanelTests`
    56 passed. `8630e58e`, `11501817`.
- **UI programme P3h (2026-12-01, R3.17 for E07–E14 and R3.18, the property editors and the rich text toolbar; on
  `ui-p3h`).** Not an audit run. The account in `Docs/ui-ux/UI-UX-GUIDE.md` §17, the decisions (RV-190–RV-199) in
  `Docs/ui-ux/ROADMAP.md`, the release notes in `Docs/Roadmap.md` ("UI redesign P3h"). Tests: release build 0
  warnings; Components 1051 passed, 2 skipped (ZA-472); Core `PublicApiTests` and `ZauberTextResourceTests` 15 of 16
  (the one failure, `D94_the_converted_folders_keep_no_hard_coded_text` on `ContentEditor.razor`, was there before P3h
  and is the workspace lane's); the admin E2E suite (Release) 210 tests, 177 passed, 33 skipped (the gated snapshot screens and the ZA-472 test), 0 failed (at `5aa00d75`). Each fix's test failed before it.
  - **ZA-654 (Low)** fixed (`91487574`): the ZauberCMS editor's block format button showed the block the cursor is in
    ("Paragraph") but ZauberCMS.RTE named it "Headings" (axe `label-content-name-mismatch`, WCAG 2.5.3, on every
    screen with the editor). ZauberCMS's own `HeadingsToolbarItem` replaces the package's by its id and is named
    "Paragraph, headings" (RV-193). Tests: `HeadingsToolbarItemTests` (9), E2E
    `RichTextTests.ZA654_the_block_format_button_is_named_by_the_block_it_shows` (axe on the editor, and the name as
    the cursor moves to a heading).
  - **ZA-860 (Low)** List: a value already in the list was dropped without a word and its box emptied. It is refused
    under its box (`shared_valueInList`), what was typed kept. Test:
    `ListManagerVisualStateTests.A_value_already_in_the_list_is_refused_under_its_box_and_kept`.
  - **ZA-861 (Low)** Dictionary: a new pair with no key or a key already used did nothing and said nothing, and a key
    edited to one in use or to nothing was dropped while its box kept showing it. Each is refused under its box or
    pair (`shared_keyRequired`, `shared_keyTaken`). Tests: `DictionaryManagerVisualStateTests.A_new_pair_that_cannot_be_added_is_refused_under_it_and_kept`,
    `…A_key_edited_to_one_in_use_or_to_nothing_is_refused_under_its_pair`.
  - **ZA-862 (Low)** SEO: the meta description's warning over 160 characters could never show, as its box stopped at
    160. The box takes more and warns (RV-198). Test:
    `SeoPropertyVisualStateTests.A_meta_description_over_160_characters_is_taken_and_warned_about`.
  - **ZA-863 (Low)** Google Maps: a place with a latitude or longitude of 0 had no text. Test:
    `GoogleMapsVisualStateTests.A_place_on_the_prime_meridian_is_shown`.
  - **ZA-864 (Medium)** Enter in a List's or Dictionary's new-value box saved the whole page. Enter adds the value
    (Umbraco's multiple text string), and `admin-accessibility.js` keeps it from submitting the page. Test: E2E
    `PropertyEditorsE08E14Tests.List_and_dictionary_save_and_reload`.
  - **ZA-865 (Low)** Navigation: every item below the top level showed an expand caret with nothing under it, and a
    row opened its item only once (clicking it or Enter again did nothing). Tests:
    `NavigationVisualStateTests.An_item_with_nothing_under_it_has_no_caret_at_any_level`,
    `…A_row_opens_its_item_again_after_its_panel_closed` (and the E2E `Navigation_saves_and_reloads`).
  - **ZA-866 (Medium)** Navigation: deleting the last item stored `[]`, which passed the page's required check. It now
    stores no value. Test: `NavigationVisualStateTests.A_navigation_whose_last_item_is_deleted_is_empty_so_required_refuses_it`.
    The same in the List, Dictionary and component picker is ZA-868, open.
  - **ZA-867 (Medium)** The code editor showed its error ("could not be shown"; the log "Couldn't find the editor with
    id") on about one full page load in three: BlazorMonaco made its editor before the page's `editor.main.js` had
    defined `monaco`. The editor is made once `monaco` is there (`CodeEditorProperty.razor.js`, `whenMonaco`). Test:
    E2E `PropertyEditorsE08E14Tests.ZA867_the_code_editor_shows_on_every_full_page_load` (it failed on load 4 before).
  - **ZA-869 (Low)** A link in the Radzen rich text editor's text was the browser's own blue in dark, 2.3:1 on the
    surface. It is `color-accent-text`. Test: E2E `RichTextTests.ZA869_a_link_in_the_editor_keeps_its_contrast_in_dark`.

- **UI programme P3j (2026-12-01, the backend of R3.6, R3.10 and R3.13; on `ui-p3j`).** Not an audit run. The
  account in `Docs/ui-ux/UI-UX-GUIDE.md` §17, the decisions (RV-140–RV-145) in `Docs/ui-ux/ROADMAP.md`, the release
  notes in `Docs/Roadmap.md` ("UI redesign P3 — publishing"). Tests: release build 0 warnings; the full Core suite at `69d2224f` (with `RedirectAuditTests` on the three providers) on SQLite, PostgreSQL (Docker) and SQL Server (local), 2481 passed, 0 failed, 0 skipped, with `ContentPublishTests` (7 a provider), `PublishDescendantsTests` (10), `ContentVersionRestoreTests` (5, now on all three), `RedirectsToContentTests` (4) and `RedirectAuditTests` (1) in it; after the doublecheck fix (`92d02363`) those five and `PublicApiTests` again on the three, 90 passed; the admin E2E `TreeActionsTests` (Release), 31 passed, none changed (no test published under an unpublished page); the template smoke test passed. The restore tests that relied on a restore publishing (`ContentIntegrityTests.ZA075_…`, renamed `…_replaces_the_draft`, two in `ContentTreeSaveTests`, and the ones in `PropertyAliasRenameTests`, `TypeAliasRenameTests`, `ContentLanguageTests` and `ContentVersionRestoreTests`) publish the saved draft first, and the block, alias and language ones run on both paths (a published and an unpublished page).
  - **ZA-800 (Medium)** found building the Links query: `SeoService.SaveRedirectAsync` and `DeleteRedirectAsync` wrote
    the audit row through `IAuditService` in a save of its own before the change, so a redirect save or delete a save
    hook vetoed, or one that failed, still read as done in the audit (rule 5, as ZA-012). The row is staged on the
    change's context and written by its one save. Test: `RedirectAuditTests.ZA800_a_vetoed_redirect_save_or_delete_writes_no_audit_row`
    (3 DBs), failing before the fix (3 rows for 1). `69d2224f`. The same pattern in `LanguageService` is ZA-801 (open).
- **UI programme P3k (2026-12-01, SB1: the preview route and tab of R3.12; on `ui-p3k`).** Not an audit run. The
  account in `Docs/ui-ux/UI-UX-GUIDE.md` §17, the decisions (RV-150–RV-156) in `Docs/ui-ux/ROADMAP.md`, the release
  notes in `Docs/Roadmap.md` ("UI redesign P3 — the preview of a saved draft"), `Docs/FrontEnd.md` "Preview of a saved
  draft" and `Docs/AdminUI.md` "Access". Tests at `efe9be3f`: release build 0 warnings; Core 2421 (448 skipped, no PostgreSQL or
  SQL Server given), Components 904 and E2E 191 (32 gated snapshot screens skipped), 0 failed, with
  `ContentPreviewTests` (Core) and `PreviewTests` (E2E, axe on the bar in both themes); the template smoke test passed.
  - **ZA-810 (Medium)** found building the preview's language (RV-152): `ContentService.LoadEntryAsync` walked a
    page's stored path from the root down and stopped at the first page with a language, so a page with none of its
    own took the root-most ancestor's language instead of the nearest one's, against `Docs/FrontEnd.md` ("its own, or
    its nearest ancestor's") and Umbraco (`DomainUtilities.FindWildcardDomainInPath`). The path is read from the page
    up now (`ContentService.PageLanguage`, shared by the live lookup and the preview). Test:
    `ContentPreviewTests.ZA810_a_page_takes_the_language_of_its_nearest_ancestor_on_the_site_and_in_the_preview`,
    failing before the fix (it gave the root's `en-GB`). `8b109e75`.
- **UI programme P3d (2026-12-01, RB.8 and R3.11's backend; on `ui-p3d`).** Not an audit run. The account in
  `Docs/ui-ux/UI-UX-GUIDE.md` §17, the decisions (RV-130–RV-133) in `Docs/ui-ux/ROADMAP.md`, the release notes in
  `Docs/Roadmap.md` (the PB section's RB.8 line, and "UI redesign P3 — Created by on content"). Tests: release build 0
  warnings; the full Core suite at `4054dc05` on SQLite, PostgreSQL (Docker) and SQL Server (local), 2389 passed, 0
  failed, 0 skipped, with `TypeAliasRenameTests` (7 a provider), `ContentCreatedByTests` (6 a provider) and
  `PropertyAliasRenameTests` (now on all three) in it; the template smoke test passed (the new migration runs at a new
  site's start).
  - **ZA-790 (Medium)** found building RB.8: a content type save that changed the alias to one another type already
    had was accepted (only a new type's alias was checked, `ContentService.ContentTypes.cs`), so two types had one
    alias and, with RB.8, their pages and blocks would match each other's views. A changed alias another type has is
    refused with `content_contentTypeAliasExists` under the alias, as Umbraco's
    `ContentTypeRepositoryBase.PersistUpdatedBaseContentType` refuses it; an alias that stays is not checked again
    (RV-131). Test: `TypeAliasRenameTests.ZA790_changing_the_alias_to_one_another_type_has_is_refused` (3 DBs),
    failing before the fix. `0b482267`.
- **UI programme P3a (2026-12-01, the content workspace's header band, R3.4 in part, and its cards and property
  rows, R3.5; on `ui-p3a`, beside the other P3 parts; L-10).** Not an audit run. The account in
  `Docs/ui-ux/UI-UX-GUIDE.md` §17, the decisions (RV-100–RV-106) in `Docs/ui-ux/ROADMAP.md`, the release notes in
  `Docs/Roadmap.md` ("UI redesign P3a"). This part's range is ZA-752…ZA-769; it used ZA-752.
  - **ZA-752 (Low)** a block list's insert point, hovered or focused, grew to 32px with 8px negative margins for its
    32px add button; the rows' margin is 4px, so it reached 4px into the row on each side, over the top of the next
    row's Move up (axe target-size: "partially obscured", 40px by 21px). It showed once R3.5's wider editor column put
    the pointer of `SidePanelTests` over an insert point in the block's panel. The zone keeps its 24px when hovered or
    focused, and the add button is 24px. Test: Components
    `BlockListDropZoneTests.ZA752_the_hovered_insert_point_stays_between_the_rows` (failed before) and E2E
    `SidePanelTests.Axe_finds_nothing_with_panels_open` (failed before at 1440 in both themes). `7287dfd9`.
- **UI programme P3b (2026-12-01, R3.3, the states kit, and R3.9's confirm component; on `ui-p3b`, for the lead's
  merge into `rework-2026`; L-10).** Not an audit run. The account in `Docs/ui-ux/UI-UX-GUIDE.md` §17, the decisions
  (RV-110–RV-116) in `Docs/ui-ux/ROADMAP.md`, the release notes in `Docs/Roadmap.md` ("UI redesign P3 — the states
  kit and our confirm"). Used: ZA-770 (ZA-771…ZA-779 unused, skipped, not to be filled).
  - **ZA-770 (Medium)** a confirm opened from a tree's "…" menu lost the keyboard focus to the menu's button as the
    menu closed: Radzen's `restoreContextMenuFocus` gives the focus back after the dialog has taken it, so the focus
    was outside a modal dialog (on the page behind its scrim), and Escape or Tab did not reach the confirm; seen at
    390px, where the menu closes later. `AdminConfirm.razor.js` holds the focus in the confirm while it is open, as
    the side panels do (`BlazoredModal.razor.js`, ZA-740): focus that goes to the page comes back to where it was in
    the confirm, Cancel at first; a dialog, popup or menu over it keeps its own. The confirms still on Radzen's
    `DialogService.Confirm` keep the fault until they move onto `ConfirmAsync`. Test: E2E
    `ConfirmTests.ZA770_at_390_a_confirm_from_the_tree_menu_is_a_sheet_and_keeps_the_focus_on_cancel` (failed
    before: the focus was on the row's "…"; with the focus given back to the tree after Escape, `3ded4db2`).
    `586196a9`, `3ded4db2`.
- **UI programme P3, part c (2026-12-01, R3.2, one toast helper; on `ui-p3c`, to be merged by the lead; L-10).** Not
  an audit run. The account in `Docs/ui-ux/UI-UX-GUIDE.md` §17, the decisions (RV-120–RV-124) in
  `Docs/ui-ux/ROADMAP.md`, the release notes in `Docs/Roadmap.md` ("UI redesign P3 — one toast helper").
  - **ZA-780 (Low)** the content bin's Empty recycle bin, with nothing in the bin, said "Recycle bin emptied" and
    "There are no items to delete.", as if it had deleted something. It says "The recycle bin is empty", as the media
    bin's does; `contextMenus_recycleBinEmpty` and `contextMenus_noItemsToDelete` are no longer used and are removed.
    Test: Core `EmptyRecycleBinMenuTests.ZA780_emptying_an_empty_content_bin_says_it_is_empty` (failed before:
    "Recycle bin emptied"). `2640380c`.
  - **ZA-782 (Low)** every admin circuit that ended with a context menu open (a tree row's "…") logged "Unhandled
    exception in circuit … JSDisconnectedException" at Error: Radzen's `RadzenContextMenu.DisposeAsync` closes its
    menus through JavaScript, and by then the browser is gone. In the E2E suite it failed
    `SidePanelTests.Stacked_panels_trap_and_return_focus` about one full run in three, as that test checks the shared
    site log while other tests close their browsers (seen with `<RadzenComponents />` too, so not R3.2's). The layout
    renders `AdminContextMenu`, Radzen's menu whose disposal lets a closed browser go. Tests: Components
    `AdminContextMenuTests.ZA782_the_layout_s_context_menu_ends_with_a_closed_browser_without_an_error` and
    `Radzen_s_context_menu_throws_when_disposed_with_a_closed_browser` (the Radzen behaviour it works round); five
    full E2E runs after it, all clean. `18887dd3`. The R3.2 E2E test deletes its page while the page is open, so its editor leaves on a live
    circuit.

- **UI programme P3e (2026-12-01, R3.4's loading and not found, R3.6's footer, R3.7, R3.9's prompt, R3.21; on
  `ui-p3e`, for the lead's merge into `rework-2026`; L-10).** Not an audit run. The account in
  `Docs/ui-ux/UI-UX-GUIDE.md` §17, the decisions (RV-160–RV-166) in `Docs/ui-ux/ROADMAP.md`, the release notes in
  `Docs/Roadmap.md` ("UI redesign P3 — the content workspace's states, footer and Ctrl S"). Used: ZA-820…ZA-822
  (ZA-823…ZA-839 unused, skipped, not to be filled).
  - **ZA-820 (Medium)** a Save and publish the server refused (a name longer than its column, a save hook's veto) on a
    page never published left the editor's copy marked published: the status said "Published" and the publish
    menu offered Unpublish for a page that was not on the site; a refused Unpublish the other way round. The save
    puts the published state back when it is refused (`ContentEditor.SaveAsync`). Test: E2E
    `ContentWorkspaceTests.Refused_publish_keeps_the_status_as_stored` (failed before: the status read "Published").
    `ba149476`.
  - **ZA-821 (Low)** after a save the content editor draws its fields again from the stored page (ZA-039, ZA-127), so
    the field that had the focus was gone and the focus fell to the page: Ctrl S (R3.7) from a field lost the
    user's place (guide §9: after a save, focus stays where it was). Ctrl S gives the focus to the field in the same
    place once it is drawn again, unless the page has put it elsewhere (a refused save focuses the first field in
    error). Test: E2E `ContentWorkspaceTests.CtrlS_saves_draft` (failed before: the heading box was not focused).
    `ba149476`.
  - **ZA-822 (Low)** `ZauberTextResourceTests.D94_the_converted_folders_keep_no_hard_coded_text` failed on
    `rework-2026`: the content workspace's markup moved into RenderFragments in its `@code` (P3a), where the scan
    reads Razor attributes as C# literals (inputs' names, values read from the page). `NotText` names them. Test: that
    test (failed before on `4719aaac`). `ba149476`.
- **UI programme P2 part 2 (2026-12-01, the trees, R2.5–R2.8, R2.14 and R2.15; the account menu and Your account,
  R2.10; the integrated P2 review and its fixes; on `ui-int`, to be fast-forwarded into `rework-2026`; L-10).** Not an
  audit run. The account in `Docs/ui-ux/UI-UX-GUIDE.md` §17, the decisions (RV-82–RV-99) in `Docs/ui-ux/ROADMAP.md`,
  the release notes in `Docs/Roadmap.md` ("UI redesign P2 … part 2"). Each finding below has a regression test that
  failed before its fix, except ZA-733 (a race, fixed by reasoning). Tests: the review fix pass at `234cdb5a`: release
  build 0 warnings; Components 898 passed, Core 1906 passed and E2E 115 passed, 0 failed (the gated snapshot tests and
  the providers that machine lacks skipped); the full run after P2, on `ui-int` at `3c7fedd2` (SQLite, PostgreSQL and
  SQL Server), 3426 tests: 3392 passed, 34 skipped (the 32 gated snapshot screens and the two ZA-472 tests), 0
  failed; release build 0 warnings; the template smoke test passed at `30607479`, and nothing it covers changed
  after. The after-P2 snapshots (taken again at `3c7fedd2`) are in
  `C:/Projects/ZauberCMS-artifacts/after-p2` (32 screens; axe finds only ZA-654), their pairs with the mock-ups in
  `pairs-p2`. ZA-472 stays open: its two tests are still skipped. Open: ZA-654 (R3.18), ZA-713 (R8.2).
  - **ZA-651 (Medium)** Tab could not leave a section tree: Radzen's tree stops the Tab after an arrow key (WCAG
    2.1.2). `admin-accessibility.js` moves the focus on, as it does for the grids (ZA-652). Test: E2E
    `TreeTabTests.ZA651_…` (both ways). `49aebcbc`.
  - **ZA-702 (Low)** found in the P1 markup review: the tree's status dots were grey (a descendant selector on the
    same span). They are gone with R2.5's treatment: no dots (RV-87). Tests: `SharedAccessibilityTests`, E2E
    `TreeTests.Draft_and_protected_pages_say_so_and_long_names_have_a_tooltip`. `48032e49`.
  - **ZA-703 (Low)** found in the P1 markup review: a restricted page's icon lost its red
    (`.rz-treenode-label>.rzi:first-child` beat `.zauber-tree-restricted`). A protected page has a lock, said in words,
    and its type icon keeps its colour (R2.5). Tests: `SharedAccessibilityTests.ZA703_…`, E2E
    `TreeTests.Draft_and_protected_…`. `48032e49`.
  - **ZA-704 (Low)** a tree's rows did not fill the sidebar: `.rz-tree` is a full-width block. Test:
    `TreeStyleFixesTests.ZA704_…`. `49aebcbc`.
  - **ZA-705 (Low)** a focused tree label drew a second focus ring; the rule now matches Radzen's selector. Test:
    `TreeStyleFixesTests.ZA705_…`. `49aebcbc`.
  - **ZA-715 (Low)** found building R2.15: Create language from the Settings tree opened its panel in place, so a
    Languages list already open did not show the new language. It opens the Languages page with its own Create panel
    (RV-84). Test: E2E `SectionNavActionsTests.Settings_plus_opens_create_language`. `48032e49`, numbered in `7b13c9af`.
  - **ZA-716 (Low)** found building R2.6 (older, `BaseTree`): Shift+F10 or a right-click on a node with no menu items
    opened an empty menu. Nothing opens. Test: E2E `TreeKeyboardTests.The_menu_key_on_a_node_without_items_opens_nothing`.
    `48032e49`.
  - **ZA-717 (Low)** found building R2.10: the avatar button's name lacked the initials it shows (WCAG 2.5.3; axe
    flagged "SS", not "AA"). It is "{initials}, your account menu" (`layout_profileMenuOf`, RV-95). Test: E2E
    `AccountMenuTests.The_panel_changes_the_name_the_email_address_and_the_password` (the name after a rename, and axe
    on the header). `c8d384d2`, numbered in `68920af0`.
  - **ZA-718 (Medium)** found in the integrated P2 review: Ctrl+[ toggled the navigation under an open side panel or
    dialog. `admin-sidebar.js` leaves it alone while a modal, a Radzen dialog or a shown popup is open, or the focus is
    in a dialog. Test: E2E `MobileShellTests.ZA718_…` (390 and 1440, with Your account open). `67981495`.
  - **ZA-719 (Medium)** the navigation item editor's content picker had the tree's row actions. It passes
    `DisableContextMenu`, as every other picker already did. Test: `P2ReviewFixesTests.ZA719_…` (bUnit). `809e8074`.
  - **ZA-720 (Medium)** Publish from the tree or a page's Actions menu did not refuse a required property that has no
    stored value (one added to the type after the page was saved), as the editor does. `ValidateContent` takes a
    property with no value row as empty. Test: `PropertyPatternTests.ZA720_…`. `d247d68d`.
  - **ZA-721 (Low)** a plugin's head action that threw took the whole layout. The navigation's `AdminErrorBoundary`
    holds the section's head and its trees. Test: `P2ReviewFixesTests.ZA721_…`. `fd4b85ae`.
  - **ZA-722 (Low)** a panel opened from a row's "…" with the mouse left the focus on the page when it closed. It goes
    back to the row's tree, and the menu's opener is remembered when the menu closed first. Test: E2E
    `TreeActionsTests.ZA722_…`. `e81d452e`.
  - **ZA-723 (Low)** the sidebar's head and its captions counted the nav groups apart: a plugin group whose only nav
    item the user may not use counted for one and not the other. One read (`SectionNavigation`) gives both the groups
    that show. Test: `P2ReviewFixesTests.ZA723_…`. `fd4b85ae`.
  - **ZA-724 (Low)** an empty state's button ran one built-in action found by its type, so a site's own Create action
    never ran and a group with several ran one of them. It runs the group's Create actions as the "+" finds them: one
    at once, several as a menu (RV-98). Tests: `TreeEmptyStateTests.ZA724_…` (two). `24abb61e`.
  - **ZA-725 (Low)** Publish from a page's Actions menu with an unsaved edit made the editor say the page had been
    changed elsewhere. A page with an item running on it (`ContentActionsInProgress`) is the user's own change. Test:
    E2E `ContentActionsMenuTests.ZA725_…`. `55a93313`; `234cdb5a` runs the test with the tests that add pages.
  - **ZA-726 (Low)** a tree in a side panel (a picker) kept 32px rows at 768 and below. It has the sidebar's 44px rows.
    Tests: `TreeStyleFixesTests.ZA726_…`, E2E `TreeActionsTests.ZA726_…`. `e81d452e`.
  - **ZA-727 (Low)** with the drawer open at 768 and below, Tab left it for the page behind. Tab and Shift+Tab go round
    it. Test: E2E `MobileShellTests.ZA727_…`. `67981495`.
  - **ZA-728 (Low)** a nav group's menu script that loaded after its buttons were gone was never disposed.
    `NavGroupActions.BelowAsync` disposes it and opens no menu. The review's other point, an "empty" rule in the
    panel's CSS, is not empty (it holds the panel's `height: 100%`) and stays. Test: `P2ReviewFixesTests.ZA728_…`.
    `75f5dafa`.
  - **ZA-729 (Low)** the header's links and the drawer's tiles read the sections apart, so Try again in one left the
    other as it was. One read (`SectionList`) serves both. Test: `P2ReviewFixesTests.ZA729_…`. `18da0eab`.
  - **ZA-730 (Low)** Radzen's `RadzenAppearanceToggle` set `aria-pressed="true"` in dark while its name said "Switch to
    light theme". The header's appearance control is our `IconButton` calling `ThemeService.SetTheme`, with no
    `aria-pressed` (RV-92). Test: E2E `ThemeTests.ZA730_…`. `ee1c67c8`.
  - **ZA-731 (Low)** on Windows a sitemap file open for a download could not be replaced, and the run gave that sitemap
    up until the next run, six hours later; the cause of the flaky `SitemapFilesTests.ZA586` takeover test. The move
    into place and the removal of an unnamed file are tried again for up to five seconds. Test:
    `SitemapFilesTests.ZA731_…` (× the three databases). `5d705281`.
  - **ZA-732 (Medium)** a link clicked in the admin before its router was ready (one round trip after the first
    render) was an enhanced navigation, which the admin refuses (ZA-096), so it became a full page load once its fetch
    came back, after any navigation made meanwhile: the user was sent back to the page they had left (the flaky smoke
    test's section walk). Admin pages have `data-enhance-nav="false"`, and `admin-navigation.js` holds such a click and
    makes it through the router once `AdminNavigationReady` says it is ready (the latest click wins; after 10 seconds
    the browser takes it). Test: E2E `EarlyClickTests.A_click_before_the_router_is_ready_does_not_undo_a_later_navigation`.
    `0c6aec0b`.
  - **ZA-733 (Low, a test)** `AccountMenuTests`' sign-out step went to `/admin` before the sign-out had landed. It
    waits for `/`. Fixed by reasoning: the race cannot be shown failing on demand. `1fa613aa`.
  - **ZA-734 (Low)** the account menu could open away from the avatar when Radzen placed its popup late. It follows the
    open popup with observers until it closes, with no timer. Test: E2E `AccountMenuTests.ZA734_…`. `ee1c67c8`.
  - **ZA-735 (Low)** the account menu chose its ≤768 appearance item by its own script, not by the layout's breakpoint.
    `UserProfile.Narrow` comes from `SectionLayout`'s media query. Test: `P2ReviewFixesTests.ZA735_…`. `ee1c67c8`.
  - **ZA-736 (Low)** Your account's sub line was the name being typed, not the saved one. The panel sets it from the
    stored user. Test: E2E `AccountMenuTests.ZA736_…`. `1fa613aa`.
  - **ZA-737 (Low)** Your account's success notes came with their own status role, added with the note, which a screen
    reader may not announce. Each form has an empty status region from the first render, and the note goes into it;
    refusals stay alerts. Test: E2E `AccountMenuTests.ZA737_…`. `1fa613aa`.
  - **ZA-738 (Low)** found in the fix pass: the side panels' script is imported as the layout first renders, so a row's
    "…" focused before it came was never seen, and the first panel opened from that menu left the focus on the page
    when it closed. The script starts from the element that has the focus and falls back to the menu button still
    open. Test: E2E `TreeActionsTests.ZA738_…`. `30607479`.
  - **ZA-739 (Low, the test harness)** Playwright .NET's `WaitForURLAsync` reads the address and then listens for the
    next navigation, so a navigation that landed in between was missed and the test waited out 20 s on a page already
    there (the intermittent `SmokeTests` and `SectionNavActionsTests` timeouts). The new `AdminPage.WaitForUrlAsync`
    listens first and polls; all 19 uses moved to it, and `Docs/Standards.md` says to use it. ZA-732's code was
    checked over about 1,500 pages: `ready()` never skipped, no fall-back load. Test:
    `SmokeTests.Waiting_for_an_address_sees_a_navigation_that_lands_as_it_starts` (failed 4 times in 4 with
    Playwright's wait). `eee7c2bc`.
  - **ZA-740 (Medium)** a side panel's focus and Escape handling came only by calls from the server after its render,
    and calls made while the panels' script was still loading were dropped: an Escape right after a panel appeared
    was lost, a panel opened from a Radzen menu had its focus pulled back to the menu's button, and a panel opened
    while the admin was loading had no opener (the focus went to the page on close) or no Escape at all. The script
    takes the panel as soon as it is drawn, and the calls wait for the script instead of being dropped. Tests: E2E
    `SidePanelTests.ZA740_Escape_as_soon_as_the_panel_is_drawn_closes_it`,
    `SidePanelTests.ZA740_a_panel_opened_before_its_script_came_still_takes_the_focus_and_Escape`,
    `TreeActionsTests.ZA740_Escape_as_soon_as_a_menu_s_panel_is_drawn_closes_it`,
    `AccountMenuTests.ZA740_Escape_as_soon_as_Your_account_is_drawn_closes_it` (all failed before). `c79d74e5`.
  - **ZA-741 (Low, a test tool)** since P0 the snapshot suite's keyboard walk listed every data grid's
    `div.rz-data-grid-data` as a stop with no focus indicator, but Radzen rings the grid's box through
    `:focus-within` (`DataGridKeyboardTests.ZA652_…` checks it). The walk compares the parent's outline and shadow
    too; 64 walks give "no indicator 0". `6343ccf3`.
  - **ZA-742 (Low)** at 768px and below a footer's buttons (`AdminFooterActions`, a side panel's and a page's) kept
    the desktop's 36px, under the 44px target the mock-ups draw (guide §10). Every footer button is 44px tall there,
    an icon-only one and the split button's arrow 44px wide too. Tests: E2E
    `SidePanelTests.ZA742_a_panel_s_footer_buttons_are_44px_targets_at_768_and_below`,
    `AccountMenuTests.ZA742_the_panel_s_footer_Close_is_a_44px_target_at_390` (failed before: 36px). `94a62678`.
  - **ZA-743 (Low)** an action menu's rows (a tree's "…", the sidebar's head and captions, the account menu) were
    36px at every width: Radzen's five-class context-menu rule padded them by `--rz-menu-item-padding-block` over
    ours. `.zauber-action-menu` sets the variable: rows are 32px, and 44px at 768px and below (guide §6.13). Tests:
    E2E `TreeActionsTests.ZA743_a_menu_s_rows_are_32px_and_44px_at_768_and_below`,
    `AccountMenuTests.ZA743_the_menu_s_rows_are_32px_on_a_desktop` (failed before). `3adbffc1`.
  - **ZA-744 (Low)** Your account's cards had their first field 24px down and their button 20px from the foot, where
    `a08` draws 28px. The card body's padding gives 28px with or without the error summary. Tests: E2E
    `AccountMenuTests.ZA744_a_card_s_first_field_and_its_button_sit_28px_in_from_its_edges`,
    `AccountMenuTests.ZA744_a_refused_form_s_summary_sits_28px_below_the_card_s_head` (failed before). `17fdd495`.
  - **ZA-745 (Low)** a side panel's close "×" was a 20px icon in color-text, the title colour under the pointer, with
    the centred dialog's inset focus ring. It is drawn as Back is: an 18px icon in color-text-secondary, the hover
    fill, the one ring outside it. Tests: E2E `SidePanelTests.ZA745_the_close_is_drawn_as_Back_is`, Components
    `MockupPairColourTests.ZA745_…` (failed before). `488bc7ca`.
  - **ZA-746 (Medium)** an outlined (secondary) button's edge was Radzen's divider colour in light (1.25:1 on the
    surface) and a 1.7:1 grey in dark, under WCAG 1.4.11's 3:1: Radzen's four-class
    `.rz-variant-outlined.rz-base.rz-shade-default` beat the theme's three-class rule. A four-class rule draws it in
    color-border-control (3.45:1 light, 3.67:1 dark), as the inputs beside it; the mock-ups' lighter edge came from
    the same cascade (RV-99). Tests: E2E `ThemeTests.ZA746_an_outlined_button_s_edge_is_the_control_border_in_both_themes`,
    Components `MockupPairColourTests.ZA746_…` (failed before). `29b56568`.
  - **ZA-747 (Medium)** keys a control's own script handled, attached an import and a round trip after the control was
    drawn, were lost when pressed before it came: a tree's Menu key and Shift+F10 opened nothing and a row's "…"
    opened its menu in the window's corner; the avatar's and the Actions button's arrow keys did nothing; Enter in a
    content type's Reorder sort order box sent the form and saved the whole type. `admin-accessibility.js`, in the
    page before the admin is drawn, takes those keys from the first render; a menu opened that early waits for its
    script to place it. Tests: E2E `TreeKeyboardTests.ZA747_the_menu_key_works_before_the_tree_s_script_came`,
    `TreeActionsTests.ZA747_a_row_s_menu_pressed_before_the_tree_s_script_came_opens_below_its_button`,
    `AccountMenuTests.ZA747_the_avatar_s_keys_work_before_its_script_came`,
    `ContentActionsMenuTests.ZA747_the_Actions_button_s_keys_work_before_its_script_came`,
    `ContentTypeReorderTests.ZA747_Enter_in_a_sort_order_box_before_the_view_s_script_came_does_not_save_the_type`
    (all failed before; each holds the script with `HeldScript`). `255bf4c4`, `87f0bad5`, `2ee03e99`.
  - **ZA-748 (Low)** Radzen's confirm (until R3.9's own) drew Cancel as Base + Filled in Radzen's `--rz-base` and
    `--rz-on-base`, which are not tokens, and both its buttons were 36px at 768px and below. Cancel is drawn as a
    secondary button (guide §6.6) and both are 44px targets there. Tests: E2E `ThemeTests.ZA748_…` (C05 at 390, 768
    and 1440, both themes), Components `MockupPairColourTests.ZA748_…` (failed before). `8d4709e4`.
  - **ZA-749 (Low)** the theme's Secondary rule set its text to color-text-title, which never applied: Radzen's
    four-class rule set `--rz-text-color`. The text is set on the four-class rule as color-text, as the mock-ups draw
    it. Test: Components `MockupPairColourTests.ZA749_the_outlined_text_is_set_where_it_outranks_radzen_s_rule`
    (failed before). `8d4709e4`.
  - **ZA-750 (Low)** an action menu's rows were 12px in from their sides (the theme's `--rz-menu-item-padding-inline`)
    where the mock-ups' are 10px. Test: E2E `TreeActionsTests.ZA750_a_menu_s_rows_are_10px_in_from_their_sides`
    (failed before: 12px). `3024feee`.
  - **ZA-751 (Medium)** the Image Cropper's key defaults were its script's, an import and a round trip after the
    cropper was drawn: before it came, an arrow or +/- key on the focal point or a crop's area also scrolled the page
    or the side panel, and Escape on a crop's area closed the side panel it was in (a Media Picker pick's crops, a
    block) instead of only ending its editing. `admin-accessibility.js` takes those defaults from the first render, in
    the capture phase (before the panel's own listener on its dialog); the module keeps the pointer handling. Test:
    E2E `ImageCropperTests.ZA751_the_cropper_s_keys_never_scroll_or_close_its_panel_before_its_script_came` (makes
    its own type, page and image and removes them, in `TreeDataChangesCollection`; failed before: the page scrolled
    40px, and Escape closed the panel). `3c7fedd2`.
- **UI programme P2 part 1 (2026-12-01, R3.1, the one side-panel shell; R2.1–R2.4 and R2.13, the header, landmarks
  and a skip link, the sidebar's frame and the drawer; the status colours from the P1 review; on `ui-int`, to be
  fast-forwarded into `rework-2026`; L-10).** Not an audit run. The account in `Docs/ui-ux/UI-UX-GUIDE.md` §17, the
  decisions (RV-62–RV-81) in `Docs/ui-ux/ROADMAP.md`, the release notes in `Docs/Roadmap.md` ("UI redesign P2"). Each
  finding below has a regression test. Tests: the full suite on `ui-int` at `dfdacf97` (SQLite, PostgreSQL and SQL
  Server), 3288 tests: 3259 passed, 29 skipped (the 27 gated snapshot screens and the two ZA-472 tests), 0 failed;
  release build 0 warnings; ZA-714's tests came after it and pass on PostgreSQL and SQL Server. Recorded: ZA-713
  (Low, R8.2). ZA-702…ZA-705 are held by P2b, the trees part.
  - **ZA-657 (Low)** the header's section links stacked in rows at 390. At 768 and below the header is the menu button,
    the logo's star, the section's name and the tools, and the sections move to the drawer (R2.4). Test: E2E
    `MobileShellTests`. `d11814e7`.
  - **ZA-706 (Medium)** found in the P1 markup review: the warning and info toasts kept Radzen's white on the fill
    (warning 4.24:1 light, 1.82:1 dark), and so did the version comparison's "Modified" badge. Every toast kind is
    `color-surface-raised` with its on-tint text and the semantic icon; status badges are the tint (`Shade.Lighter`,
    guide §6.11). Tests: `StatusColourContrastTests.ZA706_…` (two). `dfdacf97`.
  - **ZA-707 (Low)** a block's "Unpublished" badge was the warning darkened under white text, 3.2:1 in dark. It is
    `color-warning-tint` with `color-on-warning-tint`. Test: `StatusColourContrastTests.ZA707_…`. `dfdacf97`.
  - **ZA-708 (Low)** the redirect panel's regex101 link was the accent fill (`rz-color-primary`), 3.43:1 in dark. It is
    `rz-link`, the link colour. Tests: `StatusColourContrastTests.ZA708_…`, `AdminScreensLayoutTests.ZA542_…`.
    `dfdacf97`.
  - **ZA-709 (Low)** the note settings' icon chooser had its own frame in Radzen's base-300 grey, 1.43:1 (a control's
    boundary needs 3:1). It is the one icon chooser (`zauber-type-icon zauber-icon-chooser`). Test:
    `StatusColourContrastTests.ZA709_…`. `dfdacf97`.
  - **ZA-710 (Medium)** found in the P1 markup review (older): the header's focus rings were the page's focus colour on
    the header's ink, about 1.5:1 in light and 2.0:1 in dark (WCAG 2.4.11, 1.4.11). Every Tab stop in the header and
    the skip link have a solid 2px `color-focus-on-dark` ring: 8.3:1 light, 6.0:1 dark. Test: E2E `HeaderTests.ZA710_…`
    (1440 and 390, both themes). `9288952c`.
  - **ZA-711 (Low)** found in the P1 markup review (older): `DynamicContentProperty` put an editor that takes no
    `ReadOnly` in a bare fieldset with `ReadOnlyFields`' class, but that class's rules are `ReadOnlyFields`' scoped CSS,
    so Radzen's switches, drop-downs and check boxes in it still took the pointer. It is a `ReadOnlyFields` now. Test:
    `ReadOnlyEditorsAndSortTests.ZA711_…`. `dfdacf97`.
  - **ZA-712 (Low)** found building R3.1 (older): `BlazoredModalInstance.SetTitle` never showed the new title (the focus
    trap drew the panel once, the next stack change put the old title back, and a panel opened without a title stayed
    unnamed). Test: `SidePanelShellTests.ZA712_SetTitle_shows_the_new_title_and_the_panels_over_it_follow` (named in
    `5eccfad3`). `9777a182`, `87662e75`.
  - **ZA-714 (Low)** found after the P2 integration run: `TestSite.CreateAsync` made the PostgreSQL or SQL Server
    database first, then built, migrated and seeded. When any of those threw (the eight SQL Server migrations that
    timed out in the P1 review, ZA-700), the test never got a site to dispose and the database stayed on the server:
    eight were left on the local SQL Server. The start disposes what it made (the app, the database and the content
    root) and rethrows its own exception. Test: `TestContainersTests.ZA714_…` on PostgreSQL and SQL Server; both
    failed with the clean-up taken out. `f92c5a0c`.
- **UI programme P0 and P1 (2026-12-01, the admin E2E harness and the "before" set; the theme, the copy pass, the
  admin's folders on the tokens, Tailwind out and the guard with no allow-list, D505–D507; on `ui-int`, to be
  fast-forwarded into `rework-2026`; L-9, L-10).** Not an audit run. The account in `Docs/ui-ux/UI-UX-GUIDE.md` §17,
  the plan in `Docs/ui-ux/ROADMAP.md`. P0's baseline recorded the trees' and grids' Tab traps (ZA-651, ZA-652) and the
  axe failures (ZA-653, ZA-654, ZA-666); the P1 re-snap (`C:/Projects/ZauberCMS-artifacts/after-p1`, pairs in
  `pairs-p1`) and its review found ZA-686 and ZA-692…ZA-698. Each finding below has a regression test. Tests: the
  final P1 run on SQLite, PostgreSQL and SQL Server (`51a11385`), 3189 passed, 27 skipped (the 25 gated snapshot
  tests and two already skipped), 0 failed; its review found ZA-699…ZA-701, below. Axe
  after P1, 25 screens, both themes, 390 and 1440: only `label-content-name-mismatch` (ZA-654). Open: ZA-651 and ZA-657
  (P2), ZA-654 (R3.18).
  - **ZA-650 (Medium)** the content and media pickers allowed any type only when the setting was null, so a list with
    every box unticked (stored empty) refused every pick. No types ticked means any type (`PickerTypeFilter`, RV-49).
    Test: `PickerTypeFilterTests.ZA650_…`. `d762d3c5`.
  - **ZA-652 (Medium)** Tab and Shift+Tab did nothing on an admin data grid or on a link or button in its cells: Radzen's
    grid prevents the key's default, and no parameter turns that off (WCAG 2.1.2). `admin-accessibility.js` moves the
    focus to the next stop (the previous with Shift) when a Tab in a grid was stopped. Test: E2E
    `DataGridKeyboardTests.ZA652_…` (seven grids, both ways; it failed on all seven). `4ab4b595`, `6f536565`.
  - **ZA-653 (Low)** the type editor's editor chip sat on `--rz-base-200` under its text, so axe colour contrast failed
    on it in dark (F02). It sits on `color-surface-alt`, its name in `color-text` and its alias in
    `color-text-secondary` (`PropertyEditor.razor`). Test: `PropertyChipContrastTests.ZA653_…`. `285a7d90`.
  - **ZA-655 (Medium)** at 390 the media item's Update tab was blank: the file and the fields were one row that never
    wrapped. They stack at 768 and below (`UpdateMediaForm.razor.css`). Test: `MediaItemNarrowLayoutTests.ZA655_…`.
    `e313cabc`.
  - **ZA-656 (Low)** at 390 a block row wrapped its label one letter a line. The label is one line with an ellipsis, and
    below 768 the buttons wrap under it (`BlockListItem`). Test: `BlockListKeyboardTests.ZA656_…`. `12f3da51`.
  - **ZA-658 (Low)** the content dashboard was two columns at every width. One column on a phone, two from 768 (guide
    §7.7). Test: `ContentDashboardLayoutTests.ZA658_…`. `36410904`.
  - **ZA-659 (Low)** the code editor set its height with a page-wide `<style>` rule, so two code editors on one page both
    took the last one's height. The height is a custom property on the editor's own box. Test:
    `CodeEditorHeightTests.ZA659_…`. `5745251e`.
  - **ZA-660 (Low)** the block list's add button was placed with a position written in the admin's language ("120,5px"
    in French or German), so it did not follow the pointer. Written the invariant way, as D244. Test:
    `BlockListDropZoneTests.ZA660_…`. `25816182`.
  - **ZA-665 (Low)** creating a SQL Server test database timed out at ADO.NET's default 30 seconds on a busy machine,
    failing a test before it started. Create and drop wait three minutes (`TestContainers`). Tests:
    `TestContainersTests.ZA665_…` (two). `35eba0d2`.
  - **ZA-666 (Medium)** `build_tokens.py` wrote the ramp's step 200 in both mode blocks as well as the map's
    `color-divider`; the dark block's selector won, so dark `--rz-base-200` was a light grey: Radzen's hairlines, the
    alert fill, and white text at 1.5:1 on the type editor's cards. A ramp step the map sets is left to the map (guide
    §4.2). Test: `ThemeGuardTests.ZA666_…`. `4db093bf`.
  - **ZA-667 (Medium)** on the Standard theme, text under 4.5:1 in dark on 20 screens: the header's current section, text
    and outlined buttons coloured with the fill, the sign-in card's link. They take the text tokens. Test: E2E
    `ThemeTests.ZA667_…` (axe colour contrast on six screens, both themes). `b3c45a1d`.
  - **ZA-668 (Low)** Radzen Standard's body picture, a decorative blob, showed behind the admin and the sign-in card. The
    layer's body rule uses the `background` shorthand. Test: E2E `ThemeTests.ZA668_…`. `78a8b419`.
  - **ZA-669 (Low)** the block list's insert point was 12px high (axe `target-size`, WCAG 2.5.8, D01 at 390). It is
    `space-6` high, `size-touch-target` at 768 and below. Test: `BlockListDropZoneTests.ZA669_…`. `98a6b307`.
  - **ZA-670 (Low)** four icons used Radzen's `IconStyle.Light`, about 1.1:1 on white (the "last updated" clocks and the
    alias locks). They are the muted icon, hidden from screen readers, and the guard refuses `IconStyle.Light`. Test:
    `AdminTypographyComponentsTests.ZA670_…`. `964f0413`, `6af8ad01`.
  - **ZA-684 (Low)** a tree's "Show more" row was the accent fill's colour, 3.43:1 on the dark sidebar. It is
    `color-accent-text`. Test: `TreeShowMoreContrastTests.ZA684_…` (measured from `tokens.json`; 3.43:1 before).
    `208edafe` (the rule), `b764505a` (the test).
  - **ZA-685 (Low)** the audit log's, a page's versions' and Culture and domains' grids had no accessible name. Every
    admin grid sets Radzen's own `AriaLabel`, written on its `role="grid"` part; `data-zauber-grid-label` and the
    script that copied it are gone. Tests: `ListDeleteAndOpenTests.ZA685_…` (every grid named) and the Languages
    render; E2E `DataGridKeyboardTests` checks each grid's name (it failed on the audit log). `a67e0e58`.
  - **ZA-686 (Low)** a draft page's italic name in the tree lost the top of its last letter to the ellipsis box. An
    italic name keeps a `space-1` step at its end. Test: `ResnapRegressionTests.ZA686_…`. `3afbcbaf`.
  - **ZA-692 (Medium)** an off switch's track was `--rz-base-200` in light (1.26:1 on the card) and `--rz-base-600` in
    dark (1.9:1), under WCAG 1.4.11's 3:1. `--rz-switch-background-color` is `color-border-control`: 3.45:1 light,
    3.67:1 dark. A departure from the mock-ups, in its own commit (RV-58). Test: `ThemeGuardTests.ZA692_…`. `7003736d`.
  - **ZA-693 (Low)** with `--rz-layout-body-padding` at 0 for P3's workspace, every page sat flush against the header,
    the sidebar and the window, and a tab's first field on the tab bar. The body is padded `space-4` until P3 (RV-59).
    Test: `ResnapRegressionTests.ZA693_…`. `93af9bc1`.
  - **ZA-694 (Low)** at 390 the header's two groups both shrank, pushing the appearance toggle and the account menu off
    the window. The right group keeps its width. Test: `ResnapRegressionTests.ZA694_…`. `3d578aa8`.
  - **ZA-695 (Low)** at 390 the content footer's breadcrumb was squeezed to a letter (axe `target-size` on C02–C06). It
    is left out at 768 and below; a block panel's Published switch in the same place stays (RV-60). Test:
    `ResnapRegressionTests.ZA695_…`. `1d592200`, `109bab4b`.
  - **ZA-696 (Low)** at 768 a grid's sticky header (z-index 2) drew over the sticky footer's Save buttons. New token
    `z-sticky` (5) for the footer. Test: `ResnapRegressionTests.ZA696_…`. `e389844a`.
  - **ZA-697 (Low)** the type editor's alias button under a property's name was 18px high (axe `target-size` on F02 and
    F09). It is at least 24px each way. Test: `ResnapRegressionTests.ZA697_…`. `53a7c5f3`.
  - **ZA-698 (Low)** at 390 a wrapped horizontal check box list (the role editor's sections) had touching rows: Standard
    sets its gap to 0. A `space-2` step between rows. Test: `ResnapRegressionTests.ZA698_…`. `1dd21d39`.
  - **ZA-699 (Medium)** found in the P1 review: the daily property id step (ZA-688) loaded 500 drafts, filled their ids
    and wrote each draft's whole JSON back with no transaction, so a draft an editor saved in between was overwritten by
    the step's older copy, with no error. A drafts batch now reads and writes inside one repeatable-read transaction
    (the editor's save waits on SQL Server and SQLite; on PostgreSQL the batch fails and the next run carries on).
    Test: `PropertyValueIdCheckTests.ZA699_…` on all three providers (failed on all three before). `21a35d9c`.
  - **ZA-700 (Low)** found in the P1 review: ZA-665 gave a SQL Server test database's create and drop three minutes, but
    the migrations that run on it straight after kept the default 30 seconds and timed out on a busy machine (eight
    `*OnSqlServer` tests in the review's run). The test site's connection string sets the same Command Timeout. Test:
    `TestContainersTests.ZA700_…`. `8598a7ee`.
  - **ZA-701 (Low)** found while fixing ZA-699: the test `CommandCounter` matched the site by its connection string as
    text, and EF Core's SQL Server provider adds an `Application Name`, so on SQL Server it counted nothing and the
    SQL Server runs of `ZA690_…` and `ZA691_…` (which assert no such command) passed for nothing. It compares the
    strings by their keys without that one, and its `Seen` count lets those tests show they counted the site's
    commands. Tests: `ZA690_…`, `ZA691_…` and `ZA699_…` on SQL Server. `748d60eb`.
- **UI programme PB (2026-12-01, the composition and element-type fixes RB.1–RB.7 and three review rounds; on `ui-int`,
  to be fast-forwarded into `rework-2026`; L-10).** Not an audit run. Release notes in `Docs/Roadmap.md`, the rules in
  `Docs/Services.md`, the account in `Docs/ui-ux/UI-UX-GUIDE.md` §17. Each finding below has a regression test that
  failed (or did not compile) before its fix; "× the three databases" is SQLite, PostgreSQL and SQL Server.
  - **ZA-661 (High)** a save turning `IsComposition` off on a composition other types use (through the API or a package
    import) deleted, with RB.5, every using type's values of its properties. The type save refuses it
    (`content_compositionInUseStaysOne`). Test: `CompositionRulesTests.ZA661_…`. `2dd31cc3`.
  - **ZA-662 (High)** types have no concurrency check, so a type page opened before someone added a property, saved after
    editors had filled it in, took the property off and deleted its values. A save whose removals would delete content
    is refused when its copy is older than the stored `DateUpdated`; a save gives the caller's copy the stored stamp.
    Test: `CompositionRemovalTests.ZA662_…`. `7daa01f9`.
  - **ZA-663 (Medium)** a composition's alias rename renamed live values on every type, so a type that no longer used the
    composition but kept its own copy of the property had its values renamed away from its alias. The live rename
    covers only the types the drafts' rename covers. Test: `PropertyAliasRenameTests.ZA663_…`. `5a06a40f`.
  - **ZA-664 (Medium)** an element-type delete took blocks past the walk's nesting limit (data saved before the limits)
    for unreached, and deleted them. A block whose page was not walked to the end counts as that page's: the delete is
    refused and the usage counts it. Test: `ElementTypeDeleteTests.ZA664_…` (× the three databases). `98cc87d9`.
  - **ZA-671 (High)** turning `IsComposition` on for a page type dropped its stored composition ids, and RB.5 then
    deleted its pages' values of their properties. Refused while the type has compositions, pages or blocks
    (`content_typeInUseCannotBecomeComposition`). Test: `CompositionRulesTests.ZA671_…`. `022f860c`.
  - **ZA-672 (Medium)** the climb from a block to its page stopped at the nesting limit plus two, so a deeper block found
    no page and an element-type delete purged it. The climb follows `RelatedContentId` until the chain ends. Test:
    `ElementTypeDeleteTests.ZA672_…` (× the three databases). `4ac1a441`.
  - **ZA-673 (High)** with RB.5, an import over an existing type deleted the values of every property the package lacks,
    matched by alias. It is refused, with the counts in its result, unless `ImportContentTypeParameters.AllowRemovals`
    is set (RV-50; RV-51: a new public type and an `IContentService` overload with a default implementation). Test:
    `ContentTypeImportExportTests.ZA673_…`. `b55b19f8`.
  - **ZA-674 (Medium)** element-type usage and delete ran one `LIKE` scan per unreached block and one load per level per
    page, once per element type. Values are found 50 blocks a query, pages are walked 100 at a time
    (`NestedContentTree.WalkManyAsync`), every element type in one pass. Test: `ContentTypeUsageTests.ZA674_…` (108
    commands before, at most 40 after). `eb8d9a9a`.
  - **ZA-675 (High)** compositions stored without `IsFromComposition` had their properties taken for the type's own, so
    unticking one kept its values and the dry run counted nothing: ownership is by membership (`TabPropertyOrder`, the
    type save). That fix then left out a type's own property whenever any composition on the site had one with its id,
    so a plain rename deleted its values on every page: the set is the compositions the type had or has. Tests:
    `CompositionRemovalTests.ZA675_…`, `TabPropertyOrderTests.ZA675_…`, `CompositionRulesTests.ZA675_…`. `2cce18ed`,
    `9da9ad61`.
  - **ZA-676 (Medium)** a value set by alias only (no property id) was never renamed (RB.2) or removed (RB.5). The page
    or block save fills the id from the alias. Test: `PropertyAliasRenameTests.ZA676_…`. `a3ee92e4`.
  - **ZA-677 (Low)** RB.5's keep-walk used the old definition, so a block only a removed value held, below a block that
    stays, was kept as an orphan and not counted. The walk leaves out the removed properties. Test:
    `CompositionRemovalTests.ZA677_…`. `bb72c1fd`.
  - **ZA-678 (Low)** a type Move from the tree moved `DateUpdated`, so a type page left open was refused as an outdated
    copy (ZA-662) on its next removal. A save that changes only the parent keeps the stamp. Test:
    `CompositionRemovalTests.ZA678_…` (× the three databases). `09a9dbc6`.
  - **ZA-679 (Low)** the removal dry run (`ImpactOnly`) changed the caller's type as a save does and logged as a save.
    It works on a copy and logs at Debug as a dry run. Test: `CompositionRemovalTests.ZA679_…`. `102f926b`.
  - **ZA-680 (Medium)** the import's dry run and its save were two steps, so a value filled in between them was deleted
    with `AllowRemovals` off. The save refuses from what it staged itself. Test: `ContentTypeImportExportTests.ZA680_…`.
    `c46ad55d`.
  - **ZA-681 (Medium)** values naming an unreached block were matched case-sensitively on PostgreSQL and SQLite, and with
    `Ordinal` in memory, so a value holding the block's id in upper case did not hold it and the block was purged.
    Matched ignoring case, the ids as parameters. Test: `ElementTypeDeleteTests.ZA681_…` (× the three databases).
    `b94f249c`.
  - **ZA-682 (Medium)** on large sites the climb kept a set of passed items per starting block, and `WalkManyAsync` kept
    every block's node with its values for a hundred pages. The climb counts steps; the walk keeps ids. Tests:
    `ContentTypeUsageTests.ZA682_…`, `ElementTypeDeleteTests.ZA682_…` (× the three databases). `4f528157`.
  - **ZA-683 (Medium)** values stored with no property id got one only on their page's next save, so a rename or a
    removal missed them. A one-off data step in the daily clean-up (`PropertyValueIdCheck`, as D290's) fills them once
    per site (`GlobalData` row `ZauberPropertyValueIdsFilled`). Test: `PropertyValueIdCheckTests.ZA683_…` (× the three
    databases). `0243eca7`.
  - **ZA-687 (Medium)** that step loaded every such value as tracked rows and saved them in one transaction (lock
    escalation on SQL Server). It saves 500 values at a time, with its progress in its `GlobalData` row. Test:
    `PropertyValueIdCheckTests.ZA687_…` (× the three databases). `2343c060`.
  - **ZA-688 (Medium)** that step skipped pending drafts, so a draft's value with no property id was missed by renames
    and removals and came back on publish. It fills drafts too, 500 at a time. Test: `PropertyValueIdCheckTests.ZA688_…`
    (× the three databases). `ba558161`.
  - **ZA-689 (Low)** the climb ended a looped chain only once its steps passed the rows read, so the cost was the rows
    times the looped starts. Each start keeps Brent's cycle check. Test: `ContentTypeUsageTests.ZA689_…`. `5738df36`.
  - **ZA-690 (Low)** the type save staged its renames and removals, reading values, drafts and blocks, before it opened
    its transaction. It opens the transaction first. Test: `CompositionRemovalTests.ZA690_…` (× the three databases).
    `e3d40138`.
  - **ZA-691 (Low)** the holder lookup wrapped the value in `LOWER()` once per term. It looks for each id written in
    lower and upper case, with no `LOWER()`. Test: `ElementTypeDeleteTests.ZA691_…` (× the three databases). `3aa1033a`.
- **Installer, existing site (2026-11-29, D500, `ada1c299` on `rework-2026`).** Not an audit run. A database that
  already has pages asks only for the administrator. How it works: [Installer.md](../Docs/Installer.md). The
  installer suite passed, 132 tests, 0 skipped, on SQLite, SQL Server LocalDB and PostgreSQL. Release build 0
  warnings. No new finding. ZA-472 stays the only open finding.
- **Roadmap Phase 10ui-3 (2026-11-29, the owner's final UI check, D400–D406; `doublecheck` and `/audit changed` over
  7df8775c+wt on branch `phase-10ui-3`).** Release notes and the full account in the Roadmap's "Phase 10ui-3".
  Build PASS · Warnings: 0 · Tests: 2836 (2834 pass, 2 skipped: the ZA-472 tests), SQLite, SQL Server (LocalDB),
  PostgreSQL and Redis · template smoke test passes · the browser walk (Playwright, both themes, three widths, the
  keyboard, axe-core 4.10) on a scratch copy of the sample database, the installer creating the administrator, and
  the empty-database installer, port 5640. No new finding. ZA-472 stays open (Radzen, Phase 12, D341).
  - **ZA-519, ZA-581, ZA-593 (Medium)** Radzen material's colours fail WCAG AA. The admin and the account layout load
    the WCAG themes (D400). A light warning title and a dark error title still failed; their text is a `color-mix` of
    the severity and the text colour (warning 30%, danger 50%). The dark input border, which Radzen 13.3's WCAG file
    does not set, is 70% of the text colour toward the page. Measured in the browser, both themes: every severity at
    least 4.5:1, input borders at least 3:1.
  - **ZP-210** adopted and built (D401): `--rz-link-color` is the primary colour.
  - **ZA-525, ZA-534 (Low)** fixed colours in `Tailwind/input.css` are theme tokens, `admin.css` rebuilt, and the
    guard reads that file (D402).
  - **ZA-532 (Low)** the side panel's close control is a Material icon at `zauber-icon-sm`, still named Close (D403).
  - **ZA-533 (Low)** Save's busy text is `general_save` (D404). Test: `AdminTypographyComponentsTests.ZA533_…`.
  - **ZA-580 (Low)** the media folder grid names itself and each row (D405). `ListDeleteAndOpenTests` no longer
    exempts it.
  - **D406** the known-offenders list stays empty.
- **Roadmap Phase 10ui-2j (2026-11-29, sitemap files, Global Settings' own fields, members-only pages out of the
  sitemap, a deleted element type on restore, D480–D484; `doublecheck` and `/audit changed` over 71cacacc+wt on
  branch `phase-10ui-2j`).** Release notes and the full account in the Roadmap's "Phase 10ui-2j".
  Build PASS · Warnings: 0 · Tests: 2829 (2827 pass, 2 skipped: the ZA-472 tests), SQLite, SQL Server (LocalDB), PostgreSQL and
  Redis · template smoke test passes · the browser on Global Settings (a scratch copy of the sample database, the
  installer, port 5720).
  - **ZA-600 (Low)** a sitemap file in the web root at build time became a static web asset and answered 200 with an
    empty body after the generator removed it, and a publish shipped it. `ZauberCMS.targets` excludes a top-level
    `wwwroot/*.xml` the project did not name (D480). Tests: the template smoke script (not published, not an
    endpoint, served when written at run time, 404 with a page once removed; a named xml stays).
  - **ZA-601 (Low)** Global Settings saved the copy it loaded, undoing a language culture change or another admin's
    save. Only the fields the page changed are copied onto the stored settings (D481). Test:
    `GlobalSettingsSaveTests.ZA601_two_saves_from_one_loaded_copy_…`.
  - **ZA-602 (Low)** a page restricted to members was listed in the public sitemap. A page with roles of its own or
    under an ancestor is left out (D482). Test: `SitemapFilesTests.ZA602_…` (× the three databases).
  - **ZA-603 (Low)** restoring a version whose block's element type was deleted failed on the foreign key. The block,
    and a block inside it, is left out and its id is taken out of the block-list value, with a warning (D483). Test:
    `ContentLanguageTests.ZA603_…` (× the three databases).
  - **ZP-290** adopted and built (D484): the generator reads the stored list's `DateUpdated` every two minutes.
    Test: `SitemapFilesTests.ZP290_…` (× the three databases).
- **Roadmap Phase 10ui-2k (2026-11-29, the tag editor sorts by keyboard, read-only property text can be copied, D490,
  D491; `doublecheck` and `/audit changed` over the phase's diff on branch `phase-10ui-2k`).** Release notes and the
  full account in the Roadmap's "Phase 10ui-2k". A read of the diff, and the browser walk (both themes, the keyboard,
  axe where it ran) on a scratch copy of the sample database, port 5730. Build PASS · Warnings: 0 · Tests: 2821 (2819 pass, 2 skipped: the ZA-472 tests), SQLite, SQL Server (LocalDB), PostgreSQL and Redis.
  - **ZA-611 (Medium)** the tag editor's sort was drag-only: Up and Down per row, named with the tag, the focus kept,
    a polite status, through `SortRows<TItem>` (`ItemContent` is the name box and the remove). A move is saved at
    once, as a drag already was. Test: `ReadOnlyEditorsAndSortTests.ZA611_…`. The browser: keyboard Up and Down.
  - **ZA-640 (Low)** renaming a tag saved sort order 0, the parameter's default, so a move's order was lost on the next
    load. The rename sends the tag's sort order. Test: `ZA640_…`.
  - **ZA-612 (Medium)** a binned page's property text could not be selected, because the tab's disabled fieldset
    disables a read-only box. The content and media pages pass `ReadOnlyFields.DisableNativeControls="false"`; an
    editor that declares `ReadOnly` keeps its text `readonly` and copyable, and `ValueChanged` is still dropped. An
    editor that does not declare it is in its own disabled fieldset. Test: `ZA612_…`. The browser: a binned page's
    text selected, both themes.

- **Roadmap Phase 10ui-2h (2026-11-29, read-only property editors, the navigation Sort by keyboard, sort by name or
  date, the Editors and Media panels as forms, D460–D465; `doublecheck` and `/audit changed` over 2e0a607c+wt on
  branch `phase-10ui-2h`).** Release notes and the full account in the Roadmap's "Phase 10ui-2h". The builder's
  browser walk (Playwright, both themes, the keyboard, axe-core) on a scratch copy of the sample database, and a
  read of the whole diff with the audit lenses. Build PASS · Warnings: 0 · Tests: 2728 (2726 pass, 2 skipped: the ZA-472 tests), SQLite, SQL Server (LocalDB), PostgreSQL and Redis
  - **ZA-571 (Medium, as Phase 10ui-2d recorded it)** the navigation editor's Sort panel was sorted only by dragging
    (WCAG 2.1.1): Up and Down per row, named with the item, the focus kept, a polite status, through the public
    `SortRows<TItem>` that the content Sort uses too (D463). Tests: `ReadOnlyEditorsAndSortTests.ZA571_…`; the
    browser (Tab, Enter, the status, Cancel leaving the order).
  - **ZA-610 (Low, older)** the tag editor listed a tag it had just added with a new id, so the next rename or sort
    saved a second tag: after an add it reloads the tags as stored. Test: `ZA610_…`.
  - ZP-260 adopted and built (D460–D462): `IContentProperty.ReadOnly` is a default member, every built-in editor
    honours it, a read-only Block List opens its blocks to be read. Tests: `ZP260_…`.
  - ZP-281 adopted and built (D464): sort by name or by date created, handing the existing sort orders out again.
    Tests: `ZP281_…`.
  - The remainder of ZP-231 built (D465): the Editors' and Media's editing panels are forms with Cancel. Tests:
    `ZP231_…`.
  - The phase's own, found in the browser and fixed: a binned page's Block List Open was a button inside the disabled
    fieldset, so it could not be pressed. It is a link (`role="button"`). Test: `ZP260_a_read_only_block_list_…`.
    The browser, after the fix, in the dark theme: the block opens, Close, no Save.
  - Recorded, open for the next part (not Phase 12): ZA-611 (Medium) the tag editor's sort is drag-only. Fix with
    `SortRows`, as D440 and D463 do. ZA-612 (Medium) a binned page's property boxes are disabled by the fieldset, so
    the text cannot be selected or copied (D461); the fieldset stays for editors written before `ReadOnly` (D460).

- **Roadmap Phase 10ui-2i (2026-11-29, restore to a chosen place, media in sort order, Delete on the trees, D470–D473;
  `doublecheck` and `/audit changed` over 2e0a607c+wt on branch `phase-10ui-2i`, beside 10ui-2g and 10ui-2h).**
  Release notes and the full account in the Roadmap's "Phase 10ui-2i". The finisher's review of the diff, and the
  browser walk (Playwright, Chromium, the dark theme, axe-core 4.10.2, the keyboard) on a scratch copy of the sample
  database: ZA-598 with two sessions (a clean content type page reloaded, a dirty one warned and kept its edits);
  Restore of a page whose parent was binned, chosen with the keyboard and saved under another page; Delete on a
  content type's Actions and on a role, with no Delete on the Admin role. Build PASS · Warnings: 0 · Tests: 2705
  (2703 pass, 2 skipped: the ZA-472 tests; 2659 at 2e0a607c), SQL Server (LocalDB), PostgreSQL and Redis. The notes'
  two guard failures were already fixed in the working commit; this run did not reproduce them.
  - **ZP-262 (adopted), D470** Restore asks where to put a page or a media item whose parent is binned or gone
    (`RestoreToPlace`; content through `SaveContentAsync`, media through `RestoreMediaParameters.ChangeParent` and
    `ParentId`). Tests: `ContentRestorePlaceTests`, `RestoreAndDeleteActionsTests`. Verified in the browser, dark
    theme, keyboard, axe.
  - **ZA-597 (Medium, as Phase 10ui-2f recorded it), D471** the media tree and a folder's list follow sort order,
    then name; a new item in a sorted folder goes last. Tests: `MediaOrderAndPlacesTests` (three databases).
  - **ZA-598 (Low, as Phase 10ui-2f recorded it), D472** the content type page reloads when the stored type changes
    and it has no unsaved edits, and warns when it has. Tests: `RestoreAndDeleteActionsTests.ZA598_…`. Verified in
    the browser with two sessions.
  - **ZP-280 (adopted), D473** Delete is a tree action for content types, roles and users; the pages' Delete buttons
    are gone; the open page leaves. Tests: `RestoreAndDeleteActionsTests.ZP280_…`. Verified in the browser, dark
    theme (the confirm names the content type; the Admin role has no Delete).
  - **ZA-620 (Medium)** a media move into its own folder, and stale paths below a move. Refused, and the paths
    rewritten. Tests: `MediaOrderAndPlacesTests`.
  - **ZA-621 (Low)** a role save was not shown in the Users tree. The page notifies after a save. Seen in the
    browser while building.
  - **ZA-622 (Medium)** deleting a content type folder that still held element types orphaned them. The delete
    refuses any child type. Tests: `ContentTypeFolderDeleteTests`. Seen in the browser before the fix.

- **Roadmap Phase 10ui-2g (2026-11-29, a language deleted meanwhile, the sitemap files and list, the Languages list's
  uses, D450–D453; `doublecheck` and `/audit changed` over ae3949aa+wt on branch `phase-10ui-2g`, beside 10ui-2d and
  10ui-2f).** Release notes and the full account in the Roadmap's "Phase 10ui-2g". The builder's browser walk
  (Playwright, both themes, 1280/1440/1920, axe-core 4.10.2, the keyboard, two tabs as two admins) on a scratch copy of
  the sample database, again after the audit's fixes; a fresh diff reviewer and a unit reviewer of the language
  service, the content save and restore and the sitemaps (read-only). Build PASS · Warnings: 0 · Tests: 2626 (2624 pass, 2 skipped: the ZA-472 tests),
  SQL Server (LocalDB), PostgreSQL and Redis; template smoke test passes.
  - **ZA-585 (Low)** a page's language set to a language deleted meanwhile, and a version restore whose block had one,
    failed with the database's message. The save refuses it, "Language not found" under the language box (D453); a
    restore keeps the block's own language. Tests: `ContentLanguageTests` (× SQLite, PostgreSQL, SQL Server; the three
    refusals seen failing without the fix); the browser (Culture & Domains open while the other tab deleted the
    language: the message under the box, the box invalid and described, the focus on it, the list re-read).
  - **ZA-586 (Low)** a deleted or renamed sitemap's file stayed and was served. The generator records the files it
    writes per server and web root and removes the ones no sitemap names, at once on the server that changed the list
    and at each run (D451). Tests: `SitemapFilesTests` (5 × the three databases); the browser (a rename: the new file
    written and the old address 404 at once; a delete: the file gone).
  - **ZA-587 (Low, older)** the Sitemaps page saved its own copy of the whole list. Each change is applied to the
    stored list (D452). Tests: `SitemapListTests`; the browser (a delete in one tab survives an edit in the other; an
    edit of a sitemap the other tab deleted is refused with its name).
  - **ZP-270** adopted and built (D450): the Languages list's Default and Used by columns, one grouped query per kind.
    Tests: `ZP270_…` on the three databases, the column text, the rendered grid; the browser (both themes, three
    widths, axe none, no new tab stop).
  - Found by the audit in the phase's own work and fixed before the commit: the sitemap name checks ran after the
    panel closed (Medium; now in the panel, `TakenFileNames`); a stale copy told "Language not found" instead of
    "changed by someone else" (test); Culture & Domains' boxes kept a deleted language; an unreadable stored list read
    as none, so the generator would have removed every file it wrote and a change saved over it (tests); the record
    saved after the file was written; a site's own file written over and later removed (test); a non-Latin name told it
    needed "a letter" (tests); one failing sitemap stopped the run; the default language's Used by wording.
  - Recorded for Phase 12: ZA-600 (a generated sitemap file built into the static web assets is served empty after its
    removal), ZA-601 (Global Settings saves its loaded copy over a change made since), ZA-602 (older: members-only pages
    in the public sitemap), ZA-603 (older: a version whose block's element type was deleted cannot be restored) (Low);
    ZP-290 proposed.
- **Roadmap Phase 10ui-2f (2026-11-29, editor and panel fixes: the Sort panel by keyboard, the Actions menu on the
  editors, every editing panel a form, D440–D445; `doublecheck` and `/audit changed` over d800898e+wt on branch
  `phase-10ui-2f`, beside 10ui-2d and 10ui-2e; merged after 10ui-2d).** Release notes and the full account in the Roadmap's "Phase 10ui-2f".
  The builder's browser walk (Playwright, both themes, axe-core 4.10.2, the keyboard on the Sort panel, the Actions
  menus and every converted panel) on a scratch copy of the sample database, again after the audit's fixes; a fresh
  diff reviewer and a unit reviewer of the screens (read-only). Build PASS · Warnings: 0 · Tests: 2578 (2576 pass, 2 skipped: the ZA-472 tests; 2533 at d800898e), SQL Server
  (LocalDB), PostgreSQL and Redis · the typography guard passes with its list empty.
  At the merge: 2659 (2657 pass, 2 skipped: the ZA-472 tests) on the same four; template smoke test passes; the content type page keeps one after-render hook for a type
  not stored (this part's; 2d's test passes with it); the typography list stays empty.
  - **ZA-546 (Medium, as Phase 10ui-2c recorded it)** the Sort panel was sorted only by dragging (WCAG 2.1.1): Up and
    Down per row, named with the item, the focus kept, a polite status; minimal sort-order writes, ties numbered on
    Save (D440). Tests: `EditorPanelFixesTests.ZA546_…`, `D440_…` (the panel by the interactive renderer, the order
    by `SortChildrenOrder`); the browser (Tab, Enter, Space, a drag, Escape with the order back as loaded).
  - **ZA-549 (Low, as Phase 10ui-2c recorded it)** a new element type, composition or folder titled "Create Content
    Type"; a role or user that is not there an empty page; the Settings start page empty when its only dashboards are
    ones the user may not open (or differ in case); the SEO checker's results not announced: D442, D444, D445. Tests:
    `ZA549_…` and `EditorPanelDiscoveryTests.ZA549_…` (`ForSectionAsync` with a dashboard for administrators only and
    one whose alias is in lower case); the browser on each.
  - **ZA-590 (Medium, older)** the content type page's Save put back the parent the type had when it was opened, so a
    Move from the tree or its Actions was undone: the Save keeps the stored parent. Test: `ZA590_…` (a guard on the
    Save); the browser (Move into a folder from Actions, then Enter in the description box: the parent stays).
  - **ZA-591 (Low, older)** Move content type moved the type to the root when Save was pressed with no folder chosen,
    and had no root choice: the current parent is passed, "Move To Root" offered. Test: `ZA591_…`; the browser.
  - **ZA-592 (Low, older)** the "does not exist" notice (ZA-453) was lost when an editor's address was opened
    directly: said and left once the page is drawn, the address replaced. Test: `ZA549_ZA592_…`; the browser (each of
    the three editors, opened directly and from inside the admin).
  - **ZA-594 (Medium, older)** Sort left out a page's unpublished children and was not offered on an unpublished page;
    the root Sort listed the 100 published root pages updated last: every child and root page, in sort order. Tests:
    `ZA594_…` (what the menus read); the browser (a draft child listed, sorted and shown in the tree's new order).
  - **ZA-595 (Medium, older)** a content type folder could be moved into itself or a folder below it, taking it and
    its types out of the Structure trees: `SaveContentTypeAsync` refuses it. Tests: `ContentTypeFolderMoveTests`.
  - **ZA-596 (Medium, older)** Culture and domains deleted a stored domain and its redirects at once, unasked: it
    asks first, by name. Test: `ZA596_…`; the browser (Cancel keeps it with the focus back on its Delete).
  - The phase's own, found by the audit and fixed: ties left after a Sort; items given out of order moved by the wrong
    row; Enter in New sitemap's list box filter saved the panel (and the content type page's list box filters saved the
    type: `admin-accessibility.js`); Change password without a one-save flag; the editors' tools in D372's look.
  - Dropped after checking: Change tab chooses on the first arrow key (Radzen 13.3's list box moves the focus; Enter
    chooses; tried in the browser with two tabs).
  - ZP-230 and ZP-231 adopted (the coordinator's decision, Umbraco parity) and built (D441, D443).
  - Recorded: ZA-593 (Medium) Radzen's notification titles below the contrast minimum; ZA-597 (Medium) a media
    folder's Sort that nothing reads; ZA-598 (Low) the content type page's Save over a change an Actions item made;
    ZP-280, ZP-281 proposed. Phase 12.

- **Roadmap Phase 10ui-2d (2026-11-29, the editor and media items of 10ui-2a and 10ui-2b, D420–D426; `doublecheck`
  and `/audit changed` over d800898e+wt on branch `phase-10ui-2d`, beside 10ui-2e and 10ui-2f; merged after 10ui-2e).**
  Release notes and the full account in the Roadmap's "Phase 10ui-2d". The builder's browser walk (Playwright, both
  themes, 1280/1440/1920, keyboard, axe-core) on a scratch copy of the sample database, a fresh diff reviewer and a
  U11–U14 unit reviewer (read-only). After the fixes: Build PASS · Warnings: 0 · Tests: 2565 (2563 pass, 2 skipped:
  the ZA-472 tests), SQL Server (LocalDB), PostgreSQL and Redis. Tests: `Editors/EditorAndMediaFixesTests` (32).
  At the merge: 2614 (2612 pass, 2 skipped: the ZA-472 tests) on the same four; template smoke test passes; the typography list stays empty; the grid, async and resx
  guards pass.
  - **ZA-531 (Medium)** the Radzen rich text editor's link dialog had unlabelled inputs: its link tool is ZauberCMS's
    panel (`InsertLink`, D420). Test: `ZA531_…` (the tool list, the HTML, a linked picture); the browser (axe clean on
    both tabs of the panel, a link added, edited by Ctrl+K in place, a picture linked).
  - **ZA-539 (Medium)** the navigation Sort panel reordered the live list: it orders a copy, asks before it is closed
    with a new order, applies it on Save (D422). Test: `ZA539_…` (four); the browser (a drag discarded, then saved).
  - **ZA-537 (Low)** a typed link's Save waited for the box to lose focus, the navigation item's messages were not
    tied to their boxes, the upload's Save was enabled with no file (D423). Test: `ZA537_…` (five); the browser.
  - **ZA-538 (Low)** the icon chooser's search was case-sensitive and drew every icon on every key (D424). Test:
    `ZA538_…`; the browser ("Home" 12 found, said; Show more by the keyboard keeps the focus).
  - **ZA-524 (Low)** a media item's page for a binned or missing id failed: a binned item (and page: the content
    editor had no read-only view) opens read-only with Restore, a missing id says so and opens the section's start
    (D421). Test: `ZA524_…` (twelve) and `D421_…`; the browser (media and content, both themes, three widths, Restore by the
    keyboard and from Actions, an item in a binned folder refused, missing ids by a link and a full load).
  - **ZP-211** built: the media item's footer breadcrumb (D425). Test: `ZP211_…` (two); the browser.
  - **ZP-261** (proposed by the audit, adopted and built with D421): the media bin's tree opens a binned item's page.
  - **ZA-570 (Low, older)** a page whose item is not stored navigated during a full page load's first draw, which
    loaded the next page in full and lost its notification (the content type page, ZA-453): it leaves after drawing.
    Test: `ZA570_…`; the browser (the notification stays on a full load).
  - **ZA-572 (High, older, reproduced)** the Radzen rich text editor wrote its stored value into the admin with
    `innerHTML`: an `<img onerror>` saved through its source view by a Content-section user ran in any
    administrator's session. The value and what is pasted are sanitised before Radzen draws them (D426). Test:
    `ZA572_…`; the browser (the stored handler ran before, not after).
  - **ZA-573 (Low, older)** the content bin's Restore said nothing when it worked or when the page was gone.
  - **ZA-574 (Low, older)** the Radzen editor's change event was not awaited.
  - **ZA-575 (Low, older)** the navigation tree's menu ran an `async void` and Delete sent the value once per level.
  - **ZA-576 (Low, older)** the upload's paste script was not caught on first render and was kept by a component gone
    while it loaded; its dispose swallowed every error.
  - **ZA-577 (Low, older)** the Radzen editor's Insert image was hidden when it was the only tool of its group. Test:
    `ZA531_link_turned_off_leaves_the_tool_out_and_insert_image_alone_still_shows`.
  - Recorded: ZA-571 (Medium, older) the navigation Sort panel is drag-only (with ZA-546); ZP-260 (a read-only
    state for property editors), ZP-262 (Restore to another place). Phase 12.

- **Roadmap Phase 10ui-2e (2026-11-29, the lists: a question before a delete, a language in use refused, a named
  control per row, D430–D433; `doublecheck` and `/audit changed` over d800898e+wt on branch `phase-10ui-2e`, beside
  10ui-2d and 10ui-2f).** Release notes and the full account in the Roadmap's "Phase 10ui-2e". The builder's browser
  walk (Playwright, both themes, 1280/1440/1920, axe-core 4.10.2, the keyboard on every list) on a scratch copy of the
  sample database, again after the audit's fixes; a fresh diff reviewer and a unit reviewer of the language service and
  the list screens (read-only). Build PASS · Warnings: 0 · Tests: 2582 (2580 pass, 2 skipped: the ZA-472 tests), SQL Server (LocalDB), PostgreSQL and Redis.
  - **ZA-548 (Medium)** deleting a language that content used failed with "SQLite Error 19: 'FOREIGN KEY constraint
    failed'". The delete refuses the default language and a language a page (the recycle bin's too) or a domain has,
    naming them, else goes with its dictionary texts and its audit row in one change (D430); `CanDeleteLanguageAsync`
    lets the page refuse without asking. Tests: `LanguageDeleteTests` (11 × SQLite, PostgreSQL, SQL Server: the
    refusals, the texts gone with their hooks run and the cache cleared, a page given the language mid-delete named,
    any other failure in words, a veto keeping all of it); the browser (German, which a page has, and the default
    language: the reason shown, nothing asked).
  - **ZA-545 (Medium)** the Languages, Dictionary, Redirects and Sitemaps lists deleted a row at once: each asks with
    the item's name (D431), the Delete named with its row, the focus to the next row's Delete. Tests:
    `ListDeleteAndOpenTests`; the browser (each question, Escape, a delete, where the focus went).
  - **ZP-232** adopted and built (D432): `GridRowName` on the lists' and dashboards' names, the grids named. Tests: the
    link and button, the rendered Languages grid, a guard over every admin grid with `RowSelect`; the browser (the
    grid's name on its `role="grid"` part, Tab, Enter and Space, Escape back to the name, a user's link).
  - Found and fixed while building: the D216 restore let the focus fall to the page when a grid drew the removed row
    away after the call (Sitemaps); the Sitemaps list now shows what is stored after a refused save; a deleted redirect
    says so.
  - Found by the audit and fixed: the delete's audit row was saved before the delete (now in the change; tests);
    **ZA-582 (Medium, older)** Culture & Domains only on published pages, so the refusal's advice could not be followed
    (on every page now; a page in the recycle bin gets its own wording; tests on the wording); **ZA-583 (Medium, older)**
    a language's culture changed in place left the default language and the cached domains and dictionary on the old
    code (D433; test `ZA583_…`); **ZA-584 (Low)** a dictionary text in a language deleted meanwhile failed the save
    half-way (left out; test `ZA584_…`); **ZA-588 (Medium, older)** the Languages, Dictionary and list view grids went
    back to page 1 with no filter after a change (`Reload()`; the browser: a delete on page 2 stays there, emptying it
    goes back to page 1); the focus loops end on a key or the pointer; `GridRowName` reads its id before the click.
  - Recorded for Phase 12: ZA-581 (Medium, older: Radzen's error notification 2.8:1, with ZA-519), ZA-580 (Media's
    folder list, 10ui-2d's screen), ZA-585 (a page's language set to a deleted one), ZA-586 (a deleted sitemap's file),
    ZA-587 (the Sitemaps page's whole-list save) (Low); ZP-270 proposed.

- **Roadmap Phase 10ui-2a (2026-11-29, consistent fonts and UI: the Content and Media screens, D370–D372;
  `doublecheck` and `/audit changed` over 41b81275+wt on branch `phase-10ui-2a`, beside 10ui-2b, 10ui-2c and 10y-3; merged after 10ui-2c).**
  Release notes and the full account in the Roadmap's "Phase 10ui-2a". The builder's browser walk (Playwright, both
  themes, 1280/1440/1920, axe-core 4.10.2, every screen in `Admin/ContentSection` and `Admin/MediaSection`, before and
  after) on a scratch copy of the sample database, a fresh diff reviewer and a Content and Media unit reviewer
  (read-only). After the fixes: Build PASS · Warnings: 0 · Tests: 2498 (2496 pass, 2 skipped: the ZA-472 tests), SQL Server (LocalDB), PostgreSQL and
  Redis. The typography guard's list 212 → 141 (both folders 0).
  At the merge: 2533 (2531 pass, 2 skipped: the ZA-472 tests) on the same four; template smoke test passes; the known-offenders list is empty and the guard passes;
  the Content and Media start pages read h1 then h2.
  - **ZA-520 (Low, older)** the unpublished pages' list (from the Content dashboard) and the media item's file address
    were plain links in the browser's blue, 1.8:1 on the dark theme's panel: `rz-link`, the theme's link colour. Test:
    `ContentMediaLayoutTests.ZA520_…`; axe clean on the Info tab in the dark theme.
  - **ZA-521 (Low, older)** a `RadzenBadge`'s `Size="BadgeSize.Small"` (no such parameter: written into the page as an
    attribute) and an `alt` on a link: removed. Test: the D371 test (no `BadgeSize` in the comparison).
  - **ZA-522 (Medium, older)** the Create Folder page, once saved, stayed a create form: saving again inserted the same
    folder a second time ("UNIQUE constraint failed", the database's text). Reproduced in the browser (a rename, a
    double click). The form edits the item it made from then on, and on its page goes to the item's own page (as the
    content editor, ZA-369). Test: `ZA522_the_create_form_saved_again_updates_the_folder_it_made_and_goes_to_its_page`
    (seen failing without the fix); the browser (a double click: one "Saved", the folder's page).
  - **ZA-523 (Low, older)** "Create Folder" in a media item's header made the folder at the root: in the folder shown,
    or beside the file shown. Test: `ZA523_…`; the browser.
  - Dropped after checking: "a second click on Save while a save runs saves again" (Radzen's button ignores a click
    while its own handler runs; a test showed one save without any guard: the double insert was ZA-522).
  - Recorded: ZA-524 (Low, older, reproduced) a media item's page for a binned or missing id fails; ZA-525 (Low,
    older) the upload drop zone's hard-coded border in `Tailwind/input.css`; ZP-210 (one link colour, with ZA-519),
    ZP-211 (a breadcrumb in the media item's footer). Phase 12.

- **Roadmap Phase 10ui-2c (2026-11-28, consistent fonts and UI: Structure, Users, Settings, SEO and the layout,
  D390–D393; `doublecheck` and `/audit changed` over 41b81275+wt on branch `phase-10ui-2c`, beside 10ui-2a, 10ui-2b
  and 10y-3; merged after 10ui-2b).** Release notes and the full account in the Roadmap's "Phase 10ui-2c". The builder's browser walk
  (Playwright, both themes, 1280/1440/1920, axe-core 4.10.2, the keyboard on the content type, role and user pages) on
  a scratch copy of the sample database; a fresh diff reviewer and a unit reviewer of the screens (read-only). Build
  PASS · Warnings: 0 · Tests: 2498 (2496 pass, 2 skipped: the ZA-472 tests), SQL Server (LocalDB), PostgreSQL and Redis · the typography guard passes with
  its list at 167 (45 lines of these folders out, 0 left in them).
  At the merge: 2526 (2524 pass, 2 skipped: the ZA-472 tests) on the same four; template smoke test passes; the typography guard passes with the list at 71 (all
  `Admin/ContentSection`); `shared_done` is used nowhere.
  - **ZA-540 (Low, older)** the Change alias panel's box had no name: `PropertyInfo` without `For`, so its label
    pointed at nothing (axe `label`, critical). `For="propertyChangeAlias"` (the id prefixed, D152). Test:
    `AdminScreensLayoutTests.ZA540_…` (seen failing); axe clean on the panel in both themes.
  - **ZA-541 (Low, older)** Blazor's unhandled-error bar (`#blazor-error-ui`) was `lightyellow` under the dark theme's
    light text, its Reload link the browser's blue: the theme's warning over its background, its text colour, the link
    in it. Test: `ZA541_…` (seen failing); the bar shown in the browser, dark theme.
  - **ZA-542 (Low, older)** the Add redirect panel's regex101 link was the browser's blue on the dark theme's panel
    (axe `color-contrast`): `rz-color-primary`. Test: `ZA542_…` (seen failing); axe clean on the panel in both themes.
  - **ZA-543 (Medium, older; the audit)** the role page: a deleted last tab that was shown left the shown index past
    the end and the header's Edit tab threw `KeyNotFoundException`; the Edit tab was missing after the load (the tabs
    indexed only while drawn). Indexed in code after the load, a delete and an add, the shown one kept among them (the
    content type page's ZA-483). Verified in the browser (tabs added and one deleted while another was shown: no error,
    the header's buttons right); UI behaviour, no rendering test of the role page.
  - **ZA-544 (Medium, older; the audit)** a Delete in the Languages, Dictionary, Redirects or Sitemaps grid also
    reached its row, which opened the edit panel of the item being deleted: the click stays with the button
    (`@onclick:stopPropagation`). Verified in the browser (no panel after Delete; a row click still opens one).
  - **ZA-547 (Low, older; the audit)** a new role's page was titled "Update Role" (tab title and h1): "Create Role".
    Verified in the browser.
  - **ZA-549 (Low, older; the audit), in part** the error bar's Dismiss is a named button (a `span` the keyboard could
    not reach) and the Redirects list is paged (it read every redirect). Test: `ZA549_…` (seen failing). The rest of
    ZA-549, and ZA-545, ZA-546, ZA-548, stay open for Phase 12 (report.md).

- **Roadmap Phase 10ui-2b (2026-11-29, the property editors, their settings panels and dialogs in the admin's type
  and theme, D380–D382, the owner's request of 2026-11-28; `doublecheck` and `/audit changed` over 41b81275+wt on
  branch `phase-10ui-2b`, beside 10ui-2a, 10ui-2c and 10y-3; merged after 10y-3).** Release notes and the full account in the Roadmap's
  "Phase 10ui-2b". The orchestrator as agent K and the browser round (Playwright, both themes, 1280/1440/1920,
  axe-core 4.10.2) on a scratch copy of the sample database with every editor on a scratch tab, a fresh diff
  reviewer, a U12/U13 unit reviewer. After the fixes: Build PASS · Warnings: 0 · Tests: 2496 (2494 pass, 2 skipped: the ZA-472 tests), SQL Server
  (LocalDB), PostgreSQL and Redis. The typography guard's Editors lines are gone (212 → 116, all `Admin/`).
  At the merge: 2519 (2517 pass, 2 skipped: the ZA-472 tests) on the same four; template smoke test passes; the typography guard passes with the list at 116; the
  removed keys are used nowhere.
  - **ZA-530 (Low, older)** Google Maps' marker had an empty title, so Google's marker was a button with no name (axe
    `aria-command-name`, serious): named by its place. Test: `EditorTypographyTests.ZA530_…`; the browser (the
    marker's `aria-label`, axe clean with the map drawn).
  - **ZA-535 (Low, older)** the navigation tree's icon set an inline weight and `dimgray` from C#, unseen by the
    guard: `zauber-icon-muted`. Test: `EditorTypographyTests.ZA535_…` (no editor sets a font or colour from code).
  - **ZA-536 (Low, older)** the checkbox list's "most allowed" line did not describe the list: it does, as the
    drop-down's. Test: `EditorsAndSeoTests.ZA536_…`; the browser (the list's `aria-describedby`).

- **Roadmap Phase 10y-3 (2026-11-28, the address follower public, ZP-180, D410; the level position read public,
  ZP-181, D411; `doublecheck` and `/audit changed` over a6cddccf+wt on branch `phase-10y-3`, beside 10z-2 and
  10ui-1; merged after 10ui-1).** Release notes and the full account in the Roadmap's "Phase 10y-3". A fresh diff reviewer and a unit
  reviewer of the trees and the level query (read-only, both finding the Medium); the builder's browser walk (port
  5650, a scratch copy of `app.db` through the installer; the docs' example compiled into the dev site, walked again
  after the fixes). Nothing Critical or High. After the fixes: Build PASS · Warnings: 0 · Tests: 2455 (2453 pass,
  2 skipped: the ZA-472 tests; 2432 before), SQL Server (LocalDB), PostgreSQL and Redis.
  At the merge: 2514 (2512 pass, 2 skipped: the ZA-472 tests) on the same four; template smoke test passes; the typography guard passes with its list unchanged at
  212; the async and grid guards pass.
  - **ZP-180 (proposed by Phase 10y-2) adopted and built (D410)**: `TreeAddressFollower` public, tidied first
    (`ShownPath`, the address unescaped, `IdAfter` and `IsPage` lenient on slashes, escapes and a node's query, a
    disposed follower's follow no longer the latest, a canceled follow logged, argument checks); Docs/AdminUI.md's
    plugin tree follows the product page shown with it, Stay included. Verified: the example's `@code` is
    `Shared/ExampleProductTree.cs` (a test keeps them the same); `ZP180_…` tests (Stay, another product, a
    navigation since, the first follow waiting for the first page, the follower's edges), the Stay, navigation-since
    and first-page ones seen failing without their part; in the browser Stay and Discard by the keyboard, links, Back,
    a far product and "Show previous"; axe-core: no violations.
  - **ZP-181 (proposed by Phase 10y-2) adopted and built (D411)**: `TreeLevelTarget.IndexOfAsync` public (`Around`
    internal); Docs/AdminUI.md shows the example tree's query on a plugin's own `DbContext`, a context per call.
    Verified: the docs' query is `Core.Tests/Shared/ExampleProductQuery.cs` (a test keeps them the same), run on
    SQLite, SQL Server and PostgreSQL on a plugin table with names that tie (every product at its pages' position, an
    archived one not in the level, four calls at once: seen failing with one context on SQL Server and PostgreSQL);
    in the browser the 1,991st product in SQLite's own order.
  - **ZA-560 (Low, found by the audit; older, D262 and Phase 10s)** a tree that matches the page shown against nodes
    it loads followed only on its first draw, before them: the recycle bins after a full page load of a binned item,
    a plugin's `GenericTree` given its nodes later. The bins follow again once their first load is in; `GenericTree`
    matches nodes it is given later or refreshes. Verified: two `ZA560_…` tests, each seen failing on the original
    file (the media bin has the content bin's code, read, not tested apart).
  - **ZA-561 (Low, found by the audit; older)** both bins subscribed to `TreeState` and `AppState` after their first
    await, so one disposed while it first loaded stayed subscribed and reloaded its level on every change: they
    subscribe first. Verified: `ZA561_…`, seen failing on the original file.
  - **ZA-562 (Low, found by the audit; older, Phase 10s tests)** two follower tests could pass without checking what
    they name (a 50 ms wait for a follow; an "is logged" test with no logger): they wait for the follow and read the
    log.
  - The phase's own edges, fixed before the commit: the docs' query on one `DbContext` (Medium); the example's first
    follow before its first page; the path helpers' contract; a canceled follow not logged; a weak disposal test.
  - No proposals.

- **Roadmap Phase 10ui-1 (2026-11-28, consistent fonts and UI: the foundation, D360–D366, the owner's request;
  `doublecheck` and `/audit changed` over 0ecb465b+wt on branch `phase-10ui-1`, beside 10y-2 and 10z-2; merged after 10z-2).** Release
  notes and the full account in the Roadmap's "Phase 10ui-1". The orchestrator as agent K and the browser round
  (Playwright, both themes, 1280/1440/1920, axe-core 4.10.2) on a scratch copy of the sample database and on a site
  with no database, a fresh diff reviewer, an installer and account unit reviewer. After the fixes: Build PASS ·
  Warnings: 0 · Tests: 2458 (all pass, none skipped; 2412 at 0ecb465b), SQL Server (LocalDB), PostgreSQL and Redis ·
  template smoke test passes.
  At the merge: 2491 (2489 pass, 2 skipped: the ZA-472 tests) on the same four; template smoke test passes; the typography guard passes on the merged tree with its
  list unchanged at 212 (10y-2 and 10z-2 add no offence).
  - **ZA-510 (Critical, older)** every side panel (the vendored modal) kept the package's white background under the
    dark theme's light text, about 1.3:1: in the theme's dialog colours now (`--rz-dialog-background-color`,
    `--rz-text-color`, its shadow and mask). Verified in the browser (Your account, Copy, Move in the dark theme:
    `#121212` with `#e0e0e0`); the typography guard keeps `Modal/` free of hard-coded colours.
  - **ZA-511 (Medium, older)** `TailwindAlert` used Tailwind's palette, pastel in the dark theme: the theme's danger,
    success, warning and info over the panel's background (`.zauber-alert`), its parameters and hidden kind kept.
    Test: `AdminTypographyComponentsTests.ZA511_…`; the SEO checker's boxes in both themes.
  - **ZA-512 (Low, older)** a panel's title was a browser-default h3 (18.7px/700, under the page's h1), and Your
    account's headings Radzen H6s, bigger than the title: the title an h2 in the page-title role, the parts
    `AdminHeading` groups (h3). Test: `UnsavedChangesTests.D362_…`; the outline in the browser.
  - **ZA-513 (Low, older)** `EditorRow`'s line `#e3e3e3`, `PickerItem`'s Tailwind border and hover, `ItemChooser`'s
    `--rz-base-100` hover (light grey under the dark theme's light text): the theme's border and hover tokens. Test:
    `ZA513_…`; the guard (Shared has no offence).
  - **ZA-514 (Low, older)** the installer's manual step: its settings boxes scroll sideways and the keyboard could not
    reach them (axe `scrollable-region-focusable`): `tabindex="0"`. Test: `InstallerMiddlewareTests.ZA514_…` (both
    variants).
  - **ZA-515 (Low, older)** `ValidationSummary role="alert"` on the account forms gave the list the alert's role, its
    items in no list (axe `listitem`): the alert round the list. Test: `ZA515_…`; axe clean on a refused log in.
  - **ZA-516 (Low, older)** External login had no layout: its message on a page with no styles. In the account layout
    now. Test: `ZA516_every_account_page_is_shown_in_the_site_s_account_layout`.
  - **ZA-517 (Low, older)** the account layout held the page at 100vh with overflow hidden, cutting off a page taller
    than the window: it scrolls. Test: in `App_links_admin_type_css_and_the_account_layout_loads_nothing_from_a_cdn`;
    the browser (a 420px window).
  - **ZA-518 (Medium, found by the audit, this phase)** the new-site page assumed the whole window and Bootstrap:
    squeezed in the account card and unreadable in the dark theme. The card's logo, h1 and text now; the guard scans it.
  - The phase's own edges (the audit): a site's own account layout's recipe (AdminUI.md), the status message's hidden
    kind by its own style (test), the guard's account definitions and Tailwind's arbitrary values (self-tests), an
    empty h1 without a title, `AdminHeading`'s helpers internal, the invalid border through Radzen's variables, a font
    download cut short not logged as an error, the installer doc; tests for the cookie message's encoding and the
    layout's theme choice.
  - Recorded: **ZA-519 (Medium)** Radzen material's contrast (Phase 12).

- **Roadmap Phase 10z-2 (2026-11-28, a move keeps every sort order it does not have to change, D350; `doublecheck` and
  `/audit changed` over 0ecb465b+wt on branch `phase-10z-2`, beside 10y-2; merged after 10y-2).** Release notes and the full account in
  the Roadmap's "Phase 10z-2". The orchestrator as agent K and the browser round (Playwright, keyboard) on a scratch copy
  of the sample database, a fresh diff reviewer, a Components unit reviewer (thousands of random sequences in a
  throwaway worktree). Nothing Critical or High, nothing older found. After the fixes: Build PASS · Warnings: 0 ·
  Tests: 2425 (all pass, none skipped; 2412 at 0ecb465b), SQL Server (LocalDB), PostgreSQL and Redis.
  At the merge: 2445 (2443 pass, 2 skipped: the ZA-472 tests) on the same four; template smoke test passes; no code conflict; the async and grid guards pass.
  - **ZP-170 built (D350)** a move writes only the sort orders it has to (Umbraco's sorter: the moved row its previous
    neighbour's + 1, those after it one more while they tie or fall below; a composition's never), opening a type and a
    delete number nothing, and a move undone gives the numbers and the list places back (`RememberedSortOrders`).
    Verified: `MinimalSortOrderTests` (13, a 400-sequence random test among them) and the rewritten
    `TabPropertyOrderTests`; in the browser on Contact Us and the "Heading & Block Content" composition by keyboard, by
    drag and by typed numbers: only the rows a move had to change were written, a move and its reverse left no
    "Discard changes?", a move not undone did, and the content page showed the saved order.
  - The phase's own edges (fixed before the commit, no ID): a number set by hand outside Reorder's box, a move back to
    the loaded order resetting a number no move wrote, Edit Tab's copy of a tab, and the random test not checking
    where a row lands.

- **Roadmap Phase 10y-2 (2026-11-28, the tree paging helper public, ZP-160, D340; ZA-472 kept for Radzen, D341;
  `doublecheck` and `/audit changed` over 7efed56b+wt on branch `phase-10y-2`, beside 10z; merged after 10z).** Release notes, the
  Radzen report and the full account in the Roadmap's "Phase 10y-2". A fresh diff reviewer and a unit reviewer of the
  trees (read-only), each then verifying the other's fixed finding; the builder's browser walks (a headless Chromium of
  its own, port 5570, a scratch copy of 10y's database; the docs' example compiled into the dev site). Nothing
  Critical, High or Medium. After the fixes: Build PASS · Warnings: 0 · Tests: 2414 (2412 pass, 2 skipped: the
  ZA-472 tests; 2394 before), SQL Server (LocalDB), PostgreSQL and Redis.
  At the merge: 2432 (2430 pass, 2 skipped: the ZA-472 tests) on the same four; template smoke test passes; the public types are 10z's and these; the async and grid
  guards pass.
  - **ZP-160 (proposed by Phase 10y) adopted and built (D340)**: `TreeLevelPages`, `TreeLevelRequest` and
    `TreeLevelChange` public, tidied first; the standard template marks stubs and branches; Docs/AdminUI.md "Tree
    data" shows a plugin's product tree. Verified: the example's `@code` is `Shared/ExampleProductTree.cs` (a test
    keeps them the same) and eight `ZP160_…` tests; in the browser the example, compiled from the docs into the dev
    site, paged and followed the product shown by address, link, Back, mouse and keyboard; axe-core: no violations.
  - **ZA-472 (Low, Radzen) stays open (D341)**: Radzen 13.3.0, 13.4.0 and master have the same tree code; no public
    API, no robust script. Two `ZA472_…` tests describe the right behaviour, seen failing on 13.3.0, skipped.
  - **ZA-490 (Low, found by the audit; older, Phase 10y)** a reveal a navigation cut short left its level marked, so
    going back to the item, or to another page under the same node, brought nothing in: the reveal goes on while its
    node is on the way to the page shown and takes its mark off when it is not. Verified: two `ZA490_…` tests, seen
    failing without the fix; confirmed by the reviewer that did not find it.
  - **ZA-491 (Low, found by the audit; older, D26 and Phase 10y)** two loads on one tree level at once could lose or
    undo one (the top level drawn from a copy; a reveal replacing rows a load had filled; a reveal giving up when a
    click took its row): the trees draw each level's own list, the helper re-checks and looks again. Verified: three
    `ZA491_…` tests (the content tree's on the original file), seen failing without the fix; in the browser both rows
    of the example clicked at once gave 302 rows in order; confirmed by the other reviewer.
  - **ZA-492 (Low, found by the verifier; older, D26, plugins only)** a tree given its top level by its caller kept
    stale levels in its open nodes after a reload: it is drawn anew. Verified: `ZA492_…`, seen failing without the fix.
  - The phase's own edges, fixed before the commit: the example's selection with no product, its scroll, its races;
    the helper's docs (the whole page, the reload); the marker docs; AdminUI.md's wording; missing tests.
  - Proposed: ZP-180 (the address follower public), ZP-181 (the level position helper public). Declined in D340:
    `CancellationToken` overloads on the helper.

- **Roadmap Phase 10z (2026-11-28, Reorder on the content type page, the composition order shown and set, D330,
  D331; `doublecheck` and `/audit changed` over a22b41aa+wt on branch `phase-10z`, beside 10x and 10y; merged after 10y).** Release notes
  and the full account in the Roadmap's "Phase 10z". The orchestrator as agent K and the browser round (Playwright,
  keyboard, axe-core 4.10.2) on a scratch copy of the sample database, a fresh diff reviewer, a Components unit
  reviewer. Nothing Critical or High. After the fixes: Build PASS · Warnings: 0 · Tests: 2358 (all pass, none
  skipped; 2340 at a22b41aa), SQL Server (LocalDB), PostgreSQL and Redis.
  At the merge: 2412 (all pass, none skipped) on the same four; template smoke test passes; Reorder's moves change what 10s's snapshot compares; the
  async and grid guards pass.
  - **ZP-140 built (D330)** a Reorder mode on the content type page: every tab and its properties in one view, the
    type's own moved by a drag handle, Up/Down or the sort order, a composition's shown fixed; moves through
    `TabPropertyOrder` on the new `MergedSortOrder<T>` core (the old property moves' tests pass unchanged); both pages'
    tabs by `MergedTabs`. Verified: `ContentTypeReorderTests` (drops, a drop between two tied composition rows, fixed
    rows, tab moves, typed numbers, the content page's order after a reload, every move an unsaved change); in the
    browser on Contact Us by keyboard (Enter, Space; the focus kept and each move said), by drag, by a typed number
    (Enter moves the row, nothing saved), a composition row not draggable, "Discard changes?" on leaving, saved and
    reloaded, the content page in the same order; on the Meta composition's own page; axe-core found nothing (WCAG
    2.0/2.1 A and AA) in either theme.
  - **ZP-141 built (D331)** the composition order listed in Reorder with Up, Down and a handle; saved and read back
    (`ContentDataTests.ZP141_…` on SQLite, PostgreSQL and SQL Server); in the browser two compositions' tabs tied at 1
    swapped with the order, saved and reloaded.
  - **ZA-480 fixed (Low, older; found while building)** the compositions box replaced the type's composition order,
    and changed the tabs and properties only after the save; a property on a removed composition's tab keeps that tab
    as the type's own (`ContentTypeReorderTests.ZA480_…`, `ZP141_the_compositions_box_keeps_…`; the browser).
  - **ZA-481 fixed (Low, older)** the own tab the save makes for a composition's tab (D275) stays where that tab was
    (`ContentTypeReorderTests.ZA481_…`, which shows the jump before `KeepPlaces`).
  - **ZA-482 fixed (Low, older)** the content page takes its type's compositions again on each load (the browser: a
    type's compositions taken off in another tab, the page saved, their tabs gone).
  - **ZA-483 fixed (Low, older)** Add, Edit and Delete Tab show the tab they acted on (the browser: a tab added is shown, a tab given a later number stays shown, after a delete the tab at its place).
  - **ZA-484 fixed (Low, older)** a new tab's default sort order is after every tab shown
    (`ContentTypeReorderTests.ZA484_…`; the Add Tab panel in the browser).
  - **ZA-485 fixed (Medium, older)** `SortableList` attaches its drag to its own element; the pickers and the tag
    editor have no fixed list id (the Sort panel's list dragged and put back in the browser; two pickers on one page
    read in the code, not reproduced).
  - **ZA-486 fixed (Low, older)** a `SortableList`, and the Reorder view's lists, are destroyed when they leave the
    page (read in the code; no heap measurement).
  - The phase's own edges the reviewers found, fixed before the commit: Enter in a sort order box saved the type; the
    focus jumped back after a drag; a tab's list was named by a tab id two copied tabs could share; the view's lists
    were never let go.
  - Proposed: ZP-170 (a move keeps the sort orders it does not have to change; refines D300, needs the owner).

- **Roadmap Phase 10y (2026-11-28, a tree item past "Show more" loaded, selected and scrolled to, D320–D322;
  `doublecheck` and `/audit changed` over 539758f0+wt on branch `phase-10y`, beside 10w and 10x; merged after 10x).** Release notes and
  the full account in the Roadmap's "Phase 10y". A fresh diff reviewer and a unit reviewer of the trees and the
  query (read-only); the builder's browser walks (a headless Chromium of its own, port 5550, a scratch copy of
  `app.db` with a 160-page and a 1,300-page level, pages under the 151st, a 160-item media folder). Nothing Critical
  or High. After the fixes: Build PASS · Warnings: 0 · Tests: 2358 (all pass, none skipped; 2314 before),
  SQL Server (LocalDB), PostgreSQL and Redis.
  At the merge: 2394 (all pass, none skipped) on the same four; template smoke test passes; the tree thumbnail stays 10r's signed one; the async and
  grid guards pass over this part's code.
  - **ZA-417 (Low, recorded by Phase 10s)** an item past its level's "Show more" (the 101st child) was opened to but
    not selected: the level query gives the page around an item (`TargetId`, `Before`, `After`, D320), and
    `ContentTree`/`MediaTree` bring each level on the way to their `Value` to its node (the pages up to it within ten
    pages, else a page around it with "Show previous"), select it and scroll to it (D321), drawing a new tree when
    items go before drawn ones (D322). Verified: `TreeLevelTargetTests` (SQLite, PostgreSQL, SQL Server),
    `TreeRevealTests`; in the browser the 151st page by its address, Back, a link and Forward, the 1,201st of 1,300
    (a page around it, "Show previous" by mouse and keyboard, "Show more"), a page under the 151st, the 151st media
    item, selected and in view; axe-core: no violations.
  - **ZA-470 (Low, found while building; older, D262's follow)** a page under a list view opened the list view in the
    tree, which then showed its pages: a list view is never opened. Verified: `TreeRevealTests.ZA470_…` (seen failing
    without the fix); in the browser the blog's post left the blog closed and nothing selected.
  - **ZA-471 (Low, found while building; older, ZA-161's row)** "Show more" chosen with the keyboard left the page
    shown unhighlighted (Radzen unselected its node, and the value put back did not reach it): `BaseTree` draws once
    without the value, then with it. Verified: `TreeRevealTests.ZA471_…` (seen failing without the fix); in the
    browser End, ArrowUp, Enter on "Show 60 more" kept Archive 0005 selected.
  - **ZA-473 (Medium, found by the audit; older, since Phase 10s's follow)** a root page with pages always had
    Radzen's `Expanded`, so once the editor closed it with its arrow the follow could not open it again for a page
    under it, and reopened its pages were out of the arrow keys' reach: a root page closed stays closed until opened
    or the page shown is under it. Verified: `TreeRevealTests.ZA473_…` (seen failing without the fix); in the browser
    Website closed by its arrow, a link to a page under it opened and selected it; reopened by its arrow, Home and
    ArrowDown reached its first page.
  - The audit's findings on the phase's own code, fixed before the commit: an item whose ancestor is past its level's
    "Show more" (each level of the `Path` brought to its node; `TreeRevealTests.ZA417_a_page_whose_parent_…`, seen
    failing without it), an older reveal replacing a newer one's level (`isCurrent`), a node at 50–99 reached from far
    away given a part-way page, the position searched twice, a level loaded across a reload kept over it
    (`TreeRevealTests.ZA417_a_level_read_before_a_reload_…`, seen failing without it), a level kept after its node was
    closed (dropped on close, as before), the docs' internal constant and the readers' early close.
  - **Recorded:** ZA-472 (Low, Phase 12, Radzen's keyboard list). **Proposed:** ZP-160 (the paging helper public).

- **Roadmap Phase 10x (2026-11-28, a dictionary text without its index, D310; `doublecheck` and `/audit changed` over
  539758f0+wt on branch `phase-10x`, beside 10w and 10y; merged after 10w).** Release notes and the full account in the Roadmap's
  "Phase 10x". A fresh diff and unit reviewer (read-only); the builder's scripted browser walk (a headless Chromium
  of its own, port 5540, a scratch copy of the sample database with an administrator). Nothing Critical, High or
  Medium. Build PASS · Warnings: 0 · Tests: 2324 (all pass, none skipped; 2314 before), SQL Server (LocalDB),
  PostgreSQL and Redis · Template smoke test passes.
  At the merge: 2350 (all pass, none skipped) on the same four; template smoke test passes; no model drift; the grid and async guards pass over
  10w's code.
  - **ZP-120 adopted in part and built (D310)**, Umbraco's way: `IX_LanguageText_Value` dropped (migration
    `DropLanguageTextValueIndex` on the three providers), `LanguageText.Value` kept at 1,000 characters as Umbraco's
    `LanguageTextDto.Value` is; the text without a length is not built. D281's check now allows the full 1,000 on
    SQL Server (850 before) and PostgreSQL (896 Chinese characters before), and refuses 1,001 with the limit 1,000
    on all three. Verified: `LanguageDictionaryTests.ZP120_…` on SQLite, PostgreSQL and SQL Server (seen failing with
    the index back in the model); the dev site's migration dropped the index; in the browser 1,001 characters were
    refused under the English box with the focus on it, 1,000 saved and reopened unchanged, axe-core found nothing.
  - **ZA-460 (Low, older, found by the browser walk)** the message under a field in a Radzen grid cell (the
    dictionary panel's language boxes) was cut off, the cell being `nowrap` with its overflow hidden: the message
    wraps (`validation.css`). Verified in the browser (the message on two lines inside the cell).
  - **ZA-461 (Low, older, found by the diff reviewer)** the admin grids' columns bound to `Id` with a template (the
    dictionary's values count, the Delete and Actions columns of five grids) sorted and filtered by the hidden id:
    neither sortable nor filterable now. Verified: `GridColumnGuardTests` (seen failing with one column put back); in
    the browser the dictionary, languages and redirects grids' headers.

- **Roadmap Phase 10w (2026-11-28, a tab shared with a composition ordered as one, D300; `/audit changed` over
  20d926e2+wt on branch `phase-10w`, beside 10s, 10u and 10v; merged after 10s).** Release notes and the full account in the Roadmap's
  "Phase 10w". The orchestrator as agent K and the browser round (Playwright, keyboard, axe-core 4.10.2) on a scratch
  copy of the sample database, a fresh diff reviewer, a Components unit reviewer. Nothing Critical or High. After the
  fixes: Build PASS · Warnings: 0 · Tests: 2185 (all pass, none skipped; 2160 at 20d926e2), SQL Server (LocalDB),
  PostgreSQL and Redis.
  At the merge: 2340 (all pass, none skipped) on the same four; template smoke test passes; 10s's unsaved-changes snapshot of the content type page
  counts a `TabPropertyOrder` move (a test added); the async guard found nothing to convert.
  - **ZA-429 fixed (D300)** Up/Down move a type's own property past a composition's on a shared tab; both pages order
    the tab with `TabPropertyOrder`; the composition's sort orders are never written from the type. Verified: eight
    `TabPropertyOrderTests` failed with the old ordering moved unchanged into the helper and pass now (the moves past
    a composition's property up and down, the content page's order after a save, the equal-number rule, two own
    properties with no number between the composition's, a run past two of theirs that share one); in the browser on
    Contact Us by keyboard, the focus kept and the move said, the stored composition unchanged, the content page
    showing the same order.
  - **ZA-450 fixed (Low)** only the 100 compositions updated last were listed and used: every one is
    (`TabPropertyOrderTests.ZA450_…`).
  - **ZA-451 fixed (Medium, older)** a composition's property is read-only on a type's page and its empty name no
    longer refuses the type's save (`FieldValidationTests.ZA451_…`, seen failing; `ContentTypePageFixTests.ZA451_…`;
    the browser).
  - **ZA-452 fixed (Medium, older)** Add Property with the System tab open goes on the first other tab
    (`ContentTypePageFixTests.ZA452_…`; the browser).
  - **ZA-453 fixed (Medium, older)** a gone type's address says so and goes to Structure, the type open before
    untouched (the browser, a navigation in one circuit).
  - **ZA-454 fixed (Medium/Medium, older)** a copied type gets its own tab and property ids
    (`ContentTypePageFixTests.ZA454_…`; a copy made in the browser; the render failure was read in the code).
  - **ZA-455 fixed (Low)** a composition's page keeps the gaps in its numbers until something moves
    (`TabPropertyOrderTests.ZA455_…`).
  - **ZA-456 fixed (Low, older)** another composition for one taken off reloads the page
    (`ContentTypePageFixTests.ZA456_…`).
  - **ZA-457 fixed (Low, older)** a gone editor is notified once when the type opens, and the role page shows its row
    with Delete (the browser, a type and a role with a made-up editor).
  - **ZA-458 fixed (Low)** the role page says where Up/Down put a row (the browser).
  - **ZA-459 fixed (Low)** an export lists the compositions in the type's order (`ContentDataTests.ZA459_…`, seen
    failing on PostgreSQL).
  - **ZP-140, ZP-141 proposed** (a Reorder mode; the composition order shown).

- **Roadmap Phase 10s (2026-11-28, editor safety: unsaved changes everywhere, focus and tree follow-ups, D260–D263;
  `/audit changed` over ecc42d80+wt on branch `phase-10s`; merged after 10u).** Release notes and the full account in the Roadmap's
  "Phase 10s". A fresh diff reviewer and a unit reviewer of the changed admin components; the builder's scripted
  browser walks (a headless Chromium of its own, port 5490, a scratch copy of `app.db`). Nothing Critical or High.
  After the fixes: Build PASS · Warnings: 0 · Tests: 2074 (all pass, none skipped; 2039 before), SQL Server
  (LocalDB), PostgreSQL and Redis · Template smoke test passes.
  At the merge: 2314 (all pass, none skipped) on the same four; template smoke test passes; 10t's property Validation panel gets the
  guard; Culture and domains asks against 10t's saved state; the SEO panels keep 10t's copies (10s's reload after a
  discard left out); the async guard found nothing to convert.
  - **ZP-040 adopted and built (D260)**: "Discard changes?" in the content type, role, user, Global Settings and
    "Your account" pages, Create media, and every editing panel (tab, alias, property settings through
    `IContentPropertySettings<T>.Settings`, navigation item, dictionary item, language, redirect, sitemap, Culture and
    domains, Public access, Sort, roles, password); `EditedValues`, `PropertySettingsChanges` (internal), the guard's
    `RecheckChanges`. Verified: `EditedValuesTests`, `UnsavedChangesTests`; in the browser each page asked on a tree
    click and Stay kept the node, a property row's change made a reload ask, fifteen untouched settings panels and an
    untouched Checkbox List's closed silently, the panels asked when changed.
  - **ZA-351 (Low, recorded by Phase 10m)** binning the media item open in its editor asked "Discard changes?", and
    Stay left a form that could not save; the content page did the same: `UnsavedChangesNavigation` (public, scoped)
    lets the page leave without the question (D261), for deletes, sign-in refreshes and reloads after a save too.
    Verified: `UnsavedChangesTests.ZA351_…`; in the browser binning a page and a media item with an unsaved name went
    to the parent without a question, deleting a content type with an unsaved name and a password change in "Your
    account" reloaded without the browser's question.
  - **ZA-360 (Low, recorded by Phase 10n)** the focus fell to the page when a panel's chooser was answered: the panel
    takes it when its content changes under it, and the content editor puts it on its name (D263). Verified: in the
    browser "Add New Block", Tab to an element type, Enter: the focus on the block's name; a chooser button removed
    under the focus left it on the panel.
  - **ZA-369 (Low, recorded by Phase 10n)** the section trees did not follow the page shown, and a save added a
    history entry: `TreeAddressFollower` (internal) in every section tree and the bins; a save of a page does not
    navigate, a new page's address replaces the create form's (D262). Verified: `TreeFollowsPageTests`; in the
    browser a full load, Back, Forward and a link selected the page's node with its parents opened (a collapsed one
    too), Stay restored it, Save & Publish added no history entry, a binned page selected its bin node.
  - **ZA-410 (Medium, found while building)** renaming a tab on the content type page left its properties behind,
    and the save moved them to another tab: they move with the tab. Verified in the browser ("Form" renamed
    "Enquiry" kept "Contact Form").
  - **ZA-411 (Medium, the phase's own)** the tab panel's copy was put back by the panel's next render: the copy is a
    field. Verified in the browser (Stay kept the typed name; "Discard changes" left the tab).
  - **ZA-412 (Medium)** the alias and navigation-item panels edited the caller's object, so a closed panel kept its
    edit (a raw alias the type's save stored), and the dictionary and sitemap lists kept discarded edits (the
    sitemap's stored by the list's next save). Verified in the browser (the alias panel's discard left the alias, the
    dictionary row stayed as stored).
  - **ZA-413 (Low, the phase's own)** a content type, role or user still loading was compared with the one before.
    Verified: `EditedValuesTests.ZP040_an_item_loading_after_another_…`.
  - **ZA-414 (Low)** Update roles saved the user page's unsaved edits without the site's user checks: they are
    checked first. Verified by reading (no browser run with a failing validator).
  - **ZA-415 (Medium)** after a content type's first save, deleting a property did nothing on the page and the next
    save stored it again: it is removed from the page's list too. Verified by reading the two lists and their uses.
  - The phase's edges, fixed: "Open in Users" closed "Your account" without asking; the List settings' empty first
    row asked; a tree rebuilt in a panel did not take the focus back; every key press asked the server; the
    dictionary list went to its first page; the Move panel's tree cleared the Structure tree's selection; the bins
    and the media tree both kept a node; panels without a guard; the guard needed the new service (optional now).
  - Recorded: **ZA-417** (Low, Phase 12) an item past its level's "Show more" is opened to but not selected.

- **Roadmap Phase 10u (2026-11-28, Core and data follow-ups, D280–D289; `/audit changed` over ecc42d80+wt on branch
  `phase-10u`, beside 10r, 10s and 10t; merged after 10v).** Release notes and the full account in the Roadmap's "Phase 10u". A fresh
  diff reviewer, a Core and a Components unit reviewer, the builder's browser walk on a scratch site (port 5510, its
  own headless Chromium, axe-core). After the fixes: Build PASS · Warnings: 0 · Tests: 2124 (all pass, none skipped;
  2039 before), SQL Server (LocalDB), PostgreSQL and Redis · Template smoke test passes.
  At the merge: 2279 (all pass, none skipped) on the same four; template smoke test passes; the media tree's thumbnail keeps 10r's `MediaThumbnail` (signed, D255; the `??width`
  address was ZA-400 there) and ZA-439's test checks its address; `AsyncQueryGuardTests` passes over 10r, 10t and 10v
  with nothing to convert; no model drift.
  - **ZA-387 (Low)** sync EF queries in async save paths: eleven made async (content, media, language, audit and
    global-data saves, a type's orphan clean-up, the delete's `RemoveRange(query)`). Verified: `AsyncQueryGuardTests`
    (a Roslyn scan of the packages, and a fixture that must compile and give every kind of hit) failed on the eleven
    before and passes now.
  - **ZA-361 (Low)** a value longer than its column: refused before the save on every provider (D281). Verified:
    `ColumnLengthTests` on SQLite, PostgreSQL and SQL Server (the SQL Server 850 and PostgreSQL 2,688-byte index limits
    were first seen failing with database errors: "index row size 3016 exceeds btree version 4 maximum 2704"); in the
    browser the content type page refused a 1,501-character description with "ContentType.Description is 1,501
    characters long; it can be at most 1,500."
  - **ZP-041** adopted and built (D280): dictionary keys in any case. Verified: `LanguageDictionaryTests.ZP041_…` on
    the three databases; on the dev site the stored key lowered, `/deutsch` and `/espanol` show their texts.
  - **ZA-350 (Low)** Radzen's markup flagged by axe: table tool titles through `TableStrings` (D282), colour pickers
    named by the admin's script, the account menu our own menu button (D283). Verified: `RadzenMarkupTests` (the
    Editor Notes editor's icon tools named, seen failing without `TableStrings`); axe-core on the Editor Notes settings,
    the Radzen text editor and the header found nothing; the account menu by click, Enter, the arrow keys and Escape.
  - **ZA-430 (Low)** the external sign-up's user-name loop. Verified: `ExternalSignUpTests` (timed out at 60 s on the
    old code).
  - **ZA-431 (Medium)** imported pages without root flag, path or unique URL (D286). Verified: `ContentDataTests.ZA431_…`.
  - **ZA-432 (Low)** the tree's dimmed names (3.3:1). Verified: `SharedAccessibilityTests.ZA432_…`; axe found no
    contrast failure in the tree; screenshot.
  - **ZA-433 (High)** an imported root page could become the home page. Verified: `ContentDataTests.ZA433_…`.
  - **ZA-434 (Low)** export and import edges. Verified: three `ContentDataTests.ZA434_…`.
  - **ZA-435 (Medium)** `EnablePathUrls` URLs repeating ancestors. Verified: `PathUrlTests`.
  - **ZA-436 (Medium)** role icons longer than their column (migration `WidenRoleIconAndTypeLists`, D288). Verified:
    `ColumnLengthTests.ZA436_…` on the three databases.
  - **ZA-437 (Medium)** external sign-in with a taken or disallowed name (D289). Verified: `ExternalSignUpTests`.
  - **ZA-438 (Medium)** the HTML editor toolbar out of the keyboard's reach (D287). Verified in the browser:
    Shift+Tab from selected text to Bold, the arrow keys, Home and End, Enter made the text bold; one tool in the Tab
    order; axe found nothing.
  - **ZA-439 (Low)** the phase's edges (as the Roadmap lists them). Verified: `ColumnLengthTests.ZA439_…` (four),
    `SharedAccessibilityTests` (the hidden state words, the media thumbnail address); in the browser the account
    menu's second click closes it, a section change sets `aria-expanded` back, its focus ring is a 2 px white outline.
  - Proposed: ZP-120 (a dictionary text without a length; Phase 12).

- **Roadmap Phase 10v (2026-11-28, the image sizes recorded before 10r checked once; ZA-405, D290, D291;
  `doublecheck` and `/audit changed` over 2f7cca4+wt on branch `phase-10v`, beside 10s, 10t and 10u; merged after 10t).** Release
  notes and the full account in the Roadmap's "Phase 10v". After the fixes: Release build 0 warnings; full suite
  2128 (all pass, none skipped) on SQLite, PostgreSQL, SQL Server LocalDB and Redis; template smoke test passes.
  At the merge: 2194 (all pass, none skipped) on the same four; template smoke test passes.
  - **ZA-405 (Low, Phase 10r audit, older) — fixed (D290, D291).** `MediaSizeCheck`, run by `DailyJob` after its
    clean-up on the server that runs it: each JPEG, PNG and WebP item, recycled ones included, opened through the new
    `IStorageProvider.OpenFileAsync` and probed with the resizer's codec; a size that differs is saved, 100 at a time
    through `SaveChangesAndLog` with the progress in the `GlobalData` row `ZauberMediaSizesChecked`; missing and
    unreadable files logged and left; done once per site, a stopped run carries on. Tests: `MediaSizeCheckTests` (on
    SQLite, PostgreSQL and SQL Server) and `MediaSizeCheckStorageTests`. Dev site: two sideways JPEGs (one recycled)
    recorded 1900 × 1501 read 1501 × 1900 after the daily job's first run, a missing one was logged and left; the
    site served from the start. The reviewers' points on the check itself (a refused row costing its batch, waiting
    for a provider that cannot read back, one file's `NotSupportedException`, a cancelled save, a hanging file, a
    query in the address, a new file of the same recorded size) were fixed before the commit, with tests.
  - **ZA-440 (Low, audit, older) — fixed.** `OrientingImageCodec` copied a stream that cannot seek into memory whole
    before `MaxSourceBytes` was checked; the copy stops at the limit. Tests: `OrientingImageCodecStreamTests`.
  - **ZA-441 (Low, full test run, older) — fixed.** `DatabaseSetupTests` failed once ("Unable to remove the file to
    be replaced") and passed on the re-run: on Windows `File.Replace` is refused while another process holds
    `appsettings.json` open, so the installer asked for the settings by hand. `AppSettingsWriter.WriteAsync` tries
    again five times, 200 ms apart. Test: `DatabaseSetupTests.ZA441_…` (the file held open and let go; checked by
    hand first that `File.Replace` is refused while it is held).

- **Roadmap Phase 10t (2026-11-28, validation follow-ups, D270–D275; `/audit changed` over ecc42d80+wt on branch
  `phase-10t`, beside 10r, 10s and 10u; merged after 10r).** Release notes and the full account in the Roadmap's "Phase 10t". The
  orchestrator as agent K, a fresh diff reviewer, a Core and a Components unit reviewer, a product agent's browser
  walk in three rounds (Playwright, keyboard, axe-core 4.10.2) on a scratch copy of the sample database. Nothing
  Critical or High. After the fixes: Build PASS · Warnings: 0 · Tests: 2105 (all pass, none skipped; 2039 at
  ecc42d80), SQL Server (LocalDB), PostgreSQL and Redis. At the merge: 2160 (all pass, none skipped) on the same
  four; template smoke test passes. The Media Picker's settings (10r's crop list) show the "Not saved" notification
  on a refused save, as the Image Cropper's do (D273).
  - **ZP-070 adopted and built (D270–D272)** a property's validation as Umbraco's: Value Required with its own
    message and a pattern with its own message (`PropertyPatterns`, Regex.IsMatch with a 2-second timeout, an empty
    value not checked, a pattern that times out or cannot be read refusing the value), the Validation button and
    panel on content type and role properties, the check as a value is entered. Verified: `PropertyPatternTests`
    (matching, the presets, the timeout, the messages, pages, compositions, users, the type and role refusing an
    unreadable pattern, stored with a type and a role), `PropertyValidationUiTests` (the host marks a value at once,
    the row's pattern and message, the presets); in the browser an unreadable pattern marked as typed and refused by
    Done, "Number" with a message of its own saved and kept after a reload, "abc" marked under the property as soon
    as it was left, the save refused with the focus on it, "123" accepted; axe found nothing on the panel.
  - **ZP-071 adopted and built (D273)** one "Not saved" notification for a refused save on every form
    (`ShowSaveRefused`). Verified: `PropertyValidationUiTests` (one notification, the count, the reasons); in the
    browser one notification on the content page, a role, the property panel, Culture and domains and the redirect
    panel, its lines one under another.
  - **ZP-072 adopted and built (D274)** a domain is checked when saved and each reason is under its row. Verified:
    `DomainValidationTests` (what a domain may be, empty, invalid, too long, taken in another spelling, no or an
    unknown language, trimmed); in the browser "Enter a domain." and "Choose a language." under an empty row, "my
    site.com is not a domain…" in full, a duplicate under the second row, two valid domains saved; axe found nothing.
  - **ZA-383 (Low, from Phase 10p)** a property added on a composition's tab was moved to another tab when the type
    was saved: it gets the type's own tab of that name (D275). Verified: `ContentTypeTabsTests` (the two ZA-383 tests
    failed with the old step, moved unchanged into `ContentTypeTabs`); in the browser on Contact Us no "orphaned"
    notification, the property on Content after a reload and on the page's Content tab.
  - **ZA-420 (Low)** a refused redirect (a loop) closed its panel: the panel saves it and stays open, the reason
    under To; one save at a time. Verified: `RedirectRefusalTests.ZA420_…` (seen failing without the keys); in the
    browser /bb→/aa refused with the panel open.
  - **ZA-421 (Low)** a sitemap for a root another has closed its panel: refused in it. Verified in the browser.
  - **ZA-422 (Low)** Culture and domains' title, its rows' names, its cut-off messages. Verified in the browser
    ("Culture & Domains: Website", "Domain 1", "Language of domain 1", the message wrapped in full).
  - **ZA-423 (Medium, older)** after a content type save, a deleted property came back and an added one skipped the
    validators. Verified in the browser (deleted after a save, gone after a save and reload).
  - **ZA-424 (Low, older)** a refused content type or user save raised its "saved" event: only a save that happened
    does. Verified by reading (no test renders the editors).
  - **ZA-425 (Medium, older)** a renamed tab lost its properties, and Cancel renamed it. Verified in the browser
    ("Form" renamed "Form X" with its property; closed with × and Escape after typing, still "Form X").
  - **ZA-426 (Medium)** Culture and domains could neither delete nor save an unwanted new row, and a stored row the
    checks refuse blocked it. Verified in the browser (a new row and a refused row deleted at once, their messages
    with them, the focus on the next row's Delete; the stored rows saved without being sent again).
  - **ZA-427 (Medium, older)** the sitemap and redirect panels edited the list's row. Verified in the browser (a
    name and a target changed and closed without saving: the list unchanged, also after a reload).
  - **ZA-428 (Low)** an international domain in punycode never matched and counted as another domain. Verified:
    `DomainValidationTests.ZA428_…`.
  - Recorded: **ZA-429 (Low, Phase 12)** Up/Down on a tab shared with a composition.

- **Roadmap Phase 10r (2026-11-28, image follow-ups: orientation, Media Picker crops, signed image addresses; ZA-390,
  ZP-080, ZP-081, D250–D256; `doublecheck` and `/audit changed` over 176f0f7+wt on branch `phase-10r`, in parallel
  with 10m, 10n, 10p; merged after 10p, 10n and 10m).** Release notes and the full account in the Roadmap's "Phase 10r". A doublecheck reviewer and
  an audit reviewer (both read-only); the browser walk was the builder's (own headless Chromium, the dev site with a
  signing secret: keyboard, axe-core, signed and unsigned addresses). After the fixes: Release build 0 warnings; full
  suite 1956 (all pass, none skipped) on SQLite, PostgreSQL, SQL Server LocalDB and Redis; template smoke test passes.
  At the merge: 2094 (all pass, none skipped) on the same four; template smoke test passes. The shared crop list
  (`ImageCropDefinitionsEditor`) took 10p's messages under each crop's field (D232) and 10n's focus after a removal
  (D216), so the Media Picker's settings have them too (tests: `ImageCropperPropertyTests` on `Validate`); the media
  form's unsaved-changes question (10m, D201) counts a changed focal point.
  - **ZA-390 (Medium, Phase 10q) — fixed (D250).** `OrientingImageCodec` round ImageResize's codec for the resizer:
    turned photos resized upright, the probe gives the shown size, the resizer's copies renamed once. Tests:
    `ImageOrientationTests` (all eight orientations pixel by pixel, fit, the probe, uploads). Browser: the phone
    photo's 27 px thumbnail 18 × 27.
  - **ZP-080 — built (D251–D254).** `MediaPickerValue` (Umbraco's Media Picker 3 shape only once a pick has crops),
    the media item's focal point, `GetMediaWithCropsAsync`, the picker's crops button and panel. Tests:
    `MediaPickerCropsTests` (Core, Components). Browser: as the Roadmap says.
  - **ZP-081 — built (D255, D256).** `Zauber:ImageResize:HmacSecretKey`, `ImageSignatureMiddleware`, the generator
    signing, the helpers using the site's generator. Tests: `SignedImageTests`. Browser: unsigned and changed
    addresses 400, every admin thumbnail signed.
  - **ZA-400 (Low, building, older) — fixed.** The media tree's `??width=25…` loaded every original. Browser: 25 px.
  - **ZA-401 (Low, building, older) — fixed.** The Open Graph image's `mode=stretch` was no resizer parameter: cut to
    1200 × 630 round the focal point now.
  - **ZA-402 (Medium, audit) — fixed.** Any method needs the signature (ImageResize copies for a POST). Test:
    `ZA402_…` (POST, OPTIONS, PUT, HEAD).
  - **ZA-403 (Medium, audit) — fixed.** A turned photo is scaled before it is turned, its file held once, its decodes
    limited to the processor count. Tests: the orientation tests (unchanged results).
  - **ZA-404 (Low, audit) — fixed.** `MaxSourceBytes` checked before the orientation is read. Test: `ZA404_…`.
  - **ZA-406 (Low, audit) — fixed.** The signed values escaped. Test: `ZA406_…`.
  - **ZA-407 (Low, doublecheck) — fixed.** Dashboard, folder and tree thumbnails inject the generator
    (`MediaThumbnail`). Browser: signed thumbnails after a full load.
  - **ZA-408 (Low, doublecheck) — fixed.** A start-up warning for a registered subclass that signs nothing; docs.
  - **ZA-409 (Low, doublecheck) — fixed.** An address signed again keeps one `hmac` (test in `ZA406_…`); a blank
    secret is off (test); the media page clears the focal point with a new file; the Open Graph image of an SVG or
    TIFF is the original; docs and AGENTS.md's middleware order.
  - **ZA-405 (Low, audit) — recorded for Phase 12.** Earlier uploads keep their unturned stored size.
  - Proposals ZP-090…ZP-099: none (unused, skipped, not to be filled); the audit's proposal (an Image Cropper value
    read as one pick) was built with ZP-080.

- **Roadmap Phase 10m (2026-11-28, admin UX fixes, D200–D209; `/audit changed` over 16d98f3+wt on branch
  `phase-10m`).** Release notes and the full account in the Roadmap's "Phase 10m". A fresh diff reviewer, two unit
  reviewers (Components; Core, start-up and tests), the orchestrator's scripted browser walk on a scratch site
  (headless Chromium of its own: the shared browser was in use by 10n–10q). Nothing Critical or High. After the
  fixes: Build PASS · Warnings: 0 · Tests: 1849 (all pass, none skipped; 1781 before), SQL Server (LocalDB), PostgreSQL and Redis · Template smoke test passes. Merged after Phases 10o, 10q, 10p and 10n (conflicts in the docs, four `.resx` files, `PublicTypes.txt`, `ContentEditor.razor`, `EditContent.razor` and `SaveLanguageDictionary.razor`, both sides kept; the duplicate dictionary key keyed to `Key`, shown under its box): 2039 (all pass, none skipped) on the same four; template smoke test passes.
  - **ZA-316 (Medium)** the Add Property and element-type choosers added the first match as a letter was typed in
    their search (Radzen's list box chose on its type-ahead): `ItemChooser`, a search box over buttons; typing only
    filters (D200). Verified: `ItemChooserTests` (a typed letter filters and chooses nothing, raised through a small
    `InteractiveRenderer`); in the browser "N" then "Numeric" kept the panel open, Tab + Enter added the editor.
  - **ZA-317 (Medium)** no question before unsaved changes were dropped: `UnsavedChangesGuard`,
    `IUnsavedChangesPrompt`/`UnsavedChangesPrompt`, `BlazoredModalInstance.RequestCloseAsync`, the content editor's
    and media form's change tracking (D201, D202). Verified: `UnsavedChangesTests`, `ContentChangeTrackerTests`; in
    the browser a tree click, Back, a reload, typing without leaving the field, a panel's close button, Escape, a
    click beside it and Cancel asked; a save, an unchanged editor and Escape in a field did not.
  - **ZA-372 (Medium, recorded by Phase 10o)** a tree action or another person's save reloaded the open page and
    dropped its unsaved edits: they are kept on top of what is stored, said when something stored changed; Clear
    Changes and a restore ask first (D202). Verified: `ContentChangeTrackerTests.ZA372_…`; in the browser a Copy kept
    the edited name, two browsers kept A's name over B's heading and A's save stored both, a restore asked.
  - **ZA-378 (Low, recorded by Phase 10o)** the content tree's Delete raised the change event a second time.
    Verified: `DeleteContentMenuTests` (one event; two before).
  - **ZA-319 (Low)** the media root's empty "More create options" menu (a plain button now), duplicate dictionary
    keys (refused in any case, D203), the dark theme forgotten on a full load (a cookie read before the page is
    drawn, D204), media delete questions that did not name the item. Verified: `AdminDefectsTests`,
    `LanguageDictionaryTests` on SQLite, PostgreSQL and SQL Server; in the browser the theme survived a reload with
    the dark stylesheet in the served page.
  - **ZA-311 (Low)** Radzen's tree expander (`aria-hidden="false"` on a presentational wrapper) and the colour
    picker's nested arrow button: worked round (`BaseTree.razor.js`, `ShowArrow="false"`; D205). Verified: axe in
    the browser, no `aria-required-children` and no `nested-interactive`; Enter opens the picker.
  - **ZA-333 (Low, needs repro)** reproduced: a single-file publish of the dev site with a French text file failed to
    build (IL3000) and, built anyway, listed no French; the satellites are probed for an assembly without a
    `Location` (D206). Verified: the same publish before and after (Français listed after), `SingleFileCulturesTests`.
  - **ZP-022, ZP-024, ZP-026** adopted and built (D207–D209): panel titles and browser titles name the item; a
    single picker replaces, a full one says so. Verified in the browser; `PickerLimitTests`.
  - Found by the review and audit and fixed: the trees' remembered node went stale after a navigation elsewhere
    (Medium) and a save forgot it; the dictionary check missed keys beyond ASCII on SQLite and keys with spaces; a
    second (browser) question after "Discard changes" and a page load; the default prompt was internal; "Nothing
    matches" before typing; a picker maximum of 0; a search box counted as typing; a refused dictionary save closed
    its panel (Medium); Clear Changes and a restore laid unsaved edits over their result (Medium); the guard compared
    a relative address with the absolute one; the media form counted as changed while it loaded; the content page's
    title after a rename; tests for the shared question, the no-file branch and a key stored with spaces.
  - Recorded: ZA-350 (Low, Phase 12) Radzen's HTML editor toolbar and profile menu markup; ZA-351 (Low, Phase 12)
    binning the media item open in its editor asks "Discard changes?". Proposed: ZP-040, ZP-041.

- **Roadmap Phase 10n (2026-11-28, the Block List by keyboard and block labels per element type; ZA-318, ZP-025,
  D210–D216; `/audit changed` over 16d98f3+wt on branch `phase-10n`).** Release notes and the full account in the
  Roadmap's "Phase 10n". A fresh diff reviewer and two unit reviewers (Core; Components), and a browser walk on
  a scratch copy of `app.db` (keyboard; the accessibility tree). Nothing Critical; one High, the phase's own. After
  the fixes: Release build 0 warnings; full suite 1819 (all pass, none skipped) on SQLite, PostgreSQL, SQL
  Server LocalDB and Redis; template smoke test passes. Merged after Phases 10o, 10q and 10p (the migrations applied without a conflict; conflicts in the docs, three `.resx` files and `BaseTree.razor`, where the focus going back to the tree after a menu item follows 10o's `TreeContextMenuSource`; 10q's Image Cropper settings given the removal-focus rule): 1971 (all pass, none skipped) on the same four; template smoke test passes.
  - **ZA-318 (Medium) — fixed.** (1) the Block List: "Move {label} up/down" on each block, the place between blocks a
    button ("Add a block before {label}"), the focus kept after a move and moved to the next block after a delete,
    a status region (D210); (2) the focus after a tree's context-menu action and after a removal in the shared
    lists (D216); (3) property rows and blocks named with their name, a block's unpublished state in words (D211,
    D216); (4) the Open Graph picker and the navigation tree tied to their field; (5) `TailwindAlert`'s kind as
    text; (6) Radzen's select-all box named; (7) a rebuilt tree is a new `RadzenTree`, its items selected by type
    and id; (8) the editor card's text colour. The guard test's drop-zone exemption is removed. Tests:
    `BlockListKeyboardTests`, `TreeSelectionTests`, the guard tests. Browser: as the Roadmap says.
  - **ZP-025 — adopted (owner, 2026-11-28) and built.** `ContentType.BlockLabel` (three migrations), set on the
    element type's System tab; `{{alias}}`, `{{$index}}`, `{{$position}}` as plain text; `IBlockLabelService`
    (replaceable) and the discovered `IBlockLabelValueFormatter` (D212–D215). Tests: `BlockLabelTests` (the three
    databases), `BlockListKeyboardTests`.
  - **ZA-362 (High, the phase's own) — fixed.** Selecting a tree's items by id made Radzen raise `Change` for the
    new node of the chosen item at a reload and at the first render; the sections open what a change names, so a
    save would have reopened the last item clicked over another open page. Test: `ZA318_selecting_the_reloaded_…`
    (seen failing without the fix).
  - **ZA-363 (Medium, the phase's own) — fixed.** The list wrote its labels before its value, so a save in that
    moment saved the old order. **ZA-364 (Medium) — fixed.** Every change re-wrote every label and read a
    composition's properties per block: cached, and a move re-writes only the labels that show a place (no test
    for the order of two calls; a move or a delete, then an immediate save and reload, checked in the browser).
  - **ZA-365…ZA-368 (Low) — fixed.** A formatter that cannot be built is left out with a warning (two of a site's
    own: the first, warned); the removal focus waits for a confirm to close and finds a tag's button by its id;
    label text keeps a "<" that starts no tag, drops soft hyphens, shows a time-only date's time and finds a value
    saved under an old alias; `BlockListItem` offers moves only when they are handled, its icons in the theme's
    text colour. Tests in `BlockLabelTests` (`UnbuildableFormatter`, the plain-text rules, the time-only picker and
    the renamed alias).
  - **Recorded:** ZA-360 (Low, Phase 12) the focus after answering a chooser in a side panel; ZA-361 (Low, Phase 12)
    an imported content type longer than its columns; ZA-369 (Low, Phase 12, older) a section tree that does not
    follow the page shown (Back, a link), and a content save that adds a history entry.

- **Roadmap Phase 10p (2026-11-28, validation next to the field, ZP-023, D230–D234).** Release notes in the
  Roadmap's "Phase 10p"; on its own branch (`phase-10p`, from 16d98f3), beside 10m, 10n, 10o and 10q. Full suite
  1812 (all pass, none skipped) on SQLite, PostgreSQL, SQL Server LocalDB and Redis; Release build 0 warnings;
  template smoke test passes; `/audit changed` over the phase (agent K, a diff reviewer, two unit
  reviewers). Each test of a defect was seen failing with its fix taken out, where one could be. Merged after
  Phases 10o and 10q (conflicts only in the docs and `Shared.resx`, both sides kept; 10q's Image Cropper settings converted to messages under their fields, with a test): 1933 (all pass, none skipped) on the same four; template smoke test passes.
  - **ZP-023 — built.** Messages keyed to a field (`ValidateResult.FieldErrors`, `ResultMessage.Field`,
    `ValidationFields`), shown under the field by `FormValidation`, `FieldMessage`, `FormErrorSummary` and
    `FieldErrorCount`, with `aria-invalid`/`aria-describedby` and the focus on the first; every admin save form that
    validated converted. Tests: `FieldValidationTests` (Core), `FormValidationTests` (Components),
    `ContentIntegrityTests.ZA046_A_typed_url…` (the URL message's field). Browser: as the Roadmap says.
  - **ZA-380 (Low, found while building) — fixed.** A refused dictionary item closed its panel as if saved; it stays
    open with the reasons. Not reproduced in the browser (the service refuses one only for a save hook's veto or a
    database error); the panel uses the same path as the language panel, which was (a language the site has).
  - **ZA-381 (Low, found while building) — fixed.** A refused user save said only "could not be saved"; the reasons
    are under the name and address, or in the notification. Test: `FieldValidationTests.Identity_errors_…` (the
    keys); browser.
  - **ZA-382 (Medium, found in the browser) — fixed.** A page refused for its URL threw on the next save, once the URL
    was corrected, when it held a value never saved before: `UpdateContentPropertyValues` added the editor's own
    value object, which EF tied to that save's page. It adds a copy. Test: `ZA382_…` (SQLite, PostgreSQL, SQL Server).
  - **ZA-384 (Medium, the phase's `/audit changed`) — fixed.** A new page refused for its URL and saved again inserted its
    content type twice (the alias lookup tracked it); a dictionary item refused at a text and saved again from its
    open panel added the item twice. The alias is read untracked, the dictionary save adds copies. Tests:
    `ContentIntegrityTests.ZA384_…`, `FieldValidationTests.ZA384_…` (a save-hook veto on the text).
  - **ZA-385 (Medium, audit, older) — fixed.** A required property of a composition was never checked. Test:
    `FieldValidationTests.ZA385_…`.
  - **ZA-386 (Low, audit) — fixed.** The phase's edges (messages kept on another item or a reload, a deleted
    property's message in the summary, a property's service message on a tab not drawn, the clear-before-value order,
    the focus script's errors and timing, docs). Tests: `FormValidationTests` (two new), `FieldValidationTests.Your_accounts_…`.
  - Recorded: ZA-387 (Low, older, Phase 12: synchronous EF queries on three save paths); ZP-071, ZP-072 proposed.
  - Recorded: ZA-383 (Low, needs repro, Phase 12: a property added on a composition's tab moves to another tab on
    save, older); ZP-070 (a pattern check per property with its own message, Umbraco's property validation; Phase 12).

- **Roadmap Phase 10q (2026-11-28, an image cropper: crops and a focal point as data; ZP-020 adopted at the owner's
  word, D240–D244; `/audit changed` over 16d98f3+wt on branch `phase-10q`, in parallel with 10m–10p).** Release notes
  and the full account in the Roadmap's "Phase 10q". A fresh diff reviewer and a unit reviewer; the browser walk was
  the builder's (own headless Chromium: keyboard, axe-core, the front end). After the fixes: Release build 0 warnings;
  full suite 1872 (all pass, none skipped) on SQLite, PostgreSQL, SQL Server LocalDB and Redis; template smoke test
  passes. Merged after Phase 10o (conflicts only in the docs, both sides kept, no code changed): 1901 (all pass,
  none skipped) on the same four; template smoke test and the commit-back step test pass.
  - **ZP-020 — built.** The Image Cropper editor (`ZauberCMS.ImageCropper`), its value in Umbraco's shape, the crop
    step in front of ImageResize (`rmode=crop`, `rxy`, `cc`), the crop helpers and `IImageUrlGenerator`. Tests:
    `ImageCropperValueTests`, `ImageCropTests`, `ImageCropperPropertyTests`. Browser: as the Roadmap says.
  - **ZA-391 (High, audit, older than 10q) — fixed.** Restricted or recycled media was served to anyone through a
    `..%5C` address on Windows (the check matched the text, the file handlers resolved `..\`); seen on the dev site
    (404 for the file, 200 through `..%5C`, by static files, ImageResize and the crop step) and refused after the fix.
    `NormaliseMediaPath` resolves dot segments. Test: `RestrictedMediaTests.ZA391_…` (three databases).
  - **ZA-392 (Low, audit, older) — fixed.** `.webp` is an image type. Test: `ZA392_…`.
  - **ZA-393 (Low, audit, older, D63) — fixed.** `FolderFor` normalises as `NormaliseMediaPath`, so a `//` or dot
    segment address keeps its copies where the purge looks. Test: `ZA393_…`.
  - **ZA-394 (Medium, audit) — fixed.** Crop decodes limited to the processor count, the file read once, a turned
    image replacing the decoded one, a work every waiter left dropped before its decode, a failure with nobody waiting
    logged. Test: the one-copy test counts the decodes (`CropsMade`).
  - **ZA-395 (Medium, audit) — fixed.** Escape on a crop's area ends its editing and is marked handled, so a block's
    side panel stays open (D154). Browser: Escape on the page ends the crop and the focus goes to its card; in a side
    panel by the panel's `defaultPrevented` rule (not walked).
  - **ZA-396 (Low, audit) — fixed.** `+`/`-` one step; the cropper takes images by their file (WebP yes, SVG and TIFF
    no); an area of another shape shown trimmed as served (test: `D244_an_area_of_another_shape_…`); the focus after
    removing or choosing an image. Browser: each.
  - **ZA-397 (Low, audit) — fixed.** Docs (bounds, the view sample's inject, `GetCropArea`'s size, the release note, a
    comment) and tests (all eight EXIF orientations against a reference worked out pixel by pixel).
  - **Recorded:** ZA-390 (Medium, found while building, Phase 12): ImageResize drops a photo's EXIF orientation.
    **Proposed:** ZP-080 (crops on the Media Picker, a focal point on the media item), ZP-081 (signed image addresses).

- **Roadmap Phase 10o (2026-11-28, an Actions menu on the content and media pages; ZP-021 adopted at the owner's
  word, D220–D224; on branch `phase-10o` from 16d98f3, beside 10m, 10n, 10p and 10q).** Release notes and the full
  account in the Roadmap's "Phase 10o". `doublecheck`, then `/audit changed` over 16d98f3+wt (a fresh diff
  reviewer, a unit reviewer for U10, U11, U14; the orchestrator's browser walk). Nothing Critical or High. After the
  fixes: Release build 0 warnings; full suite 1810 (all pass, none skipped; 1781 before) on SQLite, PostgreSQL, SQL Server LocalDB and Redis;
  each fix's test seen failing with its fix taken out.
  - **ZP-021 — built.** "Actions" in the header of the content editor, the list view, the media item and folder
    pages, with the tree's `ITreeContextMenu` items for the stored item, from one source with the tree
    (`TreeContextMenuSource`); `ShowInActionsMenu` to opt out; the page goes to the parent when its item is binned.
    Tests: `EntityActionsMenuTests`, `TreeContextMenuDiscoveryTests`. Browser: as the Roadmap says, keyboard
    included.
  - **ZA-373 (Medium, audit, older) — fixed.** The bin's permanent Delete force-reloaded `/admin` (a binned page's
    own Delete missed its parent; from the bin's tree it dropped the open page's edits), and the editor showed
    "Unable to load content" for its page deleted for good. Test: `ZA373_…`; browser: parent opened, no reload.
  - **ZA-374 (Medium, audit) — fixed.** A plugin tree context menu whose constructor or `[Authorize]` check throws
    broke every content and media page (the Actions menu) and the tree: each item is built and checked on its own,
    left out and logged once. Test: `TreeContextMenuDiscoveryTests.ZA374_…`.
  - **ZA-375 (Medium, audit) — fixed.** Another user's delete took the page away with no word: a warning names the
    page and the user. Test: `ZA375_…` (the decision); not seen in a browser.
  - **ZA-376 (Low, audit) — fixed.** A page open from the bin left when a page above it was binned later: the group's
    shared `DateUpdated` stamp is required. Test: `ZA376_…`.
  - **ZA-377 (Low, audit) — fixed.** The list view did not show what its own Actions changed: it reloads on a change
    of its page or a child. Test: `ZA377_…`; browser: a page moved in appeared.
  - **ZA-379 (Low, audit) — fixed.** Edges: `ShowInActionsMenu` on a derived class (docs), a double script import, a
    page read on every delete anywhere (`DeleteConcerns`), tests that did not check the parent reads leave binned
    items out. Tests: `ZA379_…`, the D223 test.
  - Recorded: ZA-378 (Low, Phase 12), the content Delete's second change event (needs a public constructor change).
  - **ZA-370 (Medium, found while building, older) — fixed.** The media page's save wrote back the folder and sort
    order it was loaded with, undoing a Move or Sort made meanwhile (the tree, the page's Actions). The form takes
    the stored ones before saving. Test: `ZA370_…`; browser: moved and renamed on the same page, it stayed moved.
  - **ZA-371 — dropped.** Taken while building for "the media folder page does not follow deletes"; it does
    (`AppState.NotifyMediaDeleted` raises the change event too), so the subscription added for it was taken out.
  - Recorded: ZA-372 (Medium, Phase 12), the content editor's reload after an action drops unsaved edits.

- **Roadmap Phase 10k (2026-11-28, each back-office user's admin language; ZP-010 adopted at the owner's word,
  D180–D185; `/audit changed` over 65af181+wt on branch `phase-10k`).** Release notes and the full account in the
  Roadmap's "Phase 10k". A fresh diff reviewer and two unit reviewers (Core; Components), the orchestrator's browser
  walk. Nothing Critical or High. After the fixes: Release build 0 warnings; full suite 1669 (all pass, none
  skipped) on SQLite, PostgreSQL, SQL Server LocalDB and Redis; template smoke test passes; each fix's test seen
  failing with its fix taken out, where one could be.
  Merged onto Phases 10h audit, 10j, 10l and 10i (made from 65af181): 1781 on the same four, Release build 0
  warnings, template smoke test passes (Roadmap "Phase 10k", "Merged onto Phases 10h audit, 10j, 10l and 10i").
  - **ZP-010 — built.** A language per back-office user, stored in `ExtendedData` (no migration), listed from the
    `ZauberText` translations, applied by `CultureMiddleware` and `AdminCultureCircuitHandler` through the cache.
    Tests: `AdminLanguageTests` (the list with this assembly's `fr`/`fr-CA` files, the fallback, a request and a
    circuit in the user's language, the cache, the user page's D68 check; on the four databases),
    `AdminLanguagePickerTests`. Browser: as the Roadmap says.
  - **ZA-330 (Medium, found while building) — fixed.** `SaveUserAsync`/`CreateUpdateUserAsync` replaced the security
    stamp on every save that did not refresh the caller's sign-in: saving your own user page signed you out at the next
    stamp check, any save of another user's page signed them out. Now only another user's role change does (a name or
    address change replaces it through `UserManager`). Test: `ZA330_…` (profile-only saves keep it; added and removed
    roles and a new name replace it).
  - **ZA-331 (Medium, audit) — fixed.** The user page's save copied its whole `ExtendedData`, so a copy loaded before
    the newest change-email request dropped or reverted the pending address; with ZA-330's kept stamp the older link
    would then have been accepted. The stored pending change is kept. Test: `ZA331_…`.
  - **ZA-332 (Low, audit, older than 10k) — fixed.** A user save a save hook (or the database) refused for the profile
    values reported success, and the `User` cache stayed: the failure is returned, and the cache is cleared after
    `UserManager` stores the user. Test: `ZA332_…` (`RecordingUserSaveHook` vetoes the user row).
  - **ZA-334 (Low, audit) — fixed.** A throwing `IAdminLanguageService` took the user page or "Your account" with it
    (the picker shows a message and logs now); "Save language" reloaded with nothing changed (disabled until a
    language is picked); the circuit handler's comment said a failed lookup is retried. Test:
    `AdminLanguagePickerTests.ZA334_…`.
  - **ZA-335 (Low, audit) — fixed.** Docs (AdminUI.md and D183 on what ends sessions, the interface's namespace,
    Editors.md and the D72 row) and two tests that did not test what their names said.
  - Recorded: ZA-333 (Low, needs repro, Phase 12), the single-file publish's list.

- **Roadmap Phase 10i (2026-11-28, the accessibility pass, WCAG 2.1 AA, D150–D156).** Release notes in the
  Roadmap's "Phase 10i"; on its own branch (`phase-10i`, from b50f841). Full suite 1631 (all pass, none skipped) on SQLite, PostgreSQL, SQL Server LocalDB and Redis; Release build 0
  warnings; template smoke test passes. Merged onto Phases 11j, the 10h audit, 10j and 10l: 1732 on the same four,
  Release build 0 warnings, template smoke test and `tests/commit-back-test.sh` pass; ZA-270's text is a plural
  sentence with a counted phrase (D170, D172) and the SEO length warnings keep 10j's `L.Plural` (Roadmap "Phase 10i",
  "Merged onto Phases 11j, the 10h audit, 10j and 10l"). Browser: the keyboard walk and axe-core (WCAG 2.0/2.1 A and AA) on 16 screens,
  listed in the Roadmap's "Phase 10i" with what was not verified. Built by the coordinator (the shared components,
  the modal, the trees, the layout) and three area agents (editors and SEO; Content, Media and the dashboards;
  Structure, Settings, Users and the account pages), each with the same written conventions (AdminUI.md
  "Accessibility"). `doublecheck` self-review; `/audit changed` a diff reviewer and a product agent with the keyboard and axe, after two `doublecheck` reviewers: ZA-313 (High), ZA-314, ZA-315 (Medium) found and fixed; ZA-316…ZA-318 (Medium), ZA-319 (Low) recorded for Phase 12; ZP-021…ZP-026 proposed. **Phase 10 complete** (10–10l; 10k, each back-office user's admin language, in progress).
  - **ZA-128 (Low) — fixed.** Icon-only buttons named (`IconButton`, D151); clickable divs made buttons or links
    (`TreeButton`, the profile menu's Radzen items, the icon choosers, cards, swatches, D153); labels linked to their
    inputs and Radzen's inputs named the way each takes a name (`PropertyInfo For`, `DynamicContentProperty.PropertyName`,
    D152); side panels take the focus, keep Tab, close on Escape and give the focus back (D154); trees named and their
    context menu opened by the Menu key or Shift+F10 (D155); the account pages' `label for` ids, page titles, the
    divider's value, `lang` on the sign-out page; the role page's Sections and the Your-account forms (10g, 10g-2).
    Tests: `Accessibility/AccessibilityGuardTests` ×3 (every icon-only button in the shipped .razor files has a name;
    only buttons and links take a click; the scan finds both), `SharedAccessibilityTests` (icon button, tree button ×2,
    property info, the editor group, the sign-out page's language), `EditorsAndSeoTests`, `ContentAndMediaTests`,
    `StructureSettingsUsersAccountTests`; the browser walk in the Roadmap.
  - **ZA-194 (Low) — fixed.** With registration off, the registration page renders the not-found view in its own
    layout (`LayoutResolverService`), as `EntryPage` does; the 404 is unchanged. Tests `ZA194_…` and the
    no-not-found-view case; in the browser `/Account/Register` is the same page as an unknown address (404).
  - **ZA-261 (Low) — fixed.** The redirect panel's Domain list is named "Domain" (not the selected id) and every
    field there is labelled; the page checker's box is "Page address". Tests `ZA261_…` ×2.
  - **ZA-262 (Low) — fixed.** A list view's "Move to recycle bin" asks first, as the tree's Delete does; its click
    no longer reaches the row, which opened the page under the question (seen in the browser). Tests `ZA262_…` ×3 (the question, the row's name, a theory: moved only on yes);
    in the browser Enter on the button asks, with the focus in the question, and Escape keeps the page.
  - **ZA-263 (Low) — fixed.** The Open Graph picker takes one image only (`AllowedMediaTypes = [MediaType.Image]`).
    Test `ZA263_the_open_graph_image_picker_takes_one_image_and_no_other_media`.
  - **ZA-264 (Low) — fixed (D156).** `EditImage`, its commented-out button and its 15 texts removed (public type:
    release notes); an image cropper with crops as data is proposed (ZP-020).
  - **ZA-270 (Low) — fixed.** The "Show more" row's text is `shared_treeShowMore` (a plural sentence since the merge) through
    `TreeExtensions.ShowMoreText`; the templates take the localiser; `TreeLoadMore.Name` removed and its `NotText`
    line with it. Tests `ZA270_…` ×3 (the text with the counts, the three templates, the English text).
  - **ZA-310 (Low, found while building) — fixed.** `Admin/Shared/ExtendedDataEditor.razor`, public and unused, whose
    boxes and remove button did nothing: removed (release notes). The public-types snapshot shows it gone.
  - **ZA-312 (Low, found while building) — fixed.** The SEO property's change frequency and priority now report a
    change (they did not, so a save after changing only one of them kept the old value); checked in the browser.
  - **ZA-311 (Low) — recorded for Phase 12.** Radzen's tree expander (`role="presentation" aria-hidden="false"`) is
    axe's one critical result on the admin's trees; the accessibility tree is right.
  - **ZA-313 (High, found by the phase's audit; older, since a679705) — fixed.** Create Language always failed with
    "Language not found" (the panel sent a new language's made-up id). Test
    `ZA313_a_new_language_is_saved_without_an_id_so_the_service_creates_it`; in the browser a language was added.
  - **ZA-314 (Medium, found by the audit; new in 10i) — fixed.** Escape in Radzen's HTML editor or editable text
    closed the side panel and dropped its edits; Escape is now left to editable text and to a field being typed in.
    Checked in the browser (an editable probe in a panel, a text box, a button, an open drop-down).
  - **ZA-315 (Medium, found by the audit) — fixed.** The content type and role pages' property names and aliases
    were unreadable in the dark theme (fixed colours). Test `ZA315_…`; axe in the dark theme.
  - **Recorded by the audit for Phase 12:** ZA-316, ZA-317, ZA-318 (Medium), ZA-319 (Low); ZA-311 widened.
    Proposals ZP-021…ZP-026.
  - **The coordinator's additions from the Phase 10h audit** (its ZA-128 notes): the sign-out page's `<html>` has
    `lang`; the icon-only buttons the audit counted are named (the guard test covers every shipped .razor file); the
    ForgotPassword and ResetPassword `label for` point at real ids (only those lines changed, so the audit's
    ResetPassword change merges).

- **Roadmap Phase 10l (2026-11-28, the plural-form warning and the role-delete sentence, branch `phase-10l`; D190,
  D191).** Phase 10j's two proposals; the full account in the Roadmap's "Phase 10l". Release build 0 warnings; full
  suite 1682 (all pass, none skipped; 6 new) on SQLite, PostgreSQL, SQL Server LocalDB and Redis; template smoke test passes (the text registration is start-up);
  three mutations of the warning (none logged, the files with no culture judged by the asked culture, CLDR's rules in
  place of the registered ones) each failed a test.
  - **ZP-032 — adopted and built (D190).** A site's, plugin's or language pack's plural form of a category its
    language does not have (`ContextMenus.fr.resx` with `…_few`) is logged once, when the file is read, naming the
    key, the resource, the assembly, the culture and the language's forms; the files with no culture by English's.
    The forms come from `IPluralRules.GetCategories` (new, default: every category). Tests: `PluralTests.ZP032_…`
    (the test site's `ContextMenus.fr.resx` `_few` and `TestPlugin.resx` `_two`, once each over repeated lookups;
    ZauberCMS's own files in nine languages log nothing; the registered rules decide; rules that do not say or that
    throw).
  - **ZP-033 — adopted and built (D191).** The role-delete refusal is a sentence for pages only, media only or both,
    chosen by which count is 0, each with its forms. Tests: `SectionAccessTests.ZA202_…` (pages only) and `ZP033_…`
    (media only, then both) on SQLite, PostgreSQL and SQL Server; `PluralTests.D170_ZauberCMS_s_own_count_sentences_…`
    (each sentence's forms).
  - **ZA-340 (Low) — fixed (found while building).** `ZauberTextCatalog` cached each table with
    `ConcurrentDictionary.GetOrAdd`, whose factory runs once per caller in a race, so two first lookups of a culture
    at once read its files twice and logged their warnings (D162's, a key in two files) twice: a `Lazy` per table.
    Verified by reading (a race is not a deterministic test); the warnings' "once" over repeated lookups is tested.
- **Roadmap Phase 10j (2026-11-28, plural forms and a typed status redirect, branch `phase-10j`; D170–D173).**
  Release notes and the full account in the Roadmap's "Phase 10j". ZP-030 and ZP-031 (the Phase 10h audit's
  proposals) adopted and built; `/audit changed` over 65af181..wt by two unit reviewers (the mechanism; the converted
  sentences and the redirect) and a fresh diff reviewer. Release build 0 warnings; full suite 1676 (all pass, none
  skipped; 55 new) on SQLite, PostgreSQL, SQL Server LocalDB and Redis; template smoke test passes; the rule
  evaluator gives CLDR's answer for all 2,865 samples of its `plurals.xml`; mutations of the lookup, the evaluator,
  the guard and the redirect each failed a test.
  - **ZP-030 — adopted and built (D170–D172).** `L.Plural(key, count, …)` reads the form of the count's CLDR
    category (`key_one`, `key_few`, …) at each culture through the layers, then `key_other`, then the key; English's
    rule for the files with no culture. `IPluralRules` (default `CldrPluralRules`, CLDR 49's `plurals.xml` embedded)
    and `IPluralStringLocalizer` are replaceable. 41 plural keys; D160's `…One` keys are `_one` forms. Tests:
    `PluralTests` (the rules for English, French, Polish, Russian, Arabic, Welsh, Latvian, Portuguese, Japanese;
    every CLDR sample; fallback order; a site's one form over ZauberCMS's; Polish forms from a site satellite;
    replaced rules; a site's own and a wrapping localiser), the guard's `D170_…` synthetic files.
  - **ZP-031 — adopted and built (D173).** `RedirectToCurrentPageWithStatus(message, type, context)`; the untyped
    overloads documented, not obsolete. Test: `StatusMessageTests.ZP031_…` (the type cookie, the current page below
    the path base, cookies at the path base).
  - **ZA-320 (Low) — fixed.** `_zero` was also used for a count of 0 in any language, so in Latvian (whose CLDR zero
    is 0, 10–20, 30, …) a "No items" text showed for 10–20: `_zero` is CLDR's zero only. Tests: `PluralTests`, the
    guard's synthetic files.
  - **ZA-321 — dropped.** "pt-AO takes Brazil's rule": CLDR 49's parent locales for plurals are empty, so plural
    rules inherit by truncation (pt-AO → pt), as the code does.
  - **ZA-322 (Low) — fixed.** The guard did not see a text chosen by `count == 1`; `ContentTypeEditor.razor` chose
    "to a tab"/"to tabs" so. One sentence with the counted phrase `structure_reassignedTabs`; the guard's
    `CountChoice` check, seen failing on a `places.Count == 1 ?` put back.
  - **ZA-323 (Low) — fixed.** The guard let a sentence's English forms be split between Core's and Components' files:
    one file. Test: the guard's synthetic files.
  - **ZA-324 (Low) — fixed.** `PluralCategory`'s docs and AdminUI.md gave Russian, Czech and Latvian wrong numbers.
  - **ZA-325 (Low) — fixed.** ZauberCMS.Core's package licence is `MIT AND Unicode-3.0` (it ships CLDR's data with
    `LICENSE-Unicode.txt`); checked in the packed nuspec, no pack warning.
  - **ZA-326 (Low) — fixed.** Six `_one` forms without `{0}`: their comments tell a translator whose one is more than
    1 (French 0, Russian 21) to write it.
  - **ZA-327 (Low) — fixed.** `seo_checksTimedOut` and the "{1} failed" of the partial recycle-bin purge were count
    texts left without forms. Tests: the guard, `PluralTests`.
  - **ZA-328 (Low) — fixed.** No "0 Media Saved" success when no upload saved; a purge that deleted nothing is an
    error, not "Partially completed". Verified by reading and the build (no component harness for either).
  - **ZA-329 (Low) — fixed.** Two English `_one` forms never shown removed; the docs on a pre-forms translation of
    the key; a stale doc comment.
  - Proposals ZP-032 (warn on a form a language does not have) and ZP-033 (the role refusal without 0 counts)
    recorded.
- **The Phase 10h audit (2026-11-28, `/audit changed` over f7c38f2..b50f841: Phase 10h's four parts and Phase 11i's
  merge onto them; D160–D162).** Release notes and the full account in the Roadmap's "Phase 10h audit". Agent K
  (build, the suite on four databases, pattern counts, the packages' resources), four unit reviewers, a fresh diff
  reviewer, a verifier for ZA-307 and ZA-308. Nothing Critical or High; the merge points are clean. After the fixes:
  Release build 0 warnings; full suite 1599 (all pass, none skipped; 18 new) on SQLite, PostgreSQL, SQL Server LocalDB
  and Redis; template smoke test passes with a new check. Each fix's test was seen failing with its fix taken out
  (a mutation of each fix, all at once: 14 of the 19 new and changed checks failed; the other five pin behaviour
  that did not change), except ZA-308 (a no-op removed; the verifier's .NET 10 renderer probe). Merged after Phase
  11j (conflicts in the docs only): 1621 on the same four, template smoke test passes.
  - **ZA-300 (Medium) — fixed.** A `ZauberText` file named for a culture .NET does not know (`General.dk.resx`) is
    built into the assembly itself; the catalog read it as a file with no culture, so it replaced the English in every
    language. Skipped with a warning (D162). Test: `ZauberTextTests.ZA300_…` (test file `General.xx.resx`).
  - **ZA-301 (Medium) — fixed.** Radzen's bridge built a culture's table with `ToDictionary` over the localiser's
    `GetAllStrings`, uncaught, and Radzen catches nothing: a site's own localiser that throws there, or repeats a
    name, stopped every grid, dialog and date picker. First name wins; a failure is logged and leaves Radzen its
    English. Test: `RadzenTextLocalizerTests` ×2.
  - **ZA-302 (Low) — fixed.** A missing key took every lock of the reported-keys dictionary on each read; and
    `ExtensionManager.Text` (D122) needed the localiser in DI, so a hand-built `ExtensionManager` made a concurrency
    conflict throw out of `SaveChangesAndLog`: Core's English (`CoreText`) is the fallback. Tests:
    `ZauberTextTests.ZA302_…`, `CoreMessageTextTests.ZA302_…`.
  - **ZA-303 (Low) — fixed.** The guard (D94) counted no arguments against placeholders and did not scan
    `ZauberCMS` (`Routes.razor`); `ZA303_every_literal_key_is_read_with_one_argument_per_placeholder` does, and
    checks that every text with placeholders formats. Today's tree had no mismatch (1,672 reads). Seen failing with a
    call's argument taken out.
  - **ZA-304 (Low) — fixed.** `membership_passwordResetDone` (shown as markup by `StatusMessage`) is built through
    `EmailHtml.Paragraph` (sentence encoded, link tags inserted); `EmailHtml` keeps every language's letters
    (`HtmlEncoder.Create(UnicodeRanges.All)`) and, for a translation whose placeholders do not match or leave the
    link open, logs and uses Core's English. Tests: `EmailHtmlTests` ×5, the message in `StartingRoleTests`.
  - **ZA-305 (Low) — fixed.** "all 1 items" / "1 items deleted": `…One` keys (D160); "Seo" → "SEO", seven "Url" →
    "URL" (the guard checks both now); the concurrency message no longer names the C# type; "please log in". Tests:
    the guard, `CoreMessageTextTests.ZA305_…`.
  - **ZA-306 (Low) — fixed.** A damaged reset link (code not Base64Url) threw from `ResetPassword.razor` and showed
    the error page; it says the link is not valid (`account_resetCodeInvalid`). Tests: `ResetPasswordLinkTests` ×3,
    the template smoke test.
  - **ZA-307 (Low) — fixed.** The request cultures were the languages at start-up, so the account, fallback and
    sign-out pages ignored a language added later until a restart; `SiteLanguagesRequestCultureProvider` keeps them
    the site's languages as they are now (D161, Umbraco's `DynamicRequestCultureProviderBase` way). Tests:
    `RequestCultureTests` ×2 (the real middleware).
  - **ZA-308 (Low) — fixed.** `SectionLayout`'s `OnInitialized` set the admin culture, which never reached the
    render, under a misleading comment: removed. Verified by the verifier's probe; `AdminCultureCircuitHandler`
    covers every circuit activity.
  - **ZA-309 (Low) — fixed.** D132's text (the set-password email is sent at registration, in the request's
    culture); 10h-4's release notes (`MessagesAsString`, the `Identity.StatusMessageType` cookie); the SEO, Rating,
    Custom Component Picker and API Key Picker editors gained the `Name`/`Description` setters D120 promises;
    Editors.md on subclassing an editor; Installer.md and AGENTS.md wording. Test:
    `EditorConstructionTests.ZA309_…`.
  - Status of open items: ZA-128 (extended: the sign-out page's `lang`, six icon buttons, two pages' `label for`),
    ZA-194, ZA-261…ZA-264, ZA-270 (10i) still open; ZA-251, ZA-252 (open at the audit's base) fixed by Phase 11j,
    which merged first. ZP-030 (plural forms) and ZP-031 (a
    typed `RedirectToCurrentPageWithStatus`) proposed.

- **Roadmap Phase 11j (2026-11-28, front-end path base and sign-in cookies, D140–D143).** Release notes in the
  Roadmap's "Phase 11j". Full suite 1559 (all pass, none skipped) on SQLite, PostgreSQL, SQL Server LocalDB and
  Redis; Release build 0 warnings; template smoke test passes. Each fix's tests were seen failing with the fix taken
  out (the sanitiser's rewrite, the redirect's path base, the cookie feature, the middleware's line in
  `AddZauberCms<T>`, a site's own feature kept, the status cookie's builder, two of the sample site's fixes for the
  source scan). `/audit changed`: a diff reviewer given the code and two unit reviewers (U1/U7, U2/U3/U9/U16), each
  reproducing in a worktree of its own. Merged onto Phase 10h (made from 5da6e2a): 1603 on the same four, template
  smoke test and `tests/commit-back-test.sh` (55 checks) pass; 10h-4's status message type cookie
  (`Identity.StatusMessageType`, written with the same builder) is now deleted at the path base too, and
  `PathBaseCookieTests` ZA290 covers both cookies (seen failing without it under `/site`).
  - **ZA-251 (Low) — fixed.** A page's link is `NavigationManager.ToSiteUrl(content)` (D140); the template's layout
    and the sample site use it. The default sanitiser renders a rich-text page link (`a[data-contentid]`) below the
    request's or circuit's path base, stored HTML unchanged, typed links as typed (D141). An SEO redirect's target on
    the site is sent below `Request.PathBase` (D142). Tests: `Security/PathBaseNavigationTests` ZA251 ×13 and the
    source scan over the template and the sample site, `Seo/RedirectAndCultureTests` ZA251. Browser: the dev site under
    `/site` (menu, brand, blog previews, breadcrumb, a rich-text page link on the page and in a block preview, a
    redirect).
  - **ZA-252 (Low) — fixed.** Reproduced: ASP.NET Core 10 reads the last cookie of a repeated name; Chromium sends the
    longer path first. `PathBaseCookiesMiddleware` (internal, right after the forwarded headers) reads the first of
    each name under a path base; the root is unchanged; names unchanged (D143). Tests:
    `Security/PathBaseCookieTests` ZA252 ×5 (incl. sign-in and antiforgery over HTTP, the whole `AddZauberCms<T>`
    pipeline). Browser: the installer's post and a sign-in under `/site` with another site's cookies at `/`.
  - **ZA-290 (Low, found while building) — fixed.** The account pages' status message cookie was written and deleted
    at `/` (a plain `CookieBuilder`), so under a path base it reached every site on the host; now at the path base
    (`RequestPathBaseCookieBuilder`), deleted at the same path. Test: `PathBaseCookieTests` ZA290 ×2.
  - **ZA-291 (Medium, found by the audit) — fixed.** The phase's new docs and a comment said `Zauber:ForwardedHeaders`
    applies `X-Forwarded-Prefix`; it reads For and Proto only (reproduced by the unit reviewer). FrontEnd.md now says
    a proxy that takes the prefix off needs the site's own `UseForwardedHeaders` with `XForwardedPrefix`. Docs only.
  - **ZA-292 (Low, found by the audit) — fixed.** Sanitising the default sanitiser's result again gave page links the
    path base twice (reproduced). No ZauberCMS code does; `IHtmlSanitizerService`'s doc and FrontEnd.md say the
    result is for the page it is rendered on.
  - **ZA-293 (Low, found by the audit) — fixed.** Nothing pinned `PathBaseCookiesMiddleware`'s place in
    `AddZauberCms<T>`: `ZA252_the_whole_pipeline_reads_the_sites_antiforgery_cookie_under_a_path_base` runs the
    whole pipeline (no database, the installer's form under `/site`, an empty static web assets manifest for the
    test assembly); it fails with the line taken out.
  - **ZA-294 (Low, found by the audit) — fixed.** A cookies feature a site set before `AddZauberCms<T>` was replaced
    under a path base; now only the framework's own is, which is also the way back to the framework's rule. Test:
    `PathBaseCookieTests` ZA294.
  - **ZA-295 (Low, found by the audit) — fixed (documented).** The first-wins rule reads a stale cookie when the site
    writes its own above its path base (`Cookie.Path = "/"`) or two differ only by Domain; FrontEnd.md says so and
    gives the way back (ZA-294).
  - **ZA-296 (Low, found by the audit) — fixed.** The new sitemap dialog's default Domain was scheme and host only;
    it is the site's base address now. Browser: `http://127.0.0.1:5370/site` under `/site`.
  - **ZA-297 (Low, found by the audit) — fixed.** The source scan missed `Assets["/…"]`, `srcset`, `url(/…)` in
    styles and stylesheets, and `GetMediaItems` fallbacks from the host's root; it flags the sample site's seven at
    `b50f841` now (two seen failing).
  - **ZA-298 (Low, found by the audit) — fixed.** The obsolete `Url()` extension's message pointed component links at
    `ContentUrl.SiteRelative`; it names `NavigationManager.ToSiteUrl(content)`.
  - Checked, not filed: the second parse of the Cookie header under a path base (+0.6 µs typical, measured). Raised,
    not numbered: a site's own sanitiser could reuse the page-link rewrite (D141 says it does it itself).

- **Roadmap Phase 11i (2026-11-28, start-up, path base and rate-limit leftovers, D100–D104).** Release notes in the
  Roadmap's "Phase 11i". Full suite 1537 (all pass, none skipped) on SQLite, PostgreSQL, SQL Server LocalDB and
  Redis; Release build 0 warnings; template smoke test passes. Merged onto Phase 10h (made from f7c38f2): 1581 on
  the same four, template smoke test and `tests/commit-back-test.sh` (55 checks) pass; the navigation lines 10h
  localised keep both its text and `ToSiteUrl` (Roadmap "Phase 11i", "Merged onto Phase 10h"). Each fix's tests were seen failing with the fix taken
  out (the web root, the ImageResize check, the keyed policies, the refresh and sign-out redirects, the sign-in's
  default return address, the email links, one navigation for the source scan). `/audit changed`: a diff reviewer
  given the code and a unit reviewer for U1/U7, each reproducing in a worktree of its own.
  - **ZA-217 (Low) — fixed.** A host with no web root gets `<content root>/wwwroot`, created, as its web root
    (static web assets kept behind it); a folder that cannot be made stops the start naming it (D100). Tests:
    `Bootstrap/WebRootTests` ×4 (the start and the resizer's paths, a file written later served, static web assets
    kept, a file in the way, a web root of the host's own kept).
  - **ZA-219 (Low) — fixed.** `NavigationManager.ToSiteUrl`/`GetReturnUrl`; every admin and account navigation, link,
    image and Radzen path to a site path, the sign-in refreshes, `AuthController`'s redirects and sign-out form, a
    sign-in's default return address, `ToAbsoluteUrl` and the confirmation link keep the path base (D101). Tests:
    `Security/PathBaseNavigationTests` (helpers, email links, the endpoints over HTTP under `UsePathBase`, a source
    scan that flags 66 of the fixed places at `f7c38f2`), `Security/SectionAccessTests` ZA219 ×3 providers. Browser:
    the dev site under `/site` (sign-in, sections, trees, Create Content, a role change's refresh, sign-out).
  - **ZA-235 (Low) — fixed.** Five `Zauber:ImageResize` numbers checked with the Zauber settings, naming the setting
    (D102). Tests: `Bootstrap/ImageResizeSettingsCheckTests` ×13 (each range at start, the edges, the same refusals as
    ImageResize's own validator over a sweep of values).
  - **ZA-250 (Low, found while building) — fixed.** The commit-back step's fifth refused push no longer says it
    fetches again. Test: a check in `tests/commit-back-test.sh`.
  - **ZA-253 (Low, audit) — fixed.** The external sign-in passed its query's return address straight on and the
    registration took one from the form; `IdentityRedirectManager` threw on an address it could not read (an error
    page after the sign-in); `ToLocalReturnUrl` let `/\t/host` through (a browser reads it as `//host`). Both pages
    use `ToLocalReturnUrl`, the redirect sends such an address home, and a control character is refused. Tests:
    `Security/PathBaseNavigationTests` ZA253 ×7.
  - **Audit fixes in the phase's own code (no ID).** The Block List preview's stylesheets keep the path base;
    `ToSiteUrl` gives a path from the host's root (no scheme or host from the request); the source scan covers
    `RedirectTo`, ternaries, attributes in C# strings, `href="/"` and scripts; the `Zauber:SiteUrl` doc says to put
    the path base in it.
  - **ZP-002 — adopted and built (D103).** `tests/commit-back-test.sh`, 11 cases, 55 checks, run by CI's build job;
    Git Bash (bash 5.2.37, git 2.51.2, gawk) and the .NET SDK container (Ubuntu 24.04, bash 5.2.21, git 2.43, mawk);
    shellcheck 0.11.0 and actionlint 1.7.12 clean; four injected defects caught. CI itself not run (GitHub only).
  - **ZP-003 — adopted and built (D104).** The `login`/`register` policies are keyed `IRateLimiterPolicy<string>`
    registrations a site replaces. Tests: `Security/RateLimitPolicyTests` ×3 (over HTTP for a site's own policies).
  - **ZA-251 and ZA-252 (Low) — recorded**, for Phase 11j (assigned at the merge onto 10h; recorded for Phase 12).

- **Roadmap Phase 10h-4 (2026-11-28, Structure, Settings, Users, the layout, the account pages and Core's messages
  localised, D37, D130–D132).** Details and release notes in the Roadmap's "Phase 10h-4". Full suite 1521 on its
  branch (all pass, none skipped) on SQLite, PostgreSQL, SQL Server LocalDB and Redis; Release build 0 warnings;
  template smoke test passes (with a new check, ZA-284); `doublecheck` self-review and an independent review of the diff.
  - **ZA-129 (Low) — fixed** (confirmed at the merge onto 10h-2 and 10h-3, with the leftovers below). 350 keys in
    Components' Structure, Settings, Users, Layout, Account and Core's Membership, Sections, Email, Languages, Audit,
    Tags; the account forms' validation through ZauberCMS's attributes (D130), Identity's messages through
    `ZauberIdentityErrorDescriber` (D131), the emails encoded and in the sender's culture (D132). Verified: the guard
    with 33 folders in its 10h-4 block; `AccountTextCultureTests` (French through the bootstrap, Identity's English
    and codes kept), `AccountParameterValidationTests`, `AccountLayoutCultureTests`; the browser walk in the Roadmap.
    Converted at the merge (Roadmap "Phase 10h-4", "Merged onto Phases 10h-2 and 10h-3"): `Admin/
    DynamicContentProperty.razor`'s boundary names (Layout; the guard's 10h-4 block lists `ZauberCMS.Components/
    Admin` now, 34 folders), `NavigationItem`'s `[Required]` as `[ZauberRequired]` (field names `shared_navigationItem*`;
    test `AccountTextCultureTests.The_navigation_item_dialog_s_required_fields_follow_the_culture`), and the API Key
    Picker moved to the Editors area with D120's constructors (`EditorConstructionTests` covers every editor now); the
    Google Maps warning was already 10h-3's. Full suite after the merge 1533 (all pass, none skipped) on SQLite,
    PostgreSQL, SQL Server LocalDB and Redis; template smoke test passes.
  - **ZA-271 (Low, found by 10h-3) — fixed by D131.** ASP.NET Identity's messages in the installer and on the
    account pages are ZauberCMS's text through `ZauberIdentityErrorDescriber`, Umbraco's way (its back-office and
    members describers): the English file holds Identity's sentences, translated like any key, and Identity's codes
    stay. The installer's password check uses the `UserManager`'s validators, which take the registered describer.
    Verified: `AccountTextCultureTests.ZA271_the_installer_s_password_check_gives_Identity_s_messages_in_the_culture`
    (a site's French through the bootstrap) and `D131_…` (every message overridden, Identity's English and codes).
  - **ZA-280 (Low) — fixed.** A status message on the account pages was red only when it started with the English
    "Error". The type travels with it (`RedirectToWithStatus(uri, message, type, context)`, `StatusMessage.MessageType`;
    the old rule stays for messages written without one). Verified: `StatusMessageTests`.
  - **ZA-281 (Low) — fixed.** The content type page deleted the type before its confirm, whatever the answer. Verified
    in the browser (No keeps the type).
  - **ZA-282 (Low) — fixed.** Language dialogs: the dictionary columns' tooltips, the edit panel's title, a refused
    save that closed the panel unsaid. Verified in the browser.
  - **ZA-283 (Low) — fixed.** `MessagesAsString` gave only the success messages when there were several: a refusal
    for more than one reason showed as an empty alert or notification. Verified: `MessagesAsStringTests`; the browser
    ("Your account" lists three of Identity's password rules).
  - **ZA-284 (High) — fixed.** The reset-password page threw a `NullReferenceException` for every link with a code
    (its form model was made in `OnParametersSet`, after `OnInitialized` used it), so "Forgot your password" and the
    set-password email (D22) could not be used; since the .NET 10 update, before the rework. Verified: the page with a
    code answered the exception before the fix and the form after it (the dev site); the template smoke test now
    opens it from a link; the browser (an invalid code gives "Invalid token.").

- **Roadmap Phase 10h-3 (2026-11-28, admin localisation: the property editors and the installer, D37, D120–D122).**
  Release notes in the Roadmap's "Phase 10h-3". Full suite 1505 on its branch (all pass, none skipped) on SQLite,
  PostgreSQL, SQL Server LocalDB and Redis, 1510 after the merge onto 10h-2; Release build 0 warnings; template
  smoke test passes; `doublecheck` self-review, with an independent reviewer over the editors' diff (its findings
  fixed: setters kept, D120; the root-content keys renamed; the undo/redo switch labels kept; every editor's
  constructor path tested).
  - **ZA-129 (Low) — in progress, stays open until 10h-4.** Converted: `Editors` but `Dialogs` and the API-key
    picker (area Editors, 270 keys; 269 after the merge, the upload editor's no-storage refusal being 10h-2's
    `media_noStorageProvider`), the installer (Core area Installer, 126 keys), Core's `Shared`, `Extensions`,
    `Data` messages (Core area Shared, 4 keys). Tests: `Components.Tests/Editors/EditorConstructionTests` (an editor
    made with `new` keeps its English and alias; discovery's and Blazor's construction give every built-in editor
    and both toolbar items the site's localiser; a set name wins); `InstallerMiddlewareTests.D95_…` (a site's
    French file and `AdminDefaultLanguage` `fr` give a French installer page whatever the browser asks);
    `DatabaseSetupTests` (a form check's message is text). Browser (scratch copies, ports 5330/5331): the installer
    from an empty site to `/admin` and its error and manual pages; the editors' names, 19 settings panels, the SEO
    tabs, the block list and the RTE's Insert Media and Insert Link panels; English, no raw keys.
  - **ZA-270, ZA-271 (Low) — recorded for Phase 10i:** the trees' "Show more" row; Identity's own messages.
  - **ZA-264 (Low) — moved from Phase 12 to Phase 10i** at this merge (owner: every Phase 10/11 finding is done in
    those phases; decide Umbraco's way: Umbraco never edits the stored file, crops are data).

- **Roadmap Phase 10h-2 (2026-11-28, admin localisation: Content, Media, the editor dialogs and SEO, D37, D110,
  D111).** Release notes in the Roadmap's "Phase 10h-2". Full suite 1505 on its branch (all pass, none skipped) on
  SQLite, PostgreSQL, SQL Server LocalDB and Redis; Release build 0 warnings; `doublecheck` self-review (three
  independent diff reviewers).
  - **ZA-129 (Low) — in progress, stays open until 10h-4.** The Content and Media sections, the editor dialogs, the
    SEO screens and Core's content, media, storage and SEO text go through `IStringLocalizer<ZauberText>` (about
    340 texts, areas Content, Media, EditorDialogs, Seo). Verified: the guard (`ZauberTextResourceTests`, the
    part's folders in `ConvertedFolders`, Core's too), `CoreMessageTextTests` (a discovered SEO check answers in
    each call's culture, a site's French through the bootstrap) and the browser (every screen of the part in
    English, no raw keys).
  - **ZA-260 (Low) — fixed.** A content type import collected its warnings (a composition, child or parent type,
    language or property the site lacks) in a result it never returned; they go back with the save's result.
    Verified: `ContentDataTests.ZA260_…`.
  - Recorded: ZA-261, ZA-262, ZA-263 (Phase 10i), ZA-264 (Phase 12).

- **Roadmap Phase 10h-1 (2026-11-28, admin localisation: the mechanism and the first screens, D37, D90–D97).**
  Release notes in the Roadmap's "Phase 10h-1". Full suite 1377 on its branch (all pass, none skipped) on SQLite,
  PostgreSQL, SQL Server LocalDB and Redis; Release build 0 warnings; template smoke test passes; `doublecheck`
  self-review.
  - **ZA-129 (Low) — in progress, stays open until 10h-4.** The mechanism (`IStringLocalizer<ZauberText>`, `.resx`
    per area in `ZauberText` folders, layered site → plugins → ZauberCMS, English fallback; Radzen's own text
    through `radzen_*`), every area's English file, the shared `General` vocabulary, and the first screens:
    `Admin/Dashboards`, `Shared`, `Admin/Shared`, `Modal`, `Trees`, `ContextMenus`, `DataSources`, Components'
    `Core`, the section names and nav group headings (Users' for 10h-4). Tests: `Localization/ZauberTextTests` (a
    site's French wins, `fr-CA` before `fr`, an untranslated key and a plugin's untranslated key stay English, the
    layer order, the localiser's missing key and bad placeholders, the bootstrap's two localisers and a Radzen key);
    `Localization/ZauberTextResourceTests` (the guard, D94: file naming, one file per key, placeholders, keys the
    code asks for exist, keys are used, the English is in the built assemblies, no hard-coded text in the converted
    folders; its heuristic was checked against four unconverted folders, where it reported 249 texts). Browser
    (scratch copy of `app.db`, temporary site files): a site's English override of a section name, a dashboard tab
    and Radzen's empty-grid text showed; the converted screens, menus, a confirm, a side panel and a notification
    showed English with no raw keys (the Roadmap's "Phase 10h-1" lists what was and was not checked).
  - **ZP-010 proposed:** a per-user admin language (D96).
  - **Merged onto Phases 10g-2 and 11h** (made alongside them from 7442f14): the tests' `AdminRenderer.AddImportedServices` (10g-2's helper, which `ModalHostDisposalTests` uses too) registers ZauberCMS's text, since every component now injects `L`; 10g-2 and 11h added no text in the folders 10h-1 converted, so the guard passes unchanged, and their new text stays with its part (10g-2's with 10h-4, 11h's storage refusal with 10h-2). Full suite after the merge
    1500 (all pass, none skipped) on the same four.

- **Roadmap Phase 11h (2026-11-28, the Phase 11 audit's leftovers, D80–D83).** Release notes in the Roadmap's
  "Phase 11h". Full suite 1400 on its branch (all pass, none skipped) on SQLite, PostgreSQL, SQL Server LocalDB and
  Redis; Release build 0 warnings; vulnerable packages 0; template smoke test passes. `/audit changed` over the
  phase: a diff reviewer given the code and a unit reviewer for bootstrap and settings, each reproducing in a
  worktree of its own.
  - **ZA-191 (Low) — fixed.** `GetContentFromRequestParameters.IgnoreInternalRedirect` returns the page at the
    address itself, for the URL lookup and a content finder's page; cached apart (D80). Tests:
    `Content/ContentIntegrityTests` ZA191 ×3 (×3 providers), `Content/ContentFinderTests` ZA191; seen failing with
    the condition reverted.
  - **ZA-192 (Low) — fixed.** Settings set in code reach ImageResize, Identity, the rate limits, the Redis address and
    detailed errors (`IConfigureOptions` over `IOptions<ZauberSettings>`); the database and Redis on or off come from
    configuration, with start-up warnings (D81). Tests: `Bootstrap/SettingsInCodeTests` ZA192 ×13 (the rate limit
    over HTTP on Kestrel); 9 fail on the old bootstrap.
  - **ZA-195 (Low) — fixed.** CI's commit-back replays the bump on the newest `main-static`, keeping a higher version
    and a person's change, with retries (D82). Checked: actionlint 1.7.12 and shellcheck 0.11.0 clean; the stamp and
    commit-back steps run as written against a bare origin in the .NET SDK container, 35 checks over 9 cases (the old
    step conflicted in the first); again by the diff reviewer on Ubuntu 24.04. CI itself not run (nothing pushed to
    `main-static`). Test: `Packaging/BuildBaselineTests` ZA195 (fails on the old workflow).
  - **ZA-196 (Low) — fixed.** A blank storage provider is a start-up warning and an upload or file delete is refused
    naming the setting; a blank email provider sends none and a send throws `InvalidOperationException` naming it;
    `ProviderService.GetRequiredStorageProvider()`/`GetRequiredEmailProvider()` (D83). Tests:
    `Bootstrap/BlankProviderTests` ZA196 ×7 (with a source scan for `StorageProvider!`/`EmailProvider!`); the upload
    case and the scan fail with the fix reverted.
  - **ZA-230 (Low, found while building) — fixed.** `Zauber:ShowDetailedErrors` never reached static rendering
    (ASP.NET's post-configure of `RazorComponentsServiceOptions` reset it); now a post-configure step. Tests:
    `SettingsInCodeTests` detailed errors ×4.
  - **ZA-231 (Low, audit) — fixed.** A configuration source added after `builder.AddZauberCms()` was reported as a
    change made in code, wrongly for the connection string the DbContexts use: the database settings are compared
    with the configuration at `AddZauberCms(app)`, and the Redis messages name code or the later source; the template's
    `Program.cs` says to add sources first. Tests: `SettingsInCodeTests` ZA231 ×3; all three fail with the old compare.
  - **ZA-232 (Low, audit) — fixed.** The comment that a site's own `Configure<T>` always wins (untrue for the rate-limit
    policies and detailed errors) says what happens. No test (a comment).
  - **ZA-233 (Low, audit; the old step had it too) — fixed.** The commit-back stops with a warning when `main-static`
    no longer contains the commit built, instead of replaying commits a rollback removed. Checked: simulation case 9;
    `BuildBaselineTests` ZA195 pins the order.
  - **ZA-234 (Low, audit) — fixed.** The commit-back's messages: a replay with nothing left says so, a refused push is
    "refused", not "moved". Checked: simulation cases 5 and 6.
  - Recorded: **ZA-235** (Low, older) out-of-range `Zauber:ImageResize` values are not named at start-up (Phase 12).
  - **ZP-002 and ZP-003 (proposals) — recorded**, owner decision: run CI's commit-back step in a test against a
    local origin instead of pinning its text; let a site replace the `login`/`register` rate-limit policies. Numbered
    at the merge (no ZP range was reserved on the branch).
  - **Merged onto Phase 10g-2** (made alongside it from 7442f14): 10g-2's change-of-address email in `EmailService`
    used `providerService.EmailProvider!`, which the ZA-196 source scan refuses; it calls `GetRequiredEmailProvider()`
    as the other sends do. Full suite after the merge 1489 (all pass, none skipped) on the same four.

- **Roadmap Phase 10g-2 (2026-11-28, back-office roles follow-ups, D72–D73).** Release notes in the Roadmap's
  "Phase 10g-2". Full suite 1455 (all pass, none skipped) on SQLite, PostgreSQL, SQL Server LocalDB and Redis;
  Release build 0 warnings; template smoke test passes; checked in a browser on a scratch site (the Roadmap's Phase
  10g-2 lists what). The picker (ZA-214 ×3), header (ZA-215) and modal (ZA-197) tests were seen failing with their fix
  reverted; the rest test code new in the part.
  - **ZP-001 (proposal) — built (D72).** "Your account" for every back-office user: name, address by link, password
    with the current one. Tests: `Membership/CurrentUserAccountTests` ×3 providers; browser (as an Editor).
  - **ZA-214 (Low) — fixed (D73).** API keys by name: `IApiKeyService`; the picker and TinyMCE's settings store the
    name, older values read as they are and replaced by the name at the next save; Global Settings never sends a saved
    value back. Tests: `Editors/ApiKeysPickerTests` ×6, `Security/ApiKeyServiceTests`; browser (no value in the HTML,
    names stored, an old value converted).
  - **ZA-215 (Low) — fixed.** `SectionLinks` catches, logs and offers "try again"; the profile menu reads nothing;
    `Routes.razor` puts an `AdminErrorBoundary` round the admin's route, a fresh one after each failed page; the
    circuit's stamp check keeps the sign-in when it cannot read the user (found by the audit). Tests:
    `Shared/SectionChecksInBoundaryTests` ×3, `Membership/RevalidationTests`; browser (both failures shown in place,
    the circuit kept, "Try again" recovered).
  - **ZA-216 (Low, found while building) — fixed.** `Zauber:ApiKeys` in the shipped `appsettings.json` had been read
    by nothing since the keys moved to Global Settings (2024); `ZauberSettings.ApiKeys` reads it again and it wins
    (D73). Test: `ApiKeyServiceTests`.
  - **ZA-197 (Low, moved from 10i) — fixed.** The vendored modal unsubscribes on dispose, ignores a navigation that
    reaches it disposed, cancels its open panels and disposes a late script module; found live when the router's new
    boundary removed the layout and the next navigation ended the circuit. Test: `Shared/ModalHostDisposalTests`;
    browser (navigation after the error, a panel opened once).
  - **ZA-218 (Medium, audit) — fixed.** The refresh endpoint was `[Authorize]`, so a cookie older than the stamp
    check's five minutes was refused before the ticket was read and the user signed out after changing their own
    password; it now reads the refused cookie and renews it only with a ticket for the same user. The confirmation
    page renewed with the user the stamp check had loaded (old stamp); it loads it fresh. Tests:
    `Membership/RefreshSignInTests` ×2 (the renewal from a refused cookie; another user's ticket or none refused).
  - **Audit fixes in the part's own code (no ID).** Password checks one at a time (a lost lockout count); the panel
    ignores a second click while a change runs; only the newest change-email link works; names over 150 characters
    refused; an audit row that cannot be written is logged; the link built from `Zauber:SiteUrl` when a circuit has no
    request; the panel's navigations keep the path base; Google Maps waits for its key; the user's own page in Users
    sends address and password changes to the panel. Tests: `CurrentUserAccountTests` (newest link, taken address,
    no request, name length).
  - **ZA-217 (Low) and ZA-219 (Low) — recorded**, Phase 12.

- **Roadmap Phase 10g (2026-11-28, back-office access per section and role, D38, D66–D71).** Release notes in the
  Roadmap's "Phase 10g". Full suite 1366 (all pass, none skipped) on SQLite, PostgreSQL, SQL Server LocalDB and
  Redis; Release build 0 warnings; template smoke test passes; checked in a browser on a scratch site (the Roadmap's
  Phase 10g lists what). The ZA-188, ZA-200, ZA-202, ZA-207 and D67-media tests were seen failing with their fix
  reverted; the rest test code new in the phase.
  - **ZA-188 (Low) — fixed.** `EntryPage` runs the page's role check before choosing a view, the MissingView too.
    Tests: `Content/RestrictedPageViewTests` (anonymous visitor: nothing of the page, sent on; a member: shown).
  - **ZA-199 (Low, found while building) — fixed.** `App.razor`, `Routes.razor` and the two culture circuit handlers
    tested `NavigationManager.Uri` (with the path base) for `/admin`; now `AdminAccess.IsAdminPath(NavigationManager)`,
    and `<base href>` is the request's path base. Tests: `Security/AdminAccessTests` ZA199 ×7. Not run under a real
    path base.
  - **ZA-200 (Low, found while building) — fixed.** The role editor set `DeleteRoleParameters.RoleId`, which
    `DeleteRoleAsync` never read; `RoleId` is read when `Id` is empty and is `[Obsolete]`. Test: `SectionAccessTests` ZA200.
  - **ZA-201 (Low, found while building) — fixed.** The login page passes its `returnUrl` on, when it is on this site
    (`NavigationManager.ToLocalReturnUrl`). Tests: `AdminAccessTests` ZA201 ×14; browser (sign in from
    `/admin/settings/languages` returns there).
  - **ZA-202 (High, audit) — fixed.** Deleting a role removed its page and media links, which made what it restricted
    public: `DeleteRoleAsync` refuses while any are restricted to it; the role page confirms. Test: `SectionAccessTests` ZA202 ×3 providers; browser (the confirmation).
  - **ZA-203 (High, audit) — fixed.** `CanEditUserAsync` refuses a user who opens a section the editor cannot. Test: ZA203.
  - **ZA-204 (High, audit) — fixed.** The Editor Notes property and dialog render the note through
    `IHtmlSanitizerService`. Verified by reading (no component test harness; the sanitiser is tested elsewhere).
  - **ZA-205 (Medium, audit) — fixed.** The D68 checks read the editor's stored roles (by the sign-in's user id). Test: ZA205.
  - **ZA-206 (Medium, audit) — fixed (D71).** The starting role opens no section; saving sections on it is refused.
    Test: ZA206; browser (the Member role page shows the note, no boxes).
  - **ZA-207 (Medium, audit) — fixed.** Role save and delete clear the `Media` prefix. Test: ZA207 ×3 providers.
  - **ZA-208 (Medium, audit) — fixed.** The role editor clears its tab index when it loads another role. By reading.
  - **ZA-209 (Low, audit) — fixed.** `AdminExtensionAccess` applies a type's `[Authorize]` to nav items, nav group
    actions, dashboards and tree context menus. Tests: `ZauberCMS.Components.Tests` `AdminExtensionAccessTests`;
    browser (Global Settings item and its group hidden from a Settings user).
  - **ZA-210 (Low, audit) — fixed.** A signed-in visitor outside a page's roles goes to the access-denied page; its
    "Sign in with another account" signs out first. By reading.
  - **ZA-211 (Low, audit) — fixed.** `ToLocalReturnUrl` keeps the path base and refuses `//host`. Tests: ZA201/ZA211.
  - **ZA-212 (Low, audit) — fixed.** The change-password dialog uses its own scope and a password box. By reading.
  - **ZA-213 (Low, audit) — fixed.** The ChangeTab dialog lost its stray route. Test: the admin-pages test.
  - **ZA-214, ZA-215 (Low) — recorded**, Phase 12. **ZP-001** proposed (own profile for every back-office user).

- **Roadmap Phase 10f-2 (2026-11-27, front-end cache and domains).** Release notes in the Roadmap's "Phase 10f-2".
  The fix-dependent tests were seen failing with their fix reverted (the helper and provider tests are controls).
  Full suite 1221 (all pass, none skipped) on SQLite, PostgreSQL, SQL Server LocalDB and Redis; Release build 0
  warnings; checked on the dev site (made-up Host headers and spellings of `/about` all 200, a missing page 404).
  - **ZA-187 (Medium) — fixed (D64).** `GetContentFromRequestAsync` matches the domain first and keys the lookup on
    the time window, the domain's id, the normalised slug and the flags (`ContentService.EntryCacheKey`), not the
    whole address. Tests: `Shared/QueryAndCacheTests` ZA187 ×2 on three databases (five hosts, ports and spellings of
    a page on no domain: one entry; a domain's ports and host spellings: one, the hosts on no domain: one more).
  - **ZA-190 (Low) — fixed (D64).** New `NavigationManager.GetContentRequestUrl()` gives the address without the path
    base; `ContentCultureCircuitHandler` and `EntryPage` pass it, as the middlewares pass `HttpRequest.Path`. Tests:
    `Seo/ContentCultureTests` ZA190 (a domain with a path under `/site`: request and circuit get its language) and
    the helper ×5.
  - **ZA-189 (Low) — fixed (D65).** `RedirectMiddleware` loads every redirect (`Amount = int.MaxValue`), not the
    newest 5000. Tests: `Seo/RedirectDomainTests` ZA189 (5002 redirects: the oldest exact and regex ones fire),
    `Data/ProviderQueryTests` ZA189 (the uncapped query on each provider).

- **Roadmap Phase 10f-1 (2026-11-27, hooks and deletes).** Release notes in the Roadmap's "Phase 10f-1". Each test
  was seen failing with its fix reverted (controls pass both ways). Full suite 1205 (all pass, none skipped) on
  SQLite, PostgreSQL, SQL Server LocalDB and Redis; Release build 0 warnings; template smoke test passes; checked on
  the dev site (a resized image's copy written to its image's cache folder).
  - **ZA-163 (Low) — fixed (D62).** New discovered `IAfterEntityCommit<T>`: `SaveChangesAndLog` runs it right after
    the save when no transaction is open, otherwise the `AfterCommitHooks` transaction interceptor (added by the three
    DbContexts) runs it when the caller's transaction commits and drops it on a rollback, failed commit or dispose.
    A throwing hook is logged and the others run. `IAfterEntitySave<T>` unchanged. Tests:
    `Shared/AfterCommitHookTests` ×8 on three databases (a media purge whose file can't be removed is rolled back and
    never reaches the hook; the deferral reverted made four fail).
  - **ZA-155 (Low) — fixed (D63).** The resizer's cache is wrapped (`ResizedImageCache`) so each image's copies sit in
    a folder named by a hash of its path; `DiskStorageProvider.DeleteFile` removes it, `SaveFile` over the same name
    removes the old copies. Tests: `Media/ResizedCopiesTests` ×4 through ImageResize's real resizer (with the removal
    reverted the purge and overwrite cases fail).
  - **ZA-193 (Low) — fixed.** `DeleteDomainAsync` deletes the domain's redirects as tracked rows in the same change
    (audit row each), so the hooks see them, a veto keeps everything, and the `SeoRedirect` cache is cleared. Tests:
    `Seo/RedirectDomainTests` ZA193 ×2 (both fail with the database cascade left to do it).

- **Phase 11 audit follow-ups (2026-11-27, the owner's answers to the audit's two questions).** Release notes in the
  Roadmap's "Phase 11 audit follow-ups". Each test was seen failing with its fix reverted. Full suite 1175 (all
  pass, none skipped) on SQLite, PostgreSQL, SQL Server LocalDB and Redis; Release build 0 warnings; checked on the
  dev site (the jobs' "off" log lines, the sign-out POST 400 without a token).
  - **ZA-185 (Medium) — behaviour fixed (D60; the audit had documented it).** `AddZauberCms` registers MVC's view
    features (`AddMvcCore().AddViews()`, no Razor view engine), so a site's or plugin's controller with
    `[ValidateAntiForgeryToken]`/`[AutoValidateAntiforgeryToken]` answers 400 without a token instead of 500, and
    `[IgnoreAntiforgeryToken]` opts an action out. The "documented only" wording in the 11e release notes,
    FrontEnd.md and AGENTS.md is replaced. Test: `Bootstrap/SiteControllerAntiforgeryTests` ZA185 ×2, over HTTP on
    Kestrel with a test controller (400 without a token, 200 with one; 500 with the registration reverted).
  - **ZA-198 (Low) — fixed (D61).** `Zauber:Jobs:DailyCleanup` and `Zauber:Jobs:SitemapGenerator` (default `true`, in
    the three shipped appsettings files): a job that is off logs one line when the site starts and returns, so one
    server of a web farm can run the daily clean-up. The other hosted service (the Redis cache-clear listener) and
    the admin culture circuit handler are not jobs and have no switch. Test: `Bootstrap/BackgroundJobsTests` ZA198
    ×8 (defaults, the registered hosted services are exactly the two jobs, off finishes at once, on keeps running;
    the daily job kept running with its check reverted); `AppSettingsParityTests` pass with the new keys.

- **Phase 11 audit (2026-11-27, `/audit changed` over 2f4dc41..773505c, mode fix).** Release notes in the Roadmap's
  "Phase 11 audit" notes. Every fix has a regression test that was seen failing with the fix reverted (the two
  ZA-176 controls pass both ways, as they should). Full suite 1165 (all pass, none skipped) on SQLite, PostgreSQL,
  SQL Server LocalDB and Redis; Release build 0 warnings.
  - **ZA-169 (Medium) — fixed.** Under nested domains (`example.com`, `example.com/fr`) `RedirectMiddleware` took a
    request to be on both, so the shorter domain's redirect won on `/fr/…` and a loop across the two was saved and
    bounced visitors (reproduced). The request is now on the longest matching domain (`DomainMatching.FindDomain`,
    as content routing); `RedirectRules.FindLoop(redirect, others, domains)` follows the chain per host and works out
    the domain at each step, and `SeoService.SaveRedirectAsync` passes the domains (the old overload stays). Tests:
    `Seo/RedirectDomainTests` ZA169 ×5.
  - **ZA-170 (Medium) — fixed.** A domain saved as `https://example.com`, `example.com.`, `example.com/` or
    `example.com:8080` (the dialog's own example) matched nothing; since 11a its redirects never fired (reproduced).
    `DomainMatching.Normalize` (internal) at match time; stored rows unchanged; a domain with a port matches only that
    port. The dialog's help text says so. Tests: ZA170 ×4.
  - **ZA-171 (Medium) — fixed.** `RenderSeoTags` declared a content-finder page's stored URL as canonical and
    `og:url` (in FrontEnd.md's own example a 404). It reads the cascaded `EntryModel` and uses the address asked for
    without its query string. Tests: `Seo/SeoTagsTests` (rendered with `HtmlRenderer` on a real site).
  - **ZA-176 (Medium) — fixed.** `AddZauberCms(app)` read the options (validation) before writing the bootstrap's
    warnings, so a failing setting lost them and reached only stderr; and a plugin built against 4.x whose public type
    implements a contract moved in 11e made `GetExportedTypes` (discovery, Blazor's router) throw a `TypeLoadException`
    naming neither (reproduced with a run-time-built assembly). Now the warnings are written first, a failing setting
    is logged as critical (`ZauberCMS.Startup`) and rethrown, and `ExtensionManager.EnsurePublicTypesLoad` stops the
    start naming the assembly and the type; non-public unloadable types still only warn. Tests:
    `Bootstrap/StartupDiagnosticsTests` ZA176 ×4; a template site with a bad culture wrote the critical line to its log.
  - **ZA-177 (Medium) — fixed.** `release.ps1` had a literal TAB in the template site's path (from 9234170): the
    script stamped two files and stopped (reproduced on a copy). Test: `BuildBaselineTests` ZA177 (every stamped path
    exists, no control characters).
  - **ZA-178 (Medium) — fixed.** The publish job did not check that HEAD contains the newest version tag, so rerunning
    an older run after a newer release published older code under a newer version. It now fails unless
    `git merge-base --is-ancestor <newest tag> HEAD`; a rerun of the tagged commit is unchanged. Checked with a scratch
    repository and bare origin (9 cases; before the fix two published old code); `actionlint` clean. Test:
    `BuildBaselineTests` ZA178. The 15 existing tags are all on `main-static`.
  - **ZA-185 (Medium) — fixed by documentation; behaviour is an owner question.** Since 11e (`AddControllers`) a
    site's or plugin's `[ValidateAntiForgeryToken]`/`[AutoValidateAntiforgeryToken]` action answers 500 (reproduced
    on the real bootstrap; `AddMvcCore().AddViews()` restores it). The 11e release notes and FrontEnd.md now say so.
  - **ZA-172, ZA-173, ZA-174 (Low) — fixed.** Content finders are disposed after the lookup; a lookup from inside a
    finder does not run the finders again (it recursed 25 levels in a throwaway test) and `EntryPage` passes the
    request's token; a finder language that is not a culture is ignored with one warning, and the XML doc and
    FrontEnd.md say the finder's language wins. Tests: `Content/ContentFinderTests` ZA172–ZA174.
  - **ZA-175 (Low) — fixed.** `GetCachedDomainsAsync` (now per request with domain redirects, per miss with finders)
    built a DbContext and rendered SQL for the key on every hit; one fixed key under the `Domain` prefix, which domain
    saves clear. Test: ZA175.
  - **ZA-179, ZA-180, ZA-181, ZA-182, ZA-183 (Low) — fixed.** The `AdminDefaultLanguage` error gives the runtime's
    reason and names invariant-globalization mode (was "'en-US' is not a culture name such as en-US"); NU1900 is not
    a build error; the smoke test prints the site's stderr and log tail on a failure (normal run passes on Windows
    PowerShell 5.1); `FluentValidation.IValidator`1` is in `ExtensionManager.DiscoveryInterfaces` (a non-public
    validator is a start-up warning); `NoCacheInvalidationBus` and `RedisCacheInvalidationBus` are public (D53),
    snapshot updated. Tests: ZA179 ×2, ZA180, ZA182, the public-types snapshot.
  - **ZA-184, ZA-186 (Low) — fixed (docs).** The import comment said a content-type import cannot be left half done
    (two saves); AGENTS.md said there is no content-finder pipeline; the audit runbook pointed at `Core/Modal`; the
    11d, 11e and 11f release notes missed list layering across configuration sources, the blank provider, the
    antiforgery attributes and the replacement for `AssemblyManager.Assemblies`. Services.md and Standards.md
    describe redirect domains, list layering and the blank provider.
  - Dropped or downgraded on verification: a `www.` mismatch and upper-case domains (match as designed); the stale
    redirect cache after a domain delete is a nit (recorded with the hooks gap as ZA-193); the registration page's
    not-found layout is older than Phase 11 (ZA-194).

- **Phase 11g (2026-11-27): content finders, the service split, custom components, the DbContext pattern
  (Roadmap D55–D59).** Details and the release notes in the Roadmap's Phase 11g notes.
  - **Content finders (owner request, D55) — added.** `IContentFinder`, discovered, run in
    `IContentService.GetContentFromRequestAsync` after the URL lookup finds no live page; the page is loaded again
    under the live rule. Verified by `Content/ContentFinderTests` (9: hit, miss, order, a throwing finder and
    constructor, unpublished / recycled / unknown pages, cache, language, home page) and on the dev site with a
    scratch finder (200 with the route values in the view, a throwing finder logged and the address 404).
  - **ZA-125 [Low] Very large classes; `Content.Url` obsolete with no exit — fixed.** `ContentService` and
    `MembershipService` split into partial-class files by concern (D56; same types, constructors and members,
    pinned by `CoreSurfaceTests`). `Content.Url` is the stored URL and not obsolete; the `Url()` extension is
    obsolete with the exit in its message (D57); callers migrated, the pragmas for it removed, no schema change.
    Verified by the build (no CS0618 suppressions left for it), `CoreSurfaceTests` and the full suite.
  - **ZA-126 [Low] Interactive custom components receive the whole `Content` graph — fixed.**
    `ICustomContentComponent.ContentId` replaces `Content`; `RenderCustomContent` passes only the id (D58). Verified
    by `Content/CustomContentComponentTests` (HtmlRenderer on a real site) and on the dev site: the contact form's
    prerender descriptor 7046 → 777 characters, the form filled in and sent in a browser.
  - **`IDbContextFactory` (known deviation in Standards.md) — closed, not adopted (D59).** The scope per operation
    picks the provider per scope (installer, no-database start) and shares its context with Identity's stores;
    the deviation row is gone and the pattern is written down in Standards.md §3 and Services.md.
- **Phase 11f (2026-11-27): public surface and API conventions (Roadmap D53–D54).** Details and the release notes
  in the Roadmap's Phase 11f notes.
  - **ZA-092 [Medium] Core exposes hundreds of public types — fixed.** The rule for what is public is written down
    (Standards.md §1, D53: what a site builds on stays public, service implementations included, as in Umbraco;
    EF mappings, migrations, design-time factories, wired middleware, ZauberCMS's own hosted services, circuit
    handlers and start-up plugins, and plumbing are internal; no `InternalsVisibleTo` between packages). Public
    types, from the assemblies' metadata: Core 429 → 375, Components 278 → 274, Routing and ZauberCMS unchanged
    (Razor components only). `AssemblyManager` is internal without its unused public mutable caches; three unused
    public types are `[Obsolete]` (D50). `migrations.ps1` makes each new migration internal. Verified:
    `Bootstrap/PublicApiTests` (the public types equal `Bootstrap/Snapshots/PublicTypes.txt`; no public plumbing
    kind; every built-in extension type public; EF lists exactly the internal migrations and applies every internal
    mapping on SQL Server, SQLite and PostgreSQL), the script run on all three providers (an empty migration came
    out internal, then removed), `dotnet ef migrations list`, the full suite, the template smoke test and the dev
    site.
  - **ZA-124 [Low] API convention drift — fixed.** D54, Standards.md §11: `QueryContentParameters` has
    `IncludeDeleted`/`OnlyDeleted` with `IsDeleted` as an `[Obsolete]` alias (defaults unchanged); the `Cached`
    defaults stay, under a written rule, each pinned; `AddAudit` takes `CancellationToken cancellationToken =
    default` instead of `CancellationToken?`, `Export/ImportContentTypeAsync` take and forward a token,
    `SaveChangesAndLog` and `IQueryModel.ExecuteQuery` default theirs; discovery interfaces stay where they are, by
    feature, with the convention for new ones. Verified: `Bootstrap/ApiConventionTests` (recycle-bin defaults and
    names, `Cached` defaults, token shape over every public method, a token on every service interface's async
    method) and `ContentSoftDeleteTests` (the new flags and the alias for `false`, `true`, `null`).
- **Phase 11e (2026-11-27): the MVC path removed, UI contracts out of Core (Roadmap D51–D52).** Details and the
  release notes in the Roadmap's Phase 11e notes.
  - **ZA-090 [Medium] Unwired MVC rendering path ships as public API — fixed.** Removed (not made obsolete, D52):
    `IContentFinder`, `ContentFinderPipeline`, `DefaultContentFinder`, `ZauberRouteValueTransformer`,
    `ZauberCMS.Core.Rendering`, `HtmlHelperExtensions`, `RenderExtensions`, Routing's `Views/` and view components,
    `IContentBlockView.RenderMode`, the commented-out routes, their registrations and Routing's
    `AddRazorSupportForMvc`. Nothing live used them (grep over every project, the template, tests and docs;
    `IContentFinder` was never a listed extension point). `AddControllersWithViews` became `AddControllers`; a
    before/after list of the bootstrap's registrations showed 51 MVC view services gone, so `IMemoryCache` and a
    memory `IDistributedCache` are registered explicitly, and the sign-out POST checks its antiforgery token itself
    (`[ValidateAntiForgeryToken]` needs the view services: it answered 500 without them, found by the new test).
    Verified: `Bootstrap/CoreSurfaceTests` ZA090 (no MVC types or compiled views, the caches, Redis's cache kept,
    the sign-out over HTTP: 400 without, 302 with the token; 500 with the attribute back), the full suite, the
    template smoke test, and the dev site (front-end pages, blocks, 404, media resize, account pages, admin, sign-out).
  - **ZA-091 [Medium] Core's public contracts depend on Radzen and Blazored.Modal types — fixed.** `IContentProperty`,
    `ISectionNavGroupAction`, `DialogExtensions`, `NotificationServiceExtensions`, `TreeExtensions`,
    `GetPropertySettings(this IContentProperty)` (now `ContentPropertyExtensions`), `ValidateService<T>`,
    `MediaValidationService` and the vendored modal moved to ZauberCMS.Components under their old full names (D51);
    their registrations moved to the Components start-up plugin `AdminUiStartup`; Radzen.Blazor moved from Core's
    package references to Components'. Verified: `Bootstrap/CoreSurfaceTests` ZA091 (Core references neither Radzen
    nor Components and has no `Blazored*` type, the 16 moved names in Components, the services registered, discovery
    finds the editors and group actions), `PersistedTypeNameTests` unchanged, the full suite, the template smoke
    test, and the dev site in a browser (a block's side panel with the modal's script and CSS from Components, the
    group "…" actions, a Radzen notification).
- **Phase 11d (2026-11-27): start-up and DI (Roadmap D48–D50).** Details in the Roadmap's Phase 11d notes. Also
  fixed: the CI run of 11c (2cd1fb6) failed on Linux, `PackageContentsTests.ZA119…` built the icon's path with the
  `\` of the MSBuild item, which on Linux is part of a file name; the test now turns it into the platform's separator.
  - **ZA-120 [Low] Discovery and configuration fail silently or late — fixed.** Settings are validated at start-up
    (`ZauberSettingsValidator`, `ValidateOnStart`, and read first in `AddZauberCms(app)`): a `Zauber:Plugins:*`
    name that no discovered provider has (it threw `KeyNotFoundException` at first use) or an
    `AdminDefaultLanguage` that is not a culture stops the start with the setting, the value and the providers
    found; `ProviderService` gives the same message. Settings that do nothing as written (a `SiteUrl` that is not
    an http(s) address, a fallback view or account layout that is not found) are start-up warnings. The bootstrap
    collects what it skips (types that cannot load, an `IStartupPlugin`/`IExternalAuthenticationProvider` without
    a parameterless ctor, a non-public extension type in a site or plugin assembly) in `StartupMessages`, which
    `AddZauberCms(app)` logs (category `ZauberCMS.Startup`); a bootstrap ctor that throws names its type. The type
    cache was keyed by `T` alone: a call with a predicate, or for non-public types, got the dictionary of an
    earlier call, and `SetAssemblies` never cleared it (a second host in one process with other assemblies saw the
    first one's types); now keyed by (type, exported only), only searches without a predicate are cached, the
    caches are cleared by `SetAssemblies`, and callers get a copy. Verified: `StartupDiagnosticsTests` (ZA120:
    mistyped storage and email provider, culture, defaults/installer/blank provider pass, the three shipped
    `appsettings.json` files pass with no warning, the warnings, the runtime message, the collected and logged
    warnings, the interface list, the cache); the cache test failed with the old cache key. Dev site: a mistyped
    `Zauber__Plugins__StorageProvider` stops the start with the message; `Zauber__SiteUrl=www.example.com` logs
    the warning; the shipped settings log no warning.
  - **ZA-121 [Low] DI leftovers — fixed.** Removed the scoped `HttpClient` (base address from the request's Host
    header; an injected `HttpClient` is now the framework's default client from `AddHttpClient`), the
    `IUserEmailStore<User>` registration (`UserEmailStore` `[Obsolete]`), and the second `SignInManager`
    registration (`AddSignInManager<ZauberSignInManager>()`). `IdentityUserAccessor` and `ContentNavGroup.Actions`
    are `[Obsolete]`; the accessor stays registered. Every caller was grepped (Core, Components, Routing, ZauberCMS,
    Web, Template, tests): none. Verified: `StartupDiagnosticsTests.ZA121…` (one `SignInManager<User>`, the same
    instance as `ZauberSignInManager`; failed with the old double registration).
  - **ZA-167 [Low] A list setting adds to its defaults — fixed.** `ZauberSettingsBinding` reads the section for the
    bootstrap and for `IOptions<ZauberSettings>`: after binding, every list the configuration sets replaces the
    property (the binder appends to a pre-filled list); a list it does not set keeps its default; dictionaries are
    left merged. Verified: `StartupDiagnosticsTests.ZA167…` (`["uploads"]` replaces the default in `ZauberSettings`
    and in ImageResize's options; the shipped three roots once each; a guard over every list setting with a
    default), all three failed without the replacement; dev site resizes a `/media` image.

- **Phase 11c (2026-11-27): packaging and the template (Roadmap D45–D47).** Details in the Roadmap's Phase 11c
  notes. Every package was packed from the previous commit and from this one and the contents compared.
  - **ZA-087 [Medium] Components package leaks npm manifests — fixed.** `package.json` / `package-lock.json` are
    `None` items (were content: packed as `content/` and `contentFiles/` into every site); the machine-specific
    exclusion is gone. Verified: the package's file list and nuspec before and after (both files and the
    `contentFiles` section gone); `PackageContentsTests.ZA087…` (failed on the previous commit).
  - **ZA-094 [Medium] Template pins an SDK-internal asset package — fixed.** The template site sets
    `RequiresAspNetWebAssets` instead of pinning `Microsoft.AspNetCore.App.Internal.Assets` 10.0.0; the SDK
    restores the version it ships (10.0.15 with SDK 10.0.404, seen in the site's `project.assets.json`). Verified:
    the template smoke test (the published site contains `_framework/blazor.web.js`, the fingerprinted and plain
    addresses answer 200 with the 200 KB script); `PackageContentsTests.ZA094…`.
  - **ZA-118 [Low] Packaged `appsettings.json` has no `Zauber:ImageResize` section — fixed.** Added, the same as the
    template's. Verified: the parity test that waited for it is un-skipped and passes.
  - **ZA-119 [Low] Package metadata gaps and csproj cruft — fixed (D45).** Readme (`ReadMe.md`), icon (the
    template's existing logo), Source Link, `.snupkg` symbol packages, deterministic CI builds, all in
    `Directory.Build.props`; `CopyNuGetPackage` and CI handle the `.snupkg`. `NoWarn CS0618` removed from Components
    (one use, the content editor's URL field, suppressed locally with the reason). Components, Routing and
    ZauberCMS no longer repeat Core's packages; dead csproj entries removed. Verified: nuspecs before and after
    (`<readme>`, `<icon>`, fewer dependencies), the Core `.snupkg` PDB holds the Source Link map to the commit,
    Release build 0 warnings, the smoke test loads every admin script and style (Radzen, BlazorMonaco, Components)
    through the shorter dependency lists; `PackageContentsTests.ZA119…` (three tests).
  - **ZA-123 [Low] Template and sample rough edges — fixed (D47).** Launch profiles `https` / `http` (was
    "Umbraco.Web.UI"); `template/.gitignore` added and packed (`NoDefaultExcludes`); `/Home/Error` was already gone
    (Phase 10e). Verified: the smoke test finds the `.gitignore` in a new site and no "Umbraco" profile;
    `PackageContentsTests.ZA123…`.
  - **ZA-168 [Low] Shipped logging settings broken on Linux — found and fixed.** `Logs\log.txt` made a file named
    `Logs\log<date>.txt` in a Linux site's content root; the `WithThreadId` / `WithMachineName` enrichers had no
    package and were skipped. Now `Logs/log.txt` and `FromLogContext`, the same in the three `appsettings.json`
    files. Verified: `AppSettingsParityTests.ZA168…` (failed on the previous commit); the smoke test's log check
    on Linux (PowerShell 7 in `mcr.microsoft.com/dotnet/sdk:10.0`) and Windows; the dev site writes `Logs/`.
  - **Template smoke test (Phase 2, deferred here) — built (D46).** `tests/template-smoke.ps1`, a CI step in the
    build job. Verified: passes on Windows PowerShell 5.1 and in the Linux SDK container with PowerShell 7.6
    (44 checks, 54 s with an empty NuGet cache); afterwards the NuGet cache, the `bin` folders and the machine's
    installed templates were as before. Not run on GitHub yet.
  - **ZA-167 [Low] new, open (Phase 11d):** `ImageResize:ContentRoots` is appended to its defaults by the binder.

- **Phase 11b (2026-11-27): engineering baseline, CI and release hardening (Roadmap D43–D44).** Details in the
  Roadmap's Phase 11b notes.
  - **ZA-131 [Low] Engineering baseline still absent — fixed (D43).** Root `Directory.Build.props` (framework,
    nullable, analysers at `AnalysisLevel` 10.0 with Recommended Globalization/Performance/Reliability/Security/Usage
    rules, warnings as errors except NU1901–NU1904, NuGet audit, the four packages' one version and metadata, the
    `CopyNuGetPackage` target), `Directory.Packages.props` (central package management), `.editorconfig`,
    `.gitattributes` (`* text=auto`: renormalising changes no tracked file), `global.json` SDK pin (10.0.400,
    `latestFeature`), and a CI scan that fails on vulnerable packages, direct or transitive. `ZauberCMS.Template/`
    has its own stop files, so the template package and site are untouched. About 100 analyser hits fixed (culture
    in keys, attributes and parsing, ordinal comparisons, `Count`/`Length`, statics, `Regex.Count`, exception
    types), a few suppressed at the site with the reason. Verified: Release build 0 warnings (also
    `--no-incremental`); the four packages and the template packed before and after have the same nuspecs and
    file lists (sizes equal except the assemblies); `dotnet msbuild -getProperty` shows the template site outside
    the root settings; `Packaging/BuildBaselineTests` and `Shared/CultureInvariantTests` (the two culture tests
    failed on the old code: "1.5" read as 15 under de-DE, a soft hyphen dropped the first letter).
  - **ZA-089 [Medium] CI can publish one version built from two commits — fixed (D44).** The publish job pushes
    the version's tag before it builds; a tag on another commit, or one pushed meanwhile, stops the run. Packages
    are checked and pushed in dependency order; `--skip-duplicate` only on a rerun of the tagged commit. Verified:
    the version, stamp and commit-back steps run as written against a scratch repository and bare origin (first
    release, rerun, partial failure then a new commit gets the next version, tag pushed between fetch and push
    rejected, among 13 cases); actionlint 1.7.12 with shellcheck 0.11.0 clean; `BuildBaselineTests` (tag before
    build and pushes, dependency order). CI itself not run: it runs on GitHub only, and nothing was pushed to
    `main-static`.
  - **ZA-109 [Low] CI and release script hardening — fixed.** Workflow `permissions: contents: read`, `contents:
    write` only for publishing; actions pinned by commit (checkout v7.0.1, setup-dotnet v6.1.0) with the build
    job's checkout keeping no credentials; `paths-ignore` for documentation; prerelease-safe parsing (`X.Y.Z-label`
    published once, a non-semver version fails); `release.ps1` stamps `Directory.Build.props` and the template's
    csprojs keeping each file's bytes and encoding (no blank line per run; the 40 it had added removed). Verified:
    the scratch-repository runs above (prerelease, second push of a prerelease, non-semver), actionlint, and
    `release.ps1`'s functions against copies of its three files (round trip byte for byte).
- **Phase 11a (2026-11-27): the not-found page and redirect domains (Roadmap D41–D42).** Details in the Roadmap's
  Phase 11a notes.
  - **ZA-164 [Medium] The front end's "not found" page is sent with an empty body — fixed.** Reproduced with curl
    on the dev site (`/nope-page`: 404, `Content-Length: 0`) and in a bare .NET 10 Blazor app: .NET 10's
    `RazorComponentEndpointInvoker` drops the HTML of a static render that ends at 404 (not re-executed, no
    `NotFoundPage`), for status-code pages. New `HttpContext.SetStatusCodeWhenResponseStarts` sets the status from
    `Response.OnStarting`, and only on a response still at 200; `EntryPage` sets 404 for any not-found view, and
    `NotFound404` and the closed registration page use it. Verified: `Bootstrap/NotFoundStatusTests` over real HTTP
    (Kestrel), and curl on the dev site in Development and Production (`/nope-page` 404 with the view's HTML).
  - **ZA-165 [Low] A redirect's domain is ignored — fixed (D42).** `RedirectMiddleware` applies a redirect with a
    domain only on requests on that domain (the domains read from the cached list, only when a redirect has one);
    for the same address the domain's redirect wins over one for all; `RedirectRules.FindLoop` follows the same
    rules. Verified: `Seo/RedirectDomainTests` (middleware on the real bootstrap, domains saved through
    `SaveDomainAsync`).
  - **ZA-166 [Low] A domain's path matched characters, and the first of two matching domains won — found and
    fixed.** `example.com/en` matched `/english`; with `example.com` and `example.com/fr`, the list order decided.
    New internal `DomainMatching` (whole segments, longest domain) is used by content routing and redirects.
    Verified: `Seo/RedirectDomainTests` ZA166 cases.

- **Owner decisions (2026-11-27): no Backlog.** Its items moved to Roadmap Phases 10f (ZA-155, ZA-163), 10g
  (back-office roles, D38), 10h (ZA-129, D37) and 10i (ZA-128).
  - **ZA-151 [Low] The installer's pages cannot be restyled or extended — declined (D39).** The owner does not want
    it; `IInstallService` stays replaceable.
  - Phase 7's open questions closed as built; the installer keeps writing `appsettings.json` (D40).

- **Phase 10e (2026-11-27): front end, security and identity hardening (Roadmap D33–D36).** Checked in a browser on
  a scratch copy of the sample site in Production mode unless a line says tests only; details in the Roadmap's
  Phase 10e notes.
  - **ZA-095 [Medium] Admin and reserved paths matched as a bare prefix — fixed.** `SitePaths.IsSystemPath`
    (whole segments; `/_blazor` added). `/administration` rendered the admin before (200, seen on the previous
    commit) and is an ordinary page now.
  - **ZA-098 [Medium] No working front-end error page — fixed (D33).** Outside Development: the content page at
    `Zauber:ErrorPagePath` (default `/error`), else the built-in page, both with 500; seen for a throwing GET and a
    throwing form post, with and without an `/error` page. Found on the way and fixed: the culture and redirect
    middleware caught a page's exception and ran the page a second time.
  - **ZA-116 [Low] "?" made a redirect a regex; no loop guard — fixed (D34).** Nullable `IsRegex` column (three
    migrations; old rows keep the old guess), a switch in the dialog, loops refused on save in the middleware's
    order, no redirect of an address to itself. Seen: an exact `/old-search?q=1` redirect and a refused loop.
  - **ZA-033 [Low] Deleted users kept their personal data — fixed (D35).** Deleting erases the person
    (`UserAnonymiser`); refused for your own account and the last administrator. Seen: an admin delete left
    `deleted-<id>` with no email or password and an audit row without personal data. Users deleted before v5 are
    left as they are (owner: no erase on upgrade).
  - **ZA-104 [Low] Image resizing upscaled; cache unbounded — fixed (D36).** `AllowUpscale` false, `MaxCacheBytes`
    2 GB (tests only).
  - **ZA-150 [Low] A form-protection token could be reused for 12 hours — fixed.** `TryUseToken` and
    `FormProtectionResult.AlreadyUsed`, remembered by the decrypted value. Seen: a second visitor sending a used
    token was refused and given a new one.
  - **ZA-106 [Low] Login revealed unconfirmed accounts and resent without limit — fixed.** Lockout, then password,
    before "isn't confirmed"; resend at most every 10 minutes (tests only).
  - **ZA-030 [Low] Logout by GET from another site — fixed.** Auto-submit only for `Sec-Fetch-Site`
    same-origin/none or a same-host Referer; the page cannot be framed. Seen over HTTP for both headers.
  - **ZA-105 [Low] `ExternalLoginAsync` created accounts without the checks — fixed.** It no longer creates
    accounts (code read; no shipped caller).
  - **ZA-107 [Low] Email addresses in logs — fixed.** User ids instead (grep of every log call).
  - **ZA-031 [Low] MD5 — fixed.** SHA-256 for generated user names; `ToMd5`/`GetMd5` obsolete.
  - **ZA-032 [Low] Placeholder email credentials in the shipped settings — fixed.** Empty values; the SMTP
    provider names the missing key (test reads the three files).
  - **ZA-149 [Low] Rate limits fixed in code — fixed.** `Zauber:Identity:LoginRateLimit` / `RegisterRateLimit`.
  - **ZA-110 [Low] Restricted-page gate relied on `NavigateTo` throwing — fixed.** Access decided before the view.
  - **ZA-111 [Low] Hosted services and middleware ignored cancellation — fixed.** `DailyJob` as a
    `BackgroundService`, the sitemap's token and atomic write, `RequestAborted` in the middleware.
  - **ZA-114 [Low] Layout culture; sitemap dropped the home page — fixed.** `AdminCulture.Apply` in `BlankLayout`;
    a `Guid.Empty` redirect on the sitemap root is ignored.
  - **ZA-115 [Low] Smaller performance items — fixed.** Generated regexes, stable paging orders, one query for a
    unique URL, the redirect list cleared on every server, one shared load per cache key across requests.
  - Review (`/audit changed`, two reviewers): three Highs found in the phase's own changes (password guessing on
    unconfirmed accounts, the single-load cache scoped per request, a 404 that counted as the error page) and their
    Mediums and Lows, all fixed before the commit; noted: slow regex redirects, per-server throttles.
  - New: **ZA-164** (the front end's 404 page has an empty body; there on the previous commit too) and **ZA-165** (a
    redirect's domain is ignored), both in Phase 11.
- **Phase 10d (2026-11-27): admin UI robustness (Roadmap D32), and the owner's resizable tree panel.**
  - **ZA-097 [Medium] No `ErrorBoundary` anywhere — fixed (D32).** `AdminErrorBoundary` round each property editor,
    dashboard tab, the navigation and the page body; a plain boundary round each side panel's content. "Try again",
    the message only with detailed errors on, the exception logged.
  - **ZA-101 [Medium] The admin prerendered — fixed.** `InteractiveServerRenderMode(prerender: false)` for `/admin`.
  - **ZA-096 [Medium] Admin scripts after enhanced navigation — fixed.** `AdminAccessMiddleware` drops the
    `blazor-enhanced-nav` response header on `/admin`, so blazor.web.js loads the admin as a full page (checked in a
    browser: Radzen and Sortable present after a link from the home page).
  - **ZA-108 [Low] Sortable.js from a CDN without SRI; scripts not fingerprinted — fixed.** Sortable.js 1.15.7 ships
    in the Components package; every admin script and editor asset goes through `@Assets`.
  - **ZA-085 [Low] SEO checker blocked the circuit — fixed.** The sync HTTP had gone with ZA-019; a run is now
    cancelled on leaving, re-running, Stop or after 3 minutes, and a check that throws is shown as failed.
    `ISeoCheck` has a cancellable default method.
  - **ZA-156 [Low] Media bin stopped at 500; a binned folder did not open — fixed.** Both bins page through
    `InRecycleBin` tree levels and open a binned page or folder.
  - **ZA-161 [Low] "Show more" dropped the highlight — fixed.** The row is a button that never selects the node.
  - **ZA-025 [Low] Duplicate tree alias constant — fixed.** `StructureElementTypeTree` has its own value
    (release note: a menu for one structure tree no longer shows on the other).
  - **ZA-026 [Low] `<RadzenComponents/>` twice — resolved:** already fixed by ZA-138 (Phase 4); `SectionLayout` has
    one.
  - **ZA-160 [Low] `JSDisconnectedException` on a media folder reload — resolved (not reproduced).** Four full reloads
    of a 105-item folder page logged nothing; our only component there that calls JavaScript on dispose catches the
    disconnect. Reopen with a stack trace if seen again.

- **Phase 10c (2026-11-26): property editors and stored values (Roadmap D30, D31).**
  - **ZA-078 [Medium] Pickers lost the editor's order — fixed.** Front-end helpers and the editors put items back in
    the stored order (`InPickerOrder`); the editors load every picked item (the default page of 10 dropped the rest,
    and the next change saved without them) and save after a drag.
  - **ZA-029 [Low] One item stored as a bare id, several as JSON — fixed (D30).** One JSON array for any count, both
    shapes read everywhere (`ToPickerIds`, `ToValue<Guid>`, `ToValue<List<Guid>>`, the admin's single-id fields); no
    data migration.
  - **ZA-100 [Medium] A second file pick broke the first — fixed.** Files are copied to a server temp file when chosen
    (`StagedBrowserFile`).
  - **ZA-015 [Medium] `AddFluentValidation` never unsubscribed; a throwing validator ended the circuit — fixed.**
    Returns `IDisposable`; handlers catch and log, the form stays invalid; locked scan.
  - **ZA-027 [Low] Numbers in the current culture — fixed (D31)**, with dates (the long-date text also dropped the
    time): invariant on write, invariant then current culture on read.
  - **ZA-028 [Low] Repeated aliases threw — fixed (D31).** Content type save refuses clashes, through compositions
    too; reads take the first value.
  - **ZA-112 [Low] `SortableList` dropped callback tasks — fixed.**
  - **ZA-127 [Low] Component lifecycle roll-up — fixed** for the cited editors and the cases a survey of the admin
    found (14; 13 fixed, `EditContent`'s reload left on purpose). The worst: editor rows not keyed on the loaded
    copy, so after a version restore or moving to another user the editors kept the old values and saved them back.
  - Tests: `Content/PropertyValueTests.cs`, Components `Editors/StagedBrowserFileTests.cs`.
- **Phase 10b (2026-11-26): save hooks and content data (Roadmap D28, D29).**
  - **ZA-012 [Medium] Hooks saw `Unchanged`; a content type veto could not roll back — fixed.** `SaveChangesAndLog`
    runs the hooks for every row the save writes (change tracker, every entity type, each row's own state) and one
    veto stops the whole change; the early audit saves are gone (audit rows are staged and written by the change's
    save). Covers sort, move, restore, recycle, permanent delete, content types, copy, import and version delete.
  - **ZA-157 [Low] Media below an item and an emptied bin ran no hooks — fixed** by the same change; a veto on any item
    stops the bin, restore or purge.
  - **ZA-159 [Low] Blocks of Clear changes and version restore ran no hooks; drafts ran none — fixed.** Those rows reach
    the hooks; a "Save only" runs the `UnpublishedContent` hooks (D29).
  - **ZA-018 [Medium] `SaveTagItemAsync` skipped the hooks — fixed.** Links and audit rows in one hooked save.
  - **ZA-099 [Medium] The tags editor wrote to the database on every render — fixed.** The page save writes the tag
    links from the published values through the new discovered `ITagReferenceProvider`; drafts leave them, a permanent
    delete removes them.
  - **ZA-077 [Medium] Import over an existing alias orphaned the values — fixed.** Tab and property ids kept by alias.
  - **ZA-162 [Medium] Content type export always threw — fixed** (found by the ZA-077 test): it `Include`d the JSON
    tabs column.
  - **ZA-146 [Low] Two version writes at once lost one — fixed.** The page row is locked and the number read inside
    the transaction; the old flag is switched off as tracked rows, saved first.
  - **ZA-117 [Low] User save overwrote identity fields from a stale copy — fixed** (`MapProfileTo`).
  - **ZA-144 [Low] A draft kept the old URL after a restore — fixed.**
  - **ZA-145 [Low] Move and copy loaded the subtree twice — fixed.**
  - Tests: `Shared/SaveHookTests.cs`, `Content/ContentDataTests.cs` (with `ContentVersionRaceTests`),
    `Membership/UserSaveTests.cs`; new finding ZA-163 (Backlog).
  - `/audit changed` on the phase (one reviewer): its two Mediums (hooks twice for a caller's copy; no tag links for
    a block added in a draft and published later) and five Lows fixed with tests or code (see Roadmap Phase 10b).

- **Phase 10a (2026-11-26): who is calling (Roadmap D27).**
  - **ZA-093 [Medium] Write services need a Blazor component scope — fixed.** The services read the caller through the
    new, replaceable `ICurrentUserAccessor` (`RunAs`, then the Blazor authentication state, then the request's user,
    then nobody) instead of `AuthenticationStateProvider`; a write with nobody signed in is saved and records no user
    instead of throwing on `user!`. The installer runs the language and starter kit through `RunAs`. Tests
    `Membership/CurrentUserAccessorTests.cs`. Release note: six service constructors changed.
  - **ZA-140 [Medium] Services do no authorisation of their own — closed by owner decision D27.** Services trust their
    caller; the page, component or endpoint checks access (as in Umbraco and WordPress). No shipped path lets a
    visitor reach a write it shouldn't; the rule is documented in `AGENTS.md` and `Docs/Services.md` "Callers and
    access". Back-office roles other than Admin are in the Roadmap Backlog.
  - **ZA-152 [Low] The tests cannot see a scoping mistake in "run as the new administrator" — resolved.** The run-as no
    longer depends on a scope: `RunAs` holds for the install's async flow, and nothing else sets the test sign-in, so
    `The_starter_kit_runs_as_the_new_administrator` fails if the run-as is missing.
- **Reconciled 2026-11-26, after Phase 10 (findings assigned to phases).**
  - **ZA-113 [Low] EF used directly in a context menu, scope held across a dialog — resolved by 1b6f154.**
    `RestrictAccessContextMenu` now calls `IContentService.SetContentRolesAsync` after the dialog closes; it holds
    no scope or DbContext (fixed with ZA-073).
- **Phase 10 (2026-11-26), step D: circuits and contexts.**
  - **ZA-080 [Medium] AppState handlers run on other users' circuits without marshalling or filtering — fixed.** The version panel reloads only for its own page, on `InvokeAsync` (the editor and media page were fixed in Phases 8–9); every AppState handler in the admin now marshals. Browser: two saves with the panel open.
  - **ZA-086 [Medium] UserManager and its DbContext live for the whole circuit — fixed.** `ContentService` and `EmailService` resolve `UserManager` from a scope per call (the constructor parameter is gone); `UserEditor` uses a scope for the security-stamp update.
  - **ZA-011 [Medium] Two DbContext instances per scope — fixed.** `IZauberDbContext` resolves to the scope's `AddDbContext` instance, the one the Identity stores use; `UserEmailStore` no longer disposes the context DI gave it. The skipped regression test is un-skipped and also checks the user store's context. The scope-per-method pattern (vs `IDbContextFactory`) stays a known deviation in Standards.
- **Phase 10 (2026-11-26), step C: async paging and admin trees.**
  - **ZA-054 [High] Admin trees block the circuit with sync-over-async (latent deadlock) — fixed.** No tree waits on a task any more: content and media trees load each level with its child flags (`GetContentTreeLevelAsync`, `GetMediaTreeLevelAsync`) and `HasChildren` reads `TreeState`; content-type trees load the whole tree once and expand from memory; the folder picker in `MultipleMediaUpload` uses `MediaTree`; list editors call the new `IDataListSource.GetItemsAsync` (default method, `ContentTypesDataSource` implements it). Browser: content, media, structure and recycle-bin trees.
  - **ZA-068 [Medium] Admin trees over-fetch and silently stop at 100 children — fixed.** D26: tree levels load without property values or children, 100 at a time, with a "Show N more" row (content, media, recycle bin) or button (media folder grid). Tests `ZA068_…` (×2). Browser: 107 children under a page, 106 in a media folder, both paged; expanded nodes stay open after a refresh.
  - **ZA-082 [Medium] Sync EF calls inside async service methods (~30 sites) — fixed.** `ToPaginatedListAsync` everywhere (the sync paging and `BuildPath` are obsolete), `BuildPathAsync`, async URL uniqueness and role updates, and the remaining `FirstOrDefault`/`Any`/`ToList` calls in the content, language, tag, media and membership services. Test `ZA082_…` (in-memory paging); the whole suite runs on the async paths.
- **Phase 10 (2026-11-26), steps A and B: front-end caching, queries, version retention, bulk operations.**
  - **ZA-056 [High] Role queries always load every user in the role — fixed.** `GetRoleAsync`/`QueryRolesAsync` load members only with the new `IncludeUsers`. Test `ZA056_…`. Release note: code that read `Role.UserRoles` sets `IncludeUsers = true`.
  - **ZA-057 [High] Block lists and single media pickers are uncached on the front-end — fixed.** `GetBlocks` (no pending changes) and the single-media `GetMediaItems` path are cached under their prefixes; paging skips the `COUNT` when the first page isn't full. Test `ZA057_…` (paging counts).
  - **ZA-061 [Medium] Front-end entry cache is 5 seconds, not 5 minutes; key includes host and query string — fixed.** 5 minutes sliding; key on slug + scheme/host/path (no query string); domain save/delete clears the Content prefix; language keys and the default-language fallback applied outside the cache; a lookup without a full URL no longer throws. Tests `ZA061_…` (×4).
  - **ZA-062 [Medium] "Cached" content queries still hit the database — fixed.** `ContentTypeAlias` filters by a join instead of a lookup before the cache check; every service builds the SQL-hashed key only when `Cached`. Test `ZA062_…`.
  - **ZA-063 [Medium] Every extension component is instantiated per request and per block — fixed.** `EntryPage` uses the cached view types, `RenderBlock` a static alias → type map per view kind, `App.razor` reads editor scripts/styles once and only in the admin. Verified by build and the front-end tests; no browser run.
  - **ZA-064 [Medium] 404s cost two uncached queries each — fixed.** `AnyContentAsync` is cached under the Content prefix and ignores recycled content. Test `ZA064_…`.
  - **ZA-069 [Medium] Content versions grow without bound — fixed.** D25: `Zauber:ContentVersionsToKeep` (default 50, 0 = all) in the three appsettings; the daily job calls the new `IContentVersioningService.PruneVersionsAsync` (keeps the published version and latest draft, clears `ParentVersionId` links first). The version list is no-tracking, `CreatedBy` slimmed to id/name/email, `IncludeSnapshots = false` for the admin list. Tests `ZA069_…` (×3).
  - **ZA-071 [Medium] Language dictionary load is N+1 and synchronous — fixed.** Three async projections and a lookup. Test `ZA071_…`.
  - **ZA-073 [Medium] Bulk admin operations run item by item — fixed.** Public access goes through the new `IContentService.SetContentRolesAsync` (one transaction and audit row, `ContentRole` hooks, no versions; its "remove" path now clears the cache too); copy clones blocks one query per level; the sitemap pages through every page (up to 50,000), caches the SEO property per content type and writes invariant-culture priority and UTC `lastmod`. Tests `ZA073_…` (×2); copy covered by `ContentTreeSaveTests`; sitemap not run.
  - **ZA-083 [Medium] Daily audit cleanup loads every expired row, on every app start — fixed.** `ExecuteDeleteAsync`; the daily job's first run is five minutes after start-up. Test `ZA083_…`.
  - **ZA-084 [Medium] Non-image uploads are buffered twice in memory; raw exception text shown — fixed.** Streamed to a `FileStream` (a partial file is removed on failure); the error is logged and the editor gets a generic message. `DiskStorageProvider` takes an optional `ILogger`. Not covered by a test (needs an `IBrowserFile` upload); build only.
- **Phase 9 (2026-11-26): Block List redesign (D5).** How it works: [Docs/BlockListEditor.md](../Docs/BlockListEditor.md) (its §6 maps every old failure to the fix).
  - **ZA-034 [High] Cancel in a nested panel leaked its changes — fixed.** `ContentEditScope`: each block panel edits
    in a child scope; the list commits it on Save and rolls it back on Cancel or close, deeper panels included.
    Tests: `ContentEditScopeTests`, `ContentTreeSaveTests` (unreached drafts ignored). Browser: cancel at levels 2–4.
  - **ZA-035 [High] Root replaced pending changes (two block lists) — fixed.** One draft map per edit; the save walks
    every value. Test: two lists both saved.
  - **ZA-036 [High] Nested update dropped when pending as added — fixed.** The newest draft wins in the scope; the
    skipped test is replaced by `Editing_a_block_again_keeps_the_newest_values` and a tree-save test.
  - **ZA-038 [High] "Save only" saved blocks live — fixed.** `SaveContentAsync` with `SaveUnpublishedOnly` gives
    edited blocks drafts and inserts new ones only the draft reaches; publish promotes block drafts; Clear changes and
    version restore drop them. Tests at depth 1 and 2; browser at depth 4.
  - **ZA-040 [High] Hard delete notified `null` to every editor — fixed.** Delete and version restore name the item;
    the editor reloads only for its own item, on `InvokeAsync`, and warns when that drops unsaved block edits.
  - **ZA-008 [Medium] Version taken before the blocks were saved — fixed.** One version after the commit, with the
    blocks as saved (draft versions record block drafts). Test.
  - **ZA-009 [Medium] Block-list save not atomic — fixed.** `SaveContentAsync` with `Blocks`: one context and transaction;
    a failure on one block writes nothing. Test.
  - **ZA-010 [Medium] Block stylesheets leaked into the admin — fixed.** No global `<link>`; stylesheets go only into
    each preview's shadow root (`block-preview.js`).
  - **ZA-037 [Medium] Deleting a block kept its pending descendants — fixed.** The save deletes everything the page no
    longer reaches, live or draft. Test.
  - **ZA-039 [Medium] Stale editor state after save — fixed.** The editor reloads with a fresh scope; lists reload.
    Browser: two saves in a row without reload.
  - **ZA-041 [Medium] Re-entrant bubbling doubled per level — fixed.** No callbacks (`ISupportsBlockListChanges` and
    friends are obsolete and never called).
  - **ZA-042 [Medium] `OnParametersSetAsync` rebuilt the working copy — fixed.** `ContentEditor` loads once per
    (id, parent, content, scope), recorded before the load; a new id no longer reuses the previous item.
  - **ZA-043 [Medium] Blazor nodes moved into a shadow root — fixed.** `BlockPreview` renders the preview to static
    HTML with `HtmlRenderer` (one at a time per circuit, inert) and sets it into the shadow root from JS.
  - Also: `INestedContentReferenceProvider` (discovered) is how Core finds blocks for save, delete, snapshots,
    restore, copy and validation; copies of blocks now belong to the copy; the 20-level limit is exact.
  - `/audit changed` (two reviewers, plus a search of the git history for every old block-list problem at the
    owner's request) found, and this phase fixed before the commit: version restore deleting blocks that old-style
    versions have no snapshot of (High); a page stuck after a single-item publish left block drafts; two editors'
    "Save only" overwriting each other's drafts and deleting blocks (now refused); the stored draft link; previews
    racing, re-rendering on every reorder, rendering in parallel, and navigating away through links; an open
    panel's edit lost without a word when the page reloaded; editors reloading on unrelated events; Clear changes
    loading twice; block edit/delete not reachable by keyboard; custom editors' unsaved blocks missing in previews.
    Logged: ZA-159.
  - **ZA-158 [Low] Publishing a page from code left its blocks' drafts — fixed (owner decision).** `SaveContentAsync`
    of an item's values is the page-with-blocks save (`SaveContentParameters.Blocks`; the separate
    `SaveContentTreeAsync` was folded in before release), so it publishes block drafts and deletes unused blocks.
    Test: `Publishing_a_page_without_passing_blocks_publishes_its_block_drafts`.
- **Phase 8 (2026-11-26): media recycle bin (D3).** How it works: [Docs/Services.md](../Docs/Services.md) "Deletes".
  - **ZA-006 [High] Media recycle bin had no UI — fixed.** Media section → Recycle Bin (`MediaRecycleBinTree`) with
    Restore, Delete permanently and Empty recycle bin (`ContextMenus/MediaRecycleBinMenus/`). Deleting moves an item
    and everything below it to the bin (`DeleteMediaAsync`); `RestoreMediaAsync` brings back that group; a permanent
    delete removes the rows and the files, files first so that a file that can't be removed rolls the delete back.
    The confirmation lists the pages and members that still use the media (`GetMediaUsageAsync`). Recycled media is
    served to administrators only (404 for everyone else). Tests: `MediaRecycleBinTests` (17, on all three
    databases), `RestrictedMediaTests`. Browser: bin, 404 for anonymous and 200 for an administrator, restore,
    permanent delete with the usage warning, empty bin, files and their folders gone.
  - **ZA-013 [Medium] Media delete notified before the save — fixed.** `MediaService` raises media events once,
    after a successful save, for save, recycle, restore, purge and empty; `DeleteMediaContextMenu` no longer raises
    its own. Tests: the two event tests in `MediaRecycleBinTests`.
  - **ZA-154 [High] Restricted media could be fetched with a doubled slash — fixed** (found by this phase's audit;
    older than the phase). `RestrictedMediaMiddleware` compared the raw path, which Kestrel does not clean up, while
    the static file handler reads `/media//x.pdf` and `//media/x.pdf` as `/media/x.pdf`. Paths are now normalised
    (`NormaliseMediaPath` merges slashes) before both the folder check and the lookup, and a restricted or binned
    file that is let through is sent with `Cache-Control: private, no-store`. Tests: `RestrictedMediaTests`.
  - **ZA-153 [Low] The installer's SQL Server test said a just-created database was missing — fixed** (found by
    running the SQL Server tests for the first time). SqlClient's pool remembers a failed open for a few seconds,
    so after "database does not exist" every test with the same string failed the same way. The installer's test
    connections no longer use the pool (PostgreSQL's already didn't). Test: `DatabaseSetupOnServerTests` (SQL
    Server).

- **Phase 7 (2026-11-26): installer, first administrator, registration.** How it works: [Docs/Installer.md](../Docs/Installer.md).
  - **ZA-004 [High] First registered user became Admin — fixed.** `RoleExtensions.AssignStartingRoleAsync` no
    longer looks at how many users exist. The administrator is created by the installer (`InstallerMiddleware`,
    `IInstallService`), which is reachable only while the database has no installed flag (`GlobalData` alias
    `ZauberInstalled`). The flag is never removed, and a database with any user row, deleted or not, gets it at
    start-up, so the path cannot reopen by deleting accounts. Recovery for a site without an administrator is the
    configuration key `Zauber:Identity:RecoverAdminUser`. Accepted by the owner (D20): until a new site is
    installed, whoever reaches `/install` first becomes its administrator; both pre-install states log a warning.
    Tests: `InstallServiceTests`, `InstallerMiddlewareTests`, `DatabaseSetupTests`, `StartingRoleTests`,
    `RecoverAdminTests`. Browser: see the roadmap, Phase 7.
  - **ZA-023 [Medium] Admin-list promotion without proof of the address — fixed (D22, built differently).**
    Promotion at registration needs `EmailConfirmed`, which only a provider-verified external sign-up has. A
    password registration with a listed address gets the starting role and is emailed a link to choose the
    password; `MembershipService.ResetPasswordAsync` then confirms the address and promotes
    (`PromoteListedAdminAsync`). `ConfirmEmailAsync` deliberately does not promote: the first version did, and
    the phase's audit showed that a stranger who registers with an administrator's address and their own
    password becomes an administrator when the confirmation link is opened by its recipient or a mail scanner.
    The list is compared without case. Tests: `StartingRoleTests` (the attack, the reset path, the change-email
    path, the email that is sent). Not verified: delivery to a real mailbox.
  - **ZA-024 [Medium] Registration flooding — fixed (D23).** `GlobalSettings.AllowRegistration` (off: page 404,
    link hidden, external first sign-in refused); honeypot + minimum fill time (`IFormProtectionService`); own
    rate limit policy `"register"` (5 POSTs per address in 10 minutes); discovery interface `ICaptchaProvider`,
    no provider shipped. Tests: `FormProtectionTests`, `ExternalSignUpTests`. Browser: too fast, honeypot,
    success, 429 after five posts, 404 when off. Not verified: a real CAPTCHA provider.
  - **ZA-148 [Medium] The home page did not run in its content language — found and fixed in this phase.**
    Since the ZA-143 fix `CultureMiddleware.IsContentEndpoint` accepted only the `{**slug}` catch-all, but `/` is
    answered by `ZauberCMS/Components/Pages/Index.razor` (`@page "/"`), so the home page ran in the default
    request culture while every page below it ran in its own. The Phase 6 test used the catch-all endpoint for
    `/`, which a real request never has. Now a Razor page at `/` counts as content. Seen in the browser
    (`<html lang>` of `/` was `en`, of `/about` `de`; both `de` after the fix). Tests: `ContentCultureTests`
    (`The_home_page_*`).

  - **Found by `/audit changed` on this phase and fixed before the commit** (three independent reviewers):
    the ZA-023 promotion above; an install that a closed tab could leave half-done, with registration open
    against the installer's choice (`GlobalSettings` now go in before the account, no request cancellation from
    the account onwards, a half-made account is removed); the provider sticking after one wrong value typed by
    hand (`InstallState` fixes it only once a database has been prepared); "has users → installed" able to fire
    in the middle of an install (only start-up and the install itself apply that rule now); `ISeedData` able to
    run twice at once (`InitialiseDatabaseAsync` serialises); `AppSettingsWriter` dropping the file's
    permissions and breaking a file that uses flat `Zauber:Key` names; a starter kit whose constructor throws
    taking the installer down; no error page for the installer's GET; `RecoverAdminUser` matching a user name
    that looks like an email address and leaving an unconfirmed account unable to sign in;
    `IMembershipService.ExternalLoginAsync` creating accounts with registration off (the rest of ZA-105 stands);
    a SQLite path on a network share accepted by the database step; raw exception text on the installer's
    catch-all error page.
  - **Accepted, not fixed:** a live site that loses its database settings shows the installer (owner decision
    D24: documented and logged as an error at start-up); before install, the database step lets a visitor make
    the server try connections and check paths (D20: install before the site is public); the factory
    registrations of the DbContext and Identity stores use reflection on every resolve (microseconds, with ZA-011).
- **ZA-147 [Low] resolved — not a bug (checked in the browser, 2026-11-25).** Sample site on a scratch copy of the
  dev database, a temporary interactive probe on the German and Spanish pages, enhanced navigation between them and
  the English contact page. Order seen in the log: the circuit hears of the new address first, then the browser
  fetches the page, then the page's new components start — in a later activity, so the handler already sees the
  new address: a new component started in `de-DE` / `es-ES` as it should, also for a page this server had not
  served before. What looked like the bug: a component on both pages is kept by Blazor and not re-rendered, so it
  still shows what it rendered on the previous page; its next activity runs in the new page's language. Documented
  in `Docs/FrontEnd.md`; regression test for an address change between activities.
- **Roadmap Phase 6 — PostgreSQL & Redis made real — fixed 2026-11-25.** Build 0 warnings; 428 tests (425 pass, 3
  skipped for other open findings), including the content, data-grid, media, user-delete and provider-query tests on
  a real PostgreSQL and the Redis tests against a real Redis (Testcontainers). `/audit changed` (two independent
  reviewers) found 14 more problems in the change: 12 fixed (listed under the findings below), two logged as
  ZA-146 and ZA-147 (ZA-147 later resolved as not a bug). App run on PostgreSQL + Redis containers: migrations, registration, admin, a settings save
  published through Redis; no errors logged.
  - **ZA-050 [High] PostgreSQL install failed; unique version indexes missing.** Reproduced first: `Initial` failed
    with `42601: syntax error at or near "["`. Index filters are now per provider (`ZauberDbContextBase`), the three
    `ContentId` indexes are named, the PostgreSQL `Initial` was corrected (D14) and migration
    `ContentVersionIndexes` adds the unique "current published" index after keeping one flagged version per page
    (the one published last, then the highest number — review fix). Version flags are switched in the database
    inside the save's transaction (a one-save switch hit the new index intermittently). Tests: migrate on
    PostgreSQL, the index refuses a second flag, the upgrade keeps the right version, flags move on new versions.
  - **ZA-007 [High] Raw SQL failed on PostgreSQL.** `WherePathLike`/`WhereHasCompositionsUsing` take table and
    column names from the model, quoted by the provider. Tests fail on PostgreSQL against the old code.
  - **ZA-017 [Medium] Search under a Turkish server culture.** Search terms are lowered with `ToLowerInvariant`; the
    review found the same problem in slug generation, the culture/redirect middleware, the content finder, the disk
    storage extension check and an SEO check, all changed too. Tests: search ×3 services, slug.
  - **ZA-122 [Low] Design-time factory file name** → `appsettings.json`.
  - **ZA-051 [High], ZA-014 [Medium], ZA-055 [High], ZA-072 [Medium] cache redesign (D13).** Values stay in each
    server's memory (`ServerCache`); Redis carries only invalidations (`RedisCacheInvalidationBus`: counter + pub/sub,
    full clear on a gap, when behind on two checks in a row, on a counter reset, on reconnect; unsent clears become a
    full clear). The key index is per server, guarded per key, and an eviction removes only its own entry; a value
    loaded while a clear ran is not kept; query keys include `Include` calls and the values captured in filtered
    includes. Content saves, recycle, purge and content-type delete clear again after commit. Tests: restricted page
    keeps its roles from the cache, nothing of a user in Redis, clear reaches the other server, missed message,
    behind on two checks, counter reset, the replaced-entry race and the overlapping clear (both fail on the old
    service), include and filtered-include keys.
  - **ZA-143 [Low] Non-page requests looked up as the home page.** `CultureMiddleware` resolves content only for the
    catch-all endpoint (`IsContentEndpoint`); `ContentCultureCircuitHandler` gives a front-end circuit its page's
    language (also under a path base). Tests: endpoint rule, middleware, circuit handler.
- **Roadmap Phase 5 — content integrity — fixed 2026-11-25.** Build 0 warnings; 315 tests (312 pass, 3 skipped for
  other open findings). `/audit changed` (two independent reviewers) found six more problems in the change; all
  fixed below except ZA-144 and ZA-145 (Low, open). Tests: `ContentIntegrityTests` (25 cases, all seen failing against the previous
  `ContentService`/`ContentVersioningService`), `ContentUrlTests`, `ContentLinkTests` (Components). "Browser" = the
  dev site on a scratch copy of the dev database.
  - **ZA-046 [High] Duplicate URL broke every front-end page.** The language lookup uses `TryAdd`. URLs are kept
    unique among live pages: a typed URL that another page has is refused, a generated, copied or restored one
    gets a `-1`, `-2`… suffix (restore says so in a warning). Copy no longer appends a fixed `-copy`.
  - **ZA-047 [High] Non-draft saves discarded the draft.** A save with `ExcludePropertyData` (sort, move, restrict
    access, culture & domains, restore) keeps the draft; a save with property data still publishes over it. The
    editor shows a draft with the new `ContentMappingExtensions.MapDraftTo`, so tree position, language and dates
    come from the live row and a later publish does not put a moved page back. A save without property data keeps
    the stored `UnpublishedContentId` even when the caller's copy predates the draft.
  - **ZA-048 [High] Recycling a parent left its children live.** Recycle marks every page below; Restore brings
    them back; permanent delete of a recycled page deletes the recycled pages below it (refused while one is live).
    Recycle stamps the group with one `DateUpdated` and Restore brings back only that group (a page binned on its
    own earlier stays binned); restoring a page under a parent still in the bin is refused.
    The recycle-bin tree and Empty Bin list only the top-most recycled items. Browser: About + two children →
    all 404, only About in the bin, Restore → all 200 again.
  - **ZA-049 [High] Copy shared the draft row.** Copies and cloned blocks get no `UnpublishedContentId`. Copy with
    descendants walks `ParentId` (no raw SQL), skips recycled pages and builds fresh paths.
  - **ZA-065 [Medium] Unpublished/deleted content through side paths.** Domain root and internal-redirect targets
    must be published, not recycled, not a block; included `Children` (front-end lookup, `QueryContentAsync`, the
    content grid) never hold recycled items, and on the front end only published ones.
  - **ZA-066 [Medium] Slug matching depended on the provider.** `GetContentFromRequestAsync` normalises the slug with
    the new `ContentUrl.Normalize` (lower case invariant, slashes trimmed; empty = root); saves store URLs the same
    way. Browser: `/DEUTSCH/` → 200.
  - **ZA-067 [Medium] Blocks had public URLs.** Blocks get no URL (also cleared on their next save; path URLs skip
    them); the lookup, the language map and the uniqueness check ignore nested rows, so old block URLs are inert.
  - **ZA-070 [Medium] Content-type delete checks.** The in-use check counts drafts and recycled pages; all nested
    rows are checked, not ten (stopping at the first live reference); orphan clean-up, audit row and delete
    commit in one transaction.
  - **ZA-074 [Medium] Draft versions held live values.** A draft version records the stored draft (name, navigation
    settings, values, blocks). `CreateVersionAsync` no longer writes the version back onto the row (that only
    changed `DateUpdated`, the concurrency token, so saving the item a publish returned was refused).
  - **ZA-075 [Medium] Version restore rewrote tree position and publish state.** Restore brings back name,
    navigation settings, values and blocks only; discards the pending draft; marks the version current only when
    the page is published; saves through `SaveChangesAndLog` in a transaction with an audit row.
  - **ZA-079 [Medium] Move updated only the moved row's path.** A save that changes the path rewrites every path
    below it in the same transaction, and a move under the page's own descendant is refused. Not done: with
    `EnablePathUrls`, moved pages keep their URL (URLs are only built on create), as before.
  - **ZA-016 [Medium] `IsDeleted = null`.** Kept as the documented "both" value (public API); included children no
    longer leak recycled items whatever it is set to. Tests pin all three values.
  - **ZA-135 [Medium] Rich-text content links rewritten to relative URLs.** The validator compares through
    `ContentUrl.UpdatedHref` (same form on both sides, keeps `?query`/`#fragment`, writes `/blog`) and no longer
    removes links to unpublished or recycled pages (only to missing ones). `SiteRelative` keeps anything that is
    not an http/https address on this site (`javascript:…`, `\host`), and the inserted href is attribute-encoded.
    Editing a link on the Manual tab keeps `data-contentid`
    (`InsertContentLinkItem.FindContentId` reads it from the editor HTML). Browser: `/blog` and `/blog#latest`
    unchanged on open; title added on the Manual tab, `data-contentid` kept.
  - Not verified in a browser: draft kept across a sort and then published (service tests only), version restore
    from the Versions tab, content-type delete messages, copy from the menu.

- **Phase 4 follow-ups (owner request) — fixed 2026-11-25.** Build 0 warnings; 259 tests (256 pass, 3 skipped).
  - **ZA-134 [Medium] Rich text lost iframes.** ZauberCMS.RTE 4.0.0: an allowed provider's iframe becomes an
    embed placeholder on load, and the new `embed` toolbar item inserts one. `IRichTextEmbedService`
    (`DefaultRichTextEmbedService`: YouTube, Vimeo; replaceable) gives the editor its provider list and expands
    placeholders at render time; `DefaultHtmlSanitizerService` calls it after sanitising. Iframes from other
    hosts are still removed by the editor (warning toast). Tests: `RichTextEmbedTests`. Browser: existing
    iframe → card → saved as placeholder → player on the public page; new embed through the button.
  - **ZA-136 [Low] RTE 3.0.0 workarounds.** Removed on 4.0.0: `GetLinkAtCursorAsync` no longer throws without
    a link, `LinkInfo.Rel` is back (pre-filled in the dialog). Selecting the link before the dialog opens
    stays, as the normal way to do it. Browser: create, re-edit, no nested link. The `data-contentid` point
    moved to ZA-135.
  - **ZA-141 [Medium] Admin ran in the language of the root content.** With a language set on the root content,
    relative dates (Humanizer) and date/number formats in the admin were in that language: `CultureMiddleware`
    resolved the `/_blazor` connection request as the home page and the circuit kept that culture.
    `SectionLayout` set the culture only for its first render (and set the process-wide default culture from
    a request). Now `AdminCultureCircuitHandler` applies `Zauber:AdminDefaultLanguage` to every activity of a
    circuit whose address is under `/admin`, and the middleware does the same for `/admin` requests. Tests:
    `RedirectAndCultureTests`. Browser: dashboard dates in English with a Spanish root (Spanish before).
  - **ZA-142 [Low] A new redirect did nothing for up to five minutes.** `RedirectMiddleware` keeps a compiled
    list in `IMemoryCache` for five minutes and nothing cleared it; a deleted redirect also kept working.
    `SeoService` now drops the list on save and delete (per process). Seen in the browser as a 404 on a
    just-created redirect; test in `RedirectAndCultureTests`.
  - Redirect editor (no ID; owner decision D11): a full http/https target is kept as typed
    (`RedirectTarget.Normalize`), an invalid one shows a message. Tests in `RichTextEmbedTests`.

- **Roadmap Phase 4 — access control & identity — fixed 2026-11-25.** Build 0 warnings; 231 tests (228 pass, 3
  skipped for other open findings). Owner decisions D6–D9 in the roadmap. "Browser" below means the dev site on a
  scratch copy of the dev database.
  - **ZA-053 [High] Restricted media public when recycled / by URL case.** The lookup keeps recycled media and
    compares normalised paths (lower case, forward slashes, no leading slash). Tests: `RestrictedMediaTests`
    (3 of 6 seen failing before the fix).
  - **ZA-052 [High] `refreshsignin` renewed any cookie.** The endpoint needs a signed-in user who may still sign in
    (not deleted, not locked out) and either a cookie whose security stamp is still valid or the two-minute ticket
    a save hands out when you change your own account (`RefreshSignInTicketService`,
    `HandlerResult.RefreshSignInTicket`). Anything else signs out. Cookies are re-checked against the database
    every 5 minutes (was 30). Tests: `SignInHardeningTests`. Browser: rename own user → still signed in, back on
    the user page; anonymous call → 401. Not verified: a browser run with a cookie whose stamp was invalidated by
    another session (covered by the ticket tests only).
  - **ZA-059 [Medium] Lockout never triggered.** Both password sign-ins pass `lockoutOnFailure: true`. Tests:
    six wrong passwords lock the account and the right one is then refused with a message.
  - **ZA-002 [High] External sign-up always refused.** Google now maps `email_verified` from its user-info
    response. Facebook and Microsoft do not state it, so they create accounts only when the new
    `Zauber:Identity:ExternalProviders:<Provider>:TrustEmail` is true (default false). The account, login and
    starting role are created before the single sign-in; a half-created account is removed. Tests:
    `ExternalSignUpTests` (claims level). **Not verified live** against any provider (owner decision D8).
  - **ZA-020 [High] Grid filter/sort strings.** Corrected finding: the strings are parsed by Radzen's own parser
    (which already allow-lists methods), not by System.Linq.Dynamic.Core. What was open: any column could be
    filtered or sorted on, including `PasswordHash` and `SecurityStamp`. `GridQueryGuard` now checks the parsed
    expression (entity properties and simple value methods only, secret columns never) in `DataService`,
    `LanguageService` and `ContentService`. Tests: `DataGridFilterTests` (10 refusals seen failing first).
  - **ZA-139 [Medium, new] Content grids refused every filter.** Found in the browser: an older text check in
    `ContentService.GetDataGridContentAsync` rejected any string containing `=>`, which is every filter the grid
    builds. Replaced by `GridQueryGuard`. Test added; browser: filtering "abo" on the content dashboard lists
    About.
  - **ZA-019 [High] SEO checker SSRF.** The checks use a named HTTP client (`SeoHttp`) that resolves the host and
    refuses non-public addresses at connection time (so redirects and DNS tricks are covered), with timeouts and a
    redirect limit. Exceptions: the host of `Zauber:SiteUrl`, and this application's own ports on loopback.
    `SeoChecker` no longer blocks the circuit and shows a message. Tests: `OutboundRequestTests`. Browser:
    `127.0.0.1` and `169.254.169.254` refused, `file://` refused, the site's own page checked.
  - **ZA-003 [High] Host-header email links.** New `Zauber:SiteUrl`; `ToAbsoluteUrl` uses it when set. When it is
    empty the old behaviour stays and a warning is logged at startup outside Development if `AllowedHosts` is `*`.
    Tests: `OutboundRequestTests`. Not changed: `AllowedHosts` stays `*` in the shipped appsettings (a default
    cannot know the host).
  - **ZA-060 [Medium] Proxy and transport hardening.** New `Zauber:ForwardedHeaders` (off by default; known
    proxies/networks). The admin IP allow-list moved from `SectionLayout` to `AdminAccessMiddleware` (403 for
    every `/admin` request from another address; compares addresses, not text). Upload-folder responses get
    `X-Content-Type-Options: nosniff`. Corrected finding: HSTS is already in the host `Program.cs` (dev site and
    template). Data-protection key persistence stays a hosting task (documented). Tests: `AdminAccessTests`;
    headers checked with curl. Not verified: anything behind a real proxy.
  - **ZA-132 [Medium] Admin authorisation fail-closed.** A page under `/admin` with no `[Authorize]` or
    `[AllowAnonymous]` of its own is treated as admin-only, by `AdminAccessMiddleware` for requests and by
    `Routes.razor` for navigation inside a circuit. Redirect targets are validated on save and when followed
    (`RedirectTarget`: a local path or an http/https address). Tests: `AdminAccessTests`. Browser/curl: anonymous
    `/admin`, `/ADMIN/seo/redirects` and `/admin/does-not-exist` all redirect to sign-in. The service half is
    the new open finding ZA-140.
  - **ZA-021 [Medium] Sanitiser.** `<iframe>` only from https hosts in `Zauber:HtmlSanitizer:AllowedIframeHosts`
    (default YouTube, Vimeo); `data:` only as a bitmap in `<img>`. The dev site's `RTEBlock` now sanitises.
    Tests: `UploadAndMarkupTests`.
  - **ZA-022 [Medium] Upload content check.** `UploadContentCheck`: signatures with offsets (MP4 with any box
    size, WebP/WAV told apart, office and archive formats) and a text check for text types (no binary, no HTML or
    script in `.txt`/`.csv`/…). Tests: `UploadAndMarkupTests`, including through `DiskStorageProvider`.
  - **ZA-005 [High] SVG.** Still off by default. When a site allows `.svg`, the upload is stored sanitised
    (`SvgSanitizer`: drawing elements only; no script, handlers, links or outside references) and every SVG from
    the upload folder is served with a sandboxing Content-Security-Policy. Tests: `UploadAndMarkupTests`
    (including an upload through `DiskStorageProvider`); header checked with curl. Not verified: an SVG upload
    through the admin UI. SVG files uploaded before this change are not rewritten (the header still applies).
  - **ZA-138 [Low] Duplicate `<RadzenComponents>`.** One host left. Browser: one notification on save, one
    context menu, one confirm dialog (Content); Media, Structure, Settings, Users and SEO pages load and their
    grids sort without errors. Not checked one by one: tooltips, and dialogs in sections other than Content.

- **Roadmap Phase 3 — broken admin actions — fixed 2026-11-25.** Build 0 warnings; 65 tests (62 pass, 3 skipped
  for other open findings). Each UI fix below was checked in the browser on a scratch copy of the dev database.
  - **ZA-001 [High] Recycle-bin Restore, Delete and open did nothing.** `RestoreContextMenu`,
    `FinalDeleteContentContextMenu`, `EditContent` and `ContentEditor.RefreshContent` now pass
    `IncludeDeleted = true`. Browser: recycle a page → open it from the bin (editor loads) → Restore (back in the
    content tree) → recycle again → Delete (gone). The service half was already covered by `ContentSoftDeleteTests`.
  - **ZA-045 [High] + ZA-088 [Medium] Delete user.** `DeleteUserParameters.Id` is the property; `UserId` is
    `[Obsolete]` and still honoured when `Id` is empty. The service writes once through `UserManager`
    (`UpdateSecurityStampAsync` stores the flag and the new stamp) and returns the Identity errors on failure; the
    unused second DbContext is gone. `UserEditor` had the success check inverted; it now shows "User deleted" or the
    errors. Tests: `DeleteUserTests` (the waiting skip is removed). Browser: delete a user → notification, back to
    the list, `Deleted = 1` in the database.
  - **ZA-137 [Medium, new] Dashboard grids listed soft-deleted rows.** Found while checking ZA-045: the deleted user
    stayed in "Latest Users". `DataService.GetDataGridAsync` had no soft-delete filter; it now leaves out deleted
    Content, Media and User rows unless the new `DataGridParameters.IncludeDeleted` is set. Tests:
    `DataGridSoftDeleteTests` (seen failing first). Browser: the deleted user is no longer listed.
  - **ZA-076 [Medium] Culture & Domains false "modified by another user".** Only the dialog saves now (with
    `ExcludePropertyData`, it only changes the language); the context menu no longer saves the same object a second
    time. The dialog edits a fresh copy instead of the tree's object, stays open when a save fails, and the menu
    reports an item that cannot be loaded. Tests: `ContentSaveTests` pins the rule behind the bug (an outdated copy
    is refused) and the language-only save. Browser: set a language and save, twice in a row → "Culture Updated"
    both times, no error, the saved language is preselected the second time.
  - **ZA-103 [Medium] Email confirmation always failed.** `ConfirmEmailAsync` decodes the Base64Url code; a malformed
    code gives a message instead of an exception. The change-of-email branch works: the emailed link now carries the
    new address (`&email=`), `ConfirmEmailParameters.NewEmailAddress` is new, and the page passes it on. The page
    shows a success message (it showed nothing before). `returnUrl` in the link is now URL-encoded. Tests:
    `ConfirmEmailTests` (confirm, change email, code refused for another address, malformed codes); the first two
    were seen failing without the fix. Not verified: a real email round trip (no email provider in the test site).
    ZA-023 (`SignInRequireConfirmedAccount`) stays open — it is a separate decision.
  - **ZA-058 [High] Layout re-render reloaded editors.** `SectionLayout`'s cascading value is `IsFixed`, and
    `ContentTypeEditor`, `UserEditor` and `RoleEditor` reload only when their route values change. Browser: edit a
    content type name, toggle the sidebar twice → the edit is still there; clicking another content type loads it,
    going back reloads the original. The data loss itself was never reproduced before the fix (finding was "read,
    not reproduced"), so this is verified as "does not happen now", not as a before/after.
  - **ZA-081 [Medium] Context-menu failures were silent.** `BaseTree` and `SectionTrees` catch a failing menu
    action, log it with the menu's type name and show a generic "Action failed" notification. Not verified by a
    forced failure in the browser; the normal path was exercised by every menu action above.

- **ZA-133 [Medium] Blazored.Modal is deprecated and archived — fixed 2026-11-25 (owner decision: vendor it).**
  Radzen side dialogs cannot nest (one slot; `OpenSide*` closes the open one — Radzen 13.3 `DialogService.cs`), and
  the admin needs nested right-hand panels, so the modal is kept. Its v7.3.1 source (MIT) now lives in
  `ZauberCMS.Core/Modal/` with unchanged namespaces; the NuGet reference is removed from all three csprojs and
  `ZauberCMS.Core` became a Razor SDK project to compile it. Assets moved to `_content/ZauberCMS.Core/`.
  Verified: build 0 warnings; in the browser a block-list panel, a nested panel on top of it (with the rich-text
  editor), closing the top one reveals the one beneath, closing again returns to the page; no server errors.
  Not verified: template scaffold / a consumer site built from the new packages. **Upgrade note for the release:**
  sites or plugins that reference the `Blazored.Modal` package themselves must remove it (type clash), and
  compiled plugins must be rebuilt (the types moved assembly).
- **ZA-102 [High] Four vulnerable NuGet packages — fixed 2026-11-25 (Roadmap Phase 1).** `dotnet list package
  --vulnerable --include-transitive` now reports none for every project; the 70 NU1902/NU1903 build warnings are gone.
- **ZA-130 [Medium] Dependencies behind — fixed 2026-11-25 (Roadmap Phase 1)**, except the two items below.
  Microsoft.* 10.0.7 → 10.0.15, Npgsql EF 10.0.4, **Radzen.Blazor 10.3.2 → 13.3.0**, MailKit 5.0.0, HtmlSanitizer
  11.0.26, **ZauberCMS.RTE 3.0.0**, HtmlAgilityPack 1.13.1, FluentValidation 12.2.0, DynamicLinq 10.7.4, BlazorMonaco
  3.5.0, TinyMCE.Blazor 2.2.2. No 11.x Microsoft/EF package is resolved. Code changes: `SmtpEmailProvider`
  (`SendRequest`), one nullable fix for HtmlAgilityPack, and the RTE 3 migration (`App.razor` script/CSS removals,
  `ZauberSetup` registration, both toolbar items, `ContentLinkDialog`, `ZauberCMSEditorProperty`, settings text).
  Verified: Release build 0 warnings / 0 errors; app run on SQLite against a scratch copy of the sample database
  with a real browser — register/sign in, content tree, block-list side panel with the editor, insert a content
  link, edit an existing link, save & publish and see the link on the public page, every admin section (media,
  structure, settings pages, users, SEO pages) rendered with no error UI and no server errors, public pages 200.
  **Not verified:** inserting a media item (the sample database has no media — the picker opened empty), two
  editors on one page, the user editor, large content, sending email through MailKit 5, the server-side sanitiser
  output on HtmlSanitizer 11, SQL Server / PostgreSQL / Redis, the template scaffold.
  Left open on purpose: Serilog.AspNetCore stays on 10.0.0 (11.0.0 pulls Microsoft.Extensions 11.x — Phase 12);
  Blazored.Modal → ZA-133. New findings from this work: ZA-133…ZA-136.
- **ZA-044 [Critical] SEO admin pages have no authorisation — fixed 2026-11-25 (Roadmap Phase 0).** Added
  `[Authorize(Roles = Constants.Roles.AdminRoleName)]` to `Seo/SeoRedirects.razor`, `Seo/SeoSitemaps.razor` and
  `Seo/PageChecker.razor` (per page, not a `Seo/_Imports.razor`, so the public `RenderSeoTags` component is
  untouched). They were the only routable components outside `Components/Admin/`. Verified: Release build 0 errors,
  70 warnings (unchanged); app run on SQLite, anonymous GET of all three URLs → 302 to `/Account/Login`. Not
  verified: the "before" state at runtime, a signed-in admin still reaching the pages, a signed-in non-admin being
  refused. The fix is on `rework-2026` only — **published 4.1.3 packages still have the hole** until a release.
  Follow-up hardening split out as ZA-132.
- Nothing fixed (report mode) and nothing resolved: no code changed between the seed report (`3eb5cb7`) and this run.
- All 43 seeded findings re-verified as still open. Severity raised on ZA-002 (confidence), ZA-019 and ZA-020 (now
  reachable without login). Citations corrected on ZA-013, ZA-034, ZA-035, ZA-036, ZA-041.
- Docs corrected: soft-delete parameter naming (`Docs/Services.md`), pre-created tag behaviour (`Docs/Releasing.md`),
  bootstrap discovery visibility and the lockout claim (`AGENTS.md`), `TreeButton` location (`Docs/AdminUI.md`).
