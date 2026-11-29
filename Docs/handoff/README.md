# Handoff — where the rework stands and exactly where to continue (2026-11-29)

This is for the next agent (any tool, not necessarily Claude). The session that wrote it ran out of usage in the middle of
a round, so three parts are unfinished. Read this file top to bottom, then `AGENTS.md`, then `Docs/Roadmap.md`
("Status", "Owner decisions", "Working rules").

## 1. State of `rework-2026` (pushed to origin)

- HEAD **`2e0a607c`** ("Roadmap Phase 10ui-2f"), plus a docs-only commit that adds this folder.
- Release build: 0 warnings. Tests: **2657 passed, 2 skipped** on SQLite, SQL Server LocalDB, PostgreSQL and Redis.
  - The 2 skips are deliberate: the `TreeRevealTests.ZA472_…` tests wait for a Radzen fix (ZA-472).
- `./tests/template-smoke.ps1` passes.
- Done and merged, each with a section in `Docs/Roadmap.md` and `.audit/history.md`:
  - Phase 10 parts 10a–10z, 10y-2, 10y-3 and 10z-2.
  - 10ui-1: the UI convention, components and guard.
  - 10ui-2a, 2b, 2c: every admin screen converted.
  - 10ui-2d, 2e, 2f: the follow-up fixes.
  - Phase 11.
- The typography guard (`TypographyGuardTests`) passes with an **empty** known-offenders list
  (`tests/…/TypographyKnownOffenders.txt`).

## 2. Unfinished work: three worktrees with WIP commits (finish these first)

Each worktree is its own git worktree on its own branch. Its work so far is saved in **one WIP commit** that says "NOT FINISHED".
The part's own working notes are in [parts/](parts/).

Finish each part in its worktree:
1. Complete its TODO list below.
2. Meet the Definition of Done (§5).
3. Squash to **one** commit (`git reset --soft <base>`, then commit) with a real message.
4. Merge it as described in §4.

The three parts can be finished in parallel. They are independent apart from small overlaps in the docs, resx files and
`PublicTypes.txt`, and possibly `UpdateMediaForm.razor`/`ContentEditor.razor` (2h and 2i both).

| Part | Worktree / branch | Base | WIP commit | IDs it owns | Dev port |
| --- | --- | --- | --- | --- | --- |
| 10ui-2g languages and sitemaps | `C:\Projects\ZauberCMS-10ui2g` / `phase-10ui-2g` | `ae3949aa` | `ada0446e` | D450–D459, ZA-600–ZA-609, ZP-290–ZP-299 | 5690 |
| 10ui-2h read-only editors, sorting, panel forms | `C:\Projects\ZauberCMS-10ui2h` / `phase-10ui-2h` | `2e0a607c` | `2a502299` | D460–D469, ZA-610–ZA-619, ZP-300–ZP-309 | 5700 |
| 10ui-2i restore elsewhere, media sort, deletes | `C:\Projects\ZauberCMS-10ui2i` / `phase-10ui-2i` | `2e0a607c` | `2651bc47` | D470–D479, ZA-620–ZA-629, ZP-310–ZP-319 | 5710 |

### 10ui-2g: almost done
- **Items:**
  - ZA-585 (D453): refuse a save or restore with a deleted language.
  - ZA-586 (D451): the sitemap generator removes the files it wrote.
  - ZA-587 (D452): the Sitemaps page saves one change, not the whole list.
  - ZP-270 (D450): the Languages list shows Default and "Used by".
- **Done:** code, tests and the docs. The full suite passed twice, and the template smoke test passed.
- **TODO:**
  1. Write its `.audit/history.md` section (on top).
  2. Check that its Roadmap section ([parts/10ui-2g-roadmap-section.md](parts/10ui-2g-roadmap-section.md)), its Status
     line, its D450–D453 rows and its `.audit/report.md` header line and entries are in.
  3. Re-run build and tests.
  4. Squash to one commit. The commit message is ready: [parts/10ui-2g-commit-msg.txt](parts/10ui-2g-commit-msg.txt).
- **New findings it recorded:** ZA-600 to ZA-603, plus proposal ZP-290. Their text is in
  [parts/10ui-2g-findings.md](parts/10ui-2g-findings.md). Under the no-backlog rule they need a phase (§6).

### 10ui-2h: code and tests done, write-up and checks left
- **Items:**
  - ZP-260: a read-only state for every property editor.
    - `IContentProperty.ReadOnly` is a default interface member, so old plugin editors still compile.
    - `DynamicContentProperty` passes it on, and every built-in editor honours it.
    - The Block List opens its blocks read-only.
  - ZA-571: Up/Down in the navigation Sort.
  - ZP-281: sort by name or by date, through the new public `Shared/SortRows<TItem>`.
  - ZP-231 remainder: the Editors and Media panels as forms with Cancel.
- **Decisions:** D460–D465, planned in [parts/10ui-2h-notes.md](parts/10ui-2h-notes.md). The rows are already in the
  Roadmap.
- **Verified:** build 0 warnings; 2726 tests passed and 2 skipped on all four databases, before the docs edits.
- **TODO**, from its notes:
  1. Roadmap: its phase section, its Status line and the open list (ZA-571 → fixed; record **ZA-611**, the tag
     editor's sort is drag-only (Medium)).
  2. `.audit/report.md` and `history.md`.
  3. A browser walk of the changed screens: both themes, keyboard, axe.
  4. A self-review and an audit of `git diff 2e0a607c`.
  5. Rebuild, run the full tests, then make one commit.
- ZA-610 (the tag editor duplicating a tag) is already fixed.

### 10ui-2i: code, tests and most docs done
- **Items:**
  - ZP-262 (D470): Restore asks where to put an item whose parent is binned or gone (`Admin/Shared/Dialogs/RestoreToPlace.razor`).
  - ZA-597 (D471): media ordered by sort order, then name.
  - ZA-598 (D472): the content type page reloads, or warns, when the stored type changes.
  - ZP-280 (D473): Delete as a tree action for content types, roles and users. The pages' own Delete buttons are removed.
- **Fixed along the way:**
  - ZA-620 (Medium): a media move into its own folder.
  - ZA-621 (Low): a role save was not shown in the tree.
  - ZA-622 (Medium): deleting a content type folder that still holds element types orphaned them.
- **Notes:** [parts/10ui-2i-notes.md](parts/10ui-2i-notes.md).
- **TODO:**
  1. **The last full test run had 2 failures.** The notes say they were "expected guard failures, fixed", but the run
     was not repeated, so run the full suite first and fix what fails.
  2. A browser check of ZA-598 with two sessions, plus the dark-theme run.
  3. Roadmap: D470–D473 rows (in numeric order), its section and its Status line.
  4. `.audit/report.md` and `history.md`.
  5. A self-review and an audit of `git diff 2e0a607c`.
  6. Run the full tests, then make one commit.

## 3. After those three: Phase 10ui-3, the final UI check (not started)

The owner asked for this on 2026-11-28, verbatim:

> "When you are done, I want you to do a final check of the UI and make sure we have consistent fonts. Because it looks
> like some of the pages you've added have weird fonts. Like headings and things like that. There's no consistency. We
> must have consistent fonts and UI through everything."

Start it from `rework-2026` once 2g, 2h and 2i are merged.
- New worktree `phase-10ui-3`. It owns D400–D409, ZA-550–ZA-559 and ZP-240–ZP-249, on port 5640.
- Read `Docs/AdminUI.md` "Typography and page layout" (the convention, D360–D366) and
  [process/brief-10ui-common.md](process/brief-10ui-common.md).
- The original survey, the starting point, is [process/ui-survey-2026-11-28.md](process/ui-survey-2026-11-28.md), and
  its style probe is [process/ui-survey-probe.js](process/ui-survey-probe.js).

Items, each already decided:
1. **Contrast: ZA-519, ZA-581 and ZA-593.**
   - Radzen material's colours fail WCAG AA: white on the dark theme's primary, white on success buttons, input borders,
     and the notification titles and error text.
   - **Decision:** use Radzen's official WCAG themes (`RadzenTheme … Wcag="true"`) in `App.razor` and the default account
     layout (`Pages/BlankLayout.razor`).
     - Why: D150 is WCAG 2.1 AA, and Umbraco's UI meets it.
     - Re-measure the notifications afterwards. If a severity still fails, colour its title with a `color-mix` of the
       severity and the text colour, as `validation.css` does.
   - Record it as a D-row.
2. **One link colour: ZP-210.** Today links use the theme's secondary colour (pink in light), beside the indigo buttons.
   Set `--rz-link-color` once to the primary colour, or the WCAG theme's, so there is one accent colour, as Umbraco's UI has.
3. **Fixed colours in `ZauberCMS.Components/Tailwind/input.css`: ZA-525 and ZA-534.** These are the drop zone border,
   the Block List dragging tint and the error container.
   - Change them to theme tokens and rebuild `wwwroot/css/admin.css`. Check how the project builds Tailwind first.
   - Make `TypographyGuardTests` scan `input.css` too.
4. **ZA-532:** the side panel's close "×" is drawn as text in Arial. Use a Material icon `close` at `zauber-icon-sm` and
   keep its accessible name (`Modal/BlazoredModalInstance.razor`).
5. **ZA-533:** `AdminFooterActions` has no `BusyText`. Use `BusyText="@L["general_save"]"`.
6. **ZA-580:** the media folder grid (`Admin/MediaSection/Folder.razor`) needs a `GridRowName` and
   `data-zauber-grid-label`, as D432 gives the other grids. Take it out of `ListDeleteAndOpenTests`' `NotYet`.
7. **The walk.** Go through **every** screen:
   - every section, editor, side panel and dialog;
   - the account pages;
   - every installer step, on an empty database.
   Do it in both themes, at 1280, 1440 and 1920 wide, by keyboard, with axe. Compare computed styles with the tokens
   using the probe. Fix every deviation found.
8. **A strict guard.** Remove the known-offenders mechanism, or keep the file but assert that it is empty, so a new
   offence always fails.
9. **Close the phase.**
   - Roadmap Status: "Phase 10 complete (10a–10z, 10y-2/3, 10z-2, 10ui-1…3); next: Phase 12 (.NET 11)".
   - Next free IDs above every used or held ID (see §6).
   - Remove all worktrees.

## 4. How to merge a finished part (the procedure used all session)

Work in the main checkout `C:\Projects\ZauberCMS` on `rework-2026`, one part at a time:
1. `git cherry-pick <the part's single commit>`.
2. If there are conflicts, keep **both** sides' behaviour.
   - `.resx`: keep every key, with no duplicates.
   - `PublicTypes.txt`: take the union, sorted as the file is.
   - `TypographyKnownOffenders.txt`: keep both sides' deletions.
   - Docs: follow the ordering conventions in §5.
3. Run `dotnet build ZauberCMS.sln -c Release`. It must give 0 warnings.
4. Run the full tests (PowerShell):
   `$env:ZAUBER_TEST_SQLSERVER='Server=(localdb)\MSSQLLocalDB;Integrated Security=true;TrustServerCertificate=true'; dotnet test --solution ZauberCMS.sln -c Release`
   - Docker must be running, for the PostgreSQL and Redis Testcontainers.
   - All tests must pass, apart from the 2 ZA-472 skips.
   - `AsyncQueryGuardTests`, `GridColumnGuardTests`, `TypographyGuardTests`, `ZauberTextResourceTests` and
     `PublicApiTests` are guards. Fix whatever they flag; don't weaken them.
5. Run `./tests/template-smoke.ps1`. It must pass.
6. If the part added a migration and HEAD gained another since the part's base, delete the part's migrations and
   regenerate them with `./migrations.ps1 -MigrationName <name>`. Then check there is no drift
   (`dotnet ef migrations has-pending-model-changes` for all three contexts).
7. `git push origin rework-2026`.
8. Clean up: `git worktree remove C:/Projects/ZauberCMS-<part>`, then `git branch -D phase-<part>`.
   - If you pushed the WIP branch, also delete it on origin: `git push origin --delete phase-<part>`.

## 5. Rules that must not be broken (from AGENTS.md, the Roadmap and the owner)

- **Never** commit, revert or check out `ZauberCMS.Web/app.db`. It is modified locally and holds the owner's state.
  Stage files by path.
- **Never** push or merge to `main-static`: every push there publishes to nuget.org. Never push `master`.
  Push `rework-2026` after every finished part.
- Leave `.playwright-mcp/` alone.
- One commit per part on `rework-2026`. Its message ends with the attribution line your tool uses. Claude's commits
  ended with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
- **The owner's standing instructions:**
  - Base decisions on Umbraco: "We want to be the Blazor alternative to Umbraco". "Just use Umbraco as the basis of your
    decisions": decide each design question or proposal Umbraco's way, record it as a D-row in
    `Docs/Roadmap.md` (with the Umbraco comparison), and build it. Ask the owner only if a choice would **reverse a
    decision the owner made themselves**.
  - No backlog: "I don't want a backlog, I just want everything done in these phases". Every finding or proposal goes
    into a phase part and gets built. Phase 12 is **only** the .NET 11 move, plus the Radzen-dependent ZA-472.
  - Parallelism: "always run things paralell where you can". Independent parts run at the same time, each in its own
    worktree with its own ID range and port.
  - Commit and push `rework-2026` after each phase, without asking.
  - UI consistency: "We must have consistent fonts and UI through everything". All UI uses the convention in
    `Docs/AdminUI.md` "Typography and page layout": `admin-type.css` roles, `AdminPageHeader`, `AdminBox`,
    `AdminHeading`, `AdminFooterActions`, `PropertyInfo` and theme tokens. Never inline fonts, raw `<h*>`, Tailwind
    type or colour utilities, hard-coded colours, or class names that don't exist.
- **Definition of Done** for every part:
  - build with 0 warnings;
  - full tests on all four databases (above), with a regression test for each defect;
  - the smoke test when start-up, packaging, the installer or the template is touched;
  - a browser check of the changed screens: run the dev site from the worktree on a **scratch copy** of the database, on
    the part's port;
  - docs and release notes updated in the same change;
  - a self-review, then the project's audit runbook (`.claude/skills/audit/SKILL.md`, scope "changed") over the diff.
- Run the dev site for a browser check (bash, from the worktree):
  `cd ZauberCMS.Web && Zauber__ConnectionString="DataSource=<scratch folder>/app.db;Cache=Shared" dotnet run -c Release --urls http://127.0.0.1:<port>`
  - The tracked `app.db` has no accounts, so the installer runs first and creates the administrator in the scratch copy.
- **Doc ordering conventions:**
  - Roadmap Status lines run oldest first.
  - `.audit/report.md` "After Roadmap Phase …" header lines run newest first.
  - `.audit/history.md` sections run newest first.
  - Decision rows are in numeric order.
  - Each part has a `#### Phase 10X — <title> — DONE (date)` section after the previous part's.
- Process briefs used for every part: [process/brief-part-common.md](process/brief-part-common.md) (rules, Definition of
  Done, write-up) and [process/brief-merge.md](process/brief-merge.md) (merge steps).
  - Their paths to `scratchpad\…` are from the old session. The files now live in this folder.
  - [process/coordinator-log-2026-11-28.md](process/coordinator-log-2026-11-28.md) is the full session log: every part,
    commit, decision and ID range.

## 6. IDs, and what else is open

- **IDs held by unfinished parts:** 10ui-2g, 2h and 2i (see §2) and 10ui-3 (D400–D409, ZA-550–ZA-559, ZP-240–ZP-249).
  - Once they land, the **next free** IDs are **ZA-630, ZP-320 and D480**, above every used or held ID.
  - `.audit/report.md` line 5 keeps the held-ranges list. Update it when you merge.
  - A new part takes the next block of ten: D480–D489, ZA-630–ZA-639, ZP-320–ZP-329, port 5720, and so on.
- **Open and assigned:**
  - The 10ui-3 items in §3.
  - ZA-472: Radzen's tree keyboard focus after a redraw. It waits for a Radzen fix, tied to Phase 12's package update.
    - Two skipped tests describe the right behaviour.
    - An upstream issue text and a patch outline are in the Roadmap's Phase 10y-2 section.
    - Opening that issue or pull request on Radzen's GitHub is public: ask the owner first.
- **Open and still to be assigned to a part** (no backlog; decide each Umbraco's way, then build):
  - ZA-600 to ZA-603 and ZP-290, from 10ui-2g ([parts/10ui-2g-findings.md](parts/10ui-2g-findings.md)):
    - ZA-600: generated sitemap files become static web assets.
    - ZA-601: Global Settings saves a stale copy.
    - ZA-602: members-only pages appear in the sitemap.
    - ZA-603: restoring a version with a block of a deleted element type.
    - ZP-290: read its text in 2g's `report.md`.
  - ZA-611, from 10ui-2h: the tag editor's sort is drag-only. Fix it with `SortRows`, as D440/D463 do.
  - Put them in one or two parts after 2g, 2h and 2i land, beside or before 10ui-3. Each new part's audit will find a few
    more; do those in the same way until nothing is open but ZA-472.
- Then **Phase 12: the move to .NET 11** (see its section in the Roadmap), including the Radzen update and ZA-472.
