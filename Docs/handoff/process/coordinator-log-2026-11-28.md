# COORDINATOR checkpoint (main session) — subagents: do NOT write this file

## Goal and user instructions (verbatim where short)
- "Complete all outstanding pahse 10 and 11 items, use sub agents to manage your context, and if decisions are needed,
  base it on Umbraco as we are trying to bring this inline with Umbraco. We want to be the Blazor alternative to
  Umbraco."
- "do whatever you can to run things in parallel where it doesn't cause problems" → later "always run things
  paralell where you can to speed things up" (saved to memory zauber-working-style.md).
- "Ask me this" → owner decisions go through AskUserQuestion (saved to memory).
- "ignore that message" (a /usage request) — ignored.
- "Just use Umbraco as the basis of your decisions" (2026-11-28, re proposals) → decide + build, don't ask; ask only
  to reverse an owner decision (AskUserQuestion). Saved to memory.
- Owner answers 2026-11-28: ZP-010 per-user admin language → "Build it, Umbraco-style" (built, 10k).
  Features ZP-020 image cropper, ZP-021 Actions menu, ZP-023 inline validation, ZP-025 block labels → build all four.

## Rules
One commit per part on rework-2026, push after each; never app.db (modified locally, user state) or .playwright-mcp/;
never main-static/master. Worktree agents commit only; I merge (ff if parent == HEAD, else a merge subagent
cherry-picks, resolves docs keeping both sides, builds, runs full tests on SQLite/LocalDB/PG/Redis, smoke, pushes),
then `git worktree remove` + `git branch -D`. Agent isolation:"worktree" fails (c:/C: case) → manual worktrees.
Doc ordering: Roadmap Status lines oldest-first; report "After …" header lines + history sections newest-first;
decision rows numeric.

## Done this session (all pushed to origin/rework-2026; HEAD 16d98f3; 1781 tests)
7442f14 10g · 41b9074 10g-2 · f7c38f2 11h · ec60912/3f82e08/e4848ba/ad730ed 10h-1..4 · b50f841 11i · 2d119c1 11j ·
65af181 10h audit · b6a4dab 10j · 030bd43 10l · 6dad736 10i · 16d98f3 10k. Phase 10 + 11 original scope COMPLETE.
Phase 12 holds only .NET 11 now, plus the items below until this round lands.

## RUNNING NOW — round of 5 parallel parts (all from 16d98f3; common brief:
scratchpad\BRIEF-round-10m-10q-common.md)
| Part | Worktree / branch | Items | IDs |
| 10m admin UX | C:\Projects\ZauberCMS-10m / phase-10m | ZA-316, ZA-317, ZA-319, ZA-311, ZA-333, ZP-022, ZP-024, ZP-026 | D200–209, ZA-350–359, ZP-040–049, port 5420 |
| 10n Block List | …-10n / phase-10n | ZA-318, ZP-025 | D210–219, ZA-360–369, ZP-050–059, 5430 |
| 10o Actions menu | …-10o / phase-10o | ZP-021 | D220–229, ZA-370–379, ZP-060–069, 5440 |
| 10p inline validation | …-10p / phase-10p | ZP-023 | D230–239, ZA-380–389, ZP-070–079, 5450 |
| 10q image cropper | …-10q / phase-10q | ZP-020 | D240–249, ZA-390–399, ZP-080–089, 5460 |
Expected overlaps at merge: ContentEditor.razor/UpdateMedia.razor (10m lock+title, 10o menu, 10p field msgs),
OpenSidePanel titles (10m) vs others' nearby lines, BlockList (10n) vs 10p, MediaPickerProperty (10m) vs 10q, resx
appends everywhere, Roadmap/report/history.

- 04bc830 Phase 10o ff-MERGED, pushed (1810 tests; D220–D224; EntityActionsMenu; TreeContextMenuSource). Its
  ZA-372 (Medium, tree action reloads editor dropping edits) + ZA-378 (double change event on delete) FORWARDED to
  10m via SendMessage. 10o worktree removed.

- 10q DONE fbd6f00 (@16d98f3; D240–D244; image cropper; ZA-391 High path leak fixed, ZA-392–397 fixed). Recorded
  ZA-390 (ImageResize drops EXIF orientation), ZP-080 (crops on Media Picker), ZP-081 (?). Merge subagent
  cherry-picking onto 04bc830 now. Next free after round: ZA-400, ZP-090.
- 176f0f7 Phase 10q MERGED, pushed (1901 tests). 10q worktree removed.
- 10r RUNNING: C:\Projects\ZauberCMS-10r (phase-10r @176f0f7; D250–259, ZA-400–409, ZP-090–099, port 5470):
  ZA-390 EXIF orientation, ZP-080 Media Picker crops + media focal point, ZP-081 HMAC-signed image URLs.
  Still running too: 10m (+ZA-372, ZA-378), 10n, 10p (all @16d98f3).
- 10p DONE 152700c (@16d98f3; D230–D234; field messages; ZA-380–382, 384–386 fixed). Recorded ZA-383, ZA-387,
  ZP-070–072 → next round (decide Umbraco way, build). Merge subagent cherry-picking onto 176f0f7 now.
- 10n DONE 4b54be5 (@16d98f3; D210–D216; ContentType.BlockLabel + 3 migrations; ZA-318, ZP-025, ZA-362 High,
  363/364 Medium, 365–368 fixed). Recorded ZA-360, 361, 369 Low → next round. Queued to the 10p merge agent (same
  agent merges 10n after 10p). Told 10r: avoid a migration (else regenerate at merge).
- 10m DONE 046cec80 (@16d98f3; D200–D209; ZA-316/317/372/378/319/311/333, ZP-022/024/026). Recorded ZA-350, ZA-351,
  ZP-040, ZP-041. Queued to the same merge agent (order 10p → 10n → 10m).
- MERGED + pushed: c3184aae 10p, 11fd41e5 10n (migrations applied cleanly), ecc42d80 10m — 2039 tests. Worktrees removed.
- LAST ROUND RUNNING (all @ecc42d80 except 10r @176f0f7; policy: fix small out-of-scope Lows too, record only large):
  10s C:\Projects\ZauberCMS-10s (ZP-040, ZA-351, ZA-360, ZA-369; D260–269, ZA-410–419, ZP-100–109, 5490)
  10t …-10t (ZP-070 pattern per property, ZP-071, ZP-072, ZA-383; D270–279, ZA-420–429, ZP-110–119, 5500)
  10u …-10u (ZA-387 async, ZA-361 import lengths, ZP-041 dict keys case, ZA-350 Radzen; D280–289, ZA-430–439, ZP-120–129, 5510)
  10r …-10r (ZA-390, ZP-080, ZP-081; D250–259, ZA-400–409, ZP-090–099, 5470)
  Merge each: 10r cherry-pick (base 176f0f7); others cherry-pick onto whatever HEAD is. Then final summary + /compact.
- 10r DONE e140076e (@176f0f7; D250–D256; ZA-390, ZP-080, ZP-081; ZA-400–404, 406–409 fixed; 1956 tests; no
  migration). Recorded ZA-405 (pre-existing images keep unturned stored width/height) → NOT Phase 12 (no backlog):
  do it in a final mini part after this round. Merge agent a170d68cc94471bf4 (brief scratchpad\BRIEF-merge-last-round.md)
  cherry-picking onto ecc42d80; send it 10s/10t/10u next via SendMessage.
- 2f7cca40 Phase 10r MERGED, pushed (2094 tests, 4 DBs, smoke ok; 8 open findings all Low). Worktree + branch removed.
  All other open items are inside 10s/10t/10u; ZA-405 only leftover →
- 10v RUNNING: C:\Projects\ZauberCMS-10v (phase-10v @2f7cca40; ZA-405 one-off size re-probe, background, GlobalData
  flag; D290–299, ZA-440–449, ZP-130–139, port 5520). Merge via the same merge agent after the others.
- 10t DONE 0aac5907 (@ecc42d80; D270–D275; ZP-070/071/072, ZA-383; ZA-420–428 fixed; 2105 tests). Sent to merge
  agent. Recorded ZA-429 (Up/Down on a tab shared with a composition; sort-order interleave rule) → NOT Phase 12:
  mini part 10w after 10t merges (from new HEAD; ContentTypeEditor), decide Umbraco's way. IDs D300–309, ZA-450–459,
  ZP-140–149, port 5530.
- 20d926e2 Phase 10t MERGED, pushed (2160 tests, smoke ok). Worktree + branch removed. Merge agent set report "Next
  free" to ZA-430/ZP-120 — WRONG once all land: final must be above held ranges (10s ZA-410–419/ZP-100–109, 10u
  ZA-430–439/ZP-120–129, 10v ZA-440–449/ZP-130–139, 10w ZA-450–459/ZP-140–149; D up to D309) → fix at the end.
- 10w RUNNING: C:\Projects\ZauberCMS-10w (phase-10w @20d926e2; ZA-429).
- 10v DONE 86b3dfdf (@2f7cca40; D290–D291; MediaSizeCheck in DailyJob; ZA-440/441 fixed; 2128 tests; smoke ok).
  Sent to merge agent (told it: next free = held ranges, final ZA-460/ZP-150/D310).
- 10u DONE a9c672f2 (@ecc42d80; D280–D289; ZA-387/361/350, ZP-041; ZA-430–439 fixed incl. ZA-433 High; 2124 tests;
  HAS MIGRATION D288 wider columns). Queued to merge agent after 10v (drift check told). Proposed ZP-120 (dictionary
  text unlimited, drop IX_LanguageText_Value). Umbraco: LanguageTextDto Value [Length(1000)], no value index →
  DECISION: adopt in part: drop the value index so the full 1000 chars hold on all 3 DBs, keep 1000 like Umbraco.
  → part 10x AFTER 10u merges (migration on top of D288): D310–319, ZA-460–469, ZP-150–159, port 5540.
  Final next free then: ZA-470, ZP-160, D320.
- 10s DONE e5cc18bb (@ecc42d80; D260–D263; ZP-040, ZA-351/360/369; ZA-410–415 fixed; 2074 tests). Queued after 10u.
  Recorded ZA-417 (item beyond a tree level's "Show more" not selected; needs a loading API) → part 10y AFTER 10s
  merges: Umbraco way = tree siblings endpoint with target (load a window around the target item, Umbraco 16).
  IDs D320–329, ZA-470–479, ZP-160–169, port 5550. FINAL next free: ZA-480, ZP-170, D330 (merge agent told).
- MERGED + pushed: 16966b94 10v (2194), f349f761 10u (2279; migration no drift), 539758f0 10s (2314). Worktrees +
  branches removed. Open: ZA-417 (10y), ZA-429 (10w), ZP-120 (10x). Nothing else open.
- RUNNING: 10w (@20d926e2), 10x C:\Projects\ZauberCMS-10x (@539758f0, ZP-120 drop value index, keep 1000, migration),
  10y C:\Projects\ZauberCMS-10y (@539758f0, ZA-417 tree window around target). Merge each via merge agent
  a170d68cc94471bf4. Then final: Roadmap Status "Phase 10 complete (10a–10y)", next Phase 12 (.NET 11 only);
  next free ZA-480/ZP-170/D330 (or above anything new); worktrees gone; final summary + /compact.
- 10w DONE c6ad668d (@20d926e2; D300; ZA-429 + ZA-450–459 fixed; 2185 tests). Sent to merge agent. Proposed ZP-140
  (Umbraco "Reorder" mode for type properties/tabs) + ZP-141 (show/set composition tie order). DECISION: adopt both,
  Umbraco's way (ZP-141 lives inside the Reorder view) → part 10z AFTER 10w merges (ContentTypeEditor): D330–339,
  ZA-480–489, ZP-170–179, port 5560. FINAL next free now ZA-490, ZP-180, D340 (merge agent told).
- a22b41aa 10w MERGED, pushed (2340 tests, smoke ok). Worktree + branch removed. Open: ZA-417 (10y), ZP-120 (10x),
  ZP-140/141 (10z).
- 10z RUNNING: C:\Projects\ZauberCMS-10z (phase-10z @a22b41aa; Reorder mode + composition order).
- 10x DONE a8ff224a (@539758f0; D310; migration DropLanguageTextValueIndex; ZA-460/461 fixed; 2324 tests; smoke ok;
  nothing open). Sent to merge agent.
- e4466b20 10x MERGED, pushed (2350 tests, no drift, smoke ok). Worktree + branch removed. Open: ZA-417 (10y),
  ZP-140/141 (10z).
- 10y DONE c676e6fa (@539758f0; D320–D322; ZA-417 + ZA-470/471/473 fixed; 2358 tests). Sent to merge agent.
  Recorded ZA-472 (Radzen tree focusedIndex after rebuild / dead stop after removed "Show more" row; no public Radzen
  API, reflection rejected D322) + ZP-160 (make TreeLevelPages/Request/Change public for plugin trees).
  DECISION ZP-160: adopt (Umbraco exposes its tree building blocks to package authors; pluggable principle) —
  not reversing an owner decision, so no ask. ZA-472: part tries a no-reflection fix (newer Radzen? public API? JS
  key dispatch / keep row as item?) else prepares upstream issue/PR text + leaves it tied to Phase 12 Radzen bump
  with reason. → part 10y-2 AFTER 10y merges: D340–349, ZA-490–499, ZP-180–189, port 5570.
  FINAL next free: ZA-500, ZP-190, D350 (merge agent told).
- 7efed56b 10y MERGED, pushed (2394 tests, smoke ok). Worktree + branch removed. Open: ZA-472 + ZP-160 (10y-2),
  ZP-140/141 (10z).
- 10y-2 RUNNING: C:\Projects\ZauberCMS-10y2 (phase-10y-2 @7efed56b).
- 10z DONE cf847322 (@a22b41aa; D330–D331; ZP-140/141; ZA-480–486 fixed; 2358 tests; new public ContentTypeReorder).
  Sent to merge agent. Proposed ZP-170 (a move renumbers only what it must, Umbraco sorter "adjust until a gap";
  refines D300, which an AGENT decided, not the owner → no ask). DECISION: adopt → part 10z-2 AFTER 10z merges
  (TabPropertyOrder.cs): D350–359, ZA-500–509, ZP-190–199, port 5580. FINAL next free: ZA-510, ZP-200, D360.
- USER 2026-11-28 (verbatim): "When you are done, I want you to do a final check of the UI and make sure we have
  consistent fonts. Because it looks like some of the pages you've added have weird fonts. Like headings and things
  like that. There's no consistency. We must have consistent fonts and UI through everything."
  → read-only SURVEY agent running now in C:\Projects\ZauberCMS-uisurvey (detached @7efed56b, port 5590) →
  scratchpad\uisurvey-findings.md. Then FINAL PART "10ui" (consistent fonts + UI) AFTER 10z, 10y-2, 10z-2 merge,
  from the final HEAD: fix everything in the survey + re-walk new screens (Reorder, tree Show previous); a
  convention in AdminUI.md + a guard test; IDs D360–369, ZA-510–519, ZP-200–209, port 5600. FINAL next free then
  ZA-520, ZP-210, D370. Remove uisurvey worktree after the survey (git worktree remove --force; detached, no branch).
- 0ecb465b 10z MERGED, pushed (2412 tests, smoke ok). Worktree + branch removed.
- 10z-2 RUNNING: C:\Projects\ZauberCMS-10z2 (phase-10z-2 @0ecb465b; ZP-170). Memory saved: zauber-ui-consistency.md.
- UI SURVEY DONE → scratchpad\uisurvey-findings.md (Roboto Flex everywhere in admin; 15 heading deviations; side
  panels white in dark theme = critical; account pages Bootstrap CDN + system font; installer serif; 36 inline font
  styles; 59 dead classes; 3 header layouts). uisurvey worktree removed. Plan (scratchpad\BRIEF-10ui-common.md):
  10ui-1 foundation RUNNING now: C:\Projects\ZauberCMS-10ui1 (phase-10ui-1 @0ecb465b; D360–369, ZA-510–519,
  ZP-200–209, port 5600; admin-type.css, AdminPageHeader/AdminBox/AdminHeading/AdminFooterActions, panel dark fix,
  account + installer, AdminUI.md convention, TypographyGuardTests with known-offenders list). Avoids 10y-2/10z-2 files.
  Then 10ui-2a/2b/2c conversions in parallel (after 10ui-1 + 10y-2 + 10z-2 merge): IDs 2a D370–379/ZA-520–529/
  ZP-210–219/5610; 2b D380–389/ZA-530–539/ZP-220–229/5620; 2c D390–399/ZA-540–549/ZP-230–239/5630. Then 10ui-3 final
  check D400–409/ZA-550–559/ZP-240–249/5640. FINAL next free: ZA-560, ZP-250, D410 (tell merge agent).
- 10y-2 DONE b68da8d9 (@7efed56b; D340–D341; ZP-160 built; ZA-472 stays open → waits for Radzen, upstream report +
  patch outline in Roadmap, 2 tests skipped on purpose; ZA-490–492 fixed). Sent to merge agent. Proposed ZP-180
  (TreeAddressFollower public) + ZP-181 (TreeLevelTarget position read public) → DECISION adopt (like ZP-160) →
  part 10y-3 AFTER 10y-2 merges: D410–419, ZA-560–569, ZP-250–259, port 5650. FINAL next free: ZA-570, ZP-260, D420
  (merge agent told). Final summary: offer to open the Radzen issue/PR upstream (outward-facing → ask).
- a6cddccf 10y-2 MERGED, pushed (2432: 2430 pass + 2 skipped ZA-472 by design; smoke ok). Worktree + branch removed.
  NB merge agent dropped the ZP-140/141 sections from report (adopted) — 10ui-3 / final check: make sure an
  "adopted" line for them remains.
- 10y-3 RUNNING: C:\Projects\ZauberCMS-10y3 (phase-10y-3 @a6cddccf; ZP-180, ZP-181).
- Running now: 10z-2, 10ui-1, 10y-3.
- 10z-2 DONE 5d639365 (@0ecb465b; D350; ZP-170; 2425 tests; nothing open). Sent to merge agent (+ fix ZP-140/141
  adopted line).
- 7b8e3bb0 10z-2 MERGED, pushed (2445: 2443 pass + 2 skipped; smoke ok). Worktree + branch removed.
  Running: 10ui-1 (@0ecb465b), 10y-3 (@a6cddccf). Next: 10ui-2a/b/c after 10ui-1 merges.
- 10ui-1 DONE 12119193 (@0ecb465b; D360–D366; ZA-510 Critical dark panels + 511–518 fixed; 212 known offenders:
  ContentSection 71, Editors 96, Dashboards 12, Admin/Shared 12, StructureSection 8, UsersSection 8, Layout 5).
  Sent to merge agent (update offenders list for 10y-2/10z-2 code). ZA-519 (Radzen material contrast fails AA:
  white on dark primary 2.65:1, success buttons 2.8:1, input borders <3:1) → DECISION: RadzenTheme Wcag="true"
  (Radzen's official WCAG variants; D150 bar; Umbraco UUI meets AA) → in 10ui-3 (re-walks every screen).
  Conversion split: 2a = Admin/ContentSection (+MediaSection); 2b = Editors/**; 2c = rest of Admin (Dashboards,
  Shared, Structure, Users, Layout, Settings, …) + survey layout items (headers/buttons) for those.
- 41b81275 10ui-1 MERGED, pushed (2491: 2489 + 2 skipped; smoke ok; offenders 212 unchanged). Worktree removed.
- RUNNING (all @41b81275): 10ui-2a C:\Projects\ZauberCMS-10ui2a (Content+Media), 10ui-2b …-10ui2b (Editors/**),
  10ui-2c …-10ui2c (rest of Admin + Seo/ContextMenus UI); + 10y-3 (@a6cddccf). Merge each via merge agent.
- Then 10ui-3 FINAL CHECK from final HEAD: walk EVERY screen both themes 3 widths + account + installer, list must be
  empty → guard strict (remove the known-offenders mechanism or keep it empty-and-enforced), ZA-519 → RadzenTheme
  Wcag="true" (admin + account), ensure ZP-140/141 adopted lines, Roadmap Status "Phase 10 complete", next free
  ZA-570/ZP-260/D420 (or above anything new), AGENTS.md mention of the UI convention. IDs D400–409, ZA-550–559,
  ZP-240–249, port 5640.
- 10y-3 DONE 9d7b378c (@a6cddccf; D410–D411; ZP-180/181; ZA-560–562 fixed; 2455 tests; nothing open). Sent to
  merge agent.
- 8d791fd0 10y-3 MERGED, pushed (2514: 2512 + 2 skipped; smoke ok; offenders 212). Worktree + branch removed.
  Open now: ZA-519 (→10ui-3), ZA-472 (waits Radzen, Phase 12). No proposals open. Running: 10ui-2a/2b/2c.
- 10ui-2b DONE 898653ce (@41b81275; D380–D382; Editors offenders 0; ZA-530/535/536 fixed). Sent to merge agent.
  Recorded ZA-531 (Radzen HtmlEditor's own link dialog unlabeled → use our ContentLinkDialog tool), ZA-532 (panel
  close × in Arial → Material icon), ZA-533 (AdminFooterActions BusyText), ZA-534 (Tailwind/input.css fixed colours,
  guard doesn't scan it), ZA-537 (dialog form gaps), ZA-538 (icon chooser search case + Virtualize), ZA-539 Medium
  (Nav Sort panel edits live list). → ZA-532/533/534 to 10ui-3; ZA-531/537/538/539 → part 10ui-2d AFTER 2b merges
  (Editors): D420–429, ZA-570–579, ZP-260–269, port 5660. FINAL next free: ZA-580, ZP-270, D430 (merge agent told).
- 10ui-2c DONE 21f574a2 (@41b81275; D390–D393; its offenders 0; ZA-540–544/547 fixed). Queued after 2b. Recorded:
  ZA-545 Med (Languages/Dictionary/Redirects/Sitemaps delete without asking → confirm with name, Umbraco asks),
  ZA-546 Med (Sort panel drag-only → Up/Down IconButtons like Reorder), ZA-548 Med (language delete in use → DB
  error; DECISION Umbraco-based rule: if the language's content are VARIANTS of other items → warn with count +
  remove variants as Umbraco does; if standalone pages → refuse naming what uses it; never DB text; domains too),
  ZA-549 Low (gaps: create titles, role/user not found, Settings start empty, SEO checker results not announced),
  ZP-230 (Actions menu on type/role/user pages, Umbraco entity actions), ZP-231 (every editing panel a form w/ Cancel),
  ZP-232 (named control to open a list row; Umbraco collection name = link). ALL adopted.
  → 10ui-2e AFTER 2c merges: ZA-545, ZA-548, ZP-232 (lists + Core language delete): D430–439, ZA-580–589,
    ZP-270–279, port 5670.
  → 10ui-2f AFTER 2c merges: ZA-546, ZA-549, ZP-230, ZP-231 (editors, panels, Sort): D440–449, ZA-590–599,
    ZP-280–289, port 5680.
  FINAL next free: ZA-600, ZP-290, D450 (merge agent told). Told 2a to give ContentIndex/MediaIndex an h1.
- 10ui-2a DONE 600d2a55 (@41b81275; D370–D372; Content+Media offenders 0; ZA-520–523 fixed). Queued after 2c
  (list should be EMPTY after). Recorded: ZA-524 (media page for binned/missing id crashes → Umbraco: binned shown
  read-only "in the recycle bin", missing "not found" + go back) + ZP-211 (media footer breadcrumb) → ADD TO 10ui-2d.
  ZA-525 (drop zone border hard-coded, input.css) + ZP-210 (one link colour = primary/WCAG theme) → 10ui-3 with
  ZA-519, ZA-532–534.
  START 10ui-2d, 2e, 2f together once 2a is merged (2d needs 2b+2a, 2e/2f need 2c).
  10ui-2d = ZA-531, 537, 538, 539, 524, ZP-211.
- MERGED + pushed: 3cf69761 10ui-2b (2517), d4f2808d 10ui-2c (2524), d800898e 10ui-2a (2531; offenders list EMPTY).
  Worktrees + branches removed.
- RUNNING (all @d800898e): 10ui-2d C:\Projects\ZauberCMS-10ui2d, 10ui-2e …-10ui2e, 10ui-2f …-10ui2f.
- Then 10ui-3 (final check) from final HEAD: ZA-519 (Wcag theme), ZA-525, ZA-532, ZA-533, ZA-534 (+guard reads
  Tailwind/input.css), ZP-210 (one link colour) + guard strict + walk everything + Roadmap Status complete + next
  free (above all used/held; currently ZA-600/ZP-290/D450) + AGENTS.md note on UI convention. ZA-472 stays (Radzen).
- 10ui-2e DONE 060ea7cc (@d800898e; D430–D433; ZA-545/548, ZP-232 + ZA-582–584/588 fixed; 2580+2; new public
  GridRowName, ILanguageService.CanDeleteLanguageAsync; domains REFUSE not removed — Umbraco keeps hostnames, ok).
  Sent to merge agent. Recorded: ZA-580 (Media Folder grid row control → 10ui-3), ZA-581 Med (Radzen error
  notification contrast → 10ui-3 with ZA-519), ZA-585 (content save with deleted LanguageId → DB text), ZA-586
  (deleted/renamed sitemap file stays served), ZA-587 (Sitemaps page saves stale whole list), ZP-270 (Languages list
  shows Default + usage, Umbraco shows Default/Mandatory) → part 10ui-2g AFTER 2e merges: D450–459, ZA-600–609,
  ZP-290–299, port 5690. FINAL next free: ZA-610, ZP-300, D460 (merge agent told).
  10ui-3 list now: ZA-519, 581, 525, 532, 533, 534, 580, ZP-210.
- ae3949aa 10ui-2e MERGED, pushed (2580+2; smoke ok). Worktree + branch removed.
- RUNNING: 10ui-2d (@d800898e), 10ui-2f (@d800898e), 10ui-2g C:\Projects\ZauberCMS-10ui2g (@ae3949aa).
- 10ui-2d DONE d7a48543 (@d800898e; D420–D426; ZA-531/524/539/537/538, ZP-211 + ZA-572 HIGH stored XSS in Radzen
  editor fixed + ZA-570/573–577; 2563+2; new public InsertLink, RecycledItemNotice, ReadOnlyFields). Sent to merge
  agent. Recorded: ZA-571 Med (nav Sort drag-only → reuse 2f's Up/Down), ZP-260 (read-only flag for every property
  editor, Umbraco 14+ readonly property editors), ZP-262 (Restore to another place, Umbraco's Restore dialog) → ALL
  adopted → part 10ui-2h AFTER 2d + 2f merge: D460–469, ZA-610–619, ZP-300–309, port 5700.
  FINAL next free: ZA-620, ZP-310, D470 (merge agent told).
- 10ui-2f DONE 94ada493 (@d800898e; D440–D445; ZA-546, ZP-230, ZP-231, ZA-549 + ZA-590–592/594–596; 2576+2).
  Queued after 2d. Recorded: ZA-593 Med (Radzen notification title contrast → 10ui-3), ZA-597 Med (media Sort
  writes SortOrder nothing reads → Umbraco: order media levels by sort order then name), ZA-598 (type editor Save
  overwrites an action's stored change → reload on AppState change if not dirty, else say so), ZP-280 (Delete tree
  action for Structure/Users trees), ZP-281 (Sort panel sort by name/date, Umbraco column sort); + 2d's Editors/
  Media panels still need the ZP-231 form lines.
  SPLIT (both AFTER 2d + 2f merge):
  10ui-2h (Editors + Sort): ZP-260 read-only editors, ZA-571 nav Sort Up/Down, ZP-281 sort by name/date, ZP-231
    remainder (Editors/Media panels): D460–469, ZA-610–619, ZP-300–309, port 5700.
  10ui-2i (Trees/Structure/Users/bins): ZP-262 Restore elsewhere, ZA-597 media sort order, ZA-598 type editor
    reload, ZP-280 Delete tree actions: D470–479, ZA-620–629, ZP-310–319, port 5710.
  FINAL next free: ZA-630, ZP-320, D480 (merge agent told). 10ui-3 list += ZA-593.
- MERGED + pushed: 9ce939a9 10ui-2d (2612), 2e0a607c 10ui-2f (2657). Worktrees + branches removed.
- RUNNING: 10ui-2g (@ae3949aa), 10ui-2h C:\Projects\ZauberCMS-10ui2h (@2e0a607c), 10ui-2i …-10ui2i (@2e0a607c).
- 10ui-3 list: ZA-519, 581, 593 (Radzen WCAG theme / notification contrast), 525, 532, 533, 534 (+guard reads
  Tailwind/input.css), 580 (Media Folder grid row), ZP-210 (one link colour). + final walk + strict guard.
- (old) NEXT ROUND items so far: ZA-350, ZA-351, ZP-040, ZP-041 (10m); ZA-383, ZA-387, ZP-070–072 (10p); ZA-360, ZA-361, ZA-369 (10n); + 10m/10r leftovers.
- (done) Collect for a final small round: ZA-390, ZP-080, ZP-081 (+ whatever 10m/10n/10p record). Ask owner (AskUserQuestion)
  for proposals that need a decision.

## Next
1. As each finishes: merge (first one may ff; others cherry-pick via merge subagent, sequentially). New findings from
   this round that come from Phase 10 work → another small parallel round (ask owner via AskUserQuestion for any
   proposal needing a decision).
2. When all merged: Roadmap Status says Phase 10 complete incl. 10m–10q, next Phase 12; remove worktrees; tell user
   good point to /compact; final summary to user.
