# Merge brief — last round of Phase 10 (10r, 10s, 10t, 10u) — read in full

You merge finished part commits onto `rework-2026` in the main checkout `C:\Projects\ZauberCMS`, one at a time, in
the order the coordinator sends them. ZauberCMS is a Blazor CMS (.NET 10); read `AGENTS.md` (rules 1–7, Definition of
Done) first.

## Hard rules
- Work in `C:\Projects\ZauberCMS` on branch `rework-2026` (check `git branch --show-current`). Never edit, build or
  commit inside the part worktrees (`C:\Projects\ZauberCMS-10r/-10s/-10t/-10u`); read from them only if useful.
- **Never stage, commit, revert or checkout `ZauberCMS.Web/app.db`** (modified locally: the owner's state). Never touch
  `.playwright-mcp/`. Stage files by path or `git add -u` then `git restore --staged ZauberCMS.Web/app.db`; check
  `git diff --cached --stat` before committing.
- Never push or merge `main-static` or `master`. Push `rework-2026` only.
- Scratchpad: never write `checkpoint.md`, `COORDINATOR-*` or `BRIEF-*`; use `merge-<part>-notes.md`.
- Don't remove worktrees or branches (the coordinator does).

## Steps per part
1. `git cherry-pick <commit>` onto the current `rework-2026` HEAD. If the part's parent is HEAD it applies cleanly;
   otherwise resolve conflicts:
   - **Code:** keep both sides' behaviour. Read both commits' intent (`git show <commit> --stat`, the conflicting
     hunks, and the HEAD commits that touched the file). Typical overlaps: `ContentEditor.razor`, `UpdateMedia*.razor`,
     `MediaPickerProperty.razor`, `ZauberSetup.cs`, settings/validator, `appsettings.json` ×3,
     `tests/ZauberCMS.Core.Tests/Bootstrap/Snapshots/PublicTypes.txt` (union, sorted as the file is),
     `ZauberTextResourceTests` lists (union).
   - **`.resx`:** keep every key from both sides (keys appended at the end; no duplicates; valid XML).
   - **Docs** keep both sides: `Docs/Roadmap.md` Status lines run **oldest-first** (the newer part's line after);
     Phase 10 part sections in letter order (10m … 10u) after the earlier parts; decision rows in **numeric order**;
     `.audit/report.md` "After Roadmap Phase …" header lines **newest-first** (the merged part's line on top), open lists
     = union minus everything either side fixed/adopted, counts in summaries recomputed; `.audit/history.md` sections
     **newest-first** (merged part on top). `AGENTS.md`: merge sentences, don't drop facts.
   - **Migrations:** if the part added one and HEAD gained another since its base, delete the part's three migration
     files + restore HEAD's snapshots, then regenerate with `./migrations.ps1 -MigrationName <same name>` from the repo
     root (all three providers + snapshots), and check the generated Up/Down only contain the part's change.
   After resolving, `git cherry-pick --continue` keeping the part's message (amend allowed to fix up).
2. `dotnet build ZauberCMS.sln -c Release` → 0 warnings, 0 errors (keep output to errors/warnings).
3. Full tests on all four database variants (Docker is running for PostgreSQL/Redis Testcontainers):
   PowerShell: `$env:ZAUBER_TEST_SQLSERVER='Server=(localdb)\MSSQLLocalDB;Integrated Security=true;TrustServerCertificate=true'; dotnet test --solution ZauberCMS.sln -c Release`
   → all pass, none skipped (report counts). A failure: find whether the merge caused it (fix in the merge commit) or
   it is flaky (re-run that test; report it).
4. `./tests/template-smoke.ps1` → passes. If CI's stamp/commit-back step was touched: `bash tests/commit-back-test.sh`.
5. Any fix-up from steps 2–4 → `git commit --amend --no-edit` (one commit per part on `rework-2026`; its message ends
   with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`).
6. `git push origin rework-2026`.

## Return (≤ 150 words)
New commit hash on `rework-2026`; conflicts and how resolved (files); fix-ups made; build warnings; test counts per
run (passed/skipped/failed) incl. SQL Server/PG/Redis; smoke result; pushed yes/no; anything the coordinator must know.
