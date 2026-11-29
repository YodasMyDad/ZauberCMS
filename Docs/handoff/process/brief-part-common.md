# Common rules for Phases 10m–10q (five parts running in parallel) — read in full before starting

ZauberCMS: a Blazor-native CMS for .NET 10, positioned as **the Blazor alternative to Umbraco**. Today is 2026-11-28.
Owner direction: "if decisions are needed, base it on Umbraco as we are trying to bring this inline with Umbraco."
Don't ask questions: decide Umbraco's way (adapted to Blazor/.NET), record each decision as a new row in the
owner-decisions table of `Docs/Roadmap.md` (Umbraco comparison + reasoning), and build. The owner chose on 2026-11-28
to build ZP-020, ZP-021, ZP-023 and ZP-025 Umbraco-style (asked directly); the other items need no owner decision.

## Where you work
Each part has its own git worktree, all branched from `rework-2026` at `16d98f3` (Phase 10 complete incl. 10k):

| Part | Worktree / branch | Port | Decisions | Findings | Proposals |
| --- | --- | --- | --- | --- | --- |
| 10m admin UX fixes | `C:\Projects\ZauberCMS-10m` / `phase-10m` | 5420 | D200–D209 | ZA-350–359 | ZP-040–049 |
| 10n Block List | `C:\Projects\ZauberCMS-10n` / `phase-10n` | 5430 | D210–D219 | ZA-360–369 | ZP-050–059 |
| 10o Actions menu | `C:\Projects\ZauberCMS-10o` / `phase-10o` | 5440 | D220–D229 | ZA-370–379 | ZP-060–069 |
| 10p inline validation | `C:\Projects\ZauberCMS-10p` / `phase-10p` | 5450 | D230–D239 | ZA-380–389 | ZP-070–079 |
| 10q image cropper | `C:\Projects\ZauberCMS-10q` / `phase-10q` | 5460 | D240–D249 | ZA-390–399 | ZP-080–089 |

- Work ONLY in your own worktree. Use absolute paths under it for every Read/Edit/Write/Grep/Glob; start every shell
  command with `cd /c/Projects/ZauberCMS-10X &&` (Bash) or `Set-Location C:\Projects\ZauberCMS-10X;` (PowerShell).
  Your session's default directory is the main checkout `c:\Projects\ZauberCMS`: **never edit, build, test or commit
  there**, nor in another part's worktree. Check `git branch --show-current` before committing. Give any subagent
  these same rules (paste them).
- Use only your own ID ranges above. A defect you find in your scope: fix it. Out of scope: record it in
  `.audit/report.md` with an id from your range, assigned to "Phase 12" (the coordinator reassigns).
- Scratchpad: never write `checkpoint.md`, `COORDINATOR-*` or `BRIEF-*` files there; use a uniquely named file
  (prefix with your part, e.g. `10n-notes.md`) and your own scratch database folder (e.g. `scratchpad/10n-site/`).
- **Merge-friendliness** (the parts touch neighbouring files): keep edits to shared files small and additive; put
  new UI in new components and add them with as few lines as possible; don't reformat or reorder markup, `.resx`
  files or docs you don't need to change; append `.resx` keys at the end of your area's file.

## Project rules you must follow
Read `AGENTS.md` (rules 1–7, extension points, high-risk areas, Definition of Done), then in `Docs/Roadmap.md`: the
Status section, the owner-decisions table (esp. D18 v5 breaks, D27 services do no authorisation, D32 error
boundaries, D37/D90–D97/D160–D162/D170–D173 localisation, D150–D156 accessibility, D66–D73 roles and access,
D101/D140–D142 path base) and "Working rules". Then `Docs/AdminUI.md` ("Localisation" and the accessibility
conventions — follow both literally), `Docs/Standards.md`, and the Docs file for your area. Read your items in
`.audit/report.md` and the top of `.audit/history.md` (format).
- All visible text, `aria-label`, `title`, panel titles and messages go through the localiser (`L["…"]`,
  `L.Plural(...)` for counts), keys in your area's English `.resx`. Log messages and exceptions stay English.
- New UI meets the D150–D156 bar (WCAG 2.1 AA): `IconButton` for icon-only buttons, labels with real ids, keyboard
  operable, focus handling in panels. The guard tests (`ZauberTextResourceTests`, the icon-button guard, the
  path-base source scans) must pass.
- Public API additive where possible; a break is allowed (D18) but listed under "Breaking:" in the release notes.
  Type full names are persisted data (rule 2). Schema change = three migrations via `./migrations.ps1` (rule 1) —
  avoid it if an existing JSON/extended-data column can hold the data. Extension points are discovered, not
  registered (rule 3): a plugin must be able to extend what you build.

## Definition of Done (none optional)
- `dotnet build ZauberCMS.sln -c Release` → 0 warnings, 0 errors (keep output to errors/warnings).
- `dotnet test --solution ZauberCMS.sln -c Release` passes incl. SQL Server LocalDB (`ZAUBER_TEST_SQLSERVER`),
  PostgreSQL and Redis (Docker is running; Testcontainers use their own containers and GUID databases, so parallel
  runs are safe; see `Docs/Standards.md` §9). A regression test per defect, tests for new behaviour.
- Start-up / packaging / template touched → `./tests/template-smoke.ps1` passes.
- Browser: run the dev site from your worktree with `--urls http://127.0.0.1:<your port>` on a scratch copy of the
  database (copy `ZauberCMS.Web/app.db` into your own scratch folder and point the site at it; **never commit,
  revert or checkout `ZauberCMS.Web/app.db`**). Verify your screens, keyboard included. State what you verified and
  what not.
- Docs updated in the same change (AdminUI.md, FrontEnd.md, Editors.md, AGENTS.md facts, release notes). Never write
  versions into docs.
- `doublecheck` skill self-review, then the `audit` skill with scope `changed` over your diff
  (`git diff 16d98f3` in your worktree); fix in-scope findings, record the rest.
- Write-up (merge-friendly): in `Docs/Roadmap.md` a section `#### Phase 10X — <title> — DONE (2026-11-28)` placed
  after the last Phase 10 part's section (10l or 10k), one Status line, your decision rows in numeric order;
  `.audit/report.md`: your items out of the open lists (proposals → adopted), an "After Roadmap Phase 10X" header line
  with build/test counts; `.audit/history.md`: a Phase 10X section on top.
- **One commit on your branch** (message `feat:`/`fix: … (Roadmap Phase 10X)`, last line
  `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`), never staging `app.db`. **Do not push, merge or switch
  branches** — the coordinator merges.

## Return (≤ 200 words)
Commit hash; what was built (by item id); decisions (D-number, one line, Umbraco comparison); build/test counts and DB
variants; browser-verified vs not; new findings (id → phase); breaking changes; shared files you edited outside your
own new files (for the merge).
