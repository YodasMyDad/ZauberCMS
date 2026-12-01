# Handoff — where to continue (2026-11-29)

Phase 10, Phase 11 and Phase 12 are done. **Next is release planning with the owner.** Read this file, then
[AGENTS.md](../../AGENTS.md), then [Roadmap.md](../Roadmap.md) ("Status", then "Phase 12").

The notes in [parts/](parts/) and [process/](process/) are the record of the finished 10ui parts. They are not a
todo list. There are no worktrees left to merge.

## State of `rework-2026`

- Pushed. The installer change is **`ada1c299`** (D500): an existing site asks only for the administrator.
  **`c0d642cf`** closed Phase 10ui-3. This note is the commit on top of `ada1c299`.
- Release build: 0 warnings.
- Last full suite, Phase 12: **2856 passed, 2 skipped** (the ZA-472 tests) on SQLite, SQL Server LocalDB, PostgreSQL
  and Redis. Template smoke test passed. Release build: 0 warnings.
- The 2 skips are deliberate: `TreeRevealTests.ZA472_…` wait for a Radzen fix (ZA-472).
- **1 open finding:** ZA-472 (Low). Phase 12 moved Radzen to 13.4.0. That build does not fix the tree keyboard focus
  (D341). The two tests stay skipped. Do not open a public Radzen issue without asking the owner. The report text
  and patch outline are in the Roadmap's Phase 10y-2 section.
- **Next free IDs: ZA-752, ZP-341, D508; RV-100** in the UI programme's register (`Docs/ui-ux/ROADMAP.md`). D501–D504 are Phase 12; D505–D507 are the UI programme's P1. Do not reuse a skipped ID.
- Dependabot reports 25 vulnerabilities on the default branch `main-static` (17 high, 7 moderate, 1 low). That
  branch is not this one. Do not push it.

## Phase 12 is done

[Roadmap.md](../Roadmap.md) "Phase 12 — .NET 11 (D4)". The packages target `net11.0` (SDK 11.0.100). Runtime Async stays
off for application code (D501). Forms use `ValidateAsync` (D502). SQL Server SQL stays at compatibility level 150
unless `Zauber:SqlServerCompatibilityLevel` says otherwise (D503). Radzen is 13.4.0 and ZA-472 is still open.
Hot reload of Razor, a C# method body and `admin.css` applied on the dev site without a restart.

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
- No backlog. A new finding goes into the phase you are in and gets built. Phase 12 is done. ZA-472 stays open.
- UI uses [AdminUI.md](../AdminUI.md) "Typography and page layout".
- Definition of Done: Release build 0 warnings; full tests on all four databases, with a regression test per
  defect; `./tests/template-smoke.ps1` when start-up, packaging, the installer or the template changes; a browser
  check on a scratch copy of the database; docs and release notes in the same change; a self-review, then the
  audit runbook (`.claude/skills/audit/SKILL.md`, scope "changed").
- Doc order: Roadmap Status oldest first; `.audit/report.md` "After …" lines newest first; `.audit/history.md`
  newest first; D-rows numeric.
- Run the dev site for a browser check from a scratch copy. Do not point it at the working-copy `app.db`.
