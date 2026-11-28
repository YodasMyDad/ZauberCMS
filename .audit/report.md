# ZauberCMS Audit Report

Last full run: 5668365 (2026-11-25, full) · Last changed run: 65af181+wt (2026-11-28, Roadmap Phase 10k: each back-office user's admin language, branch `phase-10k`, merged after Phase 10i) · Mode: fix
Build: PASS · Warnings: 0 (warnings are errors since Phase 11b) · Vulnerable packages: 0 · Outdated majors: 15 (the .NET 11 set, held by D4)
Next free IDs: ZA-400 (findings; ZA-350…ZA-399 held by the five parallel parts 10m, 10n, 10o, 10p, 10q) · ZP-090 (proposals) — numbering goes on above every used and held ID, for both · Umbraco reference: not yet compared (first run with lenses G and H to come) · Used: ZA-001…ZA-219, ZA-230…ZA-235, ZA-250…ZA-253, ZA-260…ZA-264, ZA-270, ZA-271, ZA-280…ZA-284, ZA-290…ZA-298, ZA-300…ZA-309, ZA-310…ZA-319 (Phase 10i), ZA-320…ZA-329 (Phase 10j; ZA-321 dropped), ZA-330…ZA-335 (Phase 10k), ZA-340 (Phase 10l), ZA-360…ZA-369 (Phase 10n), ZA-370…ZA-379 (Phase 10o; ZA-371 dropped), ZA-380…ZA-387 (Phase 10p), ZA-390…ZA-397 (Phase 10q) · Unused (skipped, not to be filled): ZA-220…ZA-229, ZA-236…ZA-249, ZA-254…ZA-259, ZA-265…ZA-269, ZA-272…ZA-279, ZA-285…ZA-289, ZA-299, ZA-336…ZA-339, ZA-341…ZA-349, ZA-388, ZA-389, ZA-398, ZA-399 · Proposals used: ZP-001…ZP-003, ZP-010 (Phase 10h-1; adopted and built in Phase 10k), ZP-020…ZP-026 (Phase 10i; ZP-025 adopted and built in Phase 10n, ZP-021 in Phase 10o, ZP-023 in Phase 10p, ZP-020 in Phase 10q), ZP-030, ZP-031 (the Phase 10h audit), ZP-032, ZP-033 (Phase 10j, adopted in 10l), ZP-070…ZP-072 (Phase 10p), ZP-080, ZP-081 (Phase 10q); unused (skipped, not to be filled): ZP-004…ZP-009, ZP-011…ZP-019, ZP-027…ZP-029, ZP-050…ZP-059, ZP-060…ZP-069, ZP-073…ZP-079
After Roadmap Phase 10n (2026-11-28, on its own branch `phase-10n`, `/audit changed` over 16d98f3+wt, in parallel with 10m, 10o, 10p and 10q, merged after 10o, 10q and 10p): Build PASS · Warnings: 0 · Vulnerable packages: 0 · Tests: 1971 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis (1819 on its own branch) · Template smoke test passes · a fresh diff reviewer, a Core and a Components unit reviewer, a browser walk (keyboard): ZA-318 fixed (D210, D211, D216) and ZP-025 adopted and built (D212–D215); ZA-362 (High, the phase's own tree selection), ZA-363, ZA-364 (Medium) and ZA-365…ZA-368 (Low) found by the audit and fixed; ZA-360, ZA-361, ZA-369 (Low) recorded for Phase 12; no proposals (ZP-050…ZP-059 unused, skipped, not to be filled). Used: ZA-360…ZA-369. Next free IDs: ZA-400, ZP-090
After Roadmap Phase 10p (2026-11-28, on its own branch `phase-10p`, `/audit changed` over 16d98f3+wt, in parallel with 10m, 10n, 10o and 10q, merged after 10o and 10q): Build PASS · Warnings: 0 · Tests: 1933 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis (1812 on its own branch) · Template smoke test passes · agent K, a diff reviewer, two unit reviewers; a browser walk (Playwright, axe-core) in two rounds: ZP-023 adopted and built (D230–D234); ZA-380, ZA-381 (Low) and ZA-382 (Medium) found and fixed while building; ZA-384, ZA-385 (Medium) and ZA-386 (Low) found by the audit and fixed; ZA-383 and ZA-387 (Low) recorded (Phase 12); ZP-070…ZP-072 proposed. Used: ZA-380…ZA-387 (ZA-388, ZA-389 unused, skipped, not to be filled), ZP-070…ZP-072 (ZP-073…ZP-079 unused, skipped, not to be filled). Next free IDs: ZA-400, ZP-090
After Roadmap Phase 10q (2026-11-28, on its own branch `phase-10q`, `/audit changed` over 16d98f3+wt, in parallel with 10m–10p, merged after 10o): Build PASS · Warnings: 0 · Vulnerable packages: 0 · Tests: 1901 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis (1872 on its own branch) · Template smoke test passes · commit-back step test 55 checks pass · a diff reviewer and a unit reviewer, the builder's browser walk (keyboard, axe-core, the front end): ZP-020 built (D240–D244); ZA-390 (Medium) found while building and recorded for Phase 12; ZA-391 (High, older: restricted media through `..%5C`), ZA-394, ZA-395 (Medium) and ZA-392, ZA-393, ZA-396, ZA-397 (Low) found by the audit and fixed; ZP-080, ZP-081 proposed; ZA-398, ZA-399 unused (skipped, not to be filled). Next free IDs: ZA-400, ZP-090 (ZA-350…ZA-399 held by the five parts of this round; 10q used ZA-390…ZA-397, ZP-080, ZP-081)
After Roadmap Phase 10o (2026-11-28, on its own branch `phase-10o`, `/audit changed` over 16d98f3+wt, in parallel with 10m, 10n, 10p, 10q): Build PASS · Warnings: 0 · Tests: 1810 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis · a diff reviewer and a unit reviewer, the orchestrator's browser walk: ZP-021 built (D220–D224); ZA-370 found and fixed while building, ZA-371 dropped (not a defect); ZA-373…ZA-377, ZA-379 found by the audit and fixed (3 Medium, 3 Low); ZA-372 (Medium) and ZA-378 (Low) recorded for Phase 12. Used: ZA-370…ZA-379 (Phase 10o's range; ZA-371 dropped); no proposals (ZP-060…ZP-069 unused, skipped, not to be filled)
After Roadmap Phase 10k (2026-11-28, on its own branch `phase-10k`, `/audit changed` over 65af181+wt, merged after 10i): Build PASS · Warnings: 0 · Vulnerable packages: 0 · Tests: 1781 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis (1669 on its own branch) · Template smoke test passes · a diff reviewer and two unit reviewers, the orchestrator's browser walk: ZP-010 built (D180–D185); ZA-330 (Medium) found and fixed while building; ZA-331 (Medium), ZA-332, ZA-334, ZA-335 (Low) found by the audit and fixed; ZA-333 (Low, needs repro) recorded for Phase 12. Used: ZA-330…ZA-335 (ZA-336…ZA-339 unused, skipped, not to be filled). **Phase 10 complete** (10–10l). Next free IDs: ZA-350, ZP-034
After Roadmap Phase 10i (2026-11-28, on its own branch `phase-10i`, merged after 10l): Build PASS · Warnings: 0 · Vulnerable packages: 0 · Tests: 1732 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis (1631 on its own branch) · Template smoke test passes · commit-back step test passes · `doublecheck` self-review and `/audit changed` over the phase (a diff reviewer and a product agent with the keyboard and axe, after two `doublecheck` reviewers); browser keyboard walk and axe-core on 16 screens. ZA-128, ZA-194, ZA-261…ZA-264, ZA-270 fixed (WCAG 2.1 AA, D150–D156; ZA-270's text in plural forms at the merge, D170); ZA-310 and ZA-312 found and fixed while building (Low); ZA-311 recorded (Low, Phase 12, Radzen's markup); ZP-020 proposed; the audit's ZA-313 (High), ZA-314, ZA-315 (Medium) fixed and ZA-316…ZA-318 (Medium), ZA-319 (Low) recorded (Phase 12), ZP-021…ZP-026 proposed; ZP-027…ZP-029 unused (skipped, not to be filled). **Phase 10 complete** (10–10l; 10k, each back-office user's admin language, an extra part the owner asked for, in progress). Next free IDs: ZA-350, ZP-034
After Roadmap Phase 10l (2026-11-28, on its own branch `phase-10l`, in parallel with 10i and 10k): Build PASS · Warnings: 0 · Vulnerable packages: 0 · Tests: 1682 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis · Template smoke test passes · ZP-032 (a warning for a translation's plural form its language does not have, D190) and ZP-033 (the role-delete refusal names what the role restricts, D191) adopted and built · ZA-340 found and fixed while building (Low); ZA-341…ZA-349 unused (skipped, not to be filled); `doublecheck` self-review. Next free IDs: ZA-350, ZP-034
After Roadmap Phase 10j (2026-11-28, on its own branch `phase-10j`, in parallel with 10i): Build PASS · Warnings: 0 · Vulnerable packages: 0 · Tests: 1676 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis · Template smoke test passes · ZP-030 (plural forms by the Unicode CLDR's rules, D170–D172) and ZP-031 (a typed `RedirectToCurrentPageWithStatus`, D173) adopted and built · `/audit changed` over the phase (two unit reviewers, a diff reviewer): ZA-320, ZA-322…ZA-329 found and fixed (Low), ZA-321 dropped (CLDR's plural data inherits by truncation); ZP-032, ZP-033 proposed. Next free IDs: ZA-330 (ZA-310…ZA-319 held by 10i, in progress), ZP-034
After the Phase 10h audit (2026-11-28, `/audit changed` over f7c38f2..b50f841, the whole of 10h and 11i's merge, made on branch `audit-10h`, merged after 11j): Build PASS · Warnings: 0 · Vulnerable packages: 0 · Tests: 1621 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis (1599 on its own branch) · Template smoke test passes (with a new check, ZA-306) · agent K, four unit reviewers, a diff reviewer and a verifier: ZA-300, ZA-301 (Medium) and ZA-302…ZA-309 (Low) found and fixed (D160–D162); ZP-030, ZP-031 proposed; ZA-128's roll-up gains the sign-out page's `lang`, six icon buttons and two pages' `label for` (10i). Next free IDs: ZA-320 (ZA-310…ZA-319 held by 10i, in progress), ZP-032
After Roadmap Phase 11j (2026-11-28, merged after 10h): Build PASS · Warnings: 0 · Vulnerable packages: 0 · Tests: 1603 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis (1559 on its own branch) · Template smoke test passes · commit-back step test 55 checks pass · `/audit changed` over the phase (a diff reviewer and two unit reviewers): ZA-251, ZA-252 fixed (D140–D143); ZA-290 found and fixed while building; ZA-291 (Medium) and ZA-292…ZA-298 (Low) found by the audit and fixed; ZA-299 unused (skipped, not to be filled). Next free ID: ZA-300 (ZA-300…ZA-319 held by the Phase 10h audit and Phase 10i, in progress)
After Roadmap Phase 11i (2026-11-28, merged after 10h): Build PASS · Warnings: 0 · Vulnerable packages: 0 · Tests: 1581 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis (1537 on its own branch) · Template smoke test passes · commit-back step test 55 checks pass · `/audit changed` over the phase (a diff reviewer and a unit reviewer): ZA-217, ZA-219, ZA-235 fixed (D100–D102); ZP-002, ZP-003 adopted and built (D103, D104); ZA-250 found and fixed while building; ZA-253 found by the audit and fixed (Low); ZA-251, ZA-252 recorded (Low, Phase 11j); ZA-254…ZA-259 unused (skipped, not to be filled). Next free ID: ZA-300 (ZA-290…ZA-299 held by Phase 11j, in progress)
After Roadmap Phase 10h-4 (2026-11-28, merged after 10h-2 and 10h-3): Build PASS · Warnings: 0 · Vulnerable packages: 0 · Tests: 1533 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis (1521 on its own branch) · Template smoke test passes (with a new check, ZA-284); `doublecheck` self-review on the part. ZA-129 fixed (Structure, Settings, Users, the layout, the account pages and Core's messages, D130–D132; with 10h-1 to 10h-3 and the leftovers converted at the merge, Phase 10h done); ZA-271 fixed (D131's describer); ZA-280…ZA-284 found and fixed while building (ZA-284 High: the reset-password page); ZA-285…ZA-289 unused (skipped, not to be filled). Next free ID: ZA-236
After Roadmap Phase 10h-3 (2026-11-28, merged after 10h-2): Build PASS · Warnings: 0 · Tests: 1510 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis (1505 on its own branch) · Template smoke test passes; `doublecheck` self-review (with an independent review of the editors). The property editors, the installer and Core's generic messages localised (D120–D122); ZA-129 still in progress (closes with 10h-4); ZA-270, ZA-271 recorded (Low, Phase 10i); ZA-264 moved from Phase 12 to 10i (owner); ZA-272…ZA-279 unused (skipped, not to be filled). Next free ID: ZA-236
After Roadmap Phase 10h-2 (2026-11-28, on its own branch): Build PASS · Warnings: 0 · Vulnerable packages: 0 · Tests: 1505 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis · `doublecheck` self-review on the part (three independent diff reviewers); verified in the browser. ZA-129 in progress (Content, Media, the editor dialogs and SEO converted, D110, D111; it closes with 10h-4); ZA-260 found and fixed (Low); ZA-261…ZA-263 recorded (Low, Phase 10i), ZA-264 (Low, Phase 12). ZA-265…ZA-269 unused (Phase 10h-2's range; skipped, not to be filled)
After Roadmap Phase 10h-1 (2026-11-28, merged after 10g-2 and 11h): Build PASS · Warnings: 0 · Vulnerable packages: 0 · Tests: 1500 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis (1377 on its own branch) · Template smoke test passes; `doublecheck` self-review on the part. ZA-129 in progress (the mechanism and the first screens, D90–D97; it closes with 10h-4); ZP-010 proposed. Next free ID: ZA-236
After Roadmap Phase 11h (2026-11-28, merged after 10g-2): Build PASS · Warnings: 0 · Vulnerable packages: 0 · Tests: 1489 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis (1400 on its own branch) · Template smoke test passes · `/audit changed` over the phase (a diff reviewer and a unit reviewer): ZA-191, ZA-192, ZA-195, ZA-196 fixed (D80–D83); ZA-230 found and fixed while building; ZA-231…ZA-234 found by the audit and fixed (Low); ZA-235 recorded (Low, Phase 12); ZP-002, ZP-003 proposed. Next free ID: ZA-236
After Roadmap Phase 10g-2 (2026-11-28): Build PASS · Warnings: 0 · Vulnerable packages: 0 · Tests: 1455 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis · Template smoke test passes · ZP-001 built (D72); ZA-214 (D73), ZA-215 fixed; ZA-216 and ZA-197 found while building and fixed; ZA-217 recorded (Phase 12); `/audit changed` over the part (a diff reviewer and two unit reviewers): ZA-218 (Medium) found and fixed with the part's own findings, ZA-219 recorded (Low, Phase 12). Next free ID: ZA-220
After Roadmap Phase 10g (2026-11-28): Build PASS · Warnings: 0 · Vulnerable packages: 0 · Tests: 1366 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis · Template smoke test passes · `/audit changed` over the phase (a diff reviewer and two unit reviewers): ZA-188 fixed (D38 phase, D66–D71); ZA-199…ZA-201 found and fixed while building; ZA-202…ZA-213 found by the audit and fixed (3 High, 4 Medium, 5 Low); ZA-214, ZA-215 recorded (Low, Phase 12); ZP-001 proposed. Next free ID: ZA-216
After Roadmap Phase 10f-2 (2026-11-27): Build PASS · Warnings: 0 · Vulnerable packages: 0 · Tests: 1221 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis · ZA-187 (the URL lookup cached per domain and slug, D64), ZA-190 (domains matched below the path base everywhere, D64), ZA-189 (every redirect honoured, D65) fixed; Phase 10f done. Next free ID: ZA-199
After Roadmap Phase 10f-1 (2026-11-27): Build PASS · Warnings: 0 · Vulnerable packages: 0 · Tests: 1205 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis · ZA-163 (after-commit hook `IAfterEntityCommit<T>`, D62), ZA-155 (resized copies removed with their image, D63), ZA-193 (a domain's redirects deleted through the change) fixed. Next free ID: ZA-199
After the Phase 11 audit follow-ups (2026-11-27): Build PASS · Warnings: 0 · Vulnerable packages: 0 · Tests: 1175 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis · the owner's answers built: ZA-185 (antiforgery attributes on site controllers, D60) and ZA-198 (`Zauber:Jobs` switches, D61) fixed. Next free ID: ZA-199
After Roadmap Phase 11 (audit, 2026-11-27): Build PASS · Warnings: 0 · Vulnerable packages: 0 · Tests: 1165 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis · `/audit changed` over the whole phase (three unit reviewers, two independent diff reviewers, two verifiers): nothing Critical or High from Phase 11; ZA-169…ZA-186 found and fixed (7 Medium, 11 Low), ZA-187…ZA-198 recorded (1 Medium, 11 Low, older than Phase 11). Next free ID: ZA-199. Earlier after-phase lines: [history.md](history.md) run log

> First full run. All findings come from reading code plus the deterministic checks below; **nothing was run in a
> browser or against PostgreSQL/Redis**, so items marked as needing a repro are reasoned, not observed. Critical and
> most High findings were re-read by the auditor before inclusion. No code was changed (report mode); five wrong
> claims in `AGENTS.md` / `Docs/` found by this run were corrected.

## Summary

| Severity | Open | New this run (Phase 10k and its audit) | Fixed this run (Phase 10k and its audit) |
| --- | --- | --- | --- |
| Critical | 0 | 0 | 0 |
| High | 0 | 0 | 0 |
| Medium | 4 | 2 (ZA-330, ZA-331) | 2 (ZA-330, ZA-331) |
| Low | 9 | 4 (ZA-332…ZA-335) | 3 (ZA-332, ZA-334, ZA-335) |

Proposals: eight open, ZP-080 and ZP-081 (Phase 10q: crops on the Media Picker, signed image addresses), ZP-070…ZP-072
(Phase 10p: a pattern check per property, one failed-save notification, Culture and domains' messages by row) and
ZP-022, ZP-024, ZP-026 (the Phase 10i audit: panel titles, page titles, a full picker).
ZP-025 adopted at the owner's word and built in Phase 10n (D212–D215), ZP-023 in Phase 10p (D230–D234), ZP-020 in
Phase 10q (D240–D244), ZP-021 in Phase 10o (D220–D224). ZP-010 adopted
at the owner's word and built in Phase 10k (D180–D185). ZP-032 and ZP-033 adopted and built in Phase 10l (D190,
D191); ZP-030 and ZP-031 in Phase 10j (D170–D173); ZP-002 and ZP-003 in Phase 11i (D103, D104); ZP-001 in Phase
10g-2 (D72).

Phase 10j run (65af181..wt): on added lines no sync-over-async, async void, fire-and-forget, markup, raw SQL, local
time, regex per call or suppression; one `catch` (the localiser's format catch, moved, logs once); three
`static readonly` fields, none mutable (a `Lazy` of the parsed CLDR rules, a stateless rules instance, a culture).
Phase 10h audit run (f7c38f2..b50f841): 8 hits on added lines, each read, none a defect (false positives, and
`InstallerMarkup`, which encodes before it builds markup); whole tree against f7c38f2: empty-catch 17 → 18,
unsanitised-markup 15 → 18 (the same helper), static-mutable 42 → 39, the rest flat.
Phase 10g-2 run: on added lines, no sync-over-async, fire-and-forget, markup, raw SQL, local time, regex or
suppression; the one `async void` is the modal's existing navigation handler, now guarded (ZA-197); three event
unsubscriptions added (ZA-197); seven `catch` blocks, each logs or says why it is empty.
Phase 10g run: no pattern count rose on an added line except two `MarkupString`s, now through the sanitiser (ZA-204),
and one `#pragma warning disable CS0618` with its reason (ZA-200).

Trend (first pattern counts, 2026-11-27, Phase 11 run): sync-over-async 48 · async-void 2 · fire-and-forget 7 ·
empty-catch 15 · unsanitised-markup 15 · raw-sql 1 · new-httpclient 0 · culture-unsafe-compare 6 (the suppressed EF
searches) · local-time 0 · regex-per-call 6 · count-gt-zero 0 · static-mutable 37 · event-subscribe 25 /
event-unsubscribe 22 · httpcontext-accessor 5 · exception-text 11. Flat against 2f4dc41 except regex 8 → 6 and
suppressed warnings 35 → 18; every hit on an added line is moved code or a suppression with its reason.

**Work order and owner decisions: [Docs/Roadmap.md](../Docs/Roadmap.md).** Every open finding is assigned there to
a phase (12: ZA-311, ZA-316, ZA-317, ZA-319, as Phase 10i recorded them, ZA-333, as Phase 10k did, ZA-360,
ZA-361, ZA-369, as Phase 10n did, ZA-372, ZA-378, as Phase 10o did, ZA-383, ZA-387, as Phase 10p did, and ZA-390,
as Phase 10q did); there is no Backlog
(owner, 2026-11-27).
The run's two owner questions were answered and built in the Phase 11 audit follow-ups: ZA-185 (D60) and ZA-198 (D61).
ZA-151 was declined (D39). What each phase fixed and how it was
verified: [history.md](history.md); the earlier after-phase status lines are in its run log.

## Open findings

### ZA-316 [Medium/High] Typing in the Add Property or block-type chooser's search box adds the first match
- Where: `ZauberCMS.Components/Admin/StructureSection/Dialogs/ListContentTypeProperties.razor:5-15`, `Editors/Dialogs/ListContentTypes.razor` (the filterable list) · Category: G · Since: 2026-11-28 (older; found by the Phase 10i audit's product agent) · Roadmap: 12
- Issue / Trigger: both commit on the `RadzenListBox`'s `Change`; Radzen's type-ahead selects the first item that
  starts with a typed letter, which fires `Change`. Structure > Add Property, type "Numeric" in Search: at "N" the
  panel closes and a Navigation Tree property is added (reproduced three times, keyboard and mouse).
- Fix: commit on a click or Enter on an item, not on `Change` (or a search box over a list of buttons, as the card
  view does). Test: a component test that a typed letter keeps the chooser open.

### ZA-317 [Medium/High] No question before unsaved changes are dropped
- Where: `Admin/ContentSection/ContentEditor.razor`, `Admin/MediaSection/UpdateMedia.razor`, the side panels' Cancel (`Modal/BlazoredModalInstance.razor.cs`) · Category: G · Since: 2026-11-28 (older; found by the Phase 10i audit's product agent) · Roadmap: 12
- Issue / Trigger: no `NavigationLock`/`RegisterLocationChangingHandler`/`beforeunload` anywhere: changing a page and
  clicking another tree item, Back, a reload, or a panel's close button drops the edits without a question. Escape
  does not (D154 keeps Escape in a field being typed in for this reason).
- Fix: decide Umbraco's way (it asks "Discard changes?" before leaving an edited workspace or modal): a small shared
  "has changes" state the editors and `ContentEditScope` report, a `NavigationLock` and `beforeunload` while it is
  set, and the panel's Cancel asking when its scope has changes. Then Escape can close from a text box again.

### ZA-390 [Medium/High] A resized copy of a photo with an EXIF orientation is shown on its side
- Where: ImageResize's `SkiaCodec.ResizeAsync` (the `ImageResize` package); every `?width=`/`?height=` address,
  the admin's thumbnails (`rmode=max`) included · Category: B · Since: 2026-11-28 (Phase 10q, older) · Roadmap: 12
- Issue: ImageResize decodes with `SKBitmap.Decode`, which does not apply the EXIF orientation, and the copy keeps no
  EXIF, so a phone photo stored on its side with an orientation tag is shown on its side in every resized copy, while
  the original is shown upright by the browser. Seen: a 100 × 50 JPEG marked "turn 90° clockwise" (orientation 6),
  `?width=50` gives 50 × 25. An upload larger than `MaxImageSizeInPixels` is re-encoded the same way, so its stored
  file loses the tag and is on its side for good. The crop step (D242) turns the image first.
- Fix: in ImageResize, apply `SKCodec.EncodedOrigin` before resizing (as `ImageCropProcessor.Orient` does) and
  release it; or send ZauberCMS's fit requests through the crop step too (a `max` mode there).

### ZA-311 [Low/High] Radzen's markup: the tree's expander and the colour picker's nested button
- Where: Radzen.Blazor's `RadzenTree` (`div.rz-expander[role=presentation][aria-hidden=false]`), every `BaseTree` with an open node; `RadzenColorPicker` (a button inside a `role=button`, `Editors/ColourPickerProperty.razor`) · Category: E · Since: 2026-11-28 (found by Phase 10i's axe run and its audit) · Roadmap: 12
- Issue / Fix: axe-core reports `aria-required-children` (critical) on the tree: a global ARIA attribute on a
  `role="presentation"` element makes the browser keep it, so the tree has a child that is not a group or tree item;
  and `nested-interactive` (serious) on the colour picker. The browser's accessibility tree is right for the tree
  (Playwright: groups of tree items), so screen readers are not misled there. ZauberCMS does not patch Radzen's
  markup: run axe again with the Radzen version Phase 12 moves to, and report what is still there upstream.

### ZA-319 [Low/High] Small admin defects found by the Phase 10i audit
- Where: `Admin/MediaSection/Buttons/CreateMediaButtons.razor`; `ZauberCMS.Core/Languages/Validation/ValidateLanguageDictionary.cs`; `Admin/Layout/SectionLayout.razor` (`RadzenAppearanceToggle`); `ContextMenus/MediaMenus/DeleteMediaContextMenu.cs`, the block list's delete · Category: G · Since: 2026-11-28 (older) · Roadmap: 12
- Issue: "More create options" at the media root opens an empty menu; a dictionary key can be created twice (the
  site uses whichever it meets first); the dark theme is forgotten on every full page load; the media and block
  delete confirmations do not name the item.
- Fix: hide the split part when it has no items; refuse a duplicate key (case-insensitive, as Umbraco does); keep the
  theme in the browser (Radzen's `ThemeService` with a cookie or local storage); name the item in the question.

### ZA-383 [Low/Medium] A property added on a composition's tab is moved to another tab when the type is saved
- Where: `ZauberCMS.Components/Admin/StructureSection/ContentTypeEditor.razor` (`AddProperty`, the orphaned-property step of `Save`) · Category: G · Since: 2026-11-28 (older; found by Phase 10p's browser walk) · Roadmap: 12 · Needs repro
- Issue / Trigger: on a document type whose selected tab came with a composition, Add property puts the property on
  that tab (`TabIndex[SelectedTabIndex]`); the save finds its tab alias missing from the type's own `Tabs` and moves
  it to the first own tab, saying "1 orphaned property was reassigned to a tab" (seen on the sample site's Contact
  Us: added on Content, moved to Form).
- Fix: decide Umbraco's way (a property added on a composition's tab gives the type that tab of its own, as
  Umbraco's document type editor does), and test the save with a property on a composition's tab.

### ZA-387 [Low/High] Synchronous EF queries on the content, media and language save paths
- Where: `ZauberCMS.Core/Content/Services/ContentService.Save.cs` (`StageContentAsync`: the page and content type lookups), `ZauberCMS.Core/Languages/Services/LanguageService.cs` (`SaveLanguageAsync`), `ZauberCMS.Core/Media/Services/MediaService.cs` (`SaveMediaAsync`) · Category: A · Since: 2026-11-28 (older; found by the Phase 10p audit) · Roadmap: 12
- Issue / Fix: `FirstOrDefault`/`Any` without `Async` inside async save methods block the circuit's thread for the
  query (Standards.md §3). Use the `…Async` forms with the method's token; no behaviour change. Test: the save tests
  as they are.

### ZA-333 [Low/Medium] A single-file publish would list no translated admin language
- Where: `ZauberCMS.Core/Localization/ZauberTextCatalog.Cultures.cs` (`SatelliteCultures`) · Category: F · Since: 2026-11-28 (Phase 10k audit) · Roadmap: 12 · Needs repro
- Issue / Fix: the admin languages (D181) are the cultures whose satellite folders (`fr/MySite.resources.dll`) sit
  beside the scanned assemblies; a single-file publish bundles the satellites and has no `Location`, so the list
  would be the default and English only (the text itself still loads). Reproduce with `PublishSingleFile`; if so,
  probe the satellites the runtime can load for that case.

### ZA-372 [Medium/High] An action from the tree or a page's Actions reloads the content editor and drops its unsaved edits
- Where: `Admin/ContentSection/ContentEditor.razor` (`HandleContentChanged`), the `ITreeContextMenu` actions that raise `NotifyContentChanged` for the page (Copy, Move, Sort, Culture and domains, Public access) · Category: G · Since: 2026-11-28 (older; found by Phase 10o, which puts the actions on the page) · Roadmap: 12
- Issue / Trigger: edit a page's name, then Actions > Copy (or Move, …): the action notifies a change of the page, the
  editor reloads what is stored and the edit is gone without a question (block edits get a warning; field edits do
  not). From the tree it was the same, but a page's own Actions menu makes it the usual way. Copy does not change
  the page at all.
- Fix: with the "has changes" state ZA-317 brings (Phase 10m), the editor keeps its edits when the change leaves the
  stored values it shows alone (a Move, Sort or Copy changes no field: take the new place and `DateUpdated` only), or
  asks before an action that would drop them, as Umbraco asks before discarding a workspace's changes.

### ZA-378 [Low/High] The content tree's Delete raises the change event twice
- Where: `ContextMenus/ContentMenus/DeleteContentContextMenu.cs:51`; the service's `NotifyContentDeleted` (`ZauberCMS.Core/Content/Services/ContentService.Delete.cs:81`) already raises `NotifyContentChanged` · Category: C · Since: 2026-11-28 (older; found by the Phase 10o audit) · Roadmap: 12
- Issue / Trigger: every Delete to the recycle bin, from the tree or a page's Actions, reloads every content tree and
  bin tree in every admin circuit twice, and the open editor reloads the binned page twice (media's was fixed as
  ZA-013). Fix: drop the menu's `NotifyContentChanged`, as `DeleteMediaContextMenu` did; it leaves the menu's
  `IMembershipService` and `AppState` constructor parameters unused, so they go too (a public type's constructor:
  release notes, D18). Test: a run against a counting `OnContentChanged` subscriber sees one change.

### ZA-360 [Low/High] The focus falls to the page when a chooser in a side panel is answered
- Where: `Admin/ContentSection/ContentEditor.razor` (the chooser `ListContentTypes` is swapped for the editor in the same panel) · Category: E · Since: 2026-11-28 (found by Phase 10n's browser walk) · Roadmap: 12
- Issue / Fix: "Add a block before …" (or Create) opens the element-type chooser; choosing a type replaces the
  panel's content and the focused card goes with it, so the focus is on the page until the next Tab (the panel
  keeps Tab inside it, D154). Put the focus on the editor's first field (the name) once it is shown, or on the
  panel itself when its content changes and the focus was in it. 10m owned `ContentEditor.razor` in this round.

### ZA-361 [Low/Medium] An imported content type longer than its columns fails the save instead of being refused
- Where: `ZauberCMS.Core/Content/Services/ContentService.ImportExport.cs` (the import), `ContentTypeDbMapping.cs` (Name 1000, Description 1500, BlockLabel 1000) · Category: D · Since: 2026-11-28 (found by Phase 10n's audit; older for the name and description) · Roadmap: 12
- Issue / Fix: a package whose type name, description or block label is longer than its column saves on SQLite
  and fails on SQL Server and PostgreSQL with a database error. Check the lengths before the save and refuse the
  import with a message naming the field (the editor's text boxes already limit the block label).

### ZA-369 [Low/High] A section tree does not follow the page shown, and a content save adds a history entry
- Where: `Admin/ContentSection/Navigation/ContentSectionTree.razor`, `Admin/MediaSection/Navigation/MediaSectionTree.razor` (the tree's value), `Admin/ContentSection/ContentEditor.razor` (the `NavigateTo` after a save) · Category: G · Since: 2026-11-28 (older; found by Phase 10n's browser walk) · Roadmap: 12
- Issue / Fix: a page reached without the tree (Back, a link in the admin, the address bar) leaves the tree
  highlighting the item clicked last, and a click on that item does nothing (Radzen raises no change for the node
  already selected), so it cannot be opened again until another is clicked. Set the tree's value from the page
  shown (the address's id) on each navigation. Separately, "Save & Publish" of a page navigates to its own address,
  so each save adds a history entry and Back needs one press more: navigate only when the address changes (a new
  page), with `replace: true` otherwise.

## Improvement proposals

### ZP-022 [Medium/Small] Side panel titles name what they edit
- Section: Content (blocks), Structure, Users · Lens: G · Since: 2026-11-28 · Needs: nothing
- Today: every block panel is "Edit Content Block" (two stacked panels share the name), every editor's settings
  "Edit Settings". Proposal: "Edit block: {name}", "Settings: {property}", "Add tab", "Add block". Why: a screen
  reader hears the panel's name when it opens (D154); a sighted editor sees where they are in a stack.

### ZP-024 [Medium/Small] Browser titles name the item
- Section: every editor · Lens: G · Since: 2026-11-28 · Needs: nothing
- Today: "Create & Update Content" on every page, "Update Media" for any media item. Proposal: "{name} - Content"
  and so on. Why: tabs, history and screen readers' page announcements tell pages apart (WCAG 2.4.2 is met; this is
  the better title).

### ZP-026 [Low/Small] Hide or disable "Add Media" when the picker is full
- Section: Media and content pickers · Lens: G · Since: 2026-11-28 · Needs: nothing
- Today: with one image picked (maximum 1) "Add Media" still opens the picker, and choosing says "You can only pick
  1". Proposal: disable the button at the maximum (or let a single picker replace its value).

### ZP-071 [Low/Small] One failed-save notification on every form
- Section: every editor · Lens: G · Since: 2026-11-28 (Phase 10p audit) · Needs: nothing
- Today: after Phase 10p a refused save shows its messages under the fields and in the form's summary; the user page
  still also says "could not be saved" in a notification, the other forms only when a message has no field.
  Proposal: the same on every form, as Umbraco keeps one notification for a failed save beside the marked fields.

### ZP-072 [Medium/Small] Culture and domains: a refused domain under its row
- Section: Content (Culture and domains) · Lens: G · Since: 2026-11-28 (Phase 10p audit) · Needs: nothing
- Today: `Admin/ContentSection/Dialogs/CultureDomains.razor` joins every reason (a domain taken, not valid) into one
  error notification. Proposal: key the domain service's messages to the row (D230) and show them with
  `FieldMessage` (D232).

### ZP-070 [Medium/Medium] A pattern check per property, with its own messages
- Section: Structure (content types, roles), Content, Users · Lens: H · Since: 2026-11-28 (Phase 10p) · Roadmap: 12 · Needs: nothing (decided Umbraco's way, D234)
- Today: a property is required or not; a value's form (a postcode, a SKU) can only be checked by a site's own
  `IValidate<Content>`. Proposal: on a property, an optional pattern (a .NET regular expression, matched with a
  timeout) and a message for it, and a message for "required", as Umbraco's property "Validation" (mandatory and
  regex, each with a custom message); the page and user validators check it and key the message to
  `ValidationFields.PropertyValue(id)`, so it shows under the property (D230, D231). Stored in the property's JSON
  (`PropertyType`), no migration. Why: Umbraco parity; the field-message path is already there.

### ZP-080 [Medium/Medium] Crops on the Media Picker, and a focal point on the media item
- Section: Media and property editors · Lens: H · Since: 2026-11-28 (Phase 10q) · Needs: nothing (Umbraco parity)
- Today: crops and a focal point are the Image Cropper's (D240); a Media Picker's image is cut from its centre
  (`media.GetCropUrl(width, height)`).
- Proposal: Umbraco's Media Picker 3 crops (crops in the picker's settings, a focal point and areas per picked item,
  stored with the pick) and a focal point on the media item itself (Umbraco's media `umbracoFile` cropper, used when a
  pick has none). The picker's value changes from an id list (D30) to objects, so its readers (`ToPickerIds`,
  `GetMediaItems`, the usage search) must take both shapes; the cropper's area and focal-point UI can be reused.
- Why: Umbraco editors crop the image where they pick it; today a site needs a second property for that.

### ZP-081 [Medium/Small] Signed image addresses
- Section: Media (resizer and crop step) · Lens: D, H · Since: 2026-11-28 (Phase 10q audit) · Needs: nothing
- Today: any visitor can ask for any size (`?width=`) and, since D242, any crop (`rxy`, `cc`) of a public image; the
  bounds, the four-place fractions and the cache's `MaxCacheBytes` limit the cost, and the crop step makes as many at
  once as the server has processors (ZA-394).
- Proposal: an optional secret (`Zauber:ImageResize:HmacSecret`): `ImageResizeUrlGenerator` adds a token over the
  path and query, and the crop step and the resizer refuse an address without a valid one. Off by default, so
  existing addresses keep working.
- Why: Umbraco signs its ImageSharp addresses with `HMACSecretKey` for the same reason (its documentation: "Imaging
  settings", `HMACSecretKey`).

ZP-025 (block labels per block type) was adopted at the owner's word (asked directly, build it Umbraco-style,
2026-11-28) and built in Phase 10n (D212–D215).
ZP-023 (validation next to the field, with the focus on the first error) was adopted at the owner's word ("build
ZP-023 Umbraco-style", 2026-11-28) and built in Phase 10p (D230–D234).
ZP-020 (an image cropper: crops and a focal point as data) was adopted (the owner chose on 2026-11-28 to build it
Umbraco-style) and built in Phase 10q (D240–D244).
ZP-021 (an Actions menu on the content and media pages with the tree's context menus) was adopted at the owner's word
("build it Umbraco-style", 2026-11-28) and built in Phase 10o (D220–D224).
ZP-010 (each back-office user chooses the admin's language) was adopted at the owner's word ("Build it, Umbraco-style",
2026-11-28) and built in Phase 10k (D180–D185).
ZP-032 (a warning when a translation has a plural form its language does not have) and ZP-033 (the role-delete
refusal names only the counts that are not 0) were adopted and built in Phase 10l (D190, D191).
ZP-030 (plural forms for translators) and ZP-031 (a typed `RedirectToCurrentPageWithStatus`) were adopted and built in
Phase 10j (D170–D173).
ZP-002 (a test that runs CI's commit-back step against a local origin) and ZP-003 (a site can replace the `login`
and `register` rate-limit policies) were adopted and built in Phase 11i (D103, D104).
ZP-001 (every back-office user edits their own profile and password) was built in Phase 10g-2 (D72).

Lenses G (editor UX) and H (Umbraco alignment) have not had their first `full` run; the next one fills this section.

## Fixed this run / Resolved since last run

Roadmap Phase 10n and its `/audit changed` (2026-11-28, 16d98f3+wt on branch `phase-10n`, in parallel with 10m, 10o,
10p, 10q; merged after 10o, 10q and 10p); details in [history.md](history.md) and the Roadmap's "Phase 10n":
- ZA-318 fixed (D210, D211, D216): the Block List by keyboard, focus after removals and context-menu actions, rows and
  blocks named, kinds in words; ZP-025 built (D212–D215): block labels per element type.
- High: ZA-362 a tree's reload reopened the last item clicked over another open page (the phase's own).
- Medium: ZA-363 a save just after a move kept the old order; ZA-364 every change re-wrote every label.
- Low: ZA-365…ZA-368 the phase's edges. Recorded: ZA-360, ZA-361, ZA-369 (Low, Phase 12).

Roadmap Phase 10p and its `/audit changed` (2026-11-28, 16d98f3+wt on branch `phase-10p`, in parallel with 10m, 10n,
10o, 10q; merged after 10o and 10q); details in [history.md](history.md) and the Roadmap's "Phase 10p":
- ZP-023 built (D230–D234): validation messages under their fields, a summary, the focus on the first field.
- Medium: ZA-382 a page refused for its URL threw on the next save (found in the browser); ZA-384 the same on the
  create and dictionary paths; ZA-385 a composition's required property was never checked.
- Low: ZA-380 a refused dictionary item closed its panel; ZA-381 a refused user save gave no reason; ZA-386 the
  phase's edges. Recorded: ZA-383, ZA-387 (Low, Phase 12). Proposed: ZP-070…ZP-072.

Roadmap Phase 10q (its `/audit changed`, 2026-11-28, 16d98f3+wt on branch `phase-10q`, in parallel with 10m–10p);
details in [history.md](history.md) and the Roadmap's "Phase 10q":
- ZP-020 built (D240–D244): an Image Cropper editor, crops served by ZauberCMS, crop helpers, `IImageUrlGenerator`.
- High: ZA-391 restricted or recycled media served through a `..%5C` address on Windows (older than 10q).
- Medium: ZA-394 crop decodes unbounded and kept after everyone left; ZA-395 Escape on a crop's area closed a block's
  side panel. Low: ZA-392 WebP uploads were not images; ZA-393 resized copies of a `//` address escaped the purge;
  ZA-396 the editor's edges; ZA-397 docs and tests. Recorded: ZA-390 (Medium, Phase 12, ImageResize and EXIF).

Roadmap Phase 10o and its `/audit changed` (2026-11-28, 16d98f3+wt on branch `phase-10o`, in parallel with 10m, 10n,
10p, 10q); details in [history.md](history.md) and the Roadmap's "Phase 10o":
- ZP-021 built (D220–D224): an "Actions" menu on the content and media pages with the tree's context menus.
- Medium: ZA-370 the media page's save undid a Move or Sort made after it was opened (found while building);
  ZA-373 the bin's permanent Delete reloaded the admin; ZA-374 a plugin tree context menu that cannot be built broke
  every content and media page; ZA-375 another user's delete took the page away with no word.
- Low: ZA-376 a page open from the bin left when a page above it was binned later; ZA-377 the list view did not
  follow its own Actions; ZA-379 the phase's edges. Dropped: ZA-371. Recorded: ZA-372 (Medium), ZA-378 (Low).

This run (Roadmap Phase 10k and its `/audit changed`, 2026-11-28, 65af181+wt on branch `phase-10k`, merged after Phase 10i); details in
[history.md](history.md) and the Roadmap's "Phase 10k":
- ZP-010 built (D180–D185): each back-office user's admin language.
- Medium: ZA-330 saving a user's page replaced their security stamp every time, signing them (or you, on your own
  page) out at the next stamp check (found while building); ZA-331 the page's save wrote back a stale pending email
  change, which with the stamp kept would have revived a replaced change-email link.
- Low: ZA-332 a user save a hook refused reported success and left the cache stale; ZA-334 the language picker's
  edges (a failing service, Save with nothing changed, a comment); ZA-335 docs and two tests.

Earlier this day (Phase 10i changed run, 2026-11-28, on its own branch `phase-10i`, merged after Phase 10l); details and how each was verified in
[history.md](history.md):
- Low: ZA-128 the accessibility roll-up (icon buttons, clickable divs, labels, side-panel focus, trees; D150–D155);
  ZA-194 the not-found view in its own layout when registration is off; ZA-261 the redirect panel's Domain list and
  the page checker's address box named; ZA-262 a list view's "Move to recycle bin" asks first; ZA-263 the Open
  Graph picker takes images only; ZA-264 the unreachable image editor removed (D156); ZA-270 the trees' "Show
  more" row localised (in plural forms at the merge, D170); ZA-310 the unused `ExtendedDataEditor` removed and ZA-312 the SEO change frequency and
  priority saved (both found while building).
- Found by the phase's `/audit changed` and fixed: High: ZA-313 Create Language always failed ("Language not
  found": the panel sent a new language's made-up id); Medium: ZA-314 Escape in Radzen's HTML editor or editable
  text closed the side panel, ZA-315 property names and aliases unreadable in the dark theme.
- Recorded: ZA-311 (Low, widened), ZA-316…ZA-318 (Medium), ZA-319 (Low), all Phase 12. Proposals ZP-020 (an image
  cropper), ZP-021…ZP-026.

Earlier this day (Roadmap Phase 10l, 2026-11-28, on branch `phase-10l`, not an audit run); details and how each was
verified in [history.md](history.md) and the Roadmap's "Phase 10l":
- Low: ZA-340 a culture's text table could be read twice by two first lookups at once, so its warnings (D162's, a
  key in two files) could be logged twice: a `Lazy` per table (found while building).
- Proposals ZP-032 (D190) and ZP-033 (D191) adopted and built.

Earlier this day (Roadmap Phase 10j, 2026-11-28, `/audit changed` over 65af181..wt, on branch `phase-10j`); details and how
each was verified in [history.md](history.md) and the Roadmap's "Phase 10j":
- Low: ZA-320 `_zero` doubled as "a count of 0" (a Latvian "No items" for 10–20): CLDR's zero only; ZA-322 the guard
  missed a text chosen by `count == 1` (the content type editor's "to a tab"/"to tabs"); ZA-323 the guard let a
  sentence's forms be split between Core and Components; ZA-324 wrong numbers in the plural docs; ZA-325 Core's
  package declared MIT only while shipping Unicode-3.0 data; ZA-326 `_one` comments misled translators of languages
  whose one is more than 1; ZA-327 two count sentences missed (`seo_checksTimedOut`, "{1} failed"); ZA-328 "0 Media
  Saved" and "Partially completed" when nothing was done; ZA-329 docs and strings (two English `_one` forms never
  shown, the pre-forms translation claim, a stale doc comment).
- Dropped: ZA-321 (pt-AO taking `pt`'s rule is CLDR's: plurals inherit by truncation).
- Proposals ZP-030, ZP-031 adopted and built (D170–D173); ZP-032, ZP-033 recorded.

Earlier this day (the Phase 10h audit, 2026-11-28, f7c38f2..b50f841, merged after Phase 11j); details and how each was verified in
[history.md](history.md) and the Roadmap's "Phase 10h audit":
- Medium: ZA-300 a `ZauberText` file named for a culture .NET does not know replaced the English in every language
  (D162); ZA-301 a site's own localiser whose `GetAllStrings` throws or repeats a name stopped every Radzen component.
- Low: ZA-302 the localiser's missing-key check took every lock, and `ExtensionManager.Text` threw without the
  localiser in DI; ZA-303 the guard did not count arguments against placeholders (nor scan `ZauberCMS`); ZA-304 the
  reset password's message was an unencoded translation shown as markup, and emails lost their link on a bad
  translation and wrote letters as entities; ZA-305 English that read wrong ("all 1 items", "Seo", "Url", the C#
  type in the concurrency message; D160); ZA-306 a damaged reset link showed the error page; ZA-307 a language added
  after the start was no request culture until a restart (D161); ZA-308 `SectionLayout`'s culture no-op; ZA-309
  docs and release notes (D132, `MessagesAsString`, the status cookie, four editors' setters, subclassing an editor).
- Proposals ZP-030, ZP-031 recorded.

Earlier this day (Phase 11j changed run, 2026-11-28, merged after Phase 10h); details and how each was verified in
[history.md](history.md):
- Medium: ZA-291 the docs said `Zauber:ForwardedHeaders` applies `X-Forwarded-Prefix` (found by the audit).
- Low: ZA-251 front-end links, rich-text page links and SEO redirect targets under a path base (D140–D142); ZA-252
  the sign-in with same-named cookies at `/` (D143); ZA-290 the status message cookie at `/` (found while building);
  ZA-292 the sanitiser's result sanitised again; ZA-293 the middleware's place untested; ZA-294 a site's own cookies
  feature replaced; ZA-295 the first-wins rule's limits; ZA-296 the new sitemap's default Domain; ZA-297 the source
  scan's gaps; ZA-298 the obsolete `Url()` message (found by the audit).

Earlier this day (Phase 11i changed run, 2026-11-28, merged after Phase 10h):
- Low: ZA-217 a site without `wwwroot` (D100); ZA-219 the path base in the admin's navigation, links and redirects,
  and in email links (D101); ZA-235 `Zauber:ImageResize` checked with the Zauber settings (D102); ZA-250 the
  commit-back's last refusal message (found while building); ZA-253 crafted return addresses on the external
  sign-in and registration pages, and `/\t/host` (found by the audit).
- Proposals ZP-002 (D103) and ZP-003 (D104) adopted and built.

Earlier this day (Phase 10h-4, 2026-11-28, merged after 10h-2 and 10h-3; ZA-129 confirmed fixed at the merge,
Phase 10h done); details in [history.md](history.md):
- High: ZA-284 the reset-password page threw for every link with a code (Forgot your password, the set-password
  email).
- Low: ZA-129 the admin, the account pages and Core's messages are localised (D37, D90–D97, D130–D132; 10h-1 to
  10h-4); ZA-280 a translated status message showed as a success; ZA-281 the content type page's Delete deleted
  before asking; ZA-282 the language dialogs' tooltip, title and unshown refusal; ZA-283 several refusals showed
  as an empty message; ZA-271 (found by 10h-3) Identity's own messages English in the installer and on the account
  pages (D131).

Earlier this day (Phase 11h changed run, 2026-11-28, merged after Phase 10g-2):
- Low: ZA-191 `IgnoreInternalRedirect` honoured (D80); ZA-192 settings set in code reach the bootstrap's options
  (D81); ZA-195 CI's commit-back with two pushes in flight (D82); ZA-196 blank providers name the setting (D83);
  ZA-230 detailed errors for static rendering; ZA-231 a later configuration source reported as code; ZA-232 an
  options comment; ZA-233 the commit-back after a rollback; ZA-234 the commit-back's messages.
- Proposals ZP-002 and ZP-003 recorded (owner decision).

Earlier this day (Phase 10g-2 changed run, 2026-11-28):
- Medium: ZA-218 the sign-in renewal after a change of the security stamp failed for a cookie over five minutes old,
  and the confirmation page renewed with the old stamp.
- Low: ZA-197 the vendored modal's subscriptions (moved from 10i); ZA-214 API keys stored and shown by value (D73);
  ZA-215 access checks outside the error boundaries, with the circuit's stamp check signing a tab out on a database
  error; ZA-216 `Zauber:ApiKeys` read by nothing (found while building).
- Proposal ZP-001 built (D72).

Earlier this day (Phase 10g changed run, 2026-11-28):
- High: ZA-202 deleting a role opened what it restricted; ZA-203 a user manager could take over a user with more
  sections; ZA-204 Editor Notes markup unsanitised.
- Medium: ZA-205 the D68 checks read stale sign-in roles; ZA-206 the starting role could open sections (D71); ZA-207
  role save left the restricted-media lookup cached; ZA-208 the role editor kept the previous role's tabs.
- Low: ZA-188 (the phase's own); ZA-199 the admin under a path base; ZA-200 the role editor could not delete; ZA-201
  login ignored its return address; ZA-209 `[Authorize]` on admin extensions; ZA-210 refused signed-in visitors sent
  to login; ZA-211 the return-address check; ZA-212 the change-password dialog; ZA-213 a routable dialog.

Earlier runs, kept until the next full run:

Since this run: Roadmap Phase 10f-1 (2026-11-27) fixed ZA-155, ZA-163 and ZA-193 (Low); details in
[history.md](history.md).

This run (Phase 11 changed run, 2026-11-27); details and how each was verified in [history.md](history.md):
- Medium: ZA-169 nested-domain redirects; ZA-170 domains with a scheme, port or trailing dot; ZA-171 canonical on
  content-finder pages; ZA-176 start-up failures lost from the log, unloadable plugin types unnamed; ZA-177
  `release.ps1` TAB; ZA-178 CI rerun of an older commit; ZA-185 antiforgery attributes without view services
  (documented by the run; the view features registered again in the follow-ups, D60).
- Low: ZA-172 finder disposal; ZA-173 finder re-entrancy; ZA-174 finder language; ZA-175 domain list cache hit;
  ZA-179 invariant-globalization message; ZA-180 NU1900; ZA-181 smoke test output; ZA-182 `IValidator<T>` in the
  discovery list; ZA-183 cache buses public; ZA-184 import comment; ZA-186 docs drift; ZA-198 background jobs per
  server (follow-ups, `Zauber:Jobs`, D61).

## Deterministic checks

| Check | Result |
| --- | --- |
| Build (`dotnet build ZauberCMS.sln -c Release`) | Phase 11 run: PASS, 0 warnings (warnings are errors). First run: 70 warnings, all `NU1902`/`NU1903` |
| Vulnerable packages | Phase 11h run: 0. Phase 10g run: 0, direct and transitive. Phase 11 run: 0. First run: 4 → ZA-102 |
| Outdated packages | Phase 11 run: HtmlSanitizer 11.0.26 → 11.0.74 and Radzen.Blazor 13.3.0 → 13.4.0 (no advisory); 15 majors, the .NET 11 set (D4). First run: see ZA-130 |
| Version alignment | OK — one `<Version>` 4.1.3 for the four packages, the template and its site match |
| Migration parity | OK — 5 migrations per provider, same names; Phase 11 changed only `public` → `internal` on them (no Up/Down change) |
| Config parity | Since Phase 11c the three `appsettings.json` files have the same `Zauber` keys and `Serilog` section (ZA-118, ZA-168; `AppSettingsParityTests`) |
| Docs drift | Paths all resolve; ~55 claims spot-checked, 5 wrong, corrected this run |
| Repo hygiene | Only `ZauberCMS.Web/app.db` tracked (exempt); `.gitattributes`, `.editorconfig`, `Directory.Build.props`, `Directory.Packages.props` and an SDK pin since Phase 11b (ZA-131 fixed) |
| Tests | Phase 10h audit, merged after Phase 11j: 1621 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis (1599 on its own branch, 1581 before it). Phase 11h run, after its fixes and the merge onto Phase 10g-2: 1489 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis (1400 on its own branch). Phase 10g-2 run, after its fixes: 1455 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis. Phase 10g run, after its fixes: 1366 (all pass, none skipped), SQL Server (LocalDB), PostgreSQL and Redis. Phase 11 run: 1165 |
| Pattern counts | First counts in the Summary (Phase 11 run) |
| Hot-path budget | First run, by reading: about 10 round-trips cold; 0 within 5 s of the same URL; 4–5 after 5 s idle; 2 per 404; +3 per block list, +1 per single media picker. Phase 10 changed front-end caching since: re-measure |
| Package contents | Phase 10h audit: Core's package carries its 11 `ZauberText` resources and Components' its 16 (and the obsolete `SharedResource`), no satellite folders. Phase 11 run: all five packed; no stray files; Components carries the modal's script and CSS, Core no Radzen dependency or scoped CSS; dependencies at 4.1.3 |
| Template code | Phase 11 run: a site from the template, on project references, builds in Release with 0 warnings |
| Template smoke test | `tests/template-smoke.ps1` since Phase 11c, in CI's build job; passes |

## Coverage

- Phase 10p changed run (2026-11-28, 16d98f3+wt): agent K (build, the full suite on the four providers, pattern counts
  on the 1449 added lines: five hits, none a defect; the phase's docs checked against the code); the whole diff by a
  fresh reviewer; Core (the validation result, the validators, the content, content type, language, media and
  membership saves) and Components (the validation components, the property host, the editors, every converted form)
  end to end by two unit reviewers. The browser walk was the phase's own (two rounds, every converted form, the
  keyboard, both themes, axe-core 4.10.2). Not covered: a screen reader itself; TinyMCE and the rich-text editor
  inside a marked property (external packages).
- Phase 10k changed run (2026-11-28, 65af181+wt): the whole diff by a fresh reviewer (with the pattern counts on the
  added lines: one hit, a guarded `.Result`); Core (the language service and catalog, the culture middleware and
  circuit handler, the membership saves) and Components (the picker, "Your account", the user page) end to end by two
  unit reviewers; the screens in a browser by the orchestrator (a scratch database and a temporary French file).
  Not done: two servers with Redis in a browser, a single-file publish (ZA-333), keyboard use of the list (10i), R1
  (the front-end path did not change).
- Phase 10j (2026-11-28, 65af181..wt): K by the orchestrator (build, the full suite on four databases, pattern
  counts on the added lines, vulnerable packages, the packed Core nuspec); the plural mechanism (the CLDR evaluator
  with a probe over every sample, the lookup, the guard) and the converted sentences with the typed redirect (a
  sweep of every placeholder text for missed counts) end to end by two unit reviewers; the whole diff by a fresh
  diff reviewer (who built a copy of the tree). Not done: a product agent or a browser walk (no layout changed), the
  runtime probe R1 (the front-end path did not change), a translated site in a browser.
- Phase 10h audit (2026-11-28, f7c38f2..b50f841, the whole of Phase 10h and 11i's merge): K (build, the full suite on
  four databases, pattern counts on the added lines, the packages' resources, a throw-away site project for the
  resource names); the mechanism, Core's messages, the Content/Media/editor/SEO screens and the
  Structure/Settings/Users/layout/account screens end to end by four unit reviewers (with a script over every literal
  key read); the five commits by a fresh diff reviewer; ZA-307 and ZA-308 by a verifier (.NET 10 renderer probe,
  ASP.NET Core and Umbraco source). The orchestrator ran the full suite and the template smoke test after the fixes
  and saw each fix's test fail with the fix taken out. Not done: a product agent or browser walk (no screen's layout
  changed), R1 (the front-end path did not change), single-file or trimmed publish, a translated site in a browser,
  the root "Sort Content" that opened nothing in 10h-2's walk (needs a browser).
- Phase 11j changed run (2026-11-28, 5da6e2a..working tree): the whole diff by a reviewer given the code, U1/U7 (the
  pipeline, the cookie middleware, the status cookie; the real `AddZauberCms<T>` pipeline reproduced under a path base)
  and U2/U3/U9/U16 (the sanitiser, `ToSiteUrl`, the redirects, the template and the sample site, the tests) end to end
  by two unit reviewers, each reproducing in a worktree of its own; the orchestrator ran the build, the full suite on
  all four databases and the template smoke test, and walked the installer, the sign-in, the front end and a block
  preview under `UsePathBase("/site")` in Chromium. Not done: a product agent (no admin screen changed), R1 (no query
  or cache change; the cookie parse was measured by the unit reviewer), Firefox and Safari, IIS, an OAuth sign-in.
- Phase 11i changed run (2026-11-28, f7c38f2..working tree): the whole diff by a reviewer given the code, and U1
  (bootstrap, settings, the rate limits) with U7 (the account pages, the sign-in endpoints, the return addresses)
  end to end by a unit reviewer, each reproducing in a worktree of its own; the orchestrator ran the build, the full
  suite on all four databases, the template smoke test, the commit-back script (Git Bash; the subagent that wrote it
  also in the .NET SDK container), actionlint and shellcheck, and walked the admin under `UsePathBase("/site")` in a
  browser. Not done: a product agent (the browser walk covered the changed navigation), R1 (the front-end path did
  not change), the role editor's refresh and the media dialogs in a browser.
- Phase 11h changed run (2026-11-28, 7442f14..working tree, made alongside Phase 10g-2 and merged after it): the
  whole diff by a reviewer given the code (with the CI commit-back run against a local origin on Ubuntu 24.04), and
  bootstrap and settings end to end by a unit reviewer (ImageResize 3.5.0 probed: every part reads `IOptions`). At the
  merge, 10g-2's new email send was moved to `GetRequiredEmailProvider()` (the ZA-196 source scan) and the full suite
  run again. Not done: a product agent (no screen changed beyond the upload dialog's message), R1 (the default lookup
  path is unchanged), CI itself, a real Redis server with its address set in code; neither part's reviewers saw the
  other's code.

- Phase 10g-2 changed run (2026-11-28, 7442f14..working tree): the whole diff by a reviewer given the code and the
  requirement; Core (the account changes, confirmation, API keys, settings) and the UI (the panel, header, router,
  modal, editors, Global Settings, the user page) end to end by two unit reviewers. The orchestrator walked the screens
  in a browser on a scratch site while building, with a failing access service switched on and off (see the Roadmap's
  Phase 10g-2). Not done: a separate product agent and R1 (no front-end or caching change), a site under a real path
  base, Long Polling or Azure SignalR.

- Phase 10g changed run (2026-11-28, a749761..working tree): the whole diff by a reviewer given the code and the
  requirement; Core (the access service, policies, middlewares, seeder, membership changes) and the UI (router, entry
  page, account pages, layout, Users and Settings screens) end to end by two unit reviewers. The orchestrator walked
  the screens in a browser on a scratch site while building (see the Roadmap's Phase 10g). Not done: a separate
  product agent and R1 (no front-end or caching change beyond the role-cache), pattern counts over the whole tree
  (added lines only), a site under a real path base, two servers.

- Phase 11 changed run (2026-11-27, 2f4dc41..773505c): the front-end path (content finders, not-found status,
  redirects and domains), bootstrap and start-up (validation, list binding, discovery, DI removals), the public
  surface (every type made internal, moved or removed, against its release notes), and the whole diff twice by
  reviewers given only the code (CI, `release.ps1`, `migrations.ps1`, the smoke test, packaging). Not done: product
  agents and the runtime probe R1 (no admin screen changed beyond a help text; the hot-path budget is not
  re-measured), API-break package validation, a real 4.x plugin on v5.

- Reviewed: all six categories (A async/lifetimes, B data/performance, C correctness, D security, E Blazor/render
  modes, F architecture/packaging) across Core, Components, Routing, ZauberCMS, the template and CI.
- Front-end hot path measured by reading: about 10 DB round-trips cold; 0 within 5 s of the same URL; 4-5 after 5 s
  idle; 2 per 404; plus 3 per block list and 1 per single media picker on every request.
- Not covered by the first run (the next `full` run must cover what later phases have not: SKILL.md §0 step 6): any
  runtime verification (browser, PostgreSQL, Redis, proxy); `app.db` contents; internals of the
  ImageResize, ZauberCMS.RTE, TinyMCE and Monaco packages; `wwwroot` JavaScript beyond a sink grep; full bodies of
  `SeoService`, `TagService`, `LanguageService`; per-editor settings round-trip (only Numeric and ContentPicker read);
  `ContentTypeEditor`, compositions, and the Sort/Move dialogs; double-submit and re-entrancy in admin dialogs;
  focus and keyboard behaviour in side panels; Radzen 10 obsolete API usage (hidden by `NoWarn`).
- Runtime checks done in a browser so far (scratch SQLite database): the Phase 1 package/editor smoke test and the
  Phase 3 admin actions and the Phase 4 checks listed in [history.md](history.md). Phase 6: the app on PostgreSQL +
  Redis containers (see Phase 6 in history.md); the test suite runs on PostgreSQL and Redis, and on SQL Server when
  `ZAUBER_TEST_SQLSERVER` is set (run locally: 78 cases pass; the app also run on SQL Server). Still nothing
  behind a proxy.
- Tests added in Roadmap Phase 4: restricted media middleware; lockout; refresh ticket; external sign-up claims;
  grid filter/sort guard; SEO outbound client; site URL links; admin access middleware and IP allow-list;
  forwarded-headers options; redirect targets; sanitiser; upload content check; SVG sanitiser.
- Tests added in Roadmap Phase 3: email confirmation and change of email; delete by the obsolete `UserId`;
  data-grid soft delete; outdated-copy save refused; language-only save.
- Tests now exist for (Roadmap Phase 2, 2026-11-25): soft-delete Get/Query defaults, recycle, restore and permanent
  delete at service level; user delete; container validation ×3 providers; no pending model changes ×3; empty SQLite
  database migrates; `BlockListState`; property-editor type names; appsettings key parity. Still untested from the
  list below: the recycle-bin context menus themselves (ZA-001 is in Components), external sign-in (ZA-002), draft
  save and blocks (ZA-038), ZA-037, PostgreSQL migration on a real server (ZA-050), template smoke test.
- Original list of highest-value first tests: recycle-bin restore/final delete (ZA-001); soft-delete query defaults
  (ZA-016); external sign-in with and without a verified-email claim (ZA-002); user delete persists (ZA-045, ZA-088);
  DI container validation for all three providers (ZA-011); `BlockListState` units (ZA-034…ZA-037); draft save leaves
  blocks unpublished (ZA-038); no pending model changes ×3 and an empty database migrates (ZA-050); discovery
  snapshot by type name; template smoke test with appsettings key parity.
