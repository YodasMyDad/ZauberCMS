# Handoff — where to continue (2026-11-29)

Phase 10 and Phase 11 are done. **Next is Phase 12 (.NET 11).** Read this file, then [AGENTS.md](../../AGENTS.md),
then [Roadmap.md](../Roadmap.md) ("Status", then "Phase 12").

The notes in [parts/](parts/) and [process/](process/) are the record of the finished 10ui parts. They are not a
todo list. There are no worktrees left to merge.

## State of `rework-2026`

- Pushed. The installer change is **`ada1c299`** (D500): an existing site asks only for the administrator.
  **`c0d642cf`** closed Phase 10ui-3. This note is the commit on top of `ada1c299`.
- Release build: 0 warnings.
- Last full suite, at the 10ui-3 merge: **2834 passed, 2 skipped** on SQLite, SQL Server LocalDB, PostgreSQL and
  Redis. The installer change was tested as the installer suite only: **132 passed, 0 skipped**, on SQLite, SQL
  Server LocalDB and PostgreSQL. The template smoke test was not re-run for D500 (the empty-database path is
  unchanged).
- The 2 skips are deliberate: `TreeRevealTests.ZA472_…` wait for a Radzen fix (ZA-472).
- **1 open finding:** ZA-472 (Low). It goes with the Radzen update in Phase 12. Do not open a public Radzen issue
  without asking the owner. The report text and patch outline are in the Roadmap's Phase 10y-2 section.
- **Next free IDs: ZA-650, ZP-340, D501.** D500 is used. Do not reuse a skipped ID.
- Dependabot reports 25 vulnerabilities on the default branch `main-static` (17 high, 7 moderate, 1 low). That
  branch is not this one. Do not push it.

## What Phase 12 is

[Roadmap.md](../Roadmap.md) "Phase 12 — .NET 11 (D4)". In short:

- Retarget to `net11.0` (`Directory.Build.props`, the template's own csprojs), `AnalysisLevel` 11.0, the
  `global.json` SDK pin, and the Microsoft/EF/Npgsql packages to 11.x. Serilog.AspNetCore 11. ZauberCMS.RTE 4
  already has a net11.0 build.
- Read the .NET 11, ASP.NET Core, Blazor, EF Core and C# release notes first, and write what affects ZauberCMS
  into the Roadmap before changing code. Do not start the move until the owner asks: the standing instruction
  through Phase 10 was not to start Phase 12 unless asked. If this handoff is the ask, that instruction is lifted.
- Full retest on SQLite, SQL Server, PostgreSQL and Redis.
- ZA-472 with the Radzen update: un-skip the two tests once a Radzen build fixes the tree focus, and drop the
  caveat in [AdminUI.md](../AdminUI.md) "Tree data".
- When the packages move, run axe again over Radzen's markup and report what is still Radzen's.
- Hot reload: check the dev site and a template-built site.

Everything the Phase 12 section used to list besides ZA-472 and that axe pass is already built. Do not reopen it.

## Installer (D500, so a clone is not treated as a new site)

`ZauberCMS.Web`'s tracked `app.db` has sample pages and no administrator. The installer then asks only for the
administrator. It does not ask for a site name, a language, the registration switch or starter content, and it
does not run a kit. Detail: [Installer.md](../Installer.md). An empty database still gets the full wizard.

## Rules that must not be broken

- **Never** commit, revert or check out `ZauberCMS.Web/app.db`. It holds the owner's local state. Stage by path.
- **Never** push or merge to `main-static`: every push there publishes to nuget.org. Never push `master`.
  Push `rework-2026` after each finished part.
- Leave `.playwright-mcp/` alone.
- One commit per part. Its message ends with the attribution line your tool uses.
- Base a design question on Umbraco, record it as a D-row, and build it. Ask the owner only if a choice would
  reverse a decision the owner made themselves.
- No backlog. A new finding goes into the phase you are in and gets built. Phase 12 is the .NET 11 move plus ZA-472.
- UI uses [AdminUI.md](../AdminUI.md) "Typography and page layout".
- Definition of Done: Release build 0 warnings; full tests on all four databases, with a regression test per
  defect; `./tests/template-smoke.ps1` when start-up, packaging, the installer or the template changes; a browser
  check on a scratch copy of the database; docs and release notes in the same change; a self-review, then the
  audit runbook (`.claude/skills/audit/SKILL.md`, scope "changed").
- Doc order: Roadmap Status oldest first; `.audit/report.md` "After …" lines newest first; `.audit/history.md`
  newest first; D-rows numeric.
- Run the dev site for a browser check from a scratch copy. Do not point it at the working-copy `app.db`.
