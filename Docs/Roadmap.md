# Rework 2026 — Roadmap & Handoff

**Start here when resuming the rework.** Read order: [AGENTS.md](../AGENTS.md) → this file →
[.audit/report.md](../.audit/report.md) (findings by ID) → the Docs file for the area you're touching.

## Status (2026-11-29)

> **Phase 10 complete** (10a–10z, 10y-2/3, 10z-2, 10ui-1…3). **Phase 11 complete.** **Phase 12 done** (.NET 11, D501–D504).
> Next is release planning with the owner. Pickup note: [handoff/README.md](handoff/README.md). Next free IDs: ZA-752, ZP-341, D508; the UI programme's next decision is RV-100.

- Branch **`rework-2026`** (pushed). All rework happens here. **Do not merge or push to `main-static`** until the
  owner says so — every push there publishes to nuget.org.
- Done: docs consolidated and fact-checked; first full audit run (IDs now `ZA-001`…`ZA-161`).
- **Phase 0 done** (ZA-044), **Phase 1 done** (ZA-102, ZA-130, ZA-133: all packages on their latest .NET 10
  versions), **Phase 2 done** (test projects + CI test step), **Phase 3 done** (broken admin actions) and **Phase 4 done**
  (access control & identity). After Phase 4 the owner asked for three follow-ups, also done (see "After Phase 4" below).
  **Phase 5 done** (content integrity). **Phase 6 done** (PostgreSQL & Redis). **Phase 7 done** (installer,
  2026-11-26). **Phase 8 done** (media recycle bin, 2026-11-26). **Phase 9 done** (Block List redesign, 2026-11-26).
  **Phase 10 done** (performance & async, 2026-11-26).
  **Phase 10a done** (callers outside a circuit, D27, 2026-11-26).
  **Phase 10b done** (save hooks and content data, D28–D29, 2026-11-26).
  **Phase 10c done** (property editors and stored values, D30–D31, 2026-11-26).
  **Phase 10d done** (admin UI robustness and the resizable tree panel, D32, 2026-11-27).
  **Phase 10e done** (front end, security and identity hardening, D33–D36, 2026-11-27).
  **Phase 11a done** (the not-found page and redirect domains, D41–D42, 2026-11-27).
  **Phase 11b done** (engineering baseline, CI and release hardening, D43–D44, 2026-11-27).
  **Phase 11c done** (packaging and the template, smoke test in CI, D45–D47, 2026-11-27).
  **Phase 11d done** (start-up checks, settings binding and DI leftovers, D48–D50, 2026-11-27).
  **Phase 11e done** (the MVC path removed, UI contracts out of Core, D51–D52, 2026-11-27).
  **Phase 11f done** (public surface and API conventions, D53–D54, 2026-11-27).
  **Phase 11g done** (content finders at the owner's request, D55; the service split, `Content.Url` and the custom
  components' page id, D56–D58; the DbContext pattern kept, D59; 2026-11-27). **Phase 11 is done** (parts 11a–11g)
  **and audited** (`/audit changed`, 2026-11-27: ZA-169…ZA-186 fixed, ZA-187…ZA-198 recorded; see "Phase 11 audit").
  **Phase 11 audit follow-ups done** (the owner's answers: antiforgery attributes on site controllers, D60, ZA-185;
  `Zauber:Jobs` switches, D61, ZA-198; 2026-11-27).
  **Phase 10f-1 done** (after-commit hook `IAfterEntityCommit<T>`, D62, ZA-163; resized copies removed with their
  image, D63, ZA-155; a domain's redirects deleted through the change, ZA-193; 2026-11-27).
  **Phase 10f-2 done** (the URL lookup cached per domain and slug, and domains matched below the path base on both
  sides, D64, ZA-187, ZA-190; every redirect honoured, D65, ZA-189; 2026-11-27). **Phase 10f is done.**
  **Phase 10g done** (back-office access per section and role, D38, D66–D71; ZA-188, ZA-199…ZA-201 found and fixed
  while building, ZA-202…ZA-213 found by its `/audit changed` and fixed, ZA-214 and ZA-215 recorded; 2026-11-28).
  **Phase 10g-2 done** (your account for every back-office user, D72, ZP-001; API keys by name, D73, ZA-214, ZA-216;
  the access checks inside the error boundaries, ZA-215, with ZA-197; ZA-218 found by its `/audit changed` and
  fixed; ZA-217 and ZA-219 recorded; 2026-11-28).
  **Phase 11h done** (the Phase 11 audit's leftovers: `IgnoreInternalRedirect` honoured, settings set in code,
  CI's commit-back, blank providers; D80–D83, ZA-191, ZA-192, ZA-195, ZA-196; ZA-230 found and fixed while
  building, ZA-231…ZA-234 found by its `/audit changed` and fixed, ZA-235 recorded for Phase 12; 2026-11-28).
  **Phase 10h-1 done** (admin localisation: the mechanism, the shared vocabulary and the first screens, D90–D97;
  ZA-129 in progress; ZP-010 proposed; 2026-11-28, merged after 10g-2 and 11h).
  **Phase 10h-2 done** (admin localisation of Content, Media, the editor dialogs and SEO, and of Core's content,
  media, storage and SEO text; D110, D111; ZA-260 found and fixed, ZA-261…ZA-264 recorded for 10i and 12;
  2026-11-28, on its own branch).
  **Phase 10h-3 done** (the property editors, the installer and Core's generic messages localised, D120–D122;
  ZA-270 and ZA-271 recorded for 10i; 2026-11-28, merged after 10h-2). ZA-264 moved from Phase 12 to 10i (owner,
  2026-11-28: every Phase 10/11 finding is done in those phases).
  **Phase 10h-4 done** (Structure, Settings, Users, the admin layout, the account and fallback pages and Core's
  membership, access, language, tag, audit and email messages localised, D130–D132; ZA-129 fixed with it, ZA-271
  fixed by D131; ZA-280…ZA-284 found and fixed while building, ZA-284 High: the reset-password page; 2026-11-28,
  merged after 10h-2 and 10h-3). **Phase 10h done** (all four parts).
  **Phase 11i done** (a site without `wwwroot`, the path base in admin navigation, `Zauber:ImageResize` checked,
  CI's commit-back step tested, replaceable rate limits; D100–D104, ZA-217, ZA-219, ZA-235, ZP-002, ZP-003; ZA-250
  found and fixed while building, ZA-253 found by its `/audit changed` and fixed, ZA-251 and ZA-252 recorded for
  Phase 11j; 2026-11-28, merged after 10h).
  **Phase 11j done** (front-end links, rich-text page links and redirect targets under a path base, and the sign-in
  with same-named cookies at `/`; D140–D143, ZA-251, ZA-252; ZA-290 found and fixed while building, ZA-291…ZA-298
  found by its `/audit changed` and fixed; 2026-11-28, merged after 10h).
  **Phase 10h audit done** (`/audit changed` over the whole of 10h and 11i's merge: ZA-300…ZA-309 found and fixed,
  D160–D162, ZP-030 and ZP-031 proposed; 2026-11-28, merged after 11j; see "Phase 10h audit").
  **Phase 10j done** (plural forms for translators by the Unicode CLDR's rules, `L.Plural`, D170–D172, ZP-030; a
  typed `RedirectToCurrentPageWithStatus`, D173, ZP-031; ZA-320…ZA-329 found by its `/audit changed` and fixed except
  ZA-321, dropped; 2026-11-28, on its own branch `phase-10j`, in parallel with 10i).
  **Phase 10l done** (a warning for a translation's plural form its language does not have, D190, ZP-032; the
  role-delete refusal names what the role restricts, D191, ZP-033; ZA-340 found and fixed while building;
  2026-11-28, on its own branch `phase-10l`, in parallel with 10i and 10k).
  **Phase 10i done** (the accessibility pass, WCAG 2.1 AA, D150–D156; ZA-128, ZA-194, ZA-261…ZA-264, ZA-270 fixed;
  ZA-310 and ZA-312 found and fixed while building, ZA-311 recorded for Phase 12; ZP-020 proposed; its `/audit
  changed`: ZA-313…ZA-315 found and fixed, ZA-316…ZA-319 recorded for Phase 12, ZP-021…ZP-026 proposed; 2026-11-28,
  on its own branch `phase-10i`, merged after 10l; see "Phase 10i").
  **Phase 10k done** (each back-office user's admin language, ZP-010 adopted at the owner's word, D180–D185; ZA-330
  found and fixed while building; ZA-331, ZA-332, ZA-334, ZA-335 found by its `/audit changed` and fixed, ZA-333
  recorded for Phase 12; 2026-11-28, on its own branch `phase-10k`, merged after 10i; see "Phase 10k").
  **Phase 10o done** (an "Actions" menu on the content and media pages with the tree's context menus, ZP-021 built
  at the owner's word, D220–D224; ZA-370 found and fixed while building, ZA-372 recorded for Phase 12; its `/audit
  changed`: ZA-373…ZA-377 and ZA-379 found and fixed, ZA-378 recorded for Phase 12; 2026-11-28, on its own branch
  `phase-10o`; see "Phase 10o").
  **Phase 10q done** (an image cropper: crops and a focal point as data, ZP-020 built at the owner's word, D240–D244;
  ZA-390 recorded for Phase 12; its `/audit changed`: ZA-391 (High, older: restricted media through `..%5C`) and
  ZA-392…ZA-397 found and fixed, ZP-080 and ZP-081 proposed; 2026-11-28, on its own branch `phase-10q`, in parallel
  with 10m–10p, merged after 10o; see "Phase 10q").
  **Phase 10p done** (validation next to the field, ZP-023 adopted at the owner's word, D230–D234; ZA-380…ZA-382
  found and fixed while building, ZA-384…ZA-386 found by its `/audit changed` and fixed; ZA-383 and ZA-387 recorded
  for Phase 12; ZP-070…ZP-072 proposed; 2026-11-28, on its own branch `phase-10p`, in parallel with 10m, 10n, 10o
  and 10q, merged after 10o and 10q; see "Phase 10p").
  **Phase 10n done** (the Block List by keyboard and block labels per element type, D210–D216; ZA-318 fixed, ZP-025
  adopted and built; ZA-362…ZA-368 found by its `/audit changed` and fixed, ZA-360, ZA-361 and ZA-369 recorded for Phase 12;
  2026-11-28, on its own branch `phase-10n`, in parallel with 10m, 10o, 10p and 10q, merged after 10o, 10q and 10p; see "Phase 10n").
  **Phase 10m done** (admin UX fixes: the choosers choose on a click, "Discard changes?" before unsaved changes are
  dropped, a page changed elsewhere keeps its unsaved edits, panel and page titles name the item, a full picker, the
  small defects, Radzen's markup worked round, a single-file publish's languages; D200–D209, ZA-311, ZA-316, ZA-317,
  ZA-319, ZA-333, ZP-022, ZP-024, ZP-026, and ZA-372, ZA-378 from Phase 10o; ZA-350, ZA-351 recorded for Phase 12,
  ZP-040, ZP-041 proposed; 2026-11-28, on its own branch `phase-10m`, beside 10n–10q, merged after 10o, 10q, 10p and 10n; see "Phase 10m").
  **Phase 10r done** (image follow-ups: resized copies turned by the photo's EXIF orientation, ZA-390, D250; crops on
  the Media Picker and a focal point on the media item, ZP-080, D251–D254; signed image addresses, ZP-081, D255, D256;
  ZA-400 and ZA-401 found and fixed while building; its `doublecheck` and `/audit changed`: ZA-402…ZA-404 and
  ZA-406…ZA-409 found and fixed, ZA-405 recorded for Phase 12; 2026-11-28, on its own branch `phase-10r` from
  `176f0f7`, in parallel with 10m, 10n, 10p, merged after 10p, 10n and 10m; see "Phase 10r").
  **Phase 10t done** (validation follow-ups: a pattern check per property with its own messages, Umbraco's property
  "Validation", ZP-070; one "Not saved" notification for a refused save on every form, ZP-071; Culture and domains'
  reasons under their row, ZP-072; a property added on a composition's tab keeps a tab of its own, ZA-383; D270–D275;
  ZA-420…ZA-422 found and fixed while building, ZA-423…ZA-428 found by its `/audit changed` and fixed, ZA-429 recorded
  for Phase 12; 2026-11-28, on its own branch `phase-10t`, beside 10r, 10s and 10u, merged after 10r; see "Phase 10t").
  **Phase 10v done** (the image sizes recorded before 10r checked once, in the background, by the daily clean-up:
  ZA-405, D290; `IStorageProvider.OpenFileAsync`, D291; ZA-440 and ZA-441 found by its `/audit changed` and full test
  run and fixed; 2026-11-28, on its own branch `phase-10v` from `2f7cca4`, beside 10s, 10t and 10u, merged after 10t; see "Phase 10v").
  **Phase 10u done** (Core and data follow-ups: async save queries and a Roslyn guard, values longer than their
  column refused on every provider, dictionary keys in any case, Radzen's markup worked round; D280–D289, ZA-350,
  ZA-361, ZA-387, ZP-041; ZA-430…ZA-432 found and fixed while building, ZA-433…ZA-439 found by its `/audit changed`
  and fixed; ZP-120 proposed; 2026-11-28, on its own branch `phase-10u`, beside 10r–10t, merged after 10v; see "Phase 10u").
  **Phase 10s done** (editor safety: "Discard changes?" in every editor and editing panel, ZP-040 adopted, D260; leaving
  without the question when nothing can be saved, ZA-351, D261; the trees follow the page shown and a save adds no
  history entry, ZA-369, D262; the focus when a panel's content changes, ZA-360, D263; ZA-410 found and fixed while
  building, ZA-411…ZA-415 found by its `/audit changed` and fixed, ZA-417 recorded for Phase 12; 2026-11-28, on its own
  branch `phase-10s`, beside 10r, 10t and 10u, merged after 10u; see "Phase 10s").
  **Phase 10w done** (a tab shared with a composition ordered as one, Up/Down past the composition's properties,
  ZA-429, D300; its `/audit changed`: ZA-450…ZA-459 found and fixed, ZP-140, ZP-141 proposed; 2026-11-28, on its own
  branch `phase-10w` from `20d926e2`, beside 10s, 10u and 10v, merged after 10s; see "Phase 10w").
  **Phase 10x done** (a dictionary text without its index: its 1,000 characters on every database, ZP-120 adopted in
  part, D310; ZA-460 found by its browser walk and ZA-461 by its `/audit changed`, both fixed; 2026-11-28, on its own
  branch `phase-10x` from `539758f0`, beside 10w and 10y, merged after 10w; see "Phase 10x").
  **Phase 10y done** (an item past its level's "Show more" loaded into the tree, selected and scrolled to, also below
  an ancestor past its own: ZA-417, D320–D322; ZA-470 and ZA-471 found and fixed while building, ZA-473 found by its
  `/audit changed` and fixed, ZA-472 recorded for Phase 12, ZP-160 proposed; 2026-11-28, on its own branch
  `phase-10y` from `539758f0`, beside 10w and 10x, merged after 10x; see "Phase 10y").
  **Phase 10z done** (the content type page's Reorder mode, ZP-140, D330; the composition order shown and set there,
  ZP-141, D331; ZA-480 found and fixed while building; its `/audit changed`: ZA-481…ZA-486 found and fixed, ZP-170
  proposed; 2026-11-28, on its own branch `phase-10z` from `a22b41aa`, beside 10x and 10y, merged after 10y; see "Phase 10z").
  **Phase 10y-2 done** (the tree paging helper public for a plugin's own tree, ZP-160 adopted, D340; ZA-472 kept
  for Radzen with the upstream report and two skipped tests, D341; ZA-490…ZA-492 found by its `/audit changed` and
  fixed, ZP-180 and ZP-181 proposed; 2026-11-28, on its own branch `phase-10y-2` from `7efed56b`, beside 10z, merged
  after 10z; see "Phase 10y-2").
  **Phase 10z-2 done** (a move on the content type page writes only the sort orders it has to, as Umbraco's sorter, and
  a move undone is no change: ZP-170 adopted, D350; 2026-11-28, on its own branch `phase-10z-2` from `0ecb465b`,
  beside 10y-2, merged after 10y-2; see "Phase 10z-2").
  **Phase 10ui-1 done** (consistent fonts and UI, the foundation, the owner's request of 2026-11-28: one type scale
  (`admin-type.css`), the shared page parts, side panels in the dark theme, the account pages and the installer in the
  admin's look, the convention and a guard test with a shrinking list of 212 offences for 10ui-2; D360–D366; ZA-510
  (Critical) and ZA-511…ZA-517 found and fixed while building, ZA-518 found by its `/audit changed` and fixed, ZA-519
  recorded for Phase 12; 2026-11-28, on its own branch `phase-10ui-1` from `0ecb465b`, beside 10y-2 and 10z-2, merged
  after 10z-2; see "Phase 10ui-1").
  **Phase 10y-3 done** (the address follower public, so a plugin's section tree follows the page shown and Stay,
  ZP-180 adopted, D410; the level position read public for a plugin's own EF tree query, ZP-181 adopted, D411;
  ZA-560…ZA-562 found by its `/audit changed` and fixed; 2026-11-28, on its own branch `phase-10y-3` from `a6cddccf`,
  beside 10z-2 and 10ui-1, merged after 10ui-1; see "Phase 10y-3").
  **Phase 10ui-2b done** (the property editors, their settings panels and the editor dialogs in the admin's one type
  scale and theme colours: every settings panel's "Store settings" and the dialogs' own buttons the footer's one Save,
  the editors' hints in the help role, the block picker, the Block List row, the cropper, the colour pickers and the
  upload in the theme; the guard's 96 Editors lines gone; D380–D382; ZA-530, ZA-535, ZA-536 found and fixed,
  ZA-531…ZA-534 and ZA-537…ZA-539 recorded for Phase 12; 2026-11-29, on its own branch `phase-10ui-2b` from
  `41b81275`, beside 10ui-2a, 10ui-2c and 10y-3, merged after 10y-3; see "Phase 10ui-2b").
  **Phase 10ui-2c done** (consistent fonts and UI: Structure, Users, Settings, SEO, the dashboards and the layout
  converted to the convention, a title on every page, the editors in Umbraco's workspace shape, one Save in the panels;
  their 45 lines out of the typography guard's list, 0 left in them; D390–D393; ZA-540…ZA-542 (Low, older) found and
  fixed while building, ZA-543, ZA-544 (Medium) and ZA-547 (Low), all older, found by its `/audit changed` and fixed;
  ZA-545, ZA-546, ZA-548 (Medium) and ZA-549 (Low) recorded for Phase 12; ZP-230…ZP-232 proposed; 2026-11-28, on its
  own branch `phase-10ui-2c` from `41b81275`, beside 10ui-2a, 10ui-2b and 10y-3, merged after 10ui-2b; see "Phase 10ui-2c").
  **Phase 10ui-2a done** (consistent fonts and UI: the Content and Media screens in the convention, a header above one
  box on every page, the version history and comparison in the type roles, one button scheme; D370–D372; the
  known-offenders list 212 → 141, both folders 0; ZA-520, ZA-521 found and fixed while building, ZA-522 (Medium) and
  ZA-523 found by its `/audit changed` and fixed, ZA-524, ZA-525 recorded for Phase 12, ZP-210, ZP-211 proposed;
  2026-11-29, on its own branch `phase-10ui-2a` from `41b81275`, beside 10ui-2b, 10ui-2c and 10y-3, merged after 10ui-2c; see "Phase 10ui-2a").
  **Phase 10ui-2e done** (the lists: Languages, Dictionary, Redirects and Sitemaps ask before a delete, with the item's
  name, ZA-545, D431; a language that pages or domains have, or the default one, is refused with a message naming
  them, else deleted with its dictionary texts in one change, ZA-548, D430; a named control per list row and a named
  grid, ZP-232 adopted, D432; ZA-582…ZA-584 and ZA-588 found by its `/audit changed` and fixed, D433; ZA-580,
  ZA-581 and ZA-585…ZA-587 recorded for Phase 12, ZP-270 proposed; 2026-11-29, on its own branch `phase-10ui-2e` from
  `d800898e`, beside 10ui-2d and 10ui-2f; see "Phase 10ui-2e").
  **Phase 10ui-2d done** (the editor and media items 10ui-2a and 10ui-2b recorded, decided Umbraco's way: the Radzen
  editor's link tool is ZauberCMS's panel, ZA-531; a binned media item or page opens read-only with Restore and a
  missing one says so, ZA-524, the content editor too; the navigation Sort applies on Save, ZA-539; small form gaps,
  ZA-537; the icon search, ZA-538; the media footer breadcrumb, ZP-211; D420–D426; ZA-570, ZA-577 found and fixed
  while building, ZA-572 (High, older: stored script in the Radzen editor) and ZA-573…ZA-576 found by its `/audit
  changed` and fixed; ZA-571 recorded for Phase 12, ZP-260, ZP-262 proposed, ZP-261 adopted and built; 2026-11-29, on
  its own branch `phase-10ui-2d` from `d800898e`, beside 10ui-2e and 10ui-2f, merged after 10ui-2e; see "Phase 10ui-2d").
  **Phase 10ui-2f done** (editor and panel fixes: the Sort panel by keyboard with minimal sort-order writes, ZA-546,
  D440; the Actions menu on the content type, role and user pages, ZP-230 adopted, D441; every editing side panel a
  form with Cancel, ZP-231 adopted, D443; ZA-549's gaps, D442, D444, D445; ZA-590…ZA-592 found and fixed while
  building, ZA-594…ZA-596 (Medium) found by its `/audit changed` and fixed, ZA-593, ZA-597 (Medium) and ZA-598
  recorded for Phase 12, ZP-280, ZP-281 proposed; 2026-11-29, on its own branch `phase-10ui-2f` from `d800898e`,
  beside 10ui-2d and 10ui-2e, merged after 10ui-2d; see "Phase 10ui-2f").
  **Phase 10ui-2g done** (the language and sitemap items 10ui-2e recorded: a page's language deleted meanwhile refused
  under its box and a version restore keeping a block's own language, ZA-585, D453; a deleted or renamed sitemap's
  file removed, from a record per server, at once and at each run, ZA-586, D451; the Sitemaps page changing one
  sitemap at a time on the stored list, ZA-587, D452; the Languages list's Default and Used by columns, ZP-270
  adopted, D450; ZA-600…ZA-603 (Low) recorded for Phase 12, ZP-290 proposed; 2026-11-29, on its own branch `phase-10ui-2g` from
  `ae3949aa`, beside 10ui-2d and 10ui-2f; see "Phase 10ui-2g").
  **Phase 10ui-2i done** (restore to a chosen place when the parent is binned or gone, ZP-262, D470; media in sort
  order, then name, ZA-597, D471; the content type page reloads or warns when the stored type changes, ZA-598, D472;
  Delete as a tree action for content types, roles and users, ZP-280, D473; ZA-620…ZA-622 found and fixed while
  building; 2026-11-29, on its own branch `phase-10ui-2i` from `2e0a607c`, beside 10ui-2g and 10ui-2h; see "Phase 10ui-2i").
  **Phase 10ui-2h done** (read-only property editors, the navigation Sort by keyboard, sort by name or date, the
  Editors and Media panels as forms: ZP-260 adopted, D460–D462; ZA-571, D463; ZP-281 adopted, D464; the remainder of
  ZP-231, D465; ZA-610 found and fixed while building; the Block List's Open control was a button the binned page's
  disabled fieldset could not press, found in the browser and fixed; ZA-611 (Medium, the tag editor's sort is
  drag-only) and ZA-612 (Medium, a binned page's property boxes cannot be copied) recorded, open for the next part,
  not Phase 12; 2026-11-29, on its own branch `phase-10ui-2h` from `2e0a607c`; see "Phase 10ui-2h").
  **Phase 10ui-2k done** (the tag editor sorts by keyboard, ZA-611, D490; a binned page's property text can be
  copied, ZA-612, D491; ZA-640, a rename kept a tag's sort order, found and fixed while building; 2026-11-29, on its
  own branch `phase-10ui-2k` from `71cacacc`; see "Phase 10ui-2k").
  **Phase 10ui-2j done** (generated sitemap files stay out of the static web assets, ZA-600, D480; Global Settings
  saves only the fields the page changed, ZA-601, D481; members-only pages leave the sitemap, ZA-602, D482; a version
  restore leaves out a block whose element type was deleted, ZA-603, D483; the sitemap generator notices another
  server's change from the list's DateUpdated, ZP-290 adopted, D484; 2026-11-29, on its own branch `phase-10ui-2j`
  from `71cacacc`; see "Phase 10ui-2j").
  **Phase 10ui-3 done** (the owner's final check: one type and one accent through the admin, the account pages and
  the installer. Radzen's WCAG material themes, D400; links in the primary colour, ZP-210, D401; the Tailwind
  source's colours are theme tokens and the guard reads it, ZA-525, ZA-534, D402; the side panel's close is a
  Material icon, ZA-532, D403; Save keeps its name while busy, ZA-533, D404; the media folder grid names its rows,
  ZA-580, D405; the typography guard's list stays empty, D406; 2026-11-29, on its own branch `phase-10ui-3` from
  `7df8775c`; see "Phase 10ui-3").
  **Phase 10 is complete** (10a–10z, 10y-2/3, 10z-2, 10ui-1…3).
  **Installer, existing site** (D500, 2026-11-29): a database that already has pages asks only for the
  administrator. The stored site name, language and registration stay; when no name is stored the root page's
  name is saved. Starter content is not offered, and a posted kit does not run.
  **Next free IDs: ZA-752, ZP-341, D508** (D500 is the existing-site installer; D501–D504 are Phase 12, 2026-11-29; D505–D507 are the UI programme's P1); the UI programme's decision register (`Docs/ui-ux/ROADMAP.md`) goes on at RV-100.
  **1 open finding** (ZA-472, Low, Radzen's tree keyboard focus after a redraw). Phase 12 moved Radzen to 13.4.0.
  D341 already compared that build: it does not fix the focus, so the two tests stay skipped and the caveat in
  AdminUI.md "Tree data" stays. ZA-519, ZA-525, ZA-532…ZA-534, ZA-580, ZA-581 and ZA-593
  were fixed in Phase 10ui-3. ZA-600…ZA-603 were fixed in Phase 10ui-2j. ZA-611 and ZA-612 were fixed in Phase
  10ui-2k. ZA-524, ZA-531 and ZA-537…ZA-539 were fixed in Phase 10ui-2d, ZA-545 and ZA-548 in Phase 10ui-2e, ZA-546
  and ZA-549 in Phase 10ui-2f, ZA-571 in Phase 10ui-2h, ZA-620…ZA-622 in Phase 10ui-2i; ZA-390, as Phase 10q recorded
  it, was fixed in Phase 10r, ZA-383, as Phase 10p did, in Phase 10t, ZA-405, as Phase 10r did, in Phase 10v, ZA-350,
  ZA-361 and ZA-387 in Phase 10u, ZA-351, ZA-360 and ZA-369 in Phase 10s, ZA-429, as Phase 10t did, in Phase 10w,
  and ZA-417, as Phase 10s did, in Phase 10y).
  **There is no Backlog** (owner, 2026-11-27): every open item is in a phase, and a new finding goes into the phase
  whose theme fits. **Phase 12 is done.** Next is release planning with the owner. ZA-472 stays open until a Radzen
  build fixes the tree focus. Design questions inside a phase are decided Umbraco's way and recorded, as the owner delegated.
- Findings come from reading code + a real build/package scan; items marked "needs repro" must be reproduced before
  or while fixing. Since Phase 6 the tests run on PostgreSQL and Redis too (Docker).
- Tests: `dotnet test --solution ZauberCMS.sln -c Release` (see [Standards.md](Standards.md) §9).

## Owner decisions (2026-11-25)

| # | Decision | Affects |
| --- | --- | --- |
| D1 | **PostgreSQL and Redis caching are supported and must work.** Treat their defects as real bugs, not edge cases. | ZA-050, ZA-007, ZA-051, ZA-014, ZA-055 |
| D2 | **Replace "first registered user becomes admin" with an explicit setup step — a polished installer.** | ZA-004 (also ZA-023, ZA-024) |
| D3 | **Media gets a recycle bin like content:** delete → recycle bin (restorable); deleting *from* the bin is permanent (row **and** file removed). A direct permanent-delete option is also allowed. | ZA-006, ZA-053 |
| D4 | **Dependencies: first bring everything (Radzen included) to the latest versions that run on .NET 10, then test the app.** Only once it all works well: move to .NET 11 and test again. | ZA-102, ZA-130 |
| D5 | Block List editor is to be **simplified/redesigned**, not patched indefinitely. | ZA-034…ZA-043, [BlockListEditor.md](BlockListEditor.md) §6 |
| D6 | **SVG uploads are sanitised on upload** (scripts, event handlers, external references removed) and served with a restrictive Content-Security-Policy. | ZA-005 |
| D7 | **Sanitiser: `<iframe>` only from a configurable host allow-list** (default YouTube, Vimeo); `data:` URLs only for images. | ZA-021, ZA-134 |
| D8 | External sign-up (ZA-002): fix with unit tests now; the owner tests against a real provider later. Until then it is "not verified live". | ZA-002 |
| D9 | Fix the duplicated `<RadzenComponents>` (ZA-138) in Phase 4. | ZA-138 |
| D10 | *Replaced by D27 (2026-11-26).* **Service authorisation is an opt-in permission hook, done as its own later phase** (Phase 10a): services ask a replaceable permission service before a write; the default allows everything, a site can switch on a strict mode. A strict default is a question for the major version. | ZA-140 |
| D11 | **Redirects may point at another site** (a full http/https address). | ZA-116 area |
| D12 | **ZauberCMS.RTE 4 is taken now on .NET 10** (it targets net10.0 and net11.0), not at the .NET 11 move. | ZA-134, ZA-136 |
| D13 | **Cache: entity graphs stay in each server's memory cache; Redis only carries invalidation** (pub/sub "clear prefix" plus a version counter, so every server drops stale entries). Nothing secret or half-loaded is stored in Redis; no public API change. Shared DTO caching is not planned. (2026-11-25) | ZA-051, ZA-014, ZA-055, ZA-072 |
| D14 | **PostgreSQL Initial migration:** reproduce on a real PostgreSQL first; if it fails, correct the PostgreSQL `Initial` migration (one-off exception to rule 1, explained in the commit and `Docs/Data.md`), then add the missing ContentVersion indexes for all three providers through `migrations.ps1`, clearing duplicate "current published" flags before the unique index. (2026-11-25) | ZA-050 |
| D15 | **Tests run against real PostgreSQL and Redis containers locally and in CI** on every push; skipped with a clear message when Docker isn't available. SQL Server: the same test classes run against a SQL Server the developer points `ZAUBER_TEST_SQLSERVER` at (not on CI yet). (2026-11-25) | Phase 6 |
| D16 | **ZA-143 goes at the end of Phase 6**, after the PostgreSQL/Redis work, both halves together. (2026-11-25) | ZA-143 |
| D17 | **No hotfix for ZA-044.** The fix ships with the v5 release when the owner is ready; 4.1.3 stays as published until then. (2026-11-25) | ZA-044 |
| D18 | **The whole rework ships as one v5 major, together with .NET 11; there are no 4.x releases before it** (owner, 2026-11-25, replacing "4.x minors with shims"). A breaking change is allowed when it buys something, and each one is listed in that phase's release notes so the v5 upgrade notes can be built from them. Keep the `[Obsolete]` path where it costs little. | Phase 11, 12 |
| D19 | **Installer works like Umbraco's (large scope):** database (SQLite / SQL Server / PostgreSQL, connection test) → admin account → site name and default language → optional starter content → summary. It writes `Zauber:DatabaseProvider` / `ConnectionString` into `appsettings.json` and restarts. No unattended install. (2026-11-25) *As built (2026-11-26): the site switches to the new database without restarting; see Phase 7. Later (D500, 2026-11-29): a database that already has pages skips the site name, language, registration and starter content, and asks only for the administrator.* | ZA-004, Phase 7, D500 |
| D20 | **The installer is open to the first visitor while the site is not installed** (as in Umbraco and WordPress), no setup code. Install the site before making it public; say so in the docs. (2026-11-25) | ZA-004 |
| D21 | **"Installed" is a flag stored in the database**, set by the installer. On upgrade, a site with any user is marked installed automatically. The installer never reopens, even with no admin left; recovery is a documented config key that promotes one existing user on the next start. (2026-11-25) | ZA-004 |
| D22 | **`AdminEmailAddresses` promotes only after the email is confirmed.** (2026-11-25) | ZA-023 |
| D23 | **Registration switch:** existing sites default ON (no change on upgrade), the installer asks on an empty database (default OFF for a new site); off = the registration page 404 and the login link hidden, and a first social sign-in creates no account. It is the one account register, the same users as the admin; a new account gets the starting role, which opens no section. When on: built-in honeypot + minimum fill time, its own rate limit, and a discovered extension interface for CAPTCHA providers (Turnstile, reCAPTCHA, hCaptcha) from the site's project. (2026-11-25) *Later (D500, 2026-11-29): a database that already has pages is not asked, and the stored value stays.* | ZA-024, D500 |
| D24 | **No switch to turn the installer off.** Empty database settings always mean "show the installer", as decided in D20. That a live site which loses its database settings (a publish overwriting `appsettings.json`, a missing environment variable) then shows the installer is accepted: it is logged as an error at start-up and documented, with the instruction to put the settings into the project or the environment after installing on a server. (owner, 2026-11-26, asked during Phase 7 after the audit raised it) | ZA-004, [Installer.md](Installer.md) |
| D25 | **Content versions are pruned: the newest N per page are kept** (plus its published version and latest draft), by the daily job; a new setting `Zauber:ContentVersionsToKeep`, on by default (50) — existing sites start pruning on upgrade (release notes). (owner, 2026-11-26, Phase 10) | ZA-069 |
| D26 | **Admin trees page their children with a "Show more" row**: the first 100 of a node, then a row at the bottom that loads the next 100. (owner, 2026-11-26, Phase 10) | ZA-068 |
| D27 | **Services do no authorisation; access is checked where a call comes in** (the page, component or endpoint), as in Umbraco and WordPress. Replaces D10: the opt-in permission hook was weighed in Phase 10a and dropped (no shipped path needs it, it does nothing against plugin code, and it would put a rule on every write method). What Phase 10a does instead: `ICurrentUserAccessor`, so services can be called outside a circuit (ZA-093). Back-office roles other than Admin: Phase 10g (D38, section access per role); service checks would be looked at again after that. (owner, 2026-11-26) | ZA-140, ZA-093 |
| D28 | **Save hooks see every row a change writes, and one veto stops the whole change.** `SaveChangesAndLog` runs `IBeforeEntitySave<T>` for every row the save writes, of every entity type (the change tracker), each with its own state, then saves once, then runs `IAfterEntitySave<T>` for the same rows. A move, recycle, restore, permanent delete or emptied bin is one change: any `false` from a before-save hook and nothing of it is written (the transaction rolls back). Umbraco does the same: cancelling `Moving`, `Deleting` or `EmptyingRecycleBin` cancels the whole operation, and the "-ed" notifications list every item moved or deleted. Our hooks are per row rather than per operation, so they also see the items below (Umbraco's "-ing" notifications list only the item named). Not hooked: bulk maintenance that runs straight against the database (audit and version retention, orphan clean-up). (owner delegated to Umbraco parity, 2026-11-26, Phase 10b) | ZA-012, ZA-157, ZA-159, ZA-018 |
| D29 | **A "Save only" draft runs the hooks of the rows it writes, like any save: the draft rows, not the live page.** It writes `UnpublishedContent` (the page's and its blocks' drafts), so `IBeforeEntitySave<UnpublishedContent>` runs; the live `Content` row only gets its link to the draft (Modified), and a new block's row, which only the draft reaches, is Added. A plugin that mirrors the live site (a search index) watches `Content`; one that wants drafts too watches `UnpublishedContent`. Umbraco separates the same way: Save raises `Saving`/`Saved` and Publish raises `Publishing`/`Published` as well; its external index holds published content only. Tag links follow the live values, as Umbraco's tags do: a draft leaves them, a publish, version restore or copy writes them, a permanent delete removes them. (owner delegated to Umbraco parity, 2026-11-26, Phase 10b) | ZA-159, ZA-099 |
| D30 | **A picker stores one shape for any count: a JSON array of ids in the order the editor chose, even for one item; older values are read, not rewritten.** The content and media pickers wrote one item as a bare id and several as a JSON array. They now always write `["id", …]`, and everything that reads a picker value (`ToPickerIds`, `GetContentItems`, `GetMediaItems`, `GetUsers`, `GetValue<Guid>` and `GetValue<List<Guid>>`, the admin's single-id fields) takes both shapes. There is no data migration: values live in pages, drafts, versions and block snapshots across three providers, and a value becomes the new shape the next time its page is saved. Umbraco does the same: Media Picker 3 stores a JSON array whatever the maximum, and its value converters return one item or a list from the property's settings, not from the stored shape; when a stored format changed, its converters kept reading the old one. The read side returns the stored order, as Umbraco's converters do. (owner delegated to Umbraco parity, 2026-11-26, Phase 10c) | ZA-029, ZA-078 |
| D31 | **Stored values do not depend on the culture: numbers and dates are written in the invariant culture, and property aliases are unique on a page.** The numeric editor writes `1.5` and the date editor `2026-11-26T14:30:00` (with the time, which the long-date text dropped); values written in the admin's culture before this still read, the invariant form first. A content type is refused when two of its properties share an alias, ignoring case, on the type itself or through a composition (from either side); values that already repeat an alias read the first instead of throwing. Umbraco stores decimals and dates invariant, and refuses a document type or composition whose aliases clash. (owner delegated to Umbraco parity, 2026-11-26, Phase 10c) | ZA-027, ZA-028 |
| D32 | **An error in one part of the admin is shown in that part, with "Try again"; the circuit and the rest of the page stay.** `AdminErrorBoundary` sits round each property editor, each dashboard tab, the sidebar navigation and the page body (cleared on navigation); each side panel's content has one too, with "Close", and so do Radzen's dialogs (round `<RadzenComponents />`). It says what could not be shown, logs the exception, and shows the exception's message only when Blazor's detailed errors are on (`CircuitOptions.DetailedErrors`), otherwise "The details are in the site's log". An editor that failed keeps its last value, so a save does not lose it. Umbraco does the same: a property editor or extension that fails shows an error in its place and the rest of the document stays editable, and server errors show their details to the back office only in debug mode. Retry is offered because a failure is often passing (a timeout, a missing service a reload brings back); Umbraco's answer is a reload, which here would lose unsaved work. (owner delegated to Umbraco parity, 2026-11-27, Phase 10d) | ZA-097 |
| D33 | **Front-end errors get an error page outside Development: the site's own page at `Zauber:ErrorPagePath` (default `/error`), else a plain built-in page.** Setup adds ASP.NET's exception handler for that address, so editors can make the error page a content page at `/error`, or a site can point the setting at a page of its own; when there is no page there, or it fails as well, a built-in page (no database, no layout, the request id) is sent with status 500. Empty turns it off for a site that sets up its own handler. Umbraco also relies on ASP.NET's exception handler and lets the site provide the page. (owner, 2026-11-27, Phase 10e) | ZA-098 |
| D34 | **A redirect says whether its From URL is a regular expression (`IsRegex`, a nullable column); otherwise it matches exactly.** Rows saved before the column existed are null and keep the old guess (regex characters mean regex) until they are saved again, so no site changes behaviour on upgrade. A save is refused when the redirect would send an address to itself or close a circle with the saved ones, and the middleware never redirects an address to itself. (owner, 2026-11-27, Phase 10e) | ZA-116 |
| D35 | **Deleting a user erases the person; there is no user recycle bin.** The row stays, marked deleted, so pages and versions still point at an author, but its user name becomes `deleted-<id>` and its email, phone, password, profile values, logins, claims and roles go; the address and the old name can register again. Audit rows keep their text until the daily job removes them, as the record of who did what. Umbraco also deletes members for good. Users deleted before v5 are left as they are, with no erase on upgrade. (owner, 2026-11-27, Phase 10e) | ZA-033 |
| D36 | **Image resizing does not upscale, and the resize cache is capped at 2 GB, by default.** `Zauber:ImageResize:AllowUpscale` false (a bigger size than the original returns the original size) and `Cache:MaxCacheBytes` 2147483648 (the oldest copies are removed as new ones are written). Both can be set back; existing sites notice, so it is in the release notes. (owner, 2026-11-27, Phase 10e) | ZA-104 |
| D37 | **The admin's text is localisable; ZauberCMS ships English.** Every string the admin shows goes through .NET localisation (`IStringLocalizer`) with English resource files, so a site or a translator adds a language with resource files of its own, without forking. The admin's language stays `Zauber:AdminDefaultLanguage`. Front-end views are the site's own and are not part of it. Umbraco ships language files the same way. (owner, 2026-11-27) *Changed by D180 (owner, 2026-11-28, Phase 10k): each back-office user chooses the admin's language among the ones it has text in; `Zauber:AdminDefaultLanguage` is the language of everyone who has not chosen.* | ZA-129, D180 |
| D38 | **Back-office access is set per section and per role.** An admin screen sets which roles may open each section (Content, Media, Users, Settings, and plugin sections, which take part through `ISection`); Admin always sees everything, and a seeded "Editor" role gets Content and Media. The navigation, the pages under `/admin` and the endpoints the admin calls are all gated. Start nodes and per-action permissions (publish, delete, move) are not part of it; this is the first step of Umbraco's user groups. Services still do no authorisation (D27). (owner, 2026-11-27) | D27 |
| D39 | **The installer's pages stay fixed; a site cannot restyle them or add steps.** `IInstallService` stays replaceable. ZA-151 is declined. (owner, 2026-11-27) | ZA-151 |
| D40 | **The installer keeps writing the database settings to `appsettings.json` (D19 stands).** A separate file would be lost on deployments that delete extra files anyway; the docs keep telling people to put the settings in their deployed configuration or environment variables. (owner, 2026-11-27) | D19, D24 |
| D41 | **An address with no page is answered by ZauberCMS with the site's `Zauber:NotFoundComponent`, in its layout, with status 404 set as the response starts.** .NET 10 sends a static render that ends at 404 without its HTML, so that status-code pages can re-execute the request; Blazor's own answer is a Router `NotFoundPage` (a routable component of a fixed type) or status-code re-execution to an address. Both were set aside: the not-found view is a site's setting chosen at run time with its own layout and the request's content and culture, and re-execution would route a second request. `EntryPage` sets the 404, so a site's view needs no code for it; `HttpContext.SetStatusCodeWhenResponseStarts` (Core, public) is for a site page that shows a not-found view of its own, and changes only a response still at 200, so a redirect or the error page (D33) keeps its status. Umbraco also renders its configured 404 page (the last-chance content finder / `Error404Collection`) with status 404 in the same request, without re-execution. (owner delegated to Umbraco parity, 2026-11-27, Phase 11a) | ZA-164 |
| D42 | **A redirect with a domain applies only on that domain; one without applies on every host; for the same address the one for the request's domain wins.** The domain is matched by the rule content routing uses (same host; a domain's path, as in `example.com/fr`, on whole segments), and the From URL stays the whole path. Exact rules are still tried before regular expressions, and within each the ones for a domain come first. The loop check counts only rules that can fire on the same requests. Umbraco's redirect URL management keeps each redirect with a content item's culture and domain (its root), so a redirect is never global; ZauberCMS keeps "any domain" because a single-site install has no domains and its redirects must keep working. (owner delegated to Umbraco parity, 2026-11-27, Phase 11a) | ZA-165, ZA-166 |
| D43 | **The .NET analysers run at the .NET 10 rule set with the Recommended rules of five categories as warnings, and warnings are errors.** `AnalysisLevel` is pinned to 11.0 (D501; it was 10.0 so a newer SDK added no warnings by itself) and `AnalysisMode` is Recommended for Globalization, Performance, Reliability, Security and Usage; Design and Naming stay at the default, because their rules rename or reshape public API, which the v5 clean-up (11f) settles. Every project has `TreatWarningsAsErrors`, except for vulnerability advisories (NU1901–NU1904): a new advisory is not caused by the change being built, so it stays a warning locally and CI's scan fails on it. Rules turned down are in `.editorconfig`, each with its reason (logging-delegate rules CA1848/CA1873 are suggestions; two test-only rules are off; migrations count as generated code). The code-style analysers (`EnforceCodeStyleInBuild`) are not on: the style rules are IDE suggestions, so no file is reformatted for them. Recommended for every category gave about 740 hits, most of them test-method names (CA1707), log calls and public names. Umbraco's repository has the same pieces (`Directory.Build.props`, central package management, `.editorconfig`, an SDK pin that rolls forward to the latest feature band) and works down a list of warnings; ZauberCMS starts at zero, so it keeps zero by making them errors. (owner delegated, 2026-11-27, Phase 11b) | ZA-131 |
| D44 | **One version is built from one commit, and its tag is pushed before any package.** The publish job reserves the version by pushing its tag `vX.Y.Z` first, then builds and pushes the five packages in dependency order (Core, Components, Routing, ZauberCMS, Template). A later failure never lets the next commit reuse the version: that commit finds the tag and gets the next one; a rerun of the same commit finds its tag at HEAD and publishes the same code again, skipping the packages already pushed (a first run fails on a package version that exists). The version: `<Version>` in `Directory.Build.props` is published as written when it is above the latest stable tag; at or below it, the patch of that tag is counted up (as before); a prerelease (`X.Y.Z-label`) is published once, as written, and must be bumped before the next push. Commits that change only documentation do not run CI, so they do not publish. Umbraco publishes from a release tag a release manager creates, its version from the repository (Nerdbank.GitVersioning); ZauberCMS keeps publishing on a push to `main-static`, with the tag taken first so that a tag always names the one commit its packages came from. (owner delegated, 2026-11-27, Phase 11b) | ZA-089, ZA-109 |
| D45 | **The packages carry the repository's `ReadMe.md` as their readme, the ZauberCMS logo as their icon, Source Link and a symbol package; each lists only the packages its project references do not bring.** One readme for all five packages (it already was the template's), so there is one text to keep right and it is the one GitHub shows; the icon is the logo the template package already had, no new artwork. A readme is fixed per package version on nuget.org, so a commit that changes only `ReadMe.md` still runs no CI and publishes nothing (`paths-ignore` keeps it): the next release carries the text, and no version is spent on something no site runs. The PDBs go into `.snupkg` symbol packages for nuget.org's symbol server, with Source Link (part of the .NET SDK) pointing at the commit on GitHub and untracked (generated) sources embedded; CI builds set `ContinuousIntegrationBuild` so the PDBs hold no build-machine paths, local builds keep local paths for the debugger. Dependencies: Components, Routing and ZauberCMS stop repeating what Core brings; a site resolves the same packages at the same versions (central package management), and a package comes into the graph in one place. Umbraco's `Directory.Build.props` sets the icon, Source Link (`PublishRepositoryUrl`) and `snupkg` symbol packages for all its packages the same way; ZauberCMS adds the readme, because its nuget.org pages had no description beyond one line. (owner delegated, 2026-11-27, Phase 11c) | ZA-119 |
| D46 | **The template smoke test is a script in the repository (`tests/template-smoke.ps1`) that CI runs in the build job on every push, so a template or package that does not make a working site is never published.** It builds the packages at a throw-away version into a local feed, installs the template in a private template-engine hive, makes a site with `dotnet new zaubercms`, publishes and starts it, goes through the installer over HTTP and checks the pages, `blazor.web.js` and every admin script and style. It is not an xUnit test: it needs nuget.org and builds the packages, and the test suite has no network (Standards §9). PowerShell, like `release.ps1` and `migrations.ps1`, and written for Windows PowerShell 5.1 and PowerShell 7 (CI's runner). On CI it adds the time of a second package build and a site restore (the whole script took 54 seconds in a Linux SDK container with an empty NuGet cache). Umbraco's pipeline also makes a site from the template package it has just built and runs its acceptance tests against it. (owner delegated, 2026-11-27, Phase 11c) | ZA-094, ZA-123, Phase 2 |
| D47 | **A site made from the template keeps out of git what it writes while it runs: the SQLite file, uploaded media, the resize cache and the logs, besides build output; its launch profiles are `https` and `http`.** The database and media of a live site are backed up with the server, not committed, and a cloned site starts at the installer; a site that wants its media in git removes the line. Profiles are named as in `dotnet new blazor` (they were "Umbraco.Web.UI"). Umbraco's template `.gitignore` leaves out the same: `umbraco/Data` (its SQLite database and temp files), `umbraco/Logs` and `wwwroot/media`. (owner delegated, 2026-11-27, Phase 11c) | ZA-123 |
| D48 | **A `Zauber` setting whose wrong value would fail at the first request that needs it stops the site at start-up, naming the setting, the value and what would be valid; one whose wrong value only does nothing is a warning at every start.** Failing: a `Zauber:Plugins:*` provider name that discovery does not find (it threw `KeyNotFoundException` when media or email was first used; a blank one is still "no provider") and an `AdminDefaultLanguage` that is not a culture (it already failed at start-up, without the setting's name). Warnings: a `SiteUrl` that is not an http(s) address (ignored, so email links come from the Host header), a `NotFoundComponent`/`StarterComponent`/`MissingView`/`Identity:AccountLayout` that is not found (nothing is shown); these do not fail because a site running today with one of them must still start after the update. `IValidateOptions<ZauberSettings>` with `ValidateOnStart`, and `AddZauberCms(app)` reads the settings first, so the error comes before anything is served; the shipped defaults, the three `appsettings.json` files and empty database settings (D24) pass with no warning. What the bootstrap finds before logging exists (types that cannot load, a bootstrap extension without a parameterless constructor, a non-public extension type) is collected and logged by `AddZauberCms(app)` (category `ZauberCMS.Startup`). Umbraco validates its settings the same way, with `IValidateOptions` validators for its settings classes, so a bad value stops the boot with an `OptionsValidationException`; its type finder logs the types it cannot load and goes on. (owner delegated, 2026-11-27, Phase 11d) | ZA-120, D24 |
| D49 | **A list in configuration replaces the setting's default list; without the key the default stays.** The configuration binder adds what it reads to a list that already has items, so `ImageResize:ContentRoots` had each shipped root twice and a site could never drop a default. After binding, `ZauberSettingsBinding` sets every list the section names to the configured list (dictionaries stay merged, as their keys are meant to add up); a test fails for any list setting with a default that is not replaced. `new ZauberSettings()` keeps its defaults, so no code that reads them changes. An empty JSON list (`[]`) keeps the default (it reaches the binder as no list); to resize no images, set `ImageResize:EnableMiddleware` to false. ASP.NET's options pattern has no switch for this (the binder appending is by design); Umbraco's settings classes also start collections from defaults and bind over them, so there a site's values are added to its defaults. (owner delegated, 2026-11-27, Phase 11d) | ZA-167 |
| D50 | **DI registrations nothing in ZauberCMS uses are removed; public types and members that are left over are `[Obsolete]` for removal in a later major.** Removed: the scoped `HttpClient` (its base address was the request's own, from the Host header, and it failed outside a request; an injected `HttpClient` is now the framework's default client from `AddHttpClient`), the `IUserEmailStore<User>` registration (`UserManager` uses the Entity Framework store, which is its email store) and the second `SignInManager<User>` registration (`AddSignInManager<ZauberSignInManager>()`). Obsolete: `IdentityUserAccessor` (still registered, so a site that injects it keeps working; `ICurrentUserAccessor` replaces it, D27), `UserEmailStore`, `ContentNavGroup.Actions` (never read). Umbraco registers no bare `HttpClient` for sites either; it uses `IHttpClientFactory`. (owner delegated, 2026-11-27, Phase 11d) | ZA-121, D18 |
| D51 | **ZauberCMS.Core has no UI library: a contract that takes a Radzen or modal type lives in ZauberCMS.Components, under the namespace it had in Core.** Moved: `IContentProperty` (its `ModalService` is the modal's `IModalService`), `ISectionNavGroupAction` (Radzen's `MenuItemEventArgs`/`ContextMenuService`), the extensions `DialogExtensions`, `NotificationServiceExtensions`, `TreeExtensions` and `PropertyExtensions.GetPropertySettings(this IContentProperty)` (now `ContentPropertyExtensions`), the services `ValidateService<T>` and `MediaValidationService` (Radzen notifications), and the vendored Blazored.Modal source (`Blazored.Modal*` namespaces kept). The folders `ZauberCMS.Components/Core/` and `Modal/` hold them. Their services are registered by an internal start-up plugin in Components (`AdminUiStartup`), found by the bootstrap like any `IStartupPlugin`, so a site calls nothing new. Core drops its Radzen package; it keeps Razor component support for the installer's pages and ZauberCMS.RTE for rendering rich text. Keeping the namespaces means a site's or plugin's source keeps compiling once it references Components (the `ZauberCMS` package does); it is a binary break (the assembly changed), which v5 allows (D18). No implementation moved or was renamed, so no stored type name changes (rule 2). Umbraco does the same: Umbraco.Core holds no back-office UI types (property editor UIs and dashboards are in the back-office packages), and a package with back-office UI references those. Splitting `IContentProperty` into a Core half and a UI half was not done: Core has no use for an editor without its UI, and two interfaces would break every editor's source instead of none. (owner delegated, 2026-11-27, Phase 11e) | ZA-091, D18 |
| D52 | **ZauberCMS renders pages only through Blazor (`EntryPage`); the never-mapped MVC rendering path is removed, not made obsolete.** Removed: `IContentFinder`, `ContentFinderPipeline`, `DefaultContentFinder`, `ZauberRouteValueTransformer`, `ZauberCMS.Core.Rendering` (`ZauberViewPage<T>`, `IZauberViewPage`, `ZauberPageViewModel`), `HtmlHelperExtensions`, `RenderExtensions`, Routing's `Views/` (the `ZauberRender` views, the `RenderBlocks` and `BootstrapPager` view components) and `IContentBlockView.RenderMode` (an MVC enum only that path read). Nothing ever ran them: the routes were commented out, `IContentFinder` was never in the discovery list or the docs as an extension point, so a site that implemented it had code that never ran. `[Obsolete]` would have kept MVC types in Core's public contracts for the whole v5 line for no working feature. `AddControllersWithViews` became `AddControllers` (only `AuthController` is MVC), so what the view services brought and live code uses is registered by itself: `IMemoryCache` and a memory `IDistributedCache` (Redis's stays when configured); the sign-out POST checks its antiforgery token itself (`[ValidateAntiForgeryToken]` needs the view services and failed with 500 without them). A site with its own MVC views calls `AddControllersWithViews()`. Umbraco finds pages with a content-finder pipeline (`IContentFinder`, `IContentLastChanceFinder`) that sites extend; ZauberCMS has none working, and adding one is a feature for the owner to decide (Phase 11e question). (owner delegated, 2026-11-27, Phase 11e) | ZA-090, D18 |
| D53 | **A type is public only when a site or plugin needs it; what is public is pinned by a test.** Public: discovery interfaces and every type discovery finds (the built-in ones too: discovery sees exported types only), every type a database or setting stores by full name, service interfaces with their default implementations and the types `AddZauberCms` registers for a site to resolve, replace or decorate, parameters, models, results, enums, settings, the DbContexts, extension methods (the `MapTo` copiers included: the admin's `ContentEditor` uses one), Razor components, anything in a public signature, and any type another ZauberCMS package uses. Internal: EF entity mappings, migrations (`migrations.ps1` rewrites EF's `public` on a new one) and the design-time factories, the middleware `AddZauberCms` wires, hosted services, circuit handlers and start-up plugins ZauberCMS adds for itself, endpoint mapping the bootstrap calls, and plumbing (`AssemblyManager`, its unused public mutable caches removed). Leftover public types nobody uses are `[Obsolete]` (D50), not removed. `InternalsVisibleTo` only for the test projects: the packages use each other through public API, so a site that updates one package never meets a missing internal of another (so `CultureMiddleware` stays public, EntryPage calls its `GetEntryModel`). `PublicApiTests` pins the public types in `Snapshots/PublicTypes.txt`; the rule is in [Standards.md](Standards.md) §1. Umbraco keeps its service implementations, notification handlers and composers public so sites subclass, decorate and replace them, and keeps infrastructure (EF/NPoco mappings, migrations plumbing, middleware internals) out of its supported API; ZauberCMS does the same: extending and updating win over a smaller surface (core principle). Core went from 429 to 375 public types, Components from 278 to 274 (most of what is left is parameters, models and Razor components, which are API by nature). (owner delegated, 2026-11-27, Phase 11f) | ZA-092, D18, D50 |
| D54 | **API conventions settled for v5 and checked by a test** ([Standards.md](Standards.md) §11). Recycle-bin flags are `IncludeDeleted` (also recycled) and `OnlyDeleted` (only recycled), `bool`, `false` by default, the shape `IncludeUnpublished`/`OnlyUnpublished` already had; `QueryContentParameters.IsDeleted` (`bool?`, the only tri-state) stays as an `[Obsolete]` alias that maps onto them, so what a query returns by default and for every old value is unchanged. `Cached` defaults are kept as they are (changing one changes what callers get) under a written rule: `false` on entity Get/Query parameters, `true` only on the small per-request lookups that are cleared on every write of their type; a test pins each. A public method takes its token last as `CancellationToken cancellationToken = default`, never `CancellationToken?` (`AuditExtensions.AddAudit` changed); `IContentService.ExportContentTypeAsync`/`ImportContentTypeAsync` gained one; `SaveChangesAndLog` and `IQueryModel.ExecuteQuery` got the default; exceptions: framework-fixed signatures, `ICacheService` (its load closes over the caller's token), and the token overload of `ISeoCheck.Check`, which keeps a token-less one. Discovery interfaces are not moved: Umbraco keeps its by feature, and moving `ISeoCheck` (in `Seo.Models`), `IStorageProvider` or `ITreeContextMenu` would break every plugin's `using` to buy neatness; the convention for new ones is `ZauberCMS.Core.<Feature>.Interfaces`. (owner delegated, 2026-11-27, Phase 11f) | ZA-124, D18 |
| D55 | **A site decides which page an address shows when no page has its URL, with content finders** (owner, 2026-11-27: build it; the design delegated, Umbraco's way). `IContentFinder` (`ZauberCMS.Core.Content.Interfaces`) is a discovery interface: finders are found like the other extension points (no registration), built for each lookup with constructor injection, and run by `SortOrder` (then type name) inside `IContentService.GetContentFromRequestAsync`, after the URL lookup finds no live page (the home page too) and before the not-found page (D41). The first result wins; null asks the next. A result names the page by id (or a `Content`) with an optional `LanguageIsoCode` and `RouteValues`; ZauberCMS loads the page again under the live rule (published, not recycled, not a block; internal redirect followed; the usual includes), so a finder can never serve an unpublished or recycled page: the next finder is asked instead. The route values reach the view through `EntryModel.RouteValues`, and `EntryPage` cascades the `EntryModel` to the view and layout. A finder that throws, or whose constructor throws, is logged as an error and passed over. The finder's answer is not cached (it caches its own search); the page it names is, under the Content prefix, as for a URL. The name is the one D52 removed: it is Umbraco's, and the old interface never ran, so a class written for it fails to compile instead of starting to run. Umbraco has `IContentFinder.TryFindContent(IPublishedRequestBuilder)` in an ordered `ContentFinderCollection` that composers edit (append, insert before), and `IContentLastChanceFinder` for 404s. ZauberCMS orders by a property because it discovers instead of composing (core principle: no manual registration; it ships no finder a site would need to remove); its last chance is `Zauber:NotFoundComponent`; and a finder names a page instead of setting one on the request, so the live rule is applied once by ZauberCMS, not by every finder. In the service, not a middleware: the request's culture (`CultureMiddleware`), `EntryPage`'s fallback and the language of interactive components (`ContentCultureCircuitHandler`) all ask the service, so they agree. (owner, 2026-11-27, Phase 11g) | Phase 11g, D41, D52 |
| D56 | **The very large services are split by concern into partial-class files; their types, constructors and members stay as they are.** `ContentService` (2877 lines in one file) is one `public partial class` in eleven files: the main file (constructor, get and query, 420 lines) and `.Save` (staging, drafts, versions, URLs, roles, values), `.Tree` (a page with its blocks), `.Delete` (recycle, restore, delete, orphans), `.Copy`, `.Routing` (the URL lookup and content finders, D55), `.ContentTypes`, `.Domains` (domains and page languages), `.ImportExport`, `.Access`, `.Trees`; none is over 760 lines. `MembershipService` (1248) became `public partial class` in three: users (552), `.Roles` (224), `.Account` (sign-in, registration, external sign-in, confirmation and passwords, 537). Separate internal services were set aside: they would change the constructors (a site that subclasses `ContentService` or builds it in a decorator calls them), move code that shares the private helpers into new types, and buy only a smaller class, which the files already give. Umbraco splits its `ContentService` by concern into several public services (`IContentService`, `IContentTypeService`, `IDomainService`, `IEntityService`, …); splitting `IContentService` the same way would break every site that injects it, for v5 with no gain the files do not already give. A test pins the shape (public, not sealed, one constructor, every interface method). (owner delegated, 2026-11-27, Phase 11g) | ZA-125, D18 |
| D57 | **`Content.Url` is the page's stored URL and is no longer obsolete; the `Url()` extension, which only returned it, is the obsolete one, and the column stays.** The property was `[Obsolete]` (pointing at `Url()`) and hidden from IntelliSense, yet it is the value EF maps, the front-end lookup compares, the save makes unique and the drafts, versions and exports carry, so every writer needed a pragma (16) and there was no exit: removing it would need a settable replacement under another name (every importer and starter kit changes, and the drafts' and versions' JSON would need its old name mapped) for no gain. Now readers and writers use `Content.Url` (`blog/my-post`, lower case, no slashes round it), a link is `ContentUrl.SiteRelative(content)` (`/blog/my-post`), and `Url()` is `[Obsolete]` with that message, for removal in a later major. No schema change and no migration: the column's name, meaning and data are unchanged. Umbraco keeps the stored segment (`UrlSegment`) apart from the computed link (`Url()` through `IPublishedUrlProvider`); ZauberCMS stores the whole relative URL, so its stored value and its link differ only by the leading slash, which `ContentUrl.SiteRelative` adds. (owner delegated, 2026-11-27, Phase 11g) | ZA-125, D18 |
| D58 | **A custom content component is given the id of its page (`ICustomContentComponent.ContentId`), not the page.** `RenderCustomContent` passed the whole `Content` (values, type, parent, roles) as a parameter, which Blazor serialises into the HTML for a component with `@rendermode` (the sample contact form: 7046 characters of protected descriptor, 777 with the id) and sends back with the circuit. A small DTO was weighed: the useful fields differ per component and any copy goes stale, while the id is enough to load the page through `IContentService.GetContentAsync(new GetContentParameters { Id = ContentId, Cached = true })` (published and not recycled by default, and cached). The admin has no custom components (the picker only lists their names), so nothing in ZauberCMS needed the page. Breaking (D18): the interface's `Content` property is replaced by `Guid ContentId`; no `[Obsolete]` path, because the renderer can pass only parameters a component declares and keeping `Content` would keep the serialisation it exists to stop. Umbraco renders view components on the server and passes `IPublishedContent` in memory; for Blazor's interactive components Microsoft's guidance is small serialisable parameters. (owner delegated, 2026-11-27, Phase 11g) | ZA-126, D18 |
| D59 | **Services keep a scope per operation for their DbContext; `IDbContextFactory<T>` is not adopted, and the pattern is no longer listed as a deviation.** The scope's `IZauberDbContext` is the context of the provider the site uses now, picked when the scope first asks (`ZauberSetup.ActiveContextType`): the installer writes the database settings and the next scope uses them without a restart, and a site with no database (D24) starts without one. `IDbContextFactory<T>` is typed to one context class fixed at registration, so it would need a factory of ZauberCMS's own that picks the provider, which is what the scope does. Identity's stores (`UserManager`, `RoleManager`) resolved from the same scope share its context, so one transaction covers a user and its content (ZA-011); contexts made by a factory would not be shared. Umbraco works the same way: a unit of work is a scope (`ICoreScopeProvider.CreateCoreScope()`) that owns the database connection, and services do not hold a context. Standards.md §3 states it as the pattern; the deviation row is gone. (owner delegated, 2026-11-27, Phase 11g) | Standards.md, ZA-011, D24 |
| D60 | **MVC's view features are registered for controllers, without a Razor view engine** (owner, 2026-11-27: "Register them"). `AddZauberCms` calls `AddMvcCore().AddViews()` after `AddControllers()`, so `[ValidateAntiForgeryToken]`, `[AutoValidateAntiforgeryToken]` and `[IgnoreAntiforgeryToken]` on a site's or plugin's controller work as in 4.x (since 11e they answered 500: their filters are view services); TempData, view components and HTML helpers come with them. The Razor view engine, tag helpers and the removed MVC rendering path (D52) stay out; a site with `.cshtml` views calls `AddControllersWithViews()`. `AuthController` keeps its own `IAntiforgery` check. Umbraco registers full MVC with views; ZauberCMS renders through Blazor, so it adds only what controllers need. | ZA-185 |
| D61 | **Each background job has an on/off switch under `Zauber:Jobs`, on by default** (owner, 2026-11-27: "Zauber:Jobs setting"). `Zauber:Jobs:DailyCleanup` (the daily job: audit rows, orphaned related-content links, page versions) and `Zauber:Jobs:SitemapGenerator` (the sitemap files); those are the only hosted jobs (the Redis cache-clear listener is plumbing every server needs, and the admin culture handler is a circuit handler, not a job). The job reads the switch from `IOptions<ZauberSettings>` when it starts (so code-set options work too) and, when off, logs one line and returns; it is still registered and stays internal. A web farm keeps `DailyCleanup` on one server; `SitemapGenerator` stays on wherever the sitemap file is served. Umbraco runs scheduled work only on its "scheduling publisher" server (server role, detected or set in config); ZauberCMS has no server roles, so the switch is per job and set by config. A new hosted job gets its own switch (a test lists them). | ZA-198 |
| D62 | **Work that must only follow a stored change runs in a new after-commit hook, `IAfterEntityCommit<T>`; `IAfterEntitySave<T>` keeps running inside the transaction.** `IAfterEntityCommit<T>` (`ZauberCMS.Core.Shared.Interfaces`, discovered like the other save hooks, constructor DI, `SortOrder`) has `Task AfterCommitAsync(entity, state, cancellationToken)` and gets every row the change wrote, each with the state it was saved in. It runs right after the save when no transaction is open, and when the caller's EF transaction commits otherwise; a rollback, a failed commit or a transaction disposed without a commit drops it. The commit is seen by an EF Core transaction interceptor the three ZauberCMS DbContexts add (a site's own context without it gets the hooks at the save, with a warning; an ambient `TransactionScope` is not seen). It cannot veto; an exception is logged and the other hooks still run, since the change is stored. Umbraco does the same: its "-ed" notifications (`ContentSavedNotification`, `MediaDeletedNotification`) are raised when the scope completes, and its file deletes run there. Why a new interface and not a changed one: `IAfterEntitySave<T>`'s contract (inside the transaction, can ask for a second save) is relied on by sites, and the two moments are both real needs (write more in the change / act once it is stored); a flag on the old interface would be a breaking change for every implementation. Async, because after-commit work is I/O. (owner delegated to Umbraco parity, Phase 10f-1) | ZA-163 |
| D63 | **The resized copies of an image are kept in a folder per image, and a permanent delete removes them.** ImageResize names a copy by a hash of the image's path, the size and the original's date and length, which can't be traced back, and offers no way to remove one image's copies; it does let the cache be replaced. ZauberCMS gives the resizer (`IImageResizerService`) a cache (`ResizedImageCache`, internal) that wraps the registered `IImageCache` and puts each copy in `{CacheRoot}/{shards}/{hash of the image's path}/`; reading, writing, the size limit and the start-up prune stay ImageResize's (the registered `IImageCache` is unchanged, so its prune still runs). `DiskStorageProvider.DeleteFile` removes that folder after the file, and `SaveFile` over a file of the same name removes the old copies. Rejected: clearing the whole cache on every purge (every image on the site would be resized again after each emptied bin), and changing the ImageResize package (another product's release). Umbraco keeps its ImageSharp cache outside the web root and leaves crops of deleted media until `CacheMaxAge` (a year); a delete for good (GDPR) asks for more, so ZauberCMS removes them. Copies on other servers of a web farm with a cache per server stay (they are never served through a resize URL again, the original being gone). (owner delegated, Phase 10f-1) | ZA-155 |
| D64 | **A front-end address is matched to a domain on its path below the site's path base, the same way everywhere, and the URL → page lookup is cached on that domain, the normalised slug and the flags.** The middlewares, `EntryPage` and a front-end circuit all match `example.com/fr` against the path without `PathBase` (components build the address with `NavigationManager.GetContentRequestUrl()`, public in `ZauberCMS.Core.Extensions`), so under `/site` the address `/site/fr/about` is on `example.com/fr` on every side; the stored domain needs no path base in it and keeps working when the site moves to another one. The lookup's cache key is what decides the answer: the matched domain's id (none: every host on no domain, which all share one entry), the slug in the stored form and `IsRootContent`/`IncludeChildren`/`IgnoreInternalRedirect`; the host, port, query string and spelling of the path are not in it, so an arbitrary Host header or a new spelling never makes a new entry, and only found pages are kept. Umbraco does the same: `UriUtility.UriToUmbraco` takes the application's virtual path off the request address before routing, its domains are matched on that address, and its published-content route cache is keyed on the domain's root and the path (`{root id}/{path}`), not the host. (owner delegated, Phase 10f-2) | ZA-187, ZA-190, D42 |
| D65 | **Every saved redirect is honoured: the compiled list holds all of them.** `RedirectMiddleware` loaded the newest 5000 (`QueryRedirectsParameters.Amount`'s default) and ignored the rest without a word. It now loads every row once into its compiled list (cleared by any redirect save, as before). Umbraco honours every redirect by looking the address up in its redirect table on each request (`IRedirectUrlService.GetMostRecentRedirectUrl`, by a hash of the route); ZauberCMS keeps the compiled list, because regex redirects and the domain rule (D42) need the whole list, and a query per request would cost every page a round trip and need a case-insensitive index on three providers (a migration). The list is what editors saved, not what visitors send, so its size is the site's own. Rejected: logging when the cap is hit (the redirects would still be ignored). The default of `Amount` (5000) stays for other callers. (owner delegated, Phase 10f-2) | ZA-189 |
| D66 | **A role's sections are stored on the role; a user opens the sections of all their roles; Admin opens every section.** The aliases (`ISection.Alias`) are a list in the role's `ExtendedData` (`AllowedSections`, read and written with `RoleExtensions.GetAllowedSections`/`SetAllowedSections`), saved with the role by `SaveRoleAsync`: no table, no column, no migration (rule 1), and a site's code reads and sets them like any role data. They are ticked on the role's page in Users, which lists every discovered section, plugins' included (no registration). `Admin` has no list: it opens every section, including ones a plugin adds later. A plugin section is in no other role until an administrator ticks it. The decision is a new replaceable service, `IBackOfficeAccessService` (Core, `Sections`), which caches the role → sections list per server under the `Role` prefix (every role save and delete clears it, Redis carries the clear) and takes a user's roles from their sign-in for the pages and the navigation, as every role check does (a renamed or removed role reaches an open session when its sign-in is renewed: five minutes for page requests, the next full load for an open admin tab); the checks that could give access read the roles as stored (D68). Rejected: role claims (`ZauberRoleClaims` rows): Identity's place for a role's permissions, but a second save path beside the role editor's, and nothing else in ZauberCMS uses them. Umbraco stores a user group's allowed sections with the group (`umbracoUserGroup2App`), a user's sections are the union of their groups', and the Administrators group has every section; the role is ZauberCMS's user group. (owner delegated to Umbraco parity, 2026-11-28, Phase 10g) | D38, ZA-140 |
| D67 | **Pages, endpoints and the navigation are gated by section, with an `[Authorize]` attribute whose policy is built from its name.** `[AuthorizeSection("Alias", …)]` (Core, `Sections.Authorization`) is an `AuthorizeAttribute` with the policy `SectionPolicies.ForSections(...)`; ZauberCMS's policy provider (`SectionAuthorizationPolicyProvider`, ASP.NET's default plus these names) builds it on first use, so a plugin section needs no policy registration; with no alias it asks for any section (`SectionPolicies.BackOffice`); the request pipeline, Blazor's `AuthorizeRouteView` and controllers all honour it. The pages of each `Components/Admin/<Section>/` folder carry their section (that folder's `_Imports.razor`; the root `[Authorize(Roles = Admin)]` is gone), the SEO pages carry Settings. A page under `/admin` that declares no authorisation is for the users of the section whose `IndexUrl` its address is under (longest match on whole segments), else administrators only, as before: a plugin's pages under its section's address work for its users with no change. `/admin` sends each user to their first section (a redirect in `AdminAccessMiddleware`; `AdminIndex` in a circuit), signing in without a return address sends anyone with a section to the admin, a refused signed-in user gets an access-denied page (`/account/accessdenied`, the cookie's default address, status 403; there was none, so a refused member got the not-found page), the top navigation lists the user's sections only, and a nav item, nav group action, dashboard or tree context menu whose type carries `[Authorize]` is hidden from users who do not pass it (the last three since the phase's audit, ZA-209). Recycled and role-restricted media files are served to whoever may open Media (they were Admin-only). Rejected: a hand-kept list of page → section (the URL rule and the attribute need nothing kept), and `IAuthorizationRequirementData` on the attribute (Blazor's router reads only `IAuthorizeData`). Umbraco does the same: its Management API controllers carry section policies (`[Authorize(Policy = AuthorizationPolicies.SectionAccessContent)]`), a plugin's controller declares one, the back office shows only the user's sections and opens the first. (owner delegated to Umbraco parity, 2026-11-28, Phase 10g) | D38 |
| D68 | **Someone who manages users and roles cannot give anybody more than they have; the `Admin` role cannot be renamed or deleted.** A user who may open Users but is not an administrator cannot change, delete, set the password of, or change the roles of an administrator, or of a user who opens a section they cannot (setting that user's password would hand them the section; found by the phase's audit, ZA-203); gives only roles they are in, never `Admin` (taking a role away is allowed); opens and saves only roles they are in, never `Admin`, and adds to a role only sections they can open; can make a new role with those sections, and is then put in it, as Umbraco puts the maker of a user group in it (so they can go on managing it; it widens nothing). The user and role pages ask `IBackOfficeAccessService` (`CanEditUserAsync`, `CanSetUserRolesAsync`, `CanEditRoleAsync`, `CanSaveRoleAsync`, `CanDeleteRoleAsync`) before each change and say why when it refuses; these checks read the editor's roles as stored, not their sign-in's, so someone whose role was just taken away cannot give it back from an open session (ZA-205); the roles dialog and the role's section boxes disable what cannot be given. The services stay unchecked (D27). Nobody, an administrator included, renames or deletes `Admin`: `IMembershipService` refuses, as it refuses removing the last administrator, because every admin check compares that name; nor deletes a role that pages or media are restricted to, which would open them to everyone (ZA-202). Umbraco's `UserEditorAuthorizationHelper` and user-group authorisation do the same: a non-admin cannot save an administrator, assign a group they are not in, change a group they are not in or the administrators' group, or add a section they do not have; Umbraco's administrators group cannot be deleted. (owner delegated to Umbraco parity, 2026-11-28, Phase 10g) | D38, D27 |
| D69 | **The `Editor` role (Content and Media) is seeded once per database, and only when no role of that name exists.** `SeedEditorRole` (an `ISeedData`) creates it and writes a `GlobalData` marker (`ZauberEditorRoleSeeded`), so a site that deletes or renames it does not get it back at the next start; a role named `Editor` that a site already has (it may be a role for front-end members) is left untouched, so an upgrade gives nobody access to the admin. New sites have it before the installer runs; upgraded sites get it, empty, at their first start. Umbraco creates its default user groups (Administrators, Editors, Writers, Translators, Sensitive data) when it installs, and an upgrade migration adds a new one once. Only `Editor` is seeded (D38). (owner delegated to Umbraco parity, 2026-11-28, Phase 10g) | D38 |
| D70 | **Global Settings stay administrators-only, whoever else may open Settings; a user edits their own account in Users only when they may open Users.** The global settings decide who gets in (admin email addresses, which promote an address's owner to administrator, the admin IP list, registration), what may be uploaded, and hold the API keys: anyone who could change them could make themselves an administrator. The page and its nav item carry `[Authorize(Roles = Admin)]`; the Settings index no longer sends non-administrators there; the rest of Settings (languages, dictionary, audit log, SEO) follows the section. The profile menu's "Edit" opens the user's page in Users, so it shows only to users who may open Users. Umbraco keeps these settings in configuration (`appsettings.json`: `Security`, `Content:DisallowedUploadFiles`), out of the Settings section's reach; it has a current-user panel for one's own profile, which ZauberCMS has not built (a user without Users changes their password through "Forgot your password"). (owner delegated to Umbraco parity, 2026-11-28, Phase 10g) *Changed by D72 (Phase 10g-2): every back-office user now changes their own name, email address and password in "Your account" from the profile menu; the user's page in Users is still for those who may open Users, and Global Settings stay administrators-only.* | D38 |
| D71 | **The role every registration gets opens no section of the admin.** `Zauber:NewUserStartingRole` (default `Member`) is given to whoever registers or first signs in externally, so sections on it would let anyone with an email address into the admin: `BackOfficeAccessService` leaves it out of every user's sections, whatever is stored on it, and saving sections on it is refused, for administrators too, with the reason on its role page (which shows a note instead of the boxes). A site that wants registrants in the admin gives them another role afterwards. Nothing changes on upgrade (no role had sections before D38); a new site whose starting role is `Editor` gets the seeded `Editor` with no effect until it changes the setting. Found by the phase's audit (ZA-206). Umbraco keeps members (who register) and back-office users apart, so a registration can never reach the back office; ZauberCMS has one user table, so it keeps the registration role out of the back office instead. (owner delegated to Umbraco parity, 2026-11-28, Phase 10g) | D38, D23 |
| D72 | **Every back-office user changes their own name, email address and password in "Your account", a side panel from the profile menu, and nothing else of their account there.** The name changes at once (checked as any user name; the security stamp is kept, so no session ends: users sign in with their email address, and a sign-in shows the new name once it is renewed). The address needs the current password and moves only when the link sent to the new address is opened (ASP.NET Identity's change-email token, through the existing confirmation page); until then the old address signs in; opening it ends the user's other sessions, and the confirmation page renews the sign-in of that same user in that browser; one link per account per minute on each server, and only the newest works (a link for an address the user then replaced, mistyped say, is refused, so its reader cannot take the account); whether the new address belongs to another account is not said (that would tell a user who has an account), the link is refused when it is opened; a confirmed address on the admin list does not promote (D22). The password needs the current one, then the new one twice and the site's password rules; a wrong current password counts towards the lockout as at sign-in (six lock the account for five minutes); the new security stamp ends the other sessions, and this browser's sign-in is renewed through the refresh endpoint (a full load, so the panel says to save first). Each change writes an audit row (never the address). The panel acts only on whoever is signed in, read from the sign-in for each change and never taken from a parameter: that is the access check (D27); roles, sections and profile properties stay on the user's page in Users (D68), which the panel opens for users who may open Users; there, on their own page, the address box is read-only and "Change Password" opens the panel, so the current password is asked whoever changes their own (Umbraco asks for the old password when a user changes their own in the user editor too). The service side, `IMembershipService.ChangeUserNameAsync`, `ChangePasswordAsync` and `RequestEmailChangeAsync`, checks no access, as every service (D27). Umbraco's current-user panel (the avatar) gives every back-office user Change password (the current password asked; an administrator resetting another user's is not), Log out, two-factor and external logins, and Edit (their user in the Users section) only to users who have that section; name and email are changed there, at once and without a confirmation. ZauberCMS adds name and email to the panel because ZP-001 asked for them for users without Users, and because it is the session's owner, not a user manager, who changes the address, the address is confirmed by link and needs the current password, so a stolen session cannot move the account to an address of its own and reset the password from there (re-authentication for sensitive changes, as OWASP advises). Not built: avatar, a language per user, two-factor and external-login management (separate features in Umbraco). (owner delegated to Umbraco parity, 2026-11-28, Phase 10g-2) *Added by D180 (Phase 10k): the admin language is in "Your account" too.* | ZP-001, D70, D27, D68, D180 |
| D73 | **API keys are referred to by name; the admin never shows a key's value once it is saved; a site can keep its keys in configuration.** `IApiKeyService` (Core, `Settings`, scoped, replaceable) lists the names and gives a value on the server where it is used: `Zauber:ApiKeys:<name>` from configuration (appsettings, environment variables, user secrets, a key vault; read again, as it had been read by nothing since the keys moved to Global Settings in 2024, ZA-216) wins over a key of the same name in Global Settings, and an empty value is ignored (the shipped `appsettings.json` has an empty `TinyMCE`). The API Key Picker and TinyMCE's settings store the key's name, not its value; `GetPickedApiKeyAsync` reads a value stored before v5 (the key itself) as it is, and the picker shows such a value as its key's name and stores the name the next time the page or the settings are saved. No data migration: the values live in pages, drafts, versions and block snapshots on three providers, as in D30. Global Settings lists the names; each value box starts empty (an empty box keeps the saved value, a typed one replaces it), and the names configuration sets are listed. A key that a script in the browser needs (TinyMCE's cloud key, the Maps JavaScript key) still reaches the browser, as those providers intend; restrict it to the site's domains with the provider. Because TinyMCE sends whichever key its settings name to the browser, whoever may change content types can see any key's value through it, as they could before (the settings then held the value itself); keys that must stay on the server belong in a configuration section of the site's own, not in `Zauber:ApiKeys` or Global Settings, which are for keys editors and views pick by name. Pages and settings keep the name, so renaming or removing a key leaves them without it (the Global Settings page says so; the picker then says the saved key is not one of the site's keys). Umbraco keeps secrets in configuration (appsettings, environment variables, user secrets, Azure Key Vault) and its back office never shows them; it has no API-key store in the back office at all. ZauberCMS keeps the Global Settings keys (sites use them) but write-only, and reads configuration again so a site can keep its keys out of the database as Umbraco does. Rejected: encrypting the values in the database (the server needs the plain value anyway, and it adds a key-management dependency to every deployment), and a data migration of stored values. (owner delegated to Umbraco parity, 2026-11-28, Phase 10g-2) | ZA-214, ZA-216, D30 |
| D80 | **`GetContentFromRequestParameters.IgnoreInternalRedirect` is honoured: true returns the page at the address itself, false (the default, and every page request) the page its internal redirect shows.** The switch was read until a 2024 refactor of the lookup dropped it, and its one caller (a layout that loaded the root page with its children for the navigation while the root showed another page) went with it; it stayed in the cache key. Honoured rather than made obsolete: it costs one condition, nothing changes for a caller that does not set it, and it is the only way to look a page up by address, with the domain rule and the live rule, without following the redirect. It applies to the URL lookup and to a page a content finder names (D55); the two answers are cached apart; only a live page is returned either way. Umbraco makes the same split: its router (`PublishedRouter`) always follows `umbracoInternalRedirectId` when it routes a request, while its content cache's `GetByRoute`/`GetAtRoot` return the node at the route without following it, which is what navigation and site code use. (owner delegated to Umbraco parity, 2026-11-28, Phase 11h) | ZA-191, D55 |
| D81 | **Settings changed in code count wherever ZauberCMS uses them; only the ones that decide which services are registered come from configuration, and a change in code to those is a start-up warning.** `AddZauberCms(builder)` set ImageResize, Identity's password rules and confirmed-account sign-in, the login and register rate limits, the Redis address and Blazor's detailed errors from its own copy of the configuration, so a site's `Configure<ZauberSettings>`/`PostConfigure` changed `IOptions<ZauberSettings>` but not those. Each is now an internal `IConfigureOptions<T>` (detailed errors: `IPostConfigureOptions<T>`) over `IOptions<ZauberSettings>` (`Settings/OptionsFromZauberSettings.cs`), run when those options are first built; a site's own `Configure<IdentityOptions>` registered after `AddZauberCms` still runs after them and wins. Read while composing, from configuration: `DatabaseProvider` and `ConnectionString` (which DbContext is registered; the installer writes them to configuration, D19, D40) and whether `RedisConnectionString` is set (the Redis cache, the invalidation bus and its listener). `AddZauberCms(app)` compares those with the options: a database setting changed in code (the options differ from the configuration as it is then; the DbContexts read the configuration live, so a source added after `AddZauberCms(builder)` is used, ZA-231) is a warning that names the setting and shows no value (a connection string holds a password); Redis set after the services were registered, in code or by a configuration source added after `AddZauberCms(builder)`, is a warning, and Redis emptied that way while it was set stops the start (its services would have no address, D48). The template's `Program.cs` says to add configuration sources before `builder.AddZauberCms()`. Rejected: building a second service provider to read the options while composing (ASP0000, a parallel singleton container), and reading every setting from configuration only (a site that keeps secrets in a vault sets them in code). Umbraco does the same: its settings are read through `IOptions<T>` by `IConfigureOptions` classes (`ConfigureBackOfficeIdentityOptions` from its password and security settings, `ConfigureImageSharpMiddlewareOptions` from `ImagingSettings`), so `Configure<T>` in code works, and what it composes (the runtime mode, the database, ModelsBuilder's mode) it reads from `builder.Config`. (owner delegated to Umbraco parity, 2026-11-28, Phase 11h) | ZA-192, D48, D19 |
| D82 | **The stamped version is committed back on top of whatever `main-static` has by then; only this job's own earlier bumps are overridden, never a person's change or a higher version.** The publish jobs already ran one at a time (the `concurrency` group), so with two pushes in flight the second job's `pull --rebase` replayed its bump over the first job's bump of the same lines and conflicted, after its packages were out. Each attempt now fetches `main-static`; it commits nothing when that already has a higher version (a rerun of an older release); it only warns when a commit after the one built changed one of the three stamped files and is not one of this job's bumps (a person's version or edit: that commit's own run stamps it); otherwise it replays the bump with `rebase -X theirs` (where only bumps changed the lines, this version wins) and pushes, and a push that loses a race is tried again, five times at most. Rejected: dropping the commit-back and taking the version from the tags alone (the version rule already works from the tags, D44, but the repository's files would lag the releases: a change to the owner's release flow for a defect that the rebase fixes). Umbraco commits nothing back: Nerdbank.GitVersioning computes the version from `version.json` and the git height, and a release manager tags; ZauberCMS keeps its push-to-publish flow (D44) and makes the commit-back safe. (owner delegated to Umbraco parity, 2026-11-28, Phase 11h) | ZA-195, D44 |
| D83 | **A blank `Zauber:Plugins:StorageProvider` is a site that stores no files and a blank `EmailProvider` a site that sends no email; both start, and what needs one says which setting to set.** D48 kept blank as "no provider" (a site that runs with it must still start after the update), but an upload or an email then threw `NullReferenceException`. Storage: a warning at every start (a media section that cannot upload is almost never meant), and an upload or a permanent delete of a file is refused with a message that names the setting (`ProviderService.NoStorageProviderMessage`: a failed `HandlerResult`, the upload dialog's error). Email: no start-up warning, since a site may send none; a send throws `InvalidOperationException` naming the setting (`NoEmailProviderMessage`), as the SMTP provider already does when `Zauber:Email:Smtp:Host` is empty (ZA-032), and the callers that log and carry on (forgot password, the set-password email, a resent confirmation) log that. New: `ProviderService.GetRequiredStorageProvider()`/`GetRequiredEmailProvider()`, which throw it; the nullable properties stay; a test fails on `StorageProvider!`/`EmailProvider!` anywhere in the packages. Umbraco runs without SMTP configured (`IEmailSender.CanSendRequiredEmail()` is false, a send is skipped with a log line, and the features that need email check it first); it has no setting for "no media storage" (its media file system is always there), so a blank one here is a warning, not a start-up failure. (owner delegated to Umbraco parity, 2026-11-28, Phase 11h) | ZA-196, D48, ZA-032 |
| D90 | **ZauberCMS's text is `.resx` files in `ZauberText` folders, layered over each other by assembly; a site, plugin or language pack translates or overrides keys with files of its own, and a missing key falls back to English.** `IStringLocalizer<ZauberText>` (`ZauberCMS.Core.Localization`; `ZauberText` is the one new public type) reads the `ZauberText/<Area>[.<culture>].resx` resources of every scanned assembly: neutral files from the assembly, a culture's from its satellite (`fr/MySite.resources.dll`). A key is looked up most specific culture first (`fr-CA`, `fr`, neutral) and at each step in the site's entry assembly, then the plugins in `AddZauberCms` order, then ZauberCMS's English (`ZauberTextCatalog`, internal; read once per assembly and culture). Discovery is the resource name (any resource with a `ZauberText` segment), so nothing is registered; a plugin brings its own area the same way; the localiser is registered with `TryAdd` and replaceable (texts kept in a database or JSON). A missing key shows as the key and is logged once. Umbraco does the same with XML: English language files per area in the core (`en.xml`, `en-us.xml`), packages add `lang/*.xml` files that add or override keys per culture, a site overrides in `config/lang/*.user.xml`, a missing key falls back to `en-US`. Rejected: plain .NET satellites for ZauberCMS's own resource names (a site cannot build `fr/ZauberCMS.Components.resources.dll`); replacing the global `IStringLocalizerFactory` (it would sit under a site's own localisation and libraries); loose JSON or XML files in a folder (no story for a NuGet plugin or language pack, a second format beside .NET's; a site can still plug one in by replacing the localiser). (owner delegated to Umbraco parity, Phase 10h-1) | D37, ZA-129 |
| D91 | **A key is `area_name`, one `.resx` file per area, the whole key as the entry's name.** `general_save`, `contextMenus_moveToRecycleBin`: the area is the file name with a lower-case first letter, the name is camelCase and says what the text means. The admin's areas follow its folders (Dashboards, Trees, ContextMenus, Content, …), each owned by one part of Phase 10h, so the parts never edit the same file; `General` is the shared vocabulary (buttons, labels, notification summaries), filled by 10h-1 and read by all. An area can have a file in Components (its screens) and one in Core (its messages): it is one area for a translator. Parameterised text is one key per sentence with numbered placeholders and a comment naming them. Umbraco's keys are `area_alias` (`general_save`, `buttons_save`, `speechBubbles_editContentSaved`) in areas of one file per language; ZauberCMS keeps its areas apart in files so the parts and translators can work on one area at a time, and writes the whole key so it is found by searching. (owner delegated, Phase 10h-1) | D37 |
| D92 | **Core localises its messages where it builds them; `HandlerResult` carries text, not keys.** `Microsoft.Extensions.Localization` is not a UI library, so Core uses it (AGENTS.md: Core has no Radzen or modal). A Core service, validator or check that builds text shown to a person takes `IStringLocalizer<ZauberText>` by constructor (its last parameter) and writes the text in the caller's culture (the admin's in a circuit), so `HandlerResult`, `ResultMessage` and every caller stay as they are; log and exception messages stay English. Core's keys are in Core's own files, since Core runs without Components'. A service's constructor gaining the parameter is a v5 change for its release notes (D18). Rejected: keys in `ResultMessage` localised by the UI (every place that shows a message would change, and API callers would get keys). Umbraco injects `ILocalizedTextService` where a message is made and localises with the current UI culture (`_localizedTextService.Localize("speechBubbles", "editContentSavedHeader")` in its controllers); ZauberCMS's services make the messages, so they localise. A notification's summary is the message type in the admin's language (`ShowNotifications(messages, L)`; it showed the enum name). (owner delegated to Umbraco parity, Phase 10h-1) | D37, D18 |
| D93 | **Radzen's own text goes through ZauberCMS's text: Radzen's key `X` is `radzen_X`.** Radzen 13 asks an `ILocalizer` for each of its built-in strings (data grid filter and pager, "No records to display.", date pickers, dialogs, upload); ZauberCMS registers one (`RadzenTextLocalizer`, internal, `TryAdd`) that answers from the same layers, so a translator translates Radzen in `Radzen.fr.resx` beside ZauberCMS's areas. ZauberCMS ships no Radzen file: a key nobody translated is Radzen's built-in English, which follows Radzen's updates. Each culture's Radzen keys are read once. Rejected: setting the `*Text` parameters on every grid and picker (dozens per grid, every screen). Umbraco's back office translates its own UI library's labels from its language files, so a translation covers the grids and pickers too. (owner delegated to Umbraco parity, Phase 10h-1) | D37 |
| D94 | **A guard test keeps the resources and the code in step.** `ZauberTextResourceTests`: each key is named after its file and is in one file once; texts are trimmed, placeholders numbered from `{0}`, a translation has only keys of the English with the same placeholders; every literal key the code asks for is in the English files (Core's in Core's) and every key outside General is used; every English text is in the built assemblies (the packages carry them); the folders already converted keep no hard-coded text (markup text, text attributes, literals given to UI members and calls, sentences; exceptions are listed). Each part adds its folders to its own block of the list, so the parts merge cleanly. Umbraco checks its language files in its build the same way (keys of other languages must exist in English). (Phase 10h-1) | D37 |
| D95 | **The installer, the account pages, ZauberCMS's fallback site pages and the sign-out page are localised too; a site's views and content are not.** The installer is in Core (area `Installer`) and runs in `Zauber:AdminDefaultLanguage` (no database, no other language); the account pages (`/Account/*`, area `Account`), the fallback pages (not found, missing view, new site) and the sign-out page are site-facing and use the request's culture, so a site with French content shows them in French once it has the files. Umbraco localises its installer (`installer` area); its member pages are templates the site edits, but ZauberCMS ships its account pages, so a site must be able to translate them without replacing them. Not localised: what is stored and shown back as data (audit descriptions, as Umbraco's audit comments; names; the country names of `CountriesDataSource`), logs and exceptions. (owner delegated to Umbraco parity, Phase 10h-1) | D37, D24 |
| D96 | **The admin's language stays `Zauber:AdminDefaultLanguage`, one for every user (D37).** Umbraco lets each back-office user choose their language; ZauberCMS's mechanism supports it (it follows the current UI culture), and it is proposed as ZP-010 for the owner. (Phase 10h-1) *Replaced by D180 (owner, 2026-11-28, Phase 10k): ZP-010 adopted; each back-office user has an admin language of their own, `Zauber:AdminDefaultLanguage` being the default.* | D37, ZP-010, D180 |
| D97 | **Every component in ZauberCMS.Components has `L`; a type discovery builds gets the localiser by constructor.** `@inject IStringLocalizer<ZauberText> L` is in `ZauberCMS.Components/_Imports.razor`, as the services there are. `ExtensionManager` builds discovered types with `ActivatorUtilities`, which fills constructor parameters but not `[Inject]` properties, so a type whose text is read from such an instance (a section's name, a dashboard's tab, a nav group's heading, a tree context menu's text, a data source's name, an editor's name) takes `IStringLocalizer<ZauberText>` as a constructor parameter, a `.razor` one in a constructor in `@code` (Blazor builds components with constructor injection too). The built-in types' constructors gain the parameter (v5 release notes). `ZauberCMS.Components.SharedResource` (one key, its generated class colliding by name) is `[Obsolete]`; its file stays so `IStringLocalizer<SharedResource>` still resolves. (Phase 10h-1) | D37, D18 |
| D100 | **A host with no web root gets `wwwroot` in its content root, created, when `AddZauberCms(builder)` runs; a folder that cannot be created stops the start naming it.** ASP.NET Core sets `WebRootPath` only when `wwwroot` exists or a web root is configured (that one it creates), and leaves it null otherwise; ZauberCMS keeps the media (the disk storage provider), the image cache and the sitemaps there, so a site with no such folder stopped at start in ImageResize's options with `ArgumentNullException` (`path1`), and the storage provider and the sitemap job would have failed at first use. The host's `WebRootPath` and `WebRootFileProvider` are set, so static files serve what is written there without a restart; a web root the host has (found or set) is left alone. Umbraco does the same: `MapPathWebRoot` falls back to `<content root>/wwwroot` and sets `WebRootPath`, and its media file system creates its folders as it writes. Rejected: stopping whenever the folder is missing (a new site with no static files of its own would need an empty folder) and a Zauber setting for the folder (the host's web root setting is there). (owner delegated to Umbraco parity, 2026-11-28, Phase 11i) | ZA-217 |
| D101 | **ZauberCMS's own addresses are site paths: a path that starts with `/` is read from the site's root, below a path base, and every navigation, link and redirect to one keeps the path base.** The `Urls` constants, `ISection.IndexUrl`, tree and nav items' `Url`, the Block List preview's stylesheets and `Identity:DefaultLoginRedirectUrl` are site paths, as a route template is (a media item's `Url` is stored without the `/` and is resolved against the base address already). Components resolve them with `NavigationManager.ToSiteUrl` (public, `ZauberCMS.Core.Extensions`) for `NavigateTo`, `href`, `src` and Radzen `Path`: the path from the host's root with the path base (`/site/admin/users`), as `Url.Content("~/…")` gives it, with no scheme or host, so a link is right behind a proxy too; a return address (`returnUrl`, the sign-in refresh's `redirectUrl`) is a path from the host's root with the path base (`NavigationManager.GetReturnUrl()`), as ASP.NET's cookie handler writes `ReturnUrl` and as `ToLocalReturnUrl` and the endpoints that redirect to it expect; server code prefixes `Request.PathBase` (the refresh endpoint, the sign-out form and its redirects, a sign-in's default return address); email links keep the request's path base or the path of `Zauber:SiteUrl`. The constants keep their values: they are route templates and cookie paths, and sites use them. A test fails on `NavigateTo("/…")`, `href="/…"`, `Redirect("/…")` or one with a `Urls` constant in the packages. Umbraco does the same: its back-office paths are app-relative (`~/umbraco`), resolved with the application's virtual path (`IHostingEnvironment.ToAbsolute`), and ASP.NET's `LinkGenerator` and `Url.Content("~/")` prepend `PathBase`. Rejected: constants without the leading `/` (they would break `@page`, the cookie paths and sites' own uses) and a NavigationManager of ZauberCMS's own (every component and plugin gets the framework's). The front end's content links are not covered (ZA-251, done in Phase 11j: D140–D142). (owner delegated to Umbraco parity, 2026-11-28, Phase 11i) | ZA-219, ZA-199, D64 |
| D102 | **The `Zauber:ImageResize` numbers are checked with the other Zauber settings (D48): `DefaultQuality` 1–100, `PngCompressionLevel` 0–9, and `Cache:FolderSharding`, `Cache:MaxCacheBytes` and `ResponseCache:ClientCacheSeconds` not negative; a value outside stops the start naming the setting, its value and what is valid, before the migrations.** These are ImageResize's own rules. Its options validator is internal to it, so it cannot be run on the mapped options, and running every registered `IValidateOptions<ImageResizeOptions>` would also run a site's own validators on options without the site's own `Configure<ImageResizeOptions>`. A test runs ImageResize's registered validator over a sweep of values for each of the five and fails when the two disagree, so an ImageResize update that changes a rule is noticed. What a site sets on ImageResize's options itself (`MaxSourceBytes`, `Bounds`) stays with ImageResize's check. Umbraco validates its settings classes with `IValidateOptions` (D48), but its `ImagingSettings` reach ImageSharp through `ConfigureImageSharpMiddlewareOptions` unchecked, so a bad value fails inside ImageSharp; ZauberCMS checks what it maps because the site owner set a Zauber setting. (owner delegated to Umbraco parity, 2026-11-28, Phase 11i) | ZA-235, D48, D81 |
| D103 | **CI's stamp and commit-back steps are tested by running them: `tests/commit-back-test.sh` takes both `run:` scripts out of `ci.yml` by step name and runs them, as written, with bash and git against a scratch bare origin, for 11 cases; CI's build job runs it on every push, before anything publishes.** A script, as the template smoke test is (D46): it needs bash and git, not .NET, and CI's Ubuntu runner has both, while in xUnit it would be skipped where Git Bash is missing or run WSL's bash. `BuildBaselineTests` keeps only what the script cannot see (the step is the publish job's last, after the push to nuget.org; the publish jobs run one at a time) and checks that the build job runs the script on step names the publish job has. The script refuses an origin other than its own. Umbraco has nothing to compare (it commits nothing back, D82). (owner delegated, 2026-11-28, Phase 11i) | ZP-002, D82, D46 |
| D104 | **The `login` and `register` rate-limit policies are replaceable: each is the keyed `IRateLimiterPolicy<string>` registered under its name, by default `LoginRateLimiterPolicy` and `RegisterRateLimiterPolicy` (public, reading `Zauber:Identity:LoginRateLimit`/`RegisterRateLimit` as before), and a site's own registration under the name, before or after `builder.AddZauberCms()`, replaces it.** ASP.NET Core's idiom for a policy of one's own is a class implementing `IRateLimiterPolicy<TPartitionKey>`, added under a name; `RateLimiterOptions` takes each name once, so ZauberCMS adds both names from DI and a site swaps the class there, as it swaps other defaults (`IFormProtectionService`). New public: `ZauberSetup.LoginRateLimitPolicy` (`"login"`, the pages now name it) and the two classes (virtual `GetPartition`, so a site can subclass one). Rejected: the policy names as settings (`[EnableRateLimiting]` takes a constant, and a plugin's page could not follow a setting), a Zauber interface of its own (ASP.NET Core's fits), and an options hook over the built-in limiter (it could change neither the algorithm nor the store). Umbraco ships no rate limiter for member or back-office sign-in (it relies on Identity's lockout), so ASP.NET Core's idiom decides. (owner delegated, 2026-11-28, Phase 11i) | ZP-003, ZA-149, D81 |
| D110 | **What Content, Media and SEO keep in English: what is stored, and what reaches the editor from an exception.** The version comments a save writes ("Content updated", "Draft saved - unpublished changes") are stored on the version and stay English, as audit descriptions do (D95); so do the " (Copy)" a copy's stored name gets, a new content type's stored "System" tab (shown as `content_systemTab`), the SEO checks' word lists (detection data) and the 401 body of `RestrictedMediaMiddleware` (a plain status answer, written before the culture middleware runs). The text of an exception shown inside a localised sentence (`seo_pageLoadFailed`'s `{0}`, a network error) stays as .NET or the thrower wrote it. `ProviderService.NoStorageProviderMessage` stays a public constant: the English of the exception and of the result message `media_noStorageProvider` (the Phase 11h refusal, now localised). Umbraco stores its audit and version comments as written and shows exception messages untranslated. (owner delegated to Umbraco parity, Phase 10h-2) | D37, D95 |
| D111 | **An SEO check's name and results, and the states the admin shows from an enum, are in the admin's language, read when shown.** The built-in checks take `IStringLocalizer<ZauberText>` by constructor (D97) and read `Name` and every message per call, since the checker caches the instances (`GetInstances<ISeoCheck>(true)`); a site's own check does the same with its own area. The checker orders the checks of one `SortOrder` by the name shown, so alphabetically in the admin's language. A version's status (Draft, Published, ...) and a block's change (Added, Removed, Modified), shown with `ToString()` before, have a key per value; the stored enums do not change. Umbraco's back office shows its content states and its health checks' names and results from its language files. (owner delegated to Umbraco parity, Phase 10h-2) | D37, D97 |
| D120 | **A built-in property editor keeps its parameterless constructor and its `Name`/`Description` setters beside the localising constructor.** The localising constructor (`IStringLocalizer<ZauberText>`, D97) is marked `[ActivatorUtilitiesConstructor]`, so discovery (`ExtensionManager`, `ActivatorUtilities.CreateInstance`) and Blazor (`ActivatorUtilities.CreateFactory`) always choose it; built with `new` (a starter kit that reads `new TextProperty().Alias`, as Installer.md tells sites to and the template's kit does), its name and description are ZauberCMS's English (`EditorText`, internal, reads `Editors.resx`); a name or description set on an editor (a site, a subclass) wins over the text, as the setters did before. The RTE toolbar items keep their `(IModalService)` constructor the same way. So nothing a site wrote against the editors breaks. Umbraco: a data editor's name is attribute metadata that the back office localises by key; ZauberCMS reads it from an instance, so the instance carries the localiser. Rejected: only the localising constructor and get-only names (breaks the template's starter kit, every site that followed the documented pattern and every subclass that renames an editor); `typeof(T)` and alias constants (a second pattern for sites to learn). (Phase 10h-3) | D97, D18 |
| D121 | **The installer's messages are in the installer's language, including the one that travels in an exception.** `DatabaseSetupParameters.BuildConnectionString(IStringLocalizer<ZauberText>)` throws `ArgumentException` with a message documented as written for the person at the form, so it takes the localiser (the parameterless method is gone; v5 release notes), as `InstallService` does (its last constructor parameter) and the internal `InstallerDatabase`; every other exception stays English (AdminUI.md rule 9). The installer sets the admin culture itself for its requests (`AdminCulture.Apply`, D95), since request localisation would pick one of the site's languages once its database has some, and its page's `lang` is that culture. A sentence that names a file, setting or command is one key with placeholders, the names shown as code (`InstallerMarkup.WithCode`, both encoded); the password rules are one sentence per rule. What the database or the system says (a connection error, why a file cannot be written) and Identity's own password messages stay as they come (ZA-271). Umbraco localises its installer through its `installer` area. (Phase 10h-3) | D95, D92, D18 |
| D122 | **`SaveChangesAndLog` localises through the scope it is given.** Its messages (a save hook's veto, a concurrency conflict) come from `ExtensionManager.Text` (internal: the scope's `IStringLocalizer<ZauberText>`), so none of its callers change; AdminUI.md rule 8's "static helpers take it as a parameter" stays for the others. `EditContextFluentValidationExtensions.ValidatorFailedMessage` stays a public constant with the English, and the form shows `shared_validatorFailed` from the service provider it is given. Rejected: a localiser parameter on `SaveChangesAndLog` (every service in Core would change, across the parallel parts' folders). (Phase 10h-3) | D92 |
| D130 | **The account forms' validation messages come from ZauberCMS's text through validation attributes that read the localiser from the validation's services.** The account parameter classes (`LoginUserParameters`, `RegisterUserParameters`, `ForgotPasswordParameters`, `ResetPasswordParameters`) carry `[ZauberRequired]`, `[ZauberEmailAddress]`, `[ZauberStringLength]` and `[ZauberComparePassword]` (internal, `Membership/Validation`), which keep the rules of `[Required]`, `[EmailAddress]`, `[StringLength]` and `[Compare]` and take their message from `IStringLocalizer<ZauberText>` in the `ValidationContext`: Blazor's `DataAnnotationsValidator` passes the page's services (the request's on the static account pages), so the message is in the request's culture; the field's name in it is ZauberCMS's text too (`membership_field*`). Validated without services (`Validator` called with none), each gives its base attribute's English, as before. `[Display]` and `[DataType]` stay for other code that reads them. The English is unchanged. Rejected: each page checking its fields itself (the rules twice, and the attributes gone from public classes a site may validate with), MVC's `DataAnnotationsLocalization` (Blazor does not use it), and a resource type on the attributes (`ErrorMessageResourceType` needs static properties, which cannot follow the layers of D90). Umbraco's member forms are templates the site edits and keep .NET's attributes as they are; ZauberCMS ships its account pages (D95), so it localises their messages as Umbraco localises its back office's validation messages from its language files. `NavigationItem` (the navigation editor's item dialog, the one other DataAnnotations model the admin validates) carries `[ZauberRequired]` too, its field names Core's `shared_navigationItem*` (at the 10h merge). (owner delegated to Umbraco parity, 2026-11-28, Phase 10h-4) | D92, D95 |
| D131 | **ASP.NET Identity's own messages (the password rules, a name or address already taken, a wrong password, an invalid link) are ZauberCMS's text.** `ZauberIdentityErrorDescriber` (internal, `Membership/Validation`) overrides each `IdentityErrorDescriber` message with a `membership_identity*` key, keeping Identity's code and its English, so the account pages show them in the request's culture and the admin (a user's password, "Your account") in the admin's; it is registered with `AddErrorDescriber` in the bootstrap, and a site's own `AddErrorDescriber` after `AddZauberCms` wins. A message a later .NET adds and the class does not override stays Identity's English; a test fails when one is not overridden or its English differs from Identity's. Umbraco does the same: `BackOfficeErrorDescriber` and `MembersErrorDescriber` (over `UmbracoErrorDescriberBase`) localise Identity's errors through `ILocalizedTextService`. (owner delegated to Umbraco parity, 2026-11-28, Phase 10h-4) | D92 |
| D132 | **An email is written in the culture of the code that sends it, and its sentences are encoded text with the link as their placeholders.** Registration, a resent confirmation, "Forgot your password" and the set-password email to an address on the admin list (sent at its registration, ZA-023) are sent from the account pages, in the request's culture; the change-email link from "Your account" is sent from the admin, in the admin's (wording corrected by the Phase 10h audit, ZA-309: no admin save sends an email). ZauberCMS has one admin language and no language per user (D96), so it cannot write in the recipient's language; ZP-010 (a language per back-office user) would add that. Each paragraph is a whole sentence whose link's opening and closing tags are `{0}`/`{1}` (`Please confirm your account by {0}clicking here{1}.`): the sentence is HTML-encoded, then the tags (built and encoded in code) are put in, so a translation is text, never markup (`EmailHtml`, internal). Subjects are plain text. Umbraco writes a back-office user's emails (invitation, password reset) in that user's own language (`GetUserCulture`), which it can because each user has one. (owner delegated to Umbraco parity, 2026-11-28, Phase 10h-4) *With D180 (Phase 10k) each user has a language; the rule stays (D184): the one email the admin sends, the change-email link, is sent by its recipient, so it is in their language.* | D96, ZP-010, D184 |
| D140 | **A view, layout or block links to a page with `NavigationManager.ToSiteUrl(content)` (new overload, public, `ZauberCMS.Core.Extensions`): the page's `ContentUrl.SiteRelative` site path read below the base address as D101 reads one (`/site/blog`), null for content with no URL.** `ContentUrl.SiteRelative` keeps its value (`/blog`): it is what rich text stores and the editor compares, and what server code puts `Request.PathBase` in front of. The template's layout and the sample site link this way, and the source scan of D101 now covers both and flags `href="@ContentUrl.SiteRelative(…)"`. Umbraco does the same: `IPublishedUrlProvider.GetUrl` (`content.Url()`) builds the address through `UriUtility.UriFromUmbraco`, whose `ToAbsolute` puts the application's virtual path in front. Rejected: links relative to `<base href>` (Blazor's idiom, but D101 made ZauberCMS's links paths from the host's root, and a relative link is right only in a page with that base), `SiteRelative` with the path base in it (a static helper has no request, and its value is stored), and a replaceable URL provider (nothing to plug in yet; content finders cover the way in). (owner delegated to Umbraco parity, 2026-11-28, Phase 11j) | ZA-251, D101 |
| D141 | **Rich text: a link to a page (`<a data-contentid>`, whose href the link dialog's Content tab writes and the editor keeps as the page's site path) is rendered below the path base by the default sanitiser; the stored HTML is not changed, and an address an editor typed is rendered as typed.** `DefaultHtmlSanitizerService` (a new constructor, the one DI builds) takes the path base of the request, or in a circuit and a block preview the base address of its navigation manager; a scope with neither (a job) renders the site path. Umbraco does the same: a link to content is stored as `{localLink:…}` and resolved when it is rendered through the URL provider (virtual path included), and typed addresses are left alone (its `~/` resolution, `ResolveUrlsFromTextString`, is off by default). A site with its own sanitiser does it itself (FrontEnd.md). Rejected: every `/…` in rich text (a link that had the path base written in, to work around this, would get it twice), rewriting stored content when the site moves, and looking each page up again when it is rendered (a query per link; the editor already keeps the href in step). (owner delegated to Umbraco parity, 2026-11-28, Phase 11j) | ZA-251 |
| D142 | **An SEO redirect's target on this site (`/new-page`) is a site path: it is sent below the path base (`/site/new-page`), as the From URL has always been matched below it; a full address is sent as it is.** `RedirectMiddleware` matched `FromUrl` against `Request.Path` and compared the target with it in that form already, so only the `Location` changes. Umbraco's redirect tracking keeps the page and sends the visitor to the address its URL provider builds, virtual path included. A target with the path base written into it, to work around this, now gets it twice: release notes. (owner delegated to Umbraco parity, 2026-11-28, Phase 11j) | ZA-251, D34 |
| D143 | **Under a path base, of two cookies with one name the request reads the first the browser sends, which is the site's own; at the host's root nothing changes, and the cookie names stay.** Reproduced: ASP.NET Core 10 reads the last cookie of a repeated name (`Cookie: a=site; a=stale` gives `stale`), and Chromium sends the cookies of the longer path first (RFC 6265 §5.4), so under `/site` the site's sign-in and antiforgery cookies, which ASP.NET Core writes at the path base, lost to same-named ones at `/` from a site at the host's root or from this site before it moved: the sign-in did not hold and a form post was refused (400; the login page's in the Phase 11i browser check, a test's form here). `PathBaseCookiesMiddleware` (internal, right after the forwarded headers) gives a request with a path base a cookie feature that keeps the first of each name, parsed by the framework's own parser; the header stays as sent. At the root the site's cookies are at `/`, the shortest path, sent last, so the framework's rule is the right one there. The rule assumes the site's cookie is the one at the longest path: a site that writes its cookie above its path base (`Cookie.Path = "/"`), or two cookies that differ only by Domain, are read in the browser's order (ZA-295, FrontEnd.md). A cookies feature a site set before `AddZauberCms<T>` is kept, which is the way back to the framework's rule (ZA-294). Umbraco gives its back-office cookie a name of its own, a setting (`Umbraco:CMS:Security:AuthCookieName`, default `UMB_UCONTEXT`), and leaves members on Identity's default cookie, so two Umbraco sites on one host need a name each and a stale same-named cookie still wins there. Rejected: renaming ZauberCMS's cookies (it signs every site's users out on the update, and two ZauberCMS sites on one host would still share the names), a name with the path base in it (signs everyone out when the site moves), a Zauber setting for the names (ASP.NET Core's options already do it: `ConfigureApplicationCookie`, `AddAntiforgery`; FrontEnd.md), and rewriting the Cookie header (a proxy or a site's own code would see a different header). (owner delegated to Umbraco parity, 2026-11-28, Phase 11j) | ZA-252, ZA-290 |
| D150 | **The admin, the installer and the shipped account pages meet WCAG 2.1 AA.** Every control is reached and used with the keyboard, says what it is and what it is called, and shows where the focus is; every page has a title and a language. Radzen's own keyboard and screen-reader support is used where it exists (trees, menus, the context menu, tabs, grids, drop-downs, its dialogs), and ZauberCMS's building blocks carry the rest, so plugins built on them get it (Docs/AdminUI.md "Accessibility"). Two guard tests keep the rules that a source scan can check (an icon-only button has a name; only buttons and links take a click). The front end is the site's own (its views), not part of this. Umbraco's back office targets WCAG 2.1 AA and its UI library is built for keyboard and screen-reader use. (owner delegated to Umbraco parity, 2026-11-28, Phase 10i) | ZA-128 |
| D151 | **An icon-only button is an `IconButton` with a `Label`, or a `RadzenButton` with `aria-label` and `title`.** `IconButton` (`ZauberCMS.Components.Shared`, public: a new line in the public types) requires the label (`EditorRequired`: leaving it out is warning RZ2012, an error in ZauberCMS's own build) and gives it to the button as its accessible name and tooltip; it takes RadzenButton's style parameters and passes other attributes on. The label says what the button does to what ("Remove Home", "Actions for Content"). Umbraco's `uui-button` takes a `label` that is its accessible name for the same reason. Rejected: a tooltip (`title`) alone, which is a weak name and not shown to the keyboard. | ZA-128 |
| D152 | **Inputs are named by their visible label through `PropertyInfo For` and the input's `Name`; Radzen's inputs that do not take a label's name get `aria-label`; a property editor is a group named by its property.** `PropertyInfo` gains `For`, `LabelId` and `DescriptionId`; the name is the input's `<label for>`. Radzen 13 names a drop-down by its chosen text, and a numeric, check box list and radio list by their `Name`, so those get `aria-label`/`AriaLabel` or a named group (AdminUI.md lists which). `DynamicContentProperty` gains `PropertyName`: the editor is wrapped in `role="group"` with that name, and a built-in editor with one input names it with the property's name (`[CascadingParameter] DynamicContentProperty`). Umbraco's property layout labels each editor with the property's name in the same way. | ZA-128, ZA-261 |
| D153 | **What can be clicked is a button or a link, never a `div` with a click handler.** Rows, cards, swatches and the icon choosers are `<button type="button">`, `TreeButton` is an `<a href>` with a `Url` and a `<button>` with `OnClick`, and the profile menu uses Radzen's own `RadzenProfileMenuItem`s, which its arrow keys reach (`ProfileMenuItem` is obsolete). The class `zauber-plain-button` (no weight of its own, so Radzen's and the utility classes win) keeps the look and adds a focus ring. Mouse-only helpers that have a keyboard way beside them stay: the panel's backdrop (Escape, the close button), the block list's drop zones (the Add button), dragging to sort. Umbraco's back office uses buttons and links (`uui-button`, `uui-menu-item`) for everything it makes clickable. | ZA-128 |
| D154 | **A side panel keeps the focus: it takes it when it opens, Tab stays in the top panel, Escape closes it, and the focus goes back to what opened it.** The vendored modal's dialog is named by its title (`aria-labelledby`) and focused itself when it opens (async content may not be there yet); `BlazoredModal.razor.js` cycles Tab inside the top panel, closes it on Escape as its close button does (not when the panel hides its close button, and not when Escape belongs to the control: an open drop-down or menu, a field being typed in, a code or rich-text editor, so that one key never drops typing while the admin has no unsaved-changes question, ZA-317), and gives the focus back to the element that had it before the panel opened (for a panel opened from a menu, the element that had it before the menu; the panel below when that is gone). The close button is a Tab stop again. Umbraco's modals and side panels (`umb-modal`, the infinite editor) do the same. | ZA-128 |
| D155 | **Trees are named, and the Menu key or Shift+F10 opens the focused node's context menu.** `BaseTree` gains `AriaLabel`; the built-in trees name themselves ("Content", "Media", "Content types", …) and a tree in a nav group without a name takes the group's heading (cascaded by `SectionTrees`, whose groups are named by their headings); a nav group's "…" is "Actions for {group}". Radzen already moves through a tree with the arrow keys and runs its context menu with the arrows, Enter and Escape; the key that opens the menu is dispatched to the focused node by `BaseTree.razor.js`, so every `ITreeContextMenu` is reached. Umbraco gives each tree item an actions ("…") button; ZauberCMS keeps Radzen's single-Tab-stop tree and uses the platform's keys, which a tree item's own button inside Radzen's tree would break. | ZA-128 |
| D156 | **The unreachable media image editor is removed; crops stay a matter for an image-cropper editor that stores them as data.** `EditImage` (a mouse-only crop box that saved nothing and wrote its numbers to the console) and the commented-out button that opened it are removed, with their 15 texts; it is a public type, so the removal is in the release notes (D18). No type name of it is stored. Umbraco never edits the stored file: its Image Cropper keeps crops and a focal point as the property's data and the image is resized when it is served, which ZauberCMS already does with its resize query strings; such an editor is proposed as ZP-020. (owner delegated to Umbraco parity, 2026-11-28, Phase 10i) | ZA-264, ZP-020 |
| D160 | **A sentence with a count is two keys, as English needs: `…One` for a count of one and the key itself for any other count, chosen in code.** "Permanently delete all 1 items" and "1 items deleted" read wrong, and a translator of one key could not fix them. Each key is a literal at the indexer (`count == 1 ? L["…One"] : L["…", count]`), so the guard sees both; a translator writes both, as for the media-usage sentences that already had `…One` keys. Texts written "item(s)" stay one key. Plural forms for languages with more than two (Polish, Russian, Arabic) need a rule per language and are proposed as ZP-030. Umbraco's back office writes a count as a function in its language file (`(count) => count === 1 ? … : …`), which `.resx` cannot hold; the two keys are its nearest equivalent. (owner delegated to Umbraco parity, Phase 10h audit, ZA-305) **Replaced by D170–D172 (Phase 10j): the two keys are the `_one` and `_other` forms.** | D91, ZP-030, D170 |
| D161 | **The request cultures are the site's languages as they are now, not as they were at the start.** `UseRequestLocalization` (the account pages, the fallback pages, the sign-out page: D95) chose among the languages read once at start-up, so a language added in Settings > Languages, or by the installer on a site that started without a database, was not a request culture until a restart. `SiteLanguagesRequestCultureProvider` (internal, first of the providers) keeps the supported cultures the admin language and the site's languages from the languages' cached query (cleared with the `Language` prefix when one is saved, on every server with Redis), so a request costs one cache lookup; it chooses no culture itself, and a culture a request asks for that is not a site language is never added. Umbraco does the same: `DynamicRequestCultureProviderBase` adds the cultures its providers find to `SupportedCultures` at request time, under a lock. (owner delegated to Umbraco parity, Phase 10h audit, ZA-307) | D95 |
| D162 | **A `ZauberText` file named for a culture .NET does not know is not used, and a warning names it.** The SDK builds `General.dk.resx` (Danish is `da`) or `General.en-UK.resx` into the assembly itself, not a satellite, so the catalog read it as a file with no culture and its text replaced the English in every language. A resource whose last part is a culture tag (an area starts with a capital, D91) is skipped at the step with no culture; AdminUI.md "Localisation" step 2 says to use a culture .NET knows. .NET's `ResourceManager` never reads such a file either; Umbraco's language files are named by culture code (`da.xml`, `en-us.xml`), and the name is what makes a file a language's, never a fallback for all of them. (owner delegated to Umbraco parity, Phase 10h audit, ZA-300) | D90 |
| D170 | **A sentence with a count is a key per plural form, `area_name_zero` … `area_name_other` by the Unicode CLDR's category, read with `L.Plural("area_name", count, …)`; the count is `{0}`, the other arguments `{1}`, `{2}`, ….** `ZauberTextPluralExtensions.Plural` (public, on `IStringLocalizer`) asks the localiser: ZauberCMS's own (`IPluralStringLocalizer`, public, which a site's own or wrapping localiser implements too) looks at each culture, most specific first (`fr-CA`, `fr`, the files with no culture), for the form of the count's category in that culture's language, then `_other`, then the key itself, each through the layers of D90, so a site's or plugin's form replaces that form only and a translation's `_other` wins over the English `_one`; the files with no culture are English, so English's rule chooses there (a language with no translation shows English that reads right). Any other localiser gets the forms through its indexer, by CLDR's rules. A sentence nobody has shows its key, logged once; a form that does not format shows unformatted, logged once. `_zero` is CLDR's zero only (Arabic's 0, Latvian's 0 and 10–20, …), not a count of 0 in every language (ZA-320). The guard (D94) reads `Plural("…"` literals: the count and one argument per placeholder of the English forms; a plural key is read with `Plural` only, has `_other` in English and no text of its own, its English forms in one file; a form uses no placeholder past its English forms' and is a form its language has; no English writes "(s)"; no code chooses a text by `count == 1`. Umbraco writes a count as a function in its language file (`numberOfItems: (count) => …`, docs "Using arguments"), which `.resx` cannot hold; a key per CLDR category is how i18next (`key_one`, `key_other`) and ICU's message format let a translator write each form while the rule comes from CLDR. Rejected: ICU message-format strings in the values (`{0, plural, one {…} other {…}}`: a parser and one long text per sentence in a `.resx` editor), gettext's plural forms (a second file format beside D90's), and passing the count twice (`Plural(key, count, count)`, forgotten as often as written). (owner delegated to Umbraco parity, 2026-11-28, Phase 10j, ZP-030) | D90, D94, D160 |
| D171 | **The plural rules are the Unicode CLDR's `plurals.xml`, shipped in ZauberCMS.Core as Unicode publishes it and read by a small rule evaluator, behind the replaceable `IPluralRules`.** `CldrPluralRules` (public, the default, `TryAddSingleton`) reads the embedded file once, at the first count (CLDR 49: 39 rule sets, every language CLDR has), and evaluates TR35's rules on a `decimal` (operands n, i, v, w, f, t; e and c, the compact exponent, are 0), so `1.0` is other in English as CLDR says; a culture is looked up by its name, then cut short (`pt-BR` and `pt-AO` take `pt`, `pt-PT` its own: CLDR 49's parent locales for plurals are empty, so plurals inherit by truncation), then other (root). A test checks the evaluator against every one of the file's own samples (2,865), so a newer CLDR is a file to replace and a test to run. The data's licence is the Unicode License v3 (permissive): `LICENSE-Unicode.txt` beside the file and in the package, and ZauberCMS.Core's licence expression is `MIT AND Unicode-3.0` (ZA-325). A site with rules of its own registers an `IPluralRules` singleton after `AddZauberCms`; to change one language it asks a `new CldrPluralRules()` for the rest. Rejected: a hand-written table of a few languages (it would drift from CLDR and cover a handful; the file covers all and tests itself), a package (`Jeffijoe.MessageFormat` brings a whole message-format engine for its rules; no maintained .NET package holds only CLDR's plural rules; .NET's ICU has no public plural API and is absent in invariant mode). Umbraco leaves the rule to each language file's function. (owner delegated, 2026-11-28, Phase 10j, ZP-030) | D170 |
| D172 | **Every count sentence of ZauberCMS's English has plural forms: D160's `…One` keys are the `_one` forms, the key for other counts is `_other`, "item(s)" is gone, and a second count is a counted phrase of its own.** 41 plural keys, six of them new counted phrases: `_other` always, `_one` where English's one-item sentence differs (it may leave the number out; its comment tells a translator whose one has other numbers, 0 in French, 21 in Russian, to write `{0}`, ZA-326); a count that is a fixed limit (5,000 blocks, 200 characters) or always above one (the SEO title's 60) has `_other` only. A sentence with a second count whose words agree with it takes that count as a phrase key in a placeholder (`audit_daysKept`, `content_nestingLevels`, `contextMenus_recycleBinItemsFailed`, `membership_restrictedPages`, `membership_restrictedMedia`, `structure_reassignedTabs`), as the media-usage sentences already did; a number that is not a count of things ("({0})", "{0} px", a version) stays a placeholder. The count is `{0}`: six sentences had their placeholders renumbered, and three take a phrase where a number was. The `…One` keys and the 10h keys were never in a release (10h's text is v5, D18), so they are renamed with no fallback of their own; the key without a form is still read last, formatted as the forms are. English that changes: "1 folder … was kept", "1 page or block", "Passwords must be at least 1 character." (Identity writes "1 characters"; D131's test compares any other count), "Deleted 1 item, 2 failed.", "3 orphaned properties were reassigned to a tab". Umbraco's back office writes such sentences as count functions per language; this is their `.resx` equivalent. (owner delegated to Umbraco parity, 2026-11-28, Phase 10j) | D160, D170 |
| D173 | **`IdentityRedirectManager.RedirectToCurrentPageWithStatus(message, ResultMessageType, HttpContext)` is added; the overloads without a type stay, not obsolete.** It writes the type beside the message as `RedirectToWithStatus(uri, message, type, context)` does (ZA-280), to the current page without its query, below the path base (D101) and with the status cookies at the path base (ZA-290). ZauberCMS's own status redirects (the external sign-in's three) already pass a type and none redirects to its current page. The untyped overloads keep ASP.NET's Identity template's rule (an error when the message starts with "Error"), documented on them and in AdminUI.md: a site's account pages copied from that template call them, and `[Obsolete]` would turn a warnings-as-errors build red for an English site where the rule works; D18 keeps an obsolete path where it costs little, and here keeping the overload costs nothing. Umbraco's member pages are templates with their own messages, so there is nothing to follow but keeping a site's code working. (Phase 10j, ZP-031) | ZA-280, D18, D101 |
| D180 | **Each back-office user chooses the admin's language; the choice is stored on the user, and whoever has not chosen sees `Zauber:AdminDefaultLanguage`.** "Admin language" in "Your account" (every back-office user, for their own account) and on the user's page in Users (D183) lists the languages the admin has text in (D181); "Default (…)" stores nothing and follows the setting, so a new setting moves everyone who has not chosen. The choice is a culture name in the user's `ExtendedData` (`AdminLanguage`, read and written with `AdminCulture.GetAdminLanguage`/`SetAdminLanguage`): no table, no column, no migration (rule 1), as D66 keeps a role's sections. It is the UI culture (the text) and the culture (dates, numbers) of the user's admin. `IMembershipService.ChangeAdminLanguageAsync` changes it and nothing else (a listed language or none; the security stamp is kept; an audit row); the user's page saves it with the user. Updates D37 and replaces D96. Umbraco gives each back-office user a language on their profile (its "UI Culture"), chosen from the languages it has files for, new users getting the default. (owner, 2026-11-28: asked directly, "Build it, Umbraco-style") | D37, D96, ZP-010 |
| D181 | **The languages are the default, ZauberCMS's English and each culture a `ZauberText` file is translated into, by their native names.** `IAdminLanguageService.GetLanguages` (Core, `Languages`, scoped, replaceable): `Zauber:AdminDefaultLanguage`; English (`en`, the language of ZauberCMS's own files; not listed apart when the default is an English); and every culture for which a scanned assembly (the site, a plugin, a language pack: D90) has a satellite assembly holding `ZauberText` files, found once per server in the folders beside the assemblies, where the runtime loads them from (a new pack is listed after a restart). A culture whose text the default already shows is not listed apart from it (a parent of the default: `fr` under `fr-CA`, an `en` file that rewords the English under `en-US`). Shown as "Default (English (United States))" first, then each by its native name, capitalised (`Français`), in that order. A stored choice no longer listed (a pack removed) gives the default; one not listed is refused when chosen. A site whose text is not in ZauberCMS's files (its own `IStringLocalizer<ZauberText>`, D90) lists the default and English unless it overrides `AdminLanguageService.TranslatedCultures` or replaces the service. Umbraco lists the languages of its language files, the core's and the packages' (`lang/*.xml`), and a user whose language has no file gets the default. (owner delegated to Umbraco parity, Phase 10k) | D90, D162 |
| D182 | **The user's language is applied where the admin's culture is set, through the cache, from the user's next full load of the admin.** `CultureMiddleware` (an `/admin` request: the page and its `lang`) and `AdminCultureCircuitHandler` (once per circuit, at its first activity; a circuit whose user is not known yet asks again) ask `IAdminLanguageService.GetLanguageAsync(user)`. The stored choice is cached per user (`User-AdminLanguage-<id>`, under the `User` prefix that every save of a user clears, on every server through Redis), so an admin request or a new circuit costs one cache lookup; a lookup that fails is logged and gives the default, for that circuit until its next full load (D32: the circuit goes on). A circuit keeps the language it started in, so no page is half in one language: "Your account" reloads the admin after saving, the user's page reloads after you save your own, and a user whose language someone else changed sees it at their next full load, without signing out. Rejected: the culture as a claim of the sign-in (as Umbraco's back-office identity carries it): a change made by someone else would reach the user only when their sign-in is renewed, and their own change would need the sign-in refresh. Umbraco shows a user's own change once the back office reloads. (owner delegated to Umbraco parity, Phase 10k) | D27, D32, ZA-141 |
| D183 | **A user changes their own admin language in "Your account"; on a user's page, whoever may change that user does (D68).** The panel's part acts only on the signed-in account, read from their sign-in at the save (D72). The user's page has the list inside its form, which `CanEditUserAsync` guards before each save as it guards every other change there: a Users manager who is not an administrator cannot set an administrator's language, or that of a user who opens a section they cannot. A language opens nothing, so it has no rule of its own; `ChangeAdminLanguageAsync` checks no access (D27). Saving a user's page ends their sessions only when it changes their roles (a new security stamp) or their name or address (which `UserManager` replaces the stamp for, as before) (ZA-330): it replaced the stamp on every save, so saving your own page signed you out at the next stamp check, and setting someone's language there would have signed them out. Its save keeps the account's pending email change as stored, so a copy loaded before a newer request cannot revive an older link (ZA-331). The page writes what it shows: a language the user chose in "Your account" after the page was opened gives way to the page's, as their name would (Umbraco's user editor saves the same way). Umbraco: a user's own language on their profile, anyone else's on the user's page by whoever may edit that user. (owner delegated to Umbraco parity, Phase 10k) | D68, D72, ZA-330 |
| D184 | **The front end, the account pages, the installer and emails keep their languages.** Front-end pages run in their content's language and the account, fallback and sign-out pages in the request's (D95, D161); the installer in `Zauber:AdminDefaultLanguage` (D121: no database, nobody signed in). An email is still written in the culture of the code that sends it (D132): the only email the admin sends, the change-email link from "Your account", is sent by its recipient, so it is now in the recipient's own admin language; the account pages' emails are in the language of the page their recipient used. Umbraco writes a back-office user's emails in that user's language because it sends them on someone else's action (an invitation, a reset an administrator starts); ZauberCMS sends none of those, so none needs a recipient's stored language (an invitation, if one is built, would use it). (owner delegated to Umbraco parity, Phase 10k) | D95, D121, D132 |
| D185 | **A plugin or language pack does nothing for its language to be offered but ship its `ZauberText` translations (D90); the list and the choice are replaceable.** A language pack's satellite (`fr/MyPack.resources.dll`) in an assembly the site passes to `AddZauberCms` adds French to every user's list at the next start; a plugin's admin pages and components run in the user's language as every admin page does (their `IStringLocalizer<ZauberText>`, or a plain `IStringLocalizer<T>` of their own, follows `CultureInfo.CurrentUICulture`). A site registers its own `IAdminLanguageService` after `AddZauberCms` for another list or another place to keep the choice, and reads or sets a user's choice in code with `AdminCulture.GetAdminLanguage`/`SetAdminLanguage` (an import of users). Umbraco packages add `lang/*.xml` files and the language appears in the users' list. (owner delegated to Umbraco parity, Phase 10k) | D90, D180 |
| D190 | **A text file's plural form of a category its language does not have is read as before and logged as never shown: one warning per form, when the file is read.** A key that ends in `_zero`, `_one`, `_two`, `_few` or `_many` is a form (D170 reserves the suffixes); when `AssemblyTextLayer` reads a culture's files of one assembly, a form whose category is not among the language's is logged with its key, the resource (`MySite.ZauberText.ContextMenus.fr.resources`), the assembly, the culture and the forms the language has, in the catalog's category (`ZauberCMS.Core.Localization.ZauberTextCatalog`), as D162's warning. The files with no culture are English (D170), so they are checked by English's forms. A table is read once per start (a `Lazy` per table, ZA-340), so each form is logged once, not per lookup; nothing is checked when the category's warnings are off. CLDR's file is therefore read at the first text file with forms (ZauberCMS's English has `_one`s), not at the first count as D171 had it: one 25 KB file, once. The forms come from the registered rules: `IPluralRules.GetCategories(culture)` (new, a default interface member returning every category, so rules of a site's own that do not say warn about nothing; `CldrPluralRules` returns CLDR's); rules whose `GetCategories` throws leave the file read and unchecked, with a warning. ZauberCMS's own files are refused such a form by the guard (D94) when the tests run; this is the same check for a site's, a plugin's and a language pack's files. Rejected: stopping the start (a translation's slip must not take a site down; D48 keeps a stop for what fails at first use), checking at each `Plural` call (logged only when such a count comes up, and once per key and count), CLDR's categories whatever rules are registered (wrong warnings for a site that changed a language), and a required interface member (every site's rules would have to list categories to keep compiling). Umbraco's language files write a count as a function (D170), so a wrong branch there is a code review matter and there is nothing to follow. (owner delegated to Umbraco parity, 2026-11-28, Phase 10l, ZP-032) | D162, D170, D171 |
| D191 | **The role-delete refusal names what the role restricts: a sentence for pages only (`membership_roleRestrictsPages`, by the pages), media only (`membership_roleRestrictsMedia`, by the media items) and both (`membership_roleRestrictsContent`, by the two together, with D172's counted phrases), chosen by which count is 0.** "Editors restricts 1 page and 0 media items" becomes "Editors restricts one page to its members; …". The both-sentence's count is always 2 or more, so its English has `_other` only (D172); its `_one` is removed (never shown), and its placeholders are unchanged. The choice is by a count of 0, not by `count == 1` (the guard's rule, D170): a form is still the language's rule. Umbraco's delete dialogs name what is affected (the items that refer to the one being deleted), not what is not. (owner delegated to Umbraco parity, 2026-11-28, Phase 10l, ZP-033) | D172, ZA-202 |
| D200 | **A chooser (pick one of a list) is a search box over a list of buttons: typing only filters, an item is chosen by a click, or Enter or Space on it.** `ItemChooser<TItem>` (`ZauberCMS.Components.Shared`, public, a line in the public types) takes the items, their name, description and icon and an `OnChoose`; the search matches anywhere in the name, ignoring case, and a status line says how many are left. The Add Property panel (Structure and the role page) and the element-type list of a new block use it. Umbraco's property-editor picker and block catalogue filter as you type and choose on a click. Rejected: keeping `RadzenListBox` and ignoring its `Change` while typing (its type-ahead and arrow keys raise `Change`, so the keyboard would still choose the first item it reaches). (owner delegated to Umbraco parity, 2026-11-28, Phase 10m) | ZA-316 |
| D201 | **"Discard changes?" before an editor's unsaved changes are dropped: leaving its page, closing its side panel, and (the browser's own question) a reload or a closed tab.** `UnsavedChangesGuard` (`Shared`, public) sits in the editor with `HasChanges` (a `Func<bool>` asked at the moment): a `NavigationLock` asks before a navigation inside the admin (Stay prevents it, and `TreeState.OnNavigationKept`, new, lets the trees select the page still shown again) and switches on the browser's question while there are changes; a navigation to the address already shown does not ask; a text field typed in and not yet left counts (its value is sent when it is left: a small script tells). In a side panel it registers with the panel: the close button, Escape and a click beside it go through `BlazoredModalInstance.RequestCloseAsync()` (public, new), which a panel's own Cancel calls too; `CloseAsync`/`CancelAsync` close without asking. The question is `IUnsavedChangesPrompt` (scoped, replaceable; the default is Radzen's confirm with "Discard changes" and "Stay"); guards asking for one navigation (a page and a panel over it) share one question. Escape in a field being typed in stays the field's (D154). Umbraco asks "Discard changes?" with "Discard changes" and "Stay" before leaving a workspace with changes or closing a modal that has them, and the browser asks on a reload. Rejected: Escape closing from a text box again (most panels, a plugin's included, have no guard and would lose typing without a question). (owner delegated to Umbraco parity, 2026-11-28, Phase 10m) | ZA-317, D154 |
| D202 | **An editor has changes when its values differ from the ones it loaded or last saved.** The content editor (a page, and a block in its panel) compares its name, the System tab's fields, a block's Published switch and every property's value (`ContentChangeTracker`, internal; a value set back is no change, no value and an empty one are the same, a property the type gained with no value is none) and counts the block edits waiting in its scope (`ContentEditScope.Drafts`); the media form compares its name, alt text, file and protection and a chosen file. A save, a reload of the item and choosing a new item's type start again from the values then. The media form loads its item once per item, not at every parameter set, so its edits are not reloaded away. A property editor raises `ValueChanged` when the person changes the value: one that rewrites its value as it loads makes the page ask (Editors.md). **When the page is changed elsewhere while it has unsaved changes** (a tree action: Move, Sort, Culture and domains, Public access, Copy; another person's save), the editor shows what is stored now with its unsaved changes on top (`ContentChangeTracker.Rebase`: the fields it changed, the block edits in its scope) and says so when something stored changed; its save keeps what was done elsewhere to the rest (a move: the stored position and concurrency token are taken) and replaces the fields both changed, which the notice says (ZA-372). With no changes it reloads quietly, as before. Clear Changes and restoring a version are done to this editor, so they ask "Discard changes?" first and then reload. Umbraco compares the current values with the persisted ones in the same way, keeps an open workspace's edits when the document changes elsewhere, and its last save wins. (owner delegated to Umbraco parity, 2026-11-28, Phase 10m) | ZA-317, ZA-372 |
| D203 | **A dictionary key names one item: the save refuses a key another item has, in any case.** `SaveLanguageDictionaryAsync` checks before it writes, comparing the other items' keys in memory (ignoring case beyond ASCII, which SQLite's `LOWER` does not, and spaces round a key stored before), so every caller is held to it, not only the admin's validator; the item saves again under its own key, and the key is saved without spaces round it. The panel stays open with what was typed when the key is refused. No unique index: a site that already has two items with one key must not have a migration fail; one of them is renamed (until then neither saves). Umbraco refuses a duplicate dictionary key (a duplicate-key status from its dictionary service). (owner delegated to Umbraco parity, 2026-11-28, Phase 10m) | ZA-319 |
| D204 | **The admin's light or dark theme is kept in a cookie and applied before the page is drawn.** Radzen's `CookieThemeService` (`AddRadzenCookieThemeService`, cookie `ZauberAdminTheme`, a year, `SameSite=Lax`, path `/`) writes the toggle's choice and is started in `SectionLayout`; `App.razor` reads the cookie on an admin request and sets the theme before `RadzenTheme` writes its stylesheet, so the dark admin has no light first paint. Only one of Radzen's theme names is used (`AdminTheme.FromCookie`, public). It is per browser, as the toggle was; Umbraco keeps its back-office theme in the browser too. (owner delegated to Umbraco parity, 2026-11-28, Phase 10m) *The theme names are Radzen Standard's since D505 (`AdminTheme.Light`, `AdminTheme.Dark`); a material cookie is mapped and written again.* | ZA-319 |
| D205 | **Radzen's markup that axe reports is worked round from ZauberCMS's side where Radzen gives a way.** The colour pickers take `ShowArrow="false"` (the arrow is a button inside the picker's `role="button"`; the swatch opens it by click, Enter or Space). The trees' open-node wrapper (`<div class="rz-expander" role="presentation" aria-hidden="false">`, which no parameter reaches) loses its `aria-hidden="false"`, the attribute's default, in `BaseTree.razor.js`, which already serves every tree (D155). Radzen 13.4 (the latest, also .NET 10) renders the same, so no package change; the tree's markup is one to report to Radzen. Umbraco's back office has no third-party tree to work round. (owner delegated to Umbraco parity, 2026-11-28, Phase 10m) | ZA-311 |
| D206 | **An assembly without a file of its own (a single-file publish bundles the assemblies and their satellites) has its admin languages found by asking the runtime for each culture's satellite.** `AssemblyTextLayer.SatelliteCultures` reads the folders beside an assembly as before and, when `Location` is empty, probes `GetSatelliteAssembly` for each culture .NET knows (once per server). Reproduced: a single-file publish of the dev site with a French `ZauberText` file listed only the default and English; it lists Français now. The single-file analyser's warning on `Location` (which stopped a single-file publish of the dev site building) is suppressed with that reason. Umbraco reads its language files from disk or embedded resources, so it has nothing like it. (owner delegated to Umbraco parity, 2026-11-28, Phase 10m) | ZA-333, D181 |
| D207 | **A side panel's title names what it edits.** "Edit block: {name}" and "Add block" (the Block List), "Settings: {property}" ("Edit Settings" for a property not named yet), "Add Tab" and "Edit tab: {name}" (Structure and the role page); the other panels already did ("Edit {page}", "Choose Media"). A screen reader hears the title when a panel opens (D154), and two stacked panels no longer share a name. Umbraco's side panels and modals name the item in their headline. (owner delegated to Umbraco parity, 2026-11-28, Phase 10m) | ZP-022 |
| D208 | **A page that edits an item names it in the browser's title: "{name} - {section}".** Content ("Home - Content"), media items and folders ("red.png - Media"), content types ("Blog Post - Structure"), users and roles ("Editors - Users"); the page's former title while it loads or creates one. The media form sets it only on its page, never in a panel. Umbraco's back office titles a workspace with the item's name and its section. (owner delegated to Umbraco parity, 2026-11-28, Phase 10m) | ZP-024 |
| D209 | **At its most items a picker of one item replaces it, and a picker of more says it is full.** A content or media picker whose maximum is 1 offers "Replace Content"/"Replace Media" once it holds one, and the new pick replaces it; one whose maximum is more disables its add button at the maximum, with the caption "You can pick up to {n} items: remove one to pick another" tied to it by `aria-describedby` (`PickerLimit`, internal). A pick past the maximum that comes another way is still refused. Umbraco's single-item pickers replace their item, and a full multi-item picker offers no add. (owner delegated to Umbraco parity, 2026-11-28, Phase 10m) | ZP-026 |
| D210 | **The Block List is sorted and added to with the keyboard: a "Move … up" and "Move … down" button on each block, and a button above each block that adds one there.** The drop zone between blocks is a `<button>` ("Add a block before {label}") that shows its + when the keyboard reaches it as when the mouse does, and is still where a dragged block is dropped; the first block cannot move up and the last cannot move down. After a move the focus stays on the pressed button, on the block in its new place (the other move button at an end of the list); after a delete it goes to the block that took the deleted one's place, else the one before it, else "Add New Block"; a visually hidden status region says what happened ("… moved to position 2 of 5", "… added at position 3 of 4", "… removed"). Dragging still sorts with the mouse. Umbraco's Block List has an inline "add" button between blocks that is a real, focusable button (`uui-button-inline-create`); a reorder the keyboard can do is what WCAG 2.1.1 asks, given here by buttons rather than a keyboard drag mode, which would take the arrow keys from the page and Radzen. The guard test's exemption for the drop zone is removed. (owner delegated to Umbraco parity, 2026-11-28, Phase 10n) | ZA-318 |
| D211 | **Each block is a group named by its label, and every button of a block says which block it is for; an unpublished block says so in words.** The label (D212, else the block's name, else "Block two") is shown above the block's preview and names its `role="group"`; Edit, Delete and the move buttons are "Edit {label}", "Delete {label}", "Move {label} up"; an unpublished block shows "Unpublished" beside its label (it was told by colour and an unnamed icon only), and its Edit button is described by it. `BlockListItem` gains `Label`, `Count`, `OnMoveUp` and `OnMoveDown` (additive). Umbraco names each block in its list by its label and marks an unpublished one with a tag. (owner delegated to Umbraco parity, 2026-11-28, Phase 10n) | ZA-318, ZP-025 |
| D212 | **A block's label template is a setting of its element type (`ContentType.BlockLabel`, a nullable column, migration `AddContentTypeBlockLabel` on the three providers), set in Structure > the element type > System tab > "Block label".** It is copied by `MapTo` (so a save and a copy of the type keep it), carried by an export, and an import of a package made before it (no `BlockLabel`) keeps the type's own; an empty one in a package clears it. Umbraco keeps the label on the block type in the Block List data type; ZauberCMS has no shared data types (each property has its own editor settings), so the element type is the one place every list that uses it shares. Rejected: a label per element type in each block list's settings (no migration, but set again on every property that lists the type), and a JSON field of the type (it has none; the column is typed and exported as the other settings are). (owner, 2026-11-28: build ZP-025 Umbraco-style; place decided here) | ZP-025 |
| D213 | **The template is text with property aliases in double braces, `Q: {{question}}`, shown as plain text: an alias (ignoring case; the type's and its compositions' properties) is the block's value for it, `{{$index}}` the block's place from 0 and `{{$position}}` from 1, the rest as written.** A value's HTML tags are removed (scripts' and styles' content too; a "<" that starts no tag stays), entities decoded, control characters and runs of white space made one space, invisible formatting characters dropped (the zero-width joiners kept), and the label is cut at 150 characters at a word, ending "…" (`BlockLabelText`); Blazor shows it as text, so neither a value nor a formatter can add markup. A template that names properties, none of which has a value yet (a new block), gives no label, so the block's name is shown: "Q:" alone says nothing. Umbraco 14+ writes labels in Umbraco Flavored Markdown (`{=alias}`, `{umbValue: alias | stripHtml | truncate:30}`, `${ … }` expressions); `{{alias}}` is its earlier (AngularJS) label syntax, which the owner named, and ZauberCMS strips and cuts every value itself instead of filters. Filters and expressions can be added to the same syntax later without changing stored templates. (owner delegated to Umbraco parity, 2026-11-28, Phase 10n) | ZP-025 |
| D214 | **A value becomes label text through a discovered `IBlockLabelValueFormatter` for its editor's alias (a site's or plugin's own wins over ZauberCMS's; of two of its own the first, with a warning; one that cannot be built is logged and left out), else `BlockLabelText.FromValue`; the label is written by `IBlockLabelService`, scoped and replaceable.** `IBlockLabelValueFormatter` (Core, `Content.Interfaces`: `EditorAlias`, `FormatAsync(BlockLabelValueContext)`) is found as `INestedContentReferenceProvider` is (public, scanned assemblies, constructor injection); ZauberCMS ships the content picker's (the pages' names), the media picker's (the items' names) and the date picker's (the date in the admin's culture). The default shows a value's plain text, a JSON list's words joined with ", ", nothing for an id or a JSON object. A formatter that throws is logged and the value shown as the default would. `IBlockLabelService.GetBlockLabelAsync(GetBlockLabelParameters)` (default `BlockLabelService`, `FormatValueAsync` virtual). Umbraco renders picked items' names in a label with its `{umbContentName: alias}` component, and packages add UFM components and filters of their own. (owner delegated to Umbraco parity, 2026-11-28, Phase 10n) | ZP-025 |
| D215 | **The element-type chooser does not search by the label.** Umbraco's Add Block dialog searches by the block type's label; ZauberCMS's chooser lists element types (a template is aliases, not words someone types) and keeps searching them by name, as Umbraco does when no label is set; it is Phase 10m's (ZA-316) in this round. (owner delegated to Umbraco parity, 2026-11-28, Phase 10n) | ZP-025, ZA-316 |
| D216 | **The focus never falls to the page, rows that repeat say which row they are, and kinds and states are in words (the rest of ZA-318).** After a tree's context-menu item has run, a tree whose focus was lost takes it back (a side panel the item opened keeps it, D154); a tree whose top level is rebuilt with new items is a new `RadzenTree` (Radzen kept removed nodes, and `aria-activedescendant` named one after a media save) and takes the focus back when it had it, and its items, a folder's children too, are selected by type and id (a save reloads them as new objects, and the open item stays selected); a removed list item hands the focus to the next item's same control, else the previous one's, else the list's add control (`data-zauber-remove`/`data-zauber-list`/`data-zauber-list-add` and `RemovalFocus`, read by the admin's `admin-accessibility.js`, which a plugin's list can use); a property row's controls are named with the property's name (the content type and role pages); the Open Graph image picker and the navigation editor's tree are tied to their field's name; `TailwindAlert` says its kind as visually hidden text; Radzen 13's select-all check box is named with `SelectAllText` (copied by the admin's script onto the focusable box, which Radzen leaves unnamed); the editor card's text uses the theme's `--rz-on-base` (5.25:1 in the dark theme, 3.97:1 before). Umbraco's back office returns the focus to the item or list after a delete and names each row's actions with the item. (owner delegated to Umbraco parity, 2026-11-28, Phase 10n) | ZA-318 |
| D220 | **The content and media pages have an "Actions" menu with the tree's context menus for their item, and the tree and the page take them from one place.** The button is in the page's header (`Admin/Shared/EntityActionsMenu.razor`): the content editor (right of the "Last updated" line under the name), the list view (beside "Edit"), the media item and the media folder (beside "Create Folder"); not in a side panel (a block, the list view's "Edit") and not for an item not saved yet. Its items are the discovered `ITreeContextMenu`s, through `TreeContextMenuSource` (internal), which `BaseTree` now uses too: the items the user may use (a type with `[Authorize]` only for those who pass it, D67), the section's then those listing the item's tree (`ContentTree`, `MediaTree`), each group by `SortOrder` and each item once (a tree listed an item for both twice), an item whose constructor or access check throws left out and logged once (ZA-374: it took the tree, and now every page, with it), `CanShowContextMenu` asked for the item, and the action run with the same handling (logged, "Action failed", ZA-081), so a plugin's item is in both places with nothing registered (rule 3). A plugin page for its own item uses the component with `Item`, `TreeAlias` and `Section`. Umbraco registers an entity action once for its entity type and lists it in the tree's "…" menu and in the workspace's "Actions" menu (Umbraco 14+'s workspace entity action menu; Umbraco 8–13's editor "Actions" menu was the tree's menu for the node). Rejected: a second interface for page actions (a plugin would write each item twice; Umbraco has one), a button per action in the header (it fills the header; Umbraco has one menu). (owner, 2026-11-28: asked directly, "build ZP-021 Umbraco-style"; Phase 10o) | ZP-021, D67, D155 |
| D221 | **An item says whether it is in the page's menu with `ITreeContextMenu.ShowInActionsMenu`, a default interface member that is true; the built-in Refresh items are the only ones that set it false.** Additive (D18): every existing item, a plugin's included, is in both places without a change, and a test pins which built-ins opt out. C# maps a default member on the class that lists the interface, so items that share a base class put `public virtual bool ShowInActionsMenu => true;` on the base and override it (ZA-379). Refresh clears the tree's cached nodes and reloads them, which a page does not show. Umbraco has no switch (an entity action is listed wherever its entity type's actions are, and its conditions decide); ZauberCMS's `CanShowContextMenu` cannot tell where it is asked from, so a property says it. Rejected: a method with the item (`CanShowInActionsMenu(args)`: `CanShowContextMenu` already decides per item, and nothing built in needs it per item), an attribute (a property is found and documented with the interface). (Phase 10o) | D220, D18 |
| D222 | **The menu acts on the stored item, read when the menu opens, as its tree gives it; never on the page's unsaved copy.** A live page or media item is read from the store (unpublished and binned items included, not cached) and given as `args.Value` with the section's and its tree's items; a page in the content recycle bin, which the bin's tree opens, is given as the bin's `TreeBranch` with the bin's items only (Restore, Delete), as the bin's tree has them (a section's item never acts on a binned item); a binned media item likewise with the media bin's. So a Move or Culture saves the stored page, not the edits on screen. Radzen builds `TreeItemContextMenuEventArgs` for its tree's nodes only (`Value` and `Text` have internal setters): `TreeContextMenuSource.ArgsFor` sets them by reflection, in one place, with a test that fails if Radzen changes them; the interface keeps its signature (changing it would break every plugin's item, D18). Umbraco's entity actions get the entity's unique id and act on the server's copy, not the workspace's unsaved values, and a trashed item's workspace offers Restore and Delete. (Phase 10o) | D220, D3 |
| D223 | **After an action the page shows what is stored; a page whose item went to the recycle bin or was deleted, from its Actions or the tree, goes to its parent's page while the parent is live, else to the section.** The content page (`EditContent`, the editor and the list view) now listens for deletes (it showed the binned page, without Save), a media item's page and a folder's page went to the Media section; all three use `EntityPages` (internal). A page in the bin stays when another item goes to the bin, a page above it included (ZA-376: the pages binned together share one stamp). A delete made by another user says so as the page leaves ("{page} was moved to the recycle bin by {user}", ZA-375): the event reaches every editor's page, and a page that changes under someone needs a word. A permanent delete no longer reloads the admin (ZA-373). The list view loads its list again when its page or a child changes (ZA-377). A change other than a delete reloads the content editor as before (its breadcrumb shows a Move's new place), which drops unsaved edits as a change from the tree does (ZA-372, recorded); the media page's save keeps the stored folder and sort order, so it no longer undoes a Move or Sort made after it was opened (ZA-370). Umbraco 8–13's delete dialogs send the open editor to the parent when the deleted item is the one being edited (to the section's start for a root item). (Phase 10o) | D220, ZA-370, ZA-372, ZA-373, ZA-375, ZA-376, ZA-377 |
| D224 | **The button is a WAI-ARIA menu button, and the menu is Radzen's context menu, as the tree's is.** "Actions" with a caret (the visible text is the name, WCAG 2.5.3), `aria-haspopup="menu"`, `aria-expanded` while its menu shows (from `ContextMenuService`'s open and close, which every menu of the circuit shares); Enter, Space and the arrow keys down and up open the menu below the button (a key's click has no position, so the button's is read), with its first item focused; Radzen runs it with the arrows, Enter and Escape, and Escape gives the focus back to the button. A side panel an item opens gives the focus back to the button (D154); after an action whose confirm closed or whose reload rebuilt the page round the button, the focus goes to the button (the page's new one) instead of the page. Umbraco's workspace action menu is a button with a popover menu, reached and run with the keyboard. Rejected: Radzen's `RadzenMenu` (a menubar of one item is not a menu button), a split button (there is no main action). (Phase 10o) | D150, D154, D155 |
| D230 | **A validation message can name the field it is about: `ValidateResult.FieldErrors` (`AddFieldError(field, message)`) beside `ErrorMessages`, and `ResultMessage.Field` (`AddMessage(message, type, field)`) on a service's result; the key is the property's name, a FluentValidation path, or a `ValidationFields` key.** `ErrorMessages` keeps the messages about no field, so an `IValidate<T>` written before fields compiles and shows as before; `IsValid` and `AllMessages` read both lists, and `ValidateService.CanSave(item)` (the notifications) shows `AllMessages`. `ValidationFields.PropertyValue(propertyTypeId)`, `PropertyName(id)` and `DictionaryText(languageId)` key what has no property of its own; Identity's errors are keyed by their code (`ToResultMessages`). The built-in validators and the save methods key the messages that name a field (the name, a required property, an unnamed property, a dictionary text, the URL taken, the type alias taken, a property alias used twice, the language, no file, a user name or address, the passwords); an upload refused for its type, size or contents stays a notification. Rejected: the field messages in `ErrorMessages` too, matched by text (a validator's own field list would have to repeat each message, and two fields with one text could not be told apart), and keys as message prefixes. Umbraco's property validation and server-side validation errors name the property they belong to (its `ModelState` key, a JSON path in the new back office) and the back office shows them under it. (owner, 2026-11-28: "build ZP-023 Umbraco-style", Phase 10p) | ZP-023 |
| D231 | **A property editor's message is shown by its host: the page gives `DynamicContentProperty` the key (`ValidationField`), and the editor's group is marked (`data-zauber-invalid`, `aria-describedby`) with the message under it; a new value clears it; an editor with one input marks it with `Host.AriaInvalid` and `Host.ValidationMessageId`.** So a plugin's editor needs nothing to have its required message under it, and the built-in single-input editors (text, text area, drop-down, numeric, date) mark their input as well. Umbraco's property layout (`umb-property`) shows the property's validation messages under its editor whatever the editor is. | D152, D230 |
| D232 | **An admin form keeps its messages in a `FormValidation` and shows them with `FieldMessage` (under the input, with the id its `aria-describedby` names) and `FormErrorSummary` (a live region at the top: how many fields need correcting, and the messages of no field it shows); after a failed save the focus goes to the first field with a message, on its tab, and each tab's title counts its fields (`FieldErrorCount`).** Every save form that validated through notifications is converted (content, blocks, media, content types and tabs, roles, users and their panels, "Your account", languages, dictionary items, Global Settings, SEO redirects and sitemaps; at the merge after Phase 10q, the Image Cropper's settings); a message of a field the form does not show stays in the summary, and a service's message of no field stays a notification. The pieces are public in `ZauberCMS.Components.Shared` for plugin forms; `zauber-theme.css` and `zauber-components.css` style them (R1.5; `validation.css` until then, so a plugin's form gets it). Umbraco marks the invalid properties, shows the count on the tabs, and keeps the failed save's notification; WCAG 3.3.1 asks that the error is identified in text, at the field. | D150, D154, D230 |
| D233 | **`ValidateService<T>` runs the `IValidate<T>`s only, as it always has; FluentValidation runs where a form asks for it (`<FluentValidationValidator/>` in an `EditForm`, or `FormValidation.Add(validator.Validate(model))`, keyed by `PropertyName`).** Services.md said it ran FluentValidation's validators too, which it never did; running them now would add rules (the user's email format) and FluentValidation's own messages to the admin's saves. The doc is corrected. Umbraco runs its property editors' validators and its own model validation, not a second validation library's. | D230 |
| D234 | **No pattern (regex) check per property yet: a property is required or not, as before; a pattern with its own message, as Umbraco's property "Validation" setting has, is proposed (ZP-070).** It needs a setting on the property, its editor in Structure and a check in the page and user validators; the key it would use (`ValidationFields.PropertyValue`) is in place, so a site's `IValidate<Content>` can do it today. **Superseded: built in Phase 10t (D270–D272).** | ZP-070 |
| D240 | **An Image Cropper property editor (`ZauberCMS.ImageCropper`) holds one image from the media library, its focal point and the crops its settings define; crops on the Media Picker are not built now (ZP-080).** The settings are Umbraco's Image Cropper data type: a list of crops, each an alias, a width and a height (`ImageCropperSettings`, in Core so a view reads them; an alias is needed and unique without case, a size inside ImageResize's bounds). Umbraco has both an Image Cropper editor (its own uploaded file) and crops on Media Picker 3 (local crops on a picked media item); ZauberCMS keeps every file in the media library (one copy, the recycle bin, restrictions, the usage search, which finds the value's media id), so its cropper picks a media item, as Media Picker 3 does, and stores the crops on the property, as the Image Cropper does. Rejected for this phase: crops on the Media Picker (its value is an id list, D30: a new shape every reader of it would have to take; and Phase 10m changes that editor in parallel), and a focal point on the media item itself (Umbraco's media `umbracoFile` cropper, which every use of the image shares: with ZP-080). Not added to the template's starter kit: it has no media to pick. (owner, 2026-11-28: build ZP-020 Umbraco-style; Phase 10q) | ZP-020, D156 |
| D241 | **The value is Umbraco's image cropper JSON with the media id added, and reads safely whatever is stored.** `{"mediaId","src","focalPoint":{"left","top"},"crops":[{"alias","width","height","coordinates":{"x1","y1","x2","y2"}}]}`, fractions 0–1 to four places; `x2`/`y2` are measured from the right and bottom edges, as Umbraco's are (its `CropWebProcessor` reads them so), so a value moved from Umbraco reads the same; no focal point is the centre, a crop without coordinates follows the focal point; no image is an empty value. `ImageCropperValue.Parse` never throws: empty or unreadable is no image, a Media Picker's value (`["id"]` or a bare id: the editor was changed) is that image, other text is the image's address (as Umbraco's converter reads a plain string), a focal point or coordinates outside the image are dropped. The editor writes every crop of the settings; `ApplySettings` gives a read value the settings' crops in their order and sizes, keeping coordinates by alias (Umbraco's `ApplyConfiguration`); `GetImageCropper(Async)` applies them when the content's type is loaded. `src` is kept for reading without a query; the editor and `GetImageCropperAsync` take the media item's address now (a replaced file). No schema change. (owner delegated to Umbraco parity, Phase 10q) | ZP-020 |
| D242 | **Crops are served by a crop step of ZauberCMS's in front of ImageResize, with Umbraco's query string: `rmode=crop` and `rxy=left,top` or `cc=x1,y1,x2,y2`, with `width`, `height`, `quality`.** ImageResize (the resizer since before the rework, D63) only fits an image inside a size; Umbraco's ImageSharp middleware crops with `rmode=crop`, a centre `rxy` and its `cc` processor. `ImageCropMiddleware` (internal; after the restricted-media check, so restricted and recycled media stay refused, and after the media security headers) takes a GET or HEAD under ImageResize's content roots and extensions with `rmode=crop`, or with `cc` or `rxy` and no `rmode`; everything else (`?width=`, the admin's `rmode=max`) goes on to ImageResize unchanged. Every value is checked (a whole size and a quality inside ImageResize's `Bounds`, fractions 0–1, `cc` leaving an area, one value each; 400 with the reason otherwise) and the fractions are read to four places, so the copies a visitor can make are bounded as `width` already bounds them, and the cache's `MaxCacheBytes` holds. The image (`MaxSourceBytes`, at most 100 million pixels) is turned by its EXIF orientation first, as the browser shows it and the editor chose on (Umbraco's `CropWebProcessor` turns its coordinates the same way), cut (the coordinates, then the size's shape round the focal point, or inside coordinates round their centre), scaled down to the size (never up unless `AllowUpscale`: then the shape at the area's own size) with ImageResize's Mitchell filter, and written as the original's kind (JPEG and WebP at the quality, PNG; any other kind as PNG). The copy goes through the resized-image cache (`ResizedImageCache`: in the image's own folder, removed with the image, D63), keyed by the image's path, size, quality, date and length and the crop; one copy is made at a time per key, as many at once as the server has processors (a decode holds the whole image), and one that every waiting visitor has left before it starts is dropped; it is served with ImageResize's response cache headers and an ETag (304). Rejected: a change to ImageResize (another product's release, as in D63), and ImageSharp (a second imaging library and its licence). Release notes: a URL with `rmode=crop` that ImageResize only fitted now crops. (owner delegated to Umbraco parity, Phase 10q) | ZP-020, D63 |
| D243 | **Views write crop addresses with helpers, through a replaceable `IImageUrlGenerator`.** `value.GetCropUrl(alias)` (the crop at its size: its coordinates, else round the focal point; null for an alias the value lacks), `GetCropUrl(width, height)` (any size round the focal point), `media.GetCropUrl(width, height)` (a Media Picker's image from its centre), `GetCropArea` (the area as fractions), and `content.GetImageCropperAsync(alias, mediaService)` / `GetImageCropper(alias)` to read the value; the centre writes no `rxy`, as Umbraco's `GetCropUrl` writes none. `IImageUrlGenerator` (`ZauberCMS.Core.Media.Interfaces`) is Umbraco's interface of the same name; the default `ImageResizeUrlGenerator` (public, `Default`, virtual) writes ZauberCMS's query string and is registered as a singleton that a site replaces after `AddZauberCms` for media served from elsewhere (a CDN or bucket that resizes), and passes to the helpers (`GetCropUrl(alias, generator)`), since a static helper has no services (as D140's). The addresses are the media item's, relative to the page's base address, so they keep a path base (D101). (owner delegated to Umbraco parity, Phase 10q) | ZP-020, D101 |
| D244 | **The editor sets the focal point and each crop's area with the pointer, the keyboard or number boxes, and previews the crops without asking the server.** Click or drag on the image for the focal point (a button: arrow keys 1%, Shift 10%; two boxes in percent); a card per crop (a button, `aria-pressed` while open) shows the area the site will show with CSS from the calculation the crop step uses (`ImageCropMath`), so a key press makes no server copy; an open crop's area is a button over the image: drag it or its corner (the shape kept), or the arrow keys to move it and `+`/`-` to resize it round its centre, or the left, top and width boxes; "Follow the focal point" clears it, "Done" or Escape closes it (Escape on the area is the editor's, so a block's side panel stays open, D154). A `role="status"` region reads out what a key changed; the focus moves to the area when a crop opens (and when its area is cleared) and back to its card when it closes. Pointer dragging is a small module (`ImageCropperProperty.razor.js`, imported from `_content`, no build chain), which also keeps the arrow and `+`/`-` keys from scrolling; the keys are handled in the component. CSS numbers are written the invariant way in any admin language. The image is shown through the crop step (1600 px wide, turned by its EXIF orientation), so the fractions are of the image as the site cuts it. Umbraco's cropper is the same in kind (a focal point to drag, a crop area with a zoom slider per crop, thumbnails of the crops); the D150–D156 keyboard and screen-reader bar is ZauberCMS's. (owner delegated to Umbraco parity, Phase 10q) | ZP-020, D150–D156 |
| D250 | **A resized copy is turned by the photo's EXIF orientation, as the browser shows the original; ZauberCMS fixes it in its own pipeline, in front of ImageResize's codec.** ImageResize's `SkiaCodec` decodes with `SKBitmap.Decode`, which does not turn the image, and writes no EXIF, so every `?width=` copy of a phone photo stored on its side (the admin's thumbnails included) was on its side, and an upload over `MaxImageSizeInPixels` was stored that way for good (ZA-390). The resizer (`IImageResizerService`, which ZauberCMS already builds with its cache, D63) gets `OrientingImageCodec` (internal) round the registered codec: an image whose orientation needs no turn goes to ImageResize's codec as before (the same bytes, the same copy); a turned one is decoded and turned as the crop step turns it (D242, `ImageCropProcessor.DecodeUpright`), fitted inside the size by ImageResize's own formula (never bigger unless `AllowUpscale`), scaled with its Mitchell filter and written as the original's kind (JPEG and WebP at the quality, PNG; any other as PNG). Its probe gives the size as shown, so an upload records the width and height a visitor sees and one over the largest size is fitted the right way round and stored upright; an upload under it is stored as uploaded, EXIF and all (the browser turns it). Only ImageResize's `SkiaCodec` is wrapped: a codec a site registers in its place is the site's and is used as it is (it may turn images itself). The copies' cache keys keep their scheme, and their folder per image (D63, so a permanent delete still removes old and new), but the resizer's copies get new names once (`|upright` added to the source signature): a copy of a turned photo made before the update was on its side and would have been served until the original changed; the old files stay in the image's folder until the image goes or `MaxCacheBytes` removes them, and every image is resized again once after the update. The crop step's copies were always turned and keep their names. Umbraco's ImageSharp.Web turns images by their EXIF orientation when it processes them (its `AutoOrient`). Rejected: a change to ImageResize (another product's release, as D63 and D242 decided), sending every resize through the crop step (two code paths for one fit, and ImageResize's cache, ETag and limits are what sites configure), clearing the whole cache at the first start (a job at start-up and a moment with no copies at all; new names do the same lazily), and leaving the old copies (the fix would not show for any photo resized before). (Phase 10r, ZA-390) | ZA-390, D63, D242 |
| D251 | **A Media Picker's pick can carry its own focal point and crop areas, stored in Umbraco's Media Picker 3 shape only once one has them; every value stored before reads as it is.** The value stays the JSON array of ids (D30) while no pick has a focal point or an area of its own, so a picker that uses no crops, and every site's stored values, are unchanged and consumers' readers keep working; once an editor sets one, the picker writes Umbraco's array of picked items, `[{"mediaKey":"…","focalPoint":{"left","top"},"crops":[{"alias","width","height","coordinates":{"x1","y1","x2","y2"}}]}]` (only crops given an area are stored; the settings give the rest, as Umbraco's `ApplyConfiguration` does). `MediaPickerValue.Parse` (public, `ZauberCMS.Core.Media.Models`, with `MediaPickerItem`) reads empty, a bare id (before D30), the id array, the object array, a mix of both, Umbraco's own value (`key`, `mediaTypeAlias` ignored) and `mediaId` for `mediaKey`; it never throws, keeps the first pick of an id, and drops a focal point or area outside the image. `ToPickerIds()` reads the ids of either shape, so `GetMediaItems`, `GetValue<List<Guid>>`/`<Guid>`, the usage search (which finds the id in the text), the SEO and sitemap pickers and the content type's and redirect's id readers take both with no change; an id array with an unreadable entry now gives its readable ids instead of none. No schema change. Umbraco stores Media Picker 3 values as that array of `{key, mediaKey, mediaTypeAlias, crops, focalPoint}`, always; ZauberCMS writes it only when there is something to store, so updating ZauberCMS changes no value. Rejected: always writing objects (every picker's stored value would change shape at its next edit, breaking a site's own reader of `List<Guid>` for no gain), a second property for crops (a site would need two properties for one image, which is what this removes), and a migration of stored values (nothing to migrate: both shapes read). (owner delegated to Umbraco parity, Phase 10r, ZP-080) | ZP-080, D30, D240, D241 |
| D252 | **A media item has a focal point of its own, set on its media page; its crops follow it wherever it is used.** Stored in the item's `ExtendedData` under `FocalPoint` (`{"left","top"}`, fractions to four places; the centre is none), read and set with `media.GetFocalPoint()` / `SetFocalPoint(…)` (`ImageCropperExtensions`), so no schema change. The media page of an image the crop step can cut (a saved JPEG, PNG, WebP, GIF or BMP) shows a "Focal point" row with the Image Cropper's editor on it (`FixedImage`, no crops) in place of the preview; it is saved with the page. It is the default of every crop of the image that has no focal point of its own: a Media Picker's pick (D251), `media.GetCropUrl(width, height)` (until now "from its centre"; the centre still when none is set), and the Open Graph image (ZA-401). The Image Cropper's own value keeps its own focal point (D241): it is a property's choice, as Umbraco's Image Cropper's is. Umbraco keeps a media item's focal point in its `umbracoFile` cropper value and Media Picker 3 picks fall back to it (`MediaWithCrops`: local crops, then the media's). Rejected: a column on `Media` (a migration for a value `ExtendedData` holds; the coordinator asked for none), the media item's own crops (Umbraco's media cropper also defines crops per media type; ZauberCMS's media items have no types to define them on, and the picker's settings do it). (owner delegated to Umbraco parity, Phase 10r, ZP-080) | ZP-080, D240 |
| D253 | **The Media Picker's settings define crops and whether a pick has its own focal point, and each picked image gets a crop button that opens the Image Cropper's editor in a side panel.** `MediaPickerSettings` now extends Core's `MediaPickerCropSettings` (`Crops`, `EnableLocalFocalPoint`: Umbraco's Media Picker 3 `crops` and `enableLocalFocalPoint`), so a view's helper reads them without the admin; the crop list is the Image Cropper's (`ImageCropDefinitionsEditor`, extracted from its settings and shared, with the same checks: an alias needed and unique, a size inside ImageResize's bounds). With either set, each picked image the crop step can cut has an `IconButton` ("Focal point and crops of {name}", in `PickerItem`'s new `Actions` slot, so the picker's markup gains one attribute) that opens `MediaPickerCropPanel` ("Crops: {name}"): the Image Cropper's editor (D244, with its keyboard, live region and focus handling) on that image, with three new parameters on `ImageCropperProperty` (`FixedImage`; `InheritedFocalPoint`, the media item's, shown and followed while the pick has none, with "Use the media item's focal point" as the reset; `AllowFocalPoint`, false when picks have none of their own). Each change goes to the picker's value at once, as the cropper's do, so a block's side panel keeps or drops it with the block's other edits; "Done" or the panel's close ends it, and the side panel gives the focus back as every panel does (D154). Removing a pick drops its crops. Umbraco's Media Picker 3 opens a picked image's crops and focal point from the pick, in a side panel. Rejected: the crops inline under every pick (a picker of several images would be a page of croppers), a separate editor type (Umbraco has one Media Picker; a site would change every property's editor to get crops). (owner delegated to Umbraco parity, Phase 10r, ZP-080) | ZP-080, D154, D244 |
| D254 | **Views read a Media Picker with its crops through `content.GetMediaWithCropsAsync(alias, mediaService)`, which gives `MediaWithCrops`, as Umbraco's published Media Picker 3 value does.** Each pick in order, its media item loaded (cached; gone or recycled items left out), as `MediaWithCrops` (`Media`, `Url`, `LocalCrops`: an `ImageCropperValue` of the image with the pick's focal point, else the media item's, D252, and the property's crops with the pick's areas, from the content type's settings when it is loaded with the page, as `GetImageCropper` reads them), with `GetCropUrl(alias)` and `GetCropUrl(width, height)` as the cropper's (D243). With "Focal point per item" off, a pick's stored focal point is not used. `GetMediaItems`/`GetMedia` are unchanged (the media items). `media.GetResizeUrl(width, height)` is new: a media item fitted inside a size through the generator (so signed when the site signs, D255), for the hand-written `?width=`. Umbraco's `MediaWithCrops` has `Content` and `LocalCrops`, and its `GetCropUrl` takes local crops first. (owner delegated to Umbraco parity, Phase 10r, ZP-080) | ZP-080, D243 |
| D255 | **With `Zauber:ImageResize:HmacSecretKey` set, every resize or crop address ZauberCMS writes is signed, and one without a valid signature is refused with 400, as Umbraco's `Imaging:HMACSecretKey`.** The token (`hmac`, Umbraco's and ImageSharp's name) is the first 16 bytes of an HMAC-SHA256, in Base64URL, over the image's path as the server reads it (below the path base, normalised as restricted media are matched: case, slashes, dot segments) and the commands that make the server cut or size it (`cc`, `height`, `quality`, `rmode`, `rxy`, `width`, by name, values as written); other values (`v=`) are left out, as they change nothing the server makes. `ImageResizeUrlGenerator` signs when the site's settings have a secret (its new constructor takes `IOptions<ZauberSettings>`; the parameterless one and `Default` sign nothing; `protected Sign(url)` for a subclass's own query). `ImageSignatureMiddleware` (internal) sits after the restricted-media check (a restricted or recycled image is refused for its sign-in first) and in front of the crop step and ImageResize, and checks exactly what they serve (ImageResize's content roots and extensions, `EnableMiddleware`, GET and HEAD): an address with a command and no valid signature gets 400 ("not signed, or its signature does not match"), logged at Debug only (anyone can send these); the original, with no command, needs none. A signature for the path with the path base (an absolute address) is taken too, so an address written either way works under a path base (D101). The admin's own image addresses (picker thumbnails, the media dashboard, folder and tree, the media page, the cropper) and the Open Graph image go through the generator, so turning signing on breaks nothing ZauberCMS writes; a site's hand-written `?width=` is refused, as in Umbraco, and `media.GetResizeUrl` replaces it. The setting: empty (the default) is off, so existing sites and their addresses keep working; set, it must be at least 32 characters (spaces round it not counted), or the start stops naming the setting and the length, never the value (D48: a short secret works but can be guessed, so it is a failure, not a warning). Changing it makes the addresses written before fail until their page is rendered again (Umbraco warns the same). Umbraco's ImageSharp middleware refuses an address with commands and no valid HMAC with 400, and its `ImageSharpImageUrlGenerator` adds the token; Umbraco's key is bytes from Base64, ZauberCMS's a string (its UTF-8 bytes), as its other secrets in configuration are. Rejected: serving such a request unresized (a page would show originals of any size without a word; Umbraco refuses), signing the whole query (a cache-buster or tracking value would break it), an allow-list of sizes (not Umbraco's, and each crop is its own size), and a warning for a short secret (a guessable signature is no protection). (owner delegated to Umbraco parity, Phase 10r, ZP-081) | ZP-081, D48, D101, D242, D243 |
| D256 | **The crop helpers a view or component calls without a generator use the site's registered `IImageUrlGenerator`, in a request or a circuit; outside one, ZauberCMS's resizer as before.** D243 had them use `ImageResizeUrlGenerator.Default` unless a generator was passed, since a static helper has no services: with signing (D255) every such call would write an address the server refuses, and a site's own generator (a CDN) had to be passed to every call. The generator is set, in the flow of each request (a one-line middleware in `AddZauberCms(app)`) and each circuit activity (`ImageUrlGeneratorCircuitHandler`, as the admin's culture is, D182), in an `AsyncLocal` (`ImageUrlGeneratorScope`, internal); `GetCropUrl`, `media.GetCropUrl`/`GetResizeUrl` read it when given none. Outside a request or circuit (a test, a background job) it is `ImageResizeUrlGenerator.Default`, which signs nothing, so code there passes one. Passing a generator still wins. Umbraco's `GetCropUrl` extensions take the registered `IImageUrlGenerator` from its static service provider. Rejected: a static generator set at start-up (two hosts in one process, as the tests run them, would share it), and requiring the generator to be passed (D243's rule; the signing would fail at every call written as the docs showed). (owner delegated to Umbraco parity, Phase 10r, ZP-081) | ZP-081, D243, D182 |
| D260 | **Every editor that saves with a button asks "Discard changes?" before its unsaved edits are dropped, and a panel's "Discard changes" discards.** Besides the content editor and the media form (D201): the content type, element type and composition page, the role page, the user page, Global Settings, "Your account" (its admin language too), Create media (files chosen), and the panels that edit something (a tab, an alias, a property editor's settings, a navigation item, a dictionary item, a language, a redirect, a sitemap, Culture and domains, Public access, Sort, a user's roles, another user's password). Each remembers what it loaded or last saved and compares at the moment: the pages and most panels with `EditedValues` (`Shared`, internal: the values the editor edits as JSON, so lists and nested values count, a value set back is no change, no text and an empty one are the same), the property settings panel by its component's `IContentPropertySettings<T>.Settings` against the settings it was given and against what it held once loaded (defaults it fills in are no change; any settings component, a plugin's too, through the interface). A change in the guard's region that does not render the editor (a content type's property row edits its own part) makes the guard's script ask it again (`UnsavedChangesGuard.RecheckChanges`, `[JSInvokable]`), so the browser's question on a reload is right too. A panel that edited the page's or the list's own object in place now edits a copy kept in a field (a tab, an alias: a panel's parameters are handed in again on every render), its caller puts the object back (a navigation item), or the list reads its rows again when the panel closes unsaved (the dictionary, redirects, sitemaps: a discarded sitemap edit was stored by the list's next save). Umbraco asks before leaving any edited workspace (document types, members, user groups, dictionary items, languages, data types) and before closing a modal with changes. (owner delegated to Umbraco parity, 2026-11-28, Phase 10s) | ZP-040, D201, D202 |
| D261 | **A page leaves without the question when nothing on it can still be saved: its item was binned or deleted (from the page, the tree or by someone else), or it was just saved before a full page load.** `UnsavedChangesNavigation` (`Shared`, public, scoped, new) goes to an address with `NavigateWithoutAskingAsync(uri, forceLoad, replace)`: every guard on the page and in the panels over it lets that one navigation go (it is forgotten once reached, or when another navigation is asked about), and with `forceLoad` the browser's own question is not asked. The content page, the media item and folder pages (their item binned), the content type page (deleted, or reloaded after its compositions changed), the role page (deleted, the sign-in refreshed) the user page (deleted, the sign-in refreshed, your admin language changed) and "Your account" (a password changed, the admin language saved) use it; the guard takes the service when it is registered, so a host without it still renders the guard. Umbraco's workspace lets itself be left once its entity is saved, deleted or trashed (its "allow navigate away"). Rejected: a marker in the history entry's state (Back or Forward to that entry later would leave another edited page without asking), the page hiding its editor before it leaves (the panels over it would still ask). (owner delegated to Umbraco parity, 2026-11-28, Phase 10s) | ZA-351, D201, D223 |
| D262 | **A section tree selects the page shown, however it was reached, and a save does not add a history entry.** On every navigation (a click in the tree, Back and Forward, a link in the admin, the address bar, a full page load) and after an editor kept one (Stay), the built-in section trees select the node of the address shown and open the levels above it: Content and Media read the item and mark the levels of its `Path` expanded (`TreeState.NodeExpanded`; Radzen expands a node when its `Expanded` turns true, and each level loads as it expands), Structure's three trees the folders above a type of their kind, Users, the settings trees and `GenericTree` the (top-level) node whose `Url` is the page, the recycle bins a binned item they have loaded; a tree in a dialog (the Move panel's) leaves the section's selection alone; a page with no node (the section's start, a new item, an item in a recycle bin) leaves nothing selected there and the other trees keep theirs; the node of the page shown does nothing when clicked again. This replaces Phase 10m's "node going to and shown" bookkeeping, which knew the page only when the tree went there. Two branches with one id that open different pages (a role under Users and under Roles) are two nodes (`BaseTree` compares a branch's `Url` too). A new page's address replaces the create form's history entry (`replace: true`), and a saved page no longer navigates to its own address, so Back goes where it went before; the same for a new content type. Umbraco's tree syncs to the open document ("sync tree") and its workspace replaces the "create" route once the item is saved. Rejected: the trees reading the address only on a full page load (Back and links are navigations inside the circuit). (owner delegated to Umbraco parity, 2026-11-28, Phase 10s) | ZA-369, D201 |
| D263 | **When a panel's content changes under the focus, the focus goes to the panel, and the content editor then puts it on its name.** The element that had the focus can be rendered away with what it chose (an element type chosen in "Add block" swaps the chooser for the editor in the same panel); the focus then fell to the page, outside the panel that keeps Tab inside it (D154). `BlazoredModal.razor.js` watches the top panel while the focus is in it and, when it falls to the page, gives it to the panel (a dialog named by its title); a click elsewhere or another window keeps its own. The content editor puts it on its name once a type is chosen, in a block panel and on the page. `RemovalFocus` and a tree rebuilt in a panel take the panel's own focus as lost, so they still move it on to their next control (D216). Umbraco opens the block's workspace as a new modal, which takes the focus. (owner delegated to Umbraco parity, 2026-11-28, Phase 10s) | ZA-360, D154, D216 |
| D270 | **A property can be required with a message of its own and have a pattern (a .NET regular expression) with a message of its own, as Umbraco's property "Validation" has them (Mandatory + custom message, Regular expression + custom message); the page's and the user's validators check them on every save.** `PropertyType.RequiredMessage`, `ValidationPattern`, `ValidationPatternMessage` live in the property's JSON (the content type's and role's column), so there is no migration and an export carries them. `ValidateContent` (pages and blocks, compositions' properties too) and `ValidateUser` (the roles' properties) refuse an empty required value and a value that does not match, keyed `ValidationFields.PropertyValue(id)`; `ValidateContentType` and `ValidateRole` refuse a pattern .NET cannot read, keyed the new `PropertyValidation(id)` (a composition's own properties are the composition's to correct). `PropertyPatterns` (Core, public, with `PatternMatch`) holds the rules: `Regex.IsMatch` as Umbraco's server-side `RegexValidator` matches (anywhere in the value unless the pattern has `^…$`), `RegexOptions.CultureInvariant`, a 2-second timeout per value (.NET's `RegularExpressionAttribute` default), and an empty value is not checked (Umbraco checks the format only on a value; empty is "Mandatory"'s). A match that times out, or a stored pattern that cannot be read (an import), refuses the value with a message saying so: the check is never skipped. A custom message is shown as written (plain text, any language; Umbraco's custom messages are not localised either); left empty, ZauberCMS's own in the admin's language. As in Umbraco (whose `ContentService` does not validate properties; the back office does), the services do not run these checks: an import or a site's code that saves directly is not checked. Rejected: anchoring every pattern (Umbraco 8–13's AngularJS `ng-pattern` did it in the editor, its server did not, and a migrated pattern would mean something else), `RegexOptions.NonBacktracking` (no lookarounds or backreferences, which such patterns use), a column per setting (a migration for what the JSON holds). (owner delegated to Umbraco parity, D234's proposal; Phase 10t) | ZP-070, D230, D234 |
| D271 | **Each property row on a content type or role has a Validation button that opens a side panel: Value Required and its message, a pattern from Umbraco's presets or typed, and its message.** The presets are Umbraco's ("Validate as an email address", "as a number", "as a URL", "custom"), written to match the whole value (`^…$`), the URL one with a port and international host names; the row shows the pattern it has ("Pattern: Number", or the expression), the button is named with the property (D216) and described by it. A pattern .NET cannot read is marked as it is typed (with where it fails) and refused by Done; Done keeps what was set (the type is saved with its page's Save), Cancel, Escape and the close button drop it (the button says Save since Phase 10ui-2c, D392). The row keeps its "Value Required" switch; the panel's is the same setting. Umbraco's property settings panel has the same "Validation" group (Mandatory and its message, the regex drop-down with its presets and a box, its message). | ZP-070, D207, D216 |
| D272 | **The property host checks a pattern as soon as the editor reports a value (`DynamicContentProperty.Property`), and the save checks it again.** The message (the property's own, else ZauberCMS's) is under the editor at once, as Umbraco marks a value that does not match while it is edited; required is checked by the save only. An editor needs nothing for it; the content and user pages pass the property. | ZP-070, D231 |
| D273 | **A refused save shows one notification, "Not saved", beside the marked fields and the form's summary, on every admin form: how many fields need correcting and the reasons no field shows (`NotificationServiceExtensions.ShowSaveRefused`).** `ValidateService.CanSave(item, validation)` shows it when a validator refuses the item, each form when its service or its own check refuses the save; `CanSave(item)` shows its messages in that one notification (one per message before); a notification's lines are kept (`white-space: pre-line` in `zauber-theme.css`; `validation.css` before R1.5). "Your account" says what happened in its own status lines (its saves never notify), so it uses `ValidateAsync` and has no notification. Umbraco 8–13's `formHelper` shows one "Validation" notification ("Validation errors must be fixed before the item can be saved") beside the marked properties. Rejected: a summary named after the item ("{0} Error"; a validator's refusal and the service's showed different ones), one notification per message (the content page could show several). (Phase 10t) | ZP-071, D232 |
| D274 | **A domain is checked when it is saved, and Culture and domains shows each refused domain's reasons under its row; the SEO service's redirect refusals name their field too.** `SaveDomainAsync` refuses no domain, one no request could match (a host name or IP address, a port 1–65535 and a path if given, no spaces), one longer than its column, one another domain row has (the same address as requests match it: scheme, case, slashes, a trailing dot and punycode or not ignored), keyed `Url`, and no or an unknown language, keyed `LanguageId`; the panel keys them `Domains[{id}].Url`/`.LanguageId` and saves only the rows that are new or changed (a stored row from before these checks does not block it), says when the page's language was saved but a domain was not, and lets a new row be removed before it is saved. Redirects: `ToUrl` (not a valid target, or one that would loop) and `FromUrl`, and the redirect panel saves itself, so a refused redirect keeps its panel open (ZA-420). Umbraco's "Culture and hostnames" refuses an invalid hostname and one already assigned, under the row. (Phase 10t) | ZP-072, D230 |
| D275 | **A property added on (or moved to) a tab that came with a composition belongs to the type being edited, on a tab of the same name of the type's own, made at its save where the composition's tab is.** The page editor merges the two by alias, as it merges any tab of the same name; Umbraco's document type editor makes a local group beside an inherited one in the same way. A tab renamed in the type editor takes its properties with it, and Cancel leaves its name (ZA-425); Up/Down order a type's own properties on a shared tab among themselves (moving one past a composition's: ZA-429). **Superseded in part: Up/Down move one past the composition's (D300, Phase 10w).** (Phase 10t) | ZA-383 |
| D280 | **A dictionary key is found in any case: the front end's `LanguageKeys` (and `GetCachedAllLanguageDictionariesAsync`) match a key ignoring case and the spaces round it, and a language by its ISO code ignoring case; the key is stored as typed.** One rule for a key with D203 (the save refuses a key another item has in any case): `LanguageKeys?.Get("header")` finds `Header`. Of two items stored before D203 whose keys differ only in case, the first in ordinal order (capitals first) is found, always the same one (there is no creation date to choose the older by). `DictionaryExtensions.Get`'s summary said a missing key gives an empty string; it gives the key itself, as it always has (so a missing item shows on the page): the summary is corrected, the behaviour kept. Umbraco finds a dictionary item by its key in any case (its key lookup is case-insensitive), and refuses a duplicate key. (owner delegated to Umbraco parity, 2026-11-28, Phase 10u) | ZP-041, D203 |
| D281 | **A value longer than its column is refused before it is written, on every provider, with a message that names the field: `SaveChangesAndLog` checks the change tracker's added rows and changed columns against the model's lengths (`Data/ColumnLengths.cs`, internal), after the before-save hooks; a content type import checks the type and all its pages before anything is written.** SQL Server and PostgreSQL failed the save with a database error, SQLite stored the value. The message (`shared_valueTooLong`: "ContentType.Description is 1,501 characters long; it can be at most 1,500.") names the field as the model and an export file do and is keyed to the property when the row is one the save names (D230), so the admin's forms show it at the field or in their summary; for another row the save writes (a page's block) it names the row's item (`shared_valueTooLongOf`); the import's (`content_importValueTooLong`) names the item too; a dictionary item's texts are checked before the item is saved (they are saved one by one after it), keyed to their language's box. A length is counted in UTF-16 code units, as SQL Server's `nvarchar` counts it; a JSON column (`ToJsonConversion`) is measured as its JSON. A column with an index of its own holds less than its length where the index cannot take the whole value: 850 on SQL Server (a 1,700-byte key; seen: a 900-character type name failed) and 2,688 bytes of UTF-8 on PostgreSQL (a 2,704-byte B-tree entry; seen: 1,000 Chinese characters failed), so those are refused with the number that holds there; a length over 4,000 is no limit on SQL Server, where EF makes the column `nvarchar(max)` (`ContentVersion.Snapshot`). A version refused this way is logged by the content save, which goes on without it, as it does for a version that fails. Identity's own stores (users, roles, logins) save without the check: their values fit by construction (D288 widens the one a picker overfilled). Only the changed columns of a modified row are measured, so an older over-long value on SQLite does not block another change. An after-save hook's second save is not checked (a hook that lengthens a value fails as before). Rejected: a check per service and field (every save path and a plugin's would need one), and the lengths repeated as constants (they would drift from the mappings). Umbraco keeps one set of column lengths on every database and checks a document type's name and alias length before its save, and a package that does not fit is refused, not half imported. (owner delegated to Umbraco parity, Phase 10u) | ZA-361 |
| D282 | **Radzen's HTML editor tools are named from ZauberCMS's side, and Radzen stays at 13.3.0.** Its table tools (`RadzenHtmlEditorTableTools`) title their toolbar buttons from the editor's `TableStrings` only, which are empty by default (its right-click menu falls back to Radzen's own text, the toolbar does not): the Editor Notes settings pass `TableStrings` from `HtmlEditorTableTitles` (public, so a plugin's editor can too; a site's translation of Radzen's own key, `radzen_HtmlEditorTable_*`, D93, else ZauberCMS's text in Radzen's words). The colour tools put their title on a wrapper round the colour picker, whose `role="button"` has no name: the admin's script (`admin-accessibility.js`, which already names Radzen's select-all boxes, D216) gives the picker its wrapper's title, in any editor. Radzen 13.4.0 (2026-11-27, the latest, also .NET 10) changes only its charts; its profile menu and HTML editor tools are the same in 13.3.0, 13.4.0 and its main branch (source compared), so no package change (D205's reasoning); the upstream report is ready in "Phase 10u". Umbraco's back office names every toolbar button of its rich text editor. (owner delegated to Umbraco parity, Phase 10u) | ZA-350, D205, D216 |
| D283 | **The header's account menu is a menu button of ZauberCMS's, as the page's Actions menu is (D224): `UserProfile.razor` is a `RadzenButton` (the user's picture, `alt=""`, and an arrow; named "Your account menu", `aria-haspopup="menu"`, `aria-expanded`) that opens Radzen's context menu below it with a click, Enter, Space or the arrow keys (the Actions menu's key script), Escape giving the focus back; a click while its menu is open closes it, and a navigation that closes the menu (Radzen raises `OnNavigate`, not `OnClose`) sets `aria-expanded` back, for the Actions menu too; its arrow, hover and focus ring are drawn in the header's text colour (3:1 and more); "Your account" and "Log out" as before.** **Superseded in part: the menu reads "Your account" and "Sign out", and the button shows the user's initials, named by them first ("AA, your account menu"; UI programme R2.10, RV-77, RV-95, ZA-717).** `RadzenProfileMenu` made its outer list focusable (`tabindex="-1"`) with `role="presentation"` (axe: presentation-role-conflict), which no parameter reaches; taking the attribute off with a script (D205's way) would break the focus Radzen gives that list. Umbraco's back office header has a current-user button that opens the user's panel. (owner delegated to Umbraco parity, Phase 10u) | ZA-350, D224, D72 |
| D284 | **In the content tree a page that is not published as it is (no published version, a draft, in the recycle bin) has its name in italics at full contrast and its icon dimmed, and says its state in visually hidden words (", unpublished", ", has unpublished changes").** The name was dimmed with the icon (opacity 0.6): 3.3:1 on white, under WCAG 1.4.3's 4.5:1 (axe: color-contrast, seen on the sample site's unpublished pages). Umbraco marks such a document in its tree too; WCAG's 4.5:1 for the name is the D150 bar. (owner delegated to Umbraco parity, Phase 10u) | ZA-432, D150 |
| D285 | **No query runs synchronously in an async method, and a test holds the packages to it: `Data/AsyncQueryGuardTests` compiles Core (and the other packages' C#) with Roslyn and fails on a LINQ operator that runs an `IQueryable` (`ToList`, `FirstOrDefault`, `Any`, `Count`, `AsEnumerable`…), a `foreach` over one, a query given where a list is taken (`RemoveRange(query)`), or an EF Core method with an `…Async` twin (`SaveChanges`, `Find`, `BeginTransaction`), in an async method, async lambda or local function or a plain lambda inside them; an operator inside an expression lambda is the query's SQL and passes.** A second test runs it on a fixture with each kind, so it can fail. `Microsoft.CodeAnalysis.CSharp` is a test-only package. CA1849 (sync calls in async methods) does not see EF Core's operators (they are other classes' extension methods). The guard found eleven in async methods: the content, media, language, audit and global-data saves (six), a content type's orphan clean-up (two, one a `RemoveRange(query)`) and the content delete's `RemoveRange(query)` (three); listing sync methods too found an external sign-up's user-name loop (a sync helper called from an async method, ZA-430). (Phase 10u) | ZA-387, ZA-430 |
| D286 | **A content type package's pages are imported as a save makes pages: a root page is at the site's root (`IsRootContent`) after the site's own root pages, each page's `Path` is its ancestors' and its own id, and its URL is normalised and made unique against the site and the package; an export with content holds the type's live pages and the live pages of the same type below them, with their language.** A root page kept its package sort order, so one at 0 became the page "/" shows (ZA-433, High, found by the audit); an export took every child whatever its type (imported as the package's type), the type's blocks and pages in the recycle bin, and never its pages' language (not loaded) (ZA-434); a package of an element type with content (made before) imports the type and skips its blocks with a warning; a type imported without an alias gives its pages the alias the save gives it. The import left `IsRootContent` false (its root pages were not in the content tree), `Path` empty (no page was below its parent for a move, a delete or a descendants query) and the package's URL as written (a URL another page had, or with capitals and slashes the front end never looks up). Umbraco's package import creates documents through its content service, so their paths and URL segments are a save's. (Phase 10u) | ZA-431 |
| D287 | **Radzen's HTML editor toolbar is a WAI-ARIA toolbar, made so by the admin's script: one tool in the Tab order (the first usable, then the one used last; Shift+Tab from the text reaches it), the arrow keys, Home and End between the tools, `role="toolbar"` named by the editor's name.** Radzen gives every tool `tabindex="-1"` and nothing moves the focus to the toolbar, so a keyboard user could not use a tool (WCAG 2.1.1; ZA-438, found by the audit). A tool's own popup (a colour picker's dialog, a drop-down's list) keeps its keys; a tool that becomes disabled (Undo) leaves the Tab order to another. Seen: Shift+Tab from selected text to Bold, Enter makes the text bold. Umbraco's rich text editor toolbar is reached with the keyboard (TinyMCE's Alt+F10, TipTap's toolbar buttons are in the Tab order). (owner delegated to Umbraco parity, Phase 10u) | ZA-438, D150, D282 |
| D288 | **Columns the admin could overfill are widened (one migration, `WidenRoleIconAndTypeLists`, on the three providers; SQLite's changes nothing: it does not enforce a length): a role's icon takes 100 characters, as a content type's does, and a content type's lists (allowed child types, compositions, tabs, views; JSON) have no length.** The role icon picker offers Material icon names of up to 45 characters and the column took 20: a role saved with one of 125 icons failed on SQL Server and PostgreSQL with a database error (Identity's `RoleManager` saves outside D281's check) and was stored on SQLite (ZA-436, found by the audit). The type's lists held 2,000 characters (51 allowed child types or compositions) or 4,000 (some 30 tabs, 50 views): a type with more could not be saved on SQL Server or PostgreSQL, and with D281 on SQLite either (ZA-439). Rejected: offering fewer icons, refusing them in the role save, or a list-length message. Umbraco keeps a document type's allowed children and compositions in tables of their own (no limit) and its user group icon in a column long enough for its icon names. (Phase 10u) | ZA-436, ZA-439, D281 |
| D289 | **An external sign-in's new account takes the provider's name as its user name only when Identity takes it (only allowed characters, at most 150, no user has it in any case); otherwise it gets one made from the email address (two words and a number, the first number free, a random suffix when all are taken), looked up as Identity compares (normalised).** A second "Ada Lovelace", or a name with a letter Identity does not allow (an accent, an apostrophe), could never sign up: `CreateAsync` refused the name (ZA-437, found by the audit). Umbraco's external sign-in auto-link makes the account with the email address as its user name, so a person's display name never stops a sign-up; ZauberCMS keeps the provider's name where it can, as before. (owner delegated to Umbraco parity, Phase 10u) | ZA-437, ZA-430 |
| D290 | **The image sizes recorded before D250 are checked once per site, in the background, by the daily clean-up on the one server that runs it; a `GlobalData` row records the progress and that it is done.** `MediaSizeCheck` (internal) runs after the clean-up in `DailyJob` (five minutes after start-up, then daily): each JPEG, PNG and WebP item, recycled ones included (they can be restored), is opened through the storage provider (D291) and probed with the resizer's codec (`OrientingImageCodec`, the size as shown); an item whose recorded width and height differ gets the probed ones. Batches of 100 by id, each saved with the progress through one `SaveChangesAndLog` (the media save hooks see the rows), so a run a shutdown stops carries on after the last batch saved; a refused batch is saved again row by row with the cursor where it was, so one row a hook refuses (one veto stops a whole save, D28) is counted as not saved and costs no other, and nothing saved at all (the database) stops the run, which the next one repeats; an item whose address, file size or recorded size changed since it was read is left (a new file's size is right, D250). A missing or unreadable file, or one that takes over two minutes to open and probe, is logged at Warning and left; the rest are checked. The row `ZauberMediaSizesChecked` holds the cursor, the counts and `CompletedOn`; deleting it runs the check again (an item it corrected reads the same). A blank `Zauber:Plugins:StorageProvider`, or a provider that cannot read its files back (`NotSupportedException` and no file of the run given back), makes it wait: the reason is logged once and kept in the row, the items are left, and each daily run tries again, so a provider that gains `OpenFileAsync` later gets its images checked. Umbraco records a data fix after an upgrade as a migration in its migration plan (`UmbracoPlan`, a package's `PackageMigrationPlan`), its state in the `umbracoKeyValue` table, run once at the upgrade (unattended at start-up, or from the upgrade screen) before the site serves, each completed step's state saved so a partial run carries on; work that follows the steps, such as rebuilding the caches, runs once they are done; and it runs scheduled work only on its scheduling-publisher server. Its `ImageSharpDimensionExtractor` records the size as shown (width and height swapped for EXIF orientations 5 to 8), as D250 does. ZauberCMS's migrations are EF schema migrations and its `ISeedData` runs synchronously in the start: a pass that reads every image file, from a remote store perhaps, would hold the start as long as the library takes, so it keeps Umbraco's "once, by a key-value row, carried on after a partial run" and runs after the start, on the server D61's switch already picks in place of Umbraco's server role. Rejected: an EF migration (no file access, three providers, holds the start); an `ISeedData` (in the start, synchronous); a new `Zauber:Jobs` switch (on by default, so every server of a farm that keeps the clean-up on one would run it at the update; D61's rule that a new hosted job gets a switch stands: this is a step of the existing job, not a job); a claim row or lock so only one server can run it (`GlobalData.Alias` is not unique, a schema change for a one-off; two servers running it write the same values); probing at every read; rewriting the `width` and `height` of `<img>` already in rich text (what editors wrote; inserting the image again does it). (owner delegated to Umbraco parity, Phase 10v, ZA-405) | ZA-405, D250, D61 |
| D291 | **`IStorageProvider.OpenFileAsync(url, cancellationToken)` reads a stored file back; a default interface member, so every provider written before keeps compiling.** It gives the file by the media item's `Url` (the caller disposes it), or `null` when there is none; the default throws `NotSupportedException` ("this provider cannot read its files back"), on which the media size check (D290) leaves the items and waits, trying again each day. `DiskStorageProvider` opens only a file under the web root (the path rules its delete uses: `../`, a rooted path or another address gives `null`), shared for reading so an upload or delete is not blocked. Umbraco's media file system (`IFileSystem`, `MediaFileManager`) has `OpenFile(path)` beside its add and delete, and every provider (disk, Azure Blob) implements it. Rejected: reading the web root in the check (a remote provider's files would never be checked, and a plugin could not take part); an absolute address fetched over HTTP (a server request to an address held in data); a required member (a break for every provider, D18). (owner delegated to Umbraco parity, Phase 10v, ZA-405) | ZA-405, D290 |
| D300 | **A tab a content type shares with a composition is ordered as one: by sort order; at an equal one the type's own properties first, then each composition's in the order the type lists its compositions (`CompositionIds`), each in its own list's order. Up/Down move the type's own property past the composition's, writing only the type's own sort orders; the composition's are the composition's.** `TabPropertyOrder` (Components, internal) is the one rule the content type page and the content page use. A move gives the run of own properties between two composition neighbours a and b the numbers a+1… up to b (an equal number sorts first), 1, 2… before the first and a+1… after the last; where there are more own properties than numbers they share b and the type's own list holds them in the order wanted. A run whose numbers already rise between its neighbours keeps them, so a composition's page that opens or deletes a property leaves the gaps the types' properties sit in (ZA-455). Nothing can be put between two of the composition's that share a number: a move passes both. First or last: nothing moves. A new property, and one moved to another tab, goes at the tab's end. The pressed Up/Down keeps the focus and a polite status region says where the row went ("Intro moved to position 2 of 5"), on the role page too (D150). Umbraco orders a merged group's local and inherited properties together by sort order and writes only the local ones: 8–13's `contentTypeHelper.updatePropertiesSortOrder` numbers each local property by its place in the merged group, skipping the inherited ones (two locals between two inherited properties came back in another place after a reload, which a shared number with the list order avoids); the new back office's sorter gives a moved property its previous neighbour's sort order + 1. Its content editor takes the groups local first, then the compositions in the type's order, and sorts the properties by sort order, which is this tie rule. Rejected: writing the composition's sort orders from the type (they are the composition's, and every other type that uses it would move), and a sort order per type and composition pair (a schema change for what the numbers already hold). **Refined by D350 (Phase 10z-2): a move numbers only the rows it has to (Umbraco's sorter), and opening a type or deleting a property numbers nothing.** (owner delegated to Umbraco parity; Phase 10w) | ZA-429, D275 |
| D310 | **A dictionary text has no index and keeps its 1,000 characters: `IX_LanguageText_Value` is dropped (migration `DropLanguageTextValueIndex` on the three providers), so a 1,000-character text is saved on SQL Server, PostgreSQL and SQLite, and a longer one is refused with D281's message under its language's box ("LanguageText.Value is 1,001 characters long; it can be at most 1,000.").** The index held a text to 850 characters on SQL Server (its 1,700-byte key) and 2,688 bytes of UTF-8 on PostgreSQL (896 random Chinese characters), and served no lookup: the front end reads a language's texts into its cached dictionary (`GetCachedAllLanguageDictionariesAsync`) and finds a key there (D280); no query filters or orders texts by their value (the dictionary grid sorts and filters items by their key, its other columns neither since ZA-461). D281's check takes its index limits from the model, so without the index the column's length is the limit, with no code change. The editor shows no limit or counter, as Umbraco's does not (its dictionary workspace's `uui-textarea` has no `maxlength`; main branch read 2026-11-28): the refusal under the box is the warning. The migration's Down recreates the index, which a database holding a longer text cannot take. Rejected: ZP-120's text without a length (`nvarchar(max)`/`text`), since Umbraco keeps 1,000 and a text past that belongs in content. Umbraco's `LanguageTextDto.Value` is `[Length(1000)]` with no index on it (its one index is on the language and the item). (owner delegated to Umbraco parity, Phase 10x) | ZP-120, D280, D281 |
| D320 | **A tree level's query gives the page around an item, as Umbraco's tree "siblings" does: `TargetId` with `Before` and `After` on `ContentTreeLevelParameters` and `MediaTreeLevelParameters`.** The level is the one the other parameters name (a node's children, the root pages or the top-level media, the top of a recycle bin or what is in it below a binned item, the media types asked for); the page runs from `Before` items before the item (fewer at the start of the level) to `After` after it, in the tree's order; the result's `Skip` is how many come before the page (Umbraco's `totalBefore`; `TotalItems - Skip - Items.Count` is its `totalAfter`), so `Before = After = 0` gives the item's position. An item not in the level (moved, binned, of a type left out) gives no items; `Skip` and `Take` are not used, and with `Ids` the target is not used. The position is read from the level's own query, its ids in the order its pages are read (one column; SQLite stops at the item, SQL Server's and PostgreSQL's readers read the rest of the result as they close), so ties of the order (pages: sort order, then creation time, then id; media: name, then id; the top of a bin: time binned, newest first, then id) and each database's ordering (collation, names that are NULL, GUID order) are the pages' own. Umbraco 16's Management API has `GET /tree/document/siblings` (and media's) with `target`, `before` and `after`, answering `totalBefore` and `totalAfter`. Rejected: counting the rows that sort before the item by its keys (each provider orders NULL names and GUIDs its own way, so the count would not match the pages); `ROW_NUMBER()` in raw SQL (raw SQL only when unavoidable, Standards §4); a new service method (three parameters on the level's query are additive and serve a plugin's tree the same way). (owner delegated to Umbraco parity, Phase 10y, ZA-417) | ZA-417, D26 |
| D321 | **The content and media trees bring each level on the way to the item they show to the node in it when that node is past the level's "Show more": the pages up to the node's when that is at most ten pages (1,000 items), else a page of 100 around it (50 before; the first page for a node on it) with a "Show previous" row above and "Show more" below; then the item is selected and the tree scrolls to it.** The item is the tree's `Value`, which the section trees set to the page shown (D262), and its `Path` gives the levels above it (a page under the 150th of 300 categories: the categories' level is brought to that category, then its own level to the page). A level that opens loads its first page and, when its node is further on, the rest as above before it is drawn; a level already drawn is brought to it at once; a navigation since wins over a reveal still loading. "Show previous" (`TreeLoadMore.Previous`, "Show 100 previous (1150 not shown)", `shared_treeShowPrevious`) loads the 100 before what is shown; a node before a page around another is reached by the pages down to it, within the same ten pages. The scroll is the browser's `scrollIntoView({ block: 'nearest' })` on the node (marked `data-zauber-tree-item` by the content and media templates; `BaseTree.ScrollToItemAsync`), once for each item shown, so a node in view does not move and only the tree's own scroll area moves. A plugin's tree on `ContentTree` or `MediaTree` that binds `Value` gets all of it; a picker, which binds no `Value`, is as before. Umbraco 16's tree shows an item deep in a large level with its siblings around it (D320) instead of loading every item before it. Rejected: always loading up to the item (a folder of 10,000 would draw 10,000 nodes); always a page around it (the usual case, an item a few pages in, would hide the items before it behind a row); a "Show previous" that loads everything before (the same 10,000). (owner delegated to Umbraco parity, Phase 10y, ZA-417) | ZA-417, D26, D262 |
| D322 | **Items put before ones Radzen has drawn ("Show previous", a page around an item) are drawn as a new tree (`BaseTree.RebuildAsync`), the node shown first before a "Show previous" staying where it was on the screen; a level is kept while its node is open.** Radzen keeps a level's items in the order it first drew them and adds later ones after them, and its arrow keys and `aria-posinset` ("3 of 100") follow that order; it also keeps removed nodes in its list for the arrow keys, so a level cannot be redrawn in place. The new tree opens each open node again, and `ContentTree`/`MediaTree` give it the level they hold (no query; the pages loaded with "Show more" or "Show previous" kept); a node closed is dropped with the levels below it and loaded again when opened, as before, and a content or media change reloads the tree; a level that finishes loading after a reload is not kept (it was read before it). Items added after the others ("Show more", the pages up to an item) are drawn in place as before. The focus goes back to the new tree when the old one had it (ZA-318), its arrow keys starting at its first node (Radzen gives no way to set that node: ZA-472). Umbraco's tree is drawn by the browser from its list, where items put before others are simply before them; Radzen needs the new tree. Rejected: putting the items before in place (the arrow keys and `aria-posinset` would have them after the others); reloading the level as the new tree opens it (the "Show previous" pages would be lost); keeping a level after its node is closed (a closed and opened node no longer showed changes no `AppState` event brought, from another server for one); setting Radzen's focused node by reflection (its internals, unchecked across versions). (owner delegated to Umbraco parity, Phase 10y, ZA-417) | ZA-417, ZA-318, D216 |
| D330 | **The content type page has a Reorder mode: every tab and its properties in one view, the type's own moved by dragging a handle, by Up and Down, or by typing a sort order; a composition's shown where they sit, fixed; every move through `TabPropertyOrder`, the tabs by the same rule as a tab's properties.** A "Reorder" button (not on a folder; "Done reordering" goes back) replaces the tabs with `ContentTypeReorder` (`Admin/StructureSection`, public as every Razor component is: a line in the public types; the page's, not an extension point) and hides Add Property, Add Tab and Edit Tab. The System tab is left out. A drag (SortableJS, as the admin's other sortable lists, by a handle, so the number boxes and buttons stay usable) stays in its list: a property on its tab, a tab among the tabs; the dropped row is put back and moved by `TabPropertyOrder.MoveTo`/`MoveTabTo`, so a drop between two of a composition's that share a sort order goes on past both in the direction of the drag (D300). Up and Down use the same moves, keep the focus on the control used (the browser drops the focus of a moved element: the view gives it back to the control last used) and say the new place in a polite status region; a typed number is the sort order itself and the row goes where it puts it (Enter sets it, and does not send the page's form, which would save the whole type); a drag gives no focus back (the page stays where it is). A composition's tab or property shows a lock, "From {composition}" and its number, no controls. The tabs of both pages are ordered by `TabPropertyOrder.MergedTabs` (by sort order; at an equal one the type's own first, then the compositions' in the type's order, each composition's tab whose alias the type has none of; the order both pages already gave them), and a tab move writes only the type's own tabs' sort orders (a composition's are the composition's), by the generic core D300's property moves now use (`MergedSortOrder<T>`, internal). Every move changes what the page's "Discard changes?" compares (its tabs, its properties' sort orders, `CompositionIds`, D260); a refused save whose message is about a property goes back to the tabs, where the message is under it. Umbraco's document type editor (Design view) has a "Reorder" button ("I am done reordering"): in sort mode each tab, group and property gets a grip to drag and a sort order box, an inherited one shows the merge icon and a disabled box, and it saves the numbers. Rejected: a drag alone (not usable by keyboard, D150; Umbraco has the box beside it); dropping a property on another tab (Umbraco can; here Change tab does it, and a list per tab keeps the drop rule one rule); a position box instead of the sort order (Umbraco's box is the sort order, which beside the composition's numbers says where the row goes). (owner delegated to Umbraco parity; Phase 10z) | ZP-140, D300, D150 |
| D331 | **The type's compositions are listed in Reorder in the order the type lists them (`CompositionIds`), with Up, Down and a handle to change it; that order is saved as the list's and read back by the rule both pages use; the compositions box keeps it, a newly chosen one last.** D300 made the order of `CompositionIds` the rule between two compositions' properties, and tabs, at one sort order, but nothing showed or set it: a multiple select shows its own list's order. `TabPropertyOrder.MoveCompositionTo` moves one in the page's list and writes the ids in that order (the id of a composition that is gone keeps its place); `TakeCompositions` takes their properties into the page's list again in that order, so the view's merged tab shows the tie decided the new way. The JSON column keeps the list's order and EF's comparer counts a reordered list as a change, so a save of only the order writes it (test on the three providers); both pages read it through `InTypeOrder`. The box's `Change` gave the ids in the box's order, which replaced the type's: `KeepCompositionOrder` keeps the type's order for those still chosen and adds a new one last, and the page shows a chosen composition's tabs and properties, or takes a removed one's away, at once rather than after the save (ZA-480); the type's own property on a removed one's tab keeps that tab, made the type's own where it was shown, as its save would have made it (D275). Umbraco has no composition order: its compositions are a set chosen in a dialog, and an inherited property's place comes from its sort order alone. It is shown here because D300 made it a rule, and a rule that decides what an editor sees should be visible and settable. Rejected: a sort order per composition on the type (a schema change for what the list's order already holds); leaving the order hidden. (owner delegated to Umbraco parity; Phase 10z) | ZP-141, ZA-480, D300 |
| D340 | **The tree paging helper is public, so a plugin's own tree on `BaseTree` pages and follows the item shown as the content and media trees do: `TreeLevelPages` (`Rows`, `LoadPageAsync`, `RevealAsync`, `LevelsTo`), `TreeLevelRequest` and `TreeLevelChange` in `ZauberCMS.Components.Trees` (ZP-160 adopted).** Tidied before they freeze: `TreeLevelRequest` is the page (`Skip`, `Take`) with `TargetId` as an init property (where an item is: the answer holds just the item, its `Skip` the number before it), its `Before` and `After` dropped (the helper never set them; an init property can be added later without a break); the ten-page bound and the 50 before an item stay internal (behaviour, D321, not API); the methods check their arguments and every member has XML docs. The standard tree template marks a `TreeStub` or `TreeBranch` node with its `Id` (`data-zauber-tree-item`), so a tree of them scrolls with `BaseTree.ScrollToItemAsync`. Docs/AdminUI.md "Tree data" shows a plugin's product tree, its `@code` tested as written (`ExampleProductTree`; a test keeps the docs and it the same). A tree draws each level's own list, which the helper changes in place, never a copy (ZA-491). No `CancellationToken`: `isCurrent` stops a reveal a navigation has overtaken and `load` closes over the caller's token (Standards §11 asks a token of service interfaces; an overload can be added later without a break). Umbraco's back office gives package authors its tree building blocks: the tree repository and server data source base classes, which page by skip and take and, since Umbraco 16, around a target item, and the tree item context. Rejected: leaving it internal (a plugin copies the rows, splices and ten-page rule and falls behind when they change, against the pluggable principle); a base component for paged trees (a much larger frozen surface, and `ContentTree` and `MediaTree` differ in their levels, bins and flags, where a static helper serves any tree). (coordinator's decision, Umbraco parity, Phase 10y-2) | ZP-160, D320–D322, D53 |
| D341 | **ZA-472 stays open for Radzen and moves with the Phase 12 package update, with no workaround.** Radzen.Blazor 13.4.0 (2026-11-27) is the latest on nuget.org, and `RadzenTree` and `RadzenTreeItem` (`.razor` and `.razor.cs`) are the same in 13.3.0, 13.4.0 and its master branch (last changed 2026-08-31; source compared), so no version fixes or exposes it. Radzen has no public way to set the focused node: its index is internal and moved only by its own keys (a click selects without moving it), and `OnInitialized` means to start it at the selected node but runs before any item has registered, so a new tree starts at its first node. A child's `Dispose` leaves it in the tree's keyboard list (only a root item is taken out). No supported pattern keeps that list right: items are keyed by their data, so a "Show more" row cannot become the first new item; a row kept would come before the new items in the keys' order; a new tree (`RebuildAsync`) is what starts the keys at the first node. Rejected: reflection on Radzen's index or list (D322: internals, unchecked across versions); our script pressing Radzen's keys for the editor (Home, then ArrowDown once per node: a server round trip and Radzen's scroll call each, racing the editor's own keys, a screen reader hearing every node passed); our script moving `aria-activedescendant` and the focus ring alone (Radzen's Enter and Space act on its own index, so Enter would open another node); taking over the tree's keys in our script (a fork of Radzen's keyboard handling); Radzen's type-ahead driven by our script (one server round trip per character, and names are not unique); keying the rows by a wrapper whose item moves from the "Show more" row to the first one loaded (it would end the dead stop only, not the rebuild's, and every tree's `Value`, `Expand` and `ItemContextMenu` would get the wrapper, breaking plugin trees on `ContentTree` and `MediaTree`). The upstream report and a patch outline are in "Phase 10y-2"; two tests describe the right behaviour, skipped until a Radzen has it (`TreeRevealTests.ZA472_…`, seen failing on 13.3.0). Umbraco's tree nodes are focusable elements its renderer updates in place, so the focus stays on its node. (coordinator's brief: a clean fix, else the report, Phase 10y-2) | ZA-472, D322, D205 |
| D350 | **A move on the content type page writes only the sort orders it has to, as Umbraco's sorter: the moved row its previous neighbour's sort order + 1 (0 when it is first), then each of the type's own after it that ties with it or falls below it the one before's + 1, until a gap; a composition's never. A move undone is no change: a move that puts a tab's properties, or the tabs, back in the order they had gives the rows the moves wrote their numbers back.** Refines D300 and the moves of D330 (Up/Down in both views, a drag; `MergedSortOrder<T>`, internal): D300 gave the whole run of the type's own between two of a composition's rows new numbers, so a move and its reverse left numbers changed ("Discard changes?" on a page that looked as loaded) and one Up on a composition's own page numbered its tabs 1, 2, 3…, which moved them on every type that uses it. Where the type's own reach the next composition row's number (none is left between two of its rows) they share it and the type's own list orders them (D300's rule; only the places of those that share a number change). A typed sort order in Reorder writes its row only, as before. Opening a type and deleting a property number nothing (D300's renumbering at both, and ZA-455's rule for it, are gone): Umbraco does neither, and its gaps are where other types' rows sit. Undone: the page remembers its own rows' sort orders and places in their lists when it remembers what it loaded or saved (D260; `RememberedSortOrders`, internal, passed to Reorder as a cascading value so its public parameters stay as they were; tabs by their id, as Edit Tab puts its panel's copy in the tab's place), and each row a move writes with the number it had before the moves (a number set by hand since the last move, in any box, counting as its own). A move whose wanted order is the one the rows had before the moves gives the rows the moves wrote those numbers back (a number set by hand comes back, even after a move passed and bumped it); one whose wanted order is the loaded one gives them the loaded numbers (a number set by hand that had moved its row is undone with it); a row no move wrote keeps its number either way, and the type's own take back their places in the list, so the page sees no change. No case was found where a move undone cannot be given back (every row of 2–5 moved to every place and back, 400 random sequences of moves on shared tabs with ties, some after a number set by hand, undone in turn; the audit's thousands more, tabs and two compositions included); what stays a change is a real one: a number set by hand that still stands, a property added since, or one moved to another tab and back (Change tab gives it the tab's end). Umbraco's sorter (`content-type-design-editor.element.ts` for tabs, the same for groups and properties) sets the moved item to `prevSortOrder + 1` (`prevSortOrder` −1 when it is first, so 0) and then "Adjust everyone right after, meaning until there is a gap between the sortOrders" while `entry.sortOrder <= prevSortOrder`; it remembers nothing, so there a move and its reverse leaves the row it passed one higher. The remembering is ZauberCMS's, for D260's question. Rejected: a swap with the passed row (undoable without memory, but it writes the passed row across a gap); numbering the run (D300, what this replaces); the next row's number − 1 for a row moved first (negative numbers; Umbraco gives 0). (owner delegated to Umbraco parity; Phase 10z-2) | ZP-170, D300, D330, D260 |
| D360 | **The admin has one type scale: one family and six roles, plain CSS on Radzen's tokens in `wwwroot/css/admin-type.css`, which `App.razor` links for the admin and the account layout loads.** The family is Radzen's Roboto Flex (`--rz-text-font-family`, through `--zauber-font-family`), set on `body` too, so a plugin page with a layout of its own has it (Radzen sets it only on a body with a `RadzenLayout` near the top). The roles, as tokens (`--zauber-type-*`) and classes: page title (`zauber-page-title`, 20px/500, Radzen's dialog title), box title (16px/600), group title (14px/600), label (14px/600), help (14px/400, secondary colour), meta (12px/400, Radzen's caption); with `zauber-code`, `zauber-icon-sm` and `zauber-icon-muted`. Nothing else sets a font size, weight or family; a site rethemes by setting `--rz-*` or `--zauber-*`. Umbraco's back office has one design system, UUI, whose type is a handful of tokens (`--uui-font-family`, `--uui-type-default-size`, `--uui-type-h1…h5-size`) that no component overrides. Rejected: Radzen's `TextStyle.H*` (Material display sizes that follow the window's width: H6 is 16–20px); Tailwind theme tokens (a plugin without the Tailwind build could not use them); a web font from a CDN (the installer and the account pages must not need the network). (owner, 2026-11-28: "consistent fonts and UI through everything"; Phase 10ui-1) **Replaced by D507 (UI redesign R1.3): Inter and seven type tokens; the role classes are in `zauber-components.css`; `admin-type.css` is gone.** | ZA-510…ZA-513 |
| D361 | **Four shared parts give a page Umbraco's workspace shape, public in `ZauberCMS.Components.Shared` for plugins: `AdminPageHeader`, `AdminBox`, `AdminHeading` (with `AdminHeadingRole`) and `AdminFooterActions`.** `AdminPageHeader` (`Title` as the page's h1, or `TitleContent` such as a name box with the title for screen readers only; `Icon`, `Description`, `Actions` in the same row) is Umbraco's workspace header; `AdminBox` (a Radzen card with an h2 `Headline`, `HeadlineLevel`, `HeaderActions`) is `uui-box`; `AdminHeading` separates the look (`Role`: Page, Box, Group) from the tag (`Level` 1–6, by default 1, 2, 3), so the outline stays right (WCAG 1.3.1, D150) whatever size a heading needs; `AdminFooterActions` (`Breadcrumb`; `Save`: Success, the save icon, "Save"; `Cancel`: Base, text, "Cancel"; other buttons before them) is the workspace footer, one wording and style for every Save. They are minimal and frozen once released (rule 2); a parameter can be added later. Umbraco's `umb-workspace-header`, `uui-box`'s `headline` and `umb-workspace-footer` are why a plugin's workspace looks like a core one. Rejected: one page component that owns the whole page (a plugin page could not mix in its own parts); a Save per screen in its own words (22 Save, 11 "Store settings", a "Done" today); `Save` as a submit button (a form with `OnValidSubmit` would save twice: that form puts its submit button in the content). (Phase 10ui-1) *The parts stand; their CSS is in `zauber-components.css` on the tokens since D507.* | D360, D150 |
| D362 | **A side panel is in the theme's dialog colours and its title is the dialog's `<h2>` in the page-title role; its groups are `AdminHeading` group headings (h3).** The vendored modal's panel had the package's white background under the dark theme's light text (ZA-510, every panel), and an unstyled `<h3>` (the browser's 18.7px/700), while Your account's part headings were Radzen H6s (20px, bigger than the title, h6 under h3; ZA-512). `.blazored-modal` takes `--rz-dialog-background-color`, `--rz-text-color`, `--rz-dialog-shadow`; the mask `--rz-dialog-mask-background-color` at half. The title is `<h2 class="bm-title zauber-page-title">` under the page's h1, still the dialog's `aria-labelledby` (D154). Umbraco's sidebar modals (`umb-body-layout`) have one headline style, and WAI-ARIA's dialog pattern names a dialog by an h2. Rejected: an h1 (a second h1 on the page); keeping the h3 (it skipped h2). (Phase 10ui-1) | ZA-510, ZA-512, D154 |
| D363 | **The shared field pieces use the roles and the theme's colours: `PropertyInfo` (label, meta, help), `EditorRow` (the theme's border), `TailwindAlert` (the theme's danger, success, warning and info over the panel's background), and `TreeButton`, `PickerItem` and `ItemChooser` (the theme's muted icon, border and hover).** `PropertyInfo`'s name was an inline 14px/600 and its description an inline 14px `rz-label` that every copy repeated (13px, 12px elsewhere); `EditorRow`'s line was `#e3e3e3`; `TailwindAlert` used Tailwind's palette, which stayed pastel in the dark theme (ZA-511); a picker item's and a chooser's hover were light greys under the dark theme's light text (ZA-513). `TailwindAlert` keeps its name and public parameters (sites use it) and its visually hidden kind (D216), with its own markup on `.zauber-alert` classes. Umbraco's `umb-property-layout` shows a label in the default size and bold and a description in the default size and light, the same on every screen. Rejected: `RadzenAlert` underneath (its own icon, close button, role and sizes; the kind said in words would go). (Phase 10ui-1) *Stands; `TailwindAlert`'s `.zauber-alert` is the tone's tint and text tokens since D507.* | ZA-511, ZA-513, D216 |
| D364 | **The account pages (the default `IAccountLayout`, `Pages/BlankLayout`) are in the admin's look, with nothing from a CDN: Radzen's material theme (its tokens, its Roboto Flex font, its text boxes and buttons; the dark theme when the admin was last left dark in that browser, `ZauberAdminTheme`), `admin-type.css` and a small `account.css` (a card in the middle of the page that scrolls when it is taller than the window, a label above each box).** They loaded Bootstrap 5.3 from jsDelivr in the system's font (Segoe UI on Windows), with h3s and floating labels. Every account page is converted (Login, Register, Forgot and Reset password, Confirm email, Access denied, External login, and ZauberCMS's fallback views in the same layout: not found, missing view, and the new-site page, which assumed the whole window and was unreadable in the dark theme, ZA-518): an `h1.zauber-page-title`, `rz-textbox` inputs, `rz-button rz-primary` buttons, messages as `.zauber-alert` (`StatusMessage`, its kind said in words); External login is in the account layout now (it had none, ZA-516); the validation summary is a list inside an alert (ZA-515); the layout no longer cuts off a long page (ZA-517). A site's own `IAccountLayout` is its own; the pages' markup no longer carries Bootstrap's classes (release notes), and AdminUI.md gives the three stylesheets and the wrapper to link for the default look; a status message hides its kind by its own style, so it stays hidden without Radzen's theme. Umbraco's login screen is built on the back office's UI library (UUI), so it looks like the back office. Rejected: the tokens copied into `account.css` (they would drift from the theme a site sets); Bootstrap's class names kept beside the new ones (two systems on one element). (owner, 2026-11-28; Phase 10ui-1) **Replaced in part by D507: the account layout loads Radzen's Standard theme, `zauber-theme.css`, `zauber-components.css` and `account.css`; the font is Inter.** | ZA-515…ZA-518 |
| D365 | **The installer is in the admin's family, scale and colours, and serves the admin's font itself.** Its own design (a serif heading, `Segoe UI Variable`, a violet palette, sentence-case buttons) becomes Radzen material's: Roboto Flex, the heading at 24px/500 (one step above the page title, as a full-page screen), labels and help at 14px, Radzen's medium buttons (500, upper case), the admin header's colour on its rail and the primary for its accents, written into its inline stylesheet (`InstallerAssets`). The middleware runs before the static files and sends every other address to the installer, so it answers the font's own address (`/_content/Radzen.Blazor/fonts/RobotoFlex.woff2`, where the theme loads it from) from the site's web root while not installed (the one file it serves; `font-src 'self'` in its CSP); once installed the static files serve the same address, already cached. Without the file the page is in the system's sans-serif. The manual step's code boxes are reached by the keyboard to scroll (ZA-514). Umbraco's installer is built on UUI too. Rejected: a fallback stack only (Segoe UI on Windows, not the admin's font); passing the font's request on to the static files (authentication would run before a database exists, which the installer avoids on purpose); the 730 KB font inlined in every response. (owner, 2026-11-28; Phase 10ui-1) **Replaced in part by D507: the installer's font is Inter (`InterVariable.woff2`), served the same way.** | ZA-514, D20 |
| D366 | **A guard test keeps the convention, with a list of today's offences that only shrinks.** `TypographyGuardTests` scans the admin's `.razor` and `.razor.css` (Admin, Editors, Seo, Shared, ContextMenus, Trees, Modal; the account pages for the rules that fit) for an inline font style, a raw `<h1>`–`<h6>` (but the panel's own title), Radzen's `TextStyle.H*`/`DisplayH*`, a Tailwind type or colour utility (an arbitrary value too: `text-[13px]`, `bg-[#fff]`), a hard-coded colour (but a `var(--…, fallback)`'s) and a class that no stylesheet the page loads defines (wwwroot/css, but `admin.css` and `validation.css` for the account pages, which do not load them; the `.razor.css` files and `<style>` blocks, Radzen's theme from the restored package, a script's names; a short list of hook classes with their reasons); a `.razor.css`'s own font sizes are left to review (an icon glyph's size is legitimate there); and checks `App.razor` links `admin-type.css` and the account layout loads nothing from a CDN; each rule has a test that it can fail. The screens are converted by the next parts, so `TypographyKnownOffenders.txt` lists every offence today, one sorted `path:rule:snippet` line each, no line numbers (an edit above one does not move it): the test fails on an offence not in it and on a listed one that is gone. 212 at `0ecb465b`+10ui-1: Admin 116 (ContentSection 71, Dashboards 12, Shared 12, StructureSection 8, UsersSection 8, Layout 5), Editors 96; Seo, ContextMenus, Trees, Modal, Shared and the account pages none. Umbraco keeps its look by building every screen from UUI's elements; ZauberCMS's screens are Razor a scan can read, so the rule is a test, as D150's accessibility guards are. Rejected: converting every screen in one part (the parts beside it edit the same files); a list with line numbers (every edit would churn it). (Phase 10ui-1) *Extended by D507: `No_font_size_outside_type_tokens`.* | D150, D360 |
| D370 | **Every Content and Media page has the workspace's shape: an `AdminPageHeader` (an icon, the title as the page's h1 or an editor's name box, and the item's Actions and the Create button at the end of the same row) above one `AdminBox`, with Save in an `AdminFooterActions` at its foot; an editor that also opens in a side panel (the content editor, the media form) gives the page its header and box itself, and in a panel, whose title is its heading, draws no box, no h1 and no Actions (the content editor keeps its name box).** The section pages (Content, Media: the section's name and Create), the content editor (the type's icon, the name box with its "Last updated" line, Actions; the h1 the page's name for screen readers only), the list view (the page's name as the h1, its "Last updated" in the meta role, Actions and Edit), the create pages ("Create content" with the type list in the box, "Create Media", "Create Folder"), the media item (its stored name as the h1, Actions, Create) and the media folder (its name, Actions, Edit, Create). They had three header patterns (a bar above the card with copied negative margins, the name box inside the card, none), no title on most pages, and the Actions menu inside the card on content pages but in the bar on media pages; the content editor kept the name box, the tabs, the breadcrumb at the start and Save and publish at the end of its footer, the layout the survey took as the model, now with the header above its box as Global Settings has it. Umbraco's workspace has one header (icon, name, actions) above its boxes and a footer with the breadcrumb and Save, and a sidebar modal the same body under its headline. Rejected: the header inside the card (two patterns beside Global Settings); the page owning the card around the editor (the header could not sit above the box); a parameter on the media form for the page's buttons (the form knows its item and its folder; the content editor already draws its own). (owner, 2026-11-28: "consistent fonts and UI through everything"; Phase 10ui-2a) | D361, D220, D362 |
| D371 | **Version history and the version comparison are in the type roles and the theme's colours.** "Version History" is a box's title (h2) under the page's h1, a group's (h3) when the editor is in a side panel (the list view's Edit), its help line in the help role, its empty state a group heading; the comparison panel's versions and parts are group headings (h3) under the panel's h2 and a changed field an h4; a field's name is a label, a date and the version over a value meta; the older value is marked with the theme's danger colour at its start and the newer with its success colour, over a tint of it (`VersionComparison.razor.css`), the text in the text colour; the boxes are Radzen's outlined cards. They were Radzen `H5`/`H6`/`Subtitle1`/`Subtitle2` (display sizes and h5/h6 tags below an h2) and 59 class names that do nothing (Bootstrap's `d-flex`, `text-muted`; invented `rz-text-success`, `rz-bg-light`, `rz-border-3`, `rz-rounded`), so the intended colours never showed and a value's box had a red border all round; a badge's `Size`, a parameter Radzen does not have, was written into the page as an attribute. Umbraco's rollback shows the versions and a diff with the removed and the added text marked, in the back office's type. Rejected: the values in the danger and success colours (white-ish text on the tint fails contrast; the start border and the version's name say which). (Phase 10ui-2a) | D360, D150 |
| D372 | **The buttons on these screens follow one scheme.** Save is the footer's (`AdminFooterActions`: Success, the save icon, "Save"; the content editor's Save and publish is the same Success split button); Cancel and Close are Base, text; a page's main action (Create content, Create Folder) is Primary, filled, at the end of its header; every other action of a page or a box (Actions, Edit, Refresh, Clear changes, Unpublish, Add Domain) is Base, outlined, the Actions button's look, in the medium size; a grid row's actions (Compare, Restore, Move to recycle bin, Delete) are text, small; "Edit" is one word (`general_edit`) on the list view and the folder. They were Secondary pink (the folder's Edit, Refresh, Close), Info (Compare), Warning (Restore), a Primary Cancel in the block panel, a Primary Unpublish, an extra-small Add Domain and an "Edit {name}" beside the name. Umbraco's workspace footer has a secondary-look Save and a positive Save and publish, entity actions in one menu, default and outline buttons for the rest and the danger colour only for what deletes. Rejected: a colour per kind of action (it reads as a status, and white on Radzen's secondary, info and warning fails contrast). (Phase 10ui-2a) | D361, D220 |
| D380 | **A property editor's settings panel and the editors' dialogs end with the footer's one Save (`AdminFooterActions`): the 17 settings panels' "Store settings", the link dialog's "Insert link" and "Save link", the upload's primary Save and the navigation panels' own rows are the Success Save with the save icon; Cancel is the footer's (Base, text); a form whose Save submits keeps its submit button in the footer's content; "Done" stays where nothing is held to save (a crop's area and the media picker's crop panel apply each change at once).** The keys `editors_storeSettings`, `editorDialogs_insertLink` and `editorDialogs_saveLink` are removed (no code reads them). The upload's Save is disabled while files are read or saved, not `IsBusy` (Radzen's busy button shows no text, ZA-533). Umbraco saves a Data Type's configuration with the workspace's one Save, and its sidebar modals end with Close and one positive Submit in `umb-body-layout`'s footer. Rejected: keeping "Store settings" (a second word for the act every other panel calls Save); "Save" for the crop panel's Done (nothing waits to be saved, so it would suggest work is lost without it). (Phase 10ui-2b) | D361, D18 |
| D381 | **What an editor draws uses the admin's roles, so it sits like the content editor's own fields: a hint under its input (a length or count limit, "the most allowed", an unknown key, a map's place) is the help role and the input's description; a size or an alias the meta role; a name over a box or a crop field the label role; a heading `AdminHeading` (the block picker's groups h3 under the panel's h2, they were h2; an editor note's title an h3 when it has one, it was a bare h6); an icon beside text `zauber-icon-sm`, and a larger glyph its size from `--rz-icon-size` in the editor's own `.razor.css` (D366 leaves glyph sizes there), never inline.** Radzen's `TextStyle.Caption` hints (12px) become help (14px): they describe the input, as `PropertyInfo`'s description does. The Block List row keeps its icon sizes. Umbraco: an editor inside `umb-property-layout` takes UUI's type tokens, and a property's description and an editor's own hints are one size. Rejected: the meta role for limits (they explain the input; meta is a fact beside a name); the small icon for the Block List row's buttons (their 32px targets would shrink with no reason in a type part). (Phase 10ui-2b) | D150, D360, D363, D366 |
| D382 | **An editor's colours are the theme's in both themes, and marks drawn on a picture stay white and black.** The Block List row's frame is the theme's border, an unpublished block a warning tint under the theme's text (it was a fixed light orange with dark text forced in the dark theme too), the drop target the primary; the block picker's cards a theme border with the title colour (a black ring and near-black text, invisible in the dark theme); swatches framed in the border and ringed in success; the cropper's backdrop `--rz-base`; the upload's drop zone a tint of the text colour and the browser's file button in Radzen's primary look. The focal point, a crop's area, its mask and handle stay white and black (`--rz-white`, `--rz-black`): they must show on any photo whatever the theme. Where a token alone falls short of WCAG AA the colour is a `color-mix` of tokens (the unpublished badge 7:1, its mark 3:1 in both themes), as `validation.css` mixes its error colour. Umbraco's block list and pickers are drawn in UUI's colour tokens. Rejected: Tailwind's palette kept where it looks right in the light theme (it breaks in the dark one, ZA-510's lesson). (Phase 10ui-2b) | D360, D363, ZA-510 |
| D390 | **An editor page (the content type, role and user pages) is Umbraco's workspace: its header (`AdminPageHeader`) holds the icon chooser, the name box, the description and the alias as `TitleContent`, with the page's tools (Reorder, Add property, Add tab, Edit tab, Update roles, Change password, Delete; the same buttons in the same order) in its `Actions`; the rest is one `AdminBox` ending in `AdminFooterActions` with the form's submit Save. The header is inside the page's `EditForm`, the error summary first, as before.** The tools were a bar of buttons pulled up over the card by an inline `margin-top: -5px` (one of three header patterns, survey §2g) and the name box the card's first row, with no title on the page. Inside the form, Enter in the name box still saves, and the name's message still reads the cascading validation; the page's `h1` is the item's name (or "Create Content Type", "Update Role", "Edit User") for screen readers, the box's headings and the Reorder view's h2s under it. The icon chooser's frame is the theme's border (`rz-border-base-300`, it was `#ccc`) and its icon `zauber-icon-muted` (it was `dimgray`); the alias and "Last updated" are the meta role with `zauber-icon-sm`. Umbraco's `umb-workspace-header` holds the icon, the name input, the alias and the description in one row with the workspace's actions; its footer holds Save. Rejected: the tools in the box's `HeaderActions` (Umbraco's design-view toolbar: the convention puts Create and Add in the header's `Actions`, one place on every page); the name box outside the form (Enter would not save, and its message would lose the form's validation). (Phase 10ui-2c) | D361, D232 |
| D391 | **A list or settings page (Languages, Dictionary, Audit Log, SEO Sitemaps, SEO Page Checker, Redirects, a role's users) and a section's start page (Structure, Users, Settings; the no-section page) start with `AdminPageHeader`: the page's own title (its `PageTitle` key), its nav item's icon (a section none), Create in `Actions`; the grid in an `AdminBox`. A section's dashboards are tabs in one `AdminBox` (`SectionDashboards`, a plugin's dashboard too), and a dashboard's parts are headed `AdminHeading` in the box role (h2 under the section's h1), their help in the help role.** Every one of these pages had no title (the sidebar and the browser's tab said where you were), the Create button in a copy-pasted bar with one of two inline offsets, and the content dashboard's parts a bold `div` with Tailwind's sizes. Umbraco's section views have a headline with the create button at its end, and a dashboard's parts are `uui-box`es with headlines. Rejected: the dashboards' parts as nested boxes (cards in a card); a title only on the pages that had none in the sidebar. (Phase 10ui-2c) | D361, D366 |
| D392 | **Every side panel in Structure, Users, Settings, SEO and the shared property row ends in `AdminFooterActions`, one wording: the property validation panel's "Done" (a check icon) is "Save" (the save icon), its Cancel the footer's text Cancel (it was a light button); `shared_done` is gone.** Seven panels' Save rows were copies of one `RadzenStack`, and the validation panel the one "Done" in them; Add tab, Change alias and Sort, which also keep their change until the page's Save, already said Save. A form whose Save is its submit button (Add tab, Change password, the validation panel) puts that button in the footer's content, Cancel before it. Umbraco's sidebar modals end in one footer with one primary action in one style; ZauberCMS's word for it is Save (D361). Rejected: keeping "Done" for a panel that only keeps its change (every panel here does). (Phase 10ui-2c) | D361 |
| D393 | **The rest of the text on these screens is in the roles of `admin-type.css` and the theme's colours.** The property row on the content type and role pages: its boxes in the theme's input size (12–13px before), "Value required" and "Full width" in the help role (13px), the alias in the meta role (a 14px Tailwind size), the editor's card name, alias and description in the label, meta and help roles in the card's on-base colour (`PropertyEditor.razor.css`; ZA-318's contrast kept); the user page's property rows `PropertyInfo` (copies of its old inline numbers); the admin language picker's label the label role (16px/400); Radzen's captions that explain (12px) the help role; the role's Sections legend the box-title role (16px/400 before; still the checkboxes' fieldset); the sidebar's group headings the box-title role (still a `div` with its id: the page's own headings are the outline); the Reorder view's headings `AdminHeading` (h2, a tab's name an h3 in the box role), its text the help, label and meta tokens; the validation panel's pattern box `zauber-code` (an inline monospace); the content dashboard's count Radzen's info colour, its frame the theme's border; the SEO checker's buttons the box's size beside it (they were small); the redirect panel's link the theme's primary (ZA-542); the header's logo the header's on-colour, the profile button's hover a mix of it, Blazor's lost-connection bar the theme's warning over its background (ZA-541) and the dialog error's shadow Radzen's. Umbraco's `umb-property-layout` and UUI's tokens are the same on every screen. Rejected: a new class for a switch's or checkbox's own label in `admin-type.css` (the help role reads as it should beside the switch, and the parts running beside this one would each add one). (Phase 10ui-2c) | D360, D363, ZA-318, ZA-540…ZA-542 |
| D400 | **The admin and the default account layout use Radzen's WCAG material themes** (`RadzenTheme Wcag="true"` in `App.razor` and `Pages/BlankLayout`; light, or dark when the admin was last left dark). D150 is WCAG 2.1 AA, and Umbraco's back office meets it. Radzen 13.3's WCAG files fix white-on-primary in the dark theme, white-on-success, and the light theme's input border. `ThemeService.Wcag` is set at the start of an admin load, because `SetTheme(name)` keeps that flag and the component's parameter alone does not: the appearance toggle would otherwise drop the WCAG file. Two notification titles still fail on those files, measured in the browser: a light warning title at about 1.7:1, and 4.37:1 when mixed 35% with the text colour; a dark error title at about 4.1:1. Their text (the title inherits the item's colour) is a `color-mix` of the severity and `--rz-text-color`, as `validation.css` mixes an error: 30% of a warning (4.76:1 on the real tint) and 50% of a danger. Success and info already pass, so they keep the theme's colour. Radzen 13.3's dark WCAG file does not raise the input border (about 1.5:1; 13.4.0 does, and that package move is Phase 12, with ZA-472). `admin-type.css` sets `--rz-input-border` to 70% of the text colour toward the page, which measures at least 3:1 in both themes. Rejected: waiting for the Radzen update to fix contrast the WCAG files and one token already fix; a second accent for warnings that stays under 4.5:1. (ZA-519, ZA-581, ZA-593, Phase 10ui-3) **Replaced by D505 (UI redesign R1.1): Radzen's Standard theme without the WCAG file; the contrast is the design tokens'.** | ZA-519, ZA-581, ZA-593, D150, D364 |
| D401 | **A link is the primary colour, one accent, in both themes.** `--rz-link-color` and `--rz-link-hover-color` are set once, in `admin-type.css`, to `--rz-primary` and `--rz-primary-dark`. Radzen material's link colour is its secondary (pink in the light theme, beside the indigo buttons); its WCAG file does not change that. The primary on white is about 7.2:1 and on the dark page about 7.1:1. Umbraco's back office has one interactive colour. Rejected: leaving the secondary pink (two accents, ZP-210). (ZP-210 adopted, Phase 10ui-3) **Replaced by D506 (UI redesign R1.2): a link is the token `--zauber-color-accent-text`.** | ZP-210, D400, D372 |
| D402 | **A colour in `Tailwind/input.css` is a theme token, and the typography guard reads that file.** The drop zone's border is a mix of the text colour (the same mix the upload's own stylesheet already used; `--rz-base-400` is about 1.6:1 on the dark page). The Block List's dragging tint is a mix of the primary. The error container is the same mix of danger and text as `validation.css`. The sidebar's active item is a mix of the on-primary colour. `wwwroot/css/admin.css` is rebuilt from that source. The guard fails on a hard-coded colour there, so the compiled sheet cannot grow a new one unnoticed. Umbraco's UI uses its colour tokens, not a fixed palette. Rejected: moving the rules beside one component and leaving the shared sheet unscanned (Update media's drop zone uses the shared class). (ZA-525, ZA-534, Phase 10ui-3) | ZA-525, ZA-534, D360, D366 |
| D403 | **The side panel's close control is a Material `close` icon at `zauber-icon-sm`, and its accessible name stays `general_close`.** The "×" was text in the button's own font (Arial on Windows), the one glyph outside Roboto. The account layout's error-bar dismiss is the same icon. Umbraco's sidebar modal uses an icon button with a name. Rejected: styling the "×" to Roboto (it is still a text glyph at a display size). (ZA-532, Phase 10ui-3) | ZA-532, D362 |
| D404 | **`AdminFooterActions` gives Save `BusyText` of `general_save`, both when Save submits the form and when it is a button.** Radzen's busy button replaces the label with `BusyText`, which is empty unless set, so the button had no visible word and no accessible name. Umbraco's Save keeps its label. Rejected: a different word while busy (the action is still Save). (ZA-533, Phase 10ui-3) | ZA-533, D361 |
| D405 | **The media folder's grid is named with the folder, and each row's name is a `GridRowName` link to the item** (a folder to the folder, anything else to the media item), as D432 gives the other grids that open a row. The row's own click still opens it. Umbraco's collection views make the name a link. Rejected: leaving it as the one grid a keyboard user cannot open by its name (ZA-580). (ZA-580, Phase 10ui-3) | ZA-580, D432 |
| D406 | **The typography guard's known-offenders list stays empty, so a new offence fails.** `TypographyKnownOffenders.txt` may hold comments only. The test fails on any offence and on any offence line in that file. It also reads `Tailwind/input.css` (D402). The list used to shrink as screens were converted (D366); the conversion is done. Rejected: keeping a list an offence can be added to (that hides it). (Phase 10ui-3) *Stands; D507 adds `No_font_size_outside_type_tokens` beside it.* | D366, D402 |
| D410 | **The address follower is public, so a plugin's section tree follows the page shown as the built-in ones do, Stay included: `TreeAddressFollower` in `ZauberCMS.Components.Trees` (ZP-180 adopted).** A tree makes one in `OnInitialized` with a function, calls `FollowShownAsync` once it is first drawn and disposes it with itself; the function is given the address shown (relative to the site, the path base taken off, without its query and fragment) on every navigation and after an editor kept one ("Discard changes?", Stay, `TreeState.OnNavigationKept`), with whether that is still the latest, which `TreeLevelPages.RevealAsync` takes as its `isCurrent`. `IdAfter(path, prefixes)` reads an item's id from the address and `IsPage(path, url)` matches a node's `Url`. Tidied before it freezes: `Shown` is `ShownPath` (the address, as the function is given it); a follow still loading when the tree is disposed is told it is no longer the latest, and nothing is followed after `Dispose`; `IdAfter` takes a prefix with or without a slash at either end; the address is given unescaped, and `IsPage` takes a node's address escaped or not, with a slash at either end or none, and leaves its query and fragment out (a plugin's node `Url` with a space or a query matched nothing); a canceled follow is logged too, at the debug level, as the docs promise every failed follow is; the arguments are checked; every member has XML docs. A tree makes it before its first await, and a tree that matches nodes it loads after its first draw follows again once they are in (the recycle bins did not, ZA-560). It stays a sealed class each tree owns (two subscriptions and its own "latest" count), with a `Func<bool>` for "still the latest" as D340's helper has, not a token. Docs/AdminUI.md "Tree data": the plugin's product tree follows the product page shown with it, Stay included (its `@code` is `ExampleProductTree`, a test keeping them the same). Umbraco syncs a package's tree to the open workspace the same way: in Umbraco 13 a package's editor called the public `navigationService.syncTree`, and since Umbraco 14 the tree item context a package's tree item builds on marks the item of the open workspace active on each navigation. Rejected: leaving it internal (a plugin follows `NavigationManager.LocationChanged` and `TreeState.OnNavigationKept` itself, with its own address parsing, path base and race, against the pluggable principle); a scoped service (one per circuit, while each tree needs its own subscriptions and count); an event on `TreeState` with the address (every tree would parse the address and number its follows again); a `CancellationToken` in place of `isCurrent` (a token source per navigation to create and dispose, and `RevealAsync` takes `isCurrent`); following the address in the constructor (the tree is not drawn yet, so its node cannot be selected). (coordinator's decision, Umbraco parity, Phase 10y-3) | ZP-180, D262, D340 |
| D411 | **The level position read is public, so a plugin's own EF Core tree query answers `TreeLevelRequest.TargetId` as the content and media levels do: `TreeLevelTarget.IndexOfAsync(orderedIds, targetId, cancellationToken)` in `ZauberCMS.Core.Shared` (ZP-181 adopted).** It reads the level's own ordered query of ids up to the item (D320), so ties of its order and each database's ordering (collation, NULLs, GUID order) are the pages' own, on SQLite, SQL Server and PostgreSQL; -1 when the item is not in the level. Tidied before it freezes: the parameter is `targetId`, the token is last with `= default` (Standards §11), a null query is refused, and a source EF Core does not run (a list in memory) is refused by EF's `AsAsyncEnumerable`, as its docs say; `Around` (the `Before`/`After` arithmetic of the content and media parameters, which `TreeLevelRequest` does not carry, D340) stays internal. Docs/AdminUI.md "Tree data": the example tree's query on a plugin's own `DbContext`, answering a page and a `TargetId` with it (`ExampleProductQuery`, run as written on all three databases with names that tie in all but case or outright, a test keeping the docs and it the same), with a context per call from `IDbContextFactory`: the tree asks again before an answer is in (its first follow, "Show more" meanwhile), and one context for the circuit refuses the second query on SQL Server and PostgreSQL (seen failing). Umbraco's paged tree data sources are public for package trees: its client's tree server data source base and the Management API's tree controller bases page by skip and take, and since Umbraco 16 answer the siblings around a target (`target`, `before`, `after`). Rejected: leaving it internal (a plugin would count the rows before the item by its keys, which disagrees with its pages on SQL Server and PostgreSQL, D320); a service method (it is a query helper over the plugin's own `DbContext`, not ZauberCMS's data); an overload on `IOrderedQueryable<T>` with an id selector (more frozen surface for one `Select`); a synchronous read of a non-EF source (the packaged code never runs a query synchronously, and a list in memory has its index already). (coordinator's decision, Umbraco parity, Phase 10y-3) | ZP-181, D320, D340 |
| D420 | **The Radzen rich text editor's link tool is ZauberCMS's link panel (`ContentLinkDialog`), not Radzen's own dialog: `Editors/Dialogs/RichTextEditor/InsertLink` (public, a `RadzenHtmlEditorButtonBase` tool as `InsertMedia` is, Ctrl+K).** It opens the same side panel as the Zauber editor's link item (a page from the tree with `data-contentid`, or an address with text, title, target and rel, every field labelled); the cursor in a link opens it on that link and the whole link is selected first (`InsertLink.razor.js`), so the new link replaces it; a selected or linked picture stays inside the link; the HTML is `InsertContentLinkItem`'s builders'. Radzen's dialog had two inputs without labels and an unnamed toggle (axe). Umbraco's rich text editor opens Umbraco's own link picker in a sidebar, not the editor library's dialog. Rejected: reporting it to Radzen and waiting (the admin's own panel already exists and is accessible). (Phase 10ui-2d) | ZA-531, D150 |
| D421 | **An item in the recycle bin opens read-only, says so and offers Restore; an id that is not stored says "not found" and goes to the section's start.** The content page and the media item page load with `IncludeDeleted`; a binned item shows `RecycledItemNotice` (`Admin/Shared`, public; Restore when the user may open the section whose bin it is, `IBackOfficeAccessService`, D27), its tabs' fields in `ReadOnlyFields` (`Shared`, public: a disabled fieldset round each tab's fields, not round the tabs, which are buttons), no Save and no Create; its Actions are the bin's; its Versions are compared, not restored (`ContentVersions.ReadOnly`). The page follows a restore made anywhere (Actions, the bin's tree, someone else, a page or folder above it) and is editable again, the focus on its name; a binned item's page leaves only on its own delete (`EntityPages.MediaPageLeaves(id, now, deleted)`), not on every delete anywhere. A binned list-view page opens in the editor; a binned folder's page opens the folder's item page; the media bin's tree opens its items as the content bin's does (ZP-261). A missing id: the notification, then the section's start in place of the address, after the first draw (a navigation during a full page load's first draw loaded the next page in full and lost the notification, ZA-570; the content type page too); a side panel closes. Umbraco shows a trashed document or media item in its workspace read-only, with "This item is in the Recycle Bin" and Restore, and a missing one as not found. Rejected: an error page (it was "This page could not be shown", ZA-524); the editors' own read-only state, which needs a contract every property editor honours (ZP-260). (Phase 10ui-2d) | ZA-524, ZA-570, ZP-261 |
| D422 | **The navigation editor's Sort panel orders a copy and applies it on Save, with "Discard changes?" when closed with a new order.** `NavigationItemSort` keeps the order in a field, closes with `ModalResult.Ok` and the ordered list, and puts the list it was given in that order on Save only (a plugin that read that list after Save keeps working); `NavigationProperty` applies the result. It reordered the live list as it was dragged, so a closed panel kept the order and the next save stored it (ZA-412 fixed only the item editor). Umbraco's sort dialogs change nothing until Save. Its drag-only sorting is ZA-571 (the same fix as ZA-546). (Phase 10ui-2d) | ZA-539, D260 |
| D423 | **The editor dialogs' small form gaps are closed as D232's forms have them.** The link panel's Manual address is sent as it is typed (`Immediate`), so Save is enabled before the box is left; the navigation item panel validates on submit (Enter still saves) with its DataAnnotations read through the panel's services (`[ZauberRequired]` in the admin's language) into a `FormValidation`, each message under its box and the box pointing at it, the focus on the first; the upload's Save and Clear are disabled with no file. Umbraco validates its forms inline, each message at its property, and enables a form's submit only when it can act. (Phase 10ui-2d) | ZA-537, D232 |
| D424 | **The icon chooser matches in any case and draws a page at a time.** The search is an ordinal ignore-case match, names that start with it first, then those that contain it, a space for the names' underscore; 200 icons a page with the trees' "Show more (… not shown)", the focus on the first icon it adds; how many were found is said politely (WCAG 4.1.3); "flourescent", listed twice in `MaterialIcons.All()`, is shown once. It matched only the start of a name, case-sensitive ("Home" found nothing), and drew all 2,234 icons on every key. Umbraco's icon picker filters by name in any case as it is typed. Rejected: `Virtualize` (the icons wrap in rows whose width the panel sets). (Phase 10ui-2d) | ZA-538 |
| D425 | **The media item's page footer starts with the folders above it, as the content editor's does (ZP-211 adopted).** `AdminFooterActions`' `Breadcrumb` links each folder's page, from the top, read from the item's `Path` (live folders); on the page only, not in a side panel, an item at the top has none, and it follows a Move. Umbraco's media workspace shows its breadcrumb in the footer. (Phase 10ui-2d) | ZP-211, D370 |
| D426 | **The Radzen rich text editor is given its stored value sanitised, and what is pasted.** Radzen writes its value into the page as HTML (`innerHTML`), so a stored `<img onerror>` or `javascript:` address, saved by anyone with the Content section, ran in the browser of every administrator who opened the page (reproduced). The value goes through the rendering sanitiser's rules (`DefaultHtmlSanitizerService` built without a request: no path base, D141) when it is handed in, not when the editor hands its own text back. What the rules drop is gone at the next save, as the Zauber editor already sanitises on load (release notes). Umbraco sanitises rich text in the back office through TinyMCE's own schema and the `IHtmlSanitizer` hook. Rejected: the site's `IHtmlSanitizerService` (it gives page links the path base of the page it renders, which must not be stored); a save-time sanitiser for every rich text value (a Core change for its own phase). (Phase 10ui-2d) | ZA-572, D7 |
| D430 | **A language is deleted Umbraco's way for a CMS without language variants: never the default language, never while a page or a domain has it, otherwise with its dictionary texts in one change; the service says why it refuses, in words, never the database's.** ZauberCMS ties content to a language through a page's own language (`Content.LanguageId`, which its descendants take), a domain's language (`Domain.LanguageId`, required) and the dictionary texts (`LanguageText`); the default is Global Settings' `DefaultLanguage`, else `Zauber:AdminDefaultLanguage`. A page here is never a variant of another item, so the language's content is whole pages: `DeleteLanguageAsync` refuses while any page or block has the language (the recycle bin's too, said so: Culture & Domains is not in the bin's menu) or a domain has it, naming them (the first five, then "and N more"), and refuses the default language; otherwise it deletes the language, its dictionary texts and its audit row as one `SaveChangesAndLog` (the hooks see the texts go, one veto keeps all of it) and clears the `Content` and `LanguageDictionary` caches. A page or domain given the language between the check and the save is named the same way; any other failure says so in words (`languages_deleteFailed`). `CanDeleteLanguageAsync` (new on `ILanguageService`, with the public `LanguageUsage` and `LanguageUsagePage`) answers first, so the Languages page shows the refusal without asking and its question counts the texts that go. Culture & Domains is offered on every page, published or not (ZA-582), so a draft page's language can be changed. Umbraco deletes a language's variant data, dictionary values and tags with it after a warning (its `LanguageRepository` delete clauses), never a node, and refuses the default language ("Cannot delete the default language"); its `umbracoDomain.domainDefaultLanguage` has no foreign key, so a hostname stays with no culture, which a required `Domain.LanguageId` cannot do without a migration, so ZauberCMS keeps the domain and refuses. Rejected: deleting the pages that have the language (Umbraco never removes nodes); clearing their `LanguageId` silently (their language would change unannounced); deleting the domains with it (the hostname would stop working, where Umbraco keeps it). (coordinator's rule, Umbraco parity, Phase 10ui-2e) | ZA-548, ZA-582 |
| D431 | **A list row's Delete asks first, with the item's name and what goes with it, as Umbraco asks before every delete: Languages, Dictionary, Redirects and Sitemaps.** Radzen's confirm (`DialogService.Confirm`), titled "Delete {name}" (`shared_deleteNamed`), the buttons Delete and Cancel as the role page's; the language's question counts its dictionary texts ("Delete the language French (France) and its texts in 2 dictionary items? The items keep their other languages."), the dictionary item's says its texts in every language go, the redirect's names both addresses. Each row's Delete is named with its item ("Delete German (Germany)"), carries `data-zauber-remove` and an id from the item, and the page's Create `data-zauber-list-add`, so the focus goes to the next row's Delete when the row is gone (D216), else the previous one's, else Create; a cancelled question leaves it on the Delete. The grids reload in place (`Reload()`: the page, filter and order shown; they went back to the first page with no filter while the pager kept the old one, ZA-588). A deleted redirect says so. Umbraco's collection and settings views confirm a delete in a dialog naming the item. Rejected: a recycle bin for these (Umbraco has none for languages, dictionary items or redirects). (Umbraco parity, Phase 10ui-2e) | ZA-545, ZA-588, D216 |
| D432 | **A list's row is opened by a named control, its name, as Umbraco's collection views make the name a link; the grid is named with the page's title.** `GridRowName` (`ZauberCMS.Components.Shared`, public) draws the row's name as a link to the item's page (`Url`, under the path base) or, with `OnClick`, a button that opens its side panel; it looks like the text it replaces, shows a focus ring, and stops its click and keys so the row (`RowSelect`, kept for the mouse) and the grid's own Enter do not open the item again; with an `Id` the button takes the focus back when the grid draws its rows again after the panel. Used by Languages, Dictionary, Redirects (the From URL), Sitemaps, a role's users, the content list view and the dashboards (latest content types, media, users, roles; the content dashboard's two parts). Radzen 13.3 has no parameter for the name of the grid's `role="grid"` part (an unknown attribute lands on its outer `div`), so a grid carries `data-zauber-grid-label` and the admin's script (`admin-accessibility.js`) copies it there; the D216 focus loops end when the person presses a key or the pointer, or a newer loop starts. Umbraco's list view and its tables in the settings sections link each item's name. Rejected: `aria-label` on the grid (an attribute on a `div` with no role, axe's `aria-prohibited-attr`); a named button per row besides the name (two controls that do the same, and a column that adds nothing for sighted users). (coordinator's decision, Umbraco parity, ZP-232 adopted, Phase 10ui-2e) | ZP-232, D150, D153, D216 |
| D433 | **A language whose culture is changed in place (en-US to en-GB) stays the same language: its pages, domains and dictionary texts point at it by id, and what holds it by its code follows in the same save, Global Settings' default language and the cached domains and dictionary.** Before, the default language kept the old code and the cached domain list the old culture (its `Domain` cache was never cleared), so pages on its domains, and every page with no language of its own when it was the default, lost their culture and dictionary texts until a restart (ZA-583). Umbraco 14's language update identifies a language by its ISO code and does not change it (a new language is made instead). Rejected here: refusing the change (the Edit language panel, another part's, offers it; a refusal would be a workflow change for the panel's owner to make with it). (Umbraco-informed, Phase 10ui-2e audit) | ZA-583, D430 |
| D440 | **The Sort panel (a page's or a folder's children, the root pages) is sorted with the keyboard too: every row has an Up and a Down `IconButton` named with the item ("Move Blog up") beside the drag; the button pressed keeps the focus in the row's new place and a polite status says where it went ("Blog moved to position 2 of 4"), as Reorder does (D300, D330). A move writes only the sort orders it has to (D350's rule, through `MergedSortOrder` in `SortChildrenOrder`, internal): the moved item its previous neighbour's + 1 (0 when it is first), then each after it that ties or falls below one more, until a gap; a move undone is no change. Nothing is written until Save, which also numbers the rows that still share a sort order in the order shown (each list breaks a tie its own way: the tree by date created), and gives back, as the panel's result, the items whose sort order changed, in the new order; the Sort menus save those (they renumbered and saved every child 1…n). The rows are shown by sort order whatever order they are given, a tie in the tree's order (the menus give them by sort order, date created, id). A page's Sort lists every child, the unpublished ones too, and is offered on an unpublished page; the root pages' Sort lists every root page in sort order (ZA-594).** Umbraco's Sort children dialog orders by drag and its content service writes only the items whose sort order changed (`ContentService.Sort` skips an item already at its number), every child listed, published or not; WCAG 2.1.1 asks for a way without a pointer, which the content type page's Reorder already has. Rejected: Umbraco's numbering by place on every Save (a first sort rewrites every child numbered from 1, and a move undone still writes); the arrow keys on a focused row (a row is not a control: buttons are found and named); a sort order box per row (the panel shows no numbers; Reorder's box is for numbers an editor sees). (coordinator's decision, Umbraco parity, Phase 10ui-2f) | ZA-546, D300, D330, D350 |
| D441 | **The content type page (a content type, element type, composition or folder), the role page and the user page have the item's Actions menu at the end of their header's tools, from their tree's `ITreeContextMenu`s, a plugin's included; the editing tools stay beside it (Reorder, Add property, Add tab, Edit tab; Update roles, Change password), Base and outlined as D372 has a page's other actions, Delete in the danger colour.** `EntityActionsMenu` gets `LoadItem` (`Func<Task<object?>>`): a page that edits its item passes a function that reads the stored item, as its tree gives it, each time the menu opens (D222), so an action changes what is stored and never saves the page's unsaved copy. The content type page gives the stored `ContentType` with its tree (`StructureContentTypeTree`, `StructureElementTypeTree` or `StructureCompositionsTree`) and the Structure section: Create and Create Folder on a folder, Copy, Move; the role page the role's node under Roles (a `TreeBranch` with `BranchType` `Role`, `UsersSectionTree.RoleNode`); the user page the stored `User`, which the Users tree has no node for; both with `UsersTree` and the Users section. A page whose tree and section have no item for it shows no button (the Users tree has none built in: a plugin's item listing `UsersTree` or the Users section brings it), on a plugin page with `Item` too: a menu that can only say "No actions" is not offered. Their trees have no Delete, so Delete stays a tool (proposed: ZP-280). The content type page's Save keeps the parent the type is stored under, so a Move from the menu or the tree is not undone by the page (ZA-590). Umbraco's workspaces have the entity's actions in the header (Umbraco 14+'s workspace entity action menu: a document type's Duplicate, Move, Delete; a user group's Delete; a user's Change password, Disable, Delete), with the workspace's own tools beside them. Rejected: the page's own copy as `Item` (a Move would save the unsaved edits, D222); a button that opens an empty menu; a Delete item added to the trees now (it would be a new tree action with its own page flows: ZP-280). (coordinator's decision, Umbraco parity, ZP-230 adopted, Phase 10ui-2f) | ZP-230, D220, D222, D372 |
| D442 | **A new element type, composition or folder is titled as what it is ("Create Element Type", "Create Composition", "Create Folder"; `structure_create…`), on the page and its browser tab; a role or user that is not there is said ("Role not found", "User not found") and the page goes back to Users, as the content type page goes back to Structure (ZA-453); all three say it once the page is drawn (`OnAfterRender`) and leave in place of the address (`replace: true`).** The role and user pages showed an empty page with nothing said. A navigation in the circuit's first render (the address opened or reloaded) loads the browser's page again, and a notification shown before it went with it, so the content type page's notice was lost too (ZA-592); Back no longer returns to an address that only sends you on. Umbraco names a create workspace by what it creates and, for an entity that is not there, shows a "not found" view or a notification instead of an empty workspace. Rejected: an empty page with a message (the section is where to go next, as the content type page already does). (coordinator's decision, Umbraco parity, ZA-549, Phase 10ui-2f) | ZA-549, ZA-453, ZA-592 |
| D443 | **Every editing side panel is a form: `<form @onsubmit="Save" @onsubmit:preventDefault>` round its fields, ending in `<AdminFooterActions SaveSubmitsForm="true" Cancel="@(() => BlazoredModal.RequestCloseAsync())"/>`, so Enter in a box saves as Save does and Cancel, beside it, goes through the panel's "Discard changes?".** `AdminFooterActions` gets `SaveSubmitsForm` (public, additive): its Save is then the form's submit button (Cancel before it), not a button calling `Save`, so a form saves once. Converted: Sort, Change alias, the property's Validation, Create language, Dictionary item, Add tab, Move content type, Change password, Update roles, Copy, Move, Culture and domains, Public access, Add redirect, New sitemap (Editors' and Media's panels are 10ui-2d's). No other button in a panel is a submit button (Culture and domains' Add domain was one); a panel that saves through a service saves once at a time (Create language, Dictionary item and Change password got the flag Add redirect and Culture and domains had); New sitemap shows Cancel from the start and Save disabled until a root page is chosen (it showed neither before); Enter in a Radzen list box's filter filters and sends no form (`admin-accessibility.js`, every admin form: an editor page's list box filters saved the whole type); a stored domain, which Culture and domains deletes at once, is deleted only once its name is confirmed (ZA-596). Umbraco's sidebar modals end with Close and a positive Submit in the body layout's footer, and its forms submit on Enter. Rejected: Save always a submit button (D361: a form with `OnValidSubmit` would save twice); a Cancel written in each panel's content (fifteen copies of one order the footer already keeps). (coordinator's decision, Umbraco parity, ZP-231 adopted, Phase 10ui-2f) | ZP-231, D361, D260 |
| D444 | **The Settings start page shows the dashboards the user may open, counted as the box shows them (`SectionDashboards.ForSectionAsync`, internal: a dashboard whose `SectionAlias` is the section's in any case, with `[Authorize]` only when the user passes it); with none, an administrator goes to Global Settings (in place of the start page) and anyone else is told to choose from the navigation.** It counted every dashboard of the section's exact alias, so one the user may not open left the page empty, and one whose alias differed in case was shown but not counted (an administrator was sent away from it). Umbraco filters a section's dashboards by the user's access (13's dashboard access rules, 14+'s conditions) and shows those left; its Settings section opens on its first dashboard. Rejected: an empty box; Global Settings for anyone else (administrators only, D70). (coordinator's decision, Umbraco parity, ZA-549, Phase 10ui-2f) | ZA-549, D67, D70 |
| D445 | **The SEO checker says in a polite status region that its checks are running ("Running the SEO checks") and when they are done ("12 checks done: the results are below", a plural form); a run that fails says why in its alert and clears the status.** Its results came in below with nothing said to a screen reader (WCAG 4.1.3 Status Messages). Umbraco announces the end of a long action (a health check, a publish) in a notification, which is a live region. Rejected: a notification per run (the results are on the page, and the checker is also inside a page's SEO editor); announcing each result as it comes (eleven announcements a run). (coordinator's decision, Umbraco parity, ZA-549, Phase 10ui-2f) | ZA-549, D150 |
| D450 | **The Languages list shows which language is the default and what uses each, as Umbraco's language list shows Default beside each language.** A Default column with a tick (read as "The default language") and a Used by column: the pages and blocks that have the language as their own, with how many of them are in the recycle bin, its domains and its dictionary texts; the default language says "Pages with no other language" first, never "Not used", since it is the language of every page that gets none from itself, an ancestor or its domain. Read by a new `ILanguageService.GetLanguageUsagesAsync` (`GetLanguageUsagesParameters`), the counts by language id in one grouped query per kind for the rows shown, the names left to `CanDeleteLanguageAsync` (D430). Umbraco 14's language collection has Name, ISO code, Default, Mandatory and Fall back; ZauberCMS has neither mandatory languages nor fall-backs (no variants), so its list shows the default and the uses that decide a delete. Rejected: a count query per row (the list's N+1); the mark in the name column (Umbraco gives it a column). (coordinator's decision, ZP-270 adopted, Phase 10ui-2g) | ZP-270, D430 |
| D451 | **The sitemap generator removes the files it wrote that no sitemap names any more, from a record kept per server and web root, and runs at once on the server where a sitemap is changed.** Each file it writes is recorded before its first write (a shutdown between the two can leave no file unrecorded), in a `GlobalData` row of its own, `SeoSitemapFiles:{machine name}:{hash of the web root}`; each run (start-up, six-hourly, and `RequestRun` from the Sitemaps page after a change) removes the recorded files no stored sitemap names, after reading the stored list again just before (a sitemap added on another server meanwhile keeps the file that server wrote to a shared web root), and takes them out of the record; one it could not remove stays recorded for the next run. Per server because the servers of a farm each write their own web root (D61: the generator runs wherever the file is served): one record shared by them would be emptied by the first server to clean up while the others kept their copies. Only files it wrote are removed: a file of the site's own that a sitemap's name would write over is left as it is and that sitemap not written (logged); a sitemaps.org `urlset` file of a sitemap's name, written before this version, is taken on; one of a sitemap deleted before this version stays (removed by hand, once); a file name that is not plain (letters, digits, `-`, `_`; the admin's slug always is) is neither written nor removed. The sitemap list and the record are read from the database, never a server's cached copy; a stored list that cannot be read writes and removes nothing; one sitemap that fails leaves the others and the clean-up to run. A server replaced by one with another name leaves its row (a few bytes). Umbraco renders a sitemap from content and keeps no files, so there is nothing to compare; the record follows Umbraco's per-server registrations (`umbracoServer`, an identity of machine name and application). Rejected: one shared record (a farm's servers would miss their clean-up); removing every `.xml` file no sitemap names (a site's own files); a marker in the file (files from before carry none). (coordinator's decision, Phase 10ui-2g) | ZA-586, D61 |
| D452 | **The Sitemaps page changes one sitemap at a time on the stored list, as Umbraco saves each item on its own.** Each add, edit (found by the root page the sitemap had when it was opened) or delete reads the stored list from the database, applies itself and saves (`SeoSitemapList`, internal); one server's changes take turns, so a read and its save are not split by another change on that server. A name whose file another sitemap writes (two names that made one file wrote over each other) or that makes no file name (no letter a-z or digit) is refused under the name in the panel, which stays open, as its taken root page is (ZA-421). Refused by the change, with a message, the list then showing what is stored: an edit of a sitemap deleted meanwhile ("The sitemap Blog is no longer there: someone else deleted it"), a root page or file name taken meanwhile, a stored list that cannot be read (never saved over); a delete of one already gone succeeds. A sitemap is known by its root page (it has no id), so an edit of one deleted and made again for the same root replaces the new one; changes made on two servers at the same moment can still lose one. The stored list keeps no copy of each root page any more (the page loaded them for its rows and saved them back with the list). Checked the other list pages: Redirects are rows saved one at a time (`ISeoService`), Languages and Dictionary too; Global Settings is one item saved whole, the last save winning, as with any Umbraco item (ZA-601 recorded for the default language a culture change follows, D433). Umbraco takes no optimistic lock when an item is saved: the later of two saves of one item wins. Rejected: refusing a stale list by its `DateUpdated` (the second admin would lose an edit to another sitemap, and `GlobalData` has no concurrency token, so an exact check needs a migration). (coordinator's decision, Umbraco parity, Phase 10ui-2g) | ZA-587 |
| D453 | **A page saved with a language that is not one is refused under its language box; a version restore keeps a block's own language when its snapshot's language is gone.** `StageContentAsync`, which every page and block a save writes goes through, looks the language up when it is new or changed and refuses one that is not there: "Language not found" keyed `LanguageId` (D230); Culture & Domains shows it under its language box and reads the languages again. One deleted between the check and the save (Culture & Domains' path) gets the same message, never the database's. `PublishVersionAsync` restores a block's snapshot language only when it still exists (one query for every language the snapshots name); otherwise the block keeps the language it has, and one made again has none, so it takes its page's; the page's own language is never restored (ZA-075). Umbraco checks a save's cultures against its languages and shows its own message, never a database error; a rollback copies only what the item can still hold. (coordinator's rule, Phase 10ui-2g) | ZA-585, D230, D430 |
| D460 | **Every property editor has a read-only state, Umbraco's way: an editor declares `[Parameter] public bool ReadOnly { get; set; }` and `DynamicContentProperty` passes it only to an editor that declares one; `IContentProperty` documents it with a default member (`bool ReadOnly => false;`), so an editor written before it compiles and works unchanged.** The host's read-only state is its own `ReadOnly` or the cascading `ReadOnlyFields` round it (a binned page's tabs, D421), and while it is true the host drops any `ValueChanged` an editor raises (an old editor's typing is not taken, so the page keeps its value and asks nothing); an old editor stays as read-only as the disabled fieldset makes its native boxes. A `ReadOnly` that is not a `[Parameter] bool` is not passed (`DynamicContentProperty.DeclaresReadOnly`, read once per editor type). Umbraco 14+'s property editor UI elements have an optional `readonly` property the property layout sets (a trashed document, a user without update rights, a locked variant), and an editor that ignores it stays editable. Rejected: a required member on `IContentProperty` (every plugin editor would have to change, rule 2); only a cascading value (an editor's markup must change anyway, and a parameter is what Blazor components and Umbraco's elements both take); disabling the whole editor (a value could not be selected, copied or scrolled, and a list could not be opened to read). (coordinator's decision, Umbraco parity, ZP-260 adopted, Phase 10ui-2h) | ZP-260, D421, rule 2 |
| D461 | **The built-in editors honour `ReadOnly` as Umbraco's readonly editors do: the value stays readable, nothing changes it.** Boxes use Radzen's `ReadOnly` where the component has it (text, text area, numeric without its spin buttons, date, drop-down and list box, check box list, switch, rating; the drop-downs show their choice as text, not chips with a remove button), `Disabled` where it has not (radio list, colour picker, the Radzen rich text editor, whose tools go with it); TinyMCE takes `Readonly`, the Zauber rich text editor and the code editor their own read-only option; the pickers (content, media, icons, API keys, the custom component), the navigation tree, tags and the list and dictionary managers show their items with no add, remove, choose, clear, sort or drag (no grab cursor: `PickerItem.Draggable`, new, public); the Image Cropper shows its image, focal point and crops with nothing to choose, remove, move or reset (its script moves nothing in `data-mode="readonly"`); Google Maps ignores a click; Editor Notes has nothing to change. No editor raises `ValueChanged` while read-only or rewrites its value on load because of it, and each reads it on every render, so a restored page is editable again. Umbraco's readonly property editors keep text selectable (`readonly`, not `disabled`) and hide their add and remove actions. (coordinator's decision, Umbraco parity, ZP-260, Phase 10ui-2h) | ZP-260, D460 |
| D462 | **A read-only Block List opens its blocks to be read: each block's one button is "Open …", which opens it in the side panel as `ContentEditor` with `ReadOnly` (new, public): its fields read-only, the lists inside it too, Close in place of Save and the Published switch, nothing asked on closing and nothing kept (its child scope is rolled back).** No Add New Block, no places between, no Move, Delete or drag. The content editor's `IsReadOnly` (its `ReadOnly`, or the page in the recycle bin, D421) drives the name box, the tabs' `ReadOnlyFields`, the System tab's controls (the internal redirect picker and the date created too) and the footer, and Save refuses while it is true. The navigation editor's items open the same way (`NavigationItemEditor.ReadOnly`, new, public: the item's boxes read-only, no page chosen or removed, Close). Umbraco's Block List in a read-only workspace opens a block's workspace read-only. Rejected: a block that cannot be opened (its content could not be read); a panel with Save hidden but its fields editable. (coordinator's decision, Umbraco parity, ZP-260, Phase 10ui-2h) | ZP-260, D421, D460 |
| D463 | **The navigation editor's Sort panel is sorted with the keyboard as the content Sort panel is (D440): an Up and a Down per row named with the item, the focus kept on the button pressed in the row's new place, the place said in a polite status.** The rows are one component, `SortRows<TItem>` (`ZauberCMS.Components.Shared`, public): the rows in the order shown, their names, `Move` (a row one place up or down) and `MoveTo` (a drag), each saying whether anything moved, `Changed` after a move, and `Announce` for the panel's own status; `SortChilden` and `NavigationItemSort` both use it, and a plugin's Sort panel can. The panel still orders a copy and applies it on Save (D422). Umbraco's sort dialogs are keyboard-operable (WCAG 2.1.1). Rejected: a second copy of SortChilden's markup in the navigation panel (two copies of the focus and status rules). (coordinator's decision, Umbraco parity, ZA-571, Phase 10ui-2h) | ZA-571, D440, D422 |
| D464 | **The Sort panels can put every row in one order at once, as Umbraco's Sort dialog sorts by its Name and Creation date columns: "Sort by" Name, A to Z or Z to A, and (the content and media Sort) Date created, oldest or newest first; a tie keeps the order shown; the focus stays on the button and the status says "Rows sorted: Name, A to Z"; Save stores it as any move.** Names are compared in the admin's language, ignoring case. `SortChildrenOrder.SortBy` hands the sort orders the rows were given out again, low to high, in the new order (each above the one before, so rows that shared one get one each), so a row that keeps its place keeps its number and a sort back to the order first shown is no change ("Discard changes?" is not asked); Save writes and returns only the rows whose number changed (D440). Four buttons, not a column header that turns: a button says what it does, and there is no sort state to read out. Rejected: renumbering every row 1…n (D440's reason). (coordinator's decision, Umbraco parity, ZP-281 adopted, Phase 10ui-2h) | ZP-281, D440, D350 |
| D465 | **The Editors' and Media's editing side panels are forms with Cancel beside the submit Save, as D443 made the others: every property editor's settings panel, the link panel (its two tabs; the tab shown says which link is made), the navigation editor's item and Sort panels, Move media, the media form in a panel (Create folder) and Upload media.** The settings panels take the panel's `BlazoredModalInstance` for Cancel (a plugin's settings panel with the old `<AdminFooterActions Save="Save"/>` still works, without Enter or Cancel); the media form is a form on its page too (Enter saves, no Cancel); the upload shows Cancel only when it is the panel (`MultipleMediaUpload.ShowCancel`, new, public, set by the Upload menu), not on a page or inside a media chooser, and refuses a Save with no file. Not forms: a media pick's crops (applied as they are made, closed with Done), the tag manager (each change saved at once) and the choosers (a click chooses). Umbraco's sidebar modals end with Close and Submit and submit on Enter. (coordinator's decision, Umbraco parity, ZP-231 adopted, Phase 10ui-2h) | ZP-231, D443 |

| D470 | **Restore of a page or a media item whose parent is in the recycle bin, or gone, asks where to put it and restores it there; while that parent is live it goes back where it was, with no question.** The side panel `RestoreToPlace` (public) offers the live tree — the pages, or the media folders — and the top level (a page only when its type may be at the root; media always). Nothing is saved until a place is chosen; Cancel discards it. The choice is said in a polite status. Content goes through `SaveContentAsync` with the new `ParentId` (the save checks the place is live and not below the page, and rewrites the paths below it). Media takes `RestoreMediaParameters.ChangeParent` and `ParentId` (null is the top level): a live folder, not the item or a folder below it, and the paths below it are rewritten. The recycle bin's Restore, the page's and the media item's Restore, all use it (`RecycleBinRestore`). Umbraco's Restore dialog offers another location when the original parent is in the recycle bin or has been deleted ([Recycle Bin](https://docs.umbraco.com/umbraco-cms/fundamentals/data/recycle-bin)). Rejected: "restore the parent first" as the only way (an item whose parent was deleted for good could not come back, ZP-262); dropping it at the top level with no choice. (coordinator's decision, Umbraco parity, ZP-262 adopted, Phase 10ui-2i) | ZP-262, D421, D48 |
| D471 | **The media tree and a folder's list are in sort order, then name, then id, so a folder's Sort is what they show. A new item in a folder someone has sorted (the highest sort order above 0) goes after the others (that highest + 1); a folder never sorted, every item 0, stays in name order.** The bin's top stays the most recently binned first. `GetMediaOrderBy.SortOrder` is that order, for a site's own query. The media tree and the lists were in name order, so a Sort wrote numbers nothing in the admin read (ZA-597, D320). Umbraco orders a media folder by sort order, and a new item is placed at the end of a sorted folder. Rejected: leaving the tree in name order and taking Sort off media (the Sort panel is already there, D440); numbering every unsorted folder from 1 (it would reshuffle a site that has never sorted). (coordinator's decision, Umbraco parity, ZA-597, Phase 10ui-2i) | ZA-597, D320, D440 |
| D472 | **The content type page follows the stored type. Deleted, it goes to the type's folder while that folder is there, else to Structure, and says who when someone else deleted it. Changed in what the page shows, a page with no unsaved edits shows the stored type (the tab that was open stays); a page with unsaved edits says who changed it and offers "Show the stored type", which asks before the edits are dropped. A Move, and the page's own save, are not that notice: the Save keeps the stored parent (ZA-590), and the page remembers what it just stored before it hears its own change.** It compares the name, alias, description, icon, the lists and the properties, not where the type sits or when it was saved. Umbraco's document-type workspace reloads the entity when an action, or another user, has changed what is stored, and does not throw away unsaved work to do it. Rejected: always reloading (the unsaved edits would go); the next Save writing the page's copy over the stored change with nothing said (ZA-598). (coordinator's decision, Umbraco parity, ZA-598, Phase 10ui-2i) | ZA-598, ZA-590, D223, D441 |
| D473 | **Delete is a tree action for a content type, an element type, a composition and a folder, for a role and for a user, so it is in those trees' menus and in the editors' Actions (D441); the pages' own Delete buttons are gone.** Asked first, and the content type and the role are named. A folder that still holds a type, an element type, a composition or a folder is refused, so they are not left out of every Structure tree (ZA-622). The Admin role is not offered. A role is deleted only when `CanDeleteRoleAsync` allows it; a user only when `CanEditUserAsync` allows it, and the service still refuses your own account and the last administrator. The open page leaves when its item is gone: a content type to its folder, else Structure; a role or a user to Users; someone else's delete is said. The Users tree has no user node, so a user's Delete is on the user page's Actions, and on a plugin's tree that gives the `User`. Umbraco's entity actions include Delete for document types, user groups and users, in the tree and in the workspace ([Workspaces](https://docs.umbraco.com/umbraco-cms/customizing/extending-overview/extension-types/workspaces)). Rejected: a Delete button on the page as well as the menu (two controls for one action; the header tools stay the editing ones, D441). (coordinator's decision, Umbraco parity, ZP-280 adopted, Phase 10ui-2i) | ZP-280, D68, D441, ZA-622 |
| D480 | **A sitemap file the generator writes at the top of the web root is not a static web asset.** `ZauberCMS.targets` (`ZauberExcludeGeneratedSitemaps`, before `ResolveProjectStaticWebAssets`) removes from `Content` every top-level `wwwroot/*.xml` the project file did not name itself (the SDK's glob defines those; a project's own `Content Include`, after removing the glob's item, keeps `DefiningProjectFullPath` as the project and stays). They are not published and `MapStaticAssets` has no endpoint for them, so deleting the file (D451) answers 404 instead of 200 with an empty body, and a published site does not ship a stale copy. `UseStaticFiles` still serves the file the generator writes at run time. The template and `ZauberCMS.Web` gitignore `wwwroot/*.xml`. The dev site references the project, so it imports the targets itself. Umbraco generates its XML sitemap on request rather than as a file in the web root. Rejected: writing the files into a folder of their own (every existing sitemap address is `/{name}.xml`). (ZA-600, Phase 10ui-2j) | ZA-600, D451 |
| D481 | **Global Settings saves only the fields the page changed, onto the settings as they are stored now.** The page keeps the copy it loaded (`GlobalSettingsSave`, internal). Save reads the stored row uncached and copies across each field that differs from that copy, including API keys by name (one the page added, changed or removed; one only the stored settings have stays). A language's culture change (D433) or another admin's save of a field this page did not touch is not written back. Two saves from the same loaded copy do not undo each other. After a save the boxes show what was stored. Umbraco saves a settings section's own fields. Rejected: refusing the whole save when `DateUpdated` differs (the page's other edits would be lost, and the language change is not a conflict with a site name). (ZA-601, Phase 10ui-2j) | ZA-601, D433, D452 |
| D482 | **A sitemap leaves out a page restricted to members, on the page itself or under an ancestor.** One query per run reads the content ids that have a role. A page is left out when its id is among them or any id in its path is: public access set on a page is copied onto the pages below it, and a page made later still has that ancestor in its path, which is how the front end decides the page is not public. The address is not in the file, so a search engine is not sent to the login page. Umbraco's XML sitemap excludes protected content. Rejected: listing the address anyway (the finding). (ZA-602, Phase 10ui-2j) | ZA-602 |
| D483 | **A version restore leaves out a block whose element type was deleted since, and says so.** The block is not inserted (that failed on the content-type foreign key, with the database's message). Its id is taken out of the block-list value (a JSON array of ids) on the page and on the blocks that were restored. A block inside one that was left out is left out too, because its parent row is not there. The restore succeeds, with a warning per block whose type is gone (`content_restoreBlockTypeGone`). A block whose type is still there is restored as before, including one whose language was deleted (D453). Umbraco rolls back to the values that still exist. Rejected: failing the whole restore (ZA-585's reason). (ZA-603, Phase 10ui-2j) | ZA-603, D453 |
| D484 | **The sitemap generator notices a change made on another server within two minutes.** Between the six-hourly runs it reads the stored list's `DateUpdated` (one uncached query, `GlobalData` already has the column) every two minutes, and runs when it differs from the row the last run read. The server that saved the list still runs at once (`RequestRun`, D451). Nothing is added to the schema. Umbraco's servers pick up each other's changes through its cache instructions ([Load balancing](https://docs.umbraco.com/umbraco-cms/fundamentals/setup/server-setup/load-balancing)). Rejected: a shared lock or a new table (the date is already stored). (ZP-290 adopted, Phase 10ui-2j) | ZP-290, D451, D61 |
| D490 | **The tag editor is sorted with the keyboard as the Sort panels are (D440, D463): an Up and a Down per row named with the tag ("Move News up"), the focus kept on the button pressed in the row's new place, the place said in a polite status ("News moved to position 2 of 4").** The rows are `SortRows<TItem>` (`ItemContent` is the name box and the remove; Up, Down, the drag and the status stay the component's). A move is saved at once, the way a drag already was (`SetSortOrders`: every tag's sort order). There is no second Save: the tag editor is not a form (D465). Umbraco's sort dialogs are keyboard-operable (WCAG 2.1.1). Rejected: a second copy of the Up, Down, focus and status rules in the tag editor. (coordinator's decision, Umbraco parity, ZA-611, Phase 10ui-2k) | ZA-611, D440, D463, D465 |
| D491 | **A read-only property's text can be selected and copied, as Umbraco's readonly editors keep it (readonly, not disabled), and an editor written before `ReadOnly` still cannot change the value.** `ReadOnlyFields` stays a fieldset and still cascades its state. `DisableNativeControls` (new, public, default true) is what disables every native box in it, so a plugin page that wraps its own boxes keeps D421. The content and media pages pass false: a disabled fieldset would also disable a read-only text box. An editor that declares `ReadOnly` is then not inside a disabled fieldset, so its text box is `readonly` and can be copied, and the host still drops `ValueChanged`. An editor that does not declare it is put in its own disabled fieldset by `DynamicContentProperty`, so its native boxes and buttons stay blocked. Boxes in those pages that are not property editors (the content URL, the media name and alt text) are `ReadOnly` themselves; the media file box is disabled and its remove is not offered. Rejected: taking `disabled` off every `ReadOnlyFields` (a plugin's raw boxes would become editable); leaving the content page's fieldset disabled (the text cannot be copied, ZA-612). (coordinator's decision, Umbraco parity, ZA-612, Phase 10ui-2k) | ZA-612, D421, D460, D461 |
| D500 | **A database that already has pages is not a new site.** The installer asks only for the administrator (the account the sample database is missing) and then review. A page is content that is not a block and not in the recycle bin (`FindExistingSiteAsync`, public, on `IInstallService`). The posted site name, language, registration switch and starter kit are ignored, and no kit runs. `GlobalSettings.SiteName`, `DefaultLanguage` and `AllowRegistration` that are already stored stay. When no name is stored, the root page's name (first by sort order, then name) is saved as the site name and nothing else on the settings is changed; pages and no name at all leave no settings row. Umbraco's installer, pointed at a database that already has content, upgrades instead of offering a starter kit. Rejected: still asking for a name and starter content and writing them over the pages (what a clone of the sample site showed); deleting the pages; treating the seeded Editor role or a block as a site. (owner, 2026-11-29) | D19 |
| D501 | **Application code does not opt in to Runtime Async.** .NET 11 compiles the runtime and the ASP.NET Core shared framework with `runtime-async=on`. For a project's own methods it is still a preview: `<Features>runtime-async=on</Features>`, and `EnablePreviewFeatures` is not required. It covers `async` methods that return `Task` or `ValueTask`; async iterators and `async void` stay on compiler state machines. It is off here, and `async`/`await` stays. Adopt it only after it leaves preview. (Phase 12) | Phase 12 |
| D502 | **Form validation goes through `EditContext.ValidateAsync`.** In .NET 11 `EditContext.Validate` is obsolete and throws when a handler registers asynchronous work, and `EditForm` awaits `ValidateAsync` before `OnValidSubmit`. An `async void` handler is not waited for, so a submit would succeed before FluentValidation finished. `AddFluentValidation` registers with `AddAsyncValidator`, and a field change with `RegisterAsyncFieldValidator`. A validator that throws still leaves the form invalid. `FluentValidationValidator.Validate` stays, obsolete, and blocks on `ValidateAsync` (it can deadlock on a circuit). The account pages await `ValidateAsync`. (Phase 12) | Phase 12 |
| D503 | **The SQL Server context generates SQL for compatibility level 150 unless configuration says otherwise.** EF Core 11's default is 160 (SQL Server 2022), and some `Skip`/`Take` and `Math.Min`/`Math.Max` translations then use `LEAST`/`GREATEST`, which SQL Server 2019, or a database still at 150, rejects. 150 is what EF Core 10 generated. `Zauber:SqlServerCompatibilityLevel` (default 150, from 80 to 170) is read from configuration, like the connection string; a change in code is a start-up warning and does nothing. SQLite and PostgreSQL ignore it. (Phase 12) | Phase 12 |
| D504 | **.NET 11's new Blazor analysers, and where one does not fit.** `StateHasChanged` at the end of an event handler is removed (BL0012): the framework renders when the handler finishes. Two stay, with the diagnostic off at the line: `ShowStoredTypeAsync` also runs from the content-type changed callback, and the cropper's `ReadImageSizeAsync` also runs from `OnAfterRenderAsync`, and neither of those renders on its own. A JS interop call sits in a try that catches `JSDisconnectedException` (BL0016), so a circuit that has gone does not tear the component down; a script error still propagates. Test doubles that implement `IJSRuntime` turn BL0016 off. BL0013 (`GetAuthenticationStateAsync` without `AuthenticationStateChanged`) is off: the admin is a full page load on every navigation, a click reads the user for that click, and the account pages and the front end are static SSR. The Razor compiler does not honour that `.editorconfig` severity, so `NoWarn` carries BL0013 as well. (Phase 12) | Phase 12 |
| D505 | **The admin and the default account layout are on Radzen's free Standard theme (`standard`, dark `standard-dark`), without Radzen's WCAG file.** The owner's calls in the UI redesign (`Docs/ui-ux/ROADMAP.md` decision register: L-1, the free Standard theme plus ZauberCMS's own layer, no paid theme; L-7, a dark theme like shadcn/ui's). `App.razor` and `Pages/BlankLayout` give `RadzenTheme` the theme the cookie means; `AdminTheme` (public) names the pair (`Light`, `Dark`) and the appearance toggle swaps them. `AdminTheme.FromCookie` maps a cookie written on the material theme: `material-dark` → `standard-dark`, `material` and anything else → `standard`, so a user keeps their light or dark choice. `App.razor` writes such a cookie again with its new value before the admin's circuit starts: Radzen's `CookieThemeService` reads the browser's cookie there and would set the old theme back. The cookie's name, path, year and `SameSite=Lax` are unchanged (D204). The contrast is ZauberCMS's tokens' (`Docs/ui-ux/contrast.md`: 104 pairs, AA in both themes), measured on Standard without the WCAG file, so `Wcag` is off; turning it on means measuring again (UI-UX guide §5.2). Umbraco's back office is one design system: its own tokens over its own components. Rejected: a paid Radzen theme (Material 3, Fluent, Zen; L-1); material with its WCAG file (its pink secondary, upper-case buttons and display sizes are what the redesign replaces); Standard with `Wcag="true"` (the mock-ups and the contrast table were measured without it). (owner, 2026-11-30 and 2026-12-01; UI redesign P1, R1.1) | D400, D204, L-1, L-7 |
| D506 | **The admin's look is ZauberCMS's design tokens over Radzen: `zauber-theme.css` (the tokens, the `--rz-*` variables set from them, a small selector layer) and `zauber-components.css` (ZauberCMS's own classes), in `ZauberCMS.Components/wwwroot/css`, loaded after Radzen's theme and before plugins' stylesheets; the light or dark tokens switch on `data-zauber-theme` on `<html>`.** The design system is `Docs/ui-ux/UI-UX-GUIDE.md` (owner-approved mock-ups and tokens, L-1, L-7); `Docs/ui-ux/tokens/tokens.json` is the source of every value, and the token block is the generated one (`build_tokens.py`), copied in unchanged and checked against `tokens.json` by `ThemeGuardTests`. Order in `App.razor` (guide §5.2): `RadzenTheme`, `zauber-theme.css` (so its `--rz-*` values win without `!important`), `zauber-components.css`, the scoped bundle (`validation.css` folded into the two files in R1.5), then the editors' and plugins' stylesheets, which can use the tokens; the account layout loads the two files after its `RadzenTheme`. No `!important` in either file and token values only outside the token block (`ThemeGuardTests`): eleven tokens the approved layer needed are added to `tokens.json` (`font-mono`, `space-icon-gap`, `space-button-inline`, `size-icon-sm`, `size-indicator`, `size-underline`, and the five layers of guide §4.11 as `z-raised`…`z-drawer`). `App.razor` writes `data-zauber-theme="light"` or `"dark"` from the theme cookie in the same render as `RadzenTheme`'s stylesheet (no light first paint); outside the admin only `dark`, for the account pages and the fallback views, which follow it. The appearance toggle sets it again with one script call (`admin-theme.js`, from `SectionLayout`'s `ThemeService.ThemeChanged`), so the switch needs no reload. A link is `--zauber-color-accent-text` (`--rz-link-color`). `zauber-components.css` starts with a short set of shared layout classes (AdminUI.md "Styling") for the screens' inline styles and Tailwind utilities. Umbraco's back office is one design system with its tokens in custom properties. Rejected: the layer written into a `.razor.css` (it styles Radzen's own markup, which scoped CSS cannot reach); a class or `@media` on the body for dark (the `--rz-*` map resolves on `:root`, so the tokens must switch there); a utility framework of our own (the shared classes are only the patterns that recur). (owner, 2026-11-30 and 2026-12-01; UI redesign P1, R1.2) | D505, D401, L-1, L-7 |
| D507 | **The admin's type is Inter and seven type tokens: `admin-type.css` is folded into `zauber-theme.css` and `zauber-components.css` and removed.** The family is Inter Variable from Radzen.Blazor's own fonts folder (`_content/Radzen.Blazor/fonts/InterVariable.woff2`, an `@font-face` in `zauber-theme.css`; nothing from a CDN, no new licence), on `body` too. The sizes are the UI-UX guide's seven tokens (`--zauber-type-display` 600 24/32, `-title` 600 18/26, `-heading` 600 15/22, `-body` 400 14/20, `-label` 500 14/20, `-small` 400 13/18, `-caption` 600 12/16), each a weight, size and line height without the family, so a rule writes `font: var(--zauber-type-x) var(--zauber-font-sans)`. The role classes keep their names and move to `zauber-components.css`: `zauber-page-title` (title), `zauber-box-title` and `zauber-group-title` (heading), `zauber-label` (label, title colour), `zauber-help` and `zauber-meta` (small, secondary colour), with `zauber-display`, `zauber-caption` and `zauber-tabular-nums` new; `zauber-code` takes the new `--zauber-font-mono`. The parts `admin-type.css` styled (`AdminPageHeader`, `AdminBox`, `AdminFooterActions`, `EditorRow`, `TailwindAlert`'s `.zauber-alert`, now the tone's tint with its text colour, the publish state, the workspace views, the name and alias fields, the current section, the tree's pending and restricted marks) move to `zauber-components.css` on tokens, with no `!important` (the current view and section are drawn by a pseudo-element). The account layout loads `zauber-theme.css`, `zauber-components.css` and `account.css`; the installer serves Inter in place of Roboto Flex (D365's mechanism unchanged; its colours and sizes wait for the redesign's P8). A guard keeps it: `TypographyGuardTests.No_font_size_outside_type_tokens` reads every stylesheet of ZauberCMS's and fails on a `font` not from a type token, a `font-size` not from a `--zauber-*` token (an icon: `size-icon`, `size-icon-sm`) and a `line-height` in a length. The custom properties of `admin-type.css` are gone (release notes): `--zauber-font-family` → `--zauber-font-sans`; `--zauber-type-page-title`, `-box-title`, `-group-title`, `-help`, `-meta` → `-title`, `-heading`, `-heading`, `-small`, `-small`; `--zauber-type-label` no longer has the family; `--zauber-title-color`, `--zauber-text-color`, `--zauber-help-color` → `--zauber-color-text-title`, `--zauber-color-text`, `--zauber-color-text-secondary`. Umbraco's UUI has one family and a handful of type tokens that no component overrides. Rejected: keeping the old names as aliases (two names for one value, and `--zauber-type-label` would have to mean two things); new names for the role classes (every screen and plugin uses them; their look is what changed). (owner, 2026-11-30 and 2026-12-01; UI redesign P1, R1.3) | D360–D366, D400–D406, D505, D506 |
## Working rules for the rework

1. One phase (or one finding group) per change; keep diffs reviewable. **Commit to `rework-2026` at the end of each
   phase** (owner instruction 2026-11-25), once it builds and is verified; push only when asked. Never commit
   `ZauberCMS.Web/app.db`.
2. Every fix: follow [Standards.md](Standards.md), grep all callers of anything whose signature/default changes,
   `dotnet build ZauberCMS.sln -c Release` clean, and state how it was verified (run the app for UI behaviour).
3. After fixing, take the finding out of the open list in `.audit/report.md` and add it, with how it was verified, to
   the phase's section at the top of `.audit/history.md` (keep the ID); update any doc the change makes stale.
   Re-run `/audit changed` at the end of each phase.
4. Schema changes: three migrations via `migrations.ps1` — and from Phase 6 on, verify on PostgreSQL too.
5. Public API (D18): everything ships as v5. Prefer additive changes and `[Obsolete]` where cheap; a break is allowed
   when it buys something, and goes in the phase's release notes ("Breaking:"). The big deliberate batch stays in
   Phase 11.
6. Add a regression test with each fix. Where a skipped test is already waiting for the finding
   (`Skip = "ZA-NNN (open)…"`), remove the skip in the same change.

## Phases (in order)

### Phase 0 — Critical hotfix — DONE 2026-11-25
- **ZA-044** fixed: `[Authorize(Roles = Admin)]` added to the three `/admin/seo/*` pages. Verified by running the
  app (anonymous requests redirect to login); details in [.audit/history.md](../.audit/history.md).
  ⚠ The hole is still in the **published 4.1.3 packages**: the fix is only on `rework-2026`. Owner decision D17:
  no hotfix; the fix ships with the v5 release.

### Phase 1 — Dependencies to latest on .NET 10 (D4) — DONE 2026-11-25
- Everything is on its latest version that runs on .NET 10 (Radzen 13, MailKit 5, HtmlSanitizer 11, ZauberCMS.RTE
  3.0.0, Microsoft.* 10.0.15, …). Build has 0 warnings; the vulnerability scan is clean. What was and was not
  tested is listed under ZA-130 in [.audit/history.md](../.audit/history.md) — read it before relying on an untested path.
- Held back on purpose: **Serilog.AspNetCore** stays on 10.0.0 (11.0.0 depends on Microsoft.Extensions 11.x) → Phase 12.
- **ZauberCMS.RTE**: migrated to the 3.x API on 3.0.0 in this phase; now on 4.0.0 (see "After Phase 4").
- **Blazored.Modal** (deprecated, repo archived) is now **vendored**: its source lives in `ZauberCMS.Core/Modal/`
  (same namespaces; moved to `ZauberCMS.Components/Modal/` in Phase 11e), the NuGet package is gone, and it is ours to maintain (ZA-133). Radzen was ruled out because its
  side dialogs cannot nest. Release notes must tell sites to drop any direct `Blazored.Modal` package reference.
- Not done (optional, own commit): `Directory.Packages.props` + `global.json` — now part of Phase 11.
- Still to smoke-test by hand when convenient: media insert in the editor (sample DB has no media), two editors on
  one page, the user editor, large content, sending an email.

### Phase 2 — Test foundation — DONE 2026-11-25
- `tests/ZauberCMS.Core.Tests` and `tests/ZauberCMS.Components.Tests` (xUnit v3) are in the solution; CI runs them
  in the build job, which the publish job depends on. 54 tests: 50 pass, 4 are skipped because they describe open
  bugs (ZA-011, ZA-036, ZA-045, ZA-118) — each was seen failing first; remove the skip with the fix.
- Covered: DI container builds and validates for all three providers; an empty SQLite database migrates; no model
  changes missing from the migrations ×3; same migrations on all providers; content soft delete, recycle, restore
  and permanent delete defaults; content save (slug, unique URL); user delete; `BlockListState`; property-editor
  type names; appsettings key parity.
- Not built yet, add with the phase that needs them: external sign-in (ZA-002, Phase 4), draft save leaves blocks
  unpublished (ZA-038, needs bUnit or the block list redesign), tests on real PostgreSQL/SQL Server/Redis (Phase 6),
  template smoke test (Phase 11). The CI test step has not run on GitHub yet (CI only runs for `main-static`).

### Phase 3 — Broken admin actions — DONE 2026-11-25
- Fixed: ZA-001 (recycle-bin restore / final delete / open), ZA-045 + ZA-088 (delete user), ZA-076 (Culture &
  Domains false error), ZA-103 (email confirmation, incl. change of email), ZA-058 (layout re-render reloaded
  editors), ZA-081 (silent context-menu failures), and ZA-137 (new: dashboard grids listed soft-deleted rows).
  Details and how each was verified: [.audit/history.md](../.audit/history.md).
- Public API additions (no breaks): `DeleteUserParameters.UserId` is `[Obsolete]` (use `Id`; still honoured);
  new `ConfirmEmailParameters.NewEmailAddress` and `DataGridParameters.IncludeDeleted`. Behaviour change for
  the release notes: `GetDataGridAsync` no longer returns soft-deleted Content/Media/User rows by default.
- Found, not fixed: ZA-138 (`SectionLayout` renders `<RadzenComponents>` twice, so every notification and dialog
  is doubled). Small; fix it whenever the owner wants.
- Not verified: a real confirmation email round trip; a forced context-menu failure in the browser.

### Phase 4 — Access control & identity — DONE 2026-11-25
- Fixed: ZA-053, ZA-052, ZA-059, ZA-002, ZA-020, ZA-019, ZA-003, ZA-060, ZA-132 (route half), ZA-021, ZA-022,
  ZA-005, ZA-138, and ZA-139 (new: content grids refused every filter). What each fix does and how it was
  verified: [.audit/history.md](../.audit/history.md).
- New open finding: ZA-140 — services do no authorisation of their own (the other half of ZA-132). Not done on
  purpose: a role check inside the services would break sites and plugins that save from the front end. It needs
  a permission design and the owner's decision.
- New settings (all three appsettings files, all with defaults that keep existing sites working):
  `Zauber:SiteUrl`, `Zauber:ForwardedHeaders` (`Enabled`, `KnownProxies`, `KnownNetworks`),
  `Zauber:HtmlSanitizer:AllowedIframeHosts`, `Zauber:Identity:ExternalProviders:Facebook|Microsoft:TrustEmail`.
- Public API additions (no breaks): `HandlerResult.RefreshSignInTicket`, `RefreshSignInTicketService`,
  `ZauberSignInManager.CreateExternalUserAsync` / `HasVerifiedEmail` / `EmailVerifiedClaimType`, `SeoHttp`,
  `RedirectTarget`, `AdminAccess`, `AdminAccessMiddleware`, `MediaSecurityHeadersMiddleware`, `SvgSanitizer`,
  `UploadContentCheck`, `ZauberSetup.BuildForwardedHeadersOptions`, settings classes
  `ForwardedHeadersSettings` and `HtmlSanitizerSettings`.
- Behaviour changes for the release notes (things a site owner or plugin author can notice):
  - A page under `/admin` with no `[Authorize]` of its own is now admin-only. A plugin page for another role must
    say so with its own `[Authorize(Roles = "…")]`.
  - With an admin IP allow-list, other addresses get 403 on every `/admin` request (was a forced sign-out on
    page load). Behind a proxy, enable `Zauber:ForwardedHeaders` or the proxy's address is what is compared.
  - Six wrong passwords lock an account for five minutes.
  - Facebook and Microsoft sign-up needs `TrustEmail: true`; Google works as shipped.
  - Rich text: iframes only from the allowed hosts; `data:` addresses only for bitmaps in images.
  - Uploads: text files that contain HTML or script are refused; files whose content does not fit the extension
    are refused for more formats than before.
  - SEO checker: private and loopback addresses are refused unless they are the site itself.
  - Grid filter/sort strings that touch secret columns or anything but plain columns throw `ArgumentException`.
  - Redirects: a target must be a local path or an http/https address; older rows that are not are skipped.
  - The sign-in cookie is re-checked every 5 minutes instead of 30 (one small query per signed-in user).
- Not verified: external sign-up against a real provider (owner will test, D8); anything behind a real proxy;
  an SVG upload through the admin UI (tested at the storage provider); tooltips and dialogs outside the Content
  section after the `<RadzenComponents>` change.
- Seen in this phase and handled afterwards ("After Phase 4"): the redirect editor's `/` prefix and the
  Spanish text in the admin.
- Also added in this phase, at the owner's request: the "pluggable and updatable" core principle in `AGENTS.md`.

### After Phase 4 — owner follow-ups — DONE 2026-11-25
- **ZauberCMS.RTE 4.0.0** (D12). Both csprojs bumped; the stylesheet link is gone from `App.razor` (the editor
  loads it). The CMS toolbar has the `embed` item. New `IRichTextEmbedService` / `DefaultRichTextEmbedService`
  (Core, replaceable): one provider list for the editor and for rendering; the default sanitiser expands
  placeholders after sanitising, so a site that renders rich text through `IHtmlSanitizerService` shows videos
  with no change. **ZA-134 fixed. ZA-136 fixed** (the 3.0.0 link workarounds are gone, `Rel` is pre-filled
  again); its last point, `data-contentid` lost when a content link is edited on the Manual tab, moved to ZA-135.
  Not taken: the other new toolbar buttons (indent, colours, find/replace, fullscreen, …) — owner's choice.
  The "3.1 upgrade brief" the 4.0 brief refers to was never given to this session; the package README was used.
- **Redirect editor** (D11): a full http/https target is kept as typed, anything else becomes a local path
  (`RedirectTarget.Normalize`), an invalid target shows a message. Found on the way and fixed (**ZA-142**): the
  redirect middleware kept its compiled list for five minutes, so a new redirect did nothing and a deleted one
  kept working until then; save and delete now drop the list (per process).
- **Spanish text in the admin** (**ZA-141**, fixed): relative dates and number/date formats in the admin followed
  the language of the root content, because `CultureMiddleware` treats the `/_blazor` connection request as a
  request for the home page and the circuit keeps that culture. The admin now always runs in
  `Zauber:AdminDefaultLanguage` (`AdminCulture`, `AdminCultureCircuitHandler`, and the middleware for `/admin`
  requests). The two layouts no longer set the process-wide default culture. Left open as **ZA-143**: front-end
  interactive components still get the root content's language, whatever page they are on.
- **ZA-140**: decided (D10), scheduled as Phase 10a.
- Build 0 warnings; 259 tests (256 pass, 3 skipped as before).
- Seen in the browser on the scratch database: existing YouTube iframe → embed card, foreign iframe → warning
  toast, new Vimeo embed through the button, block and page save, stored HTML holds placeholders only, public
  page shows both players; link create / re-edit (Rel pre-filled, no nested link); external, local and refused
  redirect targets, a new redirect working at once; admin dates in English with a Spanish root.
- Not verified: two editors on one page and an editor in a *nested* block side panel (one editor in a block
  side panel was checked); dark theme; a site with its own `IHtmlSanitizerService`.
- Release notes: content with YouTube/Vimeo iframes is rewritten to placeholders the next time an editor opens
  and saves it, and iframes from other hosts are then lost (they are still rendered until that save if the host
  is in `Zauber:HtmlSanitizer:AllowedIframeHosts`); a custom `IHtmlSanitizerService` must call
  `IRichTextEmbedService.Expand`; rendered embeds are `figure.zauber-embed`; the admin ignores the browser's
  and the content's language; public API additions `IRichTextEmbedService`, `DefaultRichTextEmbedService`,
  `AdminCulture`, `AdminCultureCircuitHandler`, `RedirectTarget.Normalize`, `RedirectMiddleware.ClearCache`.

### Phase 5 — Content integrity — DONE 2026-11-25
- Fixed: ZA-046 (duplicate URL breaks front-end), ZA-047 (drafts discarded), ZA-048 (recycle parent/children),
  ZA-049 (copy shares draft), ZA-065, ZA-066, ZA-067 (publish/slug/nested-URL leaks), ZA-070, ZA-074, ZA-075,
  ZA-079, ZA-016, ZA-135 (rich-text content links). What each fix does and how it was verified:
  [.audit/history.md](../.audit/history.md). Build 0 warnings; 315 tests (312 pass, 3 skipped as before). `/audit changed` found six more
  problems in the change: four fixed, two logged as new Low findings ZA-144, ZA-145.
- No schema change. Public API additions (no breaks): `ContentUrl` (Core, `ZauberCMS.Core.Content`),
  `ContentMappingExtensions.MapDraftTo`, `InsertContentLinkItem.FindContentId`, `ContentLinkDialog.ExistingContentId`;
  XML docs on `SaveContentParameters` and `QueryContentParameters.IsDeleted`. `RestoreContextMenu` gained a
  `NotificationService` constructor parameter (built by discovery; only code that news it up is affected).
- Behaviour changes for the release notes:
  - Recycling a page recycles everything below it; restoring it restores the pages that went with it (not ones
    binned on their own earlier); a page can't be restored while its parent is in the bin; permanently deleting a
    recycled page deletes the recycled pages below it. The recycle bin lists only the top-most recycled items.
  - Rich text: links to recycled pages are kept (they were removed when the editor opened).
  - Saving a page with a URL that another live page has is refused; generated, copied and restored URLs get a
    `-1`, `-2`… suffix. Copies are `<url>-copy` (suffixed when taken) and no longer share the original's draft.
  - Sort, move, restrict access, culture and restore (saves with `ExcludePropertyData`) keep a pending draft.
  - Request slugs are matched case-insensitively and without leading/trailing slashes on every provider.
  - Blocks get no URL and are never served as pages; an unpublished domain root or redirect target is not served;
    `Children` on the front end and in queries never contain recycled (and on the front end, unpublished) items.
  - Restoring a version changes name, navigation settings, values and blocks only, and discards the pending draft.
  - A content type used by drafts or recycled pages can no longer be deleted (it silently deleted them before).
  - Moving a page under its own descendant is refused; moving rewrites the stored paths below it.
- Not verified: draft kept across a sort and then published in the browser (service tests only), version restore
  from the Versions tab, content-type delete and copy from the admin menus; anything on PostgreSQL/SQL Server.
- Left as it was: with `EnablePathUrls`, a moved page keeps its URL (URLs are built only on create). ZA-143 says
  "Phase 5" in the report but was never in this phase's list; it is still open.

### Phase 6 — PostgreSQL & Redis made real — DONE 2026-11-25
- Fixed: ZA-050 (PostgreSQL install failed; unique version indexes missing everywhere), ZA-007 (raw SQL on
  PostgreSQL), ZA-017 (search under a Turkish server culture), ZA-122 (design-time factory file name), ZA-051,
  ZA-014, ZA-055, ZA-072 (cache redesign, D13) and ZA-143 (non-page requests looked up as the home page; front-end
  circuits in the root's language). Details: [.audit/history.md](../.audit/history.md).
  `/audit changed` (two independent reviewers) found 14 more problems in the change: 12 fixed (cache index races,
  Redis resync and counter reset, failed publishes, PostgreSQL test connections, the upgrade keeping the wrong
  version, the remaining culture-dependent `ToLower` calls, path base, filtered-include keys, clears after commit),
  two logged as ZA-146 and ZA-147 (Low). ZA-147 was then checked in the browser with the sample site and is not a
  bug (see [.audit/history.md](../.audit/history.md)).
- Test infrastructure (D15): Testcontainers PostgreSQL + Redis, shared by the run; the content, data-grid, media,
  user-delete and provider-query test classes also run on PostgreSQL; Redis tests use two sites as two servers.
  CI builds and tests on every push; on CI the container tests fail instead of skipping. Build 0 warnings; 428
  tests (425 pass, 3 skipped as before).
- ZA-050 reproduced first: an empty PostgreSQL database failed `Initial` with `42601: syntax error at or near "["`.
  Per D14 the PostgreSQL `Initial` migration was corrected (index filter only), and migration
  `ContentVersionIndexes` (all three providers) adds the unique "current published version" index after keeping only
  the newest flagged version per page.
- App run on PostgreSQL + Redis (containers): migrations applied, registration, admin, a settings save published an
  invalidation through Redis; no errors in the log.
- SQL Server (owner's local server, after the phase commit): the same test classes run on SQL Server through
  `ZAUBER_TEST_SQLSERVER` — 78 cases, all pass (migrations on an empty database, the upgrade with duplicate flags,
  the unique index, raw SQL, search). App run on a new SQL Server database: migrations, the unique index,
  registration, admin, a settings save; no errors in the log.
- Schema: one migration, `ContentVersionIndexes`. Public API:
  - Added: `ServerCache` (its `Remove*` methods apply a clear without publishing, for a custom bus),
    `ICacheInvalidationBus` (replaceable backplane), `CultureMiddleware.IsContentEndpoint`,
    `ContentVersionDbMapping.UniqueCurrentPublishedIndex` / `UniqueLatestDraftIndex`.
  - Breaking (D18): `DefaultCacheService`'s constructor is now `(ServerCache, ICacheInvalidationBus)`. Only code that
    creates or subclasses it is affected; resolving `ICacheService` is unchanged.
- Behaviour changes for the release notes:
  - PostgreSQL installs work. Upgrading removes duplicate "current published" flags on old versions (the newest
    stays) and adds a unique index for it.
  - With `RedisConnectionString`, cached data stays in each server's memory and Redis only carries the clears; nothing
    cached (users, password hashes, pages) is written to Redis any more. Sites sharing one Redis server should use
    different application names.
  - Content search and the admin user search ignore case whatever the server's culture; slugs and file extensions
    are lowered the same way in every culture (a Turkish page named "Indigo" gets `indigo`, not `ındigo`).
  - Requests that are not pages (`/_blazor`, a site's own endpoints, 404s) are no longer looked up as the home page.
    Interactive components on a front-end page run in that page's language (they ran in the home page's).
  - Version flags are switched inside the save's transaction (a save that fails leaves the old flags).
  - Content saves, recycle, purge and content-type delete clear the content cache again after they commit.
- Not verified: SQL Server on CI (local only); the Redis behaviour when Redis drops mid-run and comes back
  (reconnect path, read but not exercised); creating content through the admin UI on PostgreSQL (service tests only);
  a real multi-server deployment (two sites in one test process stand in for it).

### Phase 7 — Installer (D2, D19–D24) — DONE 2026-11-26
- Fixed: ZA-004 (first registered user became admin), ZA-023 (admin-list promotion without proof of the address),
  ZA-024 (registration flooding), and ZA-148, found while testing this phase (the home page `/` did not run in its
  content language since the ZA-143 fix). Details: [.audit/history.md](../.audit/history.md); how it works:
  [Installer.md](Installer.md).
- What was built:
  - A site with empty `Zauber:DatabaseProvider` / `ConnectionString` starts without a database. `InstallerMiddleware`
    (in front of authentication) serves `/install` and sends everything else there until the site is installed;
    afterwards it does nothing and `/install` is an ordinary address.
  - Database step: SQLite / SQL Server / PostgreSQL by fields or connection string, connection test, migrations,
    then `appsettings.json` is written. When the file cannot be written or something overrides it, the page shows
    the values to set by hand (the open point from planning).
  - One form for administrator, site name, language, registration switch and starter content, saved in one go.
    The administrator is signed in and lands in `/admin`. Later (D500, 2026-11-29): when the database already has
    pages, that form is the administrator and review only. See [Installer.md](Installer.md).
  - "Installed" is a `GlobalData` row (`ZauberInstalled`), never unset; a database with any user gets it at
    start-up (upgrade). Recovery key `Zauber:Identity:RecoverAdminUser`.
  - Starter content: discovery interface `IStarterKit`; the kit and its views ship in the **template** project
    (two page types, two pages), not in the packages, so a site owns and edits them. A site made without the
    template is offered "An empty site" only.
  - Registration: `GlobalSettings.AllowRegistration`, honeypot + minimum fill time (`IFormProtectionService`,
    `<FormProtectionFields />`), rate limit policy `"register"`, discovery interface `ICaptchaProvider`.
- **Different from D19 as written: no restart.** The DbContexts already read the connection string from
  configuration on every use, so only the provider had to become a per-scope choice. The installer writes
  `appsettings.json`, reloads configuration and carries on. A restart would have ended the process under plain
  Kestrel (`dotnet run`, containers without a restart policy). A site that starts with a database registers only
  its own provider and behaves as before.
- **Different from D22 as written: a confirmation link does not promote.** D22 says an Admin Email Address is
  promoted "only after the email is confirmed". Built that way first, the audit showed it is not safe: a stranger
  registers with an administrator's address and a password of their own, the administrator (or a mail scanner)
  opens the confirmation link, and the stranger's account is an administrator. So a listed address is promoted
  only when the account's holder proves the address: a social login with a verified address, or setting the
  password from an emailed link (the registration sends that link; "Forgot your password" does too).
- **D24 (owner, during this phase):** no switch to turn the installer off; a site that loses its database
  settings shows the installer. Logged as an error at start-up and documented.
- Also added because the installer asks for them: `GlobalSettings.SiteName` and `GlobalSettings.DefaultLanguage`.
  The second is the language of pages that have none on themselves, an ancestor or their domain; before, those
  used the admin language.
- Schema: none. Public API:
  - Added: `ZauberCMS.Core.Installer` (`IInstallService`, `InstallService`, `IStarterKit`, `InstallState`,
    `InstallerMiddleware`, `InstallParameters`, `DatabaseSetupParameters`, `InstallResult`,
    `DatabaseSetupResult`, `DatabaseTestResult`, `InstallFlag`, `StarterKitContext`; the installer's Razor
    components with `InstallerPageModel`, `InstallerStep` and `InstallerOption` are public but not for use by
    sites), `ZauberCMS.Core.Data.DatabaseProviders`, `ZauberCMS.Core.Languages.CultureLookup`,
    `ZauberCMS.Core.Security` (`ICaptchaProvider`, `IFormProtectionService`, `FormProtectionService`,
    `FormProtectionResult`), `RoleExtensions.PromoteListedAdminAsync` / `IsAdminEmailAddress`,
    `ProviderService.CaptchaProvider`, `ZauberSetup.RegisterRateLimitPolicy`, `FormProtectionFields` component,
    `GlobalSettings.SiteName` / `DefaultLanguage` / `AllowRegistration`, `ZauberSettings.FormProtection`
    (`MinimumFillSeconds`), `ZauberSettings.Identity.RecoverAdminUser`, `ZauberSettings.Plugins.CaptchaProvider`.
  - Breaking (D18): none in signatures. `IZauberDbContext`, `IUserStore<User>` and `IRoleStore<Role>` are now
    registered by factory; code that replaced those registrations after `AddZauberCms` still wins.
- Behaviour changes for the release notes:
  - A new site (template or packaged `appsettings.json`) starts with the installer; the database keys ship empty.
    Existing sites are marked installed on first start (a `ZauberInstalled` row is written) and never see it.
  - Empty `Zauber:DatabaseProvider` or `ConnectionString` is no longer a start-up failure: the site starts and
    shows the installer to every visitor (D24). **After installing on a server, put the two settings into the
    project's `appsettings.json` or the environment before publishing again.**
  - Until a site is installed every request, a site's own endpoints and static files included, is answered by
    the installer.
  - **The first account to register is no longer an administrator.** There is no unattended install. An automated
    set-up creates a user itself (an `ISeedData`; the site then counts as installed) and names it in
    `Zauber:Identity:RecoverAdminUser`.
  - **Plugins:** a hosted service that uses the database when it starts must check
    `InstallState.IsDatabaseConfigured` first, or it stops the host of a site that has no database yet. On such a
    site the built-in daily clean-up and sitemap jobs do their first run a day and six hours after the install.
  - An address in Admin Email Addresses becomes an administrator only through a social login with a verified
    address or by setting the password from an emailed link; a registration with such an address is sent that
    link. The comparison ignores case.
  - With registration turned off, a first sign-in through an external provider creates no account.
  - The registration page refuses a form sent back in under 3 seconds, or with the hidden field filled, and
    allows 5 attempts per address in 10 minutes (it shared the login allowance of 10 in 5 minutes).
  - The home page runs in its content language again (ZA-148).
  - A page with no language anywhere uses `GlobalSettings.DefaultLanguage` when it is set.
- `/audit changed` (three independent reviewers: security, correctness, API and docs) found 3 problems worth
  High and about 30 smaller ones in the first version of this change. Fixed before the commit: the admin-list
  promotion (above); an install that could be left half-done by a closed tab, with registration open against
  the installer's choice (settings now go in before the account, no cancellation after it, a failed account is
  removed); a provider that stuck after one wrong value; "has users → installed" firing in the middle of an
  install; seeders able to run twice at once; `appsettings.json` losing its permissions when rewritten, and
  breaking when it used flat `Zauber:Key` names; a starter kit that cannot be created taking the installer down;
  the installer's GET having no error page; `RecoverAdminUser` matching a user name that looks like an email
  address, and leaving an unconfirmed account unable to sign in; `IMembershipService.ExternalLoginAsync`
  ignoring the registration switch; the settings key for the fill time renamed before it ships
  (`Zauber:FormProtection:MinimumFillSeconds`); `DatabaseProviders` moved to `ZauberCMS.Core.Data`; accessibility
  and wording of the installer pages; the template linking pages by hand. Decided by the owner: D24. Logged as
  new Low findings: ZA-149…ZA-152. The line numbers of 21 open findings in files this phase changed were brought
  up to date.
- Tests: 628 (528 pass; 100 skipped: 97 SQL Server variants, which need `ZAUBER_TEST_SQLSERVER`, and the 3 for open
  findings). New: `tests/ZauberCMS.Core.Tests/Installer/`, `Membership/StartingRoleTests.cs`,
  `Security/FormProtectionTests.cs`; additions to `ExternalSignUpTests`, `ContentCultureTests` and
  `ServiceContainerTests`. Build 0 warnings.
- Checked in a browser (scratch sites, nothing in the repository's `app.db`): a site with no database → database
  step → SQLite, and separately PostgreSQL in a container (database created by the installer), both without a
  restart; a site whose connection string is set and whose database is empty (tables created at start-up, the
  installer starts at the set-up form); refused weak password; install; signed in at `/admin`; starter site from
  a copy of the template built against this source (`/` and `/about` in the chosen language); registration off →
  404 and no link; registration on → too fast, honeypot, success as Member, 429 after 5 posts; the "set it by
  hand" screen; narrow screen; an existing database (copy of the dev site's) → marked installed, `/install` is
  404. After the audit fixes: the database step's error state, and the whole install with the starter kit on
  SQLite again.
- Not verified: the installer with scripts turned off (built to work as one long form; not opened that way);
  SQL Server through the installer (the SQL Server test variants were skipped here: no `ZAUBER_TEST_SQLSERVER`);
  the "choose a password" email in a real mailbox (a test records that it is sent and where its link points);
  the registration page and the "set it by hand" screen in a browser after the audit fixes (their tests pass);
  a real CAPTCHA provider; `RecoverAdminUser` on a running site (tests only); a host where `appsettings.json` is
  read-only (the override case was used to reach the same screen); the published template package (it cannot
  build until the packages with these APIs exist — see [Releasing.md](Releasing.md) for the check that was done).

### Phase 8 — Media recycle bin (D3) — DONE 2026-11-26
- Fixed: ZA-006 (no media recycle bin), ZA-013 (media events before the save, or twice), and two found on the way:
  ZA-154 (restricted media could be fetched with a doubled slash in the address — older than this phase, found by
  its audit) and ZA-153 (the installer's SQL Server connection test, found by running the SQL Server tests for the
  first time). Details: [.audit/history.md](../.audit/history.md); how it works: [Services.md](Services.md) "Deletes".
- What was built:
  - Media section → **Recycle Bin** under the media tree. Delete moves an item, a folder with everything in it, to
    the bin. On a binned item: Restore, Delete permanently; on the bin: Empty recycle bin. The bin's menus are
    `ITreeContextMenu`s for `MediaRecycleBinTree`, so a plugin can add its own.
  - Restore brings back what went to the bin with the item (one timestamp, as for content) and is refused while
    the parent folder is still in the bin.
  - A permanent delete removes the rows and the files (and the default disk provider's empty `media/{id}/`
    folder). The confirmation names the pages, blocks and members whose property values still point at the media.
    A file that can't be removed stops the delete, so no file is left on disk without its row (it would be public).
  - Recycled media is served to administrators only; everyone else gets 404. Restricted and binned files are sent
    with `Cache-Control: private, no-store`.
  - Saving media that is in the bin, or into a binned folder, is refused (a dialog opened before the delete).
- As in D3, a permanent delete straight from the media tree is allowed by the service (`MoveToRecycleBin =
  false`) but has no menu item: the admin always goes through the bin. Not built, so nothing to decide unless
  wanted.
- Schema: none. Public API:
  - Added: `IMediaService.RestoreMediaAsync`, `EmptyMediaRecycleBinAsync`, `GetMediaUsageAsync`;
    `RestoreMediaParameters`, `EmptyMediaRecycleBinParameters`, `GetMediaUsageParameters`; `MediaUsage`,
    `MediaUsageSource`; `RestrictedMediaEntry.InRecycleBin`; `AuditAction.Restore` (added at the end);
    `Constants.Guids.MediaRecycleBinRootId`, `Constants.Sections.Trees.MediaRecycleBinTree`; components
    `MediaRecycleBinTree`, `RestoreMediaContextMenu`, `DeleteMediaPermanentlyContextMenu`,
    `EmptyMediaRecycleBinContextMenu`.
  - Breaking (D18): `IMediaService` has three new members (a class implementing or decorating it must add them);
    `MediaService` takes an `ILogger<MediaService>`; `DeleteMediaContextMenu` no longer takes `IMembershipService`
    and `AppState`; `RestrictedMediaEntry` has a third positional parameter (source compatible, binary break).
- Behaviour changes for the release notes:
  - Deleting media moves it, and everything in a folder, to the recycle bin; before, a folder with media in it
    could not be deleted, and deleted media could not be brought back or removed.
  - `DeleteMediaParameters.DeleteFile` now defaults to `true`: a permanent delete removes the file unless the
    caller says otherwise. A permanent delete takes the binned items below with it and is refused while anything
    below is live.
  - `SaveMediaAsync` no longer moves media in or out of the bin (it warns when asked to), refuses to change binned
    media, and refuses to save into a binned folder. A folder's included `Children` no longer contain binned items.
  - Media in the recycle bin is no longer served to visitors (404), whether or not it was restricted; pages that
    still use it show a missing image. A CDN keeps copies it took while the file was public until it is purged; a
    storage provider that serves files from its own address must keep binned files private itself.
  - Media events (`AppState`) are raised once, by the service, after the save succeeded.
- `/audit changed` (two independent reviewers: correctness and data; security, admin UI and API) found ZA-154 and
  about ten smaller problems in the first version. Fixed before the commit: the doubled-slash bypass; caching
  headers; a file left without its row after a failed delete; saving a binned item moving it off its group's
  timestamp (Restore then left its contents behind); uploads into a binned folder; binned children in a folder's
  `Children` (the Sort dialog saved them); the usage check's cost (fewer terms, parameterised, the whole bin checked
  on the server); a shared file matched only by exact URL; the release-notes list. Logged as new Low findings:
  ZA-155 (resized copies stay in `_mediacache`), ZA-156 (bin lists 500 items, a binned folder can't be opened),
  ZA-157 (save hooks don't see the items below or an emptied bin).
- Tests: see the run log in [.audit/history.md](../.audit/history.md) for the count. New: `tests/ZauberCMS.Core.Tests/Media/MediaRecycleBinTests.cs`;
  additions to `RestrictedMediaTests`. **The SQL Server variants of every test now ran for the first time**, on
  LocalDB (`ZAUBER_TEST_SQLSERVER=Server=(localdb)\MSSQLLocalDB;Integrated Security=true;TrustServerCertificate=true`),
  which found ZA-153. Build 0 warnings.
- Checked in a browser (scratch copy of the sample site with its own `wwwroot`, nothing in the repository's
  `app.db` or media): folder to the bin (tree and menus), recycled file 404 for anonymous requests in any case and
  through the resizer and 200 for the administrator, restore, permanent delete with "Still used by 1 page or block:
  Home", empty bin with a folder of two files, files and folders gone from disk, audit rows. Not re-checked in the
  browser after the audit fixes (their tests pass): the dialog wording and the refused save of a binned item.

### Phase 9 — Block List redesign (D5) — DONE 2026-11-26
- Fixed: ZA-008, ZA-009, ZA-010, ZA-034 … ZA-043 (all the block-list failure modes F1–F13). How it works now:
  [BlockListEditor.md](BlockListEditor.md); the old design's failures and where each is fixed: its §6 table.
- What was built (no schema change, no new setting):
  - **Edit session**: `ContentEditScope`. The page editor holds the root scope; every block side panel gets a child
    scope that the list commits on Save and rolls back on Cancel or close. Nothing is stored until the page is saved.
  - **One save**: `IContentService.SaveContentAsync` (with the new `SaveContentParameters.Blocks`) saves the page and every block edited below it in one
    transaction, deletes blocks no longer reached (with everything below), one audit row, one version taken after the
    blocks are written. "Save only" of a published page gives the page and its edited blocks drafts; the live site
    doesn't change until publish, which also publishes the blocks' drafts. Clear changes and version restore handle
    block drafts too.
  - **Static previews**: `BlockPreview` renders the site's `IContentBlockPreview` to HTML on the server, inert, in a
    shadow root with the editor's stylesheets (no Blazor nodes in the shadow root, no global `<link>`). Previews
    show unsaved nested blocks at any depth through `GetBlocks(…, includePendingChanges: true)`.
  - **`INestedContentReferenceProvider`** (discovered, by editor alias; the Block List's built in): how Core finds the
    blocks a value owns. Used by the tree save, permanent delete, version snapshots and restore, copy and the
    allowed-types check, so blocks in compositions and drafts are included and pages a picker points at are never
    treated as blocks. A custom nested editor (grid, layout) gets save/delete/version/copy by implementing it.
- Owner's concern during the phase (nested lists within lists, and showing changes before save, "always a problem"):
  the history was searched for every old problem and workaround (20 found; the redesign covers them, six risks
  found and fixed or documented, see the audit section below), and the editor was checked in a browser four levels
  deep (FAQ → item → FAQ → item), with a site stylesheet on level 3.
- Schema: none. Public API:
  - Added: `SaveContentParameters.Blocks`, `INestedContentReferenceProvider`,
    `BlockListNestedContentReferenceProvider`, `ContentMappingExtensions.MapBlockDraftTo`, the many-entity
    `SaveChangesAndLog` overload, `ContentEditScope`, `BlockPreview`, `ContentEditor.EditScope`,
    `BlockListItem.PreviewContent`. `CopyContentAsync` now returns the copy as `Entity`.
  - Obsolete (never called now): `ISupportsBlockListChanges`, `BlockListChanges`, `ContentEditor.OnBlockListChanges`,
    `DynamicContentProperty.ChangesPending`, `RenderBlock.Stylesheets`.
  - Breaking (D18): `BlockListState` lost its change tracking (`AddedItems`,
    `UpdatedItems`, `DeletedItems`, `GetChanges`, `MergeNestedChanges`); `BlockListEditorProperty` no longer
    implements `ISupportsBlockListChanges`; `RenderBlock` lost its injected `JsRuntime`/`Logger` properties;
    `shadow-dom.js` (and its global `initializeShadowDOMWithMultipleStylesheets`) is replaced by `block-preview.js`.
- Behaviour changes for the release notes:
  - Block edits are saved with the page, all or nothing, and a cancelled block panel keeps nothing. "Save only" no
    longer changes live blocks.
  - Admin block previews are static HTML: no interactivity, JS, `OnAfterRender` or admin cascading values in a
    preview, and clicks in it do nothing. A preview that should show unsaved nested blocks calls
    `GetBlocks(alias, ContentService, includePendingChanges: true)`; that call now also shows the blocks' stored
    drafts and unpublished blocks, as the editor does.
  - The Block List editor's `Stylesheets` setting styles only the previews (no `<link>` in the admin page).
  - Version history: a page's version now holds its blocks as that save wrote them, and one save makes one version
    (blocks get none of their own). Restoring a version also drops its blocks' drafts and deletes blocks the restored
    values don't use. Snapshots, delete and copy only follow block editors (through the provider): a JSON array of
    ids in another property is no longer treated as blocks.
  - A copied block belongs to the copy (`RelatedContentId`); before, copies kept the original page's id.
  - A permanent content delete notifies with the deleted item instead of `null`, and an open editor reloads only for
    a change to its own item (with a warning when that drops unsaved block edits).
  - A "Save only" (or publish) from a copy opened before someone else's "Save only" is refused instead of overwriting
    that draft.
  - `SaveContentAsync` of an item's values now saves it with its blocks: publishing a page from code also publishes
    its blocks' pending drafts and deletes blocks the page no longer uses; a "Save only" of an item that was never
    saved is refused; `IBeforeEntitySave<Content>` / `IAfterEntitySave<Content>` now get Added/Modified (before:
    Unchanged) and a veto stops the save.
- Owner decision (2026-11-26, after the review): one save method. Every `SaveContentAsync` of an item's values goes
  through the page-with-blocks save (the briefly added `SaveContentTreeAsync` was folded in before release), so code
  that publishes a page also publishes its blocks' drafts and removes unused blocks (fixes ZA-158), and content saves
  run the save hooks with the right state (most of ZA-012). Saves with `ExcludePropertyData` keep their own path.
- Not done: Clear changes and version restore don't run save hooks per block (ZA-159).
- Tests: `ContentTreeSaveTests` (Core, 22 per database: nested add, removal with subtree, two lists, cancelled and
  re-edited blocks, all-or-nothing, drafts with publish and clear at depth, stale draft refused, version restore
  incl. an old-style version, delete, copy, the 20-level limit), `ContentEditScopeTests`, `BlockListStateTests`.
- Checked in a browser (scratch copy of the sample site): nested add two and four levels deep, cancel at every
  level, re-edit before save, previews updating before save at every level, save twice without reload, front end,
  "Save only" (live unchanged, editor shows the draft), Clear changes, delete a block with children (no orphan
  rows), version restore, drag reorder, the stylesheet shadow root; after the review fixes, the inert previews, the
  labelled edit/delete buttons, and the warning in one tab when another tab saves the page under unsaved block edits.
  Not checked in a browser: the warning in an open panel when its page reloads underneath it (same mechanism).

### Phase 10 — Performance & async — DONE 2026-11-26
ZA-057, ZA-061…ZA-064, ZA-056, ZA-068, ZA-069, ZA-071, ZA-073 (queries/caching); ZA-054 + ZA-082 with the
`PaginatedList` async refactor (must land together); ZA-083, ZA-084, ZA-086, ZA-080; then the
`IServiceScopeFactory` → `IDbContextFactory` / single-context refactor (ZA-011).

Done so far (2026-11-26), in steps:
- **Step A — front-end caching and queries** (ZA-056, ZA-057, ZA-061 … ZA-064, ZA-071, ZA-083, ZA-084): the URL →
  page lookup is cached 5 minutes on host + path (not the query string), with language keys applied outside the
  cache; block lists, media pickers and the 404 check are cached; `ContentTypeAlias` filters in SQL; cache keys are
  built only when caching; views, block views and editor assets are discovered once, not instantiated per request;
  role queries load members only on request; dictionaries load in three queries; the audit cleanup is one `DELETE`
  and the daily job starts five minutes after start-up; uploads stream to disk and log their errors.
- **Step B — versions and bulk operations** (ZA-069, ZA-073; D25): version retention, a lighter version list,
  public access set in one transaction, copy one query per block level, the sitemap pages through every page.
- **Step C — async paging and admin trees** (ZA-054, ZA-068, ZA-082; D26): `ToPaginatedListAsync` and async EF calls
  throughout the services; content and media trees load a page of a node at a time with its child flags and a
  "Show N more" row (also the recycle bin and the media folder grid); content-type trees load once and expand from
  memory; `IDataListSource.GetItemsAsync`. Checked in a browser on a scratch copy of the sample site: 107 pages under
  one page and 106 items in a media folder paged with "Show more", expand arrows right (an empty folder has none),
  context menus and Public Access on a tree node, expanded nodes kept open after a refresh, the three structure trees,
  the recycle bin. Not clicked: the recycle bin's own "Show more" (no 100 binned items), the pickers in dialogs (same
  component), a list editor on a content-type data source.
- **Step D — circuits and contexts** (ZA-080, ZA-086, ZA-011): the version panel reloads only for its own page on
  the circuit's dispatcher; `UserManager` is resolved per operation in services; one DbContext per scope shared by the
  services and Identity. Not done: replacing scope-per-method with `IDbContextFactory` everywhere (no finding asks
  for more than one context per scope; it stays in Standards → Known deviations, for Phase 11 if wanted).
- Review (`/audit changed`, two reviewers): fixed — the bin trees wiped the content and media trees' child flags
  (each tree now keeps its own), the page cache never expired on a busy page and kept misses (5-minute key window,
  misses not cached, role, content type and language saves clear it), overlapping bin refreshes, "Show more" twice,
  the media folder grid folding back, the bin's "Show more" menu and selection, content-type child levels, release
  notes. Recorded: ZA-161 (the highlight after "Show more"). Not changed: the reviewer's "public access no longer
  notifies" (the menu still raises the event) and "editor assets left the front end" (they were admin-only before).
- Tests: `QueryAndCacheTests` (Core, all three databases). Not covered by a test: the upload streaming (needs an
  `IBrowserFile`), the sitemap generator (a hosted service), the per-request view discovery (build only).
- **Release notes (D18):**
  - `Zauber:ContentVersionsToKeep` (default 50): existing sites start removing older versions on upgrade, on the
    first daily run; set 0 to keep everything.
  - `GetRoleAsync`/`QueryRolesAsync` no longer load `Role.UserRoles`; pass `IncludeUsers = true`.
  - `GetContentVersionsAsync` returns untracked versions whose `CreatedBy` has only id, name and email.
  - Public access ("restrict access") no longer saves each page below through `SaveContentAsync`: no Content save
    hooks and no versions for it; the `ContentRole` hooks run instead. New: `IContentService.SetContentRolesAsync`,
    `IContentVersioningService.PruneVersionsAsync` (implementers of these interfaces add them).
  - The front-end page lookup is cached up to 5 minutes instead of 5 seconds (a fixed 5-minute window, not
    sliding; a lookup that finds no page is not cached). Content, domain, content type, role and language saves clear
    it at once; changes made straight in the database, or on another server without `RedisConnectionString`, show
    within those 5 minutes. New: an `ICacheService.GetSetCachedItemAsync` overload with a `shouldCache` filter (a
    default method: existing cache services keep working).
  - Step C: `ToPaginatedList`, the `PaginatedList(IQueryable…)` constructor and `BuildPath` are obsolete (use
    `ToPaginatedListAsync`, `BuildPathAsync`). New: `IContentService.GetContentTreeLevelAsync`,
    `IMediaService.GetMediaTreeLevelAsync` (implementers of these interfaces add them),
    `IDataListSource.GetItemsAsync` (a default method: existing sources keep working). Admin tree nodes no longer
    carry property values or children (a custom `ITreeContextMenu` that read them loads the item by id); content
    pickers' trees now list unpublished root pages too. `ContentTree`/`MediaTree` refresh themselves; a section
    that passed `Data` no longer needs to; `MediaTree` no longer has public `ContextMenuService` and
    `NotificationService` properties. The list editors load their data source after the first render:
    `ListPropertyBaseComponent` does its setup in `OnInitializedAsync`, so a subclass that read `SettingsModel` after
    `base.OnInitialized()` reads it in `OnInitializedAsync` after `await base.OnInitializedAsync()`. The built-in trees
    keep their own "has children" flags; `TreeState.HasChildrenCache` is no longer filled by them.
  - Step D: `ContentService` and `EmailService` constructors no longer take `UserManager<User>` (subclasses
    change their base call). Within one DI scope the services and Identity now share one DbContext: a `SaveChanges`
    on `IZauberDbContext` also saves changes Identity has tracked in that scope (Identity saves its own at once, so
    normally there are none).
  - `AnyContentAsync` ignores content in the recycle bin. `DiskStorageProvider` reports a generic error message and
    logs the detail; its constructor has an extra optional `ILogger` parameter (code that constructs or subclasses it
    recompiles). Sitemap `priority` is written in the invariant culture and `lastmod` in UTC.

### Phase 10a — Who is calling (D27) — DONE 2026-11-26
Planned as service authorisation (D10, ZA-140) with ZA-093. The owner weighed the permission hook against what it
buys and dropped it (D27): services trust their caller, and the page, component or endpoint checks access. What
was built is the part with real bugs behind it:
- **`ICurrentUserAccessor`** (`Membership/Interfaces/`, default `CurrentUserAccessor`, replaceable): the caller is
  a principal set by `RunAs`, else the Blazor authentication state, else the request's user, else nobody. The six
  services that read the user (Content, Media, Membership, Language, Seo, Tag) use it instead of
  `AuthenticationStateProvider`, which has a state only inside a Blazor render: a save from a controller, an API or
  a hosted service threw (ZA-093).
- **A write with nobody signed in is saved and records no user** (null `LastUpdatedById` / version `CreatedById`, no
  audit line). Content-type, media, sort/move and audit paths used `user!` and threw; the page save refused.
- **`RunAs`** holds per async flow (an `AsyncLocal`), not per scope, for the scope that set it and for scopes with
  no render of their own; a circuit reached through an AppState event keeps its own user. The installer runs the language and the starter
  kit as the new administrator with it, replacing its own work-around that set the scope's authentication state.
  The installer test now fails if that run-as is missing, which also closes ZA-152.
- Rule written down in `AGENTS.md`, [Services.md](Services.md) "Callers and access" and [AdminUI.md](AdminUI.md).
- Tests: `Membership/CurrentUserAccessorTests.cs` (9): the request's user outside a render, nobody instead of an
  exception, `RunAs` nesting, `RunAs` not leaking into another flow of the same scope, content / content-type /
  sort and media saves from a job with nobody signed in, a job that runs as a user, a `RunAs` that does not reach
  another signed-in scope, a request id that is not ours. Reviewed by a separate agent: its two Mediums (a foreign
  id threw, `RunAs` reached other circuits' event handlers) and Lows fixed.
- Findings: ZA-093 fixed, ZA-140 closed by D27, ZA-152 resolved.
- Release notes (Phase 10a):
  - **Breaking:** the constructors of `ContentService`, `MediaService`, `MembershipService`, `LanguageService`,
    `SeoService` and `TagService` take `ICurrentUserAccessor` instead of `AuthenticationStateProvider` (code that
    constructs or subclasses them recompiles).
  - Service writes work outside a Blazor circuit (controllers, minimal APIs, hosted services). With nobody signed
    in they record no user; wrap calls in `ICurrentUserAccessor.RunAs` to record one.
  - Services don't check who may write (unchanged, now documented): a site's own front-end code, endpoints and
    plugin pages check access before they call a write method. The page save no longer refuses with "Sign in to
    save content" when nobody is signed in (a refusal added earlier in the rework; 4.x threw there).
  - A starter kit runs inside `RunAs` for the new administrator. A kit that read the user from
    `AuthenticationStateProvider` itself worked because the installer set that state; it now throws there and
    should use `ICurrentUserAccessor` or `StarterKitContext.Administrator`.
  - A caller signed in by another authentication scheme whose id is not a ZauberCMS user id counts as nobody.

### Phase 10b — Save hooks and content data — DONE (2026-11-26)
ZA-012, ZA-018, ZA-077, ZA-099 (Medium); ZA-117, ZA-144, ZA-145, ZA-146, ZA-157, ZA-159 (Low), all fixed; ZA-162
(content type export always threw) found and fixed on the way. The owner delegated the two design questions ("an
enterprise CMS; decide as Umbraco does"): D28 and D29.
- **Save hooks follow the change tracker (D28).** `SaveChangesAndLog` (both overloads, one implementation) runs the
  hooks for every row the save writes, of every entity type, each with its own state; the named entity's hooks run
  first and even when it has no changes, as before. One veto and nothing is written. So sort, move, restore,
  recycle, permanent delete, content type saves (ZA-012), media binned, restored or deleted below an item and an
  emptied media bin (ZA-157), blocks deleted by Clear changes or rewritten by a version restore (ZA-159) all reach
  the hooks. The early audit saves that made hooks see `Unchanged` are gone: audit rows are staged and written by
  the change's own save, so a vetoed or failed change leaves none. Copy and content import (raw `SaveChangesAsync`)
  and version delete now go through `SaveChangesAndLog` too. The cache prefix of every type written is cleared.
- **Drafts (D29).** A "Save only" runs the `UnpublishedContent` hooks for the drafts it writes; `Content` hooks see
  only the rows it really changes (the page's link to its draft, a new block's row).
- **Tags (ZA-018, ZA-099).** `SaveTagItemAsync` writes the links and their audit rows in one save through the hooks.
  The tags editor no longer writes to the database (it did on every render, prerender included, before the page was
  saved): the page save writes an item's tag links from the values it publishes, through a new discovered
  `ITagReferenceProvider` (built-in `TagsPropertyTagReferenceProvider` for `ZauberCMS.Tags`). A draft leaves the
  links; a publish, version restore, copy or import writes them; a permanent delete (and a block removed by a save)
  removes them. A value naming a deleted tag is skipped. An item whose type has no tag property keeps links set by
  code.
- **Import (ZA-077).** Importing a content type over an existing alias keeps the ids of the tabs and properties it
  already has, matched by alias, so stored values stay theirs; the system tab keeps its fixed id; imported content
  records no user instead of `Guid.Empty`. Export (ZA-162) `Include`d the JSON tabs column and threw on every call.
- **Versions (ZA-146).** A version write locks the page's row (an update that changes nothing) and numbers the
  version inside its transaction, so two at once run one after the other; the old current-published / latest-draft
  flag is switched off as tracked rows (hooks see it) and saved before the new one. Version restore runs in one
  transaction from the flag switch to the save.
- ZA-117: `SaveUserAsync` / `CreateUpdateUserAsync` copy only the profile fields (new `UserMappingExtensions.MapProfileTo`:
  phone number, extended data; user name and email through `UserManager` as before). ZA-144: a restore that gives a
  page a new URL gives its pending draft that URL. ZA-145: a move loads the subtree once (tracked) for the loop check
  and the path rewrite; copy walks ids only.
- Tests: `SaveHookTests` (moves, recycle veto, content type veto, media bin and emptied bin with a veto, drafts,
  tag links; on all three databases), `ContentDataTests` (tag links, import, restore URL; all three),
  `ContentVersionRaceTests` (four versions at once; PostgreSQL and SQL Server), `UserSaveTests`. Test hooks are
  discovered for the whole test assembly and act only on the async flow of a test that starts a `SaveHookRecorder`.
- `/audit changed` (one reviewer): two Mediums fixed — a save passed the caller's copy (media) ran the hooks twice,
  once for the copy as Detached (the hooks now get the tracked row with that key, once); a block added in a "Save
  only" got no tag links when the page was published later (the publish now writes the links of every block it
  reaches). Lows fixed: removed values were still read for tags; `CreateVersionAsync` read the page before the lock
  (the lock now comes first, so the snapshot is serialised too); the `Tag` cache was not cleared by a link change
  (`TagItem` writes clear the `Tag` prefix); two tabs or properties with one alias got the same kept id on import;
  deleting a content type left its content's tag links. Noted: a version restore holds the page row's lock while it
  reads the block tree.
- Not browser-tested: the tags editor (it now only sets its value; the page save does the rest, covered by tests).
- **Release notes (D18):**
  - Save hooks run for more rows: every row a save writes, of every type, including the items below a moved,
    binned, restored or deleted item, drafts, blocks, tag links and audit rows. A hook that assumed it only sees the
    item named should check the row it is given. One `false` stops the whole change.
  - A concurrency conflict on a single-entity save comes back as the user-readable message, as the many-entity save
    already did.
  - Tag links are written by the page save from the published value, not by the tags editor as it renders. A "Save
    only" no longer changes them. Sites upgrading keep their links; the next publish of a page sets them from its
    value.
  - `SaveUserAsync` and `CreateUpdateUserAsync` no longer write the password hash, security and concurrency stamps,
    lockout, failed sign-ins, two-factor, email/phone confirmation or normalised names from the copy passed in;
    change those through `UserManager`.
  - Importing a content type over an existing alias keeps its property and tab ids (before, the values were lost).
  - The tags editor component no longer injects `NotificationService`.
- After-save hooks still run inside the change's transaction, before the commit (Umbraco raises its "-ed"
  notifications after the scope completes); see Phase 10f (ZA-163).

### Phase 10c — Property editors and stored values — DONE (2026-11-26)
ZA-015, ZA-078, ZA-100 (Medium); ZA-027, ZA-028, ZA-029, ZA-112, ZA-127 (Low). The design questions were decided
the Umbraco way (owner delegated): D30 (one picker shape, old values read, no data migration) and D31 (invariant
numbers and dates, unique aliases).
- **Pickers (ZA-078, ZA-029, D30).** `PickerValueExtensions` (`ToPickerIds`, `ToPickerValue`, `InPickerOrder`) is
  the one reader and writer. The content and media pickers write a JSON array for any count, load every picked item
  (the query default of 10 dropped the rest, and the next change saved the value without them), show unpublished
  pages, keep the stored order and save after a drag (a drag changed nothing). `GetContentItems`, `GetMediaItems`
  and `GetUsers` return the stored order and read both shapes; the one-item path now goes through the same cached
  query, so a picked page that is unpublished or in the recycle bin is no longer shown on the site.
  `GetValue<Guid>` reads `["id"]` and `GetValue<List<Guid>>` reads a bare id. The admin's single-id fields
  (internal redirect, content type image, SEO image, sitemap root) take either shape.
- **Aliases (ZA-028, D31).** `SaveContentTypeAsync` refuses two properties with one alias, ignoring case, on the
  type or between it and its compositions, from either side. `ContentValues()` (pages and users) and the version
  compare take the first value of a repeated alias instead of throwing.
- **Culture (ZA-027, D31).** The numeric editor writes `1.5`; the date editor writes `2026-11-26T14:30:00` and keeps
  the time (the long-date text dropped it, so the time-only picker could not work), and clearing it now clears the
  value. `ToValue<decimal|double|DateTime>` reads the invariant form first, then the current culture's; `Float`, so
  `1,5` is never read as 15. The rating editor no longer throws on a value that is not a number.
- **Uploads (ZA-100).** `StagedBrowserFile` copies each chosen file to the system temp folder
  (`ZauberCMS/uploads`) when it is chosen; Save uploads from the copies and deletes them, as do Remove, Clear and
  closing the editor. Save and Clear are disabled while files are being read; Remove takes the item clicked, not
  the first with its name.
- **Validation (ZA-015).** `AddFluentValidation` returns an `IDisposable` that unsubscribes and clears its messages;
  `FluentValidationValidator` disposes it and moves to a new `EditContext`. A validator that throws is logged and
  leaves the form invalid (`ValidatorFailedMessage`); the assembly scan is under a lock. A model with no validator
  now passes `ValidateAsync` instead of throwing "No pending ValidationResult found".
- **`SortableList` (ZA-112).** `OnUpdateJS`/`OnRemoveJS` return the callback's task; dispose always releases the
  `DotNetObjectReference`, and a module loaded after the list was disposed is disposed too.
- **Lifecycle (ZA-127).** Property editor rows in the content and user editors are keyed on the loaded copy, so a
  version restore, Clear Changes, a save elsewhere or moving to another user no longer leaves editors showing the
  old values (and saving them back). Also: the map editor builds its map once; the upload editor, the "Create"
  media buttons and the role's user list load when their id changes (a missing role lists nobody); the tags editor
  reads its value again when it changes; the SEO checker keeps the URL typed; the image crop and the language
  dialog keep the editor's choice when the side panel re-renders; `RenderBlock`, `PickerItem` and the pickers no
  longer write their own parameters; the settings list editor no longer crashes on two equal values (no value
  `@key`, remove by position, a repeated value isn't added); property rows in the content type and role editors
  are keyed. Left as it was: `EditContent` reloads the page on each parameter set (a save navigates to the same
  URL to refresh it).
- Review (`/audit changed`, one reviewer; nothing High). Fixed: picking or pasting files while the last pick was
  still being read could end the circuit (the input is disabled while busy, every per-file error is shown, and
  Remove waits for a save); `FluentValidationValidator` moved to a new subscription whenever `Validator` was a new
  instance (`Validator="@(new X())"`) and so cleared its own errors (now by type); `User.GetMedia`/`GetContent` kept
  query order; `GetValue<Guid?>`, `Guid[]` and `IEnumerable<Guid>` read only one shape; saving a composition was
  refused for a clash already stored inside a type that uses it (a clash counts only when the type being saved is
  part of it); a failed drag was an unhandled promise in the browser (logged on the server now); removing the
  sitemap's root page kept it; the SEO tags ignored a changed title, description or fallback image; the staging
  tests counted files in the shared temp folder. Noted only: a page whose values repeat an alias shows the first in
  load order.
- Tests: `Content/PropertyValueTests.cs` (picker order and old values, alias clashes, on all three providers; value
  formats, repeated aliases and FluentValidation without a database), Components `Editors/StagedBrowserFileTests.cs`.
  Full suite 897 (896 pass, 1 skipped for ZA-118) on SQLite, PostgreSQL, SQL Server LocalDB and Redis.
  Not tried in a browser: the picker drag, the two-batch upload and the date editor; the value formats and the
  service paths they use are covered by tests.

Release notes (Phase 10c):
- Pickers store one item as `["id"]`, not a bare id. Views using `GetContentItems`/`GetMediaItems`/`GetContent`/
  `GetMedia`/`GetUsers`, `GetValue<Guid>` or `GetValue<List<Guid>>` keep working; code that parsed the raw string
  with `Guid.Parse` must use `ToPickerIds()`. Existing values change shape the next time their page is saved.
- Front-end pickers return items in the order the editor chose, and only published pages not in the recycle bin
  (before, one picked page was returned even when unpublished or recycled).
- Numbers are stored as `1.5` and dates as `yyyy-MM-ddTHH:mm:ss`; values written before still read. A date read with
  `GetValue<DateTime>` now works (before it returned the default).
- A content type whose properties repeat an alias (ignoring case), on the type or through a composition, can no
  longer be saved; rename one of them.
- `AddFluentValidation` returns `IDisposable` (it returned nothing); `SortableList.OnUpdateJS`/`OnRemoveJS` return
  `Task`. New public helpers: `PickerValueExtensions`, `EnumerableExtensions.ToValuesByAlias`, `StagedBrowserFile`.
- Uploads are staged in the system temp folder; a host whose temp folder isn't writable can't upload from the admin.

### Phase 10d — Admin UI robustness — DONE (2026-11-27)
ZA-096, ZA-097, ZA-101 (Medium); ZA-025, ZA-085, ZA-108, ZA-156, ZA-161 (Low) fixed; ZA-026 was already fixed
by ZA-138 (Phase 4); ZA-160 not reproduced. The error-boundary question was decided the Umbraco way (owner
delegated): D32. The owner added the resizable tree panel during the phase.
- **Errors (ZA-097, D32).** New public `AdminErrorBoundary` (`ZauberCMS.Components.Shared`): "*Name* could not be
  shown", the exception's message only with Blazor's detailed errors on, and "Try again". Round each property editor
  (`DynamicContentProperty`, so the content, block and user editors), each dashboard tab, the sidebar navigation and
  the page body (`SectionLayout`, cleared on navigation). The vendored modal puts a plain `ErrorBoundary` round each
  panel's content, with "Try again" and "Close" (`Core/Modal/README.md` lists the change); one round
  `<RadzenComponents />` catches Radzen dialogs and side panels (an error closes them; a box over the page says so).
  Block previews already
  render apart and catch their own errors. Front-end views have no boundary (Phase 10e, ZA-098).
- **No prerender (ZA-101).** The admin's `Routes` and `HeadOutlet` use `InteractiveServerRenderMode(prerender: false)`;
  `RadzenTheme` still prerenders its stylesheet link.
- **Full page loads into the admin (ZA-096).** Reproduced the mechanism, not the original failure: blazor.web.js
  (10.0.15) retries an enhanced navigation as a full page load when a successful response lacks
  `blazor-enhanced-nav: allow`, so `AdminAccessMiddleware` removes that header from every `/admin` response. That
  covers any link, redirect or form from a static page (a site's own views included); `NewSite.razor`'s link also has
  `data-enhance-nav="false"`.
- **Scripts (ZA-108).** Sortable.js 1.15.7 (npm tarball, integrity checked against the registry) ships in
  `ZauberCMS.Components/wwwroot/lib/sortablejs` with its MIT licence; it was 1.15.4 from cdnjs without `integrity`.
  `blazor.web.js`, Radzen, `block-preview.js` and the editors' `Scripts`/`Styles` go through `@Assets[...]`
  (fingerprinted; a path that is not a static web asset is unchanged).
- **SEO checker (ZA-085).** The synchronous HTTP was already gone (`SeoHttp` has timeouts). A run is now cancelled
  when the editor leaves, runs again, presses the new Stop button, or after 3 minutes; a check that throws shows as a
  failed check (logged) instead of ending the circuit; results show as each check finishes. `ISeoCheck` gets a
  `Check(…, CancellationToken)` default method (existing checks keep working); `BrokenLinksCheck` and
  `ResponseStatusCheck` implement it.
- **Recycle bins (ZA-156).** `ContentTreeLevelParameters.InRecycleBin` / `MediaTreeLevelParameters.InRecycleBin`:
  the top of the bin (items whose parent is not binned) a page at a time, most recently binned first, with child
  flags; with `ParentId`, what is in the bin below that item. Both bins use them: 100 at a time with "Show more" (the
  media bin stopped at 500), and a binned page or folder opens. Restoring an item inside a binned parent is refused
  by the services, as before; a permanent delete takes it and what is below it.
- **"Show more" (ZA-161).** The row is a button inside the node template (`TreeExtensions` template overloads taking
  the tree and its load method) with `onclick:stopPropagation`: Radzen never selects it, so the selected node keeps
  its highlight. The selection path stays for the keyboard.
- **ZA-025.** `Constants.Sections.Trees.StructureElementTypeTree` is `"StructureElementTypeTree"` (it was
  `"StructureContentTypeTree"`, the content type tree's alias).
- **ZA-160.** Not reproduced: four full reloads of a media folder page with 105 items, after this phase's changes,
  logged nothing. Our only component on that page that calls JavaScript on dispose (`MultipleMediaUpload`) catches
  the disconnect; the rest are Radzen's. Reopen with a stack trace if it shows again.
- **Resizable tree panel (owner request, 2026-11-27).** A divider on the sidebar's edge (`role="separator"`,
  focusable) sets Radzen's `--rz-sidebar-width` on `<html>`: drag, or arrow keys (Shift for steps of 64px), Home,
  End; Enter or a double-click goes back to the theme's 300px. 200px to 60% of the window, at most 720px; kept per
  browser in `localStorage` and applied by a head script before the admin paints, so there is no jump. Hidden below
  768px and when the sidebar is collapsed. The trees now scroll inside the sidebar (`.zauber-sidebar-scroll`), so the
  divider stays in place. Script: `ZauberCMS.Components/wwwroot/js/admin-sidebar.js`. As in Umbraco, the width is
  kept per browser, not per user.
- Checked in a browser on a scratch copy of the sample site (a known password set on the copy, 106 binned media, a
  binned folder with a subfolder, a binned page with two pages below, a live folder of 105 files): a link from the
  home page into `/admin/media` loads as a full page with Radzen and Sortable present and every script fingerprinted;
  `/admin` HTML has no prerendered layout; the media bin's "Show 6 more" and binned folder, the content bin's binned
  page and the refused restore of a child; "Show 5 more" in the live folder keeps the selected file highlighted; a
  dashboard that throws shows the boundary with the message (Development), "Try again" brings it back and the
  circuit carries on; the divider's drag, clamp, reload, keyboard, reset and collapse. Not tried in a browser: a
  side panel that throws (same `ErrorBoundary`, tested only through `AdminErrorBoundary`), the SEO Stop button
  (`SeoHttp` refuses the local site, so a run cannot be started on it).
- Review (`/audit changed`, two reviewers; nothing High). Fixed: Radzen dialogs had no boundary (Medium); content
  "Delete All" stopped at 1000 rows and counted blocks (it now pages the top of the bin through the tree level);
  a site's `ISeoCheck` without the token overload could not be stopped (`WaitAsync`); a Stop after the run ended
  stuck; the "Show more" button was a Tab stop inside the tree (`tabindex=-1`, the arrow keys reach the row); a
  drag of the divider could outlive its pointer; a keyboard "Show more" in a bin cleared the selection; the docs
  left out that `Zauber:ShowDetailedErrors` is ignored in Production. Noted, not changed: any content or media save
  (any circuit) reloads the bins and drops pages loaded with "Show more", as the bins did before.
- Tests: `Shared/AdminErrorBoundaryTests` (Components: the error replaces the child and is logged, the message only
  with detailed errors), `Shared/QueryAndCacheTests` ZA156 (both bins, all three databases), `Security/AdminAccessTests`
  ZA096, `Seo/SeoCheckTests` (stopped broken-links and response-status checks stop, a running one still reports, old
  checks run through the new method), `Shared/ConstantsTests` (tree aliases distinct). The bin tests also show that
  binned blocks are never listed (the content bin listed them before).
  Full suite 912 (911 pass, 1 skipped for ZA-118) on SQLite, PostgreSQL, SQL Server LocalDB and Redis; Release build
  0 warnings; no vulnerable packages.
- **Release notes (D18):**
  - The admin is not prerendered: an admin page initialises once, in the circuit, with no `HttpContext`. A plugin
    admin page that read `HttpContext` during prerender gets null.
  - Every `/admin` response refuses enhanced navigation (no `blazor-enhanced-nav` header): links into the admin
    from static pages load a full page; the browser logs a warning when it falls back.
  - An exception in a property editor, dashboard, the navigation, a page or a side panel shows an error with "Try
    again" instead of ending the circuit. New public component `AdminErrorBoundary`.
  - Sortable.js is served from the Components package (1.15.7), not cdnjs. Admin scripts and editor assets are
    fingerprinted through `@Assets`.
  - `ISeoCheck` has a new `Check(url, document, content, CancellationToken)` default method; implement it in a check
    that makes requests so it can be stopped. The SEO checker stops a run after 3 minutes.
  - New `InRecycleBin` on `ContentTreeLevelParameters` and `MediaTreeLevelParameters`. Both bins page by 100,
    newest binned first (the content bin listed oldest first), and binned folders open. The content bin no longer
    lists binned blocks; "Delete All" deletes everything in the bin (it stopped at 1000 rows). The content bin's "Show
    more" row is a `TreeLoadMore`, no longer a `TreeBranch` (a bin context menu that matched every `TreeBranch` no
    longer shows on it).
  - **Breaking:** `Constants.Sections.Trees.StructureElementTypeTree` is now `"StructureElementTypeTree"`. A context
    menu or tree that used only `StructureContentTypeTree` no longer shows on the element types tree; add
    `StructureElementTypeTree` to its `TreeAlias`.
  - New `TreeExtensions.CreateStandardTreeTemplate/CreateContentTreeTemplate/CreateMediaTreeTemplate(receiver,
    loadMore)` overloads (the parameterless ones are unchanged).
  - The admin sidebar can be resized (per browser). The sidebar's content scrolls inside `.zauber-sidebar-scroll`; CSS
    that styled `.rz-sidebar` as the scroll container may need the new element.

### Phase 10e — Front end, security and identity hardening — DONE (2026-11-27)
ZA-095, ZA-098 (Medium); ZA-030, ZA-031, ZA-032, ZA-033, ZA-104, ZA-105, ZA-106, ZA-107, ZA-110, ZA-111, ZA-114,
ZA-115, ZA-116, ZA-149, ZA-150 (Low) fixed. The owner answered the four "ask first" items with the recommended
option (2026-11-27): D33 (error page), D34 (redirect regex flag), D35 (deleting a user erases them), D36 (image
defaults). New: ZA-164 (the front end's 404 page has an empty body; there before this phase), ZA-165 (a redirect's
domain is ignored).
- **Paths (ZA-095).** `SitePaths.IsSystemPath` (Core, `ZauberCMS.Core.Middleware`) matches `/admin`, `/account`,
  `/api` and `/_blazor` on whole segments; the culture and redirect middleware use it, and `App.razor` uses
  `AdminAccess.IsAdminPath`. Before, `/administration` rendered as the admin (checked: 200 with the admin on the
  commit before, a 404 now) and `/accounting` or `/api-docs` skipped redirects and culture.
- **Error page (ZA-098, D33).** Outside Development, `AddZauberCms` puts `ErrorPageMiddleware` and ASP.NET's
  exception handler (`Zauber:ErrorPagePath`, default `/error`) right after the forwarded headers. A content page at
  `/error` is the site's error page; with none, or one that fails too, the built-in page (no database, no layout,
  the request id, `no-store`) is sent with 500. During that re-execution `EntryPage` throws when there is no page
  (rendering even a 404 would write the layout and count as the error page), the error page is requested as a GET
  (a failed form post is not posted to it), and the installer and redirect rules let it through. The two
  `Program.cs` files lose their dead `/Home/Error` handler. Found on the way: `CultureMiddleware` and
  `RedirectMiddleware` called `next` inside their own `try`, so a page that threw was caught, logged as their error,
  and **run a second time** (its side effects twice; the second run then failed on a duplicate header and hid the
  real exception). Both now do only their own work inside the `try`.
- **Restricted pages (ZA-110).** `EntryPage` decides access before choosing the view and returns after the redirect,
  so nothing of the page renders even where `NavigateTo` does not end the render.
- **Culture (ZA-114).** `BlankLayout` uses `AdminCulture.Apply` (this render's culture only); the process-wide
  defaults were already gone. The sitemap keeps the root when its internal redirect is `Guid.Empty` or points at a
  missing page (the home page was left out).
- **Cancellation (ZA-111).** `DailyJob` is a `BackgroundService` with a `PeriodicTimer` and passes the token to its
  three services; the sitemap generator passes it through and writes a temporary file that replaces the sitemap
  when complete; the culture and redirect middleware pass `RequestAborted` and stop quietly when the visitor has gone.
- **Performance (ZA-115).** Generated regexes in `StringExtensions` (one was compiled on every call); grid paging
  (`GetDataGridAsync`) and content queries end with `ThenBy(Id)`, the root and slug lookups are ordered; a unique URL
  takes one query instead of one per `-1`, `-2`…; the redirect list lives in `ICacheService` under `SeoRedirect`, so
  a save clears it on every server (it was per process); `DefaultCacheService` shares one load between requests that
  miss the same key together (the loads under way are kept on the singleton `ServerCache`; a request after a clear
  never joins a load started before it).
- **Redirects (ZA-116, D34).** `SeoRedirect.IsRegex` (`bool?`, migrations `RedirectIsRegex` ×3): null for old rows,
  which keep the old guess (`RedirectRules.LooksLikeRegex`) until saved. The dialog has a "Regular expression?"
  switch (set from what a row is matched as today) and checks the From URL; the list shows Exact/Regex. A save is
  refused for a From URL that cannot match, a redirect to itself, or one that closes a circle with the saved ones
  (`RedirectRules.FindLoop`, up to 20 steps, trying rules in the middleware's order: exact before regex, newest
  first); the middleware never redirects an address to itself. Exact matches ignore letter case; of two with the
  same From URL the newest wins. Also fixed in the dialog: editing showed "Any" as the domain, and the panel title
  said "Add Redirect" when editing.
- **Image defaults (ZA-104, D36).** `AllowUpscale` false and `Cache:MaxCacheBytes` 2 GB (the package enforces the
  cap as it writes); the Web and template settings files have the new values.
- **External sign-in (ZA-105).** `IMembershipService.ExternalLoginAsync` no longer creates an account itself: a first
  sign-in goes through `ZauberSignInManager.CreateExternalUserAsync` and its checks; when that refuses, the call
  fails. A refused existing account (`IsNotAllowed`) gets its own message.
- **Unconfirmed accounts (ZA-106).** Identity refuses an unconfirmed account before it checks the password, so the
  login now checks the lockout and then the password: a locked account is refused as locked, a wrong password is
  "Invalid login credentials" and counts towards lockout, only the right one hears "Email isn't confirmed". The
  confirmation email goes again at most every 10 minutes per account (`MembershipService.ConfirmationResendInterval`,
  per server); a send that fails is logged and does not count.
- **Logs (ZA-107).** No email address in any log line: the lockout warning logs the user id, the error lines none.
- **Sign-out (ZA-030).** `GET /api/auth/logout` submits itself only when the browser says the navigation came from
  this site or was typed in (`Sec-Fetch-Site` same-origin/none; without it, a Referer on this host); anything else
  shows a "Sign out" button, and the page cannot be framed (`X-Frame-Options`, `frame-ancestors`). The POST and its
  antiforgery check are unchanged.
- **MD5 (ZA-031).** The generated user name for an external sign-in hashes with SHA-256 (new names differ from
  before; existing ones stay). `StringExtensions.ToMd5` and `ClaimsPrincipalExtensions.GetMd5` are `[Obsolete]`; the
  `Md5Hash` claim is still issued until the next major version.
- **Settings (ZA-032, ZA-149).** The shipped settings have empty email values (they had `mail_username`,
  `mail_password` and a SendGrid host); `SmtpEmailProvider` says which key is missing and signs in to the SMTP server
  only when a user name is set. `Zauber:Identity:LoginRateLimit` / `RegisterRateLimit` (`PermitLimit`,
  `WindowMinutes`; 0 turns a limit off) replace the numbers fixed in code, with the same defaults.
- **Form tokens (ZA-150).** A token carries a random id; `IFormProtectionService.TryUseToken` (a default interface
  method, so replacements keep compiling) marks it used once a form passes, and `Validate` then returns the new
  `FormProtectionResult.AlreadyUsed`. The registration page uses it and hands out a new token after a refused post.
  Used tokens are kept in each server's memory until they expire (12 hours), by what they decrypt to (the same token
  with spaces added is the same token).
- **Deleting a user (ZA-033, D35).** `DeleteUserAsync` erases the person in one `SaveChangesAndLog` (`UserAnonymiser`):
  user name `deleted-<id>`, no email, phone or password, profile values, logins, tokens, claims and roles removed, a
  new security stamp; the row stays, marked deleted, for the pages and versions it wrote (if someone registered that
  name first, a random part is added). The address and the name can register again. Refused: deleting your own
  account and the last administrator; the dialog says it cannot be undone. The audit row is written after the save.
  `RecoverAdminUser` refuses an erased user (it still restores one deleted before this). Users deleted before this
  keep their data; the owner chose not to erase them on upgrade (D35).
- Checked in a browser on a scratch copy of the sample site, in Production mode: a page that throws gets the
  built-in page (500) for a GET and for a form post, and once the copy has a content page at `/error`, that page
  with 500 for both, and the page's own exception in the log; `/administration` is an ordinary 404; the sign-out page
  with `Sec-Fetch-Site: cross-site` shows the button and with `same-origin` submits itself; the redirect dialog's new
  switch, an exact `/old-search?q=1` redirect (301 to `/blog`, also in capitals; `/old-searc?q=1` not redirected) and
  the refused loop with its message; registering, then a second visitor sending the used token ("This form was sent
  already", a new token, the next send works); deleting a user in the admin (the row erased, the audit row without
  personal data). The empty 404 body was compared on the commit before (same, so ZA-164 is older than this phase).
  Not tried in a browser: a first external sign-in, the 10-minute resend and the lockout of an unconfirmed account
  (tests only), the daily job.
- Review (`/audit changed`, two reviewers). Fixed: an unconfirmed account could be password-guessed without lockout
  (High: Identity reports "not allowed" before the lockout, and the new password check ignored it); the single-load
  cache only shared loads within one request (High: it lived on the scoped service); with no page at `/error` the 404
  rendered and counted as the error page (High); a used form token with spaces added counted as new; deleting
  yourself or the last administrator was allowed, and taking the name `deleted-<id>` first stopped an erasure; the
  loop check tried rules in another order than the middleware; the installer or a broad regex redirect could replace
  the error page; a failed form post was posted to the error page; a stopped sitemap run left a cut-off file; the
  confirmation resend counted a send that failed; the sign-out fallback accepted requests with no Referer, and its
  page could be framed; `/_blazor` was not a system path. Noted, not changed: each regex redirect may take up to
  100 ms on every request when its pattern backtracks (`NonBacktracking` would refuse some patterns); the resend
  throttle and used tokens are per server; users deleted before this keep their data (D35).
- Tests: `Seo/RedirectAndCultureTests` (ZA116 exact and regex matching, old rows, refused loops in the middleware's
  order and refused From URLs; ZA095 segment matching and redirects on `/administration`; ZA098 a throwing page runs
  once and its exception reaches the handler, and the error page is never redirected), `Bootstrap/ErrorPageTests`
  (the site's page, the built-in page when there is none or it fails, settings), `Bootstrap/HardeningDefaultsTests`
  (image and rate-limit defaults and binding, no made-up email values in the three settings files),
  `Security/FormProtectionTests` ZA150 (one use, padded tokens, old tokens), `Membership/DeleteUserTests` ZA033 (the
  erasure, your own account, the last administrator, a taken name; all three databases), `Membership/RecoverAdminTests`
  (an erased user is not recovered), `Membership/UnconfirmedSignInTests` (wrong and right password, the resend once,
  lockout), `Shared/CacheSingleLoadTests` (one load, also across two requests' services), Components
  `Shared/LogoutTests`. `Shared/CacheTests`' ZA055 race test now drives `ServerCache` directly (two loads of one key
  no longer overlap). Full suite 993 (992 pass, 1 skipped for ZA-118) on SQLite, PostgreSQL, SQL Server LocalDB and Redis; Release build
  0 warnings; no vulnerable packages.
- **Release notes (D18):**
  - Outside Development an unhandled exception now shows an error page: `Zauber:ErrorPagePath` (default `/error`; a
    content page there is used), else a built-in page. A site that calls `UseExceptionHandler` itself sets the key to
    "" to keep its own. A page that throws is no longer run a second time by the culture and redirect middleware.
  - `/administration`, `/accounting`, `/api-docs` and similar are pages of the site (they were treated as admin,
    account or API paths). `/_blazor` is a system path: redirect rules and content culture leave it alone.
  - Redirects: new `SeoRedirect.IsRegex` (schema: one nullable column, three migrations). A redirect saved from now on
    is exact unless marked as a regular expression (also one created in code); old ones keep matching as before until
    saved. Loops and From URLs that cannot match are refused on save. The compiled list is cleared on every server
    when a redirect changes. The middleware's constructor no longer takes `IMemoryCache` and `InvokeAsync` takes
    `ICacheService`.
  - Image resizing: `AllowUpscale` now defaults to false and `Cache:MaxCacheBytes` to 2 GB. Set them back in
    `Zauber:ImageResize` to keep the old behaviour.
  - Deleting a user erases them (user name, email, phone, password, profile values, logins, claims, roles); there is
    no restore, and `RecoverAdminUser` cannot bring them back. Deleting your own account or the last administrator
    is refused. Deleting is not a ban; lock the account to keep someone out.
  - `ExternalLoginAsync` no longer creates an account when the sign-in manager refused to.
  - Signing in to an unconfirmed account: a locked one is refused as locked, a wrong password says "Invalid login
    credentials" and counts towards lockout; the confirmation email is re-sent at most every 10 minutes.
  - `GET /api/auth/logout` from another site (or without `Sec-Fetch-Site` and a Referer on the site) shows a button
    instead of signing out; a single sign-on portal that links to it from another domain gets the button.
  - Rate limits: `Zauber:Identity:LoginRateLimit` and `RegisterRateLimit`, same defaults.
  - Form protection: tokens are single-use. New `IFormProtectionService.TryUseToken` (default: remembers nothing),
    `FormProtectionResult.AlreadyUsed` (code that accepted a form when the result was not `Expired` must check for
    `Passed`), and a fourth optional `FormProtectionService` constructor parameter (`IMemoryCache`). A site's own form
    that uses the service should call `TryUseToken` once the form is accepted.
  - The shipped `appsettings.json` files have empty email settings. `SmtpEmailProvider` no longer takes
    `IServiceProvider`, and skips the SMTP sign-in when `Zauber:Email:Smtp:Username` is empty.
  - `ToMd5` and `GetMd5` are obsolete; generated user names for new external sign-ins use SHA-256.
  - `DailyJob` is a `BackgroundService` (still registered by `AddZauberCms`).
  - Content queries and data grids add `ThenBy(Id)` to their order; of two pages with the same URL (only possible in
    old data) the first in tree order is served.

### Phase 10f — Hooks after the commit, resized copies of deleted images — DONE 2026-11-27
ZA-163, ZA-155 (Low). Both were in the Backlog, which the owner removed (2026-11-27). Two parts: 10f-1 (hooks and
deletes: ZA-163, ZA-155, ZA-193) and 10f-2 (front-end cache and domains: ZA-187, ZA-189, ZA-190), both done below.
- **ZA-163:** `IAfterEntitySave<T>` runs inside the change's transaction, before the commit, so a change rolled back
  after it (a media purge whose file can't be removed) was already reported as done. Umbraco raises its "-ed"
  notifications when the scope completes. Add the after-commit point the Umbraco way, keep `IAfterEntitySave<T>`'s
  current contract working (it can ask for a re-save inside the transaction), and record the design as a D-decision.
- **ZA-155:** a permanent media delete leaves the image's resized copies in `_mediacache`. Remove them, or prune the
  cache, whichever the ImageResize package allows; decide it the Umbraco way and record it.
- From the Phase 11 audit (front-end cache and domains):
  - **ZA-187 (Medium):** the URL→page cache key holds the raw scheme, host, port and path, so every Host header
    value, port or spelling of a path (`/about/`, `/about//`) caches the same page again (bounded only by the
    entries' lifetime). Key it on what decides the answer: the matched domain, the normalised slug and the flags.
  - **ZA-193:** deleting a domain deletes its redirects by cascade in the database: the `SeoRedirect` cache is not
    cleared and the save hooks never see those deletes. Delete them through the change (with the hooks), as the
    after-commit work here touches the same path.
  - **ZA-189:** `RedirectMiddleware` compiles only the newest 5000 redirects and ignores older ones silently.
  - **ZA-190:** domains are matched against the path with `PathBase` in a circuit and `EntryPage`, without it in the
    middlewares; a site under a path base gets different domains on the two sides.

#### Phase 10f-1 — Hooks after the commit, resized copies, domain deletes — DONE (2026-11-27)
ZA-163, ZA-155, ZA-193 (Low) fixed. Decisions D62 and D63 (delegated, Umbraco's way). ZA-187, ZA-189 and ZA-190 are
part 10f-2.
- **After-commit hook (ZA-163, D62).** New discovered `IAfterEntityCommit<T>` (`ZauberCMS.Core.Shared.Interfaces`,
  `AfterCommitAsync(entity, state, cancellationToken)`, `SortOrder`), listed in `ExtensionManager.DiscoveryInterfaces`
  and AGENTS.md. `SaveChangesAndLog` builds its calls after the save, for every row the change wrote, with the state
  saved; with no transaction open it runs them after the after-save hooks (and their second save, even if that one
  fails), otherwise it leaves them with `AfterCommitHooks`, an EF Core `DbTransactionInterceptor` the three DbContexts
  add in `OnConfiguring`: it runs them when that transaction commits (a synchronous `Commit()` too) and drops them on
  a rollback, a failed commit, or a transaction disposed without either. A hook that throws is logged; the others run
  and the result stays a success. `IAfterEntitySave<T>` is unchanged (inside the transaction, can ask for a second
  save); its documentation now says so and points at the new hook. A site's own `IZauberDbContext` without the
  interceptor gets the hooks at the save, with one warning.
- **Resized copies (ZA-155, D63).** `ResizedImageCache` (internal) wraps the registered `IImageCache` for the resizer
  only (`IImageResizerService` is registered again around it in `AddZauberCms`), so each image's copies sit in
  `{CacheRoot}/{shards}/{hash of its path}/`; ImageResize's own `IImageCache` stays registered, so its start-up prune
  and size limit work as before. `DiskStorageProvider.DeleteFile` removes the image's folder after the file (also when
  the file was already gone), and `SaveFile` over a file of the same name removes the old copies;
  `DiskStorageProvider` takes an optional `IOptions<ImageResizeOptions>` as its last constructor parameter.
- **Domain deletes (ZA-193).** `DeleteDomainAsync` loads the domain's redirects tracked and deletes them in the same
  change, with an audit row each, so the save hooks (before, after, after-commit) see them, one veto keeps the domain
  and every redirect, and the `SeoRedirect` cache (the compiled redirects) is cleared.
- Tests (30 new cases): `Shared/AfterCommitHookTests` (8, on all three databases: a save without a transaction; two
  saves in one transaction wait for the commit; a rollback and a disposed transaction report nothing and a later save
  only itself; a synchronous commit; a media purge whose file can't be removed (a test storage provider whose delete
  throws, as a locked file does on Windows) rolled back and unreported while the after-save hooks saw it; a purge that
  commits reports every row; a throwing hook; discovery), `Seo/RedirectDomainTests` ZA193 ×2 (the redirects deleted
  through the hooks and the cache cleared, another domain's and the global one kept; a veto on a redirect keeps
  everything), `Media/ResizedCopiesTests` (4, through ImageResize's real resizer: copies in the image's folder, the
  registered `IImageCache` still ImageResize's; a purge removes the image's copies and not another's, binning keeps
  them; a file written over one of the same name; nothing to remove). Each was seen failing with its fix reverted
  (the controls pass both ways). `SaveHookRecorder` records the after-commit hook. `IAfterEntityCommit`1` added to the
  public types snapshot. Full suite 1205 (all pass, none skipped) on SQLite, PostgreSQL, SQL Server LocalDB and
  Redis; Release build 0 warnings; the template smoke test passes (Windows PowerShell 5.1). Dev site
  (`ZauberCMS.Web`, Release, Production): `/` 200, a `/media` image with
  `?width=40` resized (1878 of 610998 bytes) and its copy written to `_mediacache/f3/fc/ae60…/` (the hash of its
  path), the original 200.
- **Not verified:** a permanent delete from the admin in a browser (the dev site has no administrator account; the
  service path is covered by the tests with the real resizer); a web farm; a site's own DbContext without the
  interceptor (the fallback is a code path with a warning, no test).
- **Release notes (D18):**
  - New: `IAfterEntityCommit<T>`, a save hook that runs once the change is committed and never for one rolled back
    (Docs/Services.md "Write path"). Move work outside the database (mirroring files, notifying another system,
    indexing, mail) from `IAfterEntitySave<T>` to it; `IAfterEntitySave<T>` behaves as before.
  - A permanent media delete removes the image's resized copies from the image cache, and a file written over one of
    the same name removes the old copies. The cache is laid out per image from this version: copies made before the
    upgrade are not removed by a delete and are not used any more; delete the cache folder (`_mediacache` by
    default) once after upgrading to reclaim the space.
  - Deleting a domain runs the save hooks for its redirects, writes an audit row for each, and a veto on one keeps
    the domain; the redirects stop applying at once (before, the compiled redirects stayed cached).
  - `DiskStorageProvider` has a new optional constructor parameter (`IOptions<ImageResizeOptions>`, last); a subclass
    compiles unchanged, and without it the copies are not removed.
  - Breaking: none.

#### Phase 10f-2 — The URL lookup cache, domains under a path base, every redirect — DONE (2026-11-27)
ZA-187 (Medium), ZA-189, ZA-190 (Low) fixed. Decisions D64 and D65 (delegated, Umbraco's way). This closes Phase 10f.
- **URL lookup cache (ZA-187, D64).** `GetContentFromRequestAsync` works out the domain first (the cached domain
  list, no database on a hit) and keys the lookup on the time window, that domain's id (none for a host on no
  domain), the normalised slug and the flags (`ContentService.EntryCacheKey`); before, the key hashed the whole
  parameters, the scheme, host, port and path of the address among them. Every Host header value, port and spelling
  of one page now shares one entry per domain, and every host on no domain shares one, so a visitor cannot grow the
  cache by making addresses up; misses are still not kept. The matched domain is passed to the lookup and the
  content finders instead of being matched again.
- **Domains under a path base (ZA-190, D64).** The middlewares matched a domain's path against `HttpRequest.Path`
  (without `PathBase`), the circuit's culture handler and `EntryPage`'s fallback against `NavigationManager.Uri`
  (with it), so under `/site` a domain `example.com/fr` was matched by the page request and not by the circuit. New
  public extension `NavigationManager.GetContentRequestUrl(uri = null)` (`ZauberCMS.Core.Extensions`): scheme, host
  and port, the path below the base address, the query string. `ContentCultureCircuitHandler` and `EntryPage` use
  it; `GetContentFromRequestParameters.Url` and `ContentFinderContext.Url` are documented as the address without
  the path base.
- **Every redirect (ZA-189, D65).** `RedirectMiddleware` asks for every redirect (`Amount = int.MaxValue`); the
  query's default page of 5000 (newest first) had left older ones out without a word. `QueryRedirectsParameters`
  keeps its default for other callers.
- Tests (10 new cases): `QueryAndCacheTests` ZA187 ×2 (five hosts, ports and spellings of a page on no domain: one
  entry; a domain's ports and host spellings one entry, the hosts on no domain another), on SQLite, PostgreSQL and
  SQL Server; `ContentCultureTests` ZA190 (a domain with a path under the path base `/site`: the page request and the
  circuit both get the domain's language) and the helper ×5; `RedirectDomainTests` ZA189 (5002 redirects: the oldest
  exact one and the oldest regex both fire); `ProviderQueryTests` ZA189 (the uncapped query on each provider).
  `ServerCache.Keys` (internal) lets a test count entries. The ZA187, ZA189 (middleware) and ZA190 (circuit) tests
  were seen failing with their fix reverted; the helper and provider tests are controls. Full suite 1221 (all pass,
  none skipped) on SQLite, PostgreSQL, SQL Server LocalDB and Redis; Release build 0 warnings; no start-up or
  packaging change, so the template smoke test was not run. Dev site (`ZauberCMS.Web`, Release, Production): `/` 200
  with the Host headers `localhost:5099`, `made-up.test`, `evil.test:1234` and `LOCALHOST`; `/about`, `/about/`,
  `/About`, `/about//` and `/about?utm=1` 200 on made-up hosts; `/no-such-page-xyz` 404.
- **Not verified:** a site really run under a path base (`UsePathBase`) with a domain that has a path, in a browser
  (the circuit handler and the middleware are covered by the tests, `EntryPage`'s fallback only by reading: it
  calls the same helper and runs only when `CultureMiddleware` did not look the page up); memory with tens of
  thousands of redirects (not measured).
- **Release notes (D18):**
  - The URL → page cache holds one entry per page and domain, whatever host, port or spelling of the address a
    visitor uses. Nothing to do.
  - Under a path base, interactive components and `EntryPage` match a domain with a path as the page request does
    (before, a circuit never matched one and ran in the page's own language). `GetContentFromRequestParameters.Url`
    is the address without the path base: site code that passed `NavigationManager.Uri` should pass the new
    `NavigationManager.GetContentRequestUrl()`. Sites without a path base see no change.
  - Every saved redirect applies. A site with more than 5000 redirects will find its oldest ones working again
    after the upgrade; delete the ones that should not.
  - Breaking: none.

### Phase 10g — Back-office roles: section access per role (D38) — DONE (2026-11-28)
The feature the owner chose (2026-11-27); it replaces the Backlog row "Back-office roles other than Admin". ZA-188
fixed; ZA-199, ZA-200, ZA-201 found and fixed while building (all Low); the phase's `/audit changed` found ZA-202…ZA-213
(3 High, 4 Medium, 5 Low), all fixed, and recorded ZA-214 and ZA-215 (Low; done in Phase 10g-2). Decisions D66–D71 (delegated,
Umbraco's way). Start nodes and per-action permissions are not part of it (D38).
- **Sections per role (D66).** `Role.ExtendedData["AllowedSections"]` (`RoleExtensions.Get/SetAllowedSections`),
  ticked in a "Sections" box on the role's page, which lists every discovered `ISection`; a user opens the sections
  of all their roles; `Admin` every section. `IBackOfficeAccessService` / `BackOfficeAccessService` (Core,
  `Sections`, scoped, replaceable) decides, with the role → sections list cached under the `Role` prefix (role save
  and delete now clear it).
- **Gating (D67).** `[AuthorizeSection]` with `SectionPolicies` and `SectionAuthorizationPolicyProvider` (policies by
  name) plus an internal `SectionAccessHandler`; a section `_Imports.razor` in each of `Admin/ContentSection`,
  `MediaSection`, `SettingsSection`, `StructureSection`, `UsersSection` (the root one's `[Authorize(Roles = Admin)]`
  removed); the SEO pages carry Settings. `AdminAccessMiddleware` and `Routes.razor`: a page under `/admin` with no
  authorisation of its own follows the section its address is under, else Admin only; `/admin` is redirected to the
  user's first section (`Admin/AdminIndex.razor` for a circuit; the Content index lost its `/admin` route). A refused
  signed-in user goes to the new `/account/accessdenied` page (`RedirectNotAuthorized` in a circuit), nobody signed
  in to the login page. `SectionLinks` lists the user's sections, `SectionTrees` hides a nav item whose `[Authorize]`
  the user fails, and a group left empty. Signing in sends anyone with a section to `/admin`.
  `RestrictedMediaMiddleware` serves recycled and restricted files to whoever may open Media.
- **Users and roles (D68).** `UserEditor` refuses (with the reason) to change an administrator for a non-admin and
  checks every change again; the roles dialog disables roles the editor cannot give; `RoleEditor` refuses the Admin
  role and roles the editor is not in, disables sections they cannot give, keeps the Admin role's name and hides its
  Delete, and puts a non-administrator who makes a role into it (then renews their sign-in). `MembershipService`
  refuses renaming or deleting `Admin`.
- **The Editor role (D69).** `SeedEditorRole`, once per database, only if absent.
- **The starting role (D71).** No sections for `Zauber:NewUserStartingRole`: left out of the access check, refused on
  save, a note on its role page.
- **Administrators only (D70).** Global Settings page and nav item `[Authorize(Roles = Admin)]`; the Settings index
  sends only administrators there; the profile menu's "Edit" only with Users.
- **ZA-188.** `EntryPage` runs the page's role check before it chooses a view, so the MissingView (a site's own may
  render the whole page) is never shown to a visitor outside the page's roles.
- **ZA-199 (found here).** `App.razor`, `Routes.razor` and the two culture circuit handlers tested
  `NavigationManager.Uri` (which starts with the path base) for `/admin`, so under `UsePathBase` the admin was not
  recognised: rendered without interactivity, and in a circuit an undeclared admin page was not gated (the request
  still was). New `AdminAccess.IsAdminPath(NavigationManager)` / `GetBaseRelativePath`.
- **ZA-200 (found here).** The role editor deleted with `DeleteRoleParameters.RoleId`, which `DeleteRoleAsync` never
  read (it read `Id`), so no role could be deleted from the admin. `RoleId` is read when `Id` is empty and is
  `[Obsolete]`; the editor sets `Id`.
- **ZA-201 (found here).** The login page never passed its `returnUrl` to `LoginUserAsync`, so signing in from a
  refused or protected page always went to `/admin` or the home page. It passes it now when it is on this site
  (`NavigationManager.ToLocalReturnUrl`, public, in `ZauberCMS.Core.Extensions`); the access-denied page uses the
  same check.
- **`/audit changed` (2026-11-28):** a diff reviewer and two unit reviewers (Core; UI), given the code and the
  requirement, not the design. Fixed: **ZA-202** (High) deleting a role that pages or media are restricted to opened
  them to everyone (its links go with it), with no confirmation: `DeleteRoleAsync` refuses while any are, the role
  page asks first. **ZA-203** (High) a non-admin with Users could set the password of a user with more sections and
  sign in as them: `CanEditUserAsync` also needs every section of the user. **ZA-204** (High) the Editor Notes editor
  rendered its note as raw markup in every editor's page, so a Structure user could run script in an administrator's
  session: through `IHtmlSanitizerService` now. **ZA-205** (Medium) the D68 checks read the sign-in's roles, so a
  manager whose role was taken away could give it back within the session: they read the stored roles. **ZA-206**
  (Medium) the starting role could carry sections (D71). **ZA-207** (Medium) role save and delete left the
  restricted-media lookup (role names) cached for up to four hours: they clear the `Media` prefix. **ZA-208** (Medium)
  going from one role to another in the role editor kept the first one's tabs (Add Property filed under a tab the
  role does not have). **ZA-209** (Low) `[Authorize]` was honoured on nav items only: also on nav group actions,
  dashboards and tree context menus (`AdminExtensionAccess`), so a plugin's admin-only tool in Content or Media can
  stay admin-only. **ZA-210** (Low) a signed-in visitor outside a restricted page's roles was sent to the login page
  (now the access-denied page), and its "Sign in with another account" left them signed in (now it signs out first).
  **ZA-211** (Low) `ToLocalReturnUrl` dropped the path base and could return `//host`: it returns the path from the
  host's root and refuses one a browser reads as another host. **ZA-212** (Low) the change-password dialog used the
  circuit's `UserManager` (a second change failed) and showed the password: own scope, a password box. **ZA-213** (Low)
  the ChangeTab dialog had a route (`/ChangeTab/{id}`) outside `/admin`. With ZA-199: `App.razor`'s `<base href>` is
  the request's path base now, so a circuit's base address matches it. Recorded: **ZA-214** the API-key picker stores
  and shows the key's value to whoever edits the page; **ZA-215** the section checks in the header and the router
  read the database outside the D32 error boundaries (both done in Phase 10g-2). Not changed:
  a role rename reaches open sessions only when their sign-in is renewed (D66, documented); a site's own
  `IAuthorizationPolicyProvider` registered before `AddZauberCms` is replaced (documented: derive from
  `SectionAuthorizationPolicyProvider` and register it after). Proposal ZP-001 (own profile and password for every
  back-office user, as Umbraco's current-user panel) was built in Phase 10g-2 (D72).
- Tests: `Security/SectionAccessTests` (seeding ×3, sections ×4, address → section ×9, policies, attribute,
  undeclared pages ×5, the `/admin` redirect ×3, every shipped admin page declares its access, D68 ×4, the Admin role
  protected, ZA-200, ZA-202, ZA-203, ZA-205, ZA-206, ZA-207, sign-in redirect), on SQLite, PostgreSQL and SQL Server;
  `ZauberCMS.Components.Tests` `AdminExtensionAccessTests` (ZA-209); `Content/RestrictedPageViewTests`
  (ZA-188 and its control, rendering `EntryPage`); `Media/RestrictedMediaTests` D67 ×2 (×3 providers);
  `Security/AdminAccessTests` ZA-199 ×7 and ZA-201/ZA-211 ×14; `InstallServiceTests` allows the seed marker. ZA-188, ZA-200,
  ZA-202, ZA-207 and the D67 media test were seen failing with their fix reverted. PublicApiTests snapshot: 16 new public types
  (the attribute, policies, requirement, provider, service and result, the seeder, `AdminIndex`, `AccessDenied`,
  `RedirectNotAuthorized`, five section `_Imports`). Full suite 1366 (all pass, none skipped) on SQLite,
  PostgreSQL, SQL Server LocalDB and Redis; Release build 0 warnings; template smoke test passes (start-up touched).
- **Verified in the browser** (dev site, Release, Development, on a scratch SQLite database through the installer;
  `app.db` untouched): the installer, then `Editor` seeded and listed; the role page's Sections box (Editor: Content and
  Media ticked; Admin: the "every section" note, no Delete); a new role "Managers" (Content, Users) saved with its
  sections; an administrator's roles dialog with every role enabled. As `editor1` (Editor): only Content and Media in
  the navigation, no "Edit" in the profile menu, Media opens, `/admin/users` by address and `/admin/settings/languages`
  by in-circuit navigation both end on the access-denied page (403, with "Go to the parts of the admin you can
  open"). As a member with no section: `/admin` → access denied. As `manager1` (Managers): an administrator's user
  page says "Only an administrator can change an administrator" with no buttons; the roles dialog has Admin and
  Editor disabled; the Managers role page has Media, Settings, Structure disabled; the Admin role page refuses; a new
  role "Interns" (Content) made by manager1 is saved, manager1 is put in it and comes back to its page, able to edit
  it. With
  Settings added: Settings shows SEO, Languages and Advanced but no Global Settings item and no "Create Content Type"
  button, and SEO Redirects opens. `/admin` lands on Content with one page load (the redirect); signing in from
  `/admin/settings/languages` returns there (ZA-201). After the audit's fixes: the Member role page shows the
  starting-role note instead of the boxes (D71), and Delete on a role asks first (ZA-202).
- **Not verified in the browser:** a plugin section (none installed: covered by the address → section and middleware
  tests); the admin under a real path base (ZA-199: unit tests only); recycled media thumbnails for an Editor
  (middleware test only); Redis carrying the role-cache clear to a second server (the existing bus, not exercised by
  a 10g test).
- **For 10h and 10i:** new admin text to localise: the role page's "Sections" box (heading, the three explanations
  for Admin, the starting role and the others, the caption), the role delete confirmation, the change-password
  placeholder, the roles dialog caption, the user and role refusal alerts and the `BackOfficeAccessResult` reasons
  (built in `BackOfficeAccessService`), `AdminIndex`'s "No section to open", the Settings index's "Choose a setting
  from the navigation.", and the access-denied page (an account page, so the account layout's language). 10i: the
  checkbox lists are Radzen's (labels come from the data); the disabled items have no explanation of their own beyond
  the caption.
- **Release notes (D18):**
  - Back-office roles: a role's page in Users has a "Sections" box; tick sections to let the role's members into
    them. An `Editor` role (Content and Media, nobody in it) is created at the first start, unless the site has a
    role of that name, which is left alone. `Admin` cannot be renamed or deleted any more.
  - Pages under `/admin` that declare no authorisation are open to the users of the section whose address they are
    under; under no section they stay Admin-only. A plugin page elsewhere can declare `[AuthorizeSection("Alias")]`.
    A site with its own `IAuthorizationPolicyProvider` must derive it from `SectionAuthorizationPolicyProvider`.
  - `/admin` redirects to the user's first section (it showed the Content section); the Content index is only at
    `/admin/content`. A refused signed-in user sees `/account/accessdenied` (403) instead of the not-found page.
  - Recycled and role-restricted media files are served to anyone who may open Media, not only administrators.
  - Signing in now returns to the page that asked for it (`returnUrl`), when it is on the site.
  - `DeleteRoleParameters.RoleId` is obsolete (use `Id`); both work.
  - A role that pages or media are restricted to cannot be deleted any more (it opened them to everyone); take it
    off their access first. The starting role (`Zauber:NewUserStartingRole`) cannot be given sections.
  - A nav group action, dashboard or tree context menu whose type carries `[Authorize]` shows only to users who
    pass it (as a nav item does). Under a path base the `<base href>` is the path base.
  - Breaking: none in the API. `AdminAccessMiddleware` is internal; `IBackOfficeAccessService` is new and registered
    by `AddZauberCms`.

### Phase 10g-2 — Back-office roles follow-ups: your account, API keys by name, checks inside the error boundaries — DONE (2026-11-28)
ZP-001, ZA-214 and ZA-215, moved here from Phase 12 (owner, 2026-11-28). ZP-001 built (D72), ZA-214 fixed (D73), ZA-215
fixed. Found while building: **ZA-216** (Low, the `Zauber:ApiKeys` setting had been read by nothing since the keys
moved to Global Settings in 2024) fixed; **ZA-197** (the vendored modal kept its subscriptions after disposal) fixed
here instead of 10i, because ZA-215's router boundary removes the layout and the next navigation then ended the
circuit; **ZA-217** (Low, a site with no `wwwroot` folder fails at start with an `ArgumentNullException` from the
ImageResize options) recorded for Phase 12. The part's `/audit changed` found **ZA-218** (Medium, the sign-in renewal)
and fixed it with its own code's findings, and recorded **ZA-219** (Low, admin navigations ignore a path base, Phase
12). Decisions D72–D73 (delegated, Umbraco's way); D70 updated.
- **Your account (D72, ZP-001).** The profile menu's "Edit" (Users only) became "Your account" for everyone: a side
  panel (`Admin/Layout/CurrentUserPanel.razor`) with the name, the email address (a link to the new address, the
  current password asked) and the password (current, new twice). `IMembershipService.ChangeUserNameAsync`,
  `ChangePasswordAsync`, `RequestEmailChangeAsync` (new partial `MembershipService.Profile.cs`) with their parameter
  classes; wrong current passwords count towards the lockout, checked one at a time; the change-email link is sent to
  the new address with its own wording, one a minute per account, only the newest works (`ExtendedData`
  `ZauberPendingEmail`, checked by `ConfirmEmailAsync`); audit rows for each change and for the confirmed move. The
  confirmation page renews the sign-in of the same user in that browser. The user's own page in Users: the address
  box is read-only and "Change Password" opens the panel.
- **API keys by name (D73, ZA-214, ZA-216).** `IApiKeyService` / `ApiKeyService` (Core, `Settings`, scoped,
  replaceable): names from `Zauber:ApiKeys` (configuration, read again, wins) and Global Settings; values resolved on
  the server. The API Key Picker stores the name (an older value is shown as its key's name and replaced by the name
  at the next save); TinyMCE resolves its settings' key (`GetPickedApiKeyAsync`) and renders only once it has it;
  Google Maps reads `GoogleMaps` through the service and also waits for it. Global Settings lists names with empty
  value boxes (`ApiKeyEdits`: an empty box keeps the saved value) and the names configuration sets.
- **ZA-215.** `SectionLinks` catches and logs a failed check and shows "The sections could not be shown: try again"
  in the header; the profile menu no longer reads the database (its Users check moved into the panel, inside the
  side panel's boundary); `Routes.razor` puts an `AdminErrorBoundary` ("This page") round the admin's route and its
  `AuthorizeView`/`AuthorizeRouteView`, and the next navigation gets a fresh one (`AdminErrorBoundary.HasError`, a
  key that changes only after an error, so the layout is not made again on every navigation). Found by the audit and
  fixed with it: the circuit's ten-minute stamp check (`IdentityRevalidatingAuthenticationStateProvider`) signed the
  tab out when it could not read the user; it now logs a warning and checks again next time.
- **ZA-197 (found here).** `BlazoredModal` removes its three subscriptions when it is disposed, ignores a navigation
  that reaches it disposed, cancels the panels still open (their `Result` completes) and restores the page's scroll,
  and disposes a script module that finished loading after it was removed.
- **`/audit changed` (2026-11-28):** a diff reviewer and two unit reviewers (Core; UI), given the code and the
  requirement. Nothing Critical or High. Fixed: **ZA-218** (Medium) the sign-in renewal after a change that replaces
  the security stamp failed for a cookie older than the stamp check's five minutes (the check refused it before
  `/api/auth/refreshsignin` ran, so a password change from a tab open a while ended on the login page): the endpoint
  is `[AllowAnonymous]` and, when the cookie was refused, reads it and renews it only with a ticket for that same user
  (pre-existing since ZA-052 for the user page's self-changes); the confirmation page renewed with a copy of the user
  the stamp check had loaded before the change (old stamp): it loads the user in a scope of its own. In the part's own
  code: two password checks at once could lose a lockout count (now one at a time, loaded inside the lock); a
  double click could run a change twice (the panel's handlers return while one runs); an older change-email link
  stayed valid (only the newest now); a name over the column's 150 characters failed in the database (refused with a
  message); an audit row that could not be written lost the renewal ticket (logged instead); the change-email link
  could not be built in a circuit without a request (Long Polling, Azure SignalR) even with `Zauber:SiteUrl` set
  (`EmailService` uses it then, else names the setting); the panel's navigations ignored a path base; Google Maps
  could load Google's script before its key; the modal fixes above; the user's own page in Users changed the address
  and password without the current password. Recorded: **ZA-219** (Low) other admin navigations (`UserEditor`,
  `RoleEditor`, `Urls.*` with `NavigateTo`) go to absolute addresses that ignore a path base (Phase 12). Not changed,
  documented in D72/D73: TinyMCE sends whichever key its settings name to the browser (Structure-level, as before);
  renaming a key leaves the pages that name it without it; a confirmation link is applied when it is opened (GET), as
  ASP.NET Identity's is, and the old address is not told; `RecoverAdminUser` matching a user name that a user could
  give themselves predates the panel (registration gives any free name) and is a setting to remove after use.
- Tests: `Membership/CurrentUserAccountTests` (name, password, lockout, rules, no password, the address by link,
  newest link only, address taken, link without a request, name length, admin list does not promote; ×3 providers),
  `Membership/RefreshSignInTests` (ZA-218 ×2), `Membership/RevalidationTests` (ZA-215), `Security/ApiKeyServiceTests`
  (ZA-214, ZA-216); `ZauberCMS.Components.Tests` `Editors/ApiKeysPickerTests` (ZA-214 ×6),
  `Shared/SectionChecksInBoundaryTests` (ZA-215 ×3), `Shared/ModalHostDisposalTests` (ZA-197). Seen failing with the
  fix reverted: the three picker tests, the header test and the modal test. PublicApiTests snapshot: 6 new public
  types (`CurrentUserPanel`, the three parameter classes, `IApiKeyService`, `ApiKeyService`). Full suite 1455
  (all pass, none skipped) on SQLite, PostgreSQL, SQL Server LocalDB and Redis; Release build 0 warnings; template
  smoke test passes (start-up touched).
- **Verified in the browser** (dev site, Release, Development, a scratch SQLite database through the installer,
  `app.db` untouched; a temporary file provider for email and a switchable failing `IBackOfficeAccessService` in the
  dev runner, removed before the commit): Global Settings keys added, saved, shown with empty boxes and "Saved: type a
  new value to replace it", no value in the page's HTML after a reload; TinyMCE's settings picker lists the names and
  the content type stores `TinyMCE`; the editor loads TinyMCE's script with the key resolved from the name; a page's
  picker stores `Maps`; a value stored the old way (`sk-…`) shows as `Maps`, is not in the page's HTML, and is stored
  as `Maps` at the next save. As an Editor (Content and Media only): "Your account" in the profile menu, no "Open
  your page in Users", nothing about roles or sections; the name changed (audit row, same security stamp); a wrong
  current password refused (`AccessFailedCount` 1); the password changed: the page reloaded signed in, new stamp, the
  old password then refused; the address: link written to the new address, a second within the minute refused, the
  link opened in the same browser changed the address (roles unchanged) and the browser stayed signed in past the
  five-minute stamp check. With the access checks failing: in-circuit navigation showed "This page could not be shown"
  with "Try again" (the circuit stayed; it had ended before the ZA-197 fix), "Try again" brought the page back once
  the checks worked, a side panel then opened once; with only the header's list failing, the header showed "The
  sections could not be shown: try again" over a working page, logged, and came back on "Try again". As the
  administrator: the panel has "Open your page in Users"; there the address box is read-only with the caption and
  "Change Password" opens the panel; the password changed from it five and a half minutes after the tab's last
  request (so the stamp check refused the cookie first, ZA-218) and the page came back signed in.
- **Not verified in the browser:** a real SMTP server (the email went to a file); Google Maps (no key set); keys from
  configuration listed in Global Settings (tests only); the admin under a path base; Long Polling or Azure SignalR;
  the confirmation link opened in another browser; the ten-minute circuit revalidation failing (unit test only).
- **For 10h and 10i:** new admin text to localise: the "Your account" menu item and panel (headings Name, Email
  address, Password; "Your roles, and the sections of the admin you can open, are set by an administrator.", the
  captions under the address and the password, the placeholders and the buttons "Save name", "Send the link", "Change
  password", "Open your page in Users", the success and refusal messages, including the service's messages in
  `MembershipService.Profile.cs` and `LockedOutMessage`), the change-email email's subject and two paragraphs
  (`EmailService`), the confirmation page's "A newer link was sent…", the own-page caption in `UserEditor`, the Global
  Settings API key texts (description, placeholders, "Saved: type a new value to replace it", the configuration
  caption, the three refusals in `ApiKeyEdits`), the picker's placeholder and its "not one of the site's keys" caption,
  the Google Maps warning, "The sections could not be shown: try again". 10i: the panel's password boxes are not in a
  `<form>` (browsers note it; Enter does not submit); the profile menu items are clickable `div`s (ZA-128); messages
  use `role="alert"`/`role="status"`.
- **Release notes (D18):**
  - Every back-office user has "Your account" in the profile menu: their name, email address (confirmed by a link to
    the new address; their current password is asked) and password (the current one is asked). Users who may open
    Users still find their own page there, but change their own address and password through the panel.
  - After a password change the other sessions of the user end; the browser it was made in stays signed in. The sign-in
    renewal now works for a cookie older than five minutes too.
  - API keys: the API Key Picker and TinyMCE's settings store the key's name. **Breaking:** a site view that reads a
    picker value and uses it as the key must resolve it with `IApiKeyService.GetPickedApiKeyAsync(value)` (pages
    saved before keep the key itself, which that method returns as it is, until they are saved again).
    `Zauber:ApiKeys` in configuration is read again and wins over a key of the same name in Global Settings: remove an
    old entry there that should not. Global Settings no longer shows saved values; renaming a key leaves the pages that
    name it without it.
  - An error while the admin's header or router checks access shows in place with "Try again" instead of ending the
    circuit; an open tab is not signed out when its periodic check cannot reach the database.
  - **Breaking:** `IMembershipService` has three new members (`ChangeUserNameAsync`, `ChangePasswordAsync`,
    `RequestEmailChangeAsync`); a class that implements it itself must add them. `AuthController`'s constructor takes
    the cookie options. New public types: `IApiKeyService`, `ApiKeyService` (registered by `AddZauberCms`),
    `CurrentUserPanel` and the three parameter classes; `ZauberSettings.ApiKeys`; `AdminErrorBoundary.HasError`.

### Phase 10h — Admin localisation, English resources (D37)
ZA-129 (Low). Every admin string through `IStringLocalizer` with English resource files; a site adds a language
with its own resources. Done after 10g so its new screens are covered. In four parts: 10h-1 builds the mechanism
and converts the first screens; then **10h-2, 10h-3 and 10h-4 run in parallel**, each in its own worktree, each
converting only its own folders into its own area files, by the rules and area table in
[AdminUI.md](AdminUI.md) "Localisation" (followed literally). ZA-129 closes with 10h-4; `/audit changed` runs once
after 10h-4, over the whole of 10h.
**DONE (2026-11-28): all four parts merged; ZA-129 fixed. Audited (2026-11-28): "Phase 10h audit" below.**

#### Phase 10h-1 — The mechanism and the first screens — DONE (2026-11-28)
- **Mechanism (D90–D97).** `IStringLocalizer<ZauberText>` (`ZauberCMS.Core/Localization/`: the public marker
  `ZauberText`, the internal `ZauberTextCatalog` and `ZauberTextLocalizer`, `AddZauberText` called where
  `AddLocalization` was): `.resx` files in `ZauberText` folders, one per area, layered site → plugins → ZauberCMS,
  most specific culture first, English as the fallback (D90); keys `area_name` (D91); Core localises its messages
  where it builds them (D92); Radzen's own text through `radzen_<key>` (`RadzenTextLocalizer`, registered in
  `AdminUiStartup`, D93); the guard tests (D94); the installer and account pages in scope (D95); one admin language
  (D96, ZP-010); `L` in every component from `_Imports.razor`, discovered types by constructor (D97).
- **Area files created** (empty ones wait for their part): Components `Resources/ZauberText/` General, Sections,
  Dashboards, Shared, Trees, ContextMenus (filled); Content, Media, EditorDialogs, Seo, Editors, Structure,
  Settings, Users, Layout, Account (empty). Core `Resources/ZauberText/` Content, Media, Seo, Installer, Shared,
  Languages, Membership, Sections, Audit, Tags, Email (empty). Core's csproj has `NeutralLanguage en`.
- **Converted:** `Admin/Dashboards` (tab names by constructor, grid columns, the content dashboard's headings and side
  panel), `Shared`, `Admin/Shared` (+ `Dialogs`), `Modal` (close button, the failed-panel text), `Trees`,
  `ContextMenus` (37 files, 70 keys: menu texts, confirms, side panel titles, notifications; the media-usage sentence
  as whole sentences), `DataSources` (names, descriptions), Components' `Core` (`ValidateService`,
  `MediaValidationService`, `NotificationServiceExtensions`: a `ShowNotifications(messages, IStringLocalizer)`
  overload whose summary is the message type in the admin's language), the section names of Content, Media,
  Settings and Structure (by constructor) and every nav group heading but Users' (whose keys,
  `sections_users`/`sections_usersGroup`, are ready for 10h-4). `BootstrapPagination`'s link texts default to
  `general_first`/`_last`/`_previous`/`_next` when not set. Fixed while converting: "it's children", "there only
  one", "Seo Checker"/"SEO Checker" (one key).
- **Tests:** `Localization/ZauberTextTests` (English shipped; a site's French wins, `fr-CA` before `fr`, an
  untranslated key is English; a plugin's own area and its translation; the layer and culture order with fake
  layers; the localiser's missing key, culture formatting and bad placeholders; the bootstrap registers both
  localisers and Radzen's key comes through) and `Localization/ZauberTextResourceTests` (the guard, D94); test
  resources `tests/ZauberCMS.Core.Tests/Localization/ZauberText/` play the site. `AdminErrorBoundaryTests` render
  with the real text (Core gives `ZauberCMS.Components.Tests` its internals for `AddZauberText`).
- **Verified in the browser** (dev site on a scratch copy of `app.db`, with three temporary site files in
  `ZauberCMS.Web/ZauberText/`, removed afterwards): `Sections.en.resx` renamed the Content section in the top
  navigation and the page title, `Dashboards.en.resx` its dashboard tab (both read from instances discovery builds,
  so the constructor path works in Blazor too), `Radzen.en.resx` an empty grid's "No records to display."; the
  Content, Media, Structure (both tabs), Settings and Users screens show English, no raw keys; the content context
  menu, its delete confirm (Yes/No), the Copy side panel's title and close button, the Media nav group's actions,
  the "nothing to sort" notification, and the registration page's hidden field label (a static page).
- **Not verified in the browser:** a whole French admin (`Zauber:AdminDefaultLanguage` `fr` with French files: the
  lookup tests cover it), the failed-panel and error-boundary texts (component tests), `BootstrapPagination`'s
  defaults, `MediaValidationService`'s notifications.
- **For the parallel parts (merge):** a component test that renders a ZauberCMS component with its own
  `ServiceCollection` must add `services.AddZauberText([core, components], [core, components])` (the component's
  `L`), as `AdminErrorBoundaryTests` does; the tests' `AdminRenderer.AddImportedServices` (10g-2) adds it since
  the merge, so a test built on it has the text. The decision rows D90–D97 and the `ConvertedFolders` blocks are
  where merges meet.
- **Merged onto Phases 10g-2 and 11h** (made alongside them from 7442f14): the tests' `AdminRenderer.AddImportedServices` (10g-2's helper, which `ModalHostDisposalTests` uses too) registers ZauberCMS's text, since every component now injects `L`; 10g-2 and 11h added no text in the folders 10h-1 converted, so the guard passes unchanged, and their new text stays with its part (10g-2's with 10h-4, 11h's storage refusal with 10h-2). Full suite after the merge
  1500 (all pass, none skipped) on SQLite, PostgreSQL, SQL Server LocalDB and Redis (1377 on its own branch).
- **Release notes (D18):**
  - The admin's text is localisable (D37). A site, plugin or language pack adds a language with
    `ZauberText/<Area>.<culture>.resx` files (Docs/AdminUI.md "Localisation"); Radzen's text too (`radzen_*`).
    The admin shows English as before; notification summaries say "Success"/"Error"/… in the admin's language.
  - Breaking (constructors): the built-in nav groups, context menus and nav group actions, dashboards, the section
    index pages, the data sources, `ValidateService<T>` and `MediaValidationService` take an
    `IStringLocalizer<ZauberText>`; a site that subclasses one passes it on. `ContentEditor.Localizer` (unused) is
    gone. `BootstrapPagination`'s `FirstText`, `LastText`, `PreviousText`, `NextText` are `string?`, null meaning
    the localised default.
  - `ZauberCMS.Components.SharedResource` is obsolete (use `IStringLocalizer<ZauberText>`).

#### Phase 10h-2 — Content, Media, editor dialogs, SEO — DONE (2026-11-28)
- **Converted** (by the rules in [AdminUI.md](AdminUI.md) "Localisation"): Components `Admin/ContentSection` (the
  editor, versions and their comparison, list view, culture and domains, public access, copy and move, the recycle
  bin tree, `ContentIndex`'s "Create Content" button; area Content, 90 keys), `Admin/MediaSection` (Media, 33),
  `Editors/Dialogs` (EditorDialogs, 33), `Seo` (Seo, 54); Core `Content` (the content and versioning services'
  messages, the validators; Content, 51), `Media` and `Providers` (`MediaService`, `ValidateMedia`, the disk storage
  provider's refusals; Media, 24) and `Seo` (the eleven checks' names and results, the redirect checks; Seo, 57):
  about 340 texts. The Phase 11h refusal with no storage provider is `media_noStorageProvider` (its English is
  `ProviderService.NoStorageProviderMessage`, which stays, as does the exception). All these folders, Core's too,
  are in the guard's `ConvertedFolders`; what only looks like text is in `NotText` with its reason.
- **Decisions:** D110 (what stays English: stored version comments and names, the media 401 body, exception text
  inside a sentence), D111 (SEO checks and enum states in the admin's language, read when shown). Fixed while
  converting: "this pages url", "eg.", "cleanup", "keywords words", "Url" → "URL"; two near-identical "Unable to
  find … content type" messages are one key; "Loading" is General's "Loading…".
- **Found and fixed:** ZA-260 (Low), a content type import dropped its warnings (a composition, child or parent
  type, language or property the site lacks); they go back with the save's result now (`ContentDataTests`).
  **Recorded:** ZA-261, ZA-262, ZA-263 (Phase 10i), ZA-264 (Phase 12; moved to 10i at 10h-3's merge).
- **Tests:** `Localization/CoreMessageTextTests` (an SEO check built by discovery answers in each call's culture,
  a site's French over Core's English, through the bootstrap; the storage refusal's English is the constant), with
  the test file `Localization/ZauberText/Seo.fr.resx`; `Infrastructure/TestText` (Core's English for a test that
  builds a check or calls `RedirectRules` itself). Full suite 1505 (all pass, none skipped) on SQLite, PostgreSQL,
  SQL Server LocalDB and Redis.
- **Verified in the browser** (dev site on a scratch copy of `app.db`, installed fresh): the installer; Content
  (landing page and "Create Content", the tree and its menus, the editor's tabs, the Versions grid and Compare, the
  Save menu, the save and delete notifications, the Copy, Move, Sort, Culture & Domains, Public Access, SEO Checker
  and Delete panels, the type chooser, the recycle bin, a list view); Media (tree, folder view, upload and its
  notification, the item editor, Move, Sort, Upload, Delete, the recycle bin); the editor dialogs (Choose Content,
  Choose Media, Insert Link, Insert Media, the image and video embeds); SEO (Redirects with its panel and
  notification, Sitemaps with its dialog and notifications, the page checker with every check). English, no raw
  keys, no localisation errors in the console. **Not verified in the browser:** a French admin (the tests cover
  it), `EditImage` (unreachable, ZA-264), the import warnings (ZA-260's test), the root "Sort Content" (it opened
  nothing; a 10h-1 menu).
- **For the merge:** text outside 10h-2's folders that is still English, for its owner: 10h-3
  `Editors/MultipleMediaUpload.razor` shows `ProviderService.NoStorageProviderMessage` (Core's
  `media_noStorageProvider` has it), the titles its editors give these dialogs ("Choose Icon", "Navigation Item",
  "Sort Items", "Insert Link"), `NavigationItem`'s `[Required]` without a message, `TreeLoadMore.Name` (Core Shared);
  10h-4 the "Choose Icon" titles of `ContentTypeEditor` and `RoleEditor`. For the 10h audit, two 10h-1 texts:
  "Permanently delete all 1 items in the media recycle bin" (one key for every count) and the Settings nav group
  "Seo" beside "SEO Checker".
- **Release notes (D18):**
  - The Content, Media and SEO screens and Core's content, media, storage and SEO messages are localisable (D37);
    the SEO checks' names, the version comparison's field names ("Name", "Url") and "Unnamed Content" are in the
    admin's language.
  - Breaking (constructors): `ContentService`, `ContentVersioningService`, `MediaService` and `SeoService` take an
    `IStringLocalizer<ZauberText>` last; `ValidateContent`, `ValidateContentType` and `ValidateMedia` take one;
    `DiskStorageProvider` takes one before its optional `logger` and `imageResizeOptions`; the eleven built-in SEO
    checks take one (a site that builds or subclasses one passes it on). `RedirectRules.FindLoop` (new in v5) takes
    one. `InsertMedia.Title` is `string?`, null meaning the localised "Insert image".
  - A content type import returns its warnings (ZA-260).

#### Phase 10h-3 — Editors and the installer — DONE (2026-11-28)
- **Converted** (about 400 keys): the rest of `Editors` — root, `Components`, `Interfaces`, `Models`, `Settings`,
  `ToolbarItems` (area Editors, 270 keys: the 27 editors' names and descriptions by constructor, their markup,
  settings panels, notifications, the block list, the upload editor, the RTE toolbar items' labels and side panels;
  `ApiKeysPickerProperty` left to 10h-4, its text in the guard's `NotText` until then); the installer (Core area
  Installer, 126 keys: the pages, the password rules, `InstallService`'s and the connection test's messages,
  `DatabaseSetupParameters`' form checks; the reveal button's Show/Hide come from the page, `data-show`/`data-hide`);
  Core's generic messages (Core area Shared, 4 keys: `SaveChangesAndLog`'s veto and concurrency messages,
  `DataService`'s, the validator-failed message). Not text, kept English: audit descriptions, log lines, exceptions
  (but D121's), product and font names, what the database or the system says inside a message.
- **Decisions:** D120 (a built-in editor keeps its parameterless constructor and its `Name`/`Description` setters;
  the localising constructor is `[ActivatorUtilitiesConstructor]`), D121 (the installer's messages, including
  `BuildConnectionString`'s exception, in the admin language, which the installer sets itself), D122
  (`SaveChangesAndLog` localises through the `ExtensionManager` it is given). Also: a new block's default name
  (`Block one`) is in the admin's language (it is a suggestion the editor sees and can change, then the block's
  name); the `<html lang>` of the installer is its culture; screen-reader labels of the editors' settings reuse the
  visible label's key (the lower-case "enter max allowed" kind become "Max Allowed Items"); typos fixed while
  converting ("Enables to user", "calender", "in an dialog", "blazor", "Standard Text area", "Pdf").
- **Tests:** `EditorConstructionTests` (an editor made with `new` has its English and alias; every built-in editor
  built as discovery and as Blazor builds it gets the site's localiser, the toolbar items too; a set name wins);
  `InstallerMiddlewareTests.D95_…` (a site's `Installer.fr.resx` and `AdminDefaultLanguage` `fr` give a French
  installer with `lang="fr"` whatever the browser asks, an untranslated key stays English); `DatabaseSetupTests`
  (a form check's message is a text, not a key). Guard: the 10h-3 block of `ConvertedFolders` (29 folders) and
  `NotText` pass.
- **Verified in the browser** (dev site on a scratch copy of `app.db`, port 5330; scratch sites with no database
  settings on 5331): the installer's database step (SQLite/SQL Server/PostgreSQL texts, the code examples, a
  refused SQL Server check, a SQLite test), the manual-configuration page (reached because the command line set the
  database keys), a fresh site's database step then set-up form, a refused install ("Enter the administrator's
  email address."), the set-up form's panes, review values and Show/Hide, an install through to `/admin`, all in
  English with a `de-DE` and an `fr-FR` browser; in the admin, every editor's name and description in the Add
  Property panel, the settings panels of 19 editors, the content editor's SEO tabs and change-frequency list
  (stored value still shown), the block list, and the RTE's Insert Media and Insert Link side panels. No raw keys.
- **Not verified in the browser:** a whole French admin or installer (the D95 test covers the installer), the
  "installed, but not everything went well" page, the upload editor's refusals, the Google Maps, navigation tree and
  dictionary editors' own screens (their settings panels and names were seen).
- **For the merge:** `EditorConstructionTests` lists `ApiKeysPickerProperty` in `NotConvertedYet` and fails once
  10h-4 localises it, saying to take it out; the `NotText` lines for it go then too. Files outside the part's
  folders: `ZauberCMS.Core/Plugins/ExtensionManager.cs` (internal `Text`, D122).
- **Merged onto Phase 10h-2** (made alongside it from ec60912): the upload editor's no-storage refusal reads Core's
  `media_noStorageProvider` (10h-2's text for `MediaService`'s same refusal), so its own `editors_noStorageProvider`
  is gone (Editors 269 keys). Of 10h-2's notes for 10h-3: the editors' dialog titles were already converted here;
  `TreeLoadMore.Name` is ZA-270; `NavigationItem`'s `[Required]` (Core `Shared/Models`, shown by
  `Editors/Dialogs/NavigationItemEditor` as DataAnnotations' English "The Name field is required.") is left for
  10h-4's DataAnnotations check (AdminUI.md rule 8). The two parts' guard blocks merged unchanged.
  Full suite after the merge 1510 (all pass, none skipped) on SQLite, PostgreSQL, SQL Server LocalDB and Redis
  (1505 on its own branch); template smoke test passes.
- **Release notes (D18):**
  - The property editors and the installer are localisable (area files `Editors`, `Installer`). The installer runs
    in `Zauber:AdminDefaultLanguage` whatever the browser asks; its password rules are one sentence per rule.
  - Breaking (constructors and one method): `InstallService` and `DataService` take an `IStringLocalizer<ZauberText>`
    (last parameter); `DatabaseSetupParameters.BuildConnectionString()` is `BuildConnectionString(IStringLocalizer<ZauberText>)`.
  - Not breaking: the built-in editors and the RTE toolbar items gain a localising constructor and keep the ones
    they had; an editor's `Name`/`Description` setters still work (a set value wins).

#### Phase 10h-4 — Structure, Settings, Users, layout, account (parallel) — DONE (2026-11-28)
Scope: `Admin/StructureSection`, `Admin/SettingsSection`, `Admin/UsersSection`, `Admin/Layout`, `Account/*`,
`Pages` and `Controllers` (areas Structure, Settings, Users, Layout, Account), the API-key picker editor and
`ZauberCMS/Components/Routes.razor`, the Users section's name and nav group heading, Core's language, audit, tags,
role, user, membership, security and email messages (Core `Languages`, `Audit`, `Tags`, `Membership`, `Sections`,
`Email`), the account parameter classes' DataAnnotations, and the new text of Phases 10g and 10g-2. Closes ZA-129.
- **Converted** (350 keys): Components `Structure` 53, `Settings` 60 (with the API Key Picker's, beside Global
  Settings' keys: the Editors file is 10h-3's; its five moved to `Editors` at the merge, so `Settings` has 55),
  `Users` 41, `Layout` 38 (with `Admin/AdminIndex.razor`'s title and
  "No section to open", and `layout_thisPage`, which `Routes.razor` shares with the section layout: the guard reads
  key use in Core and Components only), `Account` 52 (account pages, `StatusMessage`, `ExternalLoginPicker`, the
  fallback pages, the sign-out page); Core `Membership` 72 (with the account forms' validation, D130, and
  ASP.NET Identity's messages, D131), `Sections` 10 (`BackOfficeAccessService`'s reasons), `Email` 13 (every
  email's subject and paragraphs, D132), `Languages` 5, `Audit` 4, `Tags` 2. The Users section's name and nav group
  heading by constructor (`sections_users`, `sections_usersGroup`, out of `NotUsedYet`); the new text of 10g and 10g-2
  (the role page's Sections box, the refusals and `BackOfficeAccessResult` reasons, the access-denied page, the delete
  confirmations, "Your account" and its messages, the change-email email, the API-key screens, the picker's
  caption, "The sections could not be shown: try again", the "Try again" panels). The guard's 10h-4 block lists 33
  folders (Core's included) and the `NotText` exceptions (audit descriptions, exceptions continued below their
  `throw`, commented-out code, the role's stored "System" tab).
- **Not localised, on purpose**: audit descriptions, role names (shown as stored), the role's "System" tab, the
  fallback tab name a content type's save creates (its alias is made from it), logs and exceptions. "Copy Of {0}"
  (a copied content type's name) is in the admin's language and saved as the name, which the editor sees and
  changes. Sentences round a link became whole sentences with the link as its own text: the new-site page ("Go to the
  admin", "Documentation and videos"), the login page's sign-out link and the confirmation page's sign-in link (the
  whole line is the link now); the hidden `placeholder="password"` reads "Password"; two lower-case aria-labels of
  the content type page are capitalised (they share the placeholders' keys). Fixed English: "logout" → "log out",
  "Update Users Roles" → "Update User's Roles", "PhoneNumber Cannot be longer…" → "Phone number cannot be longer…".
- **Decisions**: D130 (the account forms' validation messages through attributes that read the localiser from the
  validation's services), D131 (ASP.NET Identity's messages through `ZauberIdentityErrorDescriber`), D132 (an email
  is written in the culture of the code that sends it; its sentences are encoded text with the link as their
  placeholders).
- **Account pages in the request's culture (D95), checked**: `UseRequestLocalization` sets it (the site's
  languages, default `Zauber:AdminDefaultLanguage`) and `CultureMiddleware` leaves `/Account/*` alone. The account
  layout (`BlankLayout`) applied the admin's culture in its `OnInitialized`, which said the opposite of D95 and
  reached nothing rendered (a culture set in a lifecycle method stays in that method): removed (its `Settings`
  property stays).
- **Found and fixed while building**: ZA-280 (an account page's status message was red only when its text started
  with the English "Error", so a translation showed as a success, and "Unable to login please contact us." already
  did: the type travels with the message, `IdentityRedirectManager.RedirectToWithStatus(uri, message, type,
  context)` and `StatusMessage.MessageType`), ZA-281 (the content type page's Delete deleted the type before asking,
  whatever the answer), ZA-282 (the language dialogs: both dictionary columns' tooltip said "Name", the edit panel
  was titled "Create Language", a refused language save closed the panel without saying why). Found in the browser:
  ZA-283 (`MessagesAsString` kept only the success messages when there were several, so a refusal for more than one
  reason, a password breaking three of Identity's rules in "Your account", showed an empty alert, and the same
  empty notification everywhere it is used: now every message, one per line, as written) and ZA-284 (High: the
  reset-password page threw for every link with a code, so "Forgot your password" and the set-password email of D22
  could not be used: the form model was made in `OnParametersSet`, after `OnInitialized` used it; since the .NET 10
  update, before the rework; the template smoke test now opens the page from a link).
- **Tests**: `Membership/AccountParameterValidationTests` (the four account parameter classes' English messages
  with and without services, and the keys read from the context), `Membership/AccountTextCultureTests` (through the
  bootstrap, with this test assembly as a site with `Membership.fr.resx`: Identity's message and the login form's
  message through Blazor's `EnableDataAnnotationsValidation` are French in `fr` and English in `en`; every Identity
  message keeps Identity's code and English, and every one is overridden), `Account/StatusMessageTests` (ZA-280),
  `Account/AccountLayoutCultureTests` (the account layout renders its page in the request's culture),
  `Shared/MessagesAsStringTests` (ZA-283), the template smoke test's reset-password check (ZA-284), the guard's
  10h-4 block. Full suite 1521 (all pass, none skipped) on SQLite, PostgreSQL, SQL Server LocalDB and Redis;
  Release build 0 warnings; template smoke test passes (with a new check, ZA-284); `doublecheck` self-review.
- **Verified in the browser** (dev site on a scratch copy of `app.db`, installed through the installer, with an
  administrator and a registered user given `Editor`): English and no raw keys on Structure (the content type page,
  its Add Tab panel, its Delete confirm answered No and the type still there, ZA-281), Settings (Global Settings with
  an API key added, saved, its "Saved: type a new value to replace it" box, the duplicate-name refusal; Languages and
  its Edit Language panel, a refused save keeping the panel open with the reason, ZA-282; the dictionary panel's
  column tooltips; the audit log), Users (the list, the user page with the own-page caption and the "Update User's
  Roles" panel, the `Editor` role's Sections box, the starting role's note, the role delete confirm), the profile menu
  and "Your account" (for the administrator and for the Editor, who has no "Open your page in Users"; a password
  breaking three of Identity's rules lists the three, ZA-283), the access-denied page as the Editor (`/admin/settings`)
  and as a member (`/admin`), the login page (the validation messages from the attributes, a wrong password), the
  registration page (the length message, then a registration), the forgot-password page and its message, the
  reset-password page from a link (it threw before, ZA-284; an invalid code gives Identity's "Invalid token."), the
  sign-out page. The request's culture reaches the account pages: `Accept-Language: es-ES` and `de-DE` (languages
  of the sample site) give `<html lang="es">` / `"de"`, `fr-FR` (not one) the default.
- **Not verified in the browser**: a translated site (French files; the culture tests cover it), the change-email
  link and the emails (no SMTP on the dev site; tests cover the change-email flow), the external-login refusals and
  status messages (no provider configured; `StatusMessageTests`), the API Key Picker in a content type's settings.
- **Release notes (D18)**:
  - The Structure, Settings and Users sections, the admin layout, the account pages, the fallback pages, the
    sign-out page and Core's membership, role, access, language, tag, audit and email messages are localisable
    (Docs/AdminUI.md "Localisation"); English as before. ASP.NET Identity's messages are ZauberCMS's text
    (`membership_identity*`); a site's own `AddErrorDescriber` after `AddZauberCms` still wins.
  - Breaking (constructors gain `IStringLocalizer<ZauberText>`, last parameter): `MembershipService`,
    `BackOfficeAccessService`, `EmailService`, `IdentityEmailSender`, `LanguageService`, `TagService`,
    `AuditService`, `AuthController`, `UsersNavGroup`; `ValidateRole`, `ValidateUser`, `UserValidation`,
    `CreateUpdateUserCommandValidator`, `ValidateLanguageDictionary` and the `UsersIndex` page lose their
    parameterless constructors. A site that subclasses one passes the localiser on. `ApiKeysPickerProperty` keeps
    its parameterless constructor (English text) beside the localising one, as every built-in editor does (D120).
  - The account parameter classes' validation attributes are ZauberCMS's (`[Required]` → `[ZauberRequired]` and the
    like, internal; same rules, same English); code that looked for `EmailAddressAttribute` on them finds a
    `DataTypeAttribute` of `DataType.EmailAddress`. `NavigationItem`'s `Name` and `Url` carry `[ZauberRequired]`
    (a `RequiredAttribute`) in place of `[Required]`.
  - `IdentityRedirectManager.RedirectToWithStatus(uri, message, type, context)` and `StatusMessage.MessageType` are
    new; a status message written without a type is still an error when it starts with "Error".
  - The account layout no longer sets the admin's culture (it had no effect).
  - `MessagesAsString` (public, `ResultExtensions`) returns every message, one per line, as written (before: one
    message as written, or several reduced to the success messages, each with a "." added; ZA-283). A status
    message's type travels in a second essential cookie, `Identity.StatusMessageType`, beside `Identity.StatusMessage`
    (added by the Phase 10h audit, ZA-309).
- **For the merge**: files outside the part's folders: `ZauberCMS.Core/ZauberSetup.cs` (one `AddErrorDescriber`
  line and a `using`), `ZauberCMS.Core/Membership/IdentityRedirectManager.cs`, `ZauberCMS.Core/Extensions/
  ResultExtensions.cs` (`MessagesAsString`'s body and two `using`s, ZA-283; 10h-3's folder, no text there),
  `tests/template-smoke.ps1` (one check, ZA-284), `ZauberCMS.Components/Admin/
  AdminIndex.razor`, `Editors/ApiKeysPickerProperty.razor` (this part's), `AGENTS.md` (the account pages' culture),
  `Docs/AdminUI.md` (rule 8, three table rows), the guard's 10h-4 blocks (and `NotUsedYet` emptied), tests. Left to
  their parts: the Google Maps editor's missing-key warning (`Editors/GoogleMapsProperty.razor`, 10h-3's folder) and
  `Admin/DynamicContentProperty.razor`'s boundary names ("This editor", "The {0} editor": in no part's list).
- **Merged onto Phases 10h-2 and 10h-3** (made alongside them from ec60912). The three parts' guard blocks kept
  side by side. The API Key Picker follows D120 like the other editors: its keys moved from `Settings` to `Editors`
  (`editors_apiKeyPicker`, `…Info`, `…Label`, `…Placeholder`, `…UnknownKey`; `EditorText` reads only `Editors`), and
  it got back its parameterless constructor beside the localising one (`[ActivatorUtilitiesConstructor]`), so
  `EditorConstructionTests` covers it with every editor (`NotConvertedYet` is gone, and 10h-3's `NotText` lines for
  it). Converted at the merge, so nothing of ZA-129 is left: the Google Maps warning was already 10h-3's
  (`editors_googleMapsNoApiKey`); `Admin/DynamicContentProperty.razor`'s boundary names are `layout_editorBoundary`
  and `layout_propertyEditorBoundary` (Layout, beside the other boundary names; the guard's 10h-4 block now lists
  `ZauberCMS.Components/Admin`); `NavigationItem`'s `[Required]`, shown by the navigation item dialog as .NET's
  "The Name field is required.", is D130's `[ZauberRequired]`, whose field names for it are Core's
  `shared_navigationItemName` and `shared_navigationItemUrl` (the dialog's "Name" and "URL"). **ZA-271** (10h-3:
  Identity's messages English in the installer and on the account pages) is fixed by D131's describer: the
  installer checks the password with the `UserManager`'s validators, which take the registered describer, and
  "keeping Identity's English" means the English file holds Identity's sentences, translated like any key (as
  Umbraco's describers do); tests `AccountTextCultureTests.ZA271_…` (the validators' message is the site's French)
  and `…The_navigation_item_dialog_s_required_fields_follow_the_culture`. **ZA-270** (the trees' "Show more" row)
  stays for 10i: the text is built in Core's `TreeLoadMore` and rendered by `TreeExtensions`' public static
  templates for trees in Trees, Content and Media, which 10i's tree button work rewrites. Full suite after the merge
  1533 (all pass, none skipped) on SQLite, PostgreSQL, SQL Server LocalDB and Redis (1521 on its own branch);
  template smoke test passes.

#### Phase 10h audit — DONE (2026-11-28)
`/audit changed` over `f7c38f2..b50f841`: the whole of Phase 10h (10h-1 to 10h-4) and Phase 11i's merge onto it,
on branch `audit-10h`. Agents: K (build, the full suite on the four databases, pattern counts on the added lines,
the packages' resources), four unit reviewers (the mechanism; Core's messages; Content, Media, the editors and SEO;
Structure, Settings, Users, the layout and the account pages), a fresh diff reviewer over the five commits, and a
verifier for ZA-307 and ZA-308. Nothing Critical or High, and nothing broken at the merge points: every part's "for
the merge" step is in the code, no key is in two files (Core's and Components' together), 11i undid no conversion
and every navigation 10h touched goes through `ToSiteUrl`; every literal key (1,672 reads) has as many arguments as
placeholders; no text is read once and kept (discovered types read it per access, `GetInstances(true)` caches
types, FluentValidation uses the lambda form); each message is in the right culture (the admin's, the request's on
the account pages, the installer's own, the sender's for email); the packages carry every `.resx` (11 in Core, 16
in Components; a site's `ZauberText/` and `Resources/ZauberText/` are both found); one lookup costs about 120 ns and
56 bytes, with no lock on a hit; no persisted value changed.
- **Found and fixed** (each test seen failing with its fix taken out, except ZA-302's log-once check, whose
  behaviour is the same):
  - **ZA-300 (Medium)** a `ZauberText` file named for a culture .NET does not know (`General.dk.resx`, `en-UK`) is
    built into the assembly itself and was read as a file with no culture, so its text replaced the English in every
    language: skipped with a warning (D162). Test: `ZauberTextTests.ZA300_…` with the test file `General.xx.resx`.
  - **ZA-301 (Medium)** Radzen's bridge read a culture's `radzen_*` texts with `ToDictionary` over the localiser's
    `GetAllStrings`, uncaught: a site's own localiser whose `GetAllStrings` throws (a common
    `NotImplementedException`) or repeats a name stopped every grid, dialog and date picker of the admin. The first
    of a name wins; a failure is logged and leaves Radzen its English. Test: `RadzenTextLocalizerTests`.
  - **ZA-302 (Low)** the mechanism's edges: a missing key took every lock of the reported-keys dictionary on each
    read (`Count`), and `ExtensionManager.Text` needed the localiser in DI, so a hand-built `ExtensionManager` made
    `SaveChangesAndLog`'s concurrency catch throw; it falls back to Core's English (`CoreText`, internal). Tests:
    `ZauberTextTests.ZA302_…`, `CoreMessageTextTests.ZA302_…`.
  - **ZA-303 (Low)** the guard (D94) did not check argument counts against placeholders, values that do not format,
    or the `ZauberCMS` project's keys (`Routes.razor`): `ZA303_every_literal_key_is_read_with_one_argument_per_placeholder`
    (a bracket- and string-aware count; the wrappers `EmailHtml.Paragraph` and `InstallerMarkup.WithCode` count their
    own; `FormattedByCaller` lists `CurrentUserPanel`'s split); `Log.Warning(` is a log line to it, as `LogWarning(`
    was.
  - **ZA-304 (Low)** text in HTML: the reset password's message (`membership_passwordResetDone`, shown as markup by
    `StatusMessage`) put its link into an unencoded sentence, so a translation was markup: built through
    `EmailHtml.Paragraph` now. `EmailHtml` wrote every letter outside Basic Latin as an entity (`best&#xE4;tigen`):
    `HtmlEncoder.Create(UnicodeRanges.All)`. A translation whose placeholders did not match (or left the link open)
    sent the email without its link and logged nothing: logged, and Core's English is used. Tests: `EmailHtmlTests`,
    the reset message in `StartingRoleTests`. Not changed: Identity's messages that echo what the visitor typed (a
    user name) are sanitised markup on the visitor's own page, as before 10h.
  - **ZA-305 (Low)** English that read wrong: "delete all 1 items" and "1 items deleted" (four `…One` keys, D160),
    the Settings group "Seo" (now "SEO") and seven "Url" texts ("URL"), the concurrency message naming the C# type
    (`Content`, `GlobalData`; now "This item was changed by someone else…"), "please login" ("log in"). Tests: the
    guard checks SEO and URL; `CoreMessageTextTests.ZA305_…`.
  - **ZA-306 (Low)** a reset-password link a mail client cut short (its code not Base64Url) threw from the page and
    showed the error page (older than 10h; ZA-284's page): it says "The reset link is not valid" now. Tests:
    `ResetPasswordLinkTests`; the template smoke test opens such a link.
  - **ZA-307 (Low)** the request cultures were the languages read at start-up, so a language added later (Settings >
    Languages, or the installer on a site started without a database) was not used on the account, fallback and
    sign-out pages until a restart (D161, `SiteLanguagesRequestCultureProvider`). Test: `RequestCultureTests` (the
    real middleware: French saved after the first request is the next request's culture; German, not a site
    language, is not added).
  - **ZA-308 (Low)** `SectionLayout` set the admin culture in `OnInitialized`, which never reaches the render (the
    no-op 10h-4 took out of `BlankLayout`), under a comment saying it covered the first render: removed (its
    `Settings` property stays). Verified by the verifier's .NET 10 renderer probe; `AdminCultureCircuitHandler`
    covers every circuit activity, the first render included.
  - **ZA-309 (Low)** docs and notes: D132 placed the set-password email in the admin (it is sent at registration, in
    the request's culture); 10h-4's release notes lacked `MessagesAsString`'s new output and the
    `Identity.StatusMessageType` cookie; four editors (SEO, Rating, Custom Component Picker, API Key Picker) had no
    `Name`/`Description` setters although D120 and Editors.md say every built-in editor has them (added); Editors.md
    now says how a subclass gets the admin's language (`[ActivatorUtilitiesConstructor]`, which is not inherited);
    Installer.md and AGENTS.md wording. Test: `EditorConstructionTests.ZA309_…`.
- **Recorded for Phase 10i** (in ZA-128's roll-up): the sign-out page's `<html>` has no `lang`; six icon-only buttons
  without a label (`NavigationItemEditor` ×2, `DictionaryEditor`, `ListEditor`, `TagEditor`, `PickerItem`); `label
  for` without matching ids on `ForgotPassword` and `ResetPassword`. Open items checked, still open: ZA-128, ZA-194,
  ZA-261…ZA-264, ZA-270 (10i); ZA-251, ZA-252 (open at the audit's base) were fixed by Phase 11j, which merged
  first. Not reproduced (it needs a browser): the root "Sort Content"
  that opened nothing in 10h-2's walk.
- **Proposals:** ZP-030 plural forms for translators (a count chooses the key's CLDR form; D160's two keys until
  then); ZP-031 a typed `RedirectToCurrentPageWithStatus` overload (ZA-280's type for the current-page variant).
- **Verification:** Release build 0 warnings; full suite 1599 (all pass, none skipped; 1581 before, 18 new) on
  SQLite, PostgreSQL, SQL Server LocalDB and Redis; template smoke test passes, with a new check (a damaged reset
  link, ZA-306); vulnerable packages 0; each fix's test seen failing with its fix taken out. Not done: a product
  agent or a browser walk (no screen's layout changed: wording, two one-item sentences, a message on the reset
  page), the runtime probe R1 (the front-end path did not change), a translated site in a browser.
- **Merged after Phase 11j** (cherry-picked onto `rework-2026`): conflicts only in the docs, both sides kept; no
  code changed. The reset-done message's link, the one link the audit touched, keeps the path base (`HostPath`,
  D101). Release build 0 warnings; full suite 1621 (all pass, none skipped) on SQLite, PostgreSQL, SQL Server
  LocalDB and Redis; the guard's placeholder check passes over 11j's code; template smoke test passes.
- **Release notes (D18):**
  - A `ZauberText` file named for a culture .NET does not know is no longer used (a warning names it); before, it
    replaced the English in every language.
  - The account, fallback and sign-out pages take a language added in Settings > Languages without a restart.
  - Radzen's text from a site's own `IStringLocalizer<ZauberText>` survives a `GetAllStrings` that throws.
  - English wording: "SEO", "URL", one-item sentences, the concurrency message, "please log in"; a site that
    overrides those keys keeps its own text. The four editors above gain `Name`/`Description` setters (additive).
  - `SectionLayout` no longer overrides `OnInitialized` (it had no effect).

#### Phase 10j — plural forms and a typed status redirect — DONE (2026-11-28)
The Phase 10h audit's two proposals, adopted (owner: decide Umbraco's way), on branch `phase-10j` in parallel with
10i. ZP-030 (plural forms, D170–D172) and ZP-031 (a typed `RedirectToCurrentPageWithStatus`, D173).
- **Plural forms (D170, D171).** `L.Plural("area_name", count, …)` (`ZauberTextPluralExtensions`, public) reads the
  form of the count's CLDR category (`area_name_one`, `_few`, `_many`, `_other`, …) at each culture through the layers,
  then `_other`, then the key; the count is `{0}`. The rules: `IPluralRules` (public, replaceable), by default
  `CldrPluralRules` (public) over CLDR 49's `plurals.xml`, embedded as published (`ZauberCMS.Core/Localization/Cldr/`,
  with `LICENSE-Unicode.txt`, packed; Core's licence `MIT AND Unicode-3.0`), a TR35 evaluator over `decimal`
  (`CldrPluralRuleSet.cs`, internal). `IPluralStringLocalizer` (public) lets a site's own or wrapping localiser choose
  the forms; ZauberCMS's `ZauberTextLocalizer` implements it (`ZauberTextCatalog.FindPlural`: English's rule for the
  files with no culture).
- **The conversion (D172).** 41 plural keys in Core's Audit, Content, Installer, Media, Membership and Seo files and
  Components' ContextMenus, Editors, Seo, Shared and Structure files; 42 literal `Plural` reads; D160's seven `…One` keys and
  `structure_orphanedPropertyReassigned`, `…ReassignedToTab(s)` folded into forms; the code chooses no text by
  `count == 1` any more. The guard (D94) knows the forms (see D170).
- **The typed redirect (D173).** `IdentityRedirectManager.RedirectToCurrentPageWithStatus(message, type, context)`;
  the untyped overloads documented, not obsolete.
- **Found and fixed by the phase's `/audit changed`** (a unit reviewer of the mechanism, one of the converted
  sentences and the redirect, a fresh diff reviewer; each fix's check seen failing with its fix taken out):
  - **ZA-320 (Low)** `_zero` was also "a count of 0 in any language", so a Latvian "No items" (`_zero`) showed for
    10–20, 30, …: `_zero` is CLDR's zero only. Tests: `PluralTests` (English 0 is other beside a `_zero`, Arabic 0
    takes it), the guard's synthetic files (an English `_zero` is refused).
  - **ZA-321** pt-AO and pt-MZ taking `pt`'s rule, not `pt_PT`'s: dropped. CLDR 49's parent locales for plurals are
    empty (`<parentLocales component="… plurals">`), so plural rules inherit by truncation, as the code does.
  - **ZA-322 (Low)** the guard did not see a text chosen by `count == 1`, and the content type editor still chose
    "to a tab"/"to tabs" that way: one sentence with a counted phrase (`structure_reassignedTabs`), and the guard's
    `CountChoice` check (seen failing on a `places.Count == 1 ?` put back).
  - **ZA-323 (Low)** the guard let one sentence's forms sit in Core's and Components' files (Core alone would lose
    one): a key's English forms are in one file. Test: the guard's synthetic files.
  - **ZA-324 (Low)** wrong numbers in `PluralCategory`'s docs and AdminUI.md (Russian's many is 5–20, not 5–21;
    Czech's few is 2–4 only; Latvian's zero is 0, 10–20, 30, …).
  - **ZA-325 (Low)** the Core package declared MIT only while it ships Unicode-3.0 data: `MIT AND Unicode-3.0`
    (NuGet accepts it, no warning; the nuspec checked).
  - **ZA-326 (Low)** six `_one` forms that leave the number out told translators "one item", though CLDR's one is
    also 21, 31 (Russian) and 0 (French): their comments say to write `{0}` there.
  - **ZA-327 (Low)** two count sentences missed: `seo_checksTimedOut` ("{0:0} minutes", now `Plural` on the whole
    minutes) and the second count of `contextMenus_recycleBinItemsPartlyDeleted` ("{1} failed", now the phrase
    `contextMenus_recycleBinItemsFailed`). Tests: the guard; `PluralTests`.
  - **ZA-328 (Low)** nothing done, still told as done (older than 10j, in hunks it converted): a green "0 Media
    Saved" beside the upload errors, and "Partially completed: Deleted 0 items, 3 failed.": no success toast when no
    file saved, and an error when no item was deleted. Verified by reading and the build: the upload editor and the
    recycle-bin menu have no component test harness.
  - **ZA-329 (Low)** docs and strings: two English `_one` forms the SEO editor never shows (it warns above 60 and 160
    characters) removed; the docs' promise that a pre-forms translation of the key keeps working, which renumbered
    placeholders break, reworded (the key is formatted as the forms are); `StringLengthAttribute`'s doc comment
    quoted the old sentence.
- **Proposals:** ZP-032 (a warning when a site's translation has a form its language does not have), ZP-033 (the
  role-delete refusal names only the counts that are not 0). A site's own localiser taking part in `Plural`, raised
  by two reviewers, was built into D170 (`IPluralStringLocalizer`).
- **Verification:** Release build 0 warnings; full suite 1676 (all pass, none skipped; 1621 before, 55 new) on
  SQLite, PostgreSQL, SQL Server LocalDB and Redis; template smoke test passes; the evaluator gives CLDR's answer for
  all 2,865 of the file's samples; six mutations (a plural key read with the indexer, an argument too many, the
  neutral files chosen by the asked culture's rule, `_other` skipped, ranges matching fractions, the typed redirect
  dropping its type) and the `count == 1` choice each failed a test. Not done: a browser walk (no layout changed;
  wording and one notification's severity), a translated site in a browser.
- **For the merge with 10i:** the guard now refuses an English "(s)", a text chosen by `count == 1` and a count
  sentence read with the indexer; ZA-270's "Show {n} more ({m} not shown)" is a count sentence: `Plural` by `{n}` with
  "{m} not shown" a counted phrase. This phase's `.resx` edits: Core's Audit, Content, Installer, Media, Membership,
  Seo; Components' ContextMenus, Editors, Seo (`seo_checksTimedOut` only), Shared, Structure; and the test site's
  `ContextMenus.en.resx`, `ContextMenus.pl.resx`.
- **Release notes (D18):**
  - Count sentences have plural forms (`_one`, `_few`, `_many`, `_other`, …) read with `L.Plural(key, count, …)`; a
    site that overrode one of the renamed keys (`contextMenus_*One`, `contextMenus_recycleBinItemsDeleted`, the "(s)"
    texts, `structure_orphanedProperties*`) writes the form keys instead (the 10h keys were never in a release). A
    translation's placeholders for those sentences follow the forms' numbering: the count is `{0}`.
  - New public: `PluralCategory`, `IPluralRules`, `CldrPluralRules`, `IPluralStringLocalizer`,
    `ZauberTextPluralExtensions`, the typed `RedirectToCurrentPageWithStatus`. ZauberCMS.Core's licence is
    `MIT AND Unicode-3.0` (the CLDR data).
  - English wording for a count of one ("1 folder … was kept", "Passwords must be at least 1 character."); a failed
    media upload shows no "0 Media Saved", and a recycle-bin purge that deleted nothing is an error.

#### Phase 10l — plural-form warning and the role-delete sentence — DONE (2026-11-28)
Phase 10j's two proposals (both "Needs: nothing"; owner: decide Umbraco's way), on branch `phase-10l` in parallel
with 10i and 10k. ZP-032 (D190) and ZP-033 (D191).
- **The warning (D190, ZP-032).** When `AssemblyTextLayer` reads a culture's `ZauberText` files of one assembly, a
  key that ends in a form of a category the language does not have (`ContextMenus.fr.resx` with `…_few`) is logged
  as never shown, with the key, the resource, the assembly, the culture and the language's forms (category
  `ZauberCMS.Core.Localization.ZauberTextCatalog`, as D162); the files with no culture by English's forms. The forms
  come from the registered rules: `IPluralRules.GetCategories(culture)`, a new default interface member (every
  category, so rules that do not say warn about nothing), which `CldrPluralRules` implements with CLDR's; rules whose
  `GetCategories` throws leave the file read, unchecked, with a warning. `ZauberTextCatalog.FromAssemblies` takes the
  rules (the bootstrap passes the registered `IPluralRules`).
- **The role-delete sentence (D191, ZP-033).** `membership_roleRestrictsPages` and `membership_roleRestrictsMedia`
  (new, `_one` and `_other`) for one kind, `membership_roleRestrictsContent` (`_other` only now: two or more) for both;
  `MembershipService.DeleteRoleAsync` chooses by which count is 0. "Editors restricts 1 page and 0 media items …" is
  "Editors restricts one page to its members; deleting it would open that page to everyone. …".
- **Found and fixed while building:** **ZA-340 (Low)** a culture's text table could be read twice by two first
  lookups at once (`ConcurrentDictionary.GetOrAdd` runs its factory for each caller in a race), so D162's and the
  repeated-key warnings could be logged twice and the catalog's "each table is read once" did not hold: a `Lazy`
  per table. Verified by reading; a race is not a deterministic test.
- **Tests:** `PluralTests.ZP032_…` (three: the test site's new `ContextMenus.fr.resx` `_few` and `TestPlugin.resx`
  `_two`, each logged once over repeated lookups in four cultures, naming the key, file, assembly, culture and forms,
  French's own forms read as before; ZauberCMS's own files in nine languages log nothing; through DI the registered
  rules decide, rules that do not say log nothing, rules that throw leave the text read);
  `PluralTests.D170_ZauberCMS_s_own_count_sentences_…` (the three sentences and their forms);
  `SectionAccessTests.ZA202_…` (pages only) and `ZP033_…` (media only, then both), on SQLite, PostgreSQL and SQL
  Server. `ZauberTextTests.ZA300_…` counts its own warning only, as the test site now has two forms that warn.
- **Verification:** Release build 0 warnings; full suite 1682 (all pass, none skipped; 1676 before, 6 new) on
  SQLite, PostgreSQL, SQL Server LocalDB and Redis; template smoke test passes (the text registration is start-up); three mutations (no warning, the files with no
  culture judged by the asked culture's rules, CLDR's rules in place of the registered ones) each failed a
  `ZP032_…` test. Not done: a browser walk (the refusal is a notification's text; no layout changed).
- **For the merge with 10i and 10k:** `.resx` edits: Core's `Membership.resx` only (the three `roleRestricts…`
  keys, in place), and the test site's `TestPlugin.resx` (appended) and new `ContextMenus.fr.resx`.
- **Release notes (D18):**
  - A translation's plural form its language does not have (a French `_few`) is logged as a warning when its file is
    read; the text was never shown before either.
  - New public: `IPluralRules.GetCategories(culture)` (a default interface member: a site's rules compile as they
    are) and `CldrPluralRules.GetCategories`.
  - The role-delete refusal names what the role restricts (pages, media or both). A site that overrode
    `membership_roleRestrictsContent_one` (10j's key, never in a release) writes `membership_roleRestrictsPages_*` or
    `membership_roleRestrictsMedia_*` instead.

#### Phase 10k — each back-office user's admin language — DONE (2026-11-28)
ZP-010 adopted: the owner, asked directly, answered "Build it, Umbraco-style" (D180). Built on branch `phase-10k`
from `65af181`, beside 10i and 10j; decided the Umbraco way and recorded as D180–D185.
- **Storage (D180).** The choice is a culture name in the user's `ExtendedData` (`AdminLanguage`;
  `AdminCulture.GetAdminLanguage`/`SetAdminLanguage`): no migration. None stored = "Default (…)" =
  `Zauber:AdminDefaultLanguage`. `IMembershipService.ChangeAdminLanguageAsync` (+ `ChangeAdminLanguageParameters`)
  changes it alone for "Your account"; the user's page saves it with the user.
- **The list (D181).** `IAdminLanguageService` (Core, `Languages`, scoped, replaceable; default
  `AdminLanguageService`): the default, ZauberCMS's English and every culture a scanned assembly has `ZauberText`
  satellites for (`ZauberTextCatalog.Cultures`, found once per server from the folders beside the assemblies), by
  native name; a parent of the default is not listed apart; an unlisted stored choice gives the default.
- **Applied (D182).** `CultureMiddleware` (admin requests) and `AdminCultureCircuitHandler` (once per circuit; a
  circuit whose user is not known yet asks again) ask `GetLanguageAsync(user)`, which reads the choice through the
  cache (`User-AdminLanguage-<id>`, `User` prefix): one cache lookup per admin load. The culture and the UI culture
  both follow it. A change shows at the next full load: "Your account" reloads after saving, the user page after you
  save your own; nobody is signed out.
- **Who (D183).** Your own in "Your account" (the signed-in account only); another user's on their page, inside the
  form that `CanEditUserAsync` guards before each save (D68). `SectionLayout` sets no culture (ZA-308), unchanged.
- **Not affected (D184):** the front end, the account pages, the installer, emails (the sender's culture; the one
  admin email, the change-email link, is sent by its recipient). **Plugins (D185):** ship `ZauberText`
  translations, nothing else.
- **UI.** `Admin/UsersSection/AdminLanguagePicker.razor` (the list, bound to a `User`) and `YourAdminLanguage.razor`
  (the "Your account" section with its own Save, disabled until another language is picked), keys appended to
  `Users.resx` (`users_adminLanguage*`, `users_saveAdminLanguage`) and Core's `Membership.resx`
  (`membership_adminLanguageNotListed`).
- **Found and fixed while building:** **ZA-330 (Medium)** `SaveUserAsync` and `CreateUpdateUserAsync` replaced the
  security stamp on every save that did not refresh the caller's sign-in, so saving your own user page signed you
  out at the next stamp check (five minutes for requests, ten for an open admin tab), and any save of another
  user's page signed them out: the stamp is replaced only when another user's roles change (a new name or address
  replaces it through `UserManager`, as before). Test: `AdminLanguageTests.ZA330_…` (seen failing without the fix).
- **`/audit changed`** over the phase (a fresh diff reviewer, two unit reviewers: Core, Components; the orchestrator's
  browser walk for the screens). Nothing Critical or High. Found and fixed (each test seen failing with its fix taken
  out, where one could be):
  - **ZA-331 (Medium)** the user page writes back the `ExtendedData` it loaded, so a copy loaded before the newest
    change-email request dropped or reverted the pending address; with ZA-330's kept stamp, the older link (to an
    address the user replaced, mistyped say) would then have been accepted (D72). The save keeps the stored pending
    change (`MapProfileKeepingAccountState`). Test: `ZA331_…`.
  - **ZA-332 (Low, older than 10k)** `SaveUserAsync`/`CreateUpdateUserAsync` returned success when a save hook or the
    database refused the profile values, and then left the `User` cache (the new language) uncleared: they return
    the failure, and the cache is cleared once `UserManager` has stored the user. Test: `ZA332_…` (a veto on the user
    row, `RecordingUserSaveHook`).
  - **ZA-334 (Low)** the phase's edges: a replaceable `IAdminLanguageService` that throws took the whole user page or
    "Your account" with it (the picker now shows `users_adminLanguagesUnavailable` and logs); "Save language" reloaded
    with nothing changed (disabled until a language is picked); the circuit handler's comment claimed a failed lookup
    is retried (it is the default for that circuit, the service having logged it). Test: `AdminLanguagePickerTests.ZA334_…`.
  - **ZA-335 (Low)** docs and tests: AdminUI.md and D183 said only roles end sessions (a name or address too), the
    interface's namespace, Editors.md and the D72 row still said one admin language, a resource comment; two tests
    did not test what they were named for (the picker's "shows as the default" passes now only when the box shows
    it; the D183 test is named for the check it makes).
  - **Recorded:** **ZA-333 (Low, needs repro)** a single-file publish has no culture folders beside the executable,
    so its list would show no translations (Phase 12).
  - Not changed: the page writes what it shows, so a language picked in "Your account" while the user's page is open
    elsewhere gives way to the page's at its save, as the name would (Umbraco's user editor saves the same way).
    Proposals noted, not numbered (the parallel phases share the ZP range): a stored choice falling back to its
    parent culture before the default; the "Default (…)" caption (done as wording in `users_adminLanguageCaption`).
- **Verification:** Release build 0 warnings; full suite 1669 (all pass, none skipped; 1621 before) on SQLite, PostgreSQL, SQL Server LocalDB and Redis;
  the localisation guard passes; `PublicApiTests` snapshot gains the five new public
  types; template smoke test passes. Browser (dev site on a scratch copy of `app.db`, a temporary French
  `ZauberText` file in `ZauberCMS.Web`, removed before the commit): the "Your account" list showed "Default (English
  (United States))", "English (United States)", "Français"; choosing Français reloaded the admin in French (`lang="fr"`,
  sections translated, Radzen's own French too); a second user (Editor role) still saw English; the administrator set
  that user's language on their page and the user's next sign-in was French; saving the administrator's own page
  with Default reloaded it in English; a user who may not open Users has the list and no "Open your page in Users".
  Not verified in a browser: two servers with Redis (the cache clear is the existing prefix clear), keyboard use of
  the list (Phase 10i), a single-file publish (ZA-333).
- **For the merge with 10i/10j:** `CurrentUserPanel.razor` gains one line before `@if (_mayOpenUsers)`
  (`<ZauberCMS.Components.Admin.UsersSection.YourAdminLanguage/>`) and its header comment names the admin language;
  `UserEditor.razor` gains `<AdminLanguagePicker @ref="_adminLanguage" User="@User"/>` after the own-account caption,
  the field `private AdminLanguagePicker? _adminLanguage;` and an `else if` reload at the end of `Save()`;
  `ZauberTextLocalizer.cs` changes one doc-comment line; `ZauberTextCatalog.cs` only becomes `partial`.
- **Merged onto Phases 10h audit, 10j, 10l and 10i** (made from 65af181). The lines above went in where 10i's
  restructured `CurrentUserPanel` and user page have them (after the password form; after the own-account caption);
  the localiser's doc comment keeps both 10j's plural sentence and the user's language. 10i's rules for the new
  components: the box is named (`aria-label`, D152), and "Your account"'s caption that explains it is now its `aria-describedby`
  as the panel's other captions are (`AdminLanguagePicker.DescribedBy`, new, none by default; test
  `The_box_is_named_and_described_by_the_caption_it_is_given`); the guard tests pass, and the new text has no count
  (10j). 10j's test site translates `ContextMenus` into Polish, so D181 lists `pl` beside `fr` and `fr-CA` there (the
  D181 test's lists say so). Full suite after the merge 1781 (all pass, none skipped) on SQLite, PostgreSQL,
  SQL Server LocalDB and Redis (1669 on its own branch); Release build 0 warnings; template smoke test passes.
- **Release notes (D18):**
  - Each back-office user can choose the admin's language in "Your account", and an administrator on the user's page;
    `Zauber:AdminDefaultLanguage` is now the language of whoever has not chosen (and of the installer). The admin's
    culture (dates, numbers) follows the choice too.
  - `IMembershipService` gains `ChangeAdminLanguageAsync`: a site's own implementation or decorator must add it.
  - New: `IAdminLanguageService`/`AdminLanguageService` (replaceable; a site whose `IStringLocalizer<ZauberText>` is
    its own overrides `TranslatedCultures` or registers its own service), `ChangeAdminLanguageParameters`,
    `Constants.ExtendedDataKeys.AdminLanguage` (a site that kept its own value under `AdminLanguage` in a user's
    `ExtendedData` must rename it), `AdminCulture.GetAdminLanguage`/`SetAdminLanguage`/`Apply(CultureInfo)`, the
    `AdminLanguagePicker` and `YourAdminLanguage` components.
  - A language pack's or site's `ZauberText` translations now appear in every user's list (after a restart).
  - Saving a user (the user page, `SaveUserAsync`, `CreateUpdateUserAsync`) no longer ends that user's sessions
    unless their roles, name or address change (ZA-330); emailed links (reset, confirmation, change of address) are
    no longer voided by such a save. Code that relied on a save to sign someone out calls
    `UserManager.UpdateSecurityStampAsync`. The save keeps a pending address change as stored (ZA-331), and returns
    the failure when a save hook refuses the profile values (ZA-332; it reported success).

#### Phase 10m — admin UX fixes — DONE (2026-11-28)
The Phase 10i audit's admin UX findings, three of its proposals and two findings Phase 10o handed over (ZA-372,
ZA-378), decided the Umbraco way (D200–D209). Built on branch `phase-10m` from `16d98f3`, beside 10n–10q.
- **ZA-316 (Medium), D200.** Typing in the Add Property or element-type chooser's search added the first match
  (Radzen's list box chose on its type-ahead). `ItemChooser<TItem>` (`Shared`, new, public): a search box over a list
  of buttons; typing filters (anywhere in the name), a status line says how many match, a click or Enter/Space on an
  item chooses it. `ListContentTypeProperties` and `ListContentTypes` (its list mode) use it; their search boxes are
  "Search property editors" / "Search content types".
- **ZA-317 (Medium), D201, D202.** No question before unsaved changes were dropped. `UnsavedChangesGuard` (`Shared`,
  new, public: a `NavigationLock` for navigations inside the admin, its script for the browser's question and for a
  field typed in and not yet left), `IUnsavedChangesPrompt` / `UnsavedChangesPrompt` (new, public, scoped,
  replaceable; Radzen's confirm "Discard changes?" / "Discard changes" / "Stay", one question shared by the guards
  that ask together), `BlazoredModalInstance.RequestCloseAsync()` (new: the close button, Escape and a click beside
  the panel use it; so does the block panel's Cancel), `TreeState.OnNavigationKept` (new: the content and media trees
  select the page still shown after Stay). `ContentEditor` remembers what it loaded and saved
  (`ContentChangeTracker`, internal) and counts its scope's block edits; `UpdateMediaForm` compares its fields and
  loads its item once per item. Escape in a text field still belongs to the field (D154).
- **ZA-372 (Medium, from Phase 10o), D202.** A tree action (Copy, Move, Sort, Culture and domains, Public access) or
  another person's save reloaded the open page and dropped its unsaved edits (field edits without a word). With
  unsaved changes the editor now shows what is stored with its changes on top (`ContentChangeTracker.Rebase`), keeps
  its block edits, and says so when something stored changed; a save keeps the move and replaces the fields both
  changed. Clear Changes and restoring a version ask "Discard changes?" first (`ContentVersions.ConfirmRestoreAsync`,
  new parameter) and then reload.
- **ZA-378 (Low, from Phase 10o).** The content tree's Delete raised the change event after the service had, so every
  tree in every admin reloaded twice per recycle: the menu raises none (`DeleteContentContextMenu` loses its
  `IMembershipService` and `AppState` constructor parameters).
- **ZA-319 (Low), D203, D204.** "Create Folder" at the media root is a plain button (its split part opened an empty
  menu); `SaveLanguageDictionaryAsync` refuses a key another item has, in any case and with spaces round it
  (`languages_dictionaryKeyExists`), saves keys trimmed, and the dictionary panel stays open when refused; the dark
  theme is kept in the `ZauberAdminTheme` cookie (Radzen's `CookieThemeService`, started in `SectionLayout`) and
  `App.razor` applies it before the page is drawn (`AdminTheme`, new, public); the media delete questions name the
  item ("Move red.png to the recycle bin?"). The block list's delete question is 10n's (ZA-318).
- **ZA-311 (Low), D205.** The colour pickers take `ShowArrow="false"` (no nested button); `BaseTree.razor.js` takes
  `aria-hidden="false"` off the open nodes' presentational wrapper. Radzen 13.4 (the newest, .NET 10 too) renders
  the same markup, so the package stays.
- **ZA-333 (Low), D206.** Reproduced: a single-file publish of the dev site (a temporary French `ZauberText` file)
  failed to build (the single-file analyser's IL3000 on `Assembly.Location`, warnings being errors); built with
  warnings allowed it bundled `fr/ZauberCMS.Web.resources.dll` into the executable and the user page's admin
  languages were the default and English only. `AssemblyTextLayer.SatelliteCultures` probes the runtime for an
  assembly without a `Location` (890 cultures, 20–40 ms per assembly, once per process); the same publish now builds
  and lists Français.
- **ZP-022, D207** (panel titles), **ZP-024, D208** (browser titles; the content page's follows a rename), **ZP-026,
  D209** (a single picker replaces, a full one says so, a maximum of 0 is none; `PickerLimit`, internal) adopted and
  built.
- **Seen in the browser while building and fixed before the commit** (the new code's own): after Stay the tree kept
  the node clicked selected, and selecting the page's node again went to its own address and asked a second time
  (`TreeState.OnNavigationKept`; a navigation to the address shown does not ask); a property not named yet had the
  settings title "Settings:" (now "Edit Settings").
- **`doublecheck` and `/audit changed`** over the phase (a fresh diff reviewer, then two unit reviewers: Components;
  Core, start-up and tests; the orchestrator's scripted browser walk). Nothing Critical or High. Fixed: the trees'
  remembered node went stale after a navigation elsewhere (Medium); the dictionary check missed keys beyond ASCII on
  SQLite and keys with spaces round them; the browser asked a second time after "Discard changes" and a page load
  (the guard's script asks the browser's question now, not `NavigationLock`'s); the default prompt was internal (now
  public, Standards §1); "Nothing matches" showed before anything was typed; a picker maximum of 0 disabled the
  picker; a search box counted as typing; a refused dictionary save closed its panel and dropped what was typed
  (Medium, new with D203); Clear Changes and a restore laid the unsaved edits over their result, Clear Changes leaving
  new blocks' ids behind (Medium); the guard compared a relative address with the absolute one; a save forgot the
  tree's node; the media form counted as changed while it loaded; the content page's title kept the old name after a
  rename; the tests of the shared question, the no-file branch and a key stored with spaces. **Recorded:** ZA-350
  (Low, Phase 12) Radzen's own markup still flagged by axe outside the trees and colour pickers (its HTML editor's
  toolbar: unnamed disabled buttons and colour pickers; the profile menu's `role="presentation"` with a `tabindex`);
  ZA-351 (Low, Phase 12) binning the media item open in its editor asks "Discard changes?" as its page leaves, and
  Stay leaves a form that cannot save. Proposals ZP-040 (the question in the content type, user, role and settings
  editors too) and ZP-041 (dictionary keys looked up in any case). Not changed: a field changed both here and
  elsewhere is replaced by this editor's save after the notice (D202, last save wins as in Umbraco); an open block
  panel's edit is still not kept when its page, with no other changes, is reloaded by a change elsewhere (its save
  says so, BlockListEditor.md §6).
- **Tests:** `ItemChooserTests`, `UnsavedChangesTests` (panel close, Escape, Stay, Discard, a save, a page
  navigation, one question for a page and a panel, the address shown, the default prompt's shared question),
  `ContentChangeTrackerTests` (incl. ZA-372's rebase), `PickerLimitTests`, `AdminDefectsTests`,
  `LanguageDictionaryTests` (SQLite, PostgreSQL, SQL Server), `SingleFileCulturesTests`, `DeleteContentMenuTests`
  (ZA-378: one change event); a small `InteractiveRenderer` in the component tests raises events (clicks, typing).
- **Verification:** Release build 0 warnings; full suite 1849 (all pass, none skipped; 1781 before) on SQLite,
  PostgreSQL, SQL Server LocalDB and Redis; the localisation and accessibility guards pass; `PublicApiTests`
  snapshot gains five public types; the template smoke test passes; pattern counts on the added lines: no
  sync-over-async, `async void`, markup, raw SQL, local time or regex in product code; every new subscription is
  removed in `Dispose`; one suppression (`IL3000`, with its reason) and one in a test (`BL0006`, the test renderer).
- **Browser** (dev site on port 5420 on a scratch copy of `app.db`, the installer run there; an isolated headless
  Chromium driven by scripts, the shared browser being in use by the other parts): Add Property, typing "N" then
  "Numeric" kept the panel open (13, then 1 match, said in the status), Tab + Enter added the editor; the block
  chooser the same; a page with a changed field asked before a tree click and Back, Stay kept the edits and the
  tree's selection, Discard left without saving, a reload got the browser's question, typing without leaving the
  field then Back asked; a block panel asked on its close button, Escape (from a button), a click beside it and its
  Cancel, not on Escape in its text field nor when unchanged, and Stay put the focus back on the close button; a
  block saved into the page made leaving the page ask; the media form asked, a save cleared it; a tree Copy kept the
  edited name with no notice; with two browsers, A's unsaved name survived B's save of the heading, A was told, and
  A's save stored both; restoring a version with an unsaved edit asked and Stay kept it; titles "About - Content",
  "Home page - Content" right after a rename, "red.png - Media", "Pictures - Media", "Blog Post - Structure",
  "Editors - Users", "Admin10m - Users"; panel titles "Edit block: Block three", "Add block", "Edit Settings"
  (unnamed), "Add Tab", "Edit tab: Content"; the media root showed one "Create Folder" button, a folder the split
  button; delete questions named "blue.png" and "Pictures"; the dark theme survived a reload (the served page linked
  `material-dark-base.css`, the toggle pressed) and light again wrote `material`; a media picker of one showed
  "Replace Media" and replaced red with blue, one of two disabled "Add Media" at two with its caption; axe: no
  `aria-required-children` on the trees, no `nested-interactive` on the colour picker, none on the choosers. The
  single-file publish, before and after. Not verified in a browser: the role page's panels (the same code as
  Structure's), Clear Changes (no draft in the sample), a screen reader.
- **For the merge:** shared files edited beyond this part's own: `ContentEditor.razor` (the guard line inside the
  `EditForm`, `ConfirmRestoreAsync` on `ContentVersions`, Cancel, Clear Changes' first lines, `HandleContentChanged`'s
  body, `RememberSavedValues` calls, members at the end), `ContentVersions.razor` (a parameter, three lines in
  `RestoreToVersion`), `EditContent.razor` (title, the saved-event subscription), `UpdateMediaForm.razor` (the guard,
  the page title, the load-once check and the saved values; `UpdateMedia.razor` untouched),
  `BlockListEditorProperty.razor` (the title argument of `OpenSidePanel` only), `ContentTypeEditor.razor` and
  `RoleEditor.razor` (page title, two panel-title arguments), `UserEditor.razor`, `Folder.razor` (page titles),
  `SaveLanguageDictionary.razor` (`Save`), `DeleteContentContextMenu.cs`, `BlazoredModalInstance.razor(.cs)`,
  `SectionLayout.razor` (one inject), `App.razor`, `AdminUiStartup.cs`, `ContentSectionTree.razor`,
  `MediaSectionTree.razor`, `TreeState.cs`, `BaseTree.razor.js`, the pickers, `ColourPickerProperty.razor`,
  `EditorNotePropertySettings.razor`, `DeleteMediaContextMenu.cs`, `CreateMediaButtons.razor`, `LanguageService.cs`,
  `ZauberTextCatalog.Cultures.cs`; `.resx` keys appended at the end of Shared, Editors, Structure, Users, Content,
  Media and Core's Languages, values changed in place for `editors_editBlock`, `structure_updateTab`,
  `users_updateTab`, `content_createAndUpdateContent`, `content_changedElsewhere(Detail)`, the two media delete
  questions and the two chooser search labels; `PublicTypes.txt` gains five lines; the test
  `ContentAndMediaTests.Both_parts_of_the_create_media_split_button_have_a_name` renders inside a folder.
- **Merged after Phases 10o, 10q, 10p and 10n** (cherry-picked onto `rework-2026`): conflicts in the docs, four
  `.resx` files and `PublicTypes.txt` (both sides kept), and in `ContentEditor.razor`, `EditContent.razor` and
  `SaveLanguageDictionary.razor`. The content editor has 10p's field messages and summary and 10m's
  `UnsavedChangesGuard` in its form; a change elsewhere keeps the unsaved edits (ZA-372) and reloads with 10o's
  `afterChange` (no "unable to load" for a page deleted for good, ZA-373). `EditContent` keeps 10o's delete and
  change handlers and 10m's title on save, all three unsubscribed. The duplicate dictionary key (ZA-319) is keyed
  to `Key` (D230), so the panel shows it under the Key box through 10p's path (the test checks the field). The
  Actions menu's Delete is the tree's `DeleteContentContextMenu`, so it raises the change event once too (ZA-378).
  The bookkeeping counts all five parts: 8 open findings, seven open proposals, next free IDs ZA-400 and ZP-090.
  Release build 0 warnings; full suite 2039 (all pass, none skipped) on SQLite, PostgreSQL, SQL Server
  LocalDB and Redis; template smoke test passes. In the browser (a scratch copy of the sample database): the About page is titled "About - Content", has the Actions menu, shows the name's message, the summary and the focus after a save with the name cleared, and asks "Discard changes?" when another page is clicked in the tree.
- **Release notes (D18):**
  - The admin asks "Discard changes?" before an edited page, media item or block panel is left or closed, and the
    browser asks on a reload. New public API: `UnsavedChangesGuard` (put it in a plugin's editor),
    `IUnsavedChangesPrompt` and `UnsavedChangesPrompt` (replaceable), `BlazoredModalInstance.RequestCloseAsync()`,
    `TreeState.OnNavigationKept` / `NavigationKept()`, `ContentVersions.ConfirmRestoreAsync`. A panel's close button,
    Escape and a click beside it now go through `RequestCloseAsync`.
  - A page changed elsewhere while it has unsaved edits keeps them, on top of what is stored, instead of reloading
    them away; Clear Changes and restoring a version ask first.
  - Breaking: `DeleteContentContextMenu`'s constructor no longer takes `IMembershipService` and `AppState` (a
    subclass passes the remaining four); the menu no longer raises `NotifyContentChanged` (the service raises the
    content events once).
  - New: `ItemChooser<TItem>` (the Add Property and element-type choosers no longer choose while you type),
    `AdminTheme` (the dark theme is kept in the `ZauberAdminTheme` cookie).
  - A dictionary key another item already has, in any case or with spaces round it, is refused by
    `SaveLanguageDictionaryAsync`, and keys are saved trimmed. A site that already has two items with one key renames
    one before either saves again.
  - A content or media picker whose maximum is 1 replaces its item; a full one disables its add button; a maximum of
    0 is no limit.
  - Side panel and browser titles name the item. Text changed: `editors_editBlock` ("Edit block: {0}"),
    `structure_updateTab` / `users_updateTab` ("Edit tab: {0}"), `content_createAndUpdateContent` ("Create content"),
    `contextMenus_moveFolderToRecycleBinConfirm` / `contextMenus_moveMediaToRecycleBinConfirm` (now name the item,
    `{0}`), `content_changedElsewhereDetail`, `structure_selectProperty` / `editorDialogs_selectContentType` (the
    search boxes' names): a translation of these keys should take the new `{0}` and wording.
  - A single-file publish lists the admin languages of its translations, and a project that references ZauberCMS's
    source can publish single-file with warnings as errors.

#### Phase 10n — Block List: keyboard access and block labels — DONE (2026-11-28)
ZA-318 (the Phase 10i audit's accessibility leftovers, all of it) and ZP-025 (block labels; the owner, asked
directly, chose to build it Umbraco-style). Built on branch `phase-10n` from `16d98f3`, beside 10m, 10o, 10p and 10q;
decided the Umbraco way and recorded as D210–D216.
- **Block List by keyboard (D210, D211; ZA-318 (1), (3)).** `BlockListDropZone` is a `<button>` ("Add a block before
  {label}", its + shown on focus as on hover; still the drop target); `BlockListItem` gains "Move {label} up/down"
  (`OnMoveUp`, `OnMoveDown`, `Count`, offered only when the list handles them), is a `role="group"` named by its label,
  shows the label above its preview and "Unpublished" in words (its Edit button `aria-describedby` it). After a move
  the focus stays on the pressed button (the other at an end), after a delete it goes to the next block's Edit, else
  the previous one's, else "Add New Block"; a visually hidden `role="status"` region says what happened. The guard
  test's exemption for the drop zone is removed.
- **Block labels (D212–D215; ZP-025).** `ContentType.BlockLabel` (migration `AddContentTypeBlockLabel` on the three
  providers; `MapTo`, export and import carry it), set in Structure > the element type > System tab > "Block label".
  `{{alias}}` (ignoring case, compositions included, by the property's id), `{{$index}}`, `{{$position}}`; values as
  plain text (`BlockLabelText`), cut at 150 characters; a template whose values are all empty falls back to the
  block's name. `IBlockLabelService`/`BlockLabelService` (scoped, replaceable; `GetBlockLabelParameters`) and the
  discovered `IBlockLabelValueFormatter` (`BlockLabelValueContext`; ZauberCMS's for the content, media and date
  pickers). The element-type chooser is unchanged (D215).
- **The rest of ZA-318 (D216).** (2) the focus after a tree's context-menu action (`BaseTree.razor.js`
  `focusTreeIfLost`, waiting while Radzen's confirm closes) and after a removal in `PickerItem`, `ListEditor`,
  `TagEditor`, `SortableList`, `MultipleMediaUpload` and the property rows (`RemovalFocus`, `admin-accessibility.js`,
  `data-zauber-remove`/`-list`/`-list-add`); (3) property rows named with the property's name (`PropertyEditor`, the
  content type and role pages); (4) the Open Graph picker and the navigation editor's tree tied to their field;
  (5) `TailwindAlert`'s kind as hidden text; (6) Radzen's select-all box named (`SelectAllText`, copied by the script);
  (7) a tree whose top level is rebuilt is a new `RadzenTree`, and its items (a folder's too) are selected by type and
  id; (8) the editor card's text `--rz-on-base`.
- **Found by its `/audit changed`** (a fresh diff reviewer, a Core and a Components unit reviewer, the browser walk)
  and fixed, each with a test seen failing without its fix where one could be:
  - **ZA-362 (High, this phase's own)** selecting a tree's items by id made Radzen select the new node of the chosen
    item at a reload and at the tree's first render and raise `Change`, which the sections take as a click: a save
    anywhere would have opened the last item clicked in the tree, even over another open page. `BaseTree` passes on
    no change to the item already chosen (a click on the selected node raises none: Radzen's `SelectItem`). Test:
    `TreeSelectionTests.ZA318_selecting_the_reloaded_copy_…`.
  - **ZA-363 (Medium, this phase's own)** the list wrote its labels before its value: a save in that moment saved the
    old order, or a removed block. The value is changed first. **ZA-364 (Medium)** every change re-wrote every label,
    and a label naming a composition's property read the compositions from the database for each block: the
    compositions are cached (`ContentType` prefix) and a move re-writes only the labels that show a place.
  - **ZA-365 (Low)** a formatter whose constructor threw, or one with no alias, stopped every label: each is built on
    its own and left out with a warning; of two of a site's own for one editor the first is used, with a warning (as
    `INestedContentReferenceProvider`). Test: `UnbuildableFormatter`.
  - **ZA-366 (Low)** the removal focus looked once, while a Radzen confirm still had it (a tag's "Remove?"), and a
    tag's remove button had no id to be found again by; it waits now, the tag button has an id, and AdminUI.md says
    a plugin's list calls `window.zauberRemovalFocus.remember()`/`.restore()`.
  - **ZA-367 (Low)** label text: any `<…>` was taken for a tag ("x < 5 and y > 3" lost words), a soft hyphen became a
    space, a time-only date picker showed a date, a value saved under a property's old alias was not found. Tests in
    `BlockLabelTests`.
  - **ZA-368 (Low)** `BlockListItem` offered move buttons to a caller that handles no moves, and its icons were a fixed
    slate (2.2:1 in the dark theme): the theme's text colour on a published block.
  - **Recorded for Phase 12:** **ZA-360 (Low)** after choosing a type in the element-type (or content-type) chooser the
    side panel swaps its content and the focus falls to the page until the next Tab (`ContentEditor.razor`, 10m's in
    this round); **ZA-361 (Low)** an imported content type's name, description or block label over its column's length
    fails the save on SQL Server and PostgreSQL instead of being refused with a message; **ZA-369 (Low, older)** a
    section tree keeps the item clicked last selected when a page is reached by Back or a link (a click on it then does
    nothing), and a page's "Save & Publish" navigates to its own address, adding a history entry.
- **Verification:** Release build 0 warnings; full suite 1819 (all pass, none skipped) on SQLite, PostgreSQL, SQL
  Server LocalDB and Redis (1813 with the first build); `BlockLabelTests` on the three databases; the localisation and
  accessibility guards pass; `PublicApiTests` gains the nine new Core types; template smoke test passes. Browser (dev
  site on a scratch copy of `app.db`, port 5430, keyboard only where it applies): the Block label field saved and
  kept; Home's FAQ blocks named "Q: Opening hours? #2"; Tab to "Add a block before …" (visible focus), Enter opened the
  chooser, Escape gave the focus back, a block added there; "Move … down" kept the focus on the moved block and the
  status read "… moved to position 2 of 5", at the end the focus moved to "Move … up", the order kept after Save &
  Publish and a reload; a delete put the focus on the next block's Edit ("… removed"); dragging still sorts; a media
  item and a page deleted from their trees' menus by Shift+F10 left the focus on the tree; saving a nested media item
  and a nested page kept them selected, and saving a page or media item opened without the tree stayed on it
  (ZA-362); a move or a delete, then an immediate save and reload, kept the order (ZA-363); property rows, the Open Graph group, the SEO results' kind, the select-all
  names and the dark-theme card checked. Not verified in a browser: a screen reader itself (the names and the status
  region were read from the accessibility tree), a time-only date label.
- **For the merge with 10m, 10o, 10p, 10q:** shared files, each edit small: `ContentTypeEditor.razor` (an attribute on
  "Add Property", `SelectAllText` on three list boxes, the "Block label" row after the preview image),
  `BlockListEditorProperty.razor` (the `OpenSidePanel` title line untouched, for 10m's panel titles; `LabelOf(index)`
  is there for it), `PropertyEditor.razor`, `RoleEditor.razor` (one attribute), `PickerItem`, `ListEditor`,
  `TagEditor`, `SortableList`, `MultipleMediaUpload`, `SeoProperty`, `NavigationProperty`, `CheckboxListProperty`,
  `BlockListEditorSettings`, `TinyMcePropertySettings`, `NewSitemap`, `TailwindAlert`, `BaseTree.razor`(+`.js`),
  `Modal/BlazoredModal.razor.js` (the opener found again by id), `ZauberCMS/Components/App.razor` (one script line),
  Core's `ContentType`, `ContentTypeExport`, `ContentTypeDbMapping`, `ContentTypeMappingExtensions`,
  `ContentService.ImportExport`, `ZauberSetup` (one registration), `ExtensionManager` (one discovery line), the three
  migration snapshots (a new migration each); keys appended to `Editors.resx`, `Shared.resx`, `Structure.resx`.
- **Merged after Phases 10o, 10q and 10p** (cherry-picked onto `rework-2026`): the migrations and their snapshots
  applied without a conflict (no other part added one), so nothing was regenerated. Conflicts in the docs, the three
  `.resx` files (both sides' keys kept) and `BaseTree.razor`: 10o's tree takes its menus from
  `TreeContextMenuSource` (D220), so the focus going back to the tree after an item has run (D216) follows
  `TreeContextMenuSource.RunAsync`, after a failure too; the page's Actions menu gives the focus back to its own
  button (D224). `ContentTypeEditor`, `PropertyEditor`, `RoleEditor` and `App.razor` merged without a conflict: the
  rows' names (D216) sit beside 10p's field messages. 10q's Image Cropper settings follow the removal-focus rule for
  their crops (`data-zauber-list`, `data-zauber-remove="crop"`, `RemovalFocus`; render test). The bookkeeping counts
  all four parts: 13 open findings, eight open proposals, next free IDs ZA-400 and ZP-090. Release build 0 warnings;
  full suite 1971 (all pass, none skipped) on SQLite, PostgreSQL, SQL Server LocalDB and Redis, the migration
  tests (no model change missing from the migrations, an empty database migrated) on all three providers included;
  template smoke test passes.
- **Release notes (D18):**
  - The Block List is used with the keyboard: move buttons on each block, a button between blocks to add one there,
    the focus kept after a move or a delete, a status message for screen readers; each block is named by its label.
  - Block labels: an element type's "Block label" template (`{{alias}}`, `{{$index}}`, `{{$position}}`) names its
    blocks in the list. New: `ContentType.BlockLabel` (a column: the migration `AddContentTypeBlockLabel` runs at
    start-up), `ContentTypeExport.BlockLabel`, `IBlockLabelService`/`BlockLabelService`, `GetBlockLabelParameters`,
    `IBlockLabelValueFormatter` (discovered; a plugin editor can supply its value's text), `BlockLabelValueContext`,
    `BlockLabelText`, the content, media and date picker formatters.
  - `BlockListItem` gains `Label`, `Count`, `OnMoveUp`, `OnMoveDown`; `BlockListDropZone` gains `Label` and is a
    `<button>` (a site's CSS that targets `div.block-drop-zone` must drop the `div`).
  - Trees select their items by type and id (a reload keeps the open item selected) and pass on no change for the
    item already chosen; a tree whose top level is replaced is rebuilt. A plugin tree's `Expand` that sets
    `args.Children.Selected` keeps it (or-ed with ZauberCMS's).
  - The admin loads `admin-accessibility.js`; `NavigationProperty` gains the cascading `Host`.

#### Phase 10o — an Actions menu on the content and media pages — DONE (2026-11-28)
ZP-021 adopted: the owner, asked directly, answered "build it Umbraco-style". Built on branch `phase-10o` from
`16d98f3`, beside 10m, 10n, 10p and 10q; decided the Umbraco way and recorded as D220–D224.
- **The menu (D220).** `Admin/Shared/EntityActionsMenu.razor` (+ `.razor.js`), public (a component): "Actions" in
  the header of the content editor (right of "Last updated"), the content list view (beside "Edit"), the media item
  page and the media folder page (beside "Create Folder"); parameters `ContentId`, `MediaId`, or `Item` +
  `TreeAlias` + `Section` for a plugin's page; other attributes go on the element round the button. Not in a side
  panel, not for an unsaved item. The items come from `ContextMenus/TreeContextMenuSource.cs` (internal), which
  `BaseTree` now uses too: access (D67), the section's then the tree's items by `SortOrder`, each once,
  `CanShowContextMenu`, the run with ZA-081's handling.
- **Opting out (D221).** `ITreeContextMenu.ShowInActionsMenu` (default interface member, true); the built-in
  `RefreshContentContextMenu` and `RefreshMediaContextMenu` set it false.
- **The stored item (D222).** Read when the menu opens (uncached, unpublished and binned included); a page in the
  content bin is the bin's `TreeBranch` with the bin's items (Restore, Delete); `TreeContextMenuSource.ArgsFor` builds
  Radzen's arguments (reflection on their internal setters, pinned by a test).
- **After an action (D223).** `Admin/Shared/EntityPages.cs` (internal): `EditContent` now leaves for the parent's
  page (live) or the Content section when its page goes to the bin or is deleted (it showed the binned page);
  `UpdateMedia` and `Folder` for the parent folder's page (they went to the Media section). A page in the bin stays
  when another item is binned, a page above it included. A delete by another user says so as the page leaves
  (`content_pageBinnedBy`, `content_pageDeletedBy`); a delete elsewhere costs an open page no read
  (`EntityPages.DeleteConcerns`, with `EditContent` keeping its page's path current on its own changes). The list
  view loads its list again when its page or a child changes.
- **Keyboard and screen reader (D224).** A menu button (`aria-haspopup="menu"`, `aria-expanded`); Enter, Space,
  ArrowDown and ArrowUp open Radzen's context menu below the button with its first item focused; Escape gives the
  focus back; after an action the focus goes back to the button (the page's new one after a reload). Two keys
  appended to `Shared.resx` (`shared_actionsItemNotFound`, `shared_noActions`).
- **Found and fixed while building:**
  - **ZA-370 (Medium, older)** the media page's save wrote back the folder and sort order the page was loaded
    with (`SaveMediaAsync` maps the whole item), so a Move or Sort made after the page was opened, from the tree or
    now from the page's own Actions, was undone silently by the next save. The form takes the stored folder and sort
    order before it saves (`UpdateMediaForm.KeepStoredPlaceAsync`); it edits neither. Test: `ZA370_…`; browser: moved
    a folder from its page's Actions, renamed it on the same page and saved: it stayed in its new folder.
- **Dropped:** ZA-371, taken while building for "the media folder page does not follow deletes"; it does
  (`AppState.NotifyMediaDeleted` raises the change event too), so the delete subscription added for it was taken out
  again (it ran the page's handler twice).
- **Recorded:** **ZA-372 (Medium, older, Phase 12)** an action that notifies a change of the open page (Copy, Move,
  Sort, Culture and domains, Public access; from the tree or the page's Actions) reloads the content editor and
  drops its unsaved field edits without a question (block edits get a warning); it needs the "has changes" state of
  ZA-317 (Phase 10m).
- **`/audit changed`** over the phase (a fresh diff reviewer, a unit reviewer for U10, U11, U14; `doublecheck`
  first). Nothing Critical or High. Found and fixed (each test seen failing with its fix taken out):
  - **ZA-373 (Medium, older)** the recycle bin's Delete (permanent) force-reloaded `/admin`: from a binned page's
    Actions it landed on the section's start instead of the parent (D223), and from the bin's tree it reloaded
    whatever page was open, dropping its edits; the content editor also showed "Unable to load content" for its page
    deleted for good. The reload is gone (the trees refresh from the delete event, the page leaves by itself) and the
    editor's reload after a change says nothing when its page is gone. Test: `ZA373_…`; browser: a binned page's
    Delete opened its parent with no reload and only "Success".
  - **ZA-374 (Medium)** `TreeContextMenuSource` built every discovered item with no guard: a plugin's item whose
    constructor needs a service the site did not register, or whose `[Authorize]` names a policy nobody added, broke
    every content and media page (the Actions menu sits in the page body), not only the tree. Each item is built and
    checked on its own (`ActivatorUtilities` from the scope, as discovery builds them); one that throws is left out
    and logged once per server (a warning naming the type). Test: `TreeContextMenuDiscoveryTests.ZA374_…`.
  - **ZA-375 (Medium)** a delete by another user (of the page, or a page above it) took the page to its parent with
    no word, the event reaching every editor's page: a warning names the page and the user (`content_pageBinnedBy`,
    `content_pageDeletedBy`). Test: `ZA375_…` (the decision); not seen in a browser (needs a second user).
  - **ZA-376 (Low)** a page open from the bin left when a page above it was binned later: the pages binned together
    share one `DateUpdated` (Restore's stamp), now required for the ancestor case (to the millisecond: PostgreSQL keeps
    microseconds). Test: `ZA376_…`.
  - **ZA-377 (Low)** the list view did not show what its own Actions changed (a Sort, a Copy into it, a child moved in):
    it loads its list again on a change of its page or a child (`ContentListView.ListChangedBy`), and `EditContent`
    reloads the header's page on its own changes. Test: `ZA377_…`; browser: a page moved into a list view's page from
    the tree appeared in the open list.
  - **ZA-379 (Low)** the phase's edges: `ShowInActionsMenu` is mapped on the class that lists the interface (a derived
    class's property was ignored; the interface's doc and AdminUI.md say so); the menu's script could be imported twice
    while it loaded (one import task now); every content delete made every open content page read its page (only a
    delete of the page or a page above it does, `DeleteConcerns`); the tests now check that the parent pages are read
    without binned items. Tests: `ZA379_…`, the D223 test.
  - **Recorded:** **ZA-378 (Low, older, Phase 12)** the content tree's Delete raises the change event a second time
    after the service's (media's was fixed as ZA-013); removing it drops two constructor parameters of a public type.
  - ZA-318 (2) is now met for the page's Actions (the focus comes back to the button after a confirm); it stays open
    for the trees' context menus.
- **Verification:** Release build 0 warnings; full suite 1810 (all pass, none skipped; 1781 before) on SQLite, PostgreSQL, SQL Server LocalDB and Redis. New tests:
  `tests/ZauberCMS.Components.Tests/Admin/EntityActionsMenuTests.cs` (the selection and order, the opt-out and
  which built-ins opt out, the built-in items a live page, a binned page and a media folder get against the tree's,
  the run and its failure, the stored item for content, the bin, media and a plugin's item, where a page goes after
  a delete and when it leaves, the audit's fixes, ZA-370, the button's markup) and `TreeContextMenuDiscoveryTests`
  (ZA-374); the list view's render test gains the menu's services.
  Browser (dev site on a scratch copy of `app.db`, port 5440): the content page's button (top right, under the name);
  Enter and ArrowDown open the menu with Create focused, the arrows move, Escape closes it with the focus back on the
  button and `aria-expanded` false; Move from the keyboard opened its panel, the move saved, the breadcrumb showed the
  new place and the focus came back to the (rebuilt) button; Delete's confirm answered No left the focus on the
  button, Yes binned the page and opened its parent; the binned page (from the bin's tree) offered Restore and Delete
  only, and Restore brought it back with Save; a page binned from the tree took the open page to its parent, and a
  binned page stayed open when another page was binned; the list view's button beside "Edit", none in its "Edit"
  panel; the media folder's menu (Create Folder, Move, Upload Media, Sort, Delete), Move and Delete from a media
  item and a folder page (to the parent folder), ZA-370 as above, a folder's list without the item binned from the
  tree; after the audit, ZA-373 and ZA-377 as above. Not verified in a browser: a user other than an administrator
  (the items and the access check are the tree's, D67), a second user's delete (ZA-375), a plugin page using `Item`,
  the dark theme, a screen reader itself (the accessibility tree was checked: a button with `aria-haspopup` and
  `aria-expanded`, Radzen's `menu` and `menuitem`s).
- **For the merge (10m edits the same pages):** `ContentEditor.razor` gains two lines after the "Last updated"
  `RadzenStack`, before `</RadzenRow>`; `ContentListView.razor` wraps its "Edit" button in a `div` with the menu;
  `UpdateMedia.razor` gains two lines before `CreateMediaButtons` and its `HandleMediaDeleted` body goes to the parent
  (`EntityPages`); `Folder.razor` gains two lines before "Edit" and the parent in `HandleMediaChanged`;
  `EditContent.razor` gains two `@using`s, `@implements IDisposable`, two injections, two lines in `OnInitialized`
  and two handlers and `Dispose` at the end; `ContentEditor.razor`'s `RefreshContent` gains an `afterChange` flag
  (its `HandleContentChanged` passes it); `ContentListView.razor` gains `@implements IDisposable` and a handler at the
  end of `@code`; `FinalDeleteContentContextMenu.cs` loses its reload; `UpdateMediaForm.razor`
  gains a call at the top of `Save()` and a method at the end; `BaseTree.razor`'s menu code is replaced by
  `TreeContextMenuSource`; `ITreeContextMenu.cs` and the two Refresh items gain `ShowInActionsMenu`; `Shared.resx`
  two keys and `Content.resx` two keys at the end; the test helper `AdminRenderer` gains `AddActionsMenuServices` and
  `CreateServices`. When
  10m's unsaved-changes guard is in, a delete from the Actions menu navigates away through it (the page's item is in
  the bin by then, so the question is moot there); see ZA-372.
- **Release notes (D18):**
  - The content and media pages have an "Actions" menu with the tree's context menu items for the page's item
    (Create, Copy, Move, Sort, Culture and domains, Public access, SEO checker, Delete; for media Create folder,
    Upload, Move, Sort, Delete; Restore and Delete for a page in the recycle bin). A plugin's `ITreeContextMenu`
    item appears there too; one that should stay in the tree only adds `public bool ShowInActionsMenu => false;`.
  - New: `ITreeContextMenu.ShowInActionsMenu` (a default interface member, so existing items compile unchanged),
    the `EntityActionsMenu` component (a plugin page can show the same menu for its own item).
  - Behaviour: a content or media page whose item goes to the recycle bin (from the tree too) now opens the parent's
    page (the media pages went to the Media section, a content page stayed on the binned page), and says so when
    another user's delete took it; a permanent delete from the content recycle bin no longer reloads the admin
    (ZA-373); the list view follows changes to its page and children; a tree no longer lists an item that names both
    the section and the tree twice; a tree context menu item that cannot be built or whose `[Authorize]` check throws
    is left out and logged instead of breaking the tree (ZA-374); saving the media page keeps the item's current
    folder and sort order (ZA-370).

#### Phase 10p — validation next to the field — DONE (2026-11-28)
ZP-023 adopted: the owner, asked directly, chose to build it Umbraco-style (2026-11-28). Built on branch
`phase-10p` from `16d98f3`, beside 10m, 10n, 10o and 10q; decided the Umbraco way and recorded as D230–D234.
- **Field keys (D230).** Core: `ValidateResult.FieldErrors` (`ValidateFieldError`: `Field`, `Message`),
  `AddFieldError`/`AddError`, `IsValid`, `AllMessages`; `ErrorMessages` keeps the messages of no field, so every
  existing `IValidate<T>` compiles and shows as before. `ResultMessage.Field` (+ a constructor) and
  `AddMessage(message, type, field)` for a service's result. `ValidationFields` (`PropertyValue(id)`,
  `PropertyName(id)`, `DictionaryText(languageId)`) for what has no property of its own;
  `IdentityExtensions.ToResultMessages(errors, passwordField, currentPasswordField)` keys ASP.NET Identity's errors
  by code. Keyed: the built-in validators (a page's, media item's, role's, user's name, a required property, each
  unnamed property, each dictionary text: each under its own box, where one message stood for all), the URL taken,
  the content type alias taken and a property alias used twice, the language (now "Choose a language", it said
  "CultureInfo is null") and the language the site has, a media item without a file ("Choose a file", it said "URL
  cannot be empty"), Identity's user name, address, role name and password errors, "Your account"'s new address,
  current and new password and name. No schema change.
- **The admin (D231, D232).** `ZauberCMS.Components.Shared`: `FormValidation` (one per form; `Add(ValidateResult)`,
  `Add(ResultMessage…)` gives back what no shown field takes, `Add` of a FluentValidation result, `ClearField`,
  `FocusFirstError`, `InputAttributes`), `FieldMessage`, `FormErrorSummary` (+ `.razor.js`, the focus) and
  `FieldErrorCount` (a tab's badge), styled by `wwwroot/css/validation.css` (linked in `App.razor`).
  `ValidateService<T>.CanSave(item, validation)` and `ValidateAsync(item)`; `CanSave(item)` unchanged.
  `DynamicContentProperty.ValidationField` (+ `AriaInvalid`, `ValidationMessageId`), and the text, text area,
  drop-down, numeric and date editors mark their input. Converted: the content page and block panels (name, URL on
  the System tab, each property; the tab with the first message is shown), media, content types (name and alias,
  each property's name, the tab panel), roles, users (name, address, properties, the password and roles panels),
  "Your account" (its three forms), languages, dictionary items, Global Settings (default language, API keys),
  SEO redirects and sitemaps.
- **Not built (D234):** a pattern check per property (Umbraco's regex validation with its message): ZP-070, Phase 12.
- **Found and fixed while building:**
  - **ZA-380 (Low)** a dictionary item whose save the service refused closed its panel as if saved, and the edits
    were gone: the panel stays open with the reasons.
  - **ZA-381 (Low)** a user whose save was refused (a name or address taken, a rule of Identity's) was told only that
    it was not saved: the reasons are under their boxes or in the notification.
  - **ZA-382 (Medium, found in the browser)** a page refused for its URL threw on the next save once the URL was
    corrected, when it had a value never saved before ("This page could not be shown"): the save tracked the
    editor's own value object, which EF then tied to that save's page; it adds a copy now. Test:
    `ContentIntegrityTests.ZA382_…` (seen failing without the fix).
  - The browser walk found three edges of the new parts, fixed: an input kept `aria-invalid` once valid when it had
    no other attribute of its own (`InputAttributes` gives both keys, null when they do not apply); the tab panel's
    name and the content type's had one id (`tabName` now; the content editor's messages take ids of their own,
    for stacked block panels); the System tab had no count.
  - **Recorded:** **ZA-383 (Low, needs repro, Phase 12)** a property added on a tab that came with a composition is
    moved to another tab when the type is saved ("1 orphaned property was reassigned"), older than 10p.
- **`/audit changed`** over the phase (agent K: build, tests, pattern counts; a fresh diff reviewer; two unit
  reviewers: Core, Components). Nothing Critical or High; pattern hits on added lines none a defect. Found and fixed
  (each test seen failing with its fix taken out):
  - **ZA-384 (Medium)** ZA-382 on two more paths: a new page refused (a URL taken) and saved again from its editor
    inserted its content type a second time (the alias lookup tracked it), and a dictionary item refused at a text
    and saved again from its open panel (ZA-380) added the item twice. The lookup reads the alias untracked; the
    dictionary save adds copies. Tests: `ContentIntegrityTests.ZA384_…`, `FieldValidationTests.ZA384_…`.
  - **ZA-385 (Medium, older than 10p)** a required property that comes with a composition was never checked, so a
    page saved with it empty: `ValidateContent` checks the compositions' properties as the page editor shows them.
    Test: `FieldValidationTests.ZA385_…`.
  - **ZA-386 (Low)** the phase's edges: the messages stayed when the page opened another item or reloaded (cleared
    on load); a deleted property's message moved to the summary (cleared with it); a service's message about a
    property on a content type tab not drawn was a notification (`FormValidation.Add(messages, formFields)`, the page
    passes its properties); the property host cleared its message before the page took the new value, so an editor
    was handed its old value once (the order swapped); the focus script's other JS errors reached the form's error
    boundary (logged now; a module loaded after disposal is disposed); the focus could run before a slow page
    marked its inputs (it tries again for half a second); 24 comments named the AdminUI section by half its title;
    the keys table gave roles an alias; the release notes said a message without a field shows as before. Tests:
    `FormValidationTests` (shown twice, a field on a tab not drawn), `FieldValidationTests.Your_accounts_…`.
  - **Recorded:** **ZA-387 (Low, older)** synchronous EF queries on the content, media and language save paths
    (Phase 12). **Proposed:** ZP-071 (one failed-save notification on every form), ZP-072 (Culture and domains: a
    refused domain under its row).
- **Verification:** Release build 0 warnings; full suite 1812 (all pass, none skipped; 1781 before) on SQLite,
  PostgreSQL, SQL Server LocalDB and Redis; the localisation, accessibility and public-API guards pass
  (`PublicTypes.txt` gains six types); template smoke test passes. Tests: `FieldValidationTests` (Core: the result,
  each validator's keys, the services' keys, Identity's codes), `FormValidationTests` (Components: the summary and
  shown fields, a service's messages, the attributes, FluentValidation, the focus request, the tab count, the
  rendered message, summary and property group). Browser (dev site on a scratch copy of `app.db`, port 5450, a
  subagent with Playwright): every converted form shows its messages under the fields with `aria-invalid` and
  `aria-describedby`, the summary counts them, the focus lands on the first field (keyboard included, the right tab
  chosen on the content page, the content type and Global Settings); a property's message clears when its value
  changes; the dark theme's message is about 7:1, the light's about 6.5:1; axe-core 4.10.2 finds nothing on the new
  elements (one older finding on Radzen's list box select-all, ZA-318 (6)). Not verified: a screen reader itself
  (the accessibility tree only), a plugin's own editor (the group marking needs nothing from it).
- **For the merge (shared files outside the new ones):** `ContentEditor.razor` (a cascade and `FormErrorSummary`
  inside the `EditForm`, the name box's attributes and message, `SelectedIndex` on the tabs, a count in each tab's
  template and on the System tab, `ValidationField` on `DynamicContentProperty`, the URL box, `Save()`'s two failure
  branches, three helpers and three fields), `UpdateMediaForm.razor`, `ContentTypeEditor.razor`, `RoleEditor.razor`,
  `UserEditor.razor`, `CurrentUserPanel.razor`, `PropertyEditor.razor`, `DynamicContentProperty.razor`, the dialogs
  `AddEditRedirect`, `NewSitemap`, `SaveLanguageDictionary`, `CreateLanguage`, `AddTab`, `ChangePassword`,
  `UpdateRoles`, `GlobalSettings.razor`, five editors (one or two attributes each), `ZauberCMS/Components/App.razor`
  (one `<link>`), `.resx` keys appended (Shared, Seo, Users, Structure in Components) and renamed in Core (Content,
  Membership, Languages, Media; `seo_completeAllFields` removed).
- **Merged after Phases 10o and 10q** (cherry-picked onto `rework-2026`): conflicts only in the docs (`Roadmap.md`,
  `.audit/`) and `Shared.resx` (both sides' keys kept); the code merged without a conflict, so `ContentEditor.razor`
  and `UpdateMediaForm.razor` keep 10o's Actions menu and page-change handling beside the field messages. 10q's Image
  Cropper settings refused a save with notifications: converted to the field pattern (each message under its crop's
  alias, width or height box, keyed `Crops[i].Alias`/`.Width`/`.Height`; `editors_imageCropperSettingsSizeOutOfRange`
  replaced by `…WidthOutOfRange` and `…HeightOutOfRange`, the alias message reworded for its place; a test). No text
  key 10p renamed is used by 10o or 10q. The bookkeeping counts all three parts: 11 open findings, nine open
  proposals, next free IDs ZA-400 and ZP-090. Release build 0 warnings; full suite 1933 (all pass, none
  skipped) on SQLite, PostgreSQL, SQL Server LocalDB and Redis; template smoke test passes. In the browser (a scratch copy of the sample database): the About page shows the Actions menu, which opens, and after a save with the name cleared the message under the name, the summary and the focus on the name; the Image Cropper's settings show a repeated alias under the second crop's box with the focus on it, and close once it is corrected.
- **Release notes (D18):**
  - Validation messages are shown under the field they are about, with a summary at the top of the form and the focus
    on the first field (Umbraco's way). A validator's message about no field is in that summary (it was a
    notification); a service's is a notification as before; a plugin form that calls `CanSave(item)` keeps its
    notifications.
  - New: `ValidateResult.FieldErrors`/`AddFieldError`/`AddError`/`IsValid`/`AllMessages`, `ValidateFieldError`,
    `ValidationFields`, `ResultMessage.Field`, `AddMessage(…, field)`, `IdentityExtensions.ToResultMessages`,
    `ValidateService.CanSave(item, FormValidation)`/`ValidateAsync`, `FormValidation`, `FieldMessage`,
    `FormErrorSummary`, `FieldErrorCount`, `DynamicContentProperty.ValidationField`/`AriaInvalid`/`ValidationMessageId`.
  - Breaking: the built-in validators put a message about a field in `FieldErrors`, not `ErrorMessages`: code that
    calls them and reads only `ErrorMessages` reads `AllMessages`. Text keys renamed (a translation renames them):
    `content_propertiesMissingName` → `content_propertyNameRequired`, `membership_propertiesMissingName` →
    `membership_propertyNameRequired`, `languages_dictionaryValuesRequired` → `languages_dictionaryValueRequired`;
    `seo_completeAllFields` is gone (`seo_sitemapNameRequired`, `seo_sitemapContentTypesRequired`). The English of
    `languages_cultureMissing` and `media_urlRequired` is new.
  - A page whose composition has a required property is refused until it has a value (ZA-385; it saved empty).
  - A tab needs a name (it could be saved empty); a user's "Change password" panel stays open, with the rules the
    password breaks, until it is accepted; a refused dictionary item keeps its panel open (ZA-380).

#### Phase 10q — an image cropper: crops and a focal point as data — DONE (2026-11-28)
ZP-020 adopted: the owner chose on 2026-11-28 to build it Umbraco-style. Built on branch `phase-10q` from `16d98f3`,
beside 10m, 10n, 10o and 10p; decided the Umbraco way and recorded as D240–D244.
- **The editor (D240, D244).** `Editors/ImageCropperProperty.razor` (alias `ZauberCMS.ImageCropper`; `.razor.js` for
  the pointer, `.razor.css`) and `Editors/Settings/ImageCropperPropertySettings.razor` (the crops: alias, width,
  height, checked against ImageResize's bounds). The image is a media item picked or uploaded in the Media Picker's
  panel (a JPEG, PNG, WebP, GIF or BMP file); the focal point by click, drag, arrow keys or two number boxes; a card
  per crop previews the area the site will show (CSS, from `ImageCropMath`); an open crop's area is moved and
  resized by pointer, keys (arrows, `+`/`-`, Escape ends) or three boxes; "Follow the focal point" clears it; a
  status region reads out what a key changed. Keys appended to `Editors.resx` (`editors_imageCropper*`).
- **The value (D241).** `ImageCropperValue` (Core, `ZauberCMS.Core.Media.Models`, with `ImageCropperFocalPoint`,
  `ImageCropperCrop`, `ImageCropperCropCoordinates`, `ImageCropperSettings`, `ImageCropDefinition`): Umbraco's JSON
  shape plus `mediaId`; `Parse` reads anything safely; `ApplySettings` is Umbraco's `ApplyConfiguration`. No schema
  change.
- **Serving (D242).** `ImageCropMiddleware` (internal; between the restricted-media check and ImageResize: one line
  in `ZauberSetup`) with `ImageCropRequest` (the checks) and `ImageCropProcessor` (decode, EXIF orientation, cut,
  Mitchell scale, encode; the copy through `ResizedImageCache`, so D63 removes it; one work per copy, as many decodes
  at once as processors, a work every visitor left is dropped).
- **Rendering (D243).** `ImageCropperExtensions` (`GetImageCropperAsync`, `GetImageCropper`, `Media.GetCropUrl`),
  `ImageCropperValue.GetCropUrl(alias | width, height)`, `GetCropArea`; `IImageUrlGenerator` with the default
  `ImageResizeUrlGenerator`, registered as a singleton (the editor shows its image through it too).
- **Tests:** Core `Media/ImageCropperValueTests` (every stored shape read, written back, the settings, the addresses in
  any culture, a site's generator, a page's crops from its content type, the media item's address now, an area of
  another shape trimmed) and `Media/ImageCropTests` (focal-point and coordinates crops checked by their pixels, one
  dimension, no upscale, JPEG and quality, all eight EXIF orientations against a reference worked out pixel by pixel,
  what is left to ImageResize, every refused parameter, not found, out of the web root, the cache and the ETag, a
  focal point that is not used makes no other copy, eight requests at once making one copy (`CropsMade`), a purge
  removing the crop, the helper's address served as it describes); Components `Editors/ImageCropperPropertyTests`
  (the image, the focal point, the cards and every field named; the styles in French; no image; a media item no longer
  there; the settings' named fields). `PublicApiTests` gains thirteen public types; the property-editor snapshot one
  line.
- **Found while building:** **ZA-390 (Medium, recorded for Phase 12)** ImageResize does not apply a photo's EXIF
  orientation: `?width=50` of a 100 × 50 JPEG marked "turn 90°" gives 50 × 25 while the browser shows the original
  50 × 100, so every resized copy of such a phone photo (the admin's thumbnails included), and an upload larger than
  `MaxImageSizeInPixels` (re-encoded without its EXIF), is on its side; the crop step turns it (D242). The fix is in
  the ImageResize package (another product's release, as D63 says).
- **`/audit changed`** over the phase (a fresh diff reviewer and a unit reviewer; the browser walk was the builder's:
  keyboard, axe-core, the front end). Found and fixed (each with a test, the High seen live before and after):
  - **ZA-391 (High, older than 10q)** restricted or recycled media was served to anyone through `..%5C`: the server
    resolves `/../` but not `..\`, which Windows reads as a separator, so `RestrictedMediaMiddleware` matched
    `media/x/..\{id}/a.png` to nothing while static files, ImageResize and the new crop step served
    `media/{id}/a.png` (seen: 404 for the file, 200 for the `..%5C` address, on the dev site). `NormaliseMediaPath`
    resolves `.` and `..` segments now, so the check matches every address that reaches the file. Test:
    `RestrictedMediaTests.ZA391_…` (on the three databases).
  - **ZA-392 (Low, older)** a WebP upload was a media item of type Unknown, so image-only pickers refused it: `.webp`
    is an image. Items uploaded before keep Unknown; the cropper takes an image by its file. Test: `ZA392_…`.
  - **ZA-393 (Low, older, D63)** `ResizedImageCache.FolderFor` did not read `media//a/b.png` or a dot segment as the
    same image, so copies asked for that way were kept where a permanent delete does not look: it normalises as
    `NormaliseMediaPath` does. Test: `ZA393_…`.
  - **ZA-394 (Medium)** the crop step decoded any number of crops at once, each holding the file twice and the
    image once or twice, and kept making a crop every visitor had left: decodes are limited to the processor count,
    the file is read once into native memory, a turned image replaces the decoded one at once, a work every waiter
    left before its decode is dropped, and a failure with nobody waiting is logged.
  - **ZA-395 (Medium)** Escape on a crop's area in a block's side panel closed the panel and dropped the block's
    edits: Escape there ends the crop's editing, and the script marks it handled, so the panel stays (D154).
  - **ZA-396 (Low)** the editor's edges: `+` (Shift and `=`) grew 10% and `-` shrank 5%; the cropper refused WebP and
    took SVG and TIFF it cannot cut; a card and the area showed an area of another shape that the site trims; the
    focus was lost when the image was removed or chosen.
  - **ZA-397 (Low)** docs and tests: the bounds are ImageResize's own (not a `Zauber:ImageResize` setting), the
    view sample injects `IMediaService` (the template has no `_Imports.razor`), `GetCropArea` takes the size as
    shown, the release note names `cc`/`rxy` without `rmode`, a stale "three middleware" comment; the one-copy test
    could not fail (it counts the decodes now), one EXIF orientation of eight was tested.
  - **Proposed:** **ZP-080** crops on the Media Picker and a focal point on the media item (D240); **ZP-081** signed
    image addresses (Umbraco's `HMACSecretKey`), so visitors cannot ask for sizes and crops the site never wrote.
- **Verification:** Release build 0 warnings; full suite 1872 (all pass, none skipped; 1781 before) on SQLite,
  PostgreSQL, SQL Server LocalDB and Redis; template smoke test passes. Browser (dev site on port 5460, a scratch copy
  of `app.db`, my own headless Chromium so the parallel parts' shared browser was not disturbed): the editor in "Add
  Property"; the settings (crops added, an alias missing and two the same refused, the fields named "Width (px) of
  crop 3"); a page: choose image by upload, click and drag the focal point, arrow keys with Shift and the live region
  ("Focal point 51% from the left, 50% from the top"), the number boxes, a crop by keys (`+`, `-`, arrows, Escape) and
  by dragging the area and its corner, "Follow the focal point", focus moving to the area and back to its card, to the
  focal point after choosing and to "Choose image" after removing; axe-core (WCAG 2.1 AA tags) found nothing in either
  mode or the settings; Save and publish; the front end (a temporary view in the sample site, removed) wrote
  `media/…/harbour.png?rxy=0.75,0.3&rmode=crop&width=400&height=400`, `?cc=0,0,0,0.5&rmode=crop&width=1200&height=400`
  and a crop added to the settings after the save, each served at its size; anonymous crops of restricted media 401
  and of recycled media 404, signed in `private, no-store`; `rmode=max` thumbnails still ImageResize's; the copies in
  each image's cache folder; a media item moved to the recycle bin shows the editor's "no longer in the media library".
  Not verified in a browser: the editor inside a block's side panel (Escape's handling is D154's `defaultPrevented`
  rule), a WebP or EXIF-turned upload (both in the tests), a storage provider that serves media from elsewhere.
- **For the merge:** shared files touched outside the new ones: `ZauberSetup.cs` (two registrations after the
  ImageResize ones, one `UseMiddleware` before `UseImageResize`, a comment), `MediaService.NormaliseMediaPath`
  (ZA-391), `ResizedImageCache.FolderFor` (ZA-393), `MediaExtensions` (one word, ZA-392), `Editors.resx` (keys appended
  at the end), `RestrictedMediaTests.cs` (one test added), `PublicTypes.txt` and `PropertyEditors.txt` (lines in their
  sorted places); Docs: `Editors.md` (a section at the end), `FrontEnd.md` (a section before "Under a path base" and a
  helpers-table row), `Services.md` (one sentence in D63's paragraph), AGENTS.md (the middleware order), this file
  (decisions D240–D244 after D191, this section, a Status line) and `.audit/`.
- **Merged after Phase 10o** (cherry-picked onto `rework-2026`): conflicts only in the docs (`Roadmap.md`,
  `.audit/`), both sides kept; no code changed. The code and the snapshots merged without a conflict (10o's and 10q's
  files do not overlap). The bookkeeping counts both parts: 9 open findings (ZA-372, ZA-378 and ZA-390 with Phase
  10i's and 10k's), seven open proposals, next free IDs ZA-400 and ZP-090. Release build 0 warnings; full suite 1901
  (all pass, none skipped) on SQLite, PostgreSQL, SQL Server LocalDB and Redis; template smoke test and
  `tests/commit-back-test.sh` (55 checks) pass.
- **Release notes (D18):**
  - New: the Image Cropper property editor (`ZauberCMS.ImageCropper`); crops served by ZauberCMS (`rmode=crop` with
    `rxy` or `cc`); `ImageCropperValue` and its types, `ImageCropperSettings`, `ImageCropDefinition`;
    `ImageCropperExtensions` (`GetImageCropperAsync`, `GetImageCropper`, `Media.GetCropUrl`);
    `IImageUrlGenerator`/`ImageResizeUrlGenerator` (replaceable), `ImageUrlOptions`, `ImageCropMode`.
  - A URL with `rmode=crop` (Umbraco's habit), or with `cc` or `rxy` and no `rmode`, that ImageResize only fitted
    inside the size now fills the size, cut from the centre or as asked. Other resize URLs (`?width=`, `rmode=max`)
    are unchanged.
  - Media addresses with `.` or `..` segments (also `..\`) are matched to restricted and recycled media as the file
    they reach (ZA-391): such an address of a restricted file now needs the sign-in the file needs.
  - A WebP upload is an image (`MediaType.Image`), so image-only pickers take it; WebP items uploaded before keep
    `Unknown` until uploaded again (ZA-392).
  - Breaking: none.

#### Phase 10r — image follow-ups: orientation, Media Picker crops, signed image addresses — DONE (2026-11-28)
ZA-390 (recorded by 10q), ZP-080 and ZP-081 (proposed by 10q's audit), built on branch `phase-10r` from `176f0f7`
(10o and 10q merged), beside 10m, 10n and 10p; decided the Umbraco way and recorded as D250–D256. No schema change.
- **Resized copies turned by EXIF orientation (ZA-390, D250).** `Media/OrientingImageCodec.cs` (internal) wraps
  ImageResize's `SkiaCodec` for the resizer only (`ZauberSetup`, beside D63's cache): a photo that needs no turn goes
  to ImageResize unchanged; a turned one is decoded, scaled to the size it fits as shown, then turned, and written as
  its kind; the probe gives the shown size (uploads record it, and one over the largest size is stored upright).
  `ResizedImageCache` takes a copy version, so the resizer's copies made before get new names (D63's folders kept).
  `ImageCropProcessor` gains `Decode`, `DecodeUpright`, `Encode` (shared).
- **Media Picker crops and a media focal point (ZP-080, D251–D254).** Core: `MediaPickerValue`, `MediaPickerItem`,
  `MediaPickerCropSettings`, `MediaWithCrops` (`Media/Models/MediaPickerValue.cs`); `ImageCropperExtensions` gains
  `GetFocalPoint`/`SetFocalPoint` (the media item's, in `ExtendedData`), `GetResizeUrl`, `GetMediaWithCropsAsync`;
  `media.GetCropUrl` follows the focal point; `ToPickerIds()` reads the new shape. Components: `MediaPickerSettings`
  extends `MediaPickerCropSettings`; `Editors/Settings/ImageCropDefinitionsEditor.razor` (the crop list, extracted
  from the cropper's settings and shared); the picker's settings rows; `Editors/Components/MediaPickerItemCrops.razor`
  (the button, in `PickerItem`'s new `Actions` slot) and `MediaPickerCropPanel.razor` (the side panel);
  `ImageCropperProperty` parameters `FixedImage`, `InheritedFocalPoint`, `AllowFocalPoint`; the media page's
  "Focal point" row (`UpdateMediaForm`). Keys appended to `Editors.resx` and `Media.resx`.
- **Signed image addresses (ZP-081, D255, D256).** `Zauber:ImageResize:HmacSecretKey` (empty = off; in the three
  `appsettings.json`; `ZauberSettingsValidator` stops a start with a secret under 32 characters, never writing it);
  `Media/ImageUrlSignature.cs`, `Media/Middleware/ImageSignatureMiddleware.cs` (internal; after the restricted-media
  check, in front of the crop step and ImageResize: one `UseMiddleware` in `ZauberSetup`); `ImageResizeUrlGenerator`
  signs with the site's secret (a new constructor; a start-up warning for a registered subclass that signs nothing);
  `ImageUrlGeneratorScope` and `ImageUrlGeneratorCircuitHandler` give the helpers the site's generator in a request or
  circuit. The admin's thumbnails (`PickerItem`, the media dashboard and folder, the trees through
  `Shared/MediaThumbnail.razor`, the media page), the Open Graph image and the sample site's `ImageBlock` go through
  the generator.
- **Found while building, fixed:**
  - **ZA-400 (Low, older)** the media tree's thumbnails asked for `{url}??width=25&height=25&rmode=max`: the doubled
    `?` made `?width` the query's first name, so every image node loaded its original file. Now a 25 px copy.
  - **ZA-401 (Low, older)** the Open Graph image was `?width=1200&height=630&mode=stretch`: `mode` is no parameter
    of the resizer, so the shared image was fitted inside 1200 × 630 (945 × 630 for a 3:2 photo) while the tags said
    1200 × 630. Now cut to 1200 × 630 round the image's focal point (D252); an SVG or TIFF is shared as it is.
- **`doublecheck` and `/audit changed`** over the phase (a fresh doublecheck reviewer and an audit reviewer, both
  read-only). Found and fixed, each with a test where one can say it:
  - **ZA-402 (Medium)** the signature was asked for GET and HEAD only, but ImageResize makes a copy for any method:
    `POST /media/…/photo.jpg?width=1234` got a copy with a secret set. Any method now needs it. Test:
    `SignedImageTests.ZA402_…` (POST, OPTIONS, PUT, HEAD).
  - **ZA-403 (Medium)** a turned photo's resize decoded and turned it at full size (two full bitmaps) and held the file
    three times, with no limit on how many ran at once: it now scales before it turns, holds the file once, and runs
    as many at once as the server has processors (as the crop step, ZA-394).
  - **ZA-404 (Low)** the orientation was read before `MaxSourceBytes` was checked (SkiaSharp reads a whole WebP for
    it): the size is checked first, in the probe too. Test: `ImageOrientationTests.ZA404_…`.
  - **ZA-406 (Low)** the signed text joined values unescaped, so `width=1&width=2` and `width=1,2` (or a value holding
    `&`) signed the same; values are escaped now. Test: `SignedImageTests.ZA406_…`.
  - **ZA-407 (Low)** the media dashboard's, folder's and trees' thumbnails took the generator from the request or
    circuit (D256), which a render posted from another thread (`AppState` events) does not have: they inject it
    (`Shared/MediaThumbnail.razor` for the trees).
  - **ZA-408 (Low)** a site's subclass of `ImageResizeUrlGenerator` that calls the parameterless constructor signs
    nothing, so with a secret every address it writes is refused: documented, and a start-up warning says so.
  - **ZA-409 (Low)** leftovers: an address signed again had two `hmac`s (the old one goes now); a blank secret stopped
    the start while the signer read it as off (blank is off in both); choosing a new file or removing it on the media
    page kept the old picture's focal point (cleared); the middleware order in AGENTS.md; docs for settings read only
    with the content type. An Image Cropper's value reads as one pick (the audit's proposal; the reverse of D241).
  - **Recorded: ZA-405 (Low, Phase 12)** media uploaded before keep the width and height they were stored with, which
    for a turned photo are the stored (unturned) ones; the rich-text image dialog writes them into `<img>`.
- **Verification:** Release build 0 warnings; full suite 1956 (all pass, none skipped; 1901 before) on SQLite,
  PostgreSQL, SQL Server LocalDB and Redis; template smoke test passes. New tests: Core `Media/ImageOrientationTests`
  (all eight orientations in a resized copy, pixel by pixel; fit, no upscale, the kind kept; the probe; an upload made
  smaller stored upright; an upload's recorded size; copy names; a site's own codec left alone; the size checked
  first), `Media/SignedImageTests` (served, changed, unsigned, wrong length, an added command, every command, values
  that change nothing, the original, path base both ways, case and slashes, outside the content roots, a signed crop
  made, the helpers in a request and a circuit, no secret, the secret's length, the configuration check, any method,
  escaping, signing twice), `Media/MediaPickerCropsTests` (every stored shape and Umbraco's, both written, the media
  focal point stored and read back, `GetMediaWithCropsAsync` with and without the pick's focal point, the usage
  search); Components `Editors/MediaPickerCropsTests` (the crop button named, none without crops, the cropper's new
  parameters, the settings' named fields, signed thumbnails). `PublicTypes.txt` gains eight types. Browser (dev site
  on port 5470, a scratch copy of `app.db` through the installer, the secret set, my own headless Chromium): two images
  uploaded and picked in a Media Picker given crops (a JPEG stored on its side with orientation 6 and a PNG); the
  thumbnails signed and the phone photo's upright (18 × 27); the same address unsigned or with another width 400, the
  original 200; "Focal point and crops of phone.jpg" opened "Crops: phone.jpg" with the photo upright; the focal point
  moved with the arrow keys and read out; a crop opened, shrunk with `-` and moved, Escape on the area kept the panel
  and gave the focus to the card; "Done" gave it back to the crop button; Save & publish stored Umbraco's shape; the
  media page's focal point moved with Shift and the arrows and saved into `ExtendedData`; the other pick then showed
  it (inherited); the trees', folder's and dashboard's thumbnails signed (25 and 75 px); axe-core (WCAG 2.1 AA tags)
  found nothing on the media page or the panel; no 4xx in any of it. Not verified in a browser: the picker's settings
  screen (its fields in a component test), the crops panel inside a block's side panel, a front-end view of
  `GetMediaWithCropsAsync` (tests), a turned photo's `?width=` through ImageResize's middleware (the resizer service in
  tests; the admin's thumbnails in the browser).
- **For the merge:** shared files touched outside the new ones: `ZauberSetup.cs` (the resizer's registration, a
  circuit handler, two middleware lines, a warning), `ImageCropProcessor.cs`, `ResizedImageCache.cs`,
  `ImageResizeUrlGenerator.cs`, `ImageCropperExtensions.cs`, `ImageCropperValue.cs` (a doc comment and the default
  generator), `IImageUrlGenerator.cs` (doc), `PickerValueExtensions.cs`, `Constants.cs` (one key), `ZauberSettings.cs`,
  `ZauberSettingsValidator.cs`, `ImageCropMiddleware.cs` (`Serves`), the three `appsettings.json` (one key each);
  Components: `Editors/MediaPickerProperty.razor` (**10m edits the "Add Media" button in parallel**; mine: two
  usings, an `Actions` attribute on `PickerItem`, an inject, the picks dictionary, `PickFor`, `CropsButton`, the save
  line and a line in the delete), `ImageCropperProperty.razor`, `Settings/ImageCropperPropertySettings.razor` (the
  crop list moved out), `Settings/MediaPickerPropertySettings.razor` (two rows, the save check), `Models/MediaPickerSettings.cs`,
  `Shared/PickerItem.razor` (`Actions`, thumbnail), `Admin/MediaSection/Dialogs/UpdateMediaForm.razor`,
  `Admin/MediaSection/Folder.razor`, `Admin/Dashboards/MainMediaDashboard.razor`, `Core/Extensions/TreeExtensions.cs`,
  `Seo/RenderSeoTags.razor`, `Editors.resx` and `Media.resx` (keys appended); `ZauberCMS.Web/ContentBlocks/ImageBlock.razor`;
  tests: `ZauberTextResourceTests.cs` (one `NotText` line), `PublicTypes.txt` (lines in their sorted places); Docs:
  `FrontEnd.md` ("Images and crops"), `Editors.md` (the cropper's parameters, a "Media Picker crops" section),
  `Services.md` (D63's paragraph), AGENTS.md (the middleware order, an image-address bullet), this file (D250–D256
  after D244, this section, a Status line) and `.audit/`.
- **At the merge** (onto 10p, 10n and 10m): `ImageCropDefinitionsEditor` carries what 10p and 10n gave the
  cropper's crop list, so the Media Picker's settings have it too: each refused crop's message under its field (D232;
  `Validate` and a `Validation` parameter in place of the notification's `Problem`) and the focus after a removal
  (D216). The media form's "Discard changes?" (D201) counts a changed focal point.
- **Release notes (D18):**
  - New: crops on the Media Picker (settings "Focal point per item" and crops; a crop button per picked image;
    `MediaPickerValue`, `MediaPickerItem`, `MediaPickerCropSettings`, `MediaWithCrops`,
    `content.GetMediaWithCropsAsync`); a focal point on a media item (its media page; `media.GetFocalPoint`,
    `SetFocalPoint`); `media.GetResizeUrl`; `ImageCropperProperty` parameters `FixedImage`, `InheritedFocalPoint`,
    `AllowFocalPoint`; `PickerItem.Actions`; `ImageCropDefinitionsEditor`; signed image addresses
    (`Zauber:ImageResize:HmacSecretKey`, off by default).
  - Resized copies of photos with an EXIF orientation are upright (they were on their side); every resized copy is
    made again once after the update (new cache names; the old files go with their image or the cache's size limit).
    An upload over the largest size is stored upright, and new uploads record the width and height as shown; items
    uploaded before keep theirs (ZA-405).
  - A Media Picker whose picks get a focal point or crop area stores Umbraco's Media Picker 3 shape
    (`[{"mediaKey":…}]`) instead of the id array; pickers without stay as they were. ZauberCMS's readers take both; a
    site's own code that deserialises a picker value as `List<Guid>` should use `ToPickerIds()` or
    `MediaPickerValue.Parse`.
  - The crop helpers use the site's registered `IImageUrlGenerator` when given none (in a request or circuit), so a
    site's own generator no longer has to be passed. `media.GetCropUrl(width, height)` cuts round the media item's
    focal point when it has one (the centre before). The Open Graph image is cut to 1200 × 630 (it was fitted inside).
  - With a signing secret set, hand-written resize addresses (`?width=800`) are refused (400): use the helpers or
    `media.GetResizeUrl`. A subclass of `ImageResizeUrlGenerator` calls the constructor that takes
    `IOptions<ZauberSettings>` to sign.
  - Breaking: none (`MediaPickerSettings` gains a base class and two properties).

#### Phase 10s — editor safety: unsaved changes everywhere, focus and tree follow-ups — DONE (2026-11-28)
ZP-040 (adopted and built), ZA-351, ZA-360 and ZA-369, decided the Umbraco way (D260–D263). Built on branch
`phase-10s` from `ecc42d80` (10m–10q merged), beside 10r, 10t and 10u.
- **ZP-040, D260.** "Discard changes?" in every editor that saves with a button: the content type, element type and
  composition page, the role and user pages, Global Settings, "Your account" (its admin language too), Create media
  (files chosen), and the panels that edit something (a tab, an alias, a property editor's settings, a navigation
  item, a dictionary item, a language, a redirect, a sitemap, Culture and domains, Public access, Sort, a user's
  roles, another user's password). `EditedValues` (`Shared`, internal) remembers what an editor loaded or saved as JSON; the
  property settings panel compares its component's `IContentPropertySettings<T>.Settings` with the stored settings
  (`PropertySettingsChanges`, internal), so a plugin's settings component is asked about too. The guard's script asks
  the guard again after a change that did not render the editor (`UnsavedChangesGuard.RecheckChanges`, public,
  `[JSInvokable]`), so a property row's edit makes a reload ask. The tab and alias panels edit a copy, the navigation
  item's caller puts the item back, and the dictionary, redirect and sitemap lists read their rows again when their
  panel closes unsaved, so "Discard changes" discards (ZA-412). In `ContentTypeEditor.razor`: the guard line, a
  `Remember` after the load and in the save's success branch, members at the end.
- **ZA-351, D261.** `UnsavedChangesNavigation` (`Shared`, public, scoped, new): `NavigateWithoutAskingAsync(uri,
  forceLoad, replace)` lets one navigation past every guard on the page and the panels over it, and past the
  browser's question with `forceLoad`. The content page, the media item and folder pages (their item binned or
  deleted, here or by someone else; 10o's "open the parent" kept), the content type page (deleted; reloaded after its
  compositions changed), the role and user pages (deleted; the sign-in refreshed; your admin language changed) use it.
- **ZA-360, D263.** When the top panel's content changes under the focus, the focus goes to the panel itself
  (`BlazoredModal.razor.js`), and the content editor puts it on its name once a type is chosen (in a block panel and
  on the page). `RemovalFocus` and a tree rebuilt in a panel take the panel's own focus as lost.
- **ZA-369, D262.** The section trees follow the page shown (`Trees/TreeAddressFollower.cs`, internal): Content and
  Media read the item and open its levels, Structure's three trees the folders above a type of their kind
  (`StructureTreeAddress`), Users, Languages, the SEO and Advanced trees (`GenericTree`) by a node's `Url`; on every
  navigation and after Stay. This replaces 10m's "going/shown" bookkeeping in the content and media trees, and gives
  the Structure, Users and Settings trees the Stay handling their new guards need. A save of a page no longer
  navigates to its own address; a new page's or content type's address replaces the create form's entry
  (`replace: true`). `BaseTree` tells two branches with one id apart by their `Url` (a role under Users and under
  Roles were both selected).
- **Found while building and fixed: ZA-410** (Medium, older) renaming a tab on the content type page left its
  properties behind (they are listed and saved by the tab's alias): they disappeared from the tab and the save moved
  them to another one. `AddEditTab` moves them with the tab (browser-verified: Contact Us, "Form" renamed "Enquiry",
  "Contact Form" stays on it).
- **`doublecheck` and `/audit changed`** over the phase (a fresh diff reviewer and a unit reviewer of the changed
  admin components; the builder's scripted browser walks). Nothing Critical or High. Fixed: **ZA-411** (Medium, the
  phase's own) the tab panel's copy was put back by the panel's next render (a panel hands its parameters in again),
  so Stay lost the typing and "Discard changes" kept the rename: the copy is a field; **ZA-412** (Medium, older) the
  alias and navigation-item panels edited the caller's object, so closing them kept the edit (a raw, unslugged alias
  the type's save stored), and a discarded sitemap or dictionary edit stayed in the list (the sitemap's stored by the
  list's next save); **ZA-413** (Low, the phase's own) a type, role or user still loading was compared with the one
  before it; **ZA-414** (Low, older) Update roles saved the page's unsaved edits without the site's user checks: they
  are checked first, as the page's save does; **ZA-415** (Medium, older) after a content type's first save, deleting
  a property did nothing on the page and the next save stored it again; and the phase's edges: your own password
  changed and your admin language saved ("Your account") asked the browser's question as the page reloaded; "Open in
  Users" closed "Your account" without asking; the List editor's settings asked when untouched (defaults filled in as
  it loads); a tree rebuilt in a panel no longer took the focus back; every key press asked the server again; the
  dictionary list went back to its first page; the Move panel's tree cleared the Structure tree's selection; the
  recycle bins kept a node selected for a page not shown (they follow the address too), and a media bin node stayed
  beside the media tree's; Public access, Sort, Culture and domains, Create media and the admin language had no
  guard; the guard needed the new service (now optional). **Recorded: ZA-417** (Low, Phase 12) an item past a
  level's "Show more" (the 101st child) is opened to but not selected: the tree would have to load that level's
  pages up to the item as Radzen expands it, which the follow cannot do from outside the tree without a new tree
  API.
- **Tests:** `EditedValuesTests` (incl. the settings comparison, defaults filled in as a component loads, ZA-413's
  forget), `TreeFollowsPageTests` (the address read below
  the path base, each navigation and Stay followed, the latest one wins, a failed follow logged, branches by `Url`,
  the Structure trees' kinds), `UnsavedChangesTests` (ZA-351: every guard lets the one navigation through, only that
  one; the script's recheck); `AdminRenderer` registers the guard's services for the pages rendered in the
  accessibility tests.
- **Verification:** Release build 0 warnings; full suite 2074 (all pass, none skipped; 2039 before) on SQLite,
  PostgreSQL, SQL Server LocalDB and Redis; the localisation and accessibility guards pass (no new text); the
  `PublicApiTests` snapshot gains `UnsavedChangesNavigation`; the template smoke test passes; pattern counts on the
  added lines: no sync-over-async, `async void`, markup, raw SQL, local time, regex or suppression; the two `_ =` are
  the tree follower's, whose tasks catch and log; every new subscription is removed in `Dispose`.
- **For the merge:** shared files edited beyond this part's own new files: `ContentTypeEditor.razor` (the guard line,
  `_edited.Forget()` and `Remember` in `OnParametersSetAsync`, a `Remember` in `Save`'s success branch, the new
  type's `replace: true`, the compositions reload and Delete through `UnsavedChanges`, `AddEditTab`'s property move,
  `DeleteProperty`'s second remove, members before `PageType`; 10t edits `AddProperty` and the orphan step of `Save`),
  `CultureDomains.razor` (the guard line, two lines at the end of `OnInitializedAsync`, members at the end; 10t edits
  its rows and `Save`), `ContentEditor.razor` (`@ref` on the name box, `_focusName` in `UpdateContentTypeId`, `Save`'s
  last navigation, `OnAfterRenderAsync` and two fields before `Dispose`), `EditContent.razor`, `UpdateMedia.razor`,
  `Folder.razor` (the delete navigation), `RoleEditor.razor`, `UserEditor.razor`, `GlobalSettings.razor`,
  `CurrentUserPanel.razor`, `YourAdminLanguage.razor`, the Structure, Users, Settings, content and media trees and
  bins, `GenericTree.razor`, `BaseTree.razor(.js)`, `UnsavedChangesGuard.razor(.js)`, `BlazoredModal.razor.js`,
  `admin-accessibility.js`, `AdminUiStartup.cs`, the panels (`AddTab`, `ChangeAlias`, `ContentTypePropertySettingsEditor`,
  `SaveLanguageDictionary`, `CreateLanguage`, `AddEditRedirect`, `NewSitemap`, `UpdateRoles`, `ChangePassword`,
  `RestrictAccess`, `SortChilden`, `NavigationItemEditor`), `NavigationProperty.razor`, `MultipleMediaUpload.razor`,
  `LanguageDictionaries.razor`, `SeoRedirects.razor`, `SeoSitemaps.razor`; tests `AdminRenderer.cs`,
  `InteractiveRenderer.cs`, `UnsavedChangesTests.cs`; `PublicTypes.txt` gains one line; docs AdminUI.md ("Unsaved
  changes", "State & events", the panel-focus bullet) and Editors.md ("Settings round-trip"). No `.resx` change.
- **Browser** (dev site on port 5490 on a scratch copy of `app.db`, the installer run there; a headless Chromium of
  its own, driven by scripts): Content: a page opened by its address selected its node with its parent opened; Back
  and Forward moved the selection; a link to a page under a collapsed parent opened it; Stay after a tree click kept
  the page's node; Save & Publish added no history entry and kept the node; binning the open page with an unsaved
  name went to its parent without a question. Media: the same for an item, and binning it with an unsaved name went
  to Media without a question. Structure: a type in a nested folder selected on a full load; Stay; a name set back
  asked nothing; a property row's name changed then a reload got the browser's question; the tab panel asked on its
  close button and "Discard changes" left the tab's name; a new type's save went to its page without a question and
  its node was selected; deleting a type with an unsaved name asked nothing (no browser question either); fifteen
  property settings panels of the sample closed without a question when untouched, a numeric one asked once changed,
  a new Block List property's settings closed without one. ZA-360: "Add New Block", Tab to an element type, Enter: the
  focus on the new block's name in the panel; a chooser button removed under the focus left it on the panel.
  Users: the role page and the user page asked, Stay kept the role's node, only one "Editor" node selected. Settings:
  Global Settings asked, a save then left without one and the Languages node was selected; the dictionary panel asked
  on its close button and "Discard changes" left the row as stored; an untouched panel closed without a question; the
  redirect panel asked. After the audit's fixes: the tab panel's Stay kept the typed name and "Discard changes" left
  the tab; the alias panel asked and its discard left the alias; a Checkbox List's settings closed untouched without a
  question; Public access, Sort and Culture closed untouched without one and Culture asked with a domain typed;
  Create media with a file chosen asked before a tree click; a binned page opened by a link selected its bin node,
  Home cleared it and Back selected it again; the Move panel's tree left Quote selected; "Your account" asked with a
  language picked, and a password change reloaded the page without the browser's question. Not verified in a
  browser: the language, sitemap, roles, password and navigation-item panels (the same guard, their own
  comparisons), Public access with a role moved (Radzen's pick list was not driven), a screen reader.
- **At the merge** (onto 10u, after 10r, 10t and 10v): 10t's property Validation panel
  (`PropertyValidationSettings`) gets a guard as the other editing panels (its four values against the property's);
  Culture and domains asks against 10t's saved state (`_saved` and the language last saved), so a save that stayed
  open for a refused domain counts only what is still not saved; the redirect and sitemap panels edit 10t's copies
  (ZA-427), so 10s's reload of the list after a discarded edit is not needed and was left out. The dirty snapshots of
  the content type and role pages serialise the properties whole, so 10t's `RequiredMessage`, `ValidationPattern`
  and `ValidationPatternMessage` count; the media form's covers 10r's focal point; the property settings comparison
  reads 10r's Image Cropper and Media Picker settings through `IContentPropertySettings<T>.Settings`.
  `AsyncQueryGuardTests` found nothing to convert. Tests: 2314 (all pass, none skipped).
- **Release notes (D18):**
  - Every admin editor and editing panel asks "Discard changes?" before its unsaved edits are dropped, a property
    editor's settings panel included (a plugin's settings component through `IContentPropertySettings<T>.Settings`:
    keep `Settings` what the person set). New public API: `UnsavedChangesNavigation` (leave without the question when
    nothing can be saved any more; a plugin's page whose item is gone uses it), `UnsavedChangesGuard.RecheckChanges`.
  - The section trees select the page shown however it was reached (Back, links, the address bar) and open the
    levels above it; `GenericTree` selects the node whose `Url` is the page. Saving a page no longer adds a history
    entry, and a new page's or content type's address replaces the create form's.
  - Renaming a tab on a content type keeps its properties on it; deleting a property after a save removes it; the
    alias panel changes the alias only on Save; Update roles checks the user's unsaved edits before it saves them.
  - When a side panel's content is replaced under the focus, the focus goes to the panel.

#### Phase 10t — validation follow-ups: pattern per property, one failed-save notice, domains, composition tabs — DONE (2026-11-28)
Built on branch `phase-10t` from `ecc42d80` (Phases 10m–10q merged), beside 10r, 10s and 10u. ZP-070 was decided
Umbraco's way in Phase 10p (D234); ZP-071, ZP-072 and ZA-383 needed nothing. Recorded as D270–D275.
- **A pattern check per property (ZP-070, D270–D272).** Core: `PropertyType.RequiredMessage`, `ValidationPattern`,
  `ValidationPatternMessage` (the type's and role's JSON, no migration); `PropertyPatterns` and `PatternMatch`
  (`ZauberCMS.Core.Shared.Validation`, public: `Match`, `IsValidPattern`, `PatternError`, `RequiredError`,
  `AddInvalidPatternErrors`, `MatchTimeout`, the presets `EmailAddress`, `Number`, `Url`);
  `ValidationFields.PropertyValidation(id)`; `ValidateContent` and `ValidateUser` check required (its own message) and
  the pattern, `ValidateContentType` and `ValidateRole` refuse a pattern .NET cannot read. Admin:
  `Admin/Shared/PropertyValidationSetting` (the row's Validation button, the pattern it has, the type's message under
  it) and `Admin/Shared/Dialogs/PropertyValidationSettings` (the panel), one line in `PropertyEditor`;
  `DynamicContentProperty.Property` checks a value as it is reported (the content and user pages pass it); the content
  type and role pages count the new key on their tabs.
- **One failed-save notification (ZP-071, D273).** `NotificationServiceExtensions.ShowSaveRefused(validation, text,
  others)`: "Not saved" with how many fields need correcting and the reasons no field shows. `CanSave(item,
  validation)` shows it; every form's refusal does: the content page and block panels, media, content types and
  their tabs, property validation, roles, users and their password and roles panels, languages, dictionary items,
  Global Settings (its checks and a failed write), Culture and domains, SEO redirects and sitemaps, the Image
  Cropper's settings. `CanSave(item)` shows one notification (one per message before); "Your account" keeps its own
  status lines (`ValidateAsync`). A notification's line breaks are kept (`validation.css`).
  `structure_contentTypeSaveError` is gone (its form's summary is "Not saved").
- **Culture and domains (ZP-072, D274).** `SaveDomainAsync` refuses no domain, one no request could match
  (`DomainMatching.IsValid`), one longer than 350, one another domain row has (matched as requests match), keyed `Url`,
  and no or an unknown language, keyed `LanguageId`; the panel shows each under its row's box
  (`Domains[{id}].Url`/`.LanguageId`), with the summary and the focus, and one "Not saved" that says what was saved.
- **ZA-383 (D275)** reproduced with the save step moved, unchanged, into `ContentTypeTabs.AssignTabs` (internal):
  `ContentTypeTabsTests.ZA383_…` (two) failed with it (the property went to "Form"), and pass with the fix: a property
  on a composition's tab gets the type's own tab of that name, made where the composition's tab is.
- **Found and fixed while building:**
  - **ZA-420 (Low)** a redirect the SEO service refused (one that would loop) closed its panel, the edits gone, the
    reason a notification: the panel saves it and stays open with the reason under To (the service keys `ToUrl` and
    `FromUrl`); a second click while it saves does nothing. Test: `RedirectRefusalTests.ZA420_…` (seen failing).
  - **ZA-421 (Low)** a sitemap for a root page another sitemap has closed its panel before the page refused it: the
    panel refuses it (`NewSitemap.TakenRootContentIds`), its summary says why. Verified in the browser.
  - **ZA-422 (Low, the browser walk)** Culture and domains: the panel was titled "Domains & Culture" under the menu's
    "Culture & Domains" (now "Culture & Domains: {page}", or "Culture: {page}"; `contextMenus_domainsAndCulture` is
    gone); every row's box and language were named "Domain" and "Language", as the page's own language is ("Domain
    1", "Language of domain 1", "Delete domain 1" for a row without one); a message was cut off by the grid cell.
- **`/audit changed`** (the orchestrator as agent K; a fresh diff reviewer; a Core and a Components unit reviewer;
  the browser walk's second round). Nothing Critical or High. Found and fixed:
  - **ZA-423 (Medium, older)** on the content type page, after a save a deleted property stayed and the next save
    wrote it back, and a property added after it was not validated: the save left the type with a list the page no
    longer showed; it is the page's list again after the save. Verified in the browser.
  - **ZA-425 (Medium, older)** renaming a tab took its properties off it (they are found by the alias its name
    makes; the save moved them to the first tab), and Cancel renamed it too (the panel edits the tab): the properties
    go with the new name, and Cancel puts the name and order back. Verified in the browser.
  - **ZA-426 (Medium)** Culture and domains could neither delete an unwanted new row (the service had no such domain)
    nor save it (an empty domain is refused), and re-saved every stored row, so one from before the checks blocked the
    panel: a new row is removed at once, only new or changed rows are saved, a deleted row's messages go with it, and
    the notification says the page's language was saved. Verified in the browser.
  - **ZA-427 (Medium, older)** the sitemap and redirect panels edited the list's row: Cancel kept the edits, and the
    sitemaps page wrote them with its next save (a root another sitemap has included): they edit a copy; the edit
    panel is titled "Edit sitemap: {name}" (it said "Add New Sitemap"). Verified in the browser.
  - **ZA-424 (Low, older)** a refused content type or user save raised its "saved" event with the unsaved object:
    only a save that happened does.
  - **ZA-428 (Low)** a domain written in punycode (`xn--…`) never matched (requests are compared in their own
    letters) and counted as another domain than its Unicode spelling: hosts are compared in their own letters on both
    sides. Test: `DomainValidationTests.ZA428_…`.
  - Also: the URL preset takes a port and international host names; Up/Down on a tab group the type's own
    properties by the tab shown (a property added before the save had the composition's tab id); "Not saved" leaves
    out a step's success message; the redirect panel is titled "Edit redirect: {from}" (D207); after a domain row's
    Delete the focus goes to the next row's (D216, it fell to the page); `ValidateService`'s summary; tests for an
    unknown language and a role storing the settings. **Recorded:** **ZA-429 (Low, Phase 12)** on a tab shared with
    a composition, Up/Down cannot move the type's own property past the composition's (it needs a rule for how the
    two orders interleave). Not changed: a
    value with a trailing line break passes a pattern ending in `$` (.NET's `$`, as Umbraco's server reads it); "is
    already assigned" does not name the page that has the domain.
- **Verification:** Release build 0 warnings; full suite 2105 (all pass, none skipped; 2039 at ecc42d80) on
  SQLite, PostgreSQL, SQL Server LocalDB and Redis; the localisation, accessibility and public-API guards pass
  (`PublicTypes.txt` gains four types). Tests: `PropertyPatternTests`, `DomainValidationTests`,
  `RedirectRefusalTests` (Core); `ContentTypeTabsTests`, `PropertyValidationUiTests` (Components). Browser (the dev
  site on a scratch copy of `app.db`, port 5500, a product agent with Playwright, three rounds): every check above
  (the panel, its keyboard use and its focus, the page's live and saved checks, one "Not saved" on the content page,
  a role, the panels, Culture and domains' rows, the composition tab on Contact Us, the redirect loop, the sitemap
  root, a tab rename and its Cancel, a delete after a save, the panels' copies, the focus after a row's Delete);
  axe-core 4.10.2 found nothing on the validation panel or Culture and domains with their messages showing; no
  console errors. Not run: the template smoke test (no csproj, packaging, template or start-up change); a screen
  reader itself.
- **For the merge (shared files outside the new ones):** `PropertyType.cs` (three properties), `ValidationFields.cs`
  (one method), `ValidateContent.cs`, `ValidateUser.cs`, `ValidateContentType.cs`, `ValidateRole.cs`,
  `ContentService.Domains.cs`, `DomainMatching.cs`, `SeoService.cs` (three keys), `DynamicContentProperty.razor`,
  `PropertyEditor.razor` (one component), `ContentEditor.razor` and `UserEditor.razor` (one attribute each; the user
  page's saved event), `ContentTypeEditor.razor` (the save's tab step, the restored list, the saved event, the tab
  rename, Up/Down, the tab counts), `RoleEditor.razor` (the tab counts, a clear), `CultureDomains.razor`,
  `CultureDomainsContentContextMenu.cs`, `NotificationServiceExtensions.cs`, `ValidateService.cs`, the refusal lines
  of `UpdateMediaForm`, `CreateLanguage`, `SaveLanguageDictionary`, `GlobalSettings`, `AddTab`, `ChangePassword`,
  `UpdateRoles`, `ImageCropperPropertySettings`, `CurrentUserPanel`, `AddEditRedirect`, `NewSitemap`, `SeoRedirects`,
  `SeoSitemaps`; `validation.css` (one rule at the end); `.resx` keys appended (Core Shared, Content; Components
  Shared, Content, ContextMenus, Seo) and removed (`structure_contentTypeSaveError`, `contextMenus_domainsAndCulture`);
  `PublicTypes.txt` (four lines); `Docs/AdminUI.md`, `Services.md`, `Editors.md`.
- **At the merge** (onto 10r): the Media Picker's settings, which 10r gave the crop list, show the "Not saved"
  notification on a refused save as the Image Cropper's do (D273).
- **Release notes (D18):**
  - New: a property's validation, as in Umbraco: Value Required with a message of its own, and a pattern (presets for
    an email address, a number and a URL, or a regular expression) with a message of its own, on content types'
    and roles' properties; checked on every page, block and user save and as a value is entered. New API:
    `PropertyType.RequiredMessage`/`ValidationPattern`/`ValidationPatternMessage`, `PropertyPatterns`, `PatternMatch`,
    `ValidationFields.PropertyValidation`, `DynamicContentProperty.Property`, `NotificationServiceExtensions.ShowSaveRefused`,
    `PropertyValidationSetting`, `PropertyValidationSettings`, `NewSitemap.TakenRootContentIds`.
  - A refused save shows one "Not saved" notification on every admin form. `ValidateService.CanSave(item,
    validation)` now shows it (a plugin form that showed its own after it shows two: remove yours);
    `CanSave(item)` shows one notification with every message (it showed one per message).
  - Domains are checked when saved: an empty one, one that is not a host name, one longer than 350 characters, one
    another page or row has, and one without a language are refused with the reason (`ResultMessage.Field` `Url` or
    `LanguageId`); the admin panel saves a stored domain again only when it is changed. A domain in punycode now
    matches requests.
  - `AddEditRedirect` saves the redirect itself and closes with the saved one (a plugin that opened it and saved
    the result saves it twice: harmless, but drop yours); the SEO service's redirect refusals name `ToUrl`/`FromUrl`.
  - Breaking: text keys removed: `structure_contentTypeSaveError`, `contextMenus_domainsAndCulture`, `seo_editRedirect`
    (a translation drops them); the Culture and domains panel's title is `contextMenus_cultureAndDomainsOf` or
    `contextMenus_cultureOf`, the redirect panel's `seo_editRedirectOf`.

#### Phase 10u — Core and data follow-ups: async saves, import limits, dictionary key case, Radzen markup — DONE (2026-11-28)
The last round's Core and data part, built on branch `phase-10u` from `ecc42d80` (10m–10q merged), beside 10r, 10s
and 10t; decided the Umbraco way and recorded as D280–D289. This round's rule: every defect the audit finds in or near
the part is fixed, and a small Low elsewhere too.
- **ZA-387 (Low): no query runs synchronously in an async method (D285).** The content save's page and content type
  lookups, the language, media, audit and global-data saves, a content type's orphan clean-up, and the content
  delete's three `RemoveRange(query)` (which enumerated the query) use the `…Async` operators with the method's token.
  `tests/…/Data/AsyncQueryGuardTests` compiles the packages with Roslyn (a test-only `Microsoft.CodeAnalysis.CSharp`)
  and fails on any such query, also through `IZauberDbContext`; a fixture with every kind (an async lambda and local
  function, `RemoveRange(query)`), which must compile, proves it can fail. Listing the sync methods too found ZA-430.
- **ZA-361 (Low): a value longer than its column is refused, naming the field, on all three providers (D281).**
  `Data/ColumnLengths.cs` (internal) measures the change tracker's added rows and changed columns against the model's
  lengths in `SaveChangesAndLog`, after the before-save hooks (`shared_valueTooLong`, keyed to the field for a row the
  save names; `shared_valueTooLongOf` names the item of another row); a column with an index of its own holds 850 on
  SQL Server and 2,688 UTF-8 bytes on PostgreSQL (both seen failing); over 4,000 is no limit on SQL Server
  (`nvarchar(max)`). The content type import builds its pages first and refuses the whole package before anything is
  written (`content_importValueTooLong`, naming the item); a dictionary item's texts are checked before the item is
  saved. There is one import path (content types with their pages); media, the dictionary and settings have none.
- **ZP-041 adopted (D280): dictionary keys are found in any case.** `GetCachedAllLanguageDictionariesAsync` builds the
  per-language dictionaries (and the language map) with `StringComparer.OrdinalIgnoreCase`, keys trimmed, of two keys
  stored before D203 that differ only in case the first in ordinal order found; `DictionaryExtensions.Get`'s summary
  corrected (a missing key gives the key). Stored keys are kept as typed.
- **ZA-350 (Low): Radzen's markup that axe flagged, worked round (D282, D283).** The Editor Notes settings' HTML editor
  passes `TableStrings` (`Editors/Models/HtmlEditorTableTitles.cs`, public; keys `editors_htmlEditor*` appended to
  `Editors.resx`), so its nine table tools have names; `admin-accessibility.js` names the editors' colour pickers from
  their tool's title; the header's account menu is a menu button of ZauberCMS's (`Admin/Layout/UserProfile.razor` and
  `.razor.css`) instead of `RadzenProfileMenu`. No Radzen bump: 13.4.0 changes only charts, and these components are
  the same in 13.3.0, 13.4.0 and Radzen's main branch.
- **Found while building, fixed:**
  - **ZA-430 (Low)** an external sign-up whose provider gave no name got a user name from its email's word pair and
    the first free number, stepping by 1, 2, 3…, which reaches only some of the hundred numbers: a pair whose
    reachable numbers were taken looped for ever (seen: the test timed out at 60 s on the old code). Each number is
    tried once (one query for the pair's names), then an 8-character random suffix.
  - **ZA-431 (Medium)** the content type import's pages had `IsRootContent` false (not in the content tree), an empty
    `Path` and the package's URL as written (taken, or never matched): built as a save builds them (D286).
  - **ZA-432 (Low)** the content tree's unpublished, draft and binned page names were 3.3:1 (opacity 0.6), under
    WCAG's 4.5:1: italics at full contrast, the icon dimmed (D284).
- **`/audit changed`** over the phase (a fresh diff reviewer, a Core and a Components unit reviewer; the builder's
  browser walk with axe-core). Found and fixed, each with a test:
  - **ZA-433 (High, from the phase's ZA-431 fix)** an imported root page kept its package sort order, so one at 0 (or
    a tie, broken by id) became the page "/" shows instead of the site's home page: root pages come after the site's
    own, in the package's order (D286).
  - **ZA-434 (Low, older)** the export with content took every child whatever its type (imported as the package's
    type), the type's blocks and pages in the recycle bin, and never the pages' language (not loaded); a type imported
    without an alias gave its pages none (the phase's reorder); an element type's package imported its blocks as
    pages. Fixed as D286 says.
  - **ZA-435 (Medium, older)** with `EnablePathUrls` a new page's URL joined each ancestor's whole URL: root → a → b → c
    was "a/a/b/c", doubling per level, and refused once too long. Each ancestor's own segment is used.
  - **ZA-436 (Medium, older)** a role saved with one of the 125 picker icons longer than 20 characters failed on SQL
    Server and PostgreSQL (`Role.Icon` was 20; Identity saves outside D281's check): widened to 100 (D288, migration).
  - **ZA-437 (Medium, older)** an external sign-in whose provider name was taken (a second "Ada Lovelace") or had a
    letter Identity does not allow (an accent, an apostrophe) could never make an account: the name is used only
    when Identity takes it, else one is made from the email, compared as Identity compares (D289).
  - **ZA-438 (Medium, older)** Radzen's HTML editor toolbar could not be reached with the keyboard (every tool
    `tabindex="-1"`): the admin's script makes it a WAI-ARIA toolbar (D287).
  - **ZA-439 (Low)** the phase's and nearby edges: a length message for a block keyed to its page's field and naming
    no item; a dictionary item saved without its text refused for length; `ContentVersion.Snapshot` (5,000) refused
    on SQL Server where it is `nvarchar(max)`; a refused version not logged; a content type's lists (2,000 and 4,000
    characters: 51 allowed child types, some 30 tabs) widened to no length (D288); the account and Actions menus left
    `aria-expanded` after a navigation closed them, a click on the open account menu reopened it, its key script was
    never tried again, and its arrow, hover and focus ring were under 3:1 on the dark header; the tree's page state
    only seen (now also in hidden words); the media tree's thumbnail address had "??" (the resizer read no width and
    sent every image whole); the content editor's "unpublished changes" caption and the navigation item's id were
    under 4.5:1; docs and code said Radzen 13.4 (13.3.0 ships) and `ProfileMenuItem`'s `[Obsolete]` recommended
    `RadzenProfileMenu`; the guard's fixture did not compile and did not see `IZauberDbContext.SaveChanges`, async
    lambdas or local functions; a test that could not fail; Data.md said every write is checked (Identity's stores
    are not).
  - Accepted: one more `DetectChanges` per save (the check must see what the before-save hooks changed); suffixes the
    app adds (" (Copy)", "-1") are not fitted to their column (refused with the message; rare).
  - **Proposed:** **ZP-120** a dictionary text without a length (`LanguageText.Value` is 1,000 and indexed, so 850 on
    SQL Server), a migration (Phase 12).
- **Tests:** Core `Data/AsyncQueryGuardTests` (2), `Data/ColumnLengthTests` (16 on each of SQLite, PostgreSQL and SQL
  Server: each field of a type, values at their length, the SQL Server and PostgreSQL index limits, an older over-long
  column left as it is, a page, the import of a type field and of a page, another row named, a dictionary text, the
  SQL Server `nvarchar(max)` rule, the type's lists, a role icon), `Content/PathUrlTests` (ZA-435),
  `ContentDataTests` (`ZA431_…`, `ZA433_…`, three `ZA434_…`, on the three databases), `LanguageDictionaryTests`
  (three `ZP041_…`, on the three), `ExternalSignUpTests` (ZA-430, ZA-437); Components
  `Accessibility/RadzenMarkupTests` (the table titles and a site's Radzen translation, every icon tool of the Editor
  Notes editor named — seen failing without `TableStrings` —, the account menu button) and
  `SharedAccessibilityTests` (`ZA432_…` with the hidden words, the media tree's thumbnail address).
- **Verification:** Release build 0 warnings; full suite 2124 (all pass, none skipped; 2039 before) on SQLite, PostgreSQL, SQL Server LocalDB and Redis; template smoke test passes. Browser (dev site on port 5510, a scratch copy of the sample database with an administrator, its own headless Chromium so the other parts' browser was not disturbed): the header's account menu (click, Enter, ArrowDown, Escape back to the button, a second click closes it, a section change sets `aria-expanded` back, the white focus ring and hover; axe-core: nothing), the Radzen text editor and the Editor Notes settings (axe-core: nothing; the colour pickers named; Shift+Tab from selected text to Bold, the arrow keys, Home and End, Enter made the text bold), the content tree (italics, the hidden state words, axe-core contrast: nothing), the content type page refusing a 1,501-character description, and the front end's dictionary text with its key stored in lower case (`/deutsch`, `/espanol`). Not verified in a browser: the import (no admin screen calls it; tests), a role icon longer than 20 (tests on the three databases), `EnablePathUrls` (tests), an external sign-in (tests; no provider), the media tree's thumbnails (none at the sample's media root; a test checks the address), the dark theme beyond the tree's contrast.
- **Upstream (Radzen), ready to report** (worked round here; once Radzen ships a fix the workarounds can go):
  > **HtmlEditor and ProfileMenu fail axe and keyboard access (button-name, aria-command-name,
  > presentation-role-conflict, toolbar not reachable)** — Radzen.Blazor 13.4.0 (same in 13.3.0 and master).
  > 1. `RadzenHtmlEditorTableTools` passes `Title="@Strings.InsertRowAbove"` (and the other eight commands) from
  >    `TableStrings`, whose properties are null by default, so the toolbar buttons have no `title` and no name (axe
  >    `button-name`, critical). The table context menu already falls back to
  >    `Localize(nameof(RadzenStrings.HtmlEditorTable_InsertRowAbove))`; the toolbar buttons should do the same.
  > 2. `EditorColorPicker` puts `title=@Title` on a wrapper `div`; the `RadzenColorPicker` inside it renders
  >    `role="button"` with no `aria-label` (axe `aria-command-name`, serious). Pass the title on as the picker's
  >    `aria-label`.
  > 3. Every toolbar tool renders `tabindex="-1"` and the toolbar has no `role="toolbar"` or roving tab stop, so a
  >    keyboard user cannot reach any tool (WCAG 2.1.1). Make one tool `tabindex="0"` and move with the arrow keys
  >    (the WAI-ARIA toolbar pattern).
  > 4. `RadzenProfileMenu` renders its root `<ul role="presentation" tabindex="-1">` (axe `presentation-role-conflict`):
  >    a presentational element should not be focusable; drop the `tabindex` or the role.
- **For the merge:** shared files touched outside the new ones: `DbContextExtensions.cs` (the check before the first
  `SaveChangesAsync`, `RowsToSave`'s named count, a private method, `BuildPathAsync`'s URL segments),
  `ContentService.Save.cs`, `.ContentTypes.cs`, `.Delete.cs`, `.ImportExport.cs`, `LanguageService.cs`,
  `MediaService.cs` (one query in `SaveMediaAsync`, none of 10r's lines), `AuditService.cs`, `DataService.cs`,
  `ZauberSignInManager.cs`, `DictionaryExtensions.cs` (a summary), `ContentTypeDbMapping.cs`, `RoleDbMapping.cs` and
  the migration `WidenRoleIconAndTypeLists` (three providers and their snapshots), `TreeExtensions.cs`,
  `EditorNotePropertySettings.razor`, `UserProfile.razor` (rewritten, with `.razor.css`), `EntityActionsMenu.razor`
  (two lines), `ProfileMenuItem.razor` (its comment and `[Obsolete]` text), `ContentEditor.razor` and
  `NavigationItemEditor.razor` (a colour each), `admin-accessibility.js` (sections 3 and 4, the observer),
  `Directory.Packages.props` and the Core test csproj (the Roslyn package), `PublicTypes.txt` (a line), Core
  `Shared.resx` and `Content.resx`, Components `Editors.resx` and `Trees.resx` (keys appended at the end), and tests
  `ContentDataTests`, `LanguageDictionaryTests`, `ExternalSignUpTests`, `SharedAccessibilityTests` (tests added);
  Docs: `Services.md` (write path, import), `Standards.md` §3, `Data.md` (lengths), `FrontEnd.md` (`LanguageKeys`),
  `AdminUI.md` (account menu, HTML editor, tree names), AGENTS.md rule 5, this file (D280–D289 after D244, this
  section, a Status line) and `.audit/`.
- **At the merge** (onto 10v, after 10r and 10t): the media tree's thumbnail keeps 10r's `MediaThumbnail` (through
  the site's `IImageUrlGenerator`, signed when the site signs, D255), which had already fixed the `??width` address
  as ZA-400; ZA-439's test registers the generator and checks the one-"?" address. `AsyncQueryGuardTests` passes over
  10r's, 10t's and 10v's code with nothing to convert. No model drift on the three contexts
  (`has-pending-model-changes`). Tests: 2279 (all pass, none skipped).
- **Release notes (D18):**
  - A save of any entity through `SaveChangesAndLog` with a value longer than its column is refused with a message
    naming the field, on every provider: SQLite, which stored it, now refuses it as SQL Server and PostgreSQL did;
    on SQL Server a column with its own index (a name, a URL, an alias; a dictionary text has none since Phase 10x,
    D310) takes at most 850
    characters and on PostgreSQL 2,688 bytes of UTF-8, refused with that number instead of a database error.
  - Migration `WidenRoleIconAndTypeLists`: `ZauberRoles.Icon` 20 → 100; `ZauberContentTypes`'
    `AllowedChildContentTypes`, `AvailableContentViews`, `CompositionIds` and `Tabs` without a length (SQL Server and
    PostgreSQL; SQLite unchanged).
  - A content type package is checked whole before anything is imported; its pages are at the root after the site's
    own, below their parents and with unique, normalised URLs. An export with content holds the type's live pages
    (and those of the same type below them) with their language; not blocks, binned pages or other types' children.
  - With `EnablePathUrls`, a new page's URL is its ancestors' segments once (pages made before keep their URL).
  - `LanguageKeys` (and `GetCachedAllLanguageDictionariesAsync`) find a key in any case and without spaces round it.
  - An external sign-in whose provider name is taken or not allowed gets a made-up user name instead of failing; one
    with no name and a full word pair gets a random suffix.
  - The header's account menu is a button with a menu (same items), not `RadzenProfileMenu`; the content tree shows a
    page that is not published in italics instead of dimmed; Radzen's HTML editor toolbar is reached with Shift+Tab
    and the arrow keys. New: `HtmlEditorTableTitles` (public).
  - Breaking: none (no public signature changed; the behaviour changes above).

#### Phase 10v — image sizes recorded before 10r, checked once — DONE (2026-11-28)
ZA-405 (recorded by 10r), built on branch `phase-10v` from `2f7cca4` (10r merged), beside 10s, 10t and 10u (from
`ecc42d8`); decided the Umbraco way and recorded as D290, D291. No schema change, no UI change.
- **The one-off check (ZA-405, D290).** `Media/MediaSizeCheck.cs` (internal), run by `DailyJob` after its clean-up
  (five minutes after start-up, then daily, on the server where `Zauber:Jobs:DailyCleanup` is on): every JPEG, PNG
  and WebP item, recycled ones included, opened through the storage provider and probed with the resizer's codec
  (`IImageResizerService.GetCodec()`, D250's `OrientingImageCodec`); a recorded size that differs is replaced, 100
  items at a time through `SaveChangesAndLog` with the progress in the `GlobalData` row `ZauberMediaSizesChecked`
  (cursor, counts, `CompletedOn`). A missing or unreadable file is logged and left; a stopped run carries on; a
  refused batch is saved row by row; a done check does not run again (delete the row to run it again); with no
  storage provider, or one that cannot read its files back, it waits and tries again daily.
- **Reading a file back (D291).** `IStorageProvider.OpenFileAsync(url, cancellationToken)`, a default interface
  member that throws `NotSupportedException`; `DiskStorageProvider` opens a file under the web root only.
- **`doublecheck` and `/audit changed`** over the phase (a fresh diff reviewer and a unit reviewer, both read-only).
  Found and fixed:
  - **ZA-440 (Low, older, 10r's codec)** the orientation-aware codec copied a stream that cannot seek (a remote
    store's) into memory whole before ImageResize's `MaxSourceBytes` was checked: the copy stops at the limit now.
    Test: `OrientingImageCodecStreamTests.ZA440_…`.
  - **ZA-441 (Low, older, the installer)** found by the full test run (`DatabaseSetupTests` failed once, passed on
    the re-run): on Windows the installer's `appsettings.json` write (`File.Replace`) is refused while another
    process holds the file open (the configuration's file watcher, a virus scanner), and the installer then asked
    for the settings by hand. `AppSettingsWriter.WriteAsync` (async now) tries again five times, 200 ms apart. Test:
    `DatabaseSetupTests.ZA441_…` (the file held open, let go after 400 ms).
  - The check's own edges, before the commit: one refused row cost its whole batch (now saved row by row); a
    provider that cannot read its files back, or none, ended the check for good (now it waits and tries daily); a
    `NotSupportedException` for one file ended it (now that file's, once another was given back); a cancelled save
    read as refused; a file that hangs held the job (two minutes a file); an address with a query missed the
    extension test; an item given a new file of the same recorded size was matched by size only (the file size too).
- **Verification:** Release build 0 warnings; full suite 2128 (all pass, none skipped; 2094 before) on SQLite,
  PostgreSQL, SQL Server LocalDB and Redis; template smoke test passes (its installer writes the settings through
  the new `WriteAsync`). New tests: Core
  `Media/MediaSizeCheckTests` (on all three databases: a sideways JPEG, a recycled one and a WebP with no size read
  as shown, an upright PNG, a GIF and a PDF left; the flag stops a second run, deleting it runs again; a missing and
  a broken file left and the rest checked; more than one batch; a stopped run carries on after its cursor; the save
  hooks see the rows and a refusal finishes with the sizes left; `DailyJob` runs it; the disk provider opens nothing
  outside the web root; one refused row costs only itself), `MediaSizeCheckStorageTests` (a provider that cannot
  read its files back and a site without one wait; a provider failing for one file, `IOException` or
  `NotSupportedException`; an item given a new file while it is read) and `OrientingImageCodecStreamTests` (ZA-440).
  Dev site (port 5520, a scratch copy of `app.db`; JPEGs given EXIF orientation 6 recorded 1900 × 1501, one
  recycled, one missing, one upright): the site served at once; the daily job's first run, five minutes later,
  stored 1501 × 1900 for the two turned ones, left the missing and the upright one, logged the missing file, and
  wrote the row (checked 4, corrected 2, not read 1). No admin screen changed, so no browser walk.
- **For the merge:** shared files touched outside the new ones: `Jobs/DailyJob.cs` (`RunAsync` internal and split
  into the clean-up and the one-off step), `Providers/IStorageProvider.cs` (one member), `Providers/DiskStorageProvider.cs`
  (`OpenFileAsync`), `Settings/ZauberSettings.cs` (a doc comment on `DailyCleanup`), `Media/OrientingImageCodec.cs`
  (`SeekableAsync`'s limit), `Installer/AppSettingsWriter.cs` (`WriteAsync`, the retry) and its call in
  `Installer/Services/InstallService.cs`; tests: `ZauberTextResourceTests.cs` (one `NotText` line),
  `Installer/DatabaseSetupTests.cs` (the writer's tests async, one test); Docs: `Services.md` ("Background jobs"),
  `Standards.md` (§7, the storage provider line), `Installer.md` (the settings write), AGENTS.md (the
  background-jobs bullet), this file (D290, D291 after D256, this section, a Status line, the open-findings count,
  Phase 12's ZA-405 line) and `.audit/`.
- **Release notes (D18):**
  - Images uploaded before this version have their width and height checked once, in the background, by the daily
    clean-up (on the server where `Zauber:Jobs:DailyCleanup` is on, five minutes after start-up): a photo stored on
    its side now records the size it is shown at, so the rich-text image dialog and the media page are right. A
    missing file is logged and left. Rich text written before keeps the `width` and `height` it was given.
  - New: `IStorageProvider.OpenFileAsync` (a default member, so existing providers compile); a provider of your own
    implements it so its images are checked too (until it does, the check waits and tries again each day).
  - The installer's settings write on Windows waits a moment for a file another process holds open, instead of
    asking for the settings by hand.
  - Breaking: none.

#### Phase 10w — a tab shared with a composition, ordered as one — DONE (2026-11-28)
Built on branch `phase-10w` from `20d926e2` (Phases 10r and 10t merged), beside 10s, 10u and 10v. Recorded as D300.
- **ZA-429 (D300)** reproduced with the content type page's ordering moved, unchanged, into
  `Admin/Shared/TabPropertyOrder` (internal): eight of `TabPropertyOrderTests` failed with it (Up/Down did not pass
  the composition's properties; the page numbered the composition's with the type's, so the content page showed
  another order; a property added on the page sorted after the composition's at an equal number), and pass with the
  fix. The content type page and the content page order a tab with `TabPropertyOrder.Order`; Up/Down use `Move`, the
  page's open and Delete `Renumber`; a new property and one moved to another tab go at the tab's end; the
  compositions are taken in the type's order (`InTypeOrder`). `PropertyEditor` gives the focus back to the pressed
  Up/Down (`IconButton.FocusAsync`, new) and the page says the row's new place (`shared_propertyMoved`).
- **`/audit changed`** (the orchestrator as agent K and the browser round; a fresh diff reviewer; a Components unit
  reviewer). Nothing Critical or High. Found and fixed:
  - **ZA-450 (Low)** the content type page listed, and the content page used, only the 100 compositions updated
    last: a type with another one lost its properties on both pages. Both ask for every one (the content page for the
    type's own, by id). Test: `TabPropertyOrderTests.ZA450_…`.
  - **ZA-451 (Medium, older)** on a document type's page a composition's property could be renamed, its alias,
    switches and description changed: the save writes only the type's own, so the edit was dropped after "saved", and
    an emptied name refused the type's save. Those rows are read-only (Umbraco locks inherited properties), and the
    check for a name skips a composition's on a type. Tests: `FieldValidationTests.ZA451_…` (seen failing),
    `ContentTypePageFixTests.ZA451_…`; verified in the browser.
  - **ZA-452 (Medium, older)** Add Property with the System tab open put the property on the System tab, which shows
    none, and its empty name refused every save until a reload: it goes on the first other tab, shown
    (`ContentTypeTabs.TabForNewProperty`). Test: `ContentTypePageFixTests.ZA452_…`; verified in the browser.
  - **ZA-453 (Medium, older)** the address of a content type that is gone, opened from another type's page, kept that
    type and emptied its list of properties (Save would write it without them, Delete delete it): the page says the
    type does not exist and goes to Structure. Verified in the browser (a client-side navigation in one circuit).
  - **ZA-454 (Medium/Medium, older)** a copied content type kept its tabs' and properties' ids, so a type with a
    composition and its copy had two properties of one id (a duplicate `@key` on both pages): a copy gets ids of its
    own (`ContentTypeTabs.GiveNewIds`). Test: `ContentTypePageFixTests.ZA454_…`; a copy made in the browser has new
    ids; the failure itself was read in the code, not reproduced.
  - **ZA-455 (Low)** a composition's own page numbered its properties 1, 2, 3… when it opened and after a delete, so
    its next save moved the types' own properties that sat in its gaps: a run whose numbers already rise keeps them.
    Test: `TabPropertyOrderTests.ZA455_…`.
  - **ZA-456 (Low, older)** another composition for one taken off kept the count, so the page did not reload and
    showed the old one: it reloads when the set changes (`ContentTypeTabs.CompositionsChanged`). Test:
    `ContentTypePageFixTests.ZA456_…`.
  - **ZA-457 (Low, older)** a property whose editor is gone: the content type page added a notification on every
    render, and the role page failed (a dictionary lookup threw). One notification when the type opens; the role page
    shows the content type page's "not found" row with its delete. Verified in the browser.
  - **ZA-458 (Low)** the role page's Up/Down said nothing about where the row went: the same status region.
    Verified in the browser.
  - **ZA-459 (Low)** a content type's export listed its compositions in the database's order, which now decides
    ties: in the type's. Test: `ContentDataTests.ZA459_…` (seen failing on PostgreSQL).
  - Proposed: **ZP-140** a "Reorder" mode for a content type's properties and tabs (Umbraco's), **ZP-141** showing
    which composition order decides ties.
- **Verification:** Release build 0 warnings; full suite 2185 (all pass, none skipped; 2160 at 20d926e2) on
  SQLite, PostgreSQL, SQL Server LocalDB and Redis; the localisation, accessibility and public-API guards pass (no new
  public type). Browser (the dev site on a scratch copy of `app.db`, port 5530, Playwright): on Contact Us a property
  added on the Content tab it shares with "Heading & Block Content", moved up past the three composition properties
  and down again by keyboard (Enter, Space), the focus staying on the pressed button and the status region saying
  each new place, nothing at the top; saved, the composition's stored sort orders unchanged, the content page showing
  the same order; a second property placed between the same two composition properties (a shared number, the list
  deciding), saved and shown alike on both pages; Delete, Change tab (to the end), the composition's own page; the
  read-only composition rows, Add Property from the System tab, a gone type's address, a copy's ids, a gone editor on
  a type and a role, the role page's Up/Down; axe-core 4.10.2 found nothing on the content type page. Not run: the
  template smoke test (no csproj, packaging, template or start-up change); a screen reader itself; swapping a
  composition in the browser (the decision is tested).
- **For the merge (shared files outside the new ones):** `ContentTypeEditor.razor` (the tab's order, open, Up/Down,
  Delete, Change tab, Add Property, the compositions query and reload, a gone type, a copy, the gone-editor
  notification, the status region), `ContentEditor.razor` (the tab's order, the compositions query),
  `PropertyEditor.razor` (Up/Down focus, read-only composition rows), `RoleEditor.razor` (a gone editor, the status
  region), `IconButton.razor` (`FocusAsync`), `ContentTypeTabs.cs` (three methods), `ValidateContentType.cs` (one
  condition), `ContentService.ImportExport.cs` (the export's composition order); `Shared.resx` (two keys appended);
  `FieldValidationTests.cs`, `ContentDataTests.cs` (one test each); `Docs/AdminUI.md`.
- **At the merge** (onto 10s, after 10u and 10v): the content type page keeps 10s's "Discard changes?" snapshot
  beside 10w's missing-editor notice (both at load); the snapshot holds the properties whole, so a move by
  `TabPropertyOrder` (their sort orders) is an unsaved change (test: `TabPropertyOrderTests.ZA429_a_move_is_an_unsaved_change_to_the_content_type_page`).
  `AsyncQueryGuardTests` found nothing to convert. `IconButton.FocusAsync` is a member, and `PublicTypes.txt` lists
  types only. Tests: 2340 (all pass, none skipped).
- **Release notes (D18):**
  - Changed: on a tab a content type shares with a composition, Up/Down move the type's own property past the
    composition's; the content type page and the content page order such a tab the same way. At an equal sort order
    the type's own properties come first, then the compositions' in the order the type lists them (it was the
    composition updated last first); an export keeps that order.
  - Changed: a composition's properties are read-only on a document type's page (edits there were dropped), and an
    unnamed one no longer refuses the type's save; a copied content type gets new tab and property ids.
  - New: `IconButton.FocusAsync()`.

#### Phase 10x — a dictionary text without its index — DONE (2026-11-28)
ZP-120 (proposed by 10u's audit), adopted in part and built on branch `phase-10x` from `539758f0` (10m–10v merged),
beside 10w and 10y; decided the Umbraco way and recorded as D310. One schema change (three migrations), no new
setting, no public API change.
- **The index dropped, the length kept (ZP-120, D310).** `LanguageTextDbMapping` no longer indexes
  `LanguageText.Value`; migration `DropLanguageTextValueIndex` (SQL Server, SQLite, PostgreSQL, made by
  `migrations.ps1`; Up drops `IX_LanguageText_Value`, Down recreates it). The column stays 1,000 characters, as
  Umbraco's `LanguageTextDto.Value` is (`[Length(1000)]`, no index). D281's check takes its index limits from the
  model, so with no code change a text now holds its full 1,000 characters on SQL Server (850 before) and PostgreSQL
  (2,688 bytes of UTF-8 before, 896 Chinese characters), and 1,001 is refused on all three with the message under its
  language's box: "LanguageText.Value is 1,001 characters long; it can be at most 1,000." Nothing looked a text up
  by its value: the front end reads a language's texts into its cached dictionary and finds the key there (D280).
  The dictionary editor shows no limit or counter, as Umbraco's does not; the refusal under the box is the warning.
  ZP-120's other half, a text without a length, is not built (Umbraco keeps 1,000).
- **Found and fixed on the way:**
  - **ZA-460 (Low, older, 10p's `FieldMessage`)** found in the browser walk: the message under a dictionary language's
    box was cut off at the cell's edge ("…it can be at mos"), because a Radzen grid's `td` is `nowrap` with its
    overflow hidden. `.zauber-field-message` wraps (`validation.css`: `white-space: normal; overflow-wrap:
    anywhere`), in any cell. Verified in the browser: the message wraps onto two lines inside the cell (its
    `scrollWidth` equals its width).
  - **ZA-461 (Low, older)** found by the audit's diff reviewer: the dictionary grid's "Values" column and the Delete
    or Actions columns of the dictionary, languages, content list view, Culture and domains and redirects grids are
    bound to `Id` with a template, so their sort and filter worked on the hidden Guid (sorting "Values" ordered the
    items by id). They are neither sortable nor filterable now. Test: `GridColumnGuardTests` (a scan of every shipped
    `.razor` file; seen failing with one column put back). Verified in the browser: the three grids' headers.
- **`doublecheck` and `/audit changed`** over the phase (a fresh diff and unit reviewer, read-only, and the builder's
  browser walk): nothing Critical, High or Medium; ZA-461 and a missing release-notes line (written below) found,
  ZA-460 found by the walk. The reviewer confirmed that no code filters, orders or joins on a text's value, that
  each migration only drops and recreates the index, that no other column's limit changed, and Umbraco's DTO.
- **Verification:** Release build 0 warnings; full suite 2324 (all pass, none skipped; 2314 before) on SQLite,
  PostgreSQL, SQL Server LocalDB and Redis; template smoke test passes (its site migrates through the new migration).
  New tests: Core `LanguageDictionaryTests.ZP120_…` on all three databases (a 1,000-character text, ASCII and random
  Chinese, saved and found by its key in any case and the language's ISO code in another case; 1,001 refused with
  D281's message at 1,000, keyed to the language's box), seen failing with the index put back in the model (SQL
  Server: "at most 850" for both texts and the 1,001 message; PostgreSQL: "at most 896" for the Chinese one). CI does
  not set `ZAUBER_TEST_SQLSERVER`, so there the PostgreSQL case is the one that catches the index coming back.
  Components `GridColumnGuardTests` (ZA-461). Dev site (port 5540, a scratch copy of the sample database with an
  administrator): the migration ran at start-up and the table kept its primary key and its two foreign-key indexes;
  the dictionary panel with 1,001 random Chinese characters refused the save with the message under the English box,
  `aria-invalid` and the focus on it, the panel open; Ctrl+End and Backspace to 1,000, Save closed the panel and the
  item was listed; reopened, the text was the same 1,000 characters; axe-core (WCAG 2.1 AA) on the panel: nothing; no
  console errors. The dictionary, languages and redirects grids: Key, Name and the other data columns sortable and
  filterable, the Id-bound ones not; Key sorted by keyboard. Not run in a browser: SQL Server and PostgreSQL (the
  tests cover them); the content list view and Culture and domains grids (the guard test covers their markup).
- **For the merge:** shared files touched outside the new ones: `Languages/Mapping/LanguageTextDbMapping.cs` (the
  index line), the three model snapshots (three lines each), `wwwroot/css/validation.css` (two lines),
  `LanguageDictionaries.razor`, `Languages.razor`, `ContentListView.razor`, `Dialogs/CultureDomains.razor`,
  `Seo/SeoRedirects.razor` (one attribute pair on one column each); tests: `Languages/LanguageDictionaryTests.cs`
  (two tests appended); Docs: `Data.md` (lengths), this file (D310 after D291, this section, a Status line, 10u's
  release-notes line, Phase 12's 10u line) and `.audit/`.
- **At the merge** (onto 10w, after 10s, 10u and 10v): no code conflict; no model drift on the three contexts
  (`has-pending-model-changes`); `GridColumnGuardTests` (every shipped `.razor` file, 10w's included) and
  `AsyncQueryGuardTests` pass. Tests: 2350 (all pass, none skipped).
- **Release notes (D18):**
  - Migration `DropLanguageTextValueIndex`: the index `IX_LanguageText_Value` on `ZauberLanguageTexts.Value` is
    dropped (SQL Server, SQLite, PostgreSQL). A dictionary text now holds its full 1,000 characters on SQL Server
    (850 before) and PostgreSQL (fewer before for non-Latin text); a longer one is refused as before, with the limit
    1,000 on every database. Rolling the migration back recreates the index, which fails on SQL Server or PostgreSQL
    once a text longer than the index takes is stored.
  - A message under a field wraps inside a table cell instead of being cut off.
  - The Id-bound columns of the admin's grids (a dictionary item's values count, the Delete and Actions columns) can
    no longer be sorted or filtered; they sorted and filtered by the item's id.

#### Phase 10y — a tree item past "Show more" loaded, selected and scrolled to — DONE (2026-11-28)
ZA-417 (recorded by 10s), built on branch `phase-10y` from `539758f0` (10m–10v merged), beside 10w and 10x; decided
the Umbraco way and recorded as D320–D322. No schema change.
- **The level query (ZA-417, D320).** `ContentTreeLevelParameters` and `MediaTreeLevelParameters` gain `TargetId`,
  `Before` and `After`: the page around an item in the level the other parameters name (live or recycle bin, the
  media types asked for), as Umbraco's tree "siblings" endpoint; the result's `Skip` is how many come before it. The
  position comes from the level's own ordered query (`Core/Shared/TreeLevelTarget.cs`, internal), so ties and each
  database's ordering are the pages'.
- **The trees (ZA-417, D321).** `ContentTree` and `MediaTree` bring each level on the way to their `Value` (the page
  shown, by its `Path`) to the node in it: the pages up to it within ten pages, else a page of 100 around it with a
  "Show previous" row (`TreeLoadMore.Previous`, `shared_treeShowPrevious`); then select it and scroll to it
  (`BaseTree.ScrollToItemAsync`, the `data-zauber-tree-item` marker the content and media templates put on a node,
  `TreeExtensions.TreeItemAttribute`). The rows, splices and the reveal are `Trees/TreeLevelPages.cs` (internal). A
  navigation since wins over a reveal still loading.
- **Drawn again in order (D322).** Items put before drawn ones are drawn as a new tree (`BaseTree.RebuildAsync`,
  keeping the first node shown in place on the screen after "Show previous"), because Radzen keeps a level's items in
  the order it first drew them for the arrow keys and `aria-posinset`; a level is kept while its node is open (the new
  tree opens it as it was), dropped when it is closed, and not kept when it finished loading after a reload.
- **Found while building and fixed:** **ZA-470** (Low, older: D262's follow) a page under a list view (a blog's post)
  opened the list view in the tree, which then showed its pages: a list view is never opened. **ZA-471** (Low,
  older: ZA-161's row) "Show more" chosen with the keyboard (Enter on the row) left the page shown unhighlighted,
  Radzen having unselected its node: `BaseTree` draws once without the value, then with it.
- **`doublecheck` and `/audit changed`** over 539758f0+wt (a fresh diff reviewer and a unit reviewer of the trees and
  the query, both read-only; the builder's browser walks). Nothing Critical or High. Fixed: **ZA-473** (Medium, older:
  since 10s's follow) a root page with pages always had Radzen's `Expanded`, so once the editor closed it with its
  arrow the follow could not open it again for a page under it, and reopened its pages were out of the arrow keys'
  reach: a root page closed stays closed until opened, or until the page shown is under it, and follows `TreeState`
  like the others. And the phase's own edges: an item whose ancestor is past its level's "Show more" was not reached
  (each level of the `Path` is brought to its node); an older reveal could finish last and replace a newer one's
  level; a node at 50–99 reached from far away got a part-way page with "Show previous" (the first page now); the
  position was searched twice for a page around an item (once now); a level loaded across a reload was kept over it;
  a level kept after its node was closed no longer showed changes no `AppState` event brought (dropped on close, as
  before); the docs named an internal constant and did not say how the readers finish. **Recorded: ZA-472** (Low,
  Phase 12, Radzen): a tree drawn again starts its arrow keys at its first node, and a removed "Show more" row stays
  a dead stop for them in a child level (Radzen has no way to set the focused node, and a child's `Dispose` leaves it
  in the keyboard list). **Proposed: ZP-160** (make `TreeLevelPages` public for a plugin's own tree; owner decision,
  public surface).
- **Verification:** Release build 0 warnings; full suite 2358 (all pass, none skipped; 2314 before) on SQLite,
  PostgreSQL, SQL Server LocalDB and Redis. New tests: Core `Shared/TreeLevelTargetTests` (on all three databases:
  the 101st child at its position and the page around it as the tree's pages have it; the page stops at the level's
  ends; ties of sort order and creation time give each item the pages' position; binned pages and blocks not counted,
  a binned page found in the bin; another level gives nothing, the root pages are a level, `Ids` is not paged; media
  in name order with names alike, the type filter and a binned item; the media bin's newest-first top). Components
  `Shared/TreeRevealTests` (the rows: up to the item's page, the ten-page bound both sides, a page around a far item
  between "Show previous" and "Show more" read with one search, both rows paging on, down to an item before a page
  around another, the first page for a node on it (5, 75, 99), a reveal for an item no longer shown changes nothing,
  the levels of a `Path`, nothing loaded for an item shown or elsewhere, a row gone loads nothing; the trees: the
  101st child selected as its level opens and after it was drawn (and scrolled to), a page far down shown in order
  with "Show previous" (`aria-posinset`, the new tree, the place kept), the media tree's 101st item, a page whose
  parent is past its level's "Show more", a level read before a reload not kept, ZA-470, ZA-471, ZA-473); each
  regression test was seen failing with its fix taken out. Dev site (port 5550, a scratch copy of `app.db` with a
  160-page and a 1,300-page level, three pages under the 151st, a 160-item media folder), Playwright: the 151st page by
  its address, Back, a link and Forward selected and in view (the sidebar scrolled, the page not); the 1,201st of
  1,300 by its address and by a link from a drawn level: a page around it with "Show 100 previous (1150 not shown)",
  `aria-posinset` 52 of 102; "Show previous" by mouse (the first node kept at the same place on the screen) and by the
  keyboard (in order; the arrow keys then start at the first node, ZA-472); "Show more" after it; Back to the 6th: the
  first page; the 151st media item; a page under the 151st page; the blog's post (the list view stays closed);
  Website closed by its arrow then a link under it (opened, selected), reopened by the arrow and reached by the keys;
  "Show more" by the keyboard keeps the page selected; axe-core on the content tree with "Show previous" and on the
  media tree: no violations.
- **For the merge:** shared files touched outside the new ones: `Trees/BaseTree.razor` (`RebuildAsync`,
  `ScrollToItemAsync`, the ZA-471 re-select, the RadzenTree value through `@bind-Value:get/set`), `BaseTree.razor.js`
  (`scrollToItem`, `rememberPlace`, `restorePlace`), `Trees/ContentTree.razor`, `Trees/MediaTree.razor`,
  `Core/Extensions/TreeExtensions.cs` (`ShowMoreText` for "Show previous", the marker, the row's icon),
  `Resources/ZauberText/Shared.resx` (one key appended); Core: the two `*TreeLevelParameters` (three properties
  each), `ContentService.Trees.cs`, `MediaService.GetMediaTreeLevelAsync`, `TreeLoadMore.cs` (`Previous`, `Before`),
  the two interfaces' doc comments; Docs: `AdminUI.md` ("Tree data", the follow bullet), this file (D320–D322 after
  D291, this section, a Status line, the open-findings count, Phase 12's lines) and `.audit/`.
- **At the merge** (onto 10x, after 10w): `TreeExtensions` keeps 10r's signed `MediaThumbnail`; `Shared.resx` keeps
  10w's keys and these; `AsyncQueryGuardTests` and `GridColumnGuardTests` pass over this part's code. Tests: 2394
  (all pass, none skipped).
- **Release notes (D18):**
  - The content and media trees show the page or media item open even when it is past its level's "Show more" (the
    101st page, or a page under the 150th category): the level loads up to it (at most ten pages), else a page of 100
    around it with "Show previous" above; the tree selects it and scrolls to it.
  - New (additive): `TargetId`, `Before` and `After` on `ContentTreeLevelParameters` and `MediaTreeLevelParameters`
    (the page around an item); `TreeLoadMore.Previous` and `TreeLoadMore.Before(level, parentId)`;
    `BaseTree.RebuildAsync(keepInPlace)` and `BaseTree.ScrollToItemAsync(id)`; `TreeExtensions.TreeItemAttribute` (the
    content and media templates put `data-zauber-tree-item` on each node). A tree of your own built on `ContentTree`
    or `MediaTree` that binds `Value` gets the behaviour; a replaced content or media service that ignores
    `TargetId` leaves the trees as they were.
  - A tree node closed and opened again loads its pages again, as before; the pages loaded with "Show more" are kept
    while it stays open. A root page the editor closes stays closed when the tree reloads, and opens again for a page
    under it (ZA-473). A list view no longer opens in the tree for a page in its list (ZA-470). "Show more" chosen with
    the keyboard keeps the page's node selected (ZA-471).
  - New text key `shared_treeShowPrevious_other` ("Show {0} previous ({1})"): a translation adds it.
  - Breaking: none.

#### Phase 10z — Reorder on the content type page, the composition order shown — DONE (2026-11-28)
Built on branch `phase-10z` from `a22b41aa` (rework-2026 after 10m–10w), beside 10x and 10y. Recorded as D330, D331.
- **ZP-140 (D330)** adopted Umbraco's way: a "Reorder" button on the content type page (Umbraco's Design view
  "Reorder") lists every tab with its properties (`ContentTypeReorder`); the type's own are moved by a drag handle
  (SortableJS, in their own list), by Up and Down or by typing the sort order; a composition's are shown fixed with
  "From {composition}". The moves are `TabPropertyOrder.MoveTo` and `MoveTabTo`, on a generic core
  (`MergedSortOrder<T>`, internal) that D300's property moves now use too; the tabs of both pages are ordered by
  `TabPropertyOrder.MergedTabs`, which gives the order they had. Up, Down and a typed number keep the focus on the
  control (the view gives it back after the row moves) and say the new place.
- **ZP-141 (D331)** adopted: the type's compositions listed in Reorder in the order that decides a tie, with Up, Down
  and a handle (`MoveCompositionTo`, `TakeCompositions`); the order saved and read back (a test on the three
  providers).
- **ZA-480 (Low, older), found while building:** the compositions box replaced the type's composition order with the
  order the box gave, and a composition chosen or taken off there changed the page's tabs and properties only after
  the save (a removed one's stayed, a new one's did not show). The box keeps the type's order, a new one last, and the
  page follows it at once; the type's own property on a removed one's tab keeps that tab, made the type's own (the
  audit found it hidden, an unnamed one refusing the save from no tab). Tests: `ContentTypeReorderTests.ZA480_…` (two),
  `ZP141_the_compositions_box_keeps_…`; verified in the browser.
- **`doublecheck`, then `/audit changed`** (the orchestrator as agent K and the browser round; a fresh diff reviewer; a
  Components unit reviewer). Nothing Critical or High. The phase's own edges, fixed before the commit: Enter in a
  sort order box sent the page's form (the type saved); after a drag, or a box left by a click, the focus jumped back
  to the control used before; a tab's list was named by the tab's id (two copied before ZA-454 share one); the view's
  lists were never let go. Found and fixed:
  - **ZA-481 (Low, older)** the tab of the type's own that the save makes for a property on a composition's tab
    (D275) took that tab's number and, the type's own coming first at a tie, jumped ahead of another composition's tab
    of that number on both pages: it stays where the composition's tab was (`ContentTypeTabs.KeepPlaces`, through
    `MoveTabTo`). Test: `ContentTypeReorderTests.ZA481_…`.
  - **ZA-482 (Low, older)** the content page kept a type's compositions after the type lost them (a reload showed
    their tabs, empty): it takes them again each time. Verified in the browser (About, its type's compositions taken
    off in another tab, the page saved: only System and Versions).
  - **ZA-483 (Low, older)** Add Tab, Edit Tab and Delete Tab could show another tab (the shown one kept its number,
    not its tab): the tab added or edited is shown, after a delete the one at its place.
  - **ZA-484 (Low, older)** a new tab's default sort order was the type's own tab count + 1, which could put it
    between the tabs: after every tab shown, the compositions' too (`NextTabSortOrder`, as Umbraco's last + 1). Test:
    `ContentTypeReorderTests.ZA484_…`; the browser.
  - **ZA-485 (Medium, older)** every content picker rendered one list id (as every media picker, and the tag editor),
    and `SortableList` attached its drag to the first element of that id: a second picker on a page could not be
    dragged and the first had several drags; duplicate ids fail WCAG 2.1 4.1.1. `SortableList` gives the script its
    element, and the pickers and the tag editor no fixed id. Verified in the browser: the Sort panel's list drags (the
    two-picker page read in the code, not reproduced).
  - **ZA-486 (Low, older)** a `SortableList` that left the page was never destroyed, so SortableJS kept its element:
    it is destroyed when the list is disposed (the Reorder view lets its lists go too).
  - Proposed: **ZP-170** a move keeps every sort order it does not have to change (Umbraco's neighbour + 1): today a
    move renumbers the run it is in (D300), so a move and its reverse can leave numbers changed ("Discard changes?" on
    a page that looks as loaded), and one Up on a composition's own page renumbers its tabs. Needs the owner: it
    refines D300.
- **Verification:** Release build 0 warnings; full suite 2358 (all pass, none skipped; 2340 at `a22b41aa`) on SQLite,
  PostgreSQL, SQL Server LocalDB and Redis; the localisation, accessibility and public-API guards pass (one new public
  type, `ContentTypeReorder`, in `PublicTypes.txt`). Browser (the dev site on a scratch copy of `app.db`, port 5560,
  Playwright): on Contact Us, Reorder by keyboard only (Enter, Space): a composition moved up and the tie between two
  compositions' tabs at 1 swapped, the Form tab moved past both, the focus on the pressed button and each move said;
  a property on the shared Content tab moved by Up, by a drag of its handle, by a typed number (Enter moved it, nothing
  saved); a composition's row not draggable; "Done reordering" showed the tabs in the new order; "Discard changes?"
  on leaving; saved, reloaded, the content page's tabs and properties in the same order; the Meta composition's own
  page reordered and saved; a refused save (an unnamed property) went back to the tabs with the message focused; the
  compositions box (ZA-480, a property kept on a removed composition's tab), the content page after its type lost its
  compositions (ZA-482), Add, Edit and Delete Tab (ZA-483), a new tab's default (ZA-484), the Sort panel's list
  (ZA-485); axe-core 4.10.2 found nothing (WCAG 2.0/2.1 A, AA) on Reorder in the light and the dark theme (its
  best-practice page rules report the same three as on the tabs). Not run: the template smoke test (no csproj,
  packaging, template or start-up change); a screen reader itself; two pickers of a kind on one page (read in the
  code); a heap measurement for ZA-486; Firefox or touch dragging.
- **For the merge (shared files outside the new ones):** `ContentTypeEditor.razor` (the Reorder button, the view in
  place of the tabs, not re-indented; the compositions box; the tabs ordered by `MergedTabs`; a refused save's
  property message leaves Reorder; Reorder off when a type loads; the save keeps a new own tab's place; Add, Edit and
  Delete Tab), `ContentEditor.razor` (its tabs by `MergedTabs`, its compositions taken again), `TabPropertyOrder.cs`
  (on the new core, new methods), `ContentTypeTabs.cs` (two methods), `SortableList.razor` and `.razor.js` (the
  element, destroy), `ContentPickerProperty.razor`, `MediaPickerProperty.razor`, `TagEditor.razor` (no fixed list id),
  `Structure.resx` (15 keys appended), `PublicTypes.txt` (one line), `ContentDataTests.cs` (one test);
  `Docs/AdminUI.md`.
- **At the merge** (onto 10y, after 10x): no code conflict; `PublicTypes.txt` gains `ContentTypeReorder` beside
  10y's (which added none). Reorder writes the page's own `ContentType.Tabs`, `CompositionIds` and properties, which
  10s's snapshot compares (`ContentTypeReorderTests.ZP140_every_move_in_reorder_is_an_unsaved_change_…`).
  `AsyncQueryGuardTests` and `GridColumnGuardTests` pass. Tests: 2412 (all pass, none skipped).
- **Release notes (D18):**
  - New: a "Reorder" mode on the content type page, as Umbraco's: every tab and property in one view, the type's own
    moved by dragging, by Up and Down or by their sort order, a composition's shown where they sit; the type's
    compositions listed in the order that decides a tie between two of theirs, with Up and Down to change it.
  - Changed: choosing or taking off a composition in the compositions box shows or takes away its tabs and
    properties at once, and keeps the order the type lists its compositions in (a newly chosen one last); it was the
    box's order. A property on a removed composition's tab keeps that tab as the type's own.
  - Changed: a new tab's default sort order puts it after every tab shown; the tab a type gets at its save for a
    property on a composition's tab stays where that tab was; Add, Edit and Delete Tab show the tab they acted on.
  - Fixed: a second content or media picker (or tag editor) on a page can be reordered by dragging; their lists no
    longer share one id. `SortableList` destroys its drag when it leaves the page.
  - New public component: `ZauberCMS.Components.Admin.StructureSection.ContentTypeReorder` (the content type page's
    view; not an extension point). No breaking change.

#### Phase 10y-2 — the tree paging helper public, Radzen's tree keys reported — DONE (2026-11-28)
ZP-160 and ZA-472 (both from Phase 10y), built on branch `phase-10y-2` from `7efed56b` (rework-2026 after 10m–10y),
beside 10z (the content type page's Reorder mode, which does not touch the trees); decided the Umbraco way and
recorded as D340, D341. No schema change, no package change.
- **ZP-160 adopted (D340).** `TreeLevelPages` (`Rows`, `LoadPageAsync`, `RevealAsync`, `LevelsTo`),
  `TreeLevelRequest` and `TreeLevelChange` are public in `ZauberCMS.Components.Trees` (three lines in
  `PublicTypes.txt`), tidied before they freeze: the request is `(Skip, Take)` with `TargetId` an init property
  (`Before` and `After` dropped: never set); the ten-page bound and the 50 before an item stay internal; argument
  checks; XML docs that state the contract (the whole page answered, the position read from the level's own ordered
  query). `ContentTree` and `MediaTree` pass only `TargetId`. The standard template marks `TreeStub` and `TreeBranch`
  nodes (`data-zauber-tree-item`), so a tree of them scrolls to one. [AdminUI.md](AdminUI.md) "Tree data": how a
  plugin's tree pages and follows the item shown, with a product tree whose `@code` is
  `tests/ZauberCMS.Components.Tests/Shared/ExampleProductTree.cs` line for line (a test keeps the two the same).
- **ZA-472 kept open for Radzen (D341).** Radzen.Blazor 13.4.0 is the latest on nuget.org, and `RadzenTree` and
  `RadzenTreeItem` are the same in 13.3.0, 13.4.0 and its master branch (source compared); no public API sets the
  focused node or keeps the keyboard list right, and the script routes are not robust (D341). Two tests describe the
  right behaviour, seen failing and skipped (`TreeRevealTests.ZA472_…`: a tree drawn again keeps the arrow keys on
  their node; "Show more" by the keyboard leaves them on the first item loaded); AdminUI.md says what an editor meets
  meanwhile.
- **`doublecheck` and `/audit changed`** over 7efed56b+wt (a fresh diff reviewer and a unit reviewer of the trees,
  read-only; then each verified the other's finding and its fix, and their leftovers were fixed too). Nothing
  Critical, High or Medium. Fixed: **ZA-490** (Low, older: Phase 10y) a level was marked as brought to the item shown
  before its queries ran, so a navigation that cut the reveal short left the mark, and going back to that item (or to
  another page under the same node past "Show more", which the mark made the new page's pass skip) loaded and
  selected nothing: the trees' reveal goes on while its node is on the way to the page shown, and takes its mark off
  when a navigation has taken it off that way. **ZA-491** (Low, older: the top level's copy since D26, Phase 10y's
  root "Show previous") two loads on one level at once could lose one or undo it: the top level was drawn from a copy
  made after each load, so a load that ended after another went into the list the copy was made from; a reveal could
  put a page around an item a load meanwhile had brought into the rows; and a reveal whose row the editor's "Show
  more" took gave up. The trees now draw each level's own list, changed in place (a load on a level reloaded or
  closed meanwhile draws nothing); the helper leaves rows that hold the item alone and looks at the rows again when
  its row was taken. A first try, a stable list drawn as a copy, put a "Show previous" page after the others:
  `RebuildAsync` draws before the parent hands over the new copy; the race test caught it. **ZA-492** (Low, older:
  D26, plugins only) a tree given its top level by its caller reloaded only that level's flags on a change, and its
  open nodes kept levels the tree no longer held ("Show more" in one did nothing, its children lost their arrows): it
  is drawn anew, so each open node loads its level again. And the phase's own edges: the docs example kept a product
  selected on a page with no product, asked to scroll to one not in the level, could lose a load and have a reveal
  overwritten by its first page; the helper's docs claimed a reload was noticed and did not say the query answers the
  whole page; `BaseTree.ScrollToItemAsync`'s docs and its script named only the content and media templates;
  AdminUI.md's ZA-472 caveat, parameter names and how a plugin loads a level again; tests added for the ten-page bound
  before the rows, a reveal overtaken after its second query, the argument checks, the marker, the scroll after a page
  around, and a test that keeps the docs' `@code` and the tested component the same. **Proposed:** ZP-180
  (`TreeAddressFollower` public, so a plugin's section tree follows Stay too), ZP-181 (the level position helper
  public for a plugin's own query). Declined in D340: `CancellationToken` overloads on the helper.
- **Verification:** Release build 0 warnings; full suite 2414 (2412 pass, 2 skipped: the two ZA-472 tests; 2394
  before) on SQLite, PostgreSQL, SQL Server LocalDB and Redis. New tests in `Shared/TreeRevealTests` (with
  `Shared/ExampleProductTree.cs`, the docs' example): the plugin tree selects and scrolls to a product past "Show
  more", shows one far down in order with "Show previous" (the place kept, `aria-posinset`, the scroll), keeps the
  product selected after "Show more" by the keyboard, selects nothing on a page with no product, loads "Show previous"
  and "Show more" chosen at once; the standard template marks a stub and a branch; the docs example is the tested
  code; the helper refuses null arguments, keeps the ten-page bound before the rows, leaves the rows when overtaken
  after its second query; ZA-490 (two), ZA-491 (three), ZA-492, each seen failing without its fix (ContentTree's on
  the original file; `MediaTree` has the same code, read, not tested apart); the two ZA-472 tests, seen failing and
  skipped. Dev site (port 5570, a scratch copy of 10y's database with a 160-page and a 1,300-page level), Playwright,
  on the final build: the content tree as 10y left it, by the keyboard ("Show previous" on a page around the 1,201st:
  in order, the focus back on the tree at its first node; "Show more" in Archive: the focus on the removed row,
  ArrowDown to the 101st, as D341 records); the docs' example compiled from AdminUI.md into the dev site as a plugin
  nav in Settings, its query answering after 30 ms (temporary files, not committed): a product past "Show more" by its
  address (a page around it, selected, in view), End and Enter on "Show more", "Show previous" by the mouse, both rows
  clicked at once (302 rows in order), a click, a link far back, Back, a page with no product (nothing selected);
  axe-core on the content tree, the products tree and the Settings, Users, Structure and Media sidebars: no
  violations. Not run: the template smoke test (no csproj, package, template or start-up change); a screen reader.
- **Upstream (Radzen), ready to report** (ZA-472; until Radzen fixes it, the content and media trees and a plugin's
  tree on `BaseTree` draw a new tree for items put before drawn ones, D322):
  > **RadzenTree: a new tree's keyboard focus starts at its first node, and a removed child stays in the arrow keys'
  > list** — Radzen.Blazor 13.4.0 (the same in 13.3.0 and master).
  > 1. `RadzenTree.OnInitialized` sets `focusedIndex` from `SelectedItem` or `Value`, but no `RadzenTreeItem` has
  >    registered yet (items register in their own `OnInitializedAsync`), so `CurrentItems` is empty and the index is
  >    always 0. A tree drawn with a node selected starts its arrow keys at its first node; the WAI-ARIA tree pattern
  >    puts the focus on the selected node. A click selects a node (`SelectItem`) without moving the focus either.
  >    Set the index once the items have registered (`OnAfterRender(firstRender)`, or the first `SelectItem` before
  >    any key), and add a public way to move the focus, e.g. `public void FocusItem(object value)`.
  > 2. `RadzenTreeItem.Dispose` removes a child only from its parent's `items`; it stays in `CurrentItems` (only a
  >    root item leaves it, through `Tree.RemoveItem`). After a node's children change (a "load more" row replaced by
  >    the next page) the arrow keys stop on the removed item: `aria-activedescendant` names an element that is gone
  >    and no node shows the focus. Its position also offsets later inserts (`IndexOf(ParentItem) +
  >    ParentItem.items.Count`) and the range `Toggle`/`ExpandCollapse` remove on collapse (`items.Count` from the first
  >    child), which then leaves live entries behind. `Dispose` should remove the item, and any of its descendants still
  >    listed, from `CurrentItems` and keep `focusedIndex` on the same node.
  > 3. A new root item is appended to `CurrentItems` and a new child placed by its parent's count, in the order items
  >    register, so items rendered before existing ones (a "load previous" page) are reached after them by the arrow
  >    keys and counted after them by `aria-posinset`.
  > Patch outline: (a) keep the focused item, not an index (`RadzenTreeItem? focusedItem`; the index read from
  > `CurrentItems` when a key needs it); after the first render, focus the selected item when no key has moved the
  > focus; add `FocusItem`. (b) Build `CurrentItems` on demand from the roots and each expanded item's children in the
  > order they are rendered (the order of `Data` / `TreeItemSettings.Data`), invalidated when an item registers, is
  > disposed, expands or collapses, so no insert position is computed. (c) `Dispose` invalidates it and drops the
  > focus to a neighbour when it held it. Radzen fixed a related insert index in 2024 (radzenhq/radzen-blazor#1596).
- **For the merge:** shared files touched outside the new ones: `Trees/TreeLevelPages.cs` (public, docs, the
  re-checks), `Trees/ContentTree.razor` and `Trees/MediaTree.razor` (`TargetId` only, the reveal's mark, the level
  list drawn itself, a given top level drawn anew on reload), `Trees/BaseTree.razor` and `BaseTree.razor.js` (a doc
  comment each), `Core/Extensions/TreeExtensions.cs` (the marker on stubs and branches), `PublicTypes.txt` (three
  lines); tests: `Shared/TreeRevealTests.cs`, new `Shared/ExampleProductTree.cs`; Docs: `AdminUI.md` ("Tree data"),
  this file (D340, D341 after D322, this section, a Status line, the open-findings line, Phase 12's ZA-472 lines) and
  `.audit/`.
- **At the merge** (onto 10z): no code conflict; `PublicTypes.txt` has the three tree types beside 10z's
  `ContentTypeReorder`; `AsyncQueryGuardTests` and `GridColumnGuardTests` pass. Tests: 2432 (2430 pass, 2 skipped: the
  two `TreeRevealTests.ZA472_…`, as above).
- **Release notes (D18):**
  - New (additive): `TreeLevelPages`, `TreeLevelRequest` and `TreeLevelChange` are public in
    `ZauberCMS.Components.Trees`: a tree of your own on `BaseTree` shows a level a page at a time with "Show more" and
    "Show previous" and brings it to the item it shows, as the content and media trees do (Docs/AdminUI.md "Tree
    data" has an example).
  - The standard tree template (`TreeExtensions.CreateStandardTreeTemplate`) puts `data-zauber-tree-item` on
    `TreeStub` and `TreeBranch` nodes, so `BaseTree.ScrollToItemAsync` finds them.
  - Fixed: a page or media item whose reveal in the tree a quick navigation cut short is shown when you go back to it
    or to another page under the same node (ZA-490); two loads on one tree level at once both show (ZA-491); a
    `ContentTree` or `MediaTree` given its top level by your code keeps working in its open nodes after a content or
    media change (ZA-492).
  - Breaking: none (the three types were internal).

#### Phase 10z-2 — a move keeps every sort order it does not have to change — DONE (2026-11-28)
Built on branch `phase-10z-2` from `0ecb465b` (rework-2026 after 10m–10z), beside 10y-2 and a read-only UI survey.
Recorded as D350.
- **ZP-170 (D350)** adopted Umbraco's way. `MergedSortOrder<T>.MoveTo` (internal) numbers only the moved row (its
  previous neighbour's sort order + 1, 0 when first) and the type's own after it while they tie with it or fall below
  it, until a gap, as Umbraco's sorter (`content-type-design-editor.element.ts`, "Adjust everyone right after, until
  there is a gap"); a composition's row is never written, and the type's own stop at the next composition row's number,
  the list's order deciding there (`KeepTies`: only the places of those that share a number change; before, the whole
  run's did). D300's `Renumber` is gone: opening a type and deleting a property number nothing. `RememberedSortOrders`
  and `ISortOrderMemory<T>` (internal, `Admin/Shared`): the page remembers its own rows' numbers and list places when
  its "Discard changes?" remembers what it loaded or saved (D260) and is told of every number a move writes; a move
  back to the order before the moves, or to the loaded order, gives the numbers and the list places back. Both views
  use it: the design view's Up/Down (`SortProperty`) and Reorder (a private cascading parameter, so
  `ContentTypeReorder`'s public parameters are unchanged). A typed number still writes only its row.
- **Tests:** `MinimalSortOrderTests` (13: the writes of Up/Down, of the run after a move, of a drag either way and of a
  typed number; every row of 2–5 moved to every place and back with no change; Umbraco's numbering alone leaving a
  change, which is why the page remembers; a move undone past a composition's rows, its list order included; a tab
  moved and back, also after Edit Tab; a composition's own page keeping its gaps; a number set by hand given back
  after a move bumped it, the loaded numbers after a move back as loaded, a number no move wrote kept; 400 random
  sequences checking each move's landing place, its writes, the composition's numbers, the content page's order and
  the undo). `TabPropertyOrderTests`: the four tests of the renumbering at opening rewritten for D350 (ZA-455's now
  checks that a composition's own page keeps its gaps through moves); the tie rules and the moves past a composition's
  rows unchanged and passing, as `ContentTypeReorderTests`. Two mutations (no list places given back; no stop at the
  composition's number) are caught.
- **`doublecheck`, then `/audit changed`** (the orchestrator as agent K and the browser round; a fresh diff reviewer;
  a Components unit reviewer, with thousands of random tab and property sequences, two compositions and negative
  numbers included, in a throwaway worktree). Nothing Critical or High, nothing older found. The phase's own edges,
  fixed before the commit: a number set by hand outside Reorder's box (the design view's box on a composition's page,
  Edit Tab's sort order) was not known as the row's own, so a move that bumped it and its undo gave the loaded number
  back (the memory now notices by itself a number no move wrote, and Reorder's calls to tell it went); a move back to
  the loaded order gave a number set by hand on a row no move wrote its loaded one (only the rows a move wrote are
  given numbers back); Edit Tab's copy of a tab was a row the memory did not know (tabs by id); the random test checked
  a move's direction, not where the row landed. Checked, not a finding: an own tab's number passes the System tab's
  100 only after about a hundred saved moves to the end (Umbraco's sorter drifts the same way; both pages then show it
  after System alike).
- **Verification:** Release build 0 warnings; full suite 2425 (all pass, none skipped; 2412 at `0ecb465b`) on SQLite,
  PostgreSQL, SQL Server LocalDB and Redis; the localisation, accessibility and public-API guards pass (no new public
  type, no new text). Browser (the dev site on a scratch copy of `app.db`, port 5580, Playwright): on Contact Us
  (Intro and Outro added on the Content tab it shares with "Heading & Block Content", Note on Form, saved), the design
  view by keyboard (Enter on Up, the focus kept, the move said): Intro up past the composition's Content wrote only
  Intro (4 → 3, Outro's 5 kept), and down again gave the loaded numbers back, with no "Discard changes?" on leaving;
  Reorder by keyboard: each own row up and back and down and back, the Form tab up (0) and back (4), Outro dragged to
  the top (0) and back: the loaded numbers, no question on leaving; one move not undone: the question asked; saved,
  then a move and its undo: no question; reloaded, the content page's Content tab in the type page's order (Heading,
  Sub Heading, Outro, Content, Intro). The "Heading & Block Content" composition's own page: one Up wrote Content and
  the one it then tied with (2, 3), undone 1, 2, 3; a number set by hand (in Reorder's box, and in the design view's),
  a move that bumped it and its undo: the number set by hand kept; set back: no question. Not run: the template smoke
  test (no csproj, packaging, template or start-up change); a screen reader; Firefox or touch dragging; axe-core (no
  markup changed).
- **For the merge (shared files outside the new ones):** `MergedSortOrder.cs` (the core rewritten), `TabPropertyOrder.cs`
  (an optional memory on `Move`, `MoveTo`, `MoveTabTo`; `Renumber` gone), `ContentTypeEditor.razor` (the memory field
  and its two `Remember` calls beside `_edited`'s, a `CascadingValue` round Reorder, not re-indented, `InitializeTabs`
  and the delete's renumbering gone, `SortProperty` passes the memory), `ContentTypeReorder.razor` (a private cascading
  parameter passed to `MoveTo`/`MoveTabTo`; two comments), `TabPropertyOrderTests.cs` (four tests rewritten);
  `Docs/AdminUI.md` (the shared-tab paragraph, one Reorder clause); in this file one sentence on D300, the D350 row,
  the Status line.
- **At the merge** (onto 10y-2): no code conflict; the D300 row already names D350; 10w's merge test
  (`TabPropertyOrderTests.ZA429_a_move_is_an_unsaved_change_…`) still holds. Tests: 2445 (2443 pass, 2 skipped: the
  ZA-472 tests).
- **Release notes (D18):**
  - Changed: a move on the content type page (Up/Down, a drag in Reorder) writes only the sort orders it has to, as
    Umbraco's does: the moved row and those right after it that it meets. Opening a content type or deleting a
    property no longer numbers its properties again, so a composition's own page keeps the gaps other types'
    properties sit in. A move undone leaves nothing to save. No public API or stored format changes.

#### Phase 10ui-1 — consistent fonts and UI: the foundation — DONE (2026-11-28)
Built on branch `phase-10ui-1` from `0ecb465b` (rework-2026 after 10z), beside 10y-2 and 10z-2. The owner (2026-11-28,
verbatim): "make sure we have consistent fonts. Because it looks like some of the pages you've added have weird fonts.
Like headings and things like that. There's no consistency. We must have consistent fonts and UI through everything."
A survey of every screen found one family in the admin but no type scale of its own (raw headings at browser defaults,
Radzen's viewport-sized display styles, Tailwind sizes, inline numbers), side panels white in the dark theme, and the
account pages and the installer in other families. 10ui-1 builds the foundation Umbraco's way (UUI); 10ui-2a…c convert
the screens, 10ui-3 checks everything. Recorded as D360–D366.
- **The type scale (D360):** `wwwroot/css/admin-type.css`, plain CSS on Radzen's tokens, linked in `App.razor`: Radzen's
  Roboto Flex on `body`, six roles (page, box and group titles, label, help, meta) as `--zauber-type-*` tokens and
  `zauber-*` classes, with `zauber-code`, `zauber-icon-sm`, `zauber-icon-muted`.
- **The shared parts (D361):** `AdminPageHeader`, `AdminBox`, `AdminHeading` (+ `AdminHeadingRole`) and
  `AdminFooterActions` in `Shared/`, public for plugins (five lines in the public types).
- **Side panels (D362, ZA-510 Critical, ZA-512):** the vendored modal in the theme's dialog colours (it was white under the
  dark theme's light text, every panel), its title the dialog's h2 in the page-title role.
- **The field pieces (D363, ZA-511, ZA-513):** `PropertyInfo` (label, meta, help), `EditorRow` (the theme's border),
  `TailwindAlert` (the theme's colours, name and parameters kept), `TreeButton`, `PickerItem`, `ItemChooser`.
- **Account pages (D364, ZA-515…ZA-518):** `BlankLayout` drops the Bootstrap CDN for Radzen's theme (dark from the
  admin's cookie), `admin-type.css` and `account.css`; every account page and fallback view converted.
- **Installer (D365, ZA-514):** the admin's family, scale, colours and buttons; the font served by the middleware.
- **The convention and the guard (D366):** `Docs/AdminUI.md` "Typography and page layout" (with a plugin's path and a
  site's own account layout); `TypographyGuardTests` (six rules, the `App.razor`/`BlankLayout` check, a self-test per
  rule) with `TypographyKnownOffenders.txt`: **212** offences listed at the end of 10ui-1, by folder: **Admin 116**
  (ContentSection 71, Dashboards 12, Shared 12 — `PropertyEditor` and `PropertyValidationSettings`, StructureSection 8,
  UsersSection 8, Layout 5) and **Editors 96**; Seo, ContextMenus, Trees, Modal, Shared and the account pages 0. By
  rule: unknown class 67, Tailwind type or colour 62, inline font 38, hard-coded colour 35, raw heading 6, display text
  style 4.
- **Converted to prove the parts:** Global Settings (`AdminPageHeader`, the tabs in an `AdminBox`, `AdminFooterActions`);
  the Copy and Move side panels (the instruction in the help role, the footer's Save); Your account and its admin
  language (the parts' headings `AdminHeading` groups, h3 under the panel's h2; captions in the help role).
- **Found and fixed while building** (all older than the phase but ZA-518):
  - **ZA-510 (Critical, older)** every side panel was white in the dark theme under the theme's light text (about
    1.3:1). Verified in the browser (Your account, Copy, Move, dark); the guard keeps `Modal/` free of hard-coded colours.
  - **ZA-511 (Medium, older)** `TailwindAlert` stayed pastel in the dark theme (14 uses). Test:
    `AdminTypographyComponentsTests.ZA511_…` (four kinds); the browser (the SEO checker, both themes).
  - **ZA-512 (Low, older)** the panel title was a browser-default h3 (18.7px/700, h2 skipped), and Your account's part
    headings Radzen H6s bigger than it (h6 under h3). Test: `UnsavedChangesTests.D362_…`; the guard.
  - **ZA-513 (Low, older)** `EditorRow`'s line `#e3e3e3`, a picker item's and a chooser's hover light grey under the
    dark theme's light text. Test: `ZA513_…`; the guard (Shared has no offence).
  - **ZA-514 (Low, older)** the installer's manual step: its settings boxes scroll sideways and the keyboard could not
    reach them (axe `scrollable-region-focusable`). Test: `InstallerMiddlewareTests.ZA514_…`.
  - **ZA-515 (Low, older)** the account forms' `ValidationSummary role="alert"` gave the list the alert's role, so its
    items were in no list (axe `listitem`). Test: `ZA515_…`; axe clean after.
  - **ZA-516 (Low, older)** External login had no layout: its message was shown on a page with no styles. Test: `ZA516_…`.
  - **ZA-517 (Low, older)** the account layout held the page at 100vh with overflow hidden: a page taller than the
    window was cut off. Test: in the `App.razor`/`BlankLayout` guard; the browser (a 420px window scrolls).
- **`doublecheck`, then `/audit changed`** (a fresh diff reviewer and an installer and account unit reviewer). Nothing
  Critical or High. Found and fixed:
  - **ZA-518 (Medium, this phase)** the new-site page (every address of a site with no content) assumed the whole
    window and Bootstrap: in the account card its picture was squeezed and, in the dark theme, its white box carried the
    theme's light text. It is the account card's logo, h1 and text now (its `.razor.css` removed); the guard scans it.
  - The phase's own edges, fixed before the commit: a site's own account layout had no recipe (AdminUI.md gives the
    three stylesheets and the wrapper) and a status message's hidden "Error:" needed Radzen's theme to stay hidden (its
    own style now; test); the guard checked the account pages against `admin.css` and `validation.css`, which their
    layout does not load, and missed Tailwind's arbitrary values (`text-[13px]`, `bg-[#fff]`); `AdminPageHeader`
    rendered an empty h1 without a title; `AdminHeading`'s helpers were public (internal now: less to freeze); the
    account boxes' invalid border gave way to Radzen's hover and focus borders (through Radzen's variables now); a
    visitor leaving mid-way through the installer's font was logged as an error; the installer doc and the
    middleware's summary said every other request was redirected. Tests for the cookie message's encoding and the
    layout's theme choice.
  - Recorded: **ZA-519 (Medium, older)** Radzen material's own colours fail WCAG AA contrast in places across the admin
    and the account pages: white on the dark theme's primary `#bb86fc` (2.65:1, the account pages' button, the admin's
    primary buttons), white on success `#4caf50` (about 2.8:1, every Save, both themes), text box edges under 3:1
    (1.9:1 light, 2.2:1 dark). axe reports these "incomplete" (Radzen's ripple layer), not as violations. Radzen ships
    WCAG variants of the theme (`material-wcag.css`, `material-dark-wcag.css`); choosing one changes every screen's
    colours: Phase 12 (it fits 10ui-3; the coordinator reassigns).
- **Verification:** Release build 0 warnings; full suite **2458** (all pass, none skipped; 2412 at `0ecb465b`) on
  SQLite, PostgreSQL, SQL Server LocalDB and Redis; the localisation, accessibility, public-API and new typography
  guards pass (five new public types in `PublicTypes.txt`). Template smoke test passes (the admin loads `admin-type.css`; the installer, the account and not-found pages served). Browser (the dev site on a
  scratch copy of `app.db`, port 5600, Playwright, Chromium): the installer with no database (the database step at
  1280, 1440 and 1920, SQL Server's fields, a refused test and a refused form, the manual step), and on the copy (the
  set-up panes: administrator, site, starter content, review; installed): Roboto Flex loaded (served by the installer,
  `font/woff2`), h1 24px/500, labels and help 14px; the account pages signed out in both themes (Login, Register,
  Forgot and Reset password, Confirm email, Access denied, External login's error back on Login, the not-found page,
  a refused log in): Radzen's theme (`material-dark-base.css` from the cookie), no request off the site, h1 20px/500,
  labels 14px/600, the 1280/1440/1920 widths and a 420px-high window; the admin in both themes at 1280/1440/1920:
  Global Settings (h1 20px/500 title colour, labels 14px/600, help 14px/400 `--rz-text-secondary-color`), Your account
  (h2 20px/500, h3 groups 14px/600, the dark panel `#121212` with `#e0e0e0` text; a refused password change), Copy and
  Move (from the page's Actions), the SEO checker's message boxes; the computed styles matched the tokens; axe-core
  4.10.2 (WCAG 2.0/2.1 A, AA) found nothing on any of them after ZA-514 and ZA-515. Not run: the installer's message
  step itself (its markup shares the steps' h1 and notices; a database that cannot be used stops the start before the
  installer), a screen reader, Firefox or Safari, the new-site page in the browser after ZA-518 (read in the markup;
  the guard scans it).
- **For the merge (shared files outside the new ones):** `ZauberCMS/Components/App.razor` (one link), `Modal/BlazoredModalInstance.razor`
  and `.razor.css`, `Shared/PropertyInfo.razor`, `EditorRow.razor`, `TailwindAlert.razor`, `TreeButton.razor`,
  `PickerItem.razor`, `ItemChooser.razor.css`, `Pages/BlankLayout.razor`, `NotFound404.razor`, `MissingView.razor`,
  `NewSite.razor` (its `.razor.css` deleted), every `Account/Pages/*.razor`, `Account/Shared/StatusMessage.razor` and
  `ExternalLoginPicker.razor`, `Admin/SettingsSection/GlobalSettings.razor`, `Admin/Layout/CurrentUserPanel.razor`,
  `Admin/UsersSection/YourAdminLanguage.razor`, `Admin/ContentSection/Dialogs/CopyContent.razor` and `MoveContent.razor`;
  in Core the installer (`InstallerMiddleware.cs`, `InstallerAssets.cs`, `InstallerPage.razor`,
  `InstallerManualStep.razor`, `InstallerPageModel.cs`); tests: `PublicTypes.txt` (five lines),
  `StructureSettingsUsersAccountTests.cs`, `StatusMessageTests.cs`, `UnsavedChangesTests.cs` (one test),
  `InstallerMiddlewareTests.cs`, `ZauberTextResourceTests.cs` (four stale font names out of the allow-list); docs
  `AdminUI.md`, `Installer.md`, `Standards.md`, `AGENTS.md`. Not touched: `Trees/*` (10y-2), `ContentTypeEditor.razor`,
  `ContentTypeReorder*`, `TabPropertyOrder.cs`, `ContentTypeTabs.cs`, `PropertyEditor.razor` (10z-2): their offences
  are in the list (`ContentTypeReorder.razor` 3 raw headings, `ContentTypeEditor.razor` 5, `PropertyEditor.razor` 11),
  so a merge that changes them may add or remove a line there: regenerate the affected lines with
  `ZAUBER_TYPOGRAPHY_ACTUAL` and check each is an offence that was there before.
- **At the merge** (onto 10z-2, after 10y-2): no code conflict (`TreeButton`, `PickerItem` and the modal beside 10y-2's
  trees); `PublicTypes.txt` has the five page parts beside 10y-2's tree types and 10z's `ContentTypeReorder`.
  `TypographyGuardTests` (all eleven, the rules' own tests included) pass on the merged tree with the list unchanged:
  10y-2's and 10z-2's code adds no offence and removes none, so the list stays at 212 (Admin/ContentSection 71,
  Editors/Dialogs 36, Editors/Components 26, Admin/Dashboards 12, Admin/Shared 12, Editors/ImageCropperProperty.razor.css
  12, Admin/StructureSection 8, Admin/UsersSection 8, Editors/EditorNotesProperty 7, Admin/Layout 5, Editors/Settings
  5, Editors/ColourThemePickerProperty 3, Editors/SeoProperty 2, five other editors 1 each; none in Trees, Seo,
  ContextMenus or Modal). Tests: 2491 (2489 pass, 2 skipped: the ZA-472 tests).
- **Release notes (D18):**
  - New: one type scale for the admin, `_content/ZauberCMS.Components/css/admin-type.css` (Radzen's Roboto Flex and six
    roles, `--zauber-*` tokens on Radzen's `--rz-*`), and public components for a page's parts:
    `ZauberCMS.Components.Shared.AdminPageHeader`, `AdminBox`, `AdminHeading` (+ `AdminHeadingRole`) and
    `AdminFooterActions`. A plugin page uses them and the `zauber-*` classes (Docs/AdminUI.md "Typography and page
    layout").
  - Fixed: side panels follow the dark theme (they were white under light text). The panel's title is now an `h2`
    (it was an `h3`) in the page-title style; a plugin's CSS that targeted `.bm-title` as an `h3` updates its selector.
  - Changed: `TailwindAlert` is drawn in the theme's colours with `zauber-alert` classes (it used Tailwind's palette
    classes); its parameters are the same. `PropertyInfo`, `EditorRow`, `TreeButton` and `PickerItem` carry the new
    classes instead of inline styles and Tailwind colours.
  - **Breaking (markup):** the account pages (`/Account/*`) and the built-in not-found, missing-view and new-site views
    no longer load Bootstrap from a CDN or use Bootstrap's classes: the default account layout (`BlankLayout`) loads
    Radzen's theme, `admin-type.css` and the new `account.css`, and the pages use `rz-textbox`, `rz-button`,
    `zauber-label`, `zauber-alert` and `zauber-account-*` classes, with each label above its box. A site with its own
    `IAccountLayout` that styled the pages with Bootstrap links the three stylesheets and wraps its body as
    Docs/AdminUI.md shows, or styles the new classes. `StatusMessage` renders `zauber-alert` boxes (it rendered
    Bootstrap's `alert alert-*`). The External login page is now in the account layout.
  - Changed: the installer is in the admin's font, sizes, colours and buttons; before the install it serves the admin's
    font itself (`/_content/Radzen.Blazor/fonts/RobotoFlex.woff2`; its CSP adds `font-src 'self'`).
    `InstallerPageModel` gains `FontUrl`.

#### Phase 10y-3 — the address follower and the level position public for a plugin's tree — DONE (2026-11-28)
ZP-180 and ZP-181 (both from Phase 10y-2), built on branch `phase-10y-3` from `a6cddccf` (rework-2026 after 10y-2),
beside 10z-2 (the content type editor) and 10ui-1 (the UI consistency foundation); adopted the Umbraco way, as ZP-160
was (D340), and recorded as D410, D411. No schema change, no package change, no new UI or styling.
- **ZP-180 adopted (D410).** `TreeAddressFollower` (`ZauberCMS.Components.Trees`) is public (one line in
  `PublicTypes.txt`), so a plugin's section tree is given the address shown on every navigation and after an editor
  kept one ("Discard changes?", Stay), with a "still the latest" check it hands to `TreeLevelPages.RevealAsync`.
  Tidied before it freezes: `Shown` is `ShownPath`; the address is unescaped; `IdAfter` takes a prefix with or
  without its slashes, escaped or not; `IsPage` takes a node's address escaped or not and leaves its query and
  fragment out; a follow still loading when the tree is disposed is no longer the latest, and nothing is followed
  after `Dispose`; a canceled follow is logged (debug); argument checks; XML docs. The built-in trees use the new name.
  [AdminUI.md](AdminUI.md) "Tree data": the plugin's product tree now follows the product page shown with it, Stay
  included (no `ShownId` parameter any more); its `@code` is still `ExampleProductTree` line for line, which makes
  the follower before its first await and brings the level to the product only once its first page is in.
- **ZP-181 adopted (D411).** `TreeLevelTarget.IndexOfAsync(orderedIds, targetId, cancellationToken)`
  (`ZauberCMS.Core.Shared`) is public (one line in `PublicTypes.txt`; `Around` stays internal), so a plugin's own EF
  Core query answers `TreeLevelRequest.TargetId` from its level's own ordered query on every database (D320).
  AdminUI.md "Tree data" shows the example tree's `IProductTreeService` on a plugin's own `DbContext`, a context per
  call from `IDbContextFactory` (the tree asks again before an answer is in); it is
  `tests/ZauberCMS.Core.Tests/Shared/ExampleProductQuery.cs` line for line (a test keeps them the same) and runs on
  SQLite, SQL Server and PostgreSQL against a plugin table of its own, with names that tie in all but case or outright.
  `TreeLevelRequest.TargetId`'s docs point at it.
- **`doublecheck` and `/audit changed`** over a6cddccf+wt (a fresh diff reviewer and a unit reviewer of the trees and
  the level query, read-only; both found the Medium). Nothing Critical or High. The phase's own edges, fixed: the
  docs' query held one `DbContext` while the example tree calls it concurrently by design (Medium: EF refuses the
  second query on SQL Server and PostgreSQL; a test of four calls at once, seen failing on both, passes with a context
  per call); the example's first follow could fill the level before its first page was in and show a page around a
  product within ten pages (now it waits for that page; a test with the first page answering late, seen failing);
  the path helpers' contract (an escaped address, a node `Url` with a query or a space never matched); a canceled
  follow escaped the "a follow that throws is logged" promise. Older, found by the audit and fixed: **ZA-560** (Low,
  older: D262, Phase 10s) a tree that matches the page shown against nodes it loads followed only on its first draw,
  before them, so with a database that answers after the first render a full page load of a binned page left the
  bin's node unselected, and a plugin's `GenericTree` given its nodes later never selected the page shown: both bins
  follow again once their first load is in, `GenericTree` matches nodes it is given later or refreshes; **ZA-561**
  (Low, older) both bins subscribed to `TreeState` and `AppState` after their first await, so a bin disposed while it
  first loaded (a quick switch of section) kept reloading its level on every content or media change: they subscribe
  first; **ZA-562** (Low, older: Phase 10s tests) two follower tests could pass without checking what they name (a
  50 ms wait for a follow, an "is logged" test with no logger): they wait for the follow itself and read the log.
- **Verification:** Release build 0 warnings; full suite 2455 (2453 pass, 2 skipped: the ZA-472 tests; 2432 before) on SQLite, PostgreSQL, SQL Server LocalDB and
  Redis. New tests: Components `Admin/TreeFollowsPageTests` (a follow loading when the tree is disposed, prefixes
  with or without their slashes, the argument checks, a canceled follow logged, the unescaped address and a node's
  address escaped or with a query), `Shared/TreeRevealTests` (the plugin tree by navigation: Stay selects the
  product still shown, another product opens and stays selected, a navigation since wins over a reveal still
  loading, the first follow waits for the first page; ZA-560 for the bin and `GenericTree`, ZA-561), Core
  `Shared/TreeLevelTargetTests` (the docs' query on each database: every product at the position its pages give it,
  an archived one not in the level, four calls at once; the position read's argument and non-EF refusals; the docs'
  query is the tested one). Seen failing without their fix: the Stay test (the follower's Stay subscription taken
  out), the navigation-since test (`isCurrent` not handed on), the first-page test, the four calls at once (one
  context, on PostgreSQL and SQL Server), ZA-560 (bin, original file; `GenericTree`, original file; the media bin has
  the same code, read, not tested apart) and ZA-561 (original file). Dev site (port 5650, a scratch copy of
  `app.db` through the installer), Playwright, keyboard: the docs' example compiled as written into the site as a
  Settings nav with 2,000 products on its own SQLite `DbContext` (temporary files, not committed) and a product page
  with the unsaved-changes guard: the products page (nothing selected), a link to the 151st (pages up to it, selected,
  in view), an edit then another product by the keyboard ("Discard changes?": Stay by Tab and Enter, the 151st
  selected again, the edit kept, the focus back on the tree; Discard by Enter, the other product opened and
  selected), Back (the 151st selected), a link to the 1,991st (a page around it with "Show previous", selected at
  its place in SQLite's order, the lower-case names last), Stay there, "Show previous" by the keyboard (in order,
  still selected); Settings' own trees (the Languages node of the page shown does nothing on Enter, Dictionary opens
  and is selected); axe-core on the sidebar with the plugin tree: no violations. After the audit's fixes the example
  was compiled again from the docs and walked once more: a full page load on the 151st (its query answering after
  30 ms: the pages up to it, selected) and Stay by the keyboard. Not walked: the bins' and `GenericTree`'s fixes (no
  binned content on the scratch site; the tests above). Not run: the template smoke test (no csproj, package,
  template or start-up change); a screen reader.
- **For the merge:** shared files touched outside the new ones: `Trees/TreeAddressFollower.cs` (public, docs, the
  edges above), `Trees/TreeLevelPages.cs` (a doc line), `Trees/GenericTree.razor` (ZA-560), the bins
  `ContentSection/Navigation/RecycleBinTree.razor` and `MediaSection/Navigation/MediaRecycleBinTree.razor` (ZA-560,
  ZA-561), the rename `Shown` to `ShownPath` in `SettingsLanguagesTree`, `CompositionsTree`, `ContentTypeSectionTree`,
  `ElementTypesTree` and `UsersSectionTree`; `Core/Shared/TreeLevelTarget.cs`; `PublicTypes.txt` (two lines); tests:
  `Admin/TreeFollowsPageTests.cs`, `Shared/TreeRevealTests.cs`, `Shared/ExampleProductTree.cs`, Core
  `Shared/TreeLevelTargetTests.cs`, new `Shared/ExampleProductQuery.cs`; Docs: `AdminUI.md` ("Tree data", "State &
  events"), this file (D410, D411 after D341, this section, a Status line, the open-questions line) and `.audit/`.
- **At the merge** (onto 10ui-1, after 10z-2): no code conflict; `PublicTypes.txt` has `TreeAddressFollower` and
  `TreeLevelTarget` beside 10ui-1's five page parts; AdminUI.md keeps 10ui-1's "Typography and page layout" and this
  part's "Tree data" example. `TypographyGuardTests` pass with the known-offenders list unchanged at 212 (the bins'
  and section trees' edits add or remove no offence); the async and grid guards pass. Tests: 2514 (2512 pass,
  2 skipped: the ZA-472 tests).
- **Release notes (D18):**
  - New (additive): `TreeAddressFollower` is public in `ZauberCMS.Components.Trees`: a section tree of your own
    selects the node of the page shown on every navigation and after "Discard changes?" is answered with Stay, as
    the built-in trees do. `TreeLevelTarget.IndexOfAsync` is public in `ZauberCMS.Core.Shared`: your own EF Core
    tree query finds where an item is in its level, the way the content and media trees do on every database.
    Docs/AdminUI.md "Tree data" has an example of both.
  - Fixed: the content and media recycle bins select the binned item shown after a full page load, and stop
    listening for changes when they are closed while still loading (ZA-560, ZA-561); a `GenericTree` whose nodes you
    give it after it is first drawn selects the page shown (ZA-560).
  - Breaking: none (both types were internal).

#### Phase 10ui-2a — consistent fonts and UI: the Content and Media screens — DONE (2026-11-29)
Built on branch `phase-10ui-2a` from `41b81275` (rework-2026 after 10ui-1), beside 10ui-2b (the editors), 10ui-2c (the
rest of the admin) and 10y-3 (trees and Core). The owner's request (2026-11-28, see "Phase 10ui-1"): consistent fonts
and UI through everything. 10ui-2a converts `Admin/ContentSection/**` and `Admin/MediaSection/**` to the convention
10ui-1 wrote (Docs/AdminUI.md "Typography and page layout"), with the survey's layout items for those screens (one
header pattern, Actions in one place, one button scheme). Recorded as D370–D372.
- **The pages (D370):** every Content and Media page is an `AdminPageHeader` (icon, title as the h1, the item's
  Actions and Create at the end of the row) above one `AdminBox` with Save in `AdminFooterActions`: the section pages
  (Content with Create Content, Media with Create Folder), the content editor (the type's icon, the name box and its
  "Last updated" line in the meta role, Actions; the page's name as an h1 for screen readers only; the tabs, the
  breadcrumb and Save and publish in the box below, as Global Settings is laid out), the list view (the page's name as
  the h1, "Last updated" in the meta role, Actions and Edit; the grid in the box), the create page ("Create content",
  the type list in the box), Create Media (the upload in the box), the media item and Create Folder (the form draws the
  header, its stored name or "Create Folder", Actions and Create, and its box), the media folder (its name, Actions,
  Edit, Create). The section pages' h1 heads their dashboards (10ui-2c draws those as h2 parts in one box, so the
  outline is h1 → h2 once both are merged). The content editor and the media form also open in side panels (a block, the list view's Edit, Create
  Folder from the tree): there they draw neither header nor box, as before; `EditContent` no longer wraps them in a
  `RadzenPanel`. The side panels (Public access, Culture & Domains, Move Media, the block panel) have their instruction
  in the help role, the pick list's names as labels and Save in the footer; the block panel's Published switch is at
  the footer's start, where the breadcrumb is on the page.
- **Version history and comparison (D371):** "Version History" a box title (h2) on the page, a group's (h3) in the
  list view's Edit panel, its intro in the help role, its empty state a group heading; the comparison panel's versions
  and parts group headings (h3, a changed field h4), labels and meta lines, the old and new values marked by the
  theme's danger and success colour at their start over a tint (`VersionComparison.razor.css`), Radzen's outlined cards;
  the 59 dead class names gone (Radzen's `rz-color-*`, `rz-text-align-center` where a colour or alignment was meant).
- **Buttons (D372):** Save the footer's; Cancel and Close Base text (the block panel's Cancel was Primary, the
  comparison's Close Secondary); Create Primary in the header; Actions, Edit, Refresh, Clear changes, Unpublish and Add
  Domain Base outlined, medium (Edit was Secondary on the folder and "Edit {name}" Primary on the list view; Refresh
  Secondary small; Add Domain extra small); a grid row's Compare and Restore text, small (they were Info and Warning).
- **The guard:** the 71 offences of `Admin/ContentSection` are out of `TypographyKnownOffenders.txt` (`MediaSection`
  had none listed): both folders have **0**, the list 212 → 141. No shared part, `admin-type.css`, public type or text
  key changed or added.
- **Found and fixed on the way** (both older):
  - **ZA-520 (Low)** two plain links took the browser's own blue (`#0000ee`), 1.8:1 on the dark theme's panel (axe):
    the unpublished pages listed from the Content dashboard and the media item's file address on its Info tab. In the
    theme's link colour now (`rz-link`). Test: `ContentMediaLayoutTests.ZA520_…`; axe clean on the Info tab, dark.
  - **ZA-521 (Low)** attributes that did nothing: a `RadzenBadge`'s `Size="BadgeSize.Small"` (Radzen's badge has no
    such parameter, so the text was written into the page as `size="BadgeSize.Small"`; Current version and a block's
    change) and an `alt` on the file address's link. Removed. Test: the D371 test checks no `BadgeSize` is written.
- **`doublecheck`, then `/audit changed`** over `git diff 41b81275` (a fresh diff reviewer and a unit reviewer of the
  two folders, read-only; the builder's browser walk; build and tests). Nothing Critical or High. Fixed:
  - **ZA-522 (Medium, older, reproduced)** the Create Folder page stayed a create form once saved: saving it again (a
    rename, a double click) inserted the same folder a second time and showed the database's own text ("UNIQUE
    constraint failed"). Once saved, the form edits the item it made, and on its page it goes to the item's own page in
    place of the create form's, as the content editor does (ZA-369) and Umbraco's workspace replaces its "create"
    route. Tests: `ContentMediaLayoutTests.ZA522_…` (two saves: an insert, then an update; the address), seen failing
    without the fix; the browser (a double click: one "Saved", the folder's page).
  - **ZA-523 (Low, older)** "Create Folder" in a media item's header made the folder at the media root: it makes it in
    the folder the page shows, or beside the file it shows. Test: `ZA523_…`; the browser.
  - The phase's own edges: the media item's header read "Create Folder" with a folder icon while the item loaded (no
    title or icon now until it has); the content editor's error summary sat above its header (inside its box now, as
    Global Settings' is); its screen-reader h1 followed the name being typed ("Create content" when emptied: the stored
    name now, as the browser's title); the docs said an editor in a panel draws no header (the content editor keeps its
    name box: said so); no test of the page-or-panel switch (`D370_the_media_form_…` now); no release-notes line for
    the public components that now draw a page's header and box (below).
  - Dropped after checking: a second click on Save while a save runs (Radzen's button ignores a click while its own
    runs; the double insert was ZA-522's second save after the first had finished).
  - Recorded for Phase 12: **ZA-524 (Low, older, reproduced)** a media item's page for a binned or missing id shows
    "This page could not be shown" (the form dereferences the item it did not find; what such a page shows is a
    decision: Umbraco shows a binned item read-only); **ZA-525 (Low, older)** the upload's drop zone border is
    `rgba(17,24,39,.25)` in `Tailwind/input.css`, which the guard does not scan, nearly invisible in the dark theme
    (Editors' upload, 10ui-2b's, or 10ui-3); **ZP-211** the media item's footer could show where the item is, as the
    content editor's breadcrumb does. Left to 10ui-2b: `MultipleMediaUpload`'s Save and Clear (two filled Primary
    buttons).
- **Recorded:** **ZP-210** the admin's link colour (Radzen material's `--rz-link-color` is its secondary, pink in the
  light theme: the content editor's breadcrumb and every `RadzenLink`): one decision for the whole admin, with ZA-519's
  theme choice (Phase 12, it fits 10ui-3). axe's remaining colour-contrast results on these screens are ZA-519's:
  Radzen material's filled badges (white on success, info, warning) and the pick list's empty message.
- **Not changed** (their parts' folders): the trees in `Navigation/` (10y-3), `MultipleMediaUpload` and
  `ListContentTypes` (Editors, 10ui-2b; their inside is as it was, in the new boxes), `SectionDashboards` (Layout,
  10ui-2c).
- **Verification:** Release build 0 warnings; full suite **2498 (2496 pass, 2 skipped: the ZA-472 tests)** on SQLite, PostgreSQL, SQL Server LocalDB and
  Redis; the typography guard (141), localisation, accessibility and public-API guards pass. Tests added:
  `tests/ZauberCMS.Components.Tests/Admin/ContentMediaLayoutTests.cs` (the comparison's outline, classes and footer;
  the list view's header and box; the media form's header and box on a page and neither in a panel; ZA-520, ZA-522,
  ZA-523). Browser (the dev site on a scratch copy of `app.db` with a media folder, an
  image and three versions of About, port 5610, Playwright, Chromium): every screen in both folders — the Content and
  Media section pages, the content editor (Content, System, Versions), the version comparison (property values and a
  block change), the block panel, Public access, Culture & Domains, the list view and its Edit panel (Versions: h3, h4
  under the panel's h2), the create page (root and under a page), Create Media, Create Folder, the media item (Update,
  Info), the folder, Move Media and the Create Folder panel — before and after, in both themes at 1280, 1440 and 1920:
  every role's computed style equals its token (page title 20px/500 title colour, box 16px/600, group 14px/600, label
  14px/600, help 14px/400 and meta 12px/400 in the secondary colour), the same as Global Settings' and Your account's;
  the outlines as above; axe-core 4.10.2 (WCAG 2.0/2.1 A, AA) nothing but ZA-519's Radzen colours. Behaviour: the
  block panel's Cancel and Save, Save and publish, Compare and Close, Restore, Add Domain and Save (an empty domain
  refused as before), Public access Save, the media Save, the folder's Edit, Move and Create Folder's
  Save all do what they did; the focus goes back to the opener when a panel closes; the name box, then Actions, in
  the tab order. Not run: a screen reader, Firefox or Safari.
- **For the merge (shared files outside my folders):** `tests/ZauberCMS.Components.Tests/Admin/TypographyKnownOffenders.txt`
  (71 lines out, all `Admin/ContentSection`), `Docs/AdminUI.md` (two bullets in "Typography and page layout"),
  `Docs/Roadmap.md`, `.audit/report.md`, `.audit/history.md`. New: `Admin/ContentSection/Dialogs/VersionComparison.razor.css`,
  `tests/ZauberCMS.Components.Tests/Admin/ContentMediaLayoutTests.cs`.
- **At the merge** (onto 10ui-2c, after 10y-3 and 10ui-2b): the trees and bins keep 10y-3's `ShownPath` and its
  fixes (no conflict); the known-offenders list is empty (2a's 71 out, 2b's and 2c's already out) and
  `TypographyGuardTests` pass with it, the mechanism kept for 10ui-3; ContentIndex and MediaIndex read h1 (their
  `AdminPageHeader`) then the dashboards' `AdminHeading` box role, h2 (2c's `SectionDashboards` in an `AdminBox`; the
  media dashboard has no heading of its own). This section is placed before 10ui-2b's, in letter order. Tests: 2533
  (2531 pass, 2 skipped: the ZA-472 tests).
- **Release notes (D18):**
  - Changed: the Content and Media pages have the workspace's header (the item's name or the page's title as the
    page's h1, its Actions and Create in the same row) above one box with Save at its foot; the Actions menu is in the
    header on every content and media page. `EditContent` no longer wraps the editor in a `RadzenPanel` (the content
    editor and the list view draw their header and box), and `UpdateMedia` no longer draws the media item's buttons
    (the media form does, on a page). Buttons: Create primary, other actions outlined, Cancel and Close text, a row's
    actions text. A site stylesheet that reached into this markup (the panel round the editor, the button bar above
    a media page) updates its selectors; no component's parameters changed.
  - Changed (public components): `ContentEditor` and `UpdateMediaForm` draw the page's header (the h1, the item's
    Actions; the media form also its Create) and box themselves when they are not in a side panel; a site page that
    shows one outside a panel gets them too (host it in a side panel, as the admin's own block and Create Folder
    panels do).
  - Fixed: the version comparison's colours and boxes (its class names did nothing); two links unreadable in the dark
    theme; the Create Folder page saved again inserted the folder twice (ZA-522); Create on a media item's page made
    the folder at the root (ZA-523).

#### Phase 10ui-2b — consistent fonts and UI: the property editors, their settings and dialogs — DONE (2026-11-29)
Built on branch `phase-10ui-2b` from `41b81275` (rework-2026 after 10ui-1), beside 10ui-2a (the content and media
sections), 10ui-2c (the rest of the admin) and 10y-3 (trees and Core). The owner's request of 2026-11-28 (consistent
fonts and UI through everything), for `ZauberCMS.Components/Editors/**`: what a property editor draws is what a site's
editors see inside the content page, so it now sits like the content editor's own fields. Recorded as D380–D382.
- **One Save (D380):** the 17 settings panels end with `<AdminFooterActions Save="Save"/>` ("Store settings" before);
  the link dialog's two tabs end with the footer's Cancel and Save ("Insert link"/"Save link" before); the navigation
  item editor keeps its submit button inside the footer, its sort panel takes the footer's Save; the upload's Save is
  the footer's (disabled while busy) with Clear as a text button; the crop panel's Done sits in the footer. Three keys
  no code reads any more are removed.
- **The roles (D381):** hints under inputs (Text, Text area, Checkbox and Drop-down lists, the pickers' "the most
  allowed", the API key picker, Google Maps' place and missing key, "Add new block") in the help role; the cropper's
  name, crop titles and field labels in the label role, its sizes in the meta role; the crop definitions' and the
  list settings' labels; the block picker's group headings `AdminHeading` (h3 under the panel's h2, they were h2 at
  24px/700) and its cards' names and descriptions (box title, help; they were 24px Tailwind); an editor note's title
  an h3 group heading (a bare h6 at 10.7px before; none when it has no title), its button form's title a label; the
  icon chooser's names 12px meta (9px before) and its icons' size in its `.razor.css`; the navigation item's id in the
  meta role and its messages in the admin's error style (`text-danger` did nothing); Bootstrap's `form-control` gone.
- **The theme (D382):** the Block List row, the drop zone's button, the block picker's cards, the colour swatches
  (settings and editor), the editor note's icon button, the cropper, the upload's drop zone and file button; marks on a
  picture stay white and black through `--rz-white`/`--rz-black`. New scoped stylesheets for the colour theme picker,
  the icon picker, the icon chooser, the block picker and the upload.
- **The guard:** the 96 Editors lines are out of `TypographyKnownOffenders.txt` (116 left, all under `Admin/`).
  `EditorTypographyTests` (new) checks what the guard cannot see: the settings panels' one Save (rendered and in every
  panel's markup), no font or colour set from C# in an editor, the map's marker named.
- **Found and fixed while building or by the audit** (all older but the phase's own edges):
  - **ZA-530 (Low, older)** Google Maps' marker was given an empty title, so Google's marker was a button with no name
    (axe `aria-command-name`, serious): it is named by its place now ("Latitude: …, Longitude: …"). Test:
    `EditorTypographyTests.ZA530_…`; the browser (the marker's `aria-label`, axe clean with the map drawn).
  - **ZA-535 (Low, older)** the navigation tree's icon set an inline weight and `dimgray` from C#, where the guard does
    not look: `zauber-icon-muted`. Test: `ZA535_…` (no editor sets a font or colour from code).
  - **ZA-536 (Low, older)** the checkbox list's "most allowed" line did not describe the list, as the drop-down's does.
    Test: `EditorsAndSeoTests.ZA536_…`; the browser.
  - An inline note's negative top margin pulled it over the row above (on the first row, over the tabs): removed.
  - The phase's own edges, fixed before the commit: the upload's busy Save would have had no text (`IsBusy`;
    `SaveDisabled` now, as before), the colour swatch's hover was darker than its frame in the dark theme, a draft
    block's mark was 2.6:1 on the dark tint (a `color-mix` of tokens now), a comment in a `<style>` block named a colour.
  - Recorded for Phase 12 (all older; listed there): ZA-531 (Medium) Radzen's own link dialog in the Radzen rich text
    editor (inputs without labels), ZA-539 (Medium) the navigation Sort panel changes the live list, ZA-532, ZA-533,
    ZA-534, ZA-537, ZA-538 (Low).
- **`doublecheck`, then `/audit changed`** (a fresh diff reviewer and a U12/U13 unit reviewer, read-only): nothing
  Critical or High; the "visual only" claim held (no form lost its submit button, no id or `aria-describedby` target
  moved, no removed class or key still used, focus code untouched).
- **Verification:** Release build 0 warnings; full suite 2496 (2494 pass, 2 skipped: the ZA-472 tests) on SQLite, PostgreSQL, SQL Server LocalDB and
  Redis; the typography, localisation, accessibility and public-API guards pass (no public type added). Browser (the dev
  site on a scratch copy of `app.db`, port 5620, Playwright, Chromium; a scratch "Editors" tab on Contact Us with all
  23 editors, an uploaded picture, cover images on element types, an unpublished block): both themes at 1280, 1440 and
  1920 — the content editor's editors (every role element's computed style matched its token), the note panel, the
  icon chooser and the chosen icon (48px), a chosen swatch, the cropper and a crop being edited, the media picker's
  crop panel, the navigation item editor (with its messages) and sort panel, the link dialog's two tabs, the block
  picker's cards, published and unpublished Block List rows, the upload (and an upload saved), and all 21 settings
  panels the scratch types have (a settings Save kept its value and closed the panel); axe-core 4.10.2 (WCAG 2.0/2.1
  A, AA) found nothing in ZauberCMS's markup after ZA-530. Not opened: the TinyMCE settings panel (only its footer
  changed, as the 17 others), a Block List row as a drop target (its CSS read), a screen reader, Firefox or Safari.
- **For the merge (shared files outside `Editors/`):** `tests/ZauberCMS.Components.Tests/Admin/TypographyKnownOffenders.txt`
  (the 96 Editors lines removed, nothing else), `tests/.../Accessibility/EditorsAndSeoTests.cs` (two asserts, one
  test), `tests/.../Editors/EditorTypographyTests.cs` (new), `Resources/ZauberText/Editors.resx` and
  `EditorDialogs.resx` (three keys removed), `Docs/AdminUI.md` (one bullet), `Docs/Editors.md` (two bullets), this
  file, `.audit/report.md`, `.audit/history.md`. No 10ui-1 component, `admin-type.css` or `admin.css` changed.
- **At the merge** (onto 10y-3, after 10ui-1): no code conflict; the known-offenders list is 116 (all `Admin/`), and
  `TypographyGuardTests` pass on the merged tree; the three removed keys (`editorDialogs_insertLink`,
  `editorDialogs_saveLink`, `editors_storeSettings`) are used nowhere, 10r's Image Cropper and Media Picker settings
  included. Tests: 2519 (2517 pass, 2 skipped: the ZA-472 tests).
- **Release notes (D18):**
  - Changed: the property editors, their settings panels and dialogs are in the admin's type scale and the theme's
    colours (the dark theme included). A settings panel's "Store Settings" is "Save" with the save icon; the link
    dialog's "Insert Link" and "Save Link" are "Save", with "Cancel" as a text button; the media upload's Save is the
    green Save with Clear as a text button, and the browser's file button looks like the admin's buttons.
  - **Breaking (markup and text):** the text keys `editors_storeSettings`, `editorDialogs_insertLink` and
    `editorDialogs_saveLink` are removed (a translation of them is unused); the Text, Text area and SEO editors no
    longer carry Bootstrap's `form-control`; the Block List row's classes are `block-list-item-frame` (`-draft`,
    `-target`) in place of Tailwind's colours, and `block-list-item-icon-draft` and `block-list-item-draft` are gone;
    the block picker's group headings are `h3` (were `h2`) and an editor note's title is an `h3` (was `h6`); the
    cropper's `zauber-cropper-crop-info` is `zauber-meta`. A site stylesheet that targeted these updates its selectors.
  - Fixed: Google Maps' marker is named by its place (screen readers); the checkbox list's limit describes the list.

#### Phase 10ui-2c — consistent fonts and UI: Structure, Users, Settings, SEO and the layout — DONE (2026-11-28)
Built on branch `phase-10ui-2c` from `41b81275` (rework-2026 after 10ui-1), beside 10ui-2a (Content and Media), 10ui-2b
(the editors) and 10y-3. The owner's request of 2026-11-28 ("consistent fonts and UI through everything"), the
second round: every screen under `Admin/` but Content and Media, with `AdminIndex`, `DynamicContentProperty` and the
SEO screens (`Seo/`), converted to the convention of 10ui-1 (Docs/AdminUI.md "Typography and page layout"). Visual
change only: the same buttons, text keys (one gone, D392), ids, focus and behaviour. Recorded as D390–D393.
- **Editors (D390):** the content type, role and user pages in Umbraco's workspace shape: the icon chooser, name,
  description and alias in `AdminPageHeader`'s `TitleContent` (an sr-only h1 of the item's name), the tools that were
  a bar pulled over the card by `margin-top: -5px` in its `Actions`, the rest in an `AdminBox`, the form's submit Save
  in `AdminFooterActions`; all inside the page's `EditForm` (Enter in the name box saves, its message shows under it,
  the summary first). The Reorder view's headings are `AdminHeading`s (h2; a tab's name an h3 in the box role), its
  text on the tokens; its behaviour (10w, 10z, 10z-2) untouched.
- **Pages (D391):** a title on every page: Languages, Dictionary, Audit Log, SEO Sitemaps, SEO Page Checker,
  Redirects and a role's users with their nav item's icon; the Structure, Users and Settings start pages with the
  section's name, Create in `Actions` (the copy-pasted bars with two inline offsets gone); the dashboards as tabs in one
  `AdminBox`, the content dashboard's parts `AdminHeading`s (they were bold `div`s with Tailwind's sizes).
- **Panels (D392):** every Save row in these folders is `AdminFooterActions` (Change alias, Sort, Move, Add tab,
  Create language, Dictionary, Update roles, Change password, Add redirect, New sitemap); the validation panel's
  "Done" is "Save" with the footer's text Cancel (`shared_done` removed).
- **The rest (D393):** the property row's boxes at the theme's size and its text in the roles (12–14px inline sizes
  before), its editor card in the label, meta and help roles in the card's on-base colour (ZA-318's contrast kept),
  the user page's property rows `PropertyInfo`, captions in the help role, the role's Sections legend and the sidebar's
  group headings in the box-title role, the pattern box `zauber-code`, the SEO checker's buttons at the box's size,
  the header's logo, the profile button's hover and the dialog error's shadow on the theme's tokens.
- **The guard:** the 45 lines of these folders are out of `TypographyKnownOffenders.txt` (Dashboards 12, Shared 12,
  StructureSection 8, UsersSection 8, Layout 5): **0** left in them, and 0 in Seo, Trees and Modal; 167 lines remain
  (Admin/ContentSection and MediaSection 71 for 10ui-2a, Editors 96 for 10ui-2b).
- **Found and fixed while building** (all older):
  - **ZA-540 (Low, older)** the Change alias panel's box had no name: its label pointed at nothing (axe `label`,
    critical, in the browser). `PropertyInfo For="propertyChangeAlias"` (the box's id prefixed with its screen,
    D152). Test: `AdminScreensLayoutTests.ZA540_…` (seen failing).
  - **ZA-541 (Low, older)** Blazor's unhandled-error bar was `lightyellow` under the dark theme's light text, its
    Reload link the browser's blue: the theme's warning over its background, its text colour, the link in it. Test:
    `ZA541_…` (seen failing); the bar shown in the browser in the dark theme.
  - **ZA-542 (Low, older)** the Add redirect panel's "Test the expression on regex101.com" link was the browser's blue,
    unreadable on the dark theme's panel (axe `color-contrast`): the theme's primary (`rz-color-primary`). Test:
    `ZA542_…` (seen failing); axe clean on the panel in both themes after.
- **`doublecheck`, then `/audit changed`** (a fresh diff reviewer and a unit reviewer of these screens, read-only).
  Nothing Critical or High; none of it caused by the conversion but one title. Found and fixed:
  - **ZA-543 (Medium, older)** the role page: deleting the last tab while it was shown left the shown tab's index past
    the end, and the header's Edit tab threw `KeyNotFoundException` (the page replaced by its error, edits lost); and
    its Edit tab was missing after the page loaded, the tabs being indexed only while they were drawn under the
    header. The tabs are indexed in code after the load, a delete and an add, the shown one kept among them (as the
    content type page's ZA-483), the header's check safe. Verified in the browser (two tabs added, one deleted while
    the other was shown: no error, the header's buttons right); UI behaviour, no rendering test of the role page.
  - **ZA-544 (Medium, older)** Languages, Dictionary, Redirects, Sitemaps: a row's Delete click reached the row too,
    which opened the edit panel of the item being deleted (saving it wrote the deleted item back). The button's click
    stays with it (`@onclick:stopPropagation`, as the content list view does). Verified in the browser (Delete opens no
    panel; a click on the row still does).
  - **ZA-547 (Low, new title, older wording)** a new role's page was titled "Update Role" (its tab title, and now its
    h1): "Create Role". Verified in the browser.
  - The content dashboard's "Unpublished content" part is an h2 like its other parts; a property row's pattern summary
    in the meta role; the SEO checker's box no wider than its panel; and two small items of ZA-549 (below).
- **Recorded for Phase 12** (older; out of a visual part's reach or needing new text):
  - **ZA-545 (Medium)** the four list grids delete a row with no question (WCAG 3.3.4; Umbraco asks first): a confirm
    with the item's name, as the role and user pages do, needs new text.
  - **ZA-546 (Medium)** the Sort panel (`SortChilden`, content and media) is sorted only by dragging (WCAG 2.1.1): Up
    and Down buttons per row with a status, as Reorder has (D300, D330).
  - **ZA-548 (Medium)** deleting a language that content uses fails with the database's own message ("SQLite Error 19:
    'FOREIGN KEY constraint failed'", seen in the browser): Core's language delete (10y-3's part holds Core).
  - **ZA-549 (Low)** small gaps of these screens: a new element type, composition or folder is titled "Create Content
    Type" (new keys needed); a role or user that does not exist shows an empty page with no message (the content type
    page says so and goes back, ZA-453); the Settings start page is empty when its only dashboards are ones the user may
    not open; the SEO checker's results are not announced (WCAG 4.1.3). Fixed here: the error bar's Dismiss is a named
    button (it was a `span` the keyboard could not reach, read as "🗙"; `blazor.web.js` closes the bar from its
    `dismiss` class), and the Redirects list is paged, 20 a page (with no page size it read and drew every redirect).
    Test: `ZA549_…` (seen failing).
  - Proposals: **ZP-231** (Low/Small) every editing side panel a form with Cancel beside Save, as Umbraco's sidebar
    modals have (Enter saves today only in Add tab, Change password and the validation panel); **ZP-232** (Low/Small) a
    named control (a link or button on the name) to open a list's row, as Umbraco's collection views make the name a
    link (the grids open a row only by `RowSelect`).
- **Verification:** Release build 0 warnings; full suite 2498 (2496 pass, 2 skipped: the ZA-472 tests; 2491 at `41b81275`) on SQLite, PostgreSQL, SQL Server LocalDB and Redis; the
  typography guard passes with the list at 167 (45 lines out); the localisation, accessibility and public-API guards
  pass. Browser (the dev site on a scratch copy of the sample database, port 5630, Playwright, Chromium): every screen
  of these folders in both themes, each page at 1280, 1440 and 1920 (85 screen states: the Structure, Users and
  Settings start pages and their dashboard tabs, the content and media dashboards, a role's users, a user, the Admin,
  Editor and a new role, Global Settings and Your account beside them, Languages, Dictionary, Audit Log, SEO Sitemaps,
  the SEO checker with its results, Redirects, four content types (a document type with compositions, one without,
  a composition, an element type) and a new one, Reorder on two of them; the panels Create language, Dictionary item,
  Add redirect, New sitemap, Update roles, Change password, a property's Validation, Change alias, Add tab). The
  computed styles match the tokens on every one: page title 20px/500, box title 16px/600, group and label 14px/600,
  help 14px/400 in the secondary colour, meta 12px/400, code in the monospace stack; one family (Radzen's Roboto Flex;
  the panel's close glyph "×" is Arial, in `Modal/`, 10ui-1's). axe-core 4.10.2 (WCAG 2.0/2.1 A, AA): nothing after
  ZA-540 and ZA-542. Keyboard: on the content type, role and user pages Enter in the name box (now in the header)
  saves, an empty name shows its message under the box in the header with the summary, and Tab goes from the name
  box to the header's tools. Not run: the Settings start page without dashboards for a non-administrator (an
  administrator is sent to Global Settings; read in the markup), the no-section page, a role that is not found, the
  Move content type and Sort panels (their Save row only), a screen reader, Firefox or Safari.
- **Proposed while building:** ZP-230 (Low/Small, Phase 12) the content type, role and user pages have no Actions menu
  (the tree's context menus, D220) in their header, as content and media pages do: a feature, not a visual change.
- **For the merge (shared files outside these folders):** `Docs/AdminUI.md` (one paragraph under "A page", one line
  under the validation panel), `TypographyKnownOffenders.txt` (only these folders' lines removed),
  `tests/…/Admin/AuditFixTests.cs` (ZA-315's test reads the alias's meta role), `Resources/ZauberText/Shared.resx`
  (`shared_done` removed), Roadmap D271's row (its button is Save now). `SectionDashboards` (Layout) wraps the Content
  and Media dashboards too: their start pages (10ui-2a's) get the box with no change of theirs, and the content
  dashboard's parts are h2s, so `ContentIndex` and `MediaIndex` need 10ui-2a's `AdminPageHeader` for their h1. Not touched: `admin-type.css`, the 10ui-1 parts, `admin.css` (not
  rebuilt: every class used is already in it), `ContentSection`, `MediaSection`, `Editors`, `Trees`, `Modal`.
- **At the merge** (onto 10ui-2b, after 10y-3): the known-offenders list keeps neither side's removed lines (2b's 96
  Editors lines, these 45), so it is 71, all `Admin/ContentSection` (10ui-2a's), and `TypographyGuardTests` pass;
  `shared_done` is used nowhere (10y-3's and 2b's code included); the Roadmap's 10y-3 Status line had a garbled ellipsis for "…",
  put right. Tests: 2526 (2524 pass, 2 skipped: the ZA-472 tests).
- **Release notes (D18):**
  - Changed: the Structure, Users, Settings and SEO pages have a title (`AdminPageHeader`) with their Create button
    beside it; the content type, role and user pages show their name box and tools in the page's header and Save at
    the bottom; the property validation panel's "Done" is "Save"; text sizes, weights and colours follow the admin's
    type scale and the theme in both light and dark.
  - Fixed: the Change alias panel's box is named by its label (its input's id is now `propertyChangeAlias`); Blazor's
    error bar is readable in the dark theme and its Dismiss is a button; the redirect panel's link is readable in the
    dark theme; deleting a role's last tab while it is shown no longer breaks the page, and its Edit tab shows on load;
    a list row's Delete no longer opens that row's edit panel; a new role's page is titled "Create Role"; the
    Redirects list is paged.
  - Text: the key `shared_done` is removed (a translation that had it keeps an unused line).

#### Phase 10ui-2d — the editor and media items: link tool, Sort, small form gaps, icon search, binned items — DONE (2026-11-29)
Built on branch `phase-10ui-2d` from `d800898e` (rework-2026 after 10ui-2a, 2b and 2c), beside 10ui-2e (Settings, SEO
and Users lists) and 10ui-2f (the Sort panel, Actions menus, panels as forms). It fixes the editor and media items
Phases 10ui-2a and 10ui-2b recorded, each decided Umbraco's way; behaviour changes, in the convention of
Docs/AdminUI.md "Typography and page layout". Recorded as D420–D426.
- **ZA-531 (D420):** the Radzen rich text editor's link tool is `InsertLink`, which opens ZauberCMS's link panel
  (every field labelled) in place of Radzen's dialog (two unlabelled inputs, an unnamed toggle); Ctrl+K; the cursor in
  a link edits that link (replaced, never nested); a picture stays inside its link.
- **ZA-524 (D421):** a binned media item or page opens read-only with "This item is in the recycle bin" and Restore
  (`RecycledItemNotice`, `ReadOnlyFields`), no Save or Create, its Actions the bin's, its Versions compared not
  restored; it follows a restore made anywhere; a missing id says "not found" and goes to the section's start after
  the first draw (the content editor showed the type list as if creating; the media page "This page could not be
  shown"). The content editor had no read-only binned view (fields editable, no Save, no notice): it has it now. A
  binned list-view page opens in the editor; a binned folder's page opens its item page; the media bin's tree opens
  its items (ZP-261, adopted and built).
- **ZA-539 (D422):** the navigation Sort panel orders a copy, asks "Discard changes?", and applies the order on Save.
- **ZA-537 (D423):** a typed link's Save is enabled as the address is typed; the navigation item's messages are under
  their boxes and tied to them (`FormValidation`); the upload's Save and Clear are disabled with no file.
- **ZA-538 (D424):** the icon chooser's search is ordinal ignore-case (starts-with first, then contains), 200 icons a
  page with "Show more" and the count said politely.
- **ZP-211 (D425, adopted):** the media item's footer breadcrumb of the folders above it.
- **Found and fixed while building** (older): **ZA-570 (Low)** a page whose item is not stored (the content type
  page, ZA-453) navigated during a full page load's first draw, which loaded the next page in full and lost its
  notification: it leaves after the first draw now, as the new not-found paths do; **ZA-577 (Low)** the Radzen
  editor's Insert image was hidden when it was the only tool of its group allowed.
- **Found by the audit and fixed:** **ZA-572 (High, older, reproduced, D426)** the Radzen rich text editor wrote its
  stored value into the admin unsanitised: an `<img onerror>` saved by a Content-section user ran in an
  administrator's session; the value is sanitised before Radzen draws it, and what is pasted. **ZA-573 (Low, older)**
  the content bin's Restore said nothing on success or when the page was gone. **ZA-574 (Low, older)** the Radzen
  editor's change was not awaited. **ZA-575 (Low, older)** the navigation tree's menu ran an `async void` (an error
  ended the circuit) and Delete sent the value once per level searched. **ZA-576 (Low, older)** the upload's paste
  script was not caught on first render and was kept by a component gone while it loaded. The phase's own edges,
  fixed before the commit: a binned item's page stayed read-only after a restore made elsewhere (Actions, the bin's
  tree, another user, a folder or page above it) and a second Restore re-saved a live page; a selected picture was
  replaced by a text link; the View drop-down and the Hide switch of a binned page were keyboard-operable; the
  Versions tab could not be compared and a long rich text not scrolled on a binned page; the footer breadcrumb did
  not follow a Move; a restored list-view page stayed in the editor; the focus fell to the page after Restore and
  after the icon chooser's last "Show more"; a binned media item's page left on any delete anywhere; the content
  editor in a side panel for a page gone stayed open empty; `NavigationItemSort` no longer put the order on the list
  it was given (now on Save).
- **Recorded for Phase 12:** **ZA-571 (Medium, older)** the navigation editor's Sort panel is sorted only by dragging
  (WCAG 2.1.1): the same fix as ZA-546, which 10ui-2f builds for the content and media Sort panel; take its
  component. Proposals **ZP-260** (a read-only state for property editors, as Umbraco's `readonly` property editor
  UIs have: the Block List opening its blocks read-only, pickers, Radzen's widgets by keyboard, TinyMCE) and
  **ZP-262** (Restore to another place when the parent is still in the bin, Umbraco's "Restore to").
- **`doublecheck`, then `/audit changed`** (a fresh diff reviewer and a U11–U14 unit reviewer, read-only; the
  builder's own browser walk as the product check): one High (ZA-572, older, reproduced in the browser and fixed), the
  Mediums and Lows above fixed but ZA-571 and the two proposals; doublecheck found the binned media page that left on
  every delete.
- **Verification:** Release build 0 warnings; full suite 2565 (2563 pass, 2 skipped: the ZA-472 tests; 2533 before) on SQLite, PostgreSQL, SQL Server LocalDB and
  Redis; the typography, localisation, accessibility and public-API guards pass (three public types added:
  `InsertLink`, `RecycledItemNotice`, `ReadOnlyFields`). Tests: `Editors/EditorAndMediaFixesTests` (32: the tool
  list and its HTML, the sort closed without Save, the panel's question, the messages tied to their boxes, the
  upload's Save, the icon match and page, the media page for a missing, binned and restored item and its leave rule,
  the folder page, the content editor for a binned and a missing page, the content type page's leave after drawing,
  the restore helper, the breadcrumb, the sanitised value). Browser (the dev site on a scratch copy of `app.db`, port
  5660, Playwright, Chromium; a scratch "Checks" tab on Text Page with the Radzen editor, a navigation tree and an icon
  picker): both themes, 1280/1440/1920 — the link panel from the tool and from Ctrl+K (a link added, edited in
  place, a picture linked), the navigation item panel's messages, a sort dragged then discarded and then saved, the
  icon chooser ("Home", "zzzz", Show more by the keyboard), the upload's Save before and after a file, a media item
  binned (Back, the bin's tree), read-only, restored from the notice by the keyboard and from Actions, an item inside
  a binned folder refused, the folder restored, a page binned and opened from the bin (tabs still open, every field
  disabled, Versions compared), restored from Actions; missing media item, folder, page and content type by a link
  and by a full page load (the notification stays, Back does not return to them); the stored script no longer runs;
  axe-core (WCAG 2.0/2.1 A, AA) clean on every screen. Not checked: a screen reader, Firefox or Safari, TinyMCE.
- **For the merge (shared files outside `Editors/` and `Admin/MediaSection/`):** `Admin/ContentSection/ContentEditor.razor`,
  `EditContent.razor`, `ContentVersions.razor` (a `ReadOnly` parameter), `Admin/StructureSection/ContentTypeEditor.razor`
  (the not-found navigation after drawing, an `OnAfterRender`), `Admin/Shared/EntityPages.cs` (an overload),
  `Admin/Shared/RecycledItemNotice.razor`(+css) and `RecycleBinRestore.cs` (new), `Shared/ReadOnlyFields.razor`(+css)
  (new), `ContextMenus/RecycleBinMenus/RestoreContextMenu.cs`, `Resources/ZauberText/Shared.resx`, `Media.resx`,
  `EditorDialogs.resx` (keys appended), `tests/.../Admin/ContentMediaLayoutTests.cs` (a fake in its helper),
  `tests/ZauberCMS.Core.Tests/Bootstrap/Snapshots/PublicTypes.txt` (+3), `Docs/AdminUI.md`, `Docs/Editors.md`,
  `Docs/Services.md`, this file, `.audit/report.md`, `.audit/history.md`.
- **At the merge** (onto 10ui-2e): `Shared.resx` keeps 2e's and these keys; `PublicTypes.txt` has `RecycledItemNotice`,
  `ReadOnlyFields` and `InsertLink` beside 2e's `GridRowName`; `ContentListView`, `CultureDomainsContentContextMenu` and
  `admin-accessibility.js` merged without a conflict. The typography list stays empty; the grid, async and resx guards
  pass. Tests: 2614 (2612 pass, 2 skipped: the ZA-472 tests).
- **Release notes (D18):**
  - Changed: the Radzen rich text editor's "Insert Link" opens ZauberCMS's link panel (a page or an address); a media
    item or page in the recycle bin opens read-only with Restore, and the media bin's items open; a page or media item
    that does not exist says so and opens the section's start; the navigation editor's Sort applies only on Save; the
    icon chooser's search ignores case and shows 200 icons at a time; the media item's footer shows its folders.
  - Security: the Radzen rich text editor sanitises its value before showing it (script, event handlers and unknown
    address schemes are dropped, and gone at the next save, as ZauberCMS's own editor does).
  - Added (public): `InsertLink` (`ZauberCMS.Components.Editors.Dialogs.RichTextEditor`), `RecycledItemNotice`
    (`ZauberCMS.Components.Admin.Shared`), `ReadOnlyFields` (`ZauberCMS.Components.Shared`), `ContentVersions.ReadOnly`,
    `Folder.NotificationService`.
  - Behaviour: `NavigationItemSort` no longer reorders the list it is given while it is dragged; it does so on Save.

#### Phase 10ui-2e — the lists: a question before a delete, a language in use refused, a named control per row — DONE (2026-11-29)
Built on branch `phase-10ui-2e` from `d800898e` (rework-2026 after 10ui-2a), beside 10ui-2d (Editors and Media) and
10ui-2f (the Sort panel, Actions menus, the editing panels as forms). It fixes the list and delete items 10ui-2c
recorded, each decided Umbraco's way by the coordinator; behaviour changes allowed (fixes, not a visual pass), the UI
in the convention of Docs/AdminUI.md "Typography and page layout" (the typography guard's list stays empty for these
files). Recorded as D430–D433.
- **ZA-548 (Medium), D430:** deleting a language that content used showed "SQLite Error 19: 'FOREIGN KEY constraint
  failed'". `DeleteLanguageAsync` refuses the default language and a language a page (the recycle bin's too) or a domain
  has, naming them; otherwise the language goes with its dictionary texts and its audit row in one
  `SaveChangesAndLog`. New `ILanguageService.CanDeleteLanguageAsync` (with `LanguageUsage`, `LanguageUsagePage`): the
  Languages page shows the service's reason without asking. Never the database's words: a page given the language
  meanwhile is named, any other failure is `languages_deleteFailed`. Tests: `Languages/LanguageDeleteTests` (11, on
  SQLite, PostgreSQL and SQL Server; the race made by a save hook that gives a page the language mid-delete).
- **ZA-545 (Medium), D431:** Languages, Dictionary, Redirects and Sitemaps deleted a row at once. Each asks with the
  item's name and what goes with it; the Delete is named with its row; the focus goes to the next row's Delete
  (`RemovalFocus`, ids from the items). Tests: `Admin/ListDeleteAndOpenTests` (the questions, the language helper's
  refusal, yes, no and Escape, the named and identified buttons).
- **ZP-232 (adopted), D432:** a named control to open a list's row: `GridRowName` (public) on the name column of the
  four lists, a role's users, the content list view and the dashboards; each grid named with its page's title through
  `data-zauber-grid-label` (Radzen 13.3 has no parameter for it; the admin's script names the `role="grid"` part).
  Tests: the link under a path base, the button, a row with no name, the Languages grid rendered, a guard that every
  admin grid with `RowSelect` is named and has a `GridRowName` (Media's folder list excepted: ZA-580, 10ui-2d's screen).
- **Found and fixed while building:** the admin script's D216 restore stopped while the focus was still on a removed
  row's control that the grid drew away a moment later (the Sitemaps page), so the focus fell to the page: it watches
  on while the focus stays on the control, finds the next control again by its id when the grid draws its rows once
  more, and its loops end when the person presses a key or the pointer; the Sitemaps page reloads what is stored after
  a refused save (its list had dropped the row already); a deleted redirect says so.
- **`doublecheck`, then `/audit changed`** (a fresh diff reviewer and a unit reviewer of the language service and the
  list screens, read-only, `audit-d800898-10ui2e`). Nothing Critical or High. Found and fixed:
  - the delete's audit row was saved on its own before the delete (a refused or failed delete left "Deleted Language"
    in the log): it is part of the change (AGENTS.md rule 5).
  - **ZA-582 (Medium, older condition)** Culture & Domains was offered only on published pages, so the refusal's advice
    could not be followed for a draft page: it is on every page, as Umbraco's Culture and Hostnames is (D430); a page in
    the recycle bin gets its own wording.
  - **ZA-583 (Medium, older)** a language whose culture was changed in place left the default language and the cached
    domains on the old code (D433). Test: `ZA583_…`.
  - **ZA-584 (Low)** a dictionary text in a language deleted since its panel opened failed on the foreign key after the
    item was saved: it is left out. Test: `LanguageDictionaryTests.ZA584_…`.
  - **ZA-588 (Medium, older)** the Languages, Dictionary and content list view grids went back to the first page with no
    filter after a change while the pager kept the old page: they reload in place (D431). Verified in the browser (a
    delete on page 2 stays on page 2; emptying it goes back to page 1).
  - `GridRowName` reads its `Id` before the panel opens (a grid that redraws by position could have given it another
    row's).
- **Recorded for Phase 12:** **ZA-580 (Low)** Media's folder list opens a row only by `RowSelect` (10ui-2d's screen, the
  coordinator may hand it to 10ui-2d); **ZA-581 (Medium, older)** Radzen material's error notification is red on a red
  tint, 2.8:1 (axe `color-contrast` on every error message, both themes; with ZA-519's theme decision); **ZA-585 (Low)**
  a page's language or a block restored to a language deleted meanwhile fails with the database's message
  (`SaveContentAsync`, high-risk file); **ZA-586 (Low)** a deleted or renamed sitemap's file stays in the web root and is
  served; **ZA-587 (Low, older)** the Sitemaps page saves its own copy of the whole list, losing another admin's change.
  Proposal **ZP-270** (Low/Small): the Languages list shows which language is the default and what uses each, as
  Umbraco's language list shows Default and Mandatory.
- **Verification:** Release build 0 warnings; full suite 2582 (2580 pass, 2 skipped: the ZA-472 tests) on SQLite, PostgreSQL, SQL Server LocalDB and Redis; the localisation, accessibility, typography,
  grid-column and public-API guards pass (three new public types in the snapshot). Browser (the dev site on a scratch
  copy of the sample database, port 5670, Playwright, Chromium; `10ui2e-browser`): Languages, Dictionary, Redirects,
  Sitemaps, a role's users, the Users, Structure, Media and Content dashboards and the Blog list view, in both themes at
  1280, 1440 and 1920 (axe-core on each page, each question and the refusal), by keyboard: Tab from Create to the first
  row's name (one stop of Radzen's own on the grid first), Enter and Space open the panel, Escape gives the focus back
  to the name; Delete on German and on the default language shows the service's reason and asks nothing; Escape on the
  question leaves the focus on Delete; a delete moves it to the next row's Delete; Enter on a user's name opens the
  user. axe: none on these screens but Radzen's error notification (ZA-581). Not verified in the browser: a grid's
  column filter kept after a delete (Radzen's `Reload()` passes it; the probe's filter popup selector failed), Culture &
  Domains opened on a draft page (a one-line condition), the language panel's culture change (tests).
- **Shared files** outside this part's own: `Docs/AdminUI.md` ("Dialogs", the list-page shape, "Accessibility"),
  `Docs/Services.md` ("Deletes"), `admin-accessibility.js` (section 1 and a new section 5), `RemovalFocus.cs`,
  `CultureDomainsContentContextMenu.cs`, `ContentListView.razor` (the name link, `Reload()`), the resx files (keys
  appended: Core `Languages`, Components `Settings`, `Seo`, `Shared`), `PublicTypes.txt`.
- **Release notes (D18):**
  - **Breaking:** `ILanguageService` has a new member, `CanDeleteLanguageAsync` (a site's own implementation adds it).
    `DeleteLanguageAsync` refuses the default language and a language that pages or domains have (it failed with a
    database error before), and returns "Language not found" for a language that is not there (it returned success).
  - Changed: Languages, Dictionary, Redirects and Sitemaps ask before a row is deleted; a language goes with its
    dictionary texts; a list's row name is a link or button (the row's click still works); Culture & Domains is on
    unpublished pages too; changing a language's culture updates Global Settings' default language when it was that
    language; the grids stay on their page and filter after a change.
  - Added: `GridRowName` (a plugin's grid can name its rows the same way, with `data-zauber-grid-label` on its grid);
    `LanguageUsage`, `LanguageUsagePage`.
  - Fixed: a deleted language's texts no longer stay in the cached dictionary; a dictionary text in a language deleted
    meanwhile no longer fails the save half-way.
  - Text: new keys `languages_deleteRefusedDefault`, `languages_deleteRefusedInUse`, `languages_deleteRefusedInUseRecycleBin`,
    `languages_deleteFailed`, `languages_usage*`, `settings_deleteLanguageConfirm`,
    `settings_deleteLanguageWithTextsConfirm_*`, `settings_deleteDictionaryItemConfirm`, `seo_deleteRedirectConfirm`,
    `seo_redirectDeleted`, `seo_deleteSitemapConfirm`, `shared_noName`.

#### Phase 10ui-2f — editor and panel fixes: the Sort panel by keyboard, Actions on the editors, panels as forms — DONE (2026-11-29)
Built on branch `phase-10ui-2f` from `d800898e`, beside 10ui-2d (Editors, MediaSection) and 10ui-2e (the Settings,
SEO and Users list pages). The items Phase 10ui-2c recorded, each decided Umbraco's way (D440–D445): fixes, so
behaviour changes; every screen touched in the convention of Docs/AdminUI.md "Typography and page layout", the
typography guard's list still empty.
- **ZA-546 (Medium), D440:** the Sort panel (`Admin/Shared/SortChilden.razor`) has an Up and a Down per row, named with
  the item, beside the drag; the pressed button keeps the focus, a polite status says where the row went; the moves
  write only the sort orders they have to (`SortChildrenOrder`, internal, through `MergedSortOrder`), Save numbers the
  rows still tied in the order shown and returns the items whose sort order changed, which the menus save.
- **ZP-230 (adopted), D441:** the content type, role and user pages end their header's tools with the item's Actions
  menu (`EntityActionsMenu.LoadItem`, the stored item read when it opens); a page whose tree has no item for it shows
  no button (the Users tree, until a plugin adds one); the tools in the Base outlined look.
- **ZP-231 (adopted), D443:** fifteen editing side panels are forms with Cancel beside the submit Save
  (`AdminFooterActions.SaveSubmitsForm`); Enter saves, Cancel asks "Discard changes?".
- **ZA-549 (Low), D442, D444, D445:** a new element type, composition or folder is titled as what it is; a role or user
  that is not there is said and the page goes back to Users; the Settings start page counts the dashboards the user
  sees; the SEO checker says its progress in a polite status.
- **Found and fixed while building** (all older):
  - **ZA-590 (Medium)** the content type page's Save put back the parent the type had when the page opened, so a Move
    from the tree (and now its Actions) was undone by the next Save: the Save keeps the stored parent. Test:
    `EditorPanelFixesTests.ZA590_…` (a guard on the Save; verified in the browser: Move into the Shared folder from
    Actions, then Enter in the description box: the parent stays).
  - **ZA-591 (Low)** the Move content type panel moved the type to the root when Save was pressed with no folder
    chosen, and had no way to say the root: the menu passes the current parent, and "Move To Root" is there for a type
    in a folder, as the content's Move has it. Test: `ZA591_…`; verified in the browser.
  - **ZA-592 (Low)** the content type page's "Content Type does not exist" (ZA-453) was lost when the address was
    opened or reloaded: a navigation in the circuit's first render reloads the browser's page. Said and left after the
    first render (D442). Verified in the browser on the three editors, opened directly and from inside the admin.
- **`doublecheck`, then `/audit changed`** (a fresh diff reviewer and a unit reviewer of the screens, read-only; the
  builder's browser walk). Nothing Critical or High. The phase's own, fixed: rows that shared a sort order stayed tied
  after a Sort, so the tree could show another order than the panel (Medium; Save numbers them, D440); items given out
  of sort order were moved by the wrong row (the panel shows them by sort order); Enter in New sitemap's content type
  filter saved the panel (seen in the browser; `admin-accessibility.js`, which also stops it saving a whole content
  type from the page's list boxes); Change password had no one-save flag; the missing-item and Settings start page
  navigations now replace the address; the editors' tools in D372's look beside the Actions button; release notes.
  Older, found and fixed:
  - **ZA-594 (Medium)** a page's Sort left out its unpublished children (a draft kept its number and landed anywhere)
    and was not offered on an unpublished page; the root Sort listed the 100 published root pages updated last. Every
    child and root page now, in sort order. Tests: `ZA594_…` (what the menus read).
  - **ZA-595 (Medium)** a content type folder could be moved into itself or a folder below it, which took it and every
    type in it out of the Structure trees: `SaveContentTypeAsync` refuses it, as a page's move below itself is refused
    (`content_contentTypeCannotMoveBelowItself`, Core). Tests: `ContentTypeFolderMoveTests`.
  - **ZA-596 (Medium)** Culture and domains deleted a stored domain, and its redirects, at once with no question, and
    the panel's Cancel did not bring it back: it asks first, by the domain's name. Verified in the browser (Cancel
    keeps it, the focus back on its Delete; Delete removes it); test `ZA596_…`.
  Not reproduced, dropped: Change tab choosing on the first arrow key (Radzen 13.3's list box moves without choosing;
  Enter chooses).
- **Recorded for Phase 12** (older; the coordinator reassigns):
  - **ZA-593 (Medium)** Radzen's notification titles fail contrast in the light theme (a success title #4caf50 on
    #e2f2e3, 2.38:1, axe `color-contrast`, seen on "Image Saved"); the theme's notification colours are shared CSS for
    10ui-3's final check.
  - **ZA-597 (Medium)** a media folder's Sort writes sort orders nothing in the admin reads: the media tree and lists
    are in name order (D320). Umbraco orders media by sort order; deciding it changes the media tree (Media, 10ui-2d's
    part, and Core's media levels).
  - **ZA-598 (Low)** the content type page's Save writes the whole type as the page has it, so a stored change an
    Actions item makes other than the parent (a plugin's rename, say) is undone by the next Save; the content page
    reloads on a change (D223), this page does not.
  - Proposals: **ZP-280** (Low/Medium) Delete as a tree action of the Structure and Users trees, so it is in the trees'
    menus and moves into the editors' Actions, as Umbraco's entity actions have it; **ZP-281** (Low/Small) a sort by
    name or by date created in the Sort panel, in one step, as Umbraco's Sort dialog has.
- **Verification:** Release build 0 warnings; full suite 2578 (2576 pass, 2 skipped: the ZA-472 tests; 2533 at d800898e) on SQLite, PostgreSQL, SQL Server LocalDB and Redis;
  the typography guard passes with the list empty; the localisation, accessibility and public-API guards pass. Browser
  (the dev site on a scratch copy of the sample database, port 5680, Playwright, Chromium, both themes, axe-core 4.10.2:
  nothing on any panel or page of this part): the Sort panel by keyboard (Tab to Up, Enter and Space: the focus stays,
  the status says the place; first and last do nothing; three Downs back to the order loaded and Escape closes with no
  question), by a drag, and its Save (the numbers stored as D440 says, the tree in the new order), with a draft child;
  the Actions menu on a content type, an element type and a folder (Move, Copy; Create Element Type, Create Folder),
  opened with ArrowDown and closed with Escape back on the button; no button on the role and user pages; the create
  titles; the missing role, user and content type opened directly; every converted panel (form, Cancel beside the
  submit Save, Enter saving and refused under the box, Cancel asking after an edit), Create language's drop-down
  filter (Enter picks, does not save); the SEO checker's status; the Settings start page (an administrator goes to
  Global Settings); the editors' header at 1280, 1440 and 1920. Not run: the Settings start page for a
  non-administrator with dashboards they may not open (a test of `ForSectionAsync`), the role and user pages' Actions
  with a plugin's item (a test of the source), a media folder's Sort (ZA-597), a screen reader, Firefox or Safari.
- **For the merge (shared files outside this part's):** `Shared/AdminFooterActions.razor` (`SaveSubmitsForm`),
  `Admin/Shared/EntityActionsMenu.razor` (`LoadItem`, no button without items), `Admin/Layout/SectionDashboards.razor`
  (`ForSectionAsync`), `wwwroot/js/admin-accessibility.js` (part 5), `Admin/ContentSection/Dialogs/` (four panels as
  forms), `ContextMenus/` (the Sort and Move menus), Core's `ContentService.ContentTypes.cs` and its Content and
  Membership `.resx` (a key; two comments), Components' Shared, Structure, Seo and Content `.resx` (keys at the end; two
  comments in Shared), `Docs/AdminUI.md`. Editors' and Media's panels (10ui-2d's) are not forms yet: the same two lines
  each.
- **At the merge** (onto 10ui-2d, after 10ui-2e): the content type page had two after-render hooks for a type not
  stored (2d's ZA-570 `_leaveTo`, this part's ZA-592 `_missing`): one is kept, this part's, which says the
  notification and leaves with `replace` once drawn, and both parts' tests (`ZA570_…`, `ZA549_ZA592_…`) pass;
  `admin-accessibility.js` keeps 2e's grid names (5) and this part's list-box Enter (now 6); `Seo.resx` and
  `Shared.resx` keep both sides' keys. The typography list stays empty; the grid, async and resx guards pass. Tests:
  2659 (2657 pass, 2 skipped: the ZA-472 tests).
- **Release notes (D18):**
  - Changed: the Sort panel has Up and Down buttons on every row and lists unpublished pages; a Sort writes only the
    sort orders that change (and numbers pages that shared one); the content type, role and user pages have an Actions
    menu; every editing side panel has Cancel beside Save, and Enter in a box saves; a new element type, composition or
    folder is titled as what it is; the editors' header buttons are outlined.
  - Fixed: a content type page no longer undoes a Move made after it was opened; Move content type no longer moves a
    type to the root when Save is pressed without a choice; a folder can no longer be moved into itself; a domain is
    deleted only once confirmed; a role or user that is not there says so; the Settings start page shows the
    dashboards the user may open; the SEO checker's progress is announced; Enter in a list box's filter no longer saves
    the form.
  - Breaking (plugins): `SortChilden<T>`'s result (`ModalResult.Data`) is the items whose sort order changed, in the
    new order, not every item, and `Items` is no longer reordered as rows move; `EntityActionsMenu` shows no button
    when no `ITreeContextMenu` lists its tree or section (with `Item` too). Added: `EntityActionsMenu.LoadItem`,
    `AdminFooterActions.SaveSubmitsForm`.
  - Text: new keys `shared_sortItemMoved`, `structure_createElementType`, `structure_createComposition`,
    `structure_createFolder`, `seo_checksRunning`, `seo_checksDone_one`/`_other`, `content_deleteDomainConfirm`, and
    Core's `content_contentTypeCannotMoveBelowItself`.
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
- **Verification:** Release build 0 warnings; full suite 2626 (2624 pass, 2 skipped: the ZA-472 tests) on SQLite,
  PostgreSQL, SQL Server LocalDB and Redis; the template smoke test passes (the generator's registration changed); the localisation, accessibility, typography, grid-column and public-API guards pass (one
  new public type in the snapshot). Browser (the dev site on a scratch copy of the sample database, port 5690,
  Playwright, Chromium; `10ui2g-browser`): the Languages page in both themes at 1280, 1440 and 1920 (axe-core: none;
  Tab from Create reaches the first name with no new stop, the new columns have none; the tick's hidden text, the Used
  by texts); the Sitemaps page by keyboard in both themes with two tabs as two admins (a rename writes the new file and
  the old one answers 404 at once; a delete in the second tab survives the first tab's edit; an edit of a sitemap the
  other deleted is refused, the list then empty, the files gone); Culture & Domains with a language deleted in the
  other tab (the message under the box, `aria-invalid` and `aria-describedby` on it, the focus there, the list without
  the deleted language; axe none); after the audit's fixes, the New sitemap panel by keyboard (a name whose file Main
  writes, and "Блог": each refused under the name, the panel open, the focus on the name, `aria-invalid` and
  `aria-describedby`; a good name saved, its file written and the old one removed). axe on a refusal: Radzen's error
  notification only (ZA-581). Not verified in the browser: a web farm (two servers; reasoned, and the record's tests),
  a version restore (tests).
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

#### Phase 10ui-2i — restore to a chosen place, media in sort order, Delete on the trees — DONE (2026-11-29)
Built on branch `phase-10ui-2i` from `2e0a607c`, beside 10ui-2g (languages and sitemaps) and 10ui-2h (read-only
editors, sorting, panel forms). The items Phase 10ui-2d and 10ui-2f recorded, each decided Umbraco's way
(D470–D473): behaviour changes; every screen touched stays in the convention of Docs/AdminUI.md "Typography and page
layout", the typography guard's list still empty.
- **ZP-262 (adopted), D470:** Restore of a page or a media item whose parent is binned or gone asks where to put it
  (`Admin/Shared/Dialogs/RestoreToPlace.razor`, a form with Cancel). Content is saved with the new parent
  (`SaveContentAsync`); media uses `RestoreMediaParameters.ChangeParent` and `ParentId`. A live parent is unchanged,
  and the restore goes back there with no question.
- **ZA-597 (Medium), D471:** a media folder's level, and `GetMediaOrderBy.SortOrder`, are sort order then name then
  id. A new item in a folder that has been sorted takes the next sort order; a folder of zeroes stays in name order.
- **ZA-598 (Low), D472:** the content type page listens for `OnContentTypeChanged`. A clean page shows the stored
  type; a dirty page says who changed it and can show the stored type after "Discard changes?". Its own save and a
  Move do not raise that notice. Deleted, the page leaves for the folder or Structure.
- **ZP-280 (adopted), D473:** `DeleteContentTypeContextMenu`, `DeleteRoleContextMenu` and `DeleteUserContextMenu`.
  The content type, role and user pages no longer have their own Delete button; Delete is in Actions. The Admin role
  has none. The open page leaves when the item is gone.
- **Found and fixed while building:**
  - **ZA-620 (Medium)** a media move into its own folder, or a folder below it, left it and everything in it in no
    tree, and the paths below a move were left stale. `SaveMedia` refuses that place and rewrites the paths below,
    as a page's move does. Tests: `MediaOrderAndPlacesTests`.
  - **ZA-621 (Low)** saving a role did not tell the Users tree, so the new name stayed the old one until a reload.
    The role page notifies `OnUserChanged` after a save. Seen in the browser (a new role in the tree).
  - **ZA-622 (Medium)** deleting a content type folder that still held element types, compositions or folders
    succeeded and those types left every Structure tree: the delete query's defaults had left them out.
    `DeleteContentTypeAsync` refuses a folder that still holds any type. Tests: `ContentTypeFolderDeleteTests`.
    Seen in the browser before the fix.
- **`doublecheck`, then `/audit changed`** over `2e0a607c` (the diff read against the audit lenses; the changed
  files and their callers). Nothing Critical or High, and nothing Medium left in this part's own work. The phase's
  edges that were wrong are ZA-620 and ZA-622, fixed before the commit, with tests. Not reproduced as still open:
  the content type page's own save is not taken for a change made elsewhere (the page remembers what it stored
  before it notifies); a user delete leaves the user page (`GetUserAsync` does not return a deleted user).
- **Verification:** the full suite was re-run first. The notes' two guard failures were already fixed in the working
  commit and did not recur: Release build 0 warnings; 2705 tests (2703 pass, 2 skipped: the ZA-472 tests; 2659 at
  `2e0a607c`) on SQLite, PostgreSQL, SQL Server LocalDB and Redis. The typography, grid, async, localisation and
  public-API guards pass. Browser, on a scratch copy of the sample database, port 5710, Playwright, Chromium,
  axe-core 4.10.2: ZA-598 with two sessions of one administrator (a clean content type page reloaded to the new
  name, the tree with it, and said nothing; a dirty page kept "Unsaved note" and said "Home page was changed by
  Admin after you opened it", with "Show the stored type"); the dark theme (`material-dark-base.css`) of Restore
  (Deutsch, whose parent About was binned, asked where to put it; the keyboard moved the tree and Enter on Save
  restored it under Blog; the status said the place; the dialog's title is the page-title role, 20px/500, the help
  the help role, 14px/400, on the dialog background; axe reported nothing) and of Delete (the Language content
  type's Actions, opened from the keyboard, asked "Delete the content type Language?"; the confirm is the dark
  dialog colours; axe reported nothing; Cancel left it; the Admin role's menu has no Delete, the Editor role's has
  it). Not run: a screen reader, Firefox or Safari, a second administrator's session (the two sessions were two
  circuits of one account), a media restore in the dark theme (the content one was; the media path is the same
  panel, and the light-theme media restore was done while building).
- **Release notes (D18):**
  - Changed: Restore of a page or a media item whose parent is in the recycle bin or gone asks where to put it.
    Media in the admin is in sort order, then name. The content type page reloads, or warns, when the stored type
    changes. Delete of a content type, a role and a user is in the tree's Actions, not a button on the page.
  - Fixed: a media item can no longer be moved into its own folder; a content type folder that still holds types
    can no longer be deleted; saving a role updates the Users tree.
  - Added (public, no break): `RestoreToPlace`; `DeleteContentTypeContextMenu`, `DeleteRoleContextMenu`,
    `DeleteUserContextMenu`; `RestoreMediaParameters.ChangeParent` and `ParentId`; `GetMediaOrderBy.SortOrder`.
  - Text: `shared_restoreTitle`, `shared_restoreParentInBin`, `shared_restoreParentGone`, `shared_restoreToTopLevel`,
    `shared_restorePlaceNotChosen`, `shared_restorePlaceNotChosenInTree`, `shared_restorePlaceTopLevel`,
    `shared_restorePlaceChosen`, `structure_deleteContentTypeNamedConfirm`, `structure_deleteFolderConfirm`,
    `structure_cannotDeleteContentType`, `structure_contentTypeDeletedBy`, `structure_changedElsewhere`,
    `structure_changedElsewhereDetail`, `structure_showStoredType`, `structure_someoneElse`, `users_roleDeletedBy`,
    `users_userDeletedBy`, and Core's `media_restoreToFolderNotLive`, `media_cannotMoveBelowItself`.

#### Phase 10ui-2h — read-only property editors, Sort by keyboard and by name or date, editor and media panels as forms — DONE (2026-11-29)
Built on branch `phase-10ui-2h` from `2e0a607c`. The items Phase 10ui-2d and 10ui-2f left, each decided Umbraco's way
(D460–D465). Behaviour changes. Every screen touched stays in the convention of Docs/AdminUI.md "Typography and page
layout"; the typography guard's list is still empty.
- **ZP-260 (adopted), D460–D462:** every property editor has a read-only state. `IContentProperty.ReadOnly` is a
  default interface member (`=> false`), so an editor written before it compiles and works unchanged.
  `DynamicContentProperty` passes `ReadOnly` only to an editor that declares `[Parameter] public bool ReadOnly`, and
  while the host is read-only (its own `ReadOnly`, or the cascading `ReadOnlyFields` on a binned page, D421) it drops
  `ValueChanged`, so an old editor's typing is not taken. Every built-in editor honours it: the value stays readable
  and nothing changes it (Radzen's `ReadOnly` where the component has it, `Disabled` where it has not; pickers, tags,
  lists and the navigation tree show their items with no add, remove, choose or drag). A read-only Block List's one
  button per block is "Open …" (`editors_openItem`), which opens the block in `ContentEditor` with `ReadOnly`: fields
  read-only, Close in place of Save, nothing asked and nothing kept. A navigation item opens the same way
  (`NavigationItemEditor.ReadOnly`).
- **ZA-571 (Medium), D463:** the navigation editor's Sort panel is sorted with the keyboard, as the content Sort is
  (D440): an Up and a Down per row named with the item, the focus kept on the button pressed, the place said in a
  polite status. The rows are one public component, `Shared/SortRows<TItem>`; `SortChilden` and `NavigationItemSort`
  both use it. The panel still orders a copy and applies it on Save (D422).
- **ZP-281 (adopted), D464:** the Sort panels put every row in one order at once: "Sort by" Name, A to Z or Z to A,
  and (the content and media Sort) Date created, oldest or newest first. Names are compared in the admin's language,
  ignoring case. `SortChildrenOrder.SortBy` hands the sort orders the rows were given out again, so a row that keeps
  its place keeps its number and a sort back to the order first shown is no change. Save writes only the rows whose
  number changed (D440).
- **ZP-231 (remainder, adopted), D465:** the Editors' and Media's editing side panels are forms with Cancel beside
  the submit Save, as D443 made the others: every property editor's settings panel, the link panel, the navigation
  item and Sort panels, Move media, the media form in a panel and Upload media. The upload shows Cancel only when it
  is the panel (`MultipleMediaUpload.ShowCancel`). A plugin's settings panel with the old `<AdminFooterActions
  Save="Save"/>` still works. Not forms: a media pick's crops, the tag manager (each change saved at once) and the
  choosers.
- **Found and fixed while building** (older):
  - **ZA-610 (Low)** the tag editor listed a tag it had just added with a new id, so the next rename or sort saved a
    second tag with the same name: after an add it reloads the tags as stored. Test:
    `ReadOnlyEditorsAndSortTests.ZA610_…`.
- **`doublecheck`, then `/audit changed`** over `2e0a607c` (the whole diff, lenses on the changed files). Nothing
  Critical or High. The phase's own, found in the browser and fixed: a binned page's Block List "Open" was a
  `<button>` inside `ReadOnlyFields`' disabled fieldset, so it could not be pressed (D462). It is a link
  (`role="button"`, Enter and Space), which a disabled fieldset does not disable. Test:
  `ZP260_a_read_only_block_list_…` (the open control is that link).
- **Recorded, open for the next part** (not Phase 12; the coordinator assigns them and builds them):
  - **ZA-611 (Medium)** the tag editor's sort is drag-only (`Shared/TagEditor.razor`, a `SortableList` with a drag
    handle and no Up or Down). With the keyboard only, tags cannot be put in order (WCAG 2.1.1). Fix it with
    `SortRows`, as D440 and D463 do. Not this part.
  - **ZA-612 (Medium)** a binned page's property boxes are disabled by that same fieldset, so the text cannot be
    selected or copied. D461 wanted Radzen's `ReadOnly`, which keeps the text selectable; the name box, outside the
    fieldset, is. Taking `disabled` off the fieldset would also let an editor written before `ReadOnly` be changed
    (D460 keeps the fieldset for those). Not this part.
- **Verification:** Release build 0 warnings. Full suite 2728 (2726 pass, 2 skipped: the ZA-472 tests) on SQLite, SQL Server LocalDB, PostgreSQL and Redis. The typography, localisation, accessibility and public-API
  guards pass. Browser (the dev site on a scratch copy of the sample database, the installer creating the
  administrator, port 5700, both themes, the keyboard, axe-core 4.10.2): a binned page's name is read-only and its
  fields cannot be edited, and after the fix its block opens in a panel with Close and no Save; the content Sort
  panel (the same `SortRows` as the navigation Sort, and the sample has no navigation editor) moves a row with
  Enter, keeps the focus, says the place, sorts by name with the status "Rows sorted: Name, Z to A", and Cancel
  asks before discarding; a text property's settings panel is a form with Cancel and a submit Save. axe: one
  `region` violation (content outside a landmark), the same in both themes, nothing else on these screens. Not
  walked: the navigation Sort on a page (no navigation property in the sample; `ZA571_…` covers it), a media side
  panel (the sample has no media; Create Folder opened the page form, which has a submit Save and no Cancel, as
  D465 says for the page), a screen reader, Firefox or Safari.
- **Release notes (D18):**
  - Changed: a page in the recycle bin shows every property editor read-only, and a read-only Block List opens its
    blocks to be read; the navigation Sort panel has Up and Down on every row; the Sort panels can order every row by
    name, and the content and media Sort by date created; the Editors' and Media's editing panels have Cancel beside
    Save, and Enter in a box saves.
  - Fixed: adding a tag no longer lists a copy that the next save stores again.
  - Added (no breaking change): `IContentProperty.ReadOnly` (a default member; an editor that does not declare the
    parameter still compiles, and while the host is read-only its `ValueChanged` is not taken), `ContentEditor.ReadOnly`,
    `NavigationItemEditor.ReadOnly`, `PickerItem.Draggable`, `SortRows<TItem>`, `MultipleMediaUpload.ShowCancel`.
  - Text: `editors_openItem`, `shared_sortBy`, `shared_sortByNameAscending`, `shared_sortByNameDescending`,
    `shared_sortByDateCreatedAscending`, `shared_sortByDateCreatedDescending`, `shared_rowsSorted`.

#### Phase 10ui-2k — the tag editor sorts by keyboard, read-only property text can be copied — DONE (2026-11-29)
Built on branch `phase-10ui-2k` from `71cacacc` (rework-2026, which already has 10ui-2g, 10ui-2h and 10ui-2i). The two
items Phase 10ui-2h recorded, each decided Umbraco's way (D490, D491). Behaviour changes. Every screen touched stays
in the convention of Docs/AdminUI.md "Typography and page layout"; the typography guard's list is still empty.
- **ZA-611 (Medium), D490:** the tag editor's sort was drag-only. It uses `SortRows<TItem>`, as the content and
  navigation Sort panels do (D440, D463): an Up and a Down per row named with the tag, the focus kept on the button
  pressed, the place said in a polite status. `ItemContent` is the name box and the remove. A move is saved at once,
  the way a drag already was (`SetSortOrders`); there is no second Save (the tag editor is not a form, D465). Test:
  `ReadOnlyEditorsAndSortTests.ZA611_…`.
- **ZA-640 (Low), found while building:** renaming a tag saved it with sort order 0 (the parameter's default), so the
  order a move had stored was lost on the next load. The rename sends the tag's sort order. Test: `ZA640_…`.
- **ZA-612 (Medium), D491:** a binned page's property boxes sat in `ReadOnlyFields`' disabled fieldset, so the text
  could not be selected or copied. The fieldset stays. `DisableNativeControls` (default true, so a plugin page's raw
  boxes stay blocked, D421) is false on the content and media pages: an editor that declares `ReadOnly` is not inside
  a disabled fieldset, so its text is `readonly` and can be copied, and the host still drops `ValueChanged`. An editor
  that does not declare `ReadOnly` is put in its own disabled fieldset by `DynamicContentProperty`. The content URL
  and the media name and alt text are `ReadOnly`; a binned media item's file box is disabled and its remove is not
  offered. Test: `ZA612_…` (a read-only text value is not disabled, and `ValueChanged` is dropped; an editor that
  ignores `ReadOnly` is still in a disabled fieldset).
- **`doublecheck`, then `/audit changed`** over the phase's diff. Nothing of the phase's own left open at Medium or
  above.
- **Verification:** Release build 0 warnings. Full suite 2821 (2819 pass, 2 skipped: the ZA-472 tests) on SQLite,
  SQL Server LocalDB, PostgreSQL and Redis. Browser (a scratch copy of the sample database, the installer creating
  the administrator, port 5730, both themes): the tag editor's Up and Down moved News to position 2 of 2, kept the
  focus on "Move News down" and said so; a binned page's Heading was read-only, not disabled, and its text
  ("ZauberCMS") was selected, in both themes. axe-core 4.10.2 on that page (light): `region` and `landmark-one-main`,
  the admin shell's existing landmark gaps, nothing from these two changes.
- **Release notes (D18):**
  - Changed: the tag editor can be sorted from the keyboard; a page or media item in the recycle bin keeps its text
    selectable and copyable while read-only.
  - Fixed: renaming a tag keeps its sort order.
  - Added (no breaking change): `SortRows<TItem>.ItemContent`, `ReadOnlyFields.DisableNativeControls` (default true,
    so a plugin page that relied on the disabled fieldset keeps it).

### Phase 10i — Accessibility pass — DONE (2026-11-28)
ZA-128 (Low): labels on icon buttons and inputs, keyboard access and roles for the clickable divs (every tree
button), `label for` matching real ids, focus in side panels; 10g's and 10g-2's screens; with ZA-194, ZA-261…ZA-264
and ZA-270. With it and 10k (each back-office user's admin language, an extra part the owner asked for on
2026-11-28, merged after it) **Phase 10 is complete** (10–10l). Made on its own branch (`phase-10i`, from b50f841) beside the Phase
10h audit, Phase 11j, 10j and 10l, and merged after them (below). Decisions D150–D156, the bar WCAG 2.1 AA as Umbraco's back office
(D150); the conventions are in [AdminUI.md](AdminUI.md) "Accessibility", for plugin authors too.
- **Icon-only buttons (ZA-128, D151).** New `Shared/IconButton.razor` (`Label` required: the `aria-label` and the
  tooltip). Every icon-only button of the admin, the editors and the account pages is named: the shared list, tag,
  dictionary and picker editors ("Remove {0}"), the property rows of a content type, the nav groups' "…" ("Actions
  for {group}"), the pickers, the block list, the navigation editor, the settings screens, the SEO screens, the
  Global Settings API keys; the split buttons name both parts (`ButtonAriaLabel`, `OpenAriaLabel`); the blank
  layout's error box closes with a named button.
- **Clickable divs (ZA-128, D153).** `TreeButton` is a link (`Url`) or a button (`OnClick`); the profile menu uses
  Radzen's `RadzenProfileMenuItem`s with the menu's `Click`, which its arrow keys reach (`ProfileMenuItem` obsolete,
  made a button); the icon choosers (content type, role, editor note settings), the content type cards, the colour
  swatches, the editor note, the dashboard's unpublished count, a property's alias and the list settings' "Clear"
  are buttons. CSS `zauber-plain-button`, `zauber-tree-button`, `zauber-focus-ring` in Tailwind's components layer
  (`:where`, so Radzen's and the utility classes win); `admin.css` rebuilt.
- **Labels (ZA-128, D152).** `PropertyInfo` gains `For`, `LabelId`, `DescriptionId`; the settings screens, the
  content and media forms, the dialogs, Global Settings, the content type page, the language and dictionary dialogs
  and the SEO screens link each label to its input, and give Radzen's drop-downs, numerics, lists and colour pickers
  `aria-label`/`AriaLabel` or a named group. `DynamicContentProperty.PropertyName` (from `ContentEditor` and
  `UserEditor`) makes each property editor a group named by the property; the built-in single-input editors name
  their input with it (`Editors/Models/EditorAccessibility.cs`, internal). The account pages' `label for` points at
  the inputs' ids (Login, ForgotPassword, ResetPassword: the ids were missing), the login's email box is
  `autocomplete="username"`, status messages are `role="status"`/`role="alert"`. **The role page** (10g): the
  Sections box is a `fieldset` named by its legend and described by its help and by the caption that explains the
  disabled sections. **Your account** (10g-2): its three parts are forms (Enter sends; password managers see a
  username field), the captions describe the boxes they explain, the messages keep their roles.
- **Side panels (ZA-128, D154).** The vendored modal: the dialog is named by its title and takes the focus when it
  opens; `BlazoredModal.razor.js` keeps Tab inside the top panel, closes it on Escape (not when Escape is the
  control's: an open drop-down or menu, a field being typed in, a code or rich-text editor (ZA-314); not when the
  panel hides its close button) and
  puts the focus back on what opened it (for a panel opened from a menu, the element focused before the menu; the
  panel below when that is gone). The close button is a Tab stop again (it was taken out of the order on the first
  render); the focus trap's empty edges stay as a fallback and no longer take the focus.
- **Trees (ZA-128, D155).** `BaseTree.AriaLabel`; the built-in trees name themselves, a tree in a nav group takes
  the group's heading, and the nav groups are groups named by their headings. The Menu key or Shift+F10 opens the
  focused node's context menu (`Trees/BaseTree.razor.js` gives Radzen's node the event). Tree text sits in a span of
  its own (the recycle bin's node had no name), a media thumbnail beside its name has `alt=""`.
- **The admin's frame.** The section links are a `nav` ("Sections") and the current one is `aria-current="page"`;
  the sidebar toggle and the account menu have names of their own; the logo is hidden from screen readers; the
  navigation-width divider says its value as soon as it is rendered (axe: a focusable separator needs
  `aria-valuenow`); the users list has a page title; the sign-out page has `lang` (the request's culture).
- **ZA-194 — fixed.** With registration off the registration page renders the not-found view in the view's own
  layout (`LayoutResolverService`), as `EntryPage` does; with no not-found view the heading stays in the account
  layout; the 404 is unchanged. Tests `ZA194_with_registration_off_the_not_found_view_is_shown_in_its_own_layout_not_the_account_layout`,
  `With_registration_off_and_no_not_found_view_the_plain_heading_stays_in_the_account_layout`.
- **ZA-261 — fixed.** The redirect panel's Domain list is named "Domain" (every field of the panel is labelled);
  the page checker's address box is named "Page address", with a hint as its placeholder. Tests `ZA261_…` (2).
- **ZA-262 — fixed.** A list view row's button says "Move to recycle bin" (named "Move to recycle bin: {page}") and
  asks first, as the tree's Delete does (with the pages below it when there are any); the row's own click no longer
  opens the page under the question (found in the browser: the click went on to the row). Tests `ZA262_…` (3: the
  question, the row's name, and a theory that the page is moved only on yes).
- **ZA-263 — fixed.** The SEO property's Open Graph picker takes one image and no other media
  (`AllowedMediaTypes = [MediaType.Image]`, `MaxAllowed = 1`); the picker refuses anything else when it is chosen.
  Test `ZA263_the_open_graph_image_picker_takes_one_image_and_no_other_media`.
- **ZA-264 — fixed (D156).** `EditImage` removed with its commented-out button, its `EditImage()` and its 15 texts;
  an image-cropper editor with crops as data is ZP-020.
- **ZA-270 — fixed.** The "Show more" row's text is the plural sentence `shared_treeShowMore` ("Show {0} more
  ({1})", by the next page's count, with `shared_treeNotShown` "{0} not shown" as its counted phrase: D170, D172, at
  the merge), through `TreeExtensions.ShowMoreText(L, more)`: the trees' templates take the localiser
  (`Create{Standard,Content,Media}TreeTemplate<T>(receiver, loadMore, text)`), `TreeNodeText(L)` gives a level's
  text, the media folder's button uses it. `TreeLoadMore.Name` is gone (`NextCount`, `NotShownCount`); the guard's
  `NotText` line for `TreeLoadMore.cs` is removed; the parameterless templates gain overloads that take the
  localiser, for a tree that loads the row when it is selected. Tests `ZA270_…` (3).
- **Found while building and fixed:** **ZA-310** (Low) `Admin/Shared/ExtendedDataEditor.razor`, a public component
  that nothing used, whose boxes changed nothing and whose remove button did nothing (and had no name): removed.
  **ZA-312** (Low) the SEO property's change frequency and priority did not report a change, so a page saved after
  changing only one of them kept the old value: both report it (checked in the browser).
- **Recorded for Phase 12:** **ZA-311** (Low) Radzen's tree writes its expander as `role="presentation"
  aria-hidden="false"`, which axe reports as a critical `aria-required-children` on every tree with an open node;
  the browser's accessibility tree is right (groups of tree items), so it is Radzen's markup, not a ZauberCMS defect:
  check again with the next Radzen version (Phase 12 updates the packages) and report it upstream.
- **`/audit changed` over the phase** (a diff reviewer given the diff and the docs, and a product agent walking the
  changed screens with the keyboard and axe, after the two `doublecheck` reviewers whose findings were fixed: the
  drop-downs, numerics and switches that still took Radzen's own names, `aria-describedby` on a switch's input, the
  dialog's name with its header hidden, a right-click on a tree's empty space, Radzen's popups moved to the body,
  the parameterless tree templates, the panel's opener sent before its render, the list view's keys):
  - **ZA-313 (High, older: since a679705) — fixed.** Create Language always failed with "Language not found": the
    panel gave a new language a made-up id, which the service took as an edit of a language it could not find. It
    sends none for a new one (`CreateLanguage.SaveParameters`). Test `ZA313_…`; in the browser Welsh was added.
  - **ZA-314 (Medium, new in 10i) — fixed.** Escape in Radzen's HTML editor (the rich-text property, the editor-note
    settings) or any editable text closed the side panel and dropped its edits; with ZA-317 in mind Escape is also
    left to a field being typed in (D154 as written). Checked in the browser (editable text, a text box, a button).
  - **ZA-315 (Medium) — fixed.** In the dark theme the property names and aliases on the content type and role
    pages were 1.25:1 and 1.61:1 (fixed black and gray-700): the theme's colours now. Test `ZA315_…`; axe in the
    dark theme no longer reports them.
  - The phase's own leftovers corrected: `general_moreActions` and `zauber-focus-ring` (unused) removed, the
    modal's dead `OnModalClosed` and `FocusTrap.SetFocus` removed, two orphaned guard comments removed, Editors.md's
    editor contract given the accessibility rule, D151's "does not build" made exact (warning RZ2012; an error in
    ZauberCMS's own build).
  - **Recorded for Phase 12:** ZA-316 (Medium: typing in the Add Property or block-type chooser adds the first
    match), ZA-317 (Medium: no question before unsaved changes are dropped), ZA-318 (Medium: the accessibility
    leftovers, first the block list by keyboard), ZA-319 (Low: small admin defects); ZA-311 widened to Radzen's
    colour picker. Proposals ZP-021…ZP-026 (an Actions menu on the pages, panel titles, validation by the field,
    page titles, block labels, a full picker).
- **Tests**: `tests/ZauberCMS.Components.Tests/Accessibility/` (`AccessibilityGuardTests`: every icon-only button in
  the shipped .razor files has a name, only buttons and links take a click, with a test of the scan itself;
  `SharedAccessibilityTests`, `EditorsAndSeoTests`, `ContentAndMediaTests`, `StructureSettingsUsersAccountTests`).
  Full suite 1631 (all pass, none skipped) on SQLite, PostgreSQL, SQL Server LocalDB and Redis.
- **Browser check** (the dev site from the worktree on a scratch copy of `app.db`, `http://127.0.0.1:5380`, after
  the installer; keyboard only where it says so; Playwright's accessibility snapshot for the names; axe-core 4.10
  injected from cdnjs, WCAG 2.0/2.1 A and AA rules): Tab through the header (sidebar toggle, the five sections in
  "Sections", the theme toggle, "Your account menu"), the sidebar ("Actions for Content", tree "Content", tree
  "Recycle Bin", the divider) and the page; in the content tree ArrowDown to Home, the Menu key and Shift+F10 open
  its context menu (8 items), the arrows move in it, Escape closes it and the focus is back on the tree; Copy from it
  opens the side panel: the focus is on the dialog "Copy Content", Tab and Shift+Tab stay in it (close, tree,
  switch, button), Escape closes it and the focus goes back to the tree; the account menu opens with Enter, "Your
  account" with Enter opens the panel (three forms), Enter in the name box saves it (`role="status"`), Escape in the
  box keeps the panel and Escape on its button closes it, the focus back on the account menu; with a drop-down open
  in "Domains & Culture" the first Escape closes the list and the second the panel; Escape in editable text keeps
  the panel (ZA-314); Create Language adds a language (ZA-313); the role page's Sections fieldset is described by its help and
  caption; a list view's "Move to recycle bin" with Enter asks (focus in the question), Escape keeps the page; with
  registration off `/Account/Register` is the site's own 404 page, as an unknown address is; the sign-out page says
  `lang="en-US"`. axe, serious and critical: none on Content, a content page, Media, Settings, Global Settings,
  Structure, a content type, Users, the role page, the users list (after its title), the Copy panel, the login,
  registration (off), forgot-password, home and 404 pages, apart from ZA-311 (Radzen's tree). **Not verified:** a
  real screen reader (NVDA, JAWS, VoiceOver: the accessibility tree and axe stand in for it); every dialog and editor
  one by one (the guard tests, the component tests and the sweep cover them; the panels share the modal); the
  installer (the site was installed early in the run; it was built with labels in Phase 7); Escape inside TinyMCE and
  the code editor (kept by the rule, not tried); colour contrast beyond axe's check of the screens above; the block
  list editor by keyboard.
- **Merged onto Phases 11j, the 10h audit, 10j and 10l** (made from b50f841). 10j's plural rules apply to 10i's text:
  the "Show more" row (ZA-270), 10i's one count sentence, is `L.Plural` by the next page's count with the count not
  shown as a counted phrase (`shared_treeShowMore_other`, `shared_treeNotShown_other`; English has one form for every
  count), in `TreeExtensions.ShowMoreText`, so the five trees' rows and the media folder's button follow it; the
  ZA-270 tests read the forms, and the English one has a count of one too. The SEO property's length warnings keep
  10j's `L.Plural` inside 10i's live region. 10i's other new keys have no count; their placeholders match the
  arguments (the 10h audit's check). `TreeButton`'s link was already `ToSiteUrl` (D101), so 11j's source scans pass.
  The 10h audit's additions to ZA-128 (the sign-out page's `lang`, six icon buttons, two pages' `label for`) were
  built by 10i. Full suite after the merge 1732 (all pass, none skipped) on SQLite, PostgreSQL, SQL Server
  LocalDB and Redis (1631 on its own branch); Release build 0 warnings; template smoke test and
  `tests/commit-back-test.sh` pass.
- **Release notes (D18):**
  - The admin is usable with the keyboard and a screen reader (WCAG 2.1 AA, D150): named icon buttons, labelled
    fields, buttons and links instead of clickable boxes, trees that open their context menu with the Menu key or
    Shift+F10, side panels that take the focus, close on Escape and give the focus back. Plugin authors: AdminUI.md
    "Accessibility" (`IconButton`, `PropertyInfo For`, `DynamicContentProperty.PropertyName`, `BaseTree.AriaLabel`).
  - New: `IconButton`; `PropertyInfo.For`/`LabelId`/`DescriptionId`; `DynamicContentProperty.PropertyName`;
    `BaseTree.AriaLabel` and `AriaLabel` on `ContentTree`, `MediaTree`, `ContentTypeTree`, `GenericTree`, `UsersTree`;
    `TreeExtensions.ShowMoreText`, `TreeExtensions.TreeNodeText(IStringLocalizer<ZauberText>)`,
    `TreeExtensions.Create{Standard,Content,Media}TreeTemplate<T>(IStringLocalizer<ZauberText>)`,
    `TreeLoadMore.NextCount`/`NotShownCount`.
  - Escape closes the top side panel as its close button does (a panel without a close button is not closed by it).
  - A list view's Delete is now "Move to recycle bin" and asks first. The SEO property's Open Graph image takes an
    image only. Changing only the SEO change frequency or priority is saved.
  - `ProfileMenuItem` is obsolete (use Radzen's `RadzenProfileMenuItem`).
  - Breaking: `EditImage` (the media image editor nothing opened) and `ExtendedDataEditor` (unused, did nothing) are
    removed; `TreeLoadMore.Name` is removed (`TreeExtensions.ShowMoreText`); the `Create{Standard,Content,Media}TreeTemplate<T>(object, Func<TreeLoadMore, Task>)`
    overloads take the localiser as a third parameter, and a tree that shows `TreeLoadMore` rows with a parameterless
    template gets the row without text until it passes the localiser (`Create…TreeTemplate<T>(L)`); `PropertyInfo`'s
    description is a `span`, not a `label`.

### Phase 11 — Engineering baseline, API clean-up, v5 — DONE 2026-11-27
ZA-089, ZA-087, ZA-094, ZA-090, ZA-091, ZA-092, ZA-164 (Medium); ZA-109, ZA-118, ZA-119, ZA-120, ZA-121, ZA-123,
ZA-124, ZA-125, ZA-126, ZA-131, ZA-165 (Low).

The owner asked for Phase 11 before 10f–10i (2026-11-27); 10f–10i follow it and work to the conventions it sets.
Done in parts, one commit each, in this order:

| Part | Scope | Status |
| --- | --- | --- |
| 11a | ZA-164, ZA-165 (found in Phase 10e) | DONE 2026-11-27 (D41, D42; ZA-166 found and fixed) |
| 11b | Baseline: ZA-131, CI and release hardening ZA-089, ZA-109 | DONE 2026-11-27 (D43, D44) |
| 11c | Packaging and template: ZA-087, ZA-094, ZA-118, ZA-119, ZA-123, template smoke test | DONE 2026-11-27 (D45–D47; ZA-168 found and fixed, ZA-167 found, to 11d) |
| 11d | Start-up and DI: ZA-120, ZA-121, ZA-167 (found in 11c) | DONE 2026-11-27 (D48–D50; the 11c CI failure fixed) |
| 11e | Breaking: remove the unwired MVC path (ZA-090), Radzen/Modal-typed contracts out of Core (ZA-091) | DONE 2026-11-27 (D51, D52) |
| 11f | Breaking: internalise non-contract types (ZA-092), naming conventions (ZA-124) | DONE 2026-11-27 (D53, D54) |
| 11g | Content finders (owner request, 2026-11-27: D55); breaking: split the large services, remove `Content.Url` (ZA-125), custom components get an id or DTO (ZA-126), `IDbContextFactory` decision | DONE 2026-11-27 (D55–D59) |
| audit | `/audit changed` over 2f4dc41..773505c | DONE 2026-11-27 (ZA-169…ZA-186 fixed; ZA-187…ZA-198 to 10f, 10g, 10i, 12) |
| audit follow-ups | The owner's answers to the audit's questions: ZA-185, ZA-198 | DONE 2026-11-27 (D60, D61) |

- **Found in Phase 10e, do first (done in 11a, below):** ZA-164 (the front end's 404 page is sent with an empty body; reproduce in a bare
  .NET 10 app, then render `Zauber:NotFoundComponent`), ZA-165 (a redirect's domain is ignored).
- **Baseline:** ZA-131 (`Directory.Build.props`, analyzers, central package management, `.editorconfig`,
  `.gitattributes`, an SDK pin, a vulnerability scan in CI); CI and release hardening ZA-089, ZA-109.
- **Packaging and template:** ZA-087 (npm manifests in the Components package), ZA-094 (pinned asset package in the
  template), ZA-118 (un-skips its waiting test), ZA-119 (package metadata), ZA-123 (template rough edges).
- **Start-up and DI:** ZA-120 (discovery and configuration fail silently), ZA-167 (a list setting adds to its
  defaults instead of replacing them: `ImageResize:ContentRoots`), ZA-121 (DI leftovers, among them the
  unused `IdentityUserAccessor` that `ICurrentUserAccessor` replaces).
- **The deliberate breaking batch for v5:** internalise non-contract types (ZA-092), move Radzen-typed contracts
  out of Core (ZA-091), remove the unwired MVC path (ZA-090), naming conventions (ZA-124), split the very large
  services and remove `Content.Url` (ZA-125), give interactive custom components an id or DTO instead of the whole
  `Content` (ZA-126).
- The method-scoped DbContexts → `IDbContextFactory` (a known deviation in [Standards.md](Standards.md); no finding
  needs it since ZA-011 was fixed in Phase 10). Do it here or drop it from the deviations list.

#### Phase 10ui-2j — sitemap files, Global Settings saves, members-only pages, a deleted element type — DONE (2026-11-29)
Built on branch `phase-10ui-2j` from `71cacacc` (which already has 10ui-2g, 10ui-2h and 10ui-2i). The items Phase
10ui-2g recorded for Phase 12, each decided Umbraco's way and built here (D480–D484). No screen's markup changed, so
the typography guard's list stays empty.
- **ZA-600 (Low), D480:** a sitemap xml that is in the web root when the site is built is not a static web asset.
  `ZauberCMS.targets` drops every top-level `wwwroot/*.xml` the project did not name. `MapStaticAssets` has no
  endpoint, so removing the file answers 404, and a publish does not ship the stale file. `UseStaticFiles` serves
  the file the generator writes. The template and `ZauberCMS.Web` gitignore those files. The dev site imports the
  targets, because a project reference does not.
- **ZA-601 (Low), D481:** Global Settings saves only the fields the page changed onto the stored settings
  (`GlobalSettingsSave`). A language's culture change, or another admin's save of a field this page did not touch,
  stays. API keys are merged by name. Two saves from one loaded copy keep both sets of fields.
- **ZA-602 (Low), D482:** a sitemap leaves out a page that has roles of its own or under an ancestor. One query per
  run reads the content ids that have a role.
- **ZA-603 (Low), D483:** restoring a version whose block's element type was deleted since leaves that block out,
  and any block inside it, and takes their ids out of the block-list values. The result warns
  (`content_restoreBlockTypeGone`). The restore succeeds.
- **ZP-290 (adopted), D484:** between the six-hourly runs the generator reads the stored list's `DateUpdated` every
  two minutes and runs when another server has saved the list. No schema change.
- **`doublecheck`, then `/audit changed`** over `71cacacc` (the diff, lenses on the changed files). Nothing Critical
  or High. No new finding.
- **Verification:** Release build 0 warnings. Full suite 2829 (2827 pass, 2 skipped: the ZA-472 tests) on SQLite, SQL Server LocalDB, PostgreSQL and Redis.
  Template smoke test passes (a generated `blog.xml` is not published and is not an endpoint; a named `keep.xml` is;
  a file written at run time is served, and removing it answers 404 with a page). The typography guard passes.
  Browser (the dev site on a scratch copy of the sample database, the installer creating the administrator, port
  5720): Global Settings saves the site name and shows it again; the Sitemaps page opens. Not walked: a version
  restore of a deleted element type (no such type in the sample; `ZA603_…` covers it), a second server
  (`ZP290_…` covers the date check).
- **Release notes (D18):**
  - Fixed: a sitemap file that was in the web root at build time is no longer served empty after it is removed, and
    is not published. Global Settings no longer writes back a field it did not change. A page restricted to members
    is no longer listed in the sitemap. Restoring a version no longer fails when a block's element type was deleted.
  - Changed: the other servers of a site write a sitemap change within two minutes, from the stored list's date.
  - Text: `content_restoreBlockTypeGone`.

#### Phase 10ui-3 — the final UI check — DONE (2026-11-29)
Built on branch `phase-10ui-3` from `7df8775c` (rework-2026). The owner's check: consistent fonts and UI through
the admin, its side panels, the account pages and the installer (D400–D406).
- **ZA-519, ZA-581, ZA-593 (Medium), D400.** `App.razor` and `BlankLayout` load Radzen's WCAG material themes.
  The appearance toggle keeps the WCAG file (`ThemeService.Wcag`). Measured after that, in both themes: success
  and info notification titles pass 4.5:1; a light warning title was about 1.7:1 (4.37:1 at a 35% mix) and a dark
  error title about 4.1:1. Warning text is 30% of the severity mixed with the text colour (4.76:1 on the real
  tint); error text is 50%, as `validation.css`. The dark theme's input border, which Radzen 13.3's WCAG file
  does not raise (13.4.0 does; that update is Phase 12), is 70% of the text colour toward the page (at least 3:1
  in both themes). White on primary and white on success pass with the WCAG files.
- **ZP-210 (adopted), D401.** `--rz-link-color` is the primary colour. One accent.
- **ZA-525, ZA-534 (Low), D402.** `Tailwind/input.css` uses theme tokens (drop zone, dragging tint, error text,
  the sidebar's active item). `admin.css` rebuilt. The guard scans `input.css`.
- **ZA-532 (Low), D403.** The side panel's close control, and the account error bar's dismiss, are a Material
  `close` icon at `zauber-icon-sm`, still named Close.
- **ZA-533 (Low), D404.** Save's `BusyText` is `general_save`.
- **ZA-580 (Low), D405.** The media folder grid has `data-zauber-grid-label` and a `GridRowName` per row. It is
  out of `ListDeleteAndOpenTests`' exception list.
- **D406.** `TypographyKnownOffenders.txt` stays empty. A new offence fails.
- **Along the way.** Tree icons that the markup guard cannot see (they are built in C#) use `zauber-icon-muted`
  and `var(--rz-danger)` instead of `dimgray` and hex. The recycle-bin menus' icon colour is `var(--rz-danger)`.
  The validation count uses `--rz-on-danger-dark`.
- **The walk** (Playwright, Chrome, scratch copy of the sample database, the installer creating the administrator,
  port 5640; both themes; 1280, 1440 and 1920; keyboard; axe-core 4.10 WCAG 2.1 A/AA). The empty-database
  installer step, every setup pane, the account pages (login, forgot password, access denied, the 404 when
  registration is off), and the admin: Content, Media, Structure, Users, Settings, Languages, Dictionary,
  Global Settings, Audit, SEO checker, Sitemaps, Redirects, create content, create media, create content type,
  create role, a tree selection, and the create-language side panel. No font outside Roboto, Material Symbols
  or monospace. No axe violation on those screens. The installer's own palette stays the one D365 writes inline,
  because the installer runs before the theme's stylesheet; its type is Roboto at the admin's sizes.
- **`doublecheck`, then `/audit changed`** over `7df8775c`. Nothing left open but ZA-472 (Radzen's tree, D341).
  Radzen 13.3's dark WCAG file omitting the input border is covered by D400's token, not left for Phase 12.
- **Verification:** Release build 0 warnings. Full suite 2836 (2834 pass, 2 skipped: the ZA-472 tests) on SQLite,
  SQL Server LocalDB, PostgreSQL and Redis. Template smoke test passes.
- **Release notes (D18):**
  - Changed: the admin and the account pages use Radzen's WCAG contrast colours. Links are the primary colour,
    the same accent as the buttons. A warning or error notification's text is darkened or lightened so it meets
    WCAG AA on its tint.
  - Fixed: the side panel's close control is an icon in the admin's font. Save keeps the word Save while it is
    busy. A media folder's list can be opened from the keyboard by the item's name. The upload drop zone, the
    Block List's drag tint and upload errors follow the theme, including the dark one.

#### Phase 11a — The not-found page and redirect domains — DONE (2026-11-27)
ZA-164 (Medium); ZA-165, ZA-166 (Low) fixed. Decisions D41 (not-found answer) and D42 (redirect domains), taken
Umbraco's way as delegated.
- **The not-found page (ZA-164, D41).** Reproduced on the dev site: `/nope-page` answered 404 with
  `Content-Length: 0`. The same in a bare .NET 10 Blazor app (`dotnet new blazor`, no `NotFoundPage`, no status-code
  pages, a catch-all page that sets `Response.StatusCode = 404`): 404 and no body. It is the framework:
  `RazorComponentEndpointInvoker` (.NET 10) skips writing the rendered HTML when the status is 404, the request is not
  a re-execution and no `NotFoundPage` path was set, so that `UseStatusCodePages` can re-execute. In the bare app a
  404 set from `Response.OnStarting` kept the HTML. New `HttpContext.SetStatusCodeWhenResponseStarts(int)` (Core,
  `ZauberCMS.Core.Extensions`) does that and changes only a response still at 200 when it starts, so a redirect
  (302) or the error page (500) that comes later keeps its status. `EntryPage` sets 404 itself whenever it has no
  page for the address (any `NotFoundComponent`, also one that is not found), so a site's view needs no code;
  `NotFound404` and the registration page when it is off use the helper too. A null `NotFoundComponent` no longer
  throws.
- **Redirect domains (ZA-165, D42).** `RedirectMiddleware` keeps each redirect's `DomainId` in its compiled list
  (redirects for a domain before the ones for all, each newest first) and, only when some redirect has a domain,
  reads the request's domains from the cached domain list (`GetCachedDomainsAsync`, cleared when a domain is saved)
  on each request, so an edited domain is matched by its new address. `InvokeAsync`'s signature is unchanged
  (`IContentService` comes from the request's services when needed). `RedirectRules.FindLoop` skips rules for another
  domain and orders like the middleware.
- **Domain matching (ZA-166, new and fixed).** The rule is now one internal helper, `DomainMatching` (Core,
  `ZauberCMS.Core.Content`), used by content routing (`MatchDomainWithContent`) and redirects. Found while extracting
  it: a domain's path matched as a prefix of characters (`example.com/en` matched `/english`), and of two domains that
  both matched (`example.com` and `example.com/fr`) the first in the list won. Now the path matches whole segments
  (and a trailing `/` on the domain is ignored), and the longest matching domain is the request's.
- Tests: `Bootstrap/NotFoundStatusTests` (over HTTP: a Blazor app on Kestrel at a free port; the helper keeps the
  HTML at 404; a 404 set during the render is sent empty, which tells us if .NET changes it; a redirect and the error
  page after the helper keep 302 and 500; a found page stays 200), `Seo/RedirectDomainTests` (ZA165 domain only,
  every host, domain wins for the same address, regex, a domain with a path, an edited domain, loops across
  domains; ZA166 segment matching and the longest domain). Full suite 1016 (1015 pass, 1 skipped for ZA-118) on
  SQLite, PostgreSQL, SQL Server LocalDB and Redis; Release build 0 warnings.
- Verified on the dev site (`ZauberCMS.Web`), Development and Production: `/nope-page` and `/nope/deeper` answer 404
  with the not-found view's HTML (title "404 Missing Page"); `/` 200; `/media/nope.jpg` 404 from the static files
  (no view, as before); `/admin` 302 to the login page; `/Account/Register` 200 (registration on). Not checked in a
  browser: the registration page with registration off (the same helper; covered by the HTTP tests' mechanism) and a
  redirect with a domain on a running site (no account in the tracked `app.db`; the middleware tests cover it).
- **Release notes (D18):**
  - Addresses with no page now get the site's not-found view with status 404; since the move to .NET 10 they were
    sent as an empty 404. ZauberCMS sets the status: a site's own `NotFoundComponent` that sets
    `Response.StatusCode = 404` itself should drop that line (the line makes .NET send the page empty). A site page
    that shows a not-found view of its own calls `HttpContext.SetStatusCodeWhenResponseStarts(404)`.
  - Redirects with a domain now apply only on that domain (they applied on every host); for the same From URL the
    one for the request's domain wins over one for all domains. Redirects without a domain are unchanged.
  - A domain with a path (`example.com/en`) now matches only `/en` and the addresses below it (not `/english`), and
    of two domains that both match a request the longer one wins (it was the first in the list).
  - New public `HttpContextExtensions.SetStatusCodeWhenResponseStarts`. Breaking: none.

#### Phase 11b — Engineering baseline, CI and release hardening — DONE (2026-11-27)
ZA-089 (Medium); ZA-109, ZA-131 (Low) fixed. Decisions D43 (analysers and warnings) and D44 (one version from one
commit), taken as delegated.
- **Build baseline (ZA-131).** `Directory.Build.props` (repository root): target framework, nullable, implicit
  usings, the analysers (D43), warnings as errors, NuGet audit of direct and transitive packages, and the four
  packages' shared version and metadata (`Version`, authors, licence, URLs, tags), plus the `CopyNuGetPackage` target
  the four csprojs repeated. `LangVersion` is left to the SDK (it follows the TFM). `tests/Directory.Build.props`
  imports it and keeps the test settings. `Directory.Packages.props`: central package management, every version
  once. The four packages no longer carry a `PackageReference` to each other next to the `ProjectReference`; the
  packed dependency comes from the `ProjectReference` and its `Version`, so CI and `release.ps1` stamp one line.
  `.editorconfig` (indentation as the files already are, the Standards' code style as IDE suggestions, the
  analyser levels with reasons), `.gitattributes` (`* text=auto` and binary types: every tracked text file is
  already LF in the repository, so `git add --renormalize` changes nothing), `global.json` pins the SDK to the 10.0
  band (`10.0.400`, `rollForward: latestFeature`, no previews) and keeps the test runner. CI's build job takes its
  SDK from `global.json` and ends with a scan that fails on any vulnerable package, direct or transitive
  (`dotnet package list --vulnerable --include-transitive`; it exits 0 either way, so the step reads its JSON).
- **The template stays self-contained.** `ZauberCMS.Template/Directory.Build.props` (empty) and
  `Directory.Packages.props` (central management off) stop the repository's files for the template package and the
  template site; they sit beside `template/`, so they are not packed. The template site keeps its explicit versions.
- **Analyser hits fixed (D43).** About 100: culture-dependent formatting and parsing (cache keys, HTML attributes,
  user names, the installer's row count, `SplitStringUsing`, the validator's property paths) now invariant;
  `EnsureNotStartsWith`/`EnsureNotEndsWith` compare the character ordinally; view paths compared ordinally;
  `Any()` on lists and arrays replaced by `Count`/`Length`; private members that use no instance data made static;
  a shared `JsonSerializerOptions` for the content type export; `Regex.Count`; `MD5.HashData`; the generic
  `CreateDelegate`; `GC.SuppressFinalize` in the modal's `Dispose`; a fixed log template for Identity errors;
  `InvalidOperationException` instead of `NullReferenceException`/`Exception` (the validator without an `EditForm`,
  an unknown database provider); Components declares English as its neutral resource language. Suppressed at the
  site with the reason: the four EF search queries (`ToLower()` is translated to SQL `LOWER()`; the culture overloads
  are not, ZA-017), the MD5 behind the obsolete `ToMd5` (ZA-031), the public mutable statics of `AssemblyManager`
  (ZA-092, 11f).
- **CI and release (ZA-089, ZA-109, D44).** `.github/workflows/ci.yml`: `permissions: contents: read` for the
  workflow and `contents: write` only for the publish job; `actions/checkout` and `actions/setup-dotnet` pinned by
  commit (tag in a comment) and moved to their latest majors; the build job's checkout keeps no credentials;
  `paths-ignore` for Markdown, `Docs/`, `.audit/`, `.claude/`, IDE folders and `LICENSE`. The publish job reserves
  the version first (pushes the tag; fails if it exists on another commit or was pushed meanwhile), checks that the
  five packages were built, pushes them in dependency order (`--skip-duplicate` only on a rerun of the tagged
  commit), then commits the stamped version back. Version parsing accepts `X.Y.Z-label`; a version that is not
  semver fails the run. `release.ps1` reads and stamps `Directory.Build.props` and the template's two csprojs,
  keeps each file's encoding and no longer adds a blank line per run (the 40 it had added are removed).
- Tests: `Packaging/BuildBaselineTests` (no `Version` on a solution `PackageReference` and each one in
  `Directory.Packages.props`; one `Version` for the four packages; the template's stop files; the template site's
  explicit versions; the SDK pin; actions pinned by commit; read-only default permissions; tag pushed before the
  build and the package pushes, in dependency order), `Shared/CultureInvariantTests` (`SplitStringUsing` under
  de-DE read "1.5" as 15; a soft hyphen made `EnsureNotStartsWith` drop the first letter; both seen to fail before
  the fix). Full suite 1026 (1025 pass, 1 skipped for ZA-118) on SQLite, PostgreSQL, SQL Server LocalDB and Redis;
  Release build 0 warnings, also with `--no-incremental`. Dev site (`ZauberCMS.Web`, Release) smoke-run: `/` 200,
  `/nope-page` 404 with the not-found view, `/admin` 302 to the login page, `/Account/Login` 200, nothing logged as
  an error.
- Packages: the four packages and the template were packed before and after; their nuspecs (dependencies and
  versions, `exclude` flags, metadata) and file lists are the same, and every file except the assemblies has the
  same size. `dotnet msbuild -getProperty` on the template site shows the template's stop files in use
  (`ManagePackageVersionsCentrally` false, no warnings as errors, analysers at the SDK default).
- **Not run: CI itself.** It runs only on GitHub, and nothing was pushed to `main-static`. Checked locally instead:
  `actionlint` 1.7.12 with `shellcheck` 0.11.0 (clean); the version, stamp and commit-back steps run as written
  against a scratch git repository with a bare origin (first release, rerun, partial failure, a set major, a stale
  lower version, a prerelease and its second push, a prerelease below a release, a non-semver version, a tag only on
  the remote, a tag pushed between fetch and push, two tags on HEAD); the scan step against the solution (passes)
  and against a project with a vulnerable package (fails); `release.ps1`'s functions against copies of the three
  files (round trip byte for byte). The first push to `main-static` after this is the first real run.
- **Release notes (D18):**
  - Build and contribution only; nothing a site sees changes, except: `StringExtensions.SplitStringUsing` parses
    numbers with the invariant culture (it used the server's: "1.5" was 15 under de-DE), and
    `EnsureNotStartsWith`/`EnsureNotEndsWith` compare the character exactly.
  - `FluentValidationValidator` without a cascading `EditContext` throws `InvalidOperationException` (was
    `NullReferenceException`); an unknown `Zauber:DatabaseProvider` throws `InvalidOperationException` (was
    `Exception`, which still catches it).
  - Identity errors are logged with a fixed template (`Identity error {Code}: {Description}`).
  - Breaking: none.

#### Phase 11c — Packaging and the template — DONE (2026-11-27)
ZA-087, ZA-094 (Medium); ZA-118, ZA-119, ZA-123 (Low) fixed; ZA-168 (Low) found and fixed; ZA-167 (Low) found and
assigned to 11d. The template smoke test Phase 2 left for here is built and runs in CI. Decisions D45 (package
metadata and dependencies), D46 (the smoke test), D47 (the template's `.gitignore` and profiles), taken as
delegated.
- **npm manifests (ZA-087).** The Components package shipped `package.json` and `package-lock.json` as content and
  contentFiles, so they appeared in every site's project (and its publish output); the exclusion pointed at a
  path on one machine (`..\Users\…\zaubercms.rte\1.0.0-beta9`). They are now `None` items: in the IDE, not packed.
- **Framework scripts (ZA-094).** The template site pinned `Microsoft.AspNetCore.App.Internal.Assets` 10.0.0, which
  nothing ever moved, so new sites served the 10.0.0 `blazor.web.js`. It sets `RequiresAspNetWebAssets` instead:
  the SDK adds the asset package of its own ASP.NET Core version (10.0.15 with SDK 10.0.404). The Web SDK sets it
  by itself only when the site has `.razor` files of its own, which a site without the starter views has not.
- **Packaged settings (ZA-118).** `ZauberCMS/appsettings.json` (copied into a site that has none) gets the
  `Zauber:ImageResize` section the template and Web files have; the parity test waiting for it is un-skipped.
- **Package metadata (ZA-119, D45).** `Directory.Build.props`: `PackageReadmeFile` (`ReadMe.md`), `PackageIcon`
  (the template's existing logo, `ZauberCMS.Template/images/logo.png`), `RepositoryType`, Source Link
  (`PublishRepositoryUrl`, `EmbedUntrackedSources`), symbol packages (`IncludeSymbols`, `snupkg`), `Deterministic`,
  and `ContinuousIntegrationBuild` on GitHub Actions. `CopyNuGetPackage` copies each `.snupkg` to `NugetSource/`
  with its package; CI checks the four symbol packages and `dotnet nuget push` sends them with the packages. The
  project-wide `NoWarn CS0618` in Components is gone: its one obsolete use (the content editor's URL field bound
  to `Content.Url`) goes through a private property with a local suppression and the reason (ZA-125 retires the
  property in 11g). Components, Routing and ZauberCMS no longer repeat Core's packages (EF Core providers, Identity,
  Radzen, ImageResize, ZauberCMS.RTE, the EF tools and more); Serilog.Sinks.Async stays on ZauberCMS. Cruft removed:
  `UpToDateCheckInput`, `Compile Remove`, `Folder` and `AdditionalFiles` entries for files that do not exist or
  that the Razor SDK adds by itself, and ZauberCMS's `wwwroot` content item (it has no `wwwroot`). Kept: Core's
  `lib/…/ZauberCMS.Core.runtimeconfig.json`, which EF's design package asks for because `migrations.ps1` runs
  `dotnet ef` with Core as the start-up project.
- **Template rough edges (ZA-123, D47).** The launch profile "Umbraco.Web.UI" is now `https`, with an `http` one
  beside it; `template/.gitignore` is new (the template csproj's `NoDefaultExcludes` packs it, and the smoke test
  checks it reaches the site). The sample's `/Home/Error` was already gone (Phase 10e, D33). The starter `_Imports`,
  layout and views came in Phase 7.
- **Logging settings (ZA-168, new and fixed).** Found by the smoke test's log check: the three `appsettings.json`
  files logged to `Logs\log.txt`, which on Linux is a file named `Logs\log<date>.txt` in the content root, not a
  `Logs` folder; and they listed the `WithThreadId` and `WithMachineName` enrichers, whose packages ZauberCMS does
  not reference, so Serilog skipped them. Now `Logs/log.txt` and `FromLogContext` only, the same in the three files.
- **Found (ZA-167, to 11d).** `ImageResizeSettings.ContentRoots` starts as `["img", "images", "media"]` and the
  configuration binder adds the configured list to it: with the shipped settings a site has each root twice, and a
  site that sets its own roots cannot drop the defaults. Seen with the binder in a scratch program.
- **Template smoke test (D46).** `tests/template-smoke.ps1`: builds the four packages and packs the template at
  `<Version>-smoke.<UTC time>` into a local feed, installs the template in a private hive (`--debug:custom-hive`),
  creates `SmokeSite`, checks its files, restores exactly that version, builds and publishes it, starts it in
  Production on a free port, goes through the installer over HTTP (SQLite, the starter kit) and checks the home
  page, `blazor.web.js` (fingerprinted and plain), a 404 with its page, the admin signed in and each of its 11
  scripts and styles (Radzen, BlazorMonaco, the Components assets: the transitive static web assets after the
  dependency change), and the site's log. It then removes the version from the NuGet cache and `bin`, and the work
  folder. CI: a `pwsh` step at the end of the build job.
- Tests: `Packaging/PackageContentsTests` (ZA087 the manifests are not content and no machine path is left; ZA119
  readme, icon, Source Link and symbols set and their files exist, no project hides CS0618, no package repeats what
  its project references bring; ZA094 `RequiresAspNetWebAssets` and no pinned asset package; ZA123 `.gitignore`,
  `NoDefaultExcludes`, no "Umbraco" profile, no `/Home/Error`; CI runs the smoke test in the build job),
  `AppSettingsParityTests` (ZA-118's test un-skipped; ZA168 the Serilog section is the same in the three files,
  forward slashes, only `FromLogContext`). All nine were run against the previous commit and failed there. Full
  suite 1034 (all pass, none skipped) on SQLite, PostgreSQL, SQL Server LocalDB and Redis; Release build 0
  warnings, also with `--no-incremental`.
- Smoke test runs: Windows PowerShell 5.1 on Windows (passes; the first run found the 303 after the installer's
  posts and the expected "no database" error, and the script was corrected), and PowerShell 7.6 in the
  `mcr.microsoft.com/dotnet/sdk:10.0` Linux container with `GITHUB_ACTIONS=true` on a copy of the working tree
  (passes, all 44 checks, 54 seconds). Afterwards the NuGet cache, the repository's `bin` folders and the machine's installed
  templates (ZauberCMS.Template 4.1.0 from a local feed) were as before. Dev site (`ZauberCMS.Web`, Release,
  Production): `/` 200, `/nope-page` 404 with the not-found view, `/admin` 302 to the login page,
  `/Account/Login` 200, `_framework/blazor.web.js` 200, logs in `Logs/`.
- Packages before and after (all five packed from the previous commit and from this one, file lists and nuspecs
  compared): Core, Components, Routing, ZauberCMS gain `ReadMe.md`, `logo.png`, `<readme>`, `<icon>` and the
  branch in `<repository>`, and a `.snupkg` with the PDB (Source Link to the commit checked in it). Components
  loses `content/` and `contentFiles/` `package.json` and `package-lock.json`, its `contentFiles` nuspec section,
  its `runtimeconfig.json`, and 9 dependencies (ImageResize, Components.Web, Diagnostics.EF, Identity.EF, EF
  SqlServer, EF Sqlite, Localization, Radzen, ZauberCMS.RTE); Routing loses 3 (Components.Web, EF Sqlite,
  Localization); ZauberCMS loses its `runtimeconfig.json` and 11 (Humanizer, MailKit, Components.Web,
  Diagnostics.EF, Identity.EF, EF SqlServer, EF Sqlite, Localization, Logging.Abstractions, Radzen,
  Serilog.AspNetCore), all still reached through Core (or Components, for Humanizer) at the same versions. The
  template gains `content/template/.gitignore`; its csproj and launch settings changed inside.
- **Not verified:** CI itself (GitHub only; nothing pushed to `main-static`); a push of a `.snupkg` to nuget.org
  (the first release is the first); how nuget.org renders `ReadMe.md` (its images are on gitbook.io, which
  nuget.org may not show).
- **Release notes (D18):**
  - The packages now have a readme and the ZauberCMS icon on nuget.org, and symbol packages with Source Link:
    a debugger can step into ZauberCMS from a site.
  - The Components package no longer puts `package.json` and `package-lock.json` into a site's project and its
    published output. A site that has them from an earlier version can delete them.
  - Components, Routing and ZauberCMS declare fewer direct dependencies; the same packages reach a site through
    ZauberCMS.Core at the same versions.
  - New sites from the template take the framework scripts from the SDK (`RequiresAspNetWebAssets`). **A site made
    from an earlier template** still pins `Microsoft.AspNetCore.App.Internal.Assets` 10.0.0 and serves the old
    `blazor.web.js`: remove that `PackageReference` and add `<RequiresAspNetWebAssets>true</RequiresAspNetWebAssets>`.
  - New sites get a `.gitignore` (the SQLite file, media, the resize cache and logs are left out) and the launch
    profiles `https` and `http`.
  - The shipped settings log to `Logs/log.txt` (on Linux the old `Logs\log.txt` made a file with a backslash in its
    name) and drop two enrichers that had no package. An existing site keeps its own `appsettings.json`; one on
    Linux can change the path itself. The packaged settings now have the `Zauber:ImageResize` section (same values
    as the code's defaults).
  - Breaking: none.

#### Phase 11d — Start-up and DI — DONE (2026-11-27)
ZA-120, ZA-121, ZA-167 (Low) fixed. Decisions D48 (start-up checks), D49 (a configured list replaces the default) and
D50 (DI leftovers), taken as delegated. Also fixed first: the CI run of 11c (2cd1fb6) failed on GitHub's Linux runner
in `PackageContentsTests.ZA119…`, which joined the icon's MSBuild path (`ZauberCMS.Template\images\logo.png`) with
its `\`; on Linux that is part of a file name. The test turns it into the platform's separator (the packing itself
was not affected). That run stopped at the tests, so CI had not yet run the template smoke test; this push is its
first run.
- **Start-up checks (ZA-120, D48).** `ZauberSettingsValidator` (internal, `IValidateOptions<ZauberSettings>`,
  `ValidateOnStart`): a `Zauber:Plugins:StorageProvider`/`EmailProvider`/`CaptchaProvider` that names no discovered
  provider, and an `AdminDefaultLanguage` that is not a culture, stop the start; the message names the setting, the
  value and the providers found. `AddZauberCms(app)` reads the settings first, so it fails before anything is
  mapped. `ProviderService` gives the same message if a wrong name gets past start-up; a blank storage or email
  provider is no provider (it threw `KeyNotFoundException` for an empty string). `FindWarnings`: a `SiteUrl` that is
  not an http(s) address, and a `NotFoundComponent`, `StarterComponent`, `MissingView` or `Identity:AccountLayout`
  that is not found, are warnings at every start. An unknown `Zauber:DatabaseProvider` names the setting and the
  three providers.
- **What the bootstrap skips is logged (ZA-120).** `AddZauberCms(builder)` runs before logging exists, so it
  collects warnings in `StartupMessages` (internal singleton) and `AddZauberCms(app)` writes them through
  `ILoggerFactory` (category `ZauberCMS.Startup`): an assembly whose types cannot all be loaded (the loader errors,
  once per assembly), an `IStartupPlugin`/`IExternalAuthenticationProvider` without a parameterless constructor, and
  a non-public class in the site's or a plugin's assembly that implements a discovery interface (the list is
  `ExtensionManager.DiscoveryInterfaces`; a test checks every name is a public interface). A bootstrap
  constructor that throws now fails with `InvalidOperationException` naming the type (was
  `TargetInvocationException`). The public `GetBootstrapInstances<T>()` is unchanged.
- **Discovery cache (ZA-120).** It was keyed by `T` alone, so `GetImplementations<T>` with a predicate, or with
  `onlyExportedTypes: false`, returned the dictionary of an earlier call, and `AssemblyManager.SetAssemblies` did not
  clear it: a second host in the same process (tests, or a site that builds two hosts) with other assemblies saw the
  first one's types. Now keyed by (type, exported only), a search with a predicate is not cached, `SetAssemblies`
  clears both caches, and a cached result is handed out as a copy (a caller that changed it changed every later
  caller's). `AssemblyManager.Assemblies` is empty, not null, before `SetAssemblies`.
- **Lists in settings (ZA-167, D49).** `ZauberSettingsBinding` reads the `Zauber` section for the bootstrap's copy
  and, as a `Configure` step right after `Bind`, for `IOptions<ZauberSettings>`: every list the configuration sets
  replaces the property's list. ImageResize gets `ContentRoots` once each (`img`, `images`, `media` were there twice
  with the shipped settings) and a site's own list (`["uploads"]`) alone.
- **DI leftovers (ZA-121, D50).** Callers grepped in Core, Components, Routing, ZauberCMS, Web, the template and the
  tests: nothing used them. Removed the scoped `HttpClient`, the `IUserEmailStore<User>` registration and the
  second `SignInManager<User>` registration (`AddSignInManager<ZauberSignInManager>()` registers it once and
  `ZauberSignInManager` as the same instance). `[Obsolete]`: `IdentityUserAccessor` (still registered),
  `UserEmailStore`, `ContentNavGroup.Actions`.
- Tests: `Bootstrap/StartupDiagnosticsTests` (16): ZA120 a mistyped storage and email provider (the options and
  `IStartupValidator` both fail, the message lists the real provider), a mistyped culture, the defaults, a site
  without a database and a blank provider pass, the three shipped `appsettings.json` files pass with no warning, the
  warnings, the runtime message, the bootstrap warnings collected before logging and logged after (a test-assembly
  start-up plugin without a parameterless constructor and an internal `ISeedData`), the interface list, the cache;
  ZA121 the registrations; ZA167 a configured list replaces the default in both options, the shipped list once, a
  guard over every list setting with a default. `FormProtectionTests` changed: a wrong CAPTCHA name now fails at
  start-up (and still throws from `ProviderService`). With the fixes reverted, the cache, `SignInManager` and three
  ZA167 tests failed. Full suite 1050 (all pass, none skipped) on SQLite, PostgreSQL, SQL Server LocalDB and Redis;
  Release build 0 warnings.
- Dev site (`ZauberCMS.Web`, Release, Production): with the shipped settings `/` 200, `/nope-page` 404,
  `/admin` 302 to the login page, `/Account/Login` 200, a `/media` image with `?width=40` resized (2694 of 8622
  bytes), nothing logged as a warning or error; with `Zauber__Plugins__StorageProvider` mistyped the process stops at
  start-up with the `OptionsValidationException` message; with `Zauber__SiteUrl=www.example.com` the warning is logged.
- **Not verified:** the warning for an assembly whose types cannot load (no such assembly in the tests; the code
  path is the one the bootstrap already took, now with a message); a bootstrap constructor that throws.
- **Release notes (D18):**
  - A `Zauber:Plugins:*` provider name that is not found now stops the site at start-up with a message that names
    the setting and lists the providers found (it failed when media or email was first used). An
    `AdminDefaultLanguage` that is not a culture fails with the setting's name. An empty `StorageProvider` or
    `EmailProvider` means none and passes start-up; media upload or email then still fails when used, as before
    (corrected by the Phase 11 audit; ZA-196).
  - New start-up warnings (category `ZauberCMS.Startup`): a non-public extension type, a start-up plugin or external
    login provider without a parameterless constructor, types that cannot be loaded, a `SiteUrl` that is not an
    http(s) address, a fallback view or account layout that is not found.
  - `Zauber:ImageResize:ContentRoots` in a site's settings now replaces the default roots instead of being added to
    them. A site that lists the three defaults (every shipped `appsettings.json`) is unchanged; one that listed
    others now resizes only those, as written. .NET still merges a list across configuration sources by index: a
    shorter list in `appsettings.{Environment}.json` or environment variables keeps the higher indexes of
    `appsettings.json`, so set the whole list in one place (Standards.md §6; added by the Phase 11 audit).
  - A bootstrap extension whose constructor throws fails the start with `InvalidOperationException` naming the type.
  - **Breaking:** `HttpClient` from DI is the framework's default client (no base address); it was ZauberCMS's own
    with the request's address as base. A site that injects `HttpClient` and uses relative URLs gives them a base
    itself, or registers a named client (`AddHttpClient("site", c => c.BaseAddress = …)`).
  - **Breaking:** `IUserEmailStore<User>` is no longer registered. Use `UserManager<User>` (`FindByEmailAsync`,
    `SetEmailAsync`) or cast `IUserStore<User>`, which the Entity Framework store implements.
  - Obsolete, to be removed in a later major: `IdentityUserAccessor` (use `ICurrentUserAccessor.GetUserAsync`),
    `UserEmailStore`, `ContentNavGroup.Actions`.

#### Phase 11e — The MVC path removed, UI contracts out of Core — DONE (2026-11-27)
ZA-090, ZA-091 (Medium) fixed. Decisions D51 (UI contracts in Components) and D52 (the MVC path removed), taken
Umbraco's way as delegated. The first part of the v5 breaking batch (D18).
- **The MVC path (ZA-090, D52).** Callers grepped in Core, Components, Routing, ZauberCMS, Web, the template, the
  tests and the docs: nothing live used `IContentFinder`, `ContentFinderPipeline`, `ZauberRouteValueTransformer`,
  `ZauberCMS.Core.Rendering`, `HtmlHelperExtensions`, `RenderExtensions` (only a commented-out call in
  `ContentTypeEditor`), Routing's views and view components, or `IContentBlockView.RenderMode`. `IContentFinder`
  was not in the discovery list (`ExtensionManager.DiscoveryInterfaces`), AGENTS.md's extension table or the docs,
  only in the "currently unwired" note. All removed, with the commented-out routes, their registrations and
  Routing's `AddRazorSupportForMvc`. To find what the path provided implicitly, the bootstrap's service collection
  was listed before and after: 53 registrations went, 51 of them MVC view, Razor view engine, tag helper and TempData
  services plus the two removed ones. Of what live code uses, `IMemoryCache` (ServerCache, the confirmation
  re-sends, the form tokens) and a memory `IDistributedCache` are now registered by `AddZauberCms` itself; the
  memory one does not replace Redis's (`AddStackExchangeRedisCache` registers first). One live user of the view
  services was found by a test: `AuthController`'s sign-out POST had `[ValidateAntiForgeryToken]`, whose filter
  is a view service; with `AddControllers` alone it answered 500. It now calls `IAntiforgery.IsRequestValidAsync`
  and answers 400 without a valid token, as the attribute did.
- **UI contracts out of Core (ZA-091, D51).** Every Radzen and Blazored use in Core was listed by grep and the
  build: `IContentProperty` and `ISectionNavGroupAction` (contracts), `DialogExtensions`,
  `NotificationServiceExtensions`, `TreeExtensions`, `PropertyExtensions.GetPropertySettings(this
  IContentProperty)`, `ValidateService<T>`, `MediaValidationService`, the vendored modal (`ZauberCMS.Core/Modal`),
  and in `ZauberSetup` `AddRadzenComponents`, `AddBlazoredModal` and the two services' registrations (other hits
  were comments). All moved to ZauberCMS.Components with their full names (`Core/` and `Modal/` folders);
  `GetPropertySettings(this IContentProperty)` is `ContentPropertyExtensions` (same namespace). The registrations
  are in `ZauberCMS.Components.Startup.AdminUiStartup` (internal `IStartupPlugin`). Radzen.Blazor moved from Core's
  package references to Components'. Core keeps Microsoft.AspNetCore.Components.Web (the installer's pages) and
  ZauberCMS.RTE (rich text rendering; it does not depend on Radzen). The modal's script is now
  `_content/ZauberCMS.Components/Modal/BlazoredModal.razor.js` and its scoped CSS is in the Components bundle;
  `App.razor` no longer links `ZauberCMS.Core.bundle.scp.css`, which Core no longer has.
- Tests: `Bootstrap/CoreSurfaceTests` (21): ZA090 no removed type, no class deriving from `RazorPage`,
  `ViewComponent` or `DynamicRouteValueTransformer` and no compiled MVC view in Core, Components or Routing, and
  `IContentBlockView` has no members of its own; the caches are registered, the Razor view engine is not, Redis's
  `IDistributedCache` stays; the sign-out POST over HTTP (Kestrel): 400 without the token, 302 with the token from
  the GET page (with `[ValidateAntiForgeryToken]` back it answered 500). ZA091 Core references neither Radzen.Blazor
  nor Components and has no `Blazored*` type; each moved type (16) is public in Components under its old full name
  and not in Core; the bootstrap registers Radzen's notification, dialog and context-menu services, the modal,
  `ValidateService<T>` and `MediaValidationService`, and discovery finds `TextProperty` (`IContentProperty`) and
  `CreateContentNavMenu` (`ISectionNavGroupAction`). `PersistedTypeNameTests` passes unchanged (no editor name
  changed). Full suite 1071 (all pass, none skipped) on SQLite, PostgreSQL, SQL Server LocalDB and Redis; Release
  build 0 warnings; the template smoke test passes.
- Dev site (`ZauberCMS.Web`, Release, Production, on a copy of its `app.db`): `/`, `/about` (its blocks render),
  `/contact-us`, `/blog` 200, `/nope-page` 404, `/Account/Login` 200, `/admin` 302 to the login page signed out, a
  `/media` image with `?width=40` resized (3527 of 132637 bytes), `/api/auth/logout` 200. Signed in (Playwright):
  the admin loads; editing a block on About opens the side panel, its script is served from
  `_content/ZauberCMS.Components/Modal/` and its scoped CSS applies; the Content group's "…" menu shows its actions
  and "Sort Content" shows a Radzen notification; opening `/api/auth/logout` signs out (then `/admin` goes to the
  login page). Nothing logged as an error; the browser console shows only a missing favicon.
- **Not verified:** a third-party plugin built against the 4.x packages (a binary break by design).
- **Release notes (D18):**
  - **Breaking:** the unwired MVC rendering path is removed (it never ran: its routes were not mapped):
    `ZauberCMS.Core.Content.Interfaces.IContentFinder`, `ZauberCMS.Core.Content.ContentFinders.ContentFinderPipeline`
    and `DefaultContentFinder`, `ZauberCMS.Core.Shared.ZauberRouteValueTransformer`, `ZauberCMS.Core.Rendering.*`
    (`ZauberViewPage<T>`, `IZauberViewPage`, `ZauberPageViewModel`), `ZauberCMS.Core.Extensions.HtmlHelperExtensions`
    (`GenerateMetaTags`) and `RenderExtensions` (`GetAllowedViews`, `GetViewIdentifier`, `GetViewDetails`), and the
    ZauberCMS.Routing views (`Views/ZauberRender/*`, `_ZauberLayout`, the `RenderBlocks` and `BootstrapPager` view
    components with `RenderBlocksModel`). A class that implemented `IContentFinder` no longer compiles; it was never
    called.
  - **Breaking:** `IContentBlockView.RenderMode` is removed (nothing read it). A block's own `RenderMode` property
    still compiles; one that implements it explicitly (`IContentBlockView.RenderMode`) drops that.
  - **Breaking:** ZauberCMS registers MVC controllers and MVC's view features (`AddMvcCore().AddViews()`: the
    antiforgery filters, TempData, view components, HTML helpers), but no Razor view engine. A site with its own
    Razor views (`.cshtml`), Razor Pages or tag helpers calls `builder.Services.AddControllersWithViews()`.
    `IMemoryCache` and `IDistributedCache` (memory, unless Redis is configured) stay registered. Controllers with
    `[ValidateAntiForgeryToken]`, `[AutoValidateAntiforgeryToken]` or `[IgnoreAntiforgeryToken]` work as in 4.x (the
    view features were dropped in 11e and registered again by the Phase 11 audit follow-ups, ZA-185, D60).
  - **Breaking (binary):** these types moved from the ZauberCMS.Core assembly to ZauberCMS.Components, with the same
    namespaces and names: `ZauberCMS.Core.Content.Interfaces.IContentProperty`,
    `ZauberCMS.Core.Sections.Interfaces.ISectionNavGroupAction`, `ZauberCMS.Core.Extensions.DialogExtensions`,
    `NotificationServiceExtensions`, `TreeExtensions`, `ZauberCMS.Core.Media.Services.MediaValidationService`,
    `ZauberCMS.Core.Shared.Services.ValidateService<T>`, and the whole vendored modal: `Blazored.Modal`
    (`BlazoredModal`, `BlazoredModalInstance`, `CascadingBlazoredModal`, `FocusTrap`, `IModalReference`,
    `ModalReference`, `ModalOptions`, `ModalParameters`, `ModalPosition`, `ModalSize`, `ModalAnimationType`,
    `ServiceCollectionExtensions.AddBlazoredModal`) and `Blazored.Modal.Services` (`IModalService`, `ModalService`,
    `ModalResult`). Source that uses them compiles unchanged when the project references ZauberCMS.Components or the
    `ZauberCMS` package; a library that referenced only ZauberCMS.Core adds that reference, and a plugin built
    against 4.x is rebuilt.
  - **Breaking:** `PropertyExtensions.GetPropertySettings<T>(this IContentProperty)` is now
    `ContentPropertyExtensions.GetPropertySettings<T>` in ZauberCMS.Components (same namespace,
    `ZauberCMS.Core.Extensions`); `cp.GetPropertySettings<T>()` compiles unchanged, a static call by class name
    changes the class name. The `IContentPropertySettings<T>` overloads stay in Core.
  - ZauberCMS.Core no longer depends on Radzen.Blazor (ZauberCMS.Components does) and has no scoped CSS bundle:
    the modal's script is at `_content/ZauberCMS.Components/Modal/BlazoredModal.razor.js` and its CSS is in
    `ZauberCMS.Components.bundle.scp.css`. A site's own layout that linked
    `_content/ZauberCMS.Core/ZauberCMS.Core.bundle.scp.css` removes that link.
  - The sign-out POST (`/api/auth/logout`) still answers 400 without a valid antiforgery token; it checks the token
    itself now.

#### Phase 11f — Public surface and API conventions — DONE (2026-11-27)
ZA-092 (Medium) and ZA-124 (Low) fixed. Decisions D53 (what is public) and D54 (API conventions), taken Umbraco's
way as delegated. The second part of the v5 breaking batch (D18).
- **What is public (ZA-092, D53).** The public types of the four packages were listed from their metadata before
  and after: **ZauberCMS.Core 429 → 375**, **ZauberCMS.Components 278 → 274**, ZauberCMS.Routing 2 → 2, ZauberCMS
  4 → 4 (the last two hold only Razor components and `_Imports`). The rule (Standards.md §1, "What is public") keeps
  public what a site builds on, as Umbraco does with its service implementations; what is left in Core is mostly
  parameters, models, interfaces, services, extension methods and the built-in extension types, which discovery can
  only see when they are public. Each candidate was grepped in every project, the template, the tests and the docs;
  a type another package uses stays public instead of getting `InternalsVisibleTo` (the packages use each other
  through public API only), so `CultureMiddleware` (EntryPage calls `GetEntryModel`), `AdminAccess` (App and Routes),
  `ServerCache` (in `DefaultCacheService`'s constructor), `InstallState`, `CultureLookup`, `AdminCulture`,
  `RedirectRules`, `SeoHttp` and the `MapTo` copiers (the admin's `ContentEditor` uses one) stay public. Made
  internal (54 in Core, 2 in Components, and two nested classes private): the EF entity mappings, the migrations,
  the design-time factories, six middleware classes and `SitePaths`, `DailyJob`, `AdminCultureCircuitHandler`, the
  endpoint mapping of the account pages, `AssemblyManager` (its unused public mutable `Types`/`TypesByName` removed),
  and in Components the sitemap start-up plugin and its hosted service. Three unused public types are `[Obsolete]`
  (D50): `ZauberCMS.Core.Shared.Dictionary<TKey1,TKey2,TValue>`, `IMsSqlMigration`, `ISqLiteMigration`.
- **Migrations.** EF generates a migration `public`; `migrations.ps1` now rewrites a new migration's class to
  `internal` after `dotnet ef migrations add`. Checked by generating an empty migration on all three providers with
  the script (each came out `internal`, Up/Down empty, snapshots unchanged; removed afterwards) and by
  `dotnet ef migrations list`, which lists the internal ones. The design-time factories are internal and
  `dotnet ef` still finds them (the script ran through them). Docs/Data.md says so.
- **API conventions (ZA-124, D54).** `QueryContentParameters` has `IncludeDeleted` and `OnlyDeleted` like the other
  parameter classes; `IsDeleted` is an `[Obsolete]` alias (`false` = neither, `true` = `OnlyDeleted`, `null` =
  `IncludeDeleted`), and the default still returns only live items. Callers grepped: only tests used `IsDeleted`
  (moved to the new names); the admin's recycle-bin paths use `GetContentParameters.IncludeDeleted`, unchanged.
  `Cached` defaults unchanged, with the rule written down and each default pinned. `AuditExtensions.AddAudit` takes
  `CancellationToken cancellationToken = default` instead of `CancellationToken?`; `ExportContentTypeAsync` and
  `ImportContentTypeAsync` take a token and pass it to their queries and the type save; the import's content save after
  the type is saved ignores it, so a caller that has gone does not stop the content once the type is saved (the
  known deviation in Standards.md is gone; the two are still separate saves, so a failing content save leaves the type
  without its content, ZA-184); `SaveChangesAndLog` (both) and `IQueryModel.ExecuteQuery` give theirs a default. Discovery
  interfaces are not moved; the convention for new ones is written down (Standards.md §11).
- Tests: `Bootstrap/PublicApiTests` (9): the public types of Core, Components and Routing equal
  `Bootstrap/Snapshots/PublicTypes.txt` (651 types; a new public type has to be added on purpose, a removed one is
  named as a break); no public EF mapping, migration, model snapshot, design-time factory, hosted service, circuit
  handler or middleware (but `CultureMiddleware`); every built-in class implementing a discovery interface is public;
  on SQL Server, SQLite and PostgreSQL EF lists exactly the internal migrations of that context and applies every
  internal mapping (each entity in its `Zauber*` table). `Bootstrap/ApiConventionTests` (17): no parameter class
  returns recycled items by default; the recycle-bin flags are only `IncludeDeleted`/`OnlyDeleted` (an obsolete
  alias aside); each `Cached` default pinned and every parameter class with `Cached` in the list; every public
  method's token is last, optional and not nullable (with the written exceptions); every async method of a service
  interface takes a token (`ICacheService` aside). `ContentSoftDeleteTests`: `IncludeDeleted` returns both,
  `OnlyDeleted` only recycled, the obsolete `IsDeleted` filters as before for `false`, `true` and `null`.
  Full suite 1109 (all pass, none skipped) on SQLite, PostgreSQL, SQL Server LocalDB and Redis; Release build 0
  warnings; the template smoke test passes.
- Dev site (`ZauberCMS.Web`, Release, Production, on a copy of its `app.db`): `/`, `/about`, `/contact-us`, `/blog`
  200, `/nope-page` 404, `/Account/Login` 200, `/admin` 302 to the login page signed out, a `/media` image 200 with
  `X-Content-Type-Options` and resized with `?width=40` (1878 of 610998 bytes), `/api/auth/logout` 200. Signed in
  (Playwright; an account registered on the copy and promoted with `RecoverAdminUser`): the admin loads, the content
  tree and the About editor with its blocks, Settings, SEO Redirects and its "Create Redirect" dialog with the
  domain list ("Any"). Nothing logged as an error; the browser console shows only the missing favicon and the 404
  of the access-denied page before the promoted account signed in again.
- **Not verified:** a third-party plugin built against the 4.x packages (a binary break by design); the media
  picker's settings dialog (its nested `EnumObject` is private now) was not opened in the browser, only built.
- **Release notes (D18):**
  - **Breaking:** these types are internal now (a site never had a reason to use them; ZauberCMS wires them itself):
    - EF entity mappings: `ZauberCMS.Core.Audit.Mapping.AuditDbMapper`; `ZauberCMS.Core.Content.Mapping.`
      `ContentDbMapping`, `ContentPropertyValueDbMapping`, `ContentTypeDbMapping`, `ContentVersionDbMapping`,
      `DomainDbMapping`, `UnpublishedContentDbMapping`; `ZauberCMS.Core.Data.Mapping.GlobalDataDbMapping`;
      `ZauberCMS.Core.Languages.Mapping.LanguageDbMapping`, `LanguageDictionaryDbMapping`, `LanguageTextDbMapping`;
      `ZauberCMS.Core.Media.Mapping.MediaDbMapping`; `ZauberCMS.Core.Membership.Mapping.ContentRoleDbMapping`,
      `MediaRoleDbMapping`, `RoleClaimDbMapping`, `RoleDbMapping`, `UserClaimDbMapping`, `UserDbMapping`,
      `UserLoginDbMapping`, `UserPropertyValueDbMapping`, `UserRoleDbMapping`, `UserTokenDbMapping`;
      `ZauberCMS.Core.Seo.Mapping.SeoRedirectDbMapping`; `ZauberCMS.Core.Tags.Mapping.TagDbMapping`,
      `TagItemDbMapping`. The `*MappingExtensions` (`MapTo`) stay public.
    - EF migrations: every class in `ZauberCMS.Core.Data.Migrations.SqlServer`, `.SqLite` and `.PostgreSql`
      (`Initial`, `AddDateUpdatedConcurrencyToken`, `AddUserDeletedFlag`, `ContentVersionIndexes`,
      `RedirectIsRegex`), and the design-time factories `ZauberCMS.Core.Data.ZauberDesignTimeDbContextFactory`,
      `ZauberSqliteDesignTimeDbContextFactory`, `ZauberPostgreSqlDesignTimeDbContextFactory`. The DbContexts stay
      public.
    - Middleware and request plumbing: `ZauberCMS.Core.Installer.Middleware.InstallerMiddleware`,
      `ZauberCMS.Core.Media.Middleware.MediaSecurityHeadersMiddleware`, `RestrictedMediaMiddleware`,
      `ZauberCMS.Core.Membership.Middleware.AdminAccessMiddleware`, `ZauberCMS.Core.Middleware.ErrorPageMiddleware`,
      `RedirectMiddleware`, `SitePaths`, and `ZauberCMS.Core.Membership.IdentityComponentsEndpointRouteBuilderExtensions`
      (`MapAdditionalIdentityEndpoints`, which `AddZauberCms` calls). `CultureMiddleware` and `AdminAccess` stay
      public.
    - Background and circuit plumbing: `ZauberCMS.Core.Jobs.DailyJob`,
      `ZauberCMS.Core.Languages.AdminCultureCircuitHandler`, `ZauberCMS.Components.Seo.Startup.SeoSitemapStartUp`,
      `ZauberCMS.Components.Seo.Startup.SitemapGeneratorService`.
    - `ZauberCMS.Core.Plugins.AssemblyManager`, with its unused `Types` and `TypesByName` removed. A site adds
      assemblies with `AddZauberCms(params Assembly[])`, and reads the scanned ones with
      `ExtensionManager.GetAssemblies(null)` (what `AssemblyManager.Assemblies` gave). Helpers that went internal with
      their middleware (`SitePaths.IsSystemPath` among them) have no public replacement: a site that used one keeps a
      copy (added by the Phase 11 audit).
    - The nested `MediaPickerPropertySettings.EnumObject` and `AddEditRedirect.DomainChoice` are private.
  - **Breaking:** `IContentService.ExportContentTypeAsync` and `ImportContentTypeAsync` take a
    `CancellationToken cancellationToken = default` (calls compile unchanged; a class that implements
    `IContentService` adds the parameter). `AuditExtensions.AddAudit` takes `CancellationToken cancellationToken =
    default` instead of `CancellationToken?` (a call that passed `null` passes nothing).
  - Obsolete: `QueryContentParameters.IsDeleted` → `IncludeDeleted` (also recycled) or `OnlyDeleted` (only
    recycled); it still works. `ZauberCMS.Core.Shared.Dictionary<TKey1,TKey2,TValue>`, `IMsSqlMigration` and
    `ISqLiteMigration` are unused and obsolete.
  - `SaveChangesAndLog` and `IQueryModel.ExecuteQuery` give their token a default (compiles unchanged).
  - No behaviour change: what every query returns by default, and every `Cached` default, is as in 4.x.

#### Phase 11g — Content finders, the service split, custom components, the DbContext pattern — DONE (2026-11-27)
ZA-125 and ZA-126 (Low) fixed, the owner's request for content finders built (D55), the `IDbContextFactory`
question decided (D59). Decisions D55 (owner, design delegated) and D56–D59 (delegated), Umbraco's way. Two
commits: content finders (6166a62), then the rest. Phase 11 is done with this part.
- **Content finders (owner, 2026-11-27, D55).** `IContentFinder` (`ZauberCMS.Core.Content.Interfaces`, discovered,
  constructor DI, `SortOrder` then type name) with `ContentFinderContext` (`Url`, `Slug`, `Path`, `Segments`,
  `Domain`, `IsRootContent`) and `ContentFinderResult` (page id, `LanguageIsoCode`, `RouteValues`). They run in
  `IContentService.GetContentFromRequestAsync` (`ContentService.Routing.cs`) after the URL lookup finds no live
  page, before the not-found page; the first result wins. The page is loaded again under the live rule with the
  usual includes (shared with the URL lookup, `LoadEntryAsync`), cached under the Content prefix; a finder that
  names a page that is not live, throws, or cannot be built is logged and passed over. `EntryModel` has
  `ContentFinder` and `RouteValues`; `EntryPage` cascades the `EntryModel`. `ExtensionManager.CreateInstance`
  (internal) builds one extension, so one constructor that throws does not stop the others. AGENTS.md lists the
  extension point; Docs/FrontEnd.md has the request-flow step and a worked `/products/{sku}` example.
- **The split (ZA-125, D56).** `ContentService` 2877 lines in one file → eleven partial files, the largest 760
  (`.Save`); `MembershipService` 1248 → three (552, 224, 537). Moved by a script that cuts whole members, checked
  line by line (every line of the old file is in exactly one new file); usings the compiler reported unused in the
  moved files were removed. Nothing else changed in them.
- **`Content.Url` (ZA-125, D57).** No longer `[Obsolete]`; `ContentExtensions.Url()` is, with the exit in its
  message. Every caller moved to the property (Core, Components, the sample site, the tests) and the pragma
  suppressions that were only for it are gone (10 remain, for other obsolete members). No migration.
- **Custom components (ZA-126, D58).** `ICustomContentComponent.Content` → `Guid ContentId`; `RenderCustomContent`
  passes only the id; the sample `ContactForm` takes it. Docs/FrontEnd.md "Interactivity" describes custom
  components and how to load the page; AGENTS.md's row said "custom content tabs", which they are not.
- **DbContext pattern (D59).** Kept; Standards.md §3 states it as the pattern and its "Known deviations" row is
  gone; Services.md gives the reason.
- Tests: `Content/ContentFinderTests` (9): a hit with route values, the context (`Slug`, `Path`, `Url` with its
  query string), a miss, not asked when a page has the URL, order and the first winner, a throwing finder and a
  constructor that throws, unpublished / recycled / unknown pages passed over, a page recycled after it was served
  through a finder not served again (cache cleared), the finder's language, the home page.
  `Content/CustomContentComponentTests` (2): the contract carries no `Content`; `RenderCustomContent`, rendered with
  `HtmlRenderer` on a real site, gives a component that declares only `ContentId` the page's id.
  `Bootstrap/CoreSurfaceTests`: `Content.Url` is not obsolete and `Url()` is; the split services are public, not
  sealed, with one constructor and every interface method; the D52 check now allows the new `IContentFinder`
  (without MVC route values). `PublicApiTests` snapshot: three types added (`IContentFinder`,
  `ContentFinderContext`, `ContentFinderResult`). Full suite 1122 (all pass, none skipped) on SQLite, PostgreSQL,
  SQL Server LocalDB and Redis; Release build 0 warnings; the template smoke test passes.
- Dev site (`ZauberCMS.Web`, Release, Production, on a copy of its `app.db`): with a scratch finder (removed
  afterwards) `/finder-test/ABC-123` and `/finder-test/xyz?x=1` showed the About page with status 200 and the
  finder's name and SKU read in the view from the cascaded `EntryModel`; a finder that threw was logged as an error
  and the address answered 404 with the not-found page; `/finder-test` and `/nope-page` 404. After the rest: `/`,
  `/about`, `/contact-us`, `/blog`, `/Account/Login` 200, `/nope-page` 404, `/admin` 302 signed out, the navigation
  links (`Content.Url`) as before; the contact form (an interactive custom component) filled in and sent in a
  browser (Playwright), no console errors; its prerender descriptor went from 7046 to 777 characters and the page
  from 39953 to 33684 bytes. Nothing logged as an error.
- **Not verified:** the admin was not opened in a browser for this part (its changes are a comment in
  `ContentEditor` and `.Url()` → `.Url` in editors, covered by the build); a site's custom component built for 4.x
  (a compile break by design).
- **Release notes (D18):**
  - New: content finders. Implement `IContentFinder` to decide which page an address shows when no page has its
    URL (Docs/FrontEnd.md "Content finders"). `EntryPage` cascades the `EntryModel` (now with `ContentFinder` and
    `RouteValues`) to views and layouts.
  - **Breaking:** `ICustomContentComponent.Content` is replaced by `Guid ContentId`. A custom component declares
    `[Parameter] public Guid ContentId { get; set; }` instead of `Content` and loads the page when it needs it with
    `IContentService.GetContentAsync(new GetContentParameters { Id = ContentId, Cached = true })`.
  - **Breaking:** a class that implemented the 4.x `IContentFinder` (`TryFindContent(HttpContext)`, which never
    ran, D52) does not compile against the new interface of the same name.
  - Obsolete: `ContentExtensions.Url(this Content)` → read `Content.Url` (the stored form, `blog`) or
    `ContentUrl.SiteRelative(content)` for the link (`/blog`). `Content.Url` is no longer obsolete or hidden from
    IntelliSense; code that suppressed CS0618 for it can drop the pragma.
  - `ContentService` and `MembershipService` are partial classes in several files; their constructors and members
    are unchanged (a subclass or decorator compiles as before).
  - No schema change.

#### Phase 11 audit — DONE (2026-11-27)
`/audit changed` over the whole of Phase 11 (2f4dc41..773505c, 256 files): deterministic checks, three unit reviewers
(front-end path, bootstrap and start-up, public surface), two independent diff reviewers given only the code
(11a–11d, which also covered CI, release and packaging, and 11e–11g), and two verifiers that tried to disprove every
Medium and every finding to be fixed (eight reproduced with throwaway tests). Nothing Critical or High from Phase 11;
the one High (ZA-187) is older and was downgraded to Medium on verification. Every type Phase 11 made internal,
moved or removed was already in its release notes.
- **Fixed (Medium):** ZA-169 a request under nested domains (`example.com`, `example.com/fr`) was on both for
  redirects, so the shorter domain's redirect could win and loops across the two were saved; now it is on the longest
  one only, as for content (D42), and `RedirectRules.FindLoop` (new overload with the site's domains, used by
  `SaveRedirectAsync`) follows the chain per host. ZA-170 a domain entered with a scheme, a port, a trailing dot or
  slash matched nothing (the domain dialog offers `example.com:8080`), and since 11a its redirects never fired; one
  internal normaliser at match time (stored rows unchanged), a domain with a port matches only that port. ZA-171 a
  page served through a content finder declared its own stored URL as canonical and `og:url`; now the address asked
  for, without its query string. ZA-176 a failing setting at start-up lost the collected warnings and reached only the
  console; and a plugin built against 4.x whose public type implements a moved contract made discovery and Blazor's
  router throw `TypeLoadException` naming neither: the warnings are written first, a failing setting is logged as
  critical, and such an assembly stops the start naming it and the type (one whose unloadable types are all
  non-public still only warns). ZA-177 `release.ps1` had a literal TAB in the template site's path and stopped half
  stamped. ZA-178 a rerun of an older CI run after a newer release would publish older code under a newer version;
  the publish job now requires the newest version tag in HEAD's history (a rerun of the tagged commit is unchanged;
  checked in a scratch repository with a bare origin, 9 cases). ZA-185 the antiforgery attributes answer 500 without
  view services (11e): documented by the audit, then fixed in "Phase 11 audit follow-ups" (D60).
- **Fixed (Low):** ZA-172 content finders that implement `IDisposable`/`IAsyncDisposable` are disposed after the
  lookup; ZA-173 a lookup made from inside a finder does not start the finders again (it recursed without end), and
  `EntryPage` passes the request's token; ZA-174 a finder language that is not a culture is ignored with one warning
  (it logged an error per request), and the docs say the finder's language wins; ZA-175 the cached domain list (now
  read per request by redirects and per miss by finders) uses one key, so a hit builds no DbContext; ZA-179 the
  `AdminDefaultLanguage` error gives the runtime's reason and names invariant-globalization mode; ZA-180 NU1900 (the
  vulnerability data unreadable, offline) is not a build error, the CI scan still fails; ZA-181 the template smoke
  test prints the site's stderr and log on a failure; ZA-182 FluentValidation's `IValidator<T>` is in
  `ExtensionManager.DiscoveryInterfaces`, so a non-public validator is a start-up warning; ZA-183
  `NoCacheInvalidationBus` and `RedisCacheInvalidationBus` are public (D53: defaults of public service interfaces);
  ZA-184 the comment on the content-type import said it could not be left half done (two saves); ZA-186 docs:
  AGENTS.md said there is no content-finder pipeline, the audit runbook pointed at `Core/Modal`, and the 11d/11e/11f
  release notes missed the list layering, the blank provider, the antiforgery attributes and the replacement for
  `AssemblyManager.Assemblies` (corrected in place above).
- **Recorded, older than Phase 11:** ZA-187, ZA-189, ZA-190, ZA-193 (10f); ZA-188 (10g); ZA-194, ZA-197 (10i);
  ZA-191, ZA-192, ZA-195, ZA-196, ZA-198 (12). Owner questions: ZA-185, ZA-198, answered and built in "Phase 11
  audit follow-ups" (D60, D61).
- Tests (43 new cases): `Seo/RedirectDomainTests` (ZA169, ZA170), `Seo/SeoTagsTests` (ZA171: `RenderSeoTags`
  rendered with a finder's `EntryModel` and without), `Content/ContentFinderTests` (ZA172–ZA175),
  `Bootstrap/StartupDiagnosticsTests` (ZA176 with a plugin assembly built at run time against a missing contract,
  ZA179, ZA182), `Packaging/BuildBaselineTests` (ZA177, ZA178, ZA180), the public types snapshot (ZA183). Each new
  test was seen failing with its fix reverted, except the controls (a non-public unloadable type still starts).
  Full suite 1165 (all pass, none skipped) on SQLite, PostgreSQL, SQL Server LocalDB and Redis; Release build 0
  warnings; the template smoke test passes (Windows PowerShell 5.1).
- **Not verified:** a real 4.x plugin package on v5 (the mechanism is reproduced with a run-time-built assembly);
  `DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1` on a real site; the smoke test under PowerShell 7 locally (CI runs it);
  the canonical tag and the domain dialog in a browser.
- **Release notes (D18):**
  - Nested domains (`example.com` and `example.com/fr`): a request is on the longest matching domain only, as for
    content, so a redirect for `example.com` no longer applies under `example.com/fr`. The loop check follows each
    host as requests do (a pair of redirects it refused before may now save, and a real loop across nested domains
    is refused).
  - Culture domains entered with `https://`, a trailing dot or slash, or a port now match. A domain with a port
    matches only that port; one without matches any. Before, such a domain matched nothing.
  - `RenderSeoTags`: a page served through a content finder declares the address asked for (no query string) as its
    canonical URL and `og:url`.
  - Content finders that implement `IDisposable`/`IAsyncDisposable` are disposed after each lookup; a lookup from
    inside a finder finds pages by URL only (no finders); a finder language that is not a culture is ignored with
    one warning.
  - A failing start-up setting is logged (critical, `ZauberCMS.Startup`) after the bootstrap's warnings, not only
    written to the console. A site or plugin assembly whose public types cannot load (a plugin built against 4.x
    that implements `IContentProperty` or `ISectionNavGroupAction`) stops the start with a message naming it and the
    type; rebuild it against v5.
  - The `AdminDefaultLanguage` start-up error includes the runtime's reason and says when the site runs in
    globalization-invariant mode.
  - A FluentValidation validator in a site or plugin that is not public (so it never runs) is a start-up warning.
  - `NoCacheInvalidationBus` and `RedisCacheInvalidationBus` are public (sealed), so a site can wrap the default.
  - Breaking: none.

#### Phase 11 audit follow-ups — DONE (2026-11-27)
The owner answered the audit's two questions (2026-11-27): ZA-185 "Register them", ZA-198 "Zauber:Jobs setting".
- **Antiforgery attributes on site controllers (ZA-185, D60).** `AddZauberCms` calls `AddMvcCore().AddViews()` after
  `AddControllers()`: registrations only (the antiforgery filters, TempData, view components, HTML helpers); no Razor
  view engine, and nothing of the MVC rendering path (D52) comes back. `AuthController` keeps its own `IAntiforgery`
  check (its comment no longer says the attribute cannot work). The "documented only" wording the audit wrote (11e
  release notes, FrontEnd.md, AGENTS.md) is replaced by what is registered now.
- **`Zauber:Jobs` (ZA-198, D61).** `ZauberSettings.Jobs` (`JobsSettings`): `DailyCleanup` and `SitemapGenerator`,
  both `true` by default, in the three shipped appsettings files. Checked for other hosted work: the only other
  `IHostedService` is the Redis cache-clear listener (`CacheInvalidationStartup`, needed on every server), and
  `AdminCultureCircuitHandler` is a circuit handler, so neither has a switch. `DailyJob` and
  `SitemapGeneratorService` read the switch from `IOptions<ZauberSettings>` when they start and, when off, log one
  line and return. Documented in [Services.md](Services.md) "Background jobs", AGENTS.md "Configuration",
  Installer.md.
- Tests (10 new cases): `Bootstrap/SiteControllerAntiforgeryTests` (ZA185 ×2, over HTTP on Kestrel with a test
  controller as a site writes one: `[ValidateAntiForgeryToken]` 400 without a token and 200 with one from
  `IAntiforgery`; `[AutoValidateAntiforgeryToken]` 400/200 on a POST, a GET unchecked, `[IgnoreAntiforgeryToken]`
  200 without a token); `Bootstrap/BackgroundJobsTests` (ZA198 ×8: defaults on; the hosted services ZauberCMS
  registers are exactly the two jobs; each job off finishes at once on start; each job on by default or `true`
  keeps running until stopped). Each was seen failing with its fix reverted (500 for the antiforgery cases; the
  daily job kept running with the switch off). The key-parity test passes with the new keys.
  `JobsSettings` is added to the public types snapshot. Full suite 1175 (all pass, none skipped) on SQLite,
  PostgreSQL, SQL Server LocalDB and Redis; Release build 0 warnings. Dev site (`ZauberCMS.Web`): with both
  switches off it logged the two "off on this server" lines and did not start the sitemap generator, by default the
  generator started; a POST to `/api/auth/logout` without a token answered 400 and the home page 200.
- **Not verified:** a real web farm (two servers on one database); the template smoke test locally (CI runs it).
- **Release notes (D18):**
  - Controllers with `[ValidateAntiForgeryToken]`, `[AutoValidateAntiforgeryToken]` or `[IgnoreAntiforgeryToken]`
    work again (since 11e they answered 500); ZauberCMS registers MVC's view features (TempData, view components,
    HTML helpers), not the Razor view engine.
  - New settings `Zauber:Jobs:DailyCleanup` and `Zauber:Jobs:SitemapGenerator` (default `true`, as before): set one
    to `false` on a server that should not run that job, for example every server of a web farm but one for the
    daily clean-up.
  - Breaking: none.

#### Phase 11h — Phase 11 audit leftovers — DONE (2026-11-28)
The four Low findings the Phase 11 audit assigned to Phase 12, decided Umbraco's way (D80–D83) and done before it.
- **`IgnoreInternalRedirect` honoured (ZA-191, D80).** `LoadEntryAsync` follows a page's `InternalRedirectId` only
  when the lookup does not set it, for the URL lookup and for a page a content finder names; the finder's page cache
  key now carries the flag, as the URL lookup's already did. History: the flag was read until the lookup moved into
  the middleware (2024); its one caller, a layout loading the root with its children, went with that refactor.
- **Settings set in code reach the bootstrap's options (ZA-192, D81).** `Settings/OptionsFromZauberSettings.cs`
  (internal): `IConfigureOptions` for ImageResize, Identity (password rules, confirmed-account sign-in), the rate
  limiter's `login`/`register` policies and the Redis cache's address, and `IPostConfigureOptions` for Blazor's
  detailed errors, all over `IOptions<ZauberSettings>`; `AddZauberCms(builder)` registers them instead of lambdas
  over its own copy. The copy is kept as `ComposedZauberSettings` (internal) for what decides registrations: Redis
  on or off. `ZauberSettingsValidator.FindChangesThatDoNotApply` (warnings, no values written: the database
  settings against the configuration as it is at `AddZauberCms(app)`, Redis against the copy) and
  `ChangeThatCannotWork` (Redis emptied after registration: the start stops) run in `AddZauberCms(app)`. ImageResize
  validates its options at start too: when the Zauber settings fail their own check, its options are not a second
  copy of that error. `AddDatabaseDeveloperPageExceptionFilter` is registered in Development, where the developer
  exception page that uses it is shown (it was: with `ShowDetailedErrors` outside Production).
- **CI's commit-back made safe (ZA-195, D82).** `.github/workflows/ci.yml`, the publish job's last step: fetch, keep
  a higher version, keep (and warn about) a person's later change to the three stamped files, else `rebase -X
  theirs` over the job's own earlier bumps and push, five attempts. Checked with `actionlint` 1.7.12 and `shellcheck`
  0.11.0 (clean), and by running the stamp and commit-back steps as written against a scratch repository with a bare
  origin in the .NET SDK container (Debian: bash 5.2, mawk): 35 checks over 9 cases (two pushes in flight, a single
  push, a person's later version, a person's later edit of the props, a rerun of an older release, a push that loses
  a race, a rerun of the newest release, a prerelease and its release, a rollback of `main-static` past the commit);
  the old step conflicted in the first case. The audit's diff reviewer ran it again on Ubuntu 24.04 (git 2.43, mawk).
- **Blank providers name the setting (ZA-196, D83).** `ProviderService.GetRequiredStorageProvider()` /
  `GetRequiredEmailProvider()` and `NoStorageProviderMessage` / `NoEmailProviderMessage` (public, new);
  `MediaService.SaveMediaAsync` and the permanent delete refuse with the message, the upload dialog shows it, the six
  email sends and `FileExtensions`' commented-out helper use the required getters; `FindWarnings` warns about a blank
  storage provider.
- **ZA-230 (Low, found while building) — fixed.** `Zauber:ShowDetailedErrors` never reached static rendering:
  ASP.NET's post-configure of `RazorComponentsServiceOptions` sets `DetailedErrors` from its own `DetailedErrors`
  key alone, which undid `AddRazorComponents(c => c.DetailedErrors = true)`. The Zauber setting is now a post-configure
  step (only ever turning it on, never in Production).
- **`/audit changed` over the phase** (a diff reviewer given the code and a unit reviewer for bootstrap and settings,
  both reproducing with throwaway tests in worktrees of their own): nothing Critical, High or Medium. Fixed (Low):
  ZA-231 a configuration source added after `builder.AddZauberCms()` (Key Vault, another JSON file) was reported as
  "changed in code", and for the connection string, which the DbContexts read live, the warning was wrong: the
  database settings are now compared with the configuration as it is at `AddZauberCms(app)`, Redis says which of
  code or a later source changed it; ZA-232 the comment that a site's own `Configure<T>` always wins, untrue for the
  rate-limit policies and detailed errors; ZA-233 the commit-back would put back commits that a rollback of
  `main-static` removed (it now stops with a warning when `main-static` no longer holds the commit built); ZA-234 the
  commit-back said "Committed" for a push with nothing in it and "moved" for any refused push. Recorded: ZA-235 (Low,
  older, Phase 12) an out-of-range `Zauber:ImageResize` value stops the start with ImageResize's own message, after
  the migrations, not naming the Zauber setting. Two proposals, numbered at the merge: ZP-002 run the commit-back
  step in a test against a local origin instead of pinning its text; ZP-003 let a site replace the `login`/`register`
  rate-limit policies (both owner decision, [report.md](../.audit/report.md)).
- Tests (34 new cases): `Content/ContentIntegrityTests` ZA191 ×3 (×3 providers: the page itself and the redirect
  target cached apart, the root with its children, still only a live page), `Content/ContentFinderTests` ZA191 (a
  finder's page), `Bootstrap/SettingsInCodeTests` ZA192 ×13 (ImageResize, Identity and a site's own
  `Configure<IdentityOptions>` winning, the login limit over HTTP on Kestrel, the Redis address, detailed errors in
  three environments and by default, the warnings with no values, the Redis failure) and ZA231 ×3 (a later
  configuration source: its connection string used with no warning, Redis set or emptied by it named as
  configuration), `Bootstrap/BlankProviderTests` ZA196 ×7 (upload and permanent delete refused, sends fail naming
  the setting, the getters, the warning, a source scan for `StorageProvider!`/`EmailProvider!`),
  `Packaging/BuildBaselineTests` ZA195. Seen failing with the fix reverted: ZA191 (3), ZA192 (9 of 13, the old
  bootstrap), ZA195, ZA196 (upload, source scan), ZA231 (3); ZA-230's cases fail on the old bootstrap too. Full suite
  1400 (all pass, none skipped) on SQLite, PostgreSQL, SQL Server LocalDB and Redis; Release build 0 warnings;
  vulnerable packages 0; the template smoke test passes (Windows PowerShell 5.1).
- **Not verified:** CI itself (it runs only on GitHub, and nothing was pushed to `main-static`; the first release
  push after this is the first real run of the new step); a real Redis server with its address set in code (the
  options are checked, the Redis tests use the configured address); the upload dialog's message in a browser.
- **Release notes (D18):**
  - `GetContentFromRequestParameters.IgnoreInternalRedirect` works: true returns the page at the address itself
    (also for a page a content finder names); page requests still follow internal redirects.
  - Settings changed in code (`Configure<ZauberSettings>`, `PostConfigure`) now reach ImageResize, Identity's
    password rules and `SignInRequireConfirmedAccount`, the login and registration rate limits, the Redis address and
    the detailed errors; before, only configuration did. `DatabaseProvider`, `ConnectionString` and whether
    `RedisConnectionString` is set are still read from configuration: a change to them in code is a new start-up
    warning, and Redis emptied in code while configuration sets it stops the start with a message. Redis on or off
    is decided while `builder.AddZauberCms()` runs, so a configuration source that sets it must be added before that
    line (one added after is now a warning); the template's `Program.cs` says so.
  - A blank `Zauber:Plugins:StorageProvider` is a start-up warning; an upload or a permanent delete of a file is
    refused with a message that names the setting. A blank `EmailProvider` sends no email: a send throws
    `InvalidOperationException` naming the setting (was `NullReferenceException`). New:
    `ProviderService.GetRequiredStorageProvider()`, `GetRequiredEmailProvider()` and the two message constants.
  - `Zauber:ShowDetailedErrors` (outside Production) now also turns on static rendering's detailed errors; the
    database error page filter is registered in Development whatever the setting.
  - CI: a release pushed while the previous one is still publishing no longer fails its commit-back (build only).
  - Breaking: none.

#### Phase 11i — start-up, path base and rate-limit leftovers — DONE (2026-11-28)
The three Low findings assigned to Phase 12 and the Phase 11h audit's two proposals, decided the Umbraco (or ASP.NET
Core) way (D100–D104) and done before it.
- **A site without `wwwroot` starts (ZA-217, D100).** `ZauberSetup.EnsureWebRoot` (internal), first thing in
  `AddZauberCms(builder)`: a host with no web root gets `<content root>/wwwroot`, created, as `WebRootPath` and
  `WebRootFileProvider`; a folder that cannot be created stops the start with an `InvalidOperationException` naming
  it. The ImageResize options, the disk storage provider and the sitemap job all read that path.
- **The path base in every navigation, link and redirect (ZA-219, D101).** `NavigationManager.ToSiteUrl(url)` and
  `GetReturnUrl(url?)` (public, `ZauberCMS.Core.Extensions`). Through them: every `NavigateTo` in Components (the
  `Urls` navigations of the sections, dashboards, trees, context menus and editors; the tree, section and
  `TreeButton` sinks for consumer addresses; `AdminIndex`'s `IndexUrl`; the user editor's two and the role editor's
  sign-in refreshes, now back to the page with its path base; the current-user panel; `EntryPage`'s access-denied
  and login redirects), the account pages' links (access denied, login, confirm email) and the admin's links and
  images (the content breadcrumb, unpublished pages, a media item, a content type's cover image, the new-site
  page). Server side: `AuthController` (the refresh's login redirect, the sign-out form's action, its default and
  fallback home address), `MembershipService` (a sign-in's or registration's default return address, the 2FA
  address and the reset-password link), `ToAbsoluteUrl` and the confirmation link (the request's path base, or the
  path of `Zauber:SiteUrl`, which `new Uri(site, "/…")` dropped). The razor edits touch the navigation lines only.
- **`Zauber:ImageResize` checked with the Zauber settings (ZA-235, D102).** `ZauberSettingsValidator.ImageResizeFailures`:
  five numbers, the setting, its value and the valid range, before the migrations.
- **CI's commit-back step run in a test (ZP-002, D103).** `tests/commit-back-test.sh` (11 cases, 55 checks) and the
  build job's "Commit-back step test" step; `BuildBaselineTests` ZA195 pins only the job around the step, ZP002
  that CI runs the script on the publish job's step names. Checked: Git Bash (bash 5.2.37, git 2.51.2, gawk) and
  the .NET SDK container (Ubuntu 24.04: bash 5.2.21, git 2.43, mawk); shellcheck 0.11.0 and actionlint 1.7.12
  clean; four injected defects caught (the rebase without `-X theirs`, the rollback check removed, the fetch moved
  out of the retry loop, the stamp step renamed).
- **Replaceable `login` and `register` rate limits (ZP-003, D104).** `LoginRateLimiterPolicy`,
  `RegisterRateLimiterPolicy` (public, `ZauberCMS.Core.Security.Services`), registered with
  `TryAddKeyedSingleton<IRateLimiterPolicy<string>>` under `ZauberSetup.LoginRateLimitPolicy` (new) and
  `RegisterRateLimitPolicy`; `RateLimiterOptionsFromZauberSettings` adds the two names from those. The four sign-in
  pages name the constant. [Installer.md](Installer.md) gives the site's path.
- **ZA-250 (Low, found while building) — fixed.** After the fifth refused push the commit-back step still said
  "fetching it again"; the last attempt says only that it was refused. Recorded: ZA-251 (Low, Phase 11j since the merge) the front
  end under a path base: content links (`ContentUrl.SiteRelative`, links stored in rich text) start at the host's
  root; ZA-252 (Low, Phase 11j since the merge) a browser holding cookies of the same names at the path `/` (a site moved under a
  path base, another site at the host's root) could not sign in or post a form under the path base until they were
  cleared (seen in the browser check; the cause is not pinned down).
- **`/audit changed` over the phase** (a diff reviewer given the code and a unit reviewer for bootstrap, settings
  and the account pages, each reproducing in a worktree of its own): nothing Critical, High or Medium. Fixed (Low):
  the Block List preview's stylesheets (site paths) left the path base; `ToSiteUrl` gave the request's scheme and
  host, which behind a proxy without `Zauber:ForwardedHeaders` are the proxy's view: it gives the path from the
  host's root now, as `Url.Content("~/…")`; the source scan missed `RedirectTo`, a navigation across a ternary, an
  attribute written in a C# string, `href="/"` and scripts (over the files at `f7c38f2` it now flags 66 of the
  places this phase fixed; the addresses passed on in variables, the sign-in's default and the email links have tests
  or the browser check of their own); the `Zauber:SiteUrl` doc did not say to put the path base in it; and
  **ZA-253**: a crafted
  return address made the sign-in end in an error page after it had signed the visitor in (the external sign-in
  passed its query's address straight on, the registration took one from the form unchecked, and
  `IdentityRedirectManager` threw on an address it could not read), and `ToLocalReturnUrl` let `/\t/host` through,
  which a browser reads as `//host` once it drops the tab: both pages make it local as the login page does
  (ZA-201), the redirect sends such an address home, and a return address with a control character is refused, as
  ASP.NET's `IsLocalUrl` does. Recorded: ZA-251 widened to the SEO redirects' targets (`RedirectMiddleware` writes
  `ToUrl` as stored) and the block previews' HTML.
- Tests (48 new cases): `Security/PathBaseNavigationTests` ZA219 ×17 (site paths and return addresses, email links
  with a path base or a `SiteUrl` path, the refresh and sign-out endpoints over HTTP under `UsePathBase`, a source
  scan for host-root navigations, links and redirects) and ZA253 ×7 (return addresses with control characters, the
  redirect of one it cannot use), `Security/SectionAccessTests` ZA219 (×3 providers, the
  sign-in's default return address), `Bootstrap/WebRootTests` ZA217 ×4, `Bootstrap/ImageResizeSettingsCheckTests`
  ZA235 ×13 (each range, the edges, the same refusals as ImageResize's validator), `Security/RateLimitPolicyTests`
  ZP003 ×3 (the defaults, a site's own after `AddZauberCms` over HTTP, one before it), `Packaging/BuildBaselineTests`
  ZP002. Seen failing with each fix taken out. Full suite 1537 (all pass, none skipped) on SQLite, PostgreSQL,
  SQL Server LocalDB and Redis; Release
  build 0 warnings; the template smoke test passes (Windows PowerShell 5.1).
- **Browser check** (the dev site under `UsePathBase("/site")`, added for the run and not committed, on a scratch
  copy of `app.db`, `http://127.0.0.1:5350/site`): the installer (it sent the browser to `/site/admin`; the sign-in
  did not hold until the browser's older same-named cookies were cleared, ZA-252); sign-in from `/site/admin` and from the login page
  without a return address (both to `/site/admin/content`); the section links, a content tree item, Create Content,
  Settings and Global Settings, the Users tree, a role's user list and a user; a role change on one's own user (the
  refresh went to `/site/api/auth/refreshsignin?redirectUrl=%2Fsite%2Fadmin%2Fusers%2Fedit%2F…` and back, still
  signed in); sign-out from the profile menu (`/site/api/auth/logout`, its post, then `/site/`); no host-root link
  left on the content page. **Not verified:** the role editor's refresh (it runs for a non-administrator who makes
  a role; same code as the user editor's), the media dialogs and context menus in a browser (the source scan
  covers them), an email sent under a path base (the link is tested), CI itself (GitHub only).
- **Release notes (D18):**
  - A site with no `wwwroot` folder starts: it gets `wwwroot` in its content root, created, as its web root.
  - Under a path base (`UsePathBase`), the admin's and the account pages' navigations, links and redirects keep
    it, and so do email links; `ToAbsoluteUrl` keeps the request's path base and the path of `Zauber:SiteUrl`
    (`https://example.com/site` gave `https://example.com/account/…` before). A sign-in's default return address
    (`AuthenticationResult.NavigateToUrl`) has the path base in it. `ISection.IndexUrl`, tree and nav items' `Url`
    and `Zauber:Identity:DefaultLoginRedirectUrl` are read below the path base (a value that had the path base
    written into it, to work around this, now gets it twice: take it out). New: `NavigationManager.ToSiteUrl`,
    `GetReturnUrl`; a plugin navigates to a site path with them ([AdminUI.md](AdminUI.md) "Rules").
  - The external sign-in and the registration page go back only to a return address on this site, as the login page
    does; one the sign-in redirect cannot use goes to the home page instead of an error page, and a return address
    with a tab or line break in it is refused (`ToLocalReturnUrl`).
  - A `Zauber:ImageResize` number out of range stops the start naming the setting, before the migrations (it
    stopped later, in ImageResize's check).
  - The `login` and `register` rate limits are replaceable with a keyed `IRateLimiterPolicy<string>`; new:
    `ZauberSetup.LoginRateLimitPolicy`, `LoginRateLimiterPolicy`, `RegisterRateLimiterPolicy`. Unchanged by default.
  - CI: the commit-back step is tested on every push (build only).
  - Breaking: none.
- **Merged onto Phase 10h** (made from f7c38f2, before 10h-1). Where 11i changed a navigation and 10h localised
  the text beside it, both are kept: the access-denied, confirmation, login and new-site pages' links, the Create
  buttons of Content, Settings, Structure and Users, the media folder's Edit, the sign-out page's form (its title
  10h-4's, its action `SitePath(Urls.ApiLogout)`) and the reset password's message (`membership_passwordResetDone`
  with its link through `HostPath`). 10h-4's own navigations keep the path base too: the access-denied page's
  sign-in and sign-out links (`GetReturnUrl`, `ToSiteUrl`), the external sign-in's relative `Account/Login`, the
  reset-password page (ZA-284) and the emails of D132 (`ToAbsoluteUrl`); the source scan passes over them. 11i's
  new text is start-up errors and log lines (English, AdminUI.md "Localisation" rule 9). ZA-251 and ZA-252 go to
  Phase 11j. Full suite after the merge 1581 (all pass, none skipped) on SQLite, PostgreSQL, SQL Server LocalDB and
  Redis (1537 on its own branch); template smoke test and `tests/commit-back-test.sh` (55 checks) pass.
- **Recorded for Phase 11j** (assigned at the merge; done there, D140–D143): **ZA-251** (the front end
  under a path base: content links from `ContentUrl.SiteRelative`, the SEO redirects' targets (`RedirectMiddleware`
  writes `ToUrl` as stored), the block previews' HTML and the links stored in rich text start at the host's root;
  decide Umbraco's way, whose URL provider adds the application's virtual path, without rewriting stored content)
  and **ZA-252** (a browser holding cookies of the same names at the path `/` could not sign in or post a form
  under a path base until they were cleared: reproduce, find which cookie ASP.NET Core reads, and decide whether
  the cookie names need the path base).

#### Phase 11j — front-end path base and sign-in cookies — DONE (2026-11-28)
The two Low findings Phase 11i recorded (for Phase 12 on its own branch, for 11j at its merge after 10h), decided the
Umbraco (or ASP.NET Core) way (D140–D143) and done before Phase 12. Made from 5da6e2a (11i before its merge) and merged after Phase 10h (see "Merged onto
Phase 10h" below).
- **Front-end links under a path base (ZA-251, D140–D142).** `NavigationManager.ToSiteUrl(content)` (public, a new
  overload in `ZauberCMS.Core.Extensions`) is a page's link. The template's layout links through it
  (`ToSiteUrl("/")`, `ToSiteUrl(item)`), and so does the sample site (the menu and its active check, the brand, the
  blog previews, the breadcrumb; the favicon and the stylesheet through `Assets` without a leading `/`; the header
  images' fallbacks as `assets/img/…`). `DefaultHtmlSanitizerService` (a new constructor with `IHttpContextAccessor`
  and `NavigationManager`, the one DI builds) gives a rich-text page link (`a[data-contentid]` with a site path) the
  path base of the request, or of the circuit's navigation manager in a circuit and a block preview; typed links are
  left as typed. `RedirectMiddleware` sends a target that starts with `/` below `Request.PathBase`. The new sitemap
  dialog's default Domain is the site's base address, path base included (ZA-296).
- **Sign-in with same-named cookies at `/` (ZA-252, D143).** Reproduced: ASP.NET Core 10 reads the last cookie of a
  repeated name, and Chromium sends the cookies of the longer path first. `PathBaseCookiesMiddleware` (internal), in
  `AddZauberCms<T>` right after the forwarded headers, gives a request with a path base a cookies feature that reads
  the first of each name (the framework's parser; the header unchanged). A cookies feature a site set before it is
  kept, which is the way back to the framework's rule (ZA-294).
- **ZA-290 (Low, found while building) — fixed.** `IdentityRedirectManager` wrote the account pages' status message
  cookie with a plain `CookieBuilder`, at `/`: under a path base it reached every site on the host for its five
  seconds. Now `RequestPathBaseCookieBuilder`, and `StatusMessage` deletes it at the same path.
- **`/audit changed` over the phase** (a diff reviewer given the code and two unit reviewers, U1/U7 and
  U2/U3/U9/U16, each reproducing in a worktree of its own): nothing Critical or High. Fixed: **ZA-291** (Medium) the
  new docs and a comment said `Zauber:ForwardedHeaders` applies `X-Forwarded-Prefix`; it reads For and Proto only,
  so the docs now say a proxy that takes the prefix off needs the site's own `UseForwardedHeaders` with
  `XForwardedPrefix` before `AddZauberCms<App>()`; Low: **ZA-292** sanitising the default sanitiser's result again
  gave page links the path base twice (the contract is written down: its result is for the page it is rendered on),
  **ZA-293** nothing pinned the middleware's place in `AddZauberCms<T>` (a test runs the whole pipeline now),
  **ZA-294** a site's own cookies feature was replaced (now kept), **ZA-295** the first-wins rule reads a stale
  cookie when the site writes its own above the path base or two differ only by Domain (documented, with the way
  back), **ZA-296** the new sitemap's default Domain, **ZA-297** the source scan missed `Assets["/…"]`, `srcset`,
  `url(/…)` in styles and stylesheets and media fallbacks (it flags the sample site's seven at `5da6e2a` now),
  **ZA-298** the obsolete `Url()` message pointed component links at `ContentUrl.SiteRelative`. Checked, not filed:
  the second parse of the Cookie header under a path base (measured: +0.6 µs on a 5.5 KB header, 1.8 ms against
  0.7 ms on a hostile 26 KB one, bounded by Kestrel's header limit). Raised, not numbered (no proposal range held by
  this phase): a site's own sanitiser could reuse the page-link rewrite instead of writing its own.
- Tests (22 new cases): `Security/PathBaseNavigationTests` ZA251 ×13 (a page's link with and without a path base,
  escaped; rich-text page links from a request, a circuit, a job's scope and the registered sanitiser; typed links,
  full addresses and media left alone) and the source scan over the template's and the sample site's code too;
  `Security/PathBaseCookieTests` ZA252 ×5 (the first of a name under a path base, the framework's at the root, the
  framework's parse without a repeat and after a header change, over HTTP under `UsePathBase`: the sign-in holds and
  an antiforgery post passes with stale cookies at `/`; the whole `AddZauberCms<T>` pipeline: the installer's post
  passes its antiforgery check), ZA294, ZA290 ×2 (written and deleted at the path base, `/` at the root);
  `Seo/RedirectAndCultureTests` ZA251 (targets below the path base, escaped, regex, a full address, the root). Seen
  failing with each fix taken out. Full suite 1559 (all pass, none skipped) on SQLite, PostgreSQL, SQL Server
  LocalDB and Redis; Release build 0 warnings; the template smoke test passes (Windows PowerShell 5.1).
- **Browser check** (the dev site under `UsePathBase("/site")`, added for the run and not committed, on a scratch copy
  of `app.db` with a page link added to a rich-text block and an SEO redirect `/old-about` → `/about`,
  `http://127.0.0.1:5370/site`): Chromium, given stale `.AspNetCore.Identity.Application` and antiforgery cookies at
  `/` (another site's values), sent the `/site` cookies first and the stale ones last; the installer's post passed
  (303) and signed the administrator in (`/site/admin/content`); sign-out, then the login page's post (302 to
  `/site/admin/content`, signed in) with the stale cookies still there; the front end's menu, brand, blog preview and
  breadcrumb links under `/site/`, the favicon and stylesheets relative; the rich-text page link `/site/blog` on the
  home page and in the admin's block preview, a typed `/contact-us` as typed; `/site/old-about` → `302 /site/about`.
  After the audit's fixes: the header image's fallback served from `/site/assets/img/…`, the new sitemap
  dialog's Domain `http://127.0.0.1:5370/site`. **Not verified:** Firefox and Safari's cookie order (RFC 6265 asks for the longer path first; only
  Chromium was run), an external (OAuth) sign-in and IIS under a path base, a proxy with `X-Forwarded-Prefix`.
- **Release notes (D18):**
  - Under a path base, front-end links can keep it: new `NavigationManager.ToSiteUrl(content)` for a page's link; the
    template's layout uses it. A site's own layout with `href="/"` or `href="@ContentUrl.SiteRelative(page)"` should
    move to it to work under a path base (FrontEnd.md "Under a path base").
  - Under a path base, rich-text links to pages (made with the link dialog's Content tab) and SEO redirect targets on
    the site are sent below it; stored content is unchanged. A redirect target that had the path base written into it,
    to work around this, now gets it twice: take it out. `IHtmlSanitizerService`'s result is for the page it is
    rendered on: don't store it or sanitise it again. `DefaultHtmlSanitizerService` has a new constructor (DI uses it).
  - Under a path base, a cookie of the same name at `/` (another site on the host, or this site before it moved) no
    longer stops the sign-in or a form post: the first cookie of a repeated name is read there. At the host's root
    nothing changes, and the cookie names are unchanged. A site that wants the framework's rule sets a cookies feature
    of its own before `AddZauberCms<App>()`.
  - The account pages' status message cookie is at the site's path base (was `/`). A new sitemap's default Domain has
    the path base in it.
  - Breaking: none.
- **Merged onto Phase 10h** (made from 5da6e2a, 11i before its merge). 10h's localised text and 11j's behaviour are
  both kept: the new sitemap dialog (10h-2's text, 11j's default Domain) and the account pages' status message
  (10h-4's message type, 11j's path). 10h-4 writes the message's type in a second cookie
  (`Identity.StatusMessageType`) with the same builder, so it is at the path base too now, and `StatusMessage`
  deletes both there (`PathBaseCookieTests` ZA290 covers both; it failed under `/site` with the type cookie deleted
  at `/`). 11j adds no admin text: its new text is code comments, an `[Obsolete]` message and the sample site's and
  template's own markup (front end, not localised). Full suite after the merge 1603 (all pass, none skipped) on
  SQLite, PostgreSQL, SQL Server LocalDB and Redis (1559 on its own branch); Release build 0 warnings; template
  smoke test and `tests/commit-back-test.sh` (55 checks) pass.

### Phase 12 — .NET 11 (D4) — DONE 2026-11-29 — DONE 2026-11-29
The Phase 11 audit's four leftovers (ZA-191, ZA-192, ZA-195, ZA-196) were done in Phase 11h (D80–D83).
(ZA-214 and ZA-215, from the Phase 10g audit, were done in Phase 10g-2.)
ZA-217, ZA-219 (from Phase 10g-2) and ZA-235 (from the Phase 11h audit) were done in Phase 11i (D100–D102).
ZA-251 and ZA-252 (from Phase 11i) were done in Phase 11j (D140–D143).
(ZA-264, from Phase 10h-2, moved to Phase 10i.) ZA-311, ZA-316, ZA-317, ZA-319 (from Phase 10i and its audit) and
ZA-333 (from the Phase 10k audit) were done in Phase 10m (D200–D209), with ZA-372 and ZA-378 (from Phase 10o);
ZA-318 (from the Phase 10i audit) in Phase 10n (D210, D211, D216). The only Phase 10 or 11 findings left in this
phase:
- When the packages move, run axe again over Radzen's markup and report what is left to Radzen (the trees' expander,
  worked round in `BaseTree.razor.js`, D205; the HTML editor and profile menu, worked round in Phase 10u, D282, D283,
  with the report text ready in "Phase 10u").
- From Phases 10m and 10n: nothing left (ZA-351, from Phase 10m, and ZA-360, ZA-369, from Phase 10n, were done in
  Phase 10s, D261–D263; ZA-361 in Phase 10u, D281).
- From Phase 10p and its audit: nothing left (ZA-383 and the proposals ZP-070…ZP-072 were done in Phase 10t,
  D270–D275; ZA-387 in Phase 10u, with ZA-350 and ZA-361, D280–D289).
- From Phase 10r: ZA-405 (media uploaded before Phase 10r keep an unturned width and height) was fixed in Phase 10v
  (D290, D291); ZA-390, as Phase 10q recorded it here, in Phase 10r (D250).
- From Phase 10s: nothing left (ZA-417, an item past its level's "Show more", was fixed in Phase 10y, D320–D322).
- (ZA-429, as Phase 10t's audit recorded it here, was fixed in Phase 10w, D300.)
- From Phase 10u: nothing left (its proposal ZP-120, a dictionary text without a length, was adopted in part in
  Phase 10x, D310: the index on the text dropped, its 1,000 characters kept).
- From Phase 10y: **ZA-472** (Low) with the Radzen move: a tree drawn again (after "Show previous", a page around an
  item, a save's reload) starts its arrow keys at its first node, and a removed "Show more" row stays a dead stop for
  them in a child level; ask Radzen for a way to set the focused node and to drop a disposed child from its keyboard
  list (D322). Phase 10y-2 kept it here (D341: no Radzen version, public API or robust script fixes it): report it
  upstream with the text and patch outline in "Phase 10y-2", and once a Radzen has the fix un-skip the two
  `TreeRevealTests.ZA472_…` tests and drop the caveat in [AdminUI.md](AdminUI.md) "Tree data". (ZP-160, the tree
  paging helper public, was adopted in Phase 10y-2, D340.)
- From Phase 10y-2: nothing left (its proposals ZP-180, the address follower public, and ZP-181, the level position
  read public, were adopted and built in Phase 10y-3, D410, D411).
- From Phase 10ui-1 through 10ui-3: nothing left. ZA-519, ZA-525, ZA-532…ZA-534, ZA-580, ZA-581 and ZA-593, and
  ZP-210, were fixed in Phase 10ui-3 (D400–D406). ZA-571, ZP-260 and ZP-281 were fixed in Phase 10ui-2h (D460, D463,
  D464). ZP-262, ZA-597, ZA-598 and ZP-280 were fixed in Phase 10ui-2i (D470–D473). ZA-585…ZA-587 and ZP-270 were
  fixed in Phase 10ui-2g (D450–D453), and ZA-600…ZA-603 and ZP-290 in Phase 10ui-2j (D480–D484). ZA-611 and ZA-612
  were fixed in Phase 10ui-2k (D490, D491). The only finding still in this phase is **ZA-472**.

### What .NET 11 changes here (release notes, read 2026-11-29 before the move)

.NET 11 (STS, 10 November 2026, SDK 11.0.100, runtime 11.0.0). C# 15 is the default for `net11.0`.
[What's new in .NET 11](https://learn.microsoft.com/en-us/dotnet/core/whats-new/dotnet-11/overview),
[Announcing .NET 11](https://devblogs.microsoft.com/dotnet/announcing-dotnet-11/),
[ASP.NET Core 11 breaking changes](https://learn.microsoft.com/en-us/aspnet/core/breaking-changes/11/overview),
[What's new in ASP.NET Core 11](https://learn.microsoft.com/en-us/aspnet/core/release-notes/aspnetcore-11),
[EF Core 11 breaking changes](https://learn.microsoft.com/en-us/ef/core/what-is-new/ef-core-11.0/breaking-changes).

- **Runtime Async is not on for application code (D501).** The runtime libraries and the ASP.NET Core shared framework
  are compiled with `runtime-async=on`. A project opts in with `<Features>runtime-async=on</Features>` (no
  `EnablePreviewFeatures`); it is still preview, and it covers `async` methods that return `Task` or `ValueTask`.
  Async iterators and `async void` stay on compiler state machines. Nothing here removes `async`/`await`.
- **`EditContext.Validate` is obsolete and throws when a handler registers async work (D502).** `EditForm` awaits
  `ValidateAsync` before `OnValidSubmit`. The FluentValidation bridge was an `async void` handler, which that wait
  skips, so a submit would pass before the validator finished. It registers with `AddAsyncValidator` and
  `RegisterAsyncFieldValidator`. `FluentValidationValidator.Validate` stays, obsolete, and blocks on `ValidateAsync`.
- **`decimal`/`double` conversions are correctly rounded.** A cast of a `double` keeps the exact binary value instead
  of 15 significant digits. Crop fractions are rounded to 4 places after the cast.
- **EF Core 11's SQL Server default compatibility level is 160 (D503).** EF Core 10's was 150. Some `Skip`/`Take` and
  `Math.Min`/`Math.Max` translations use `LEAST`/`GREATEST` at 160, which SQL Server 2019 (or a database still at 150)
  rejects. `Zauber:SqlServerCompatibilityLevel` defaults to 150.
- **Packages.** Microsoft.* and EF Core 11.0.0, Npgsql.EntityFrameworkCore.PostgreSQL 11.0.0, Serilog.AspNetCore
  11.0.0 (held at 10 in Phase 1 because it needs Microsoft.Extensions 11), Radzen.Blazor 13.4.0 (a `net11.0` build;
  its forms await `ValidateAsync`). `Microsoft.EntityFrameworkCore.DynamicLinq` has no 11 line (10.8.0, `net10.0`,
  EF dependency `>= 10.0.0`); the direct EF 11 reference wins. ImageResize 3.5.0 and ZauberCMS.RTE 4.0.0 already load
  on `net11.0`.
- **No code change.** Blazor SSR defers antiforgery to middleware; `ZauberSetup` already calls `UseAntiforgery`, which
  the break says leaves token validation as it was. Identity checks an external login's provider and key with ordinal
  equality after the database lookup; this code stores and sends the values it was given. Passkeys, response
  compression, OpenTelemetry HTTP tags, Kestrel's tighter HTTP checks, MVC `CompatibilityVersion`, Cosmos and the
  SqlitePCLRaw bundle removals are not used. `Migrate` throws when an assembly has no migrations; every provider has
  them. A split query throws `DbQueryConcurrencyException` if rows change between its statements, instead of returning
  an empty collection. The same owned instance on two navigations throws; nothing here assigns one that way. A new
  migration's class name includes its timestamp; migration files are generated code, so CA1707 does not fail the
  build. Snapshots are not regenerated only to refresh `ProductVersion`.
- **ZA-472.** Radzen 13.4.0 (2026-11-27) is the latest, and D341 already compared it with 13.3.0 and master: the tree
  keyboard focus is unchanged. The package moves to 13.4.0. The two `TreeRevealTests.ZA472_…` stay skipped, and the
  caveat in [AdminUI.md](AdminUI.md) "Tree data" stays, until a Radzen build fixes it. No public Radzen issue without
  the owner. D341 already compared 13.4.0's tree with 13.3.0, so the earlier axe results on that markup still stand.
  This session did not re-run axe-core in a browser.
- **Left alone.** Runtime Async (preview). Blazor AI components and SQL Server vector search (experimental).

Done: `net11.0` (`Directory.Build.props`, the template's own csprojs), `AnalysisLevel` 11.0 (D43, D501), the
`global.json` SDK pin 11.0.100, Microsoft/EF/Npgsql 11.0.0, Serilog.AspNetCore 11.0.0, Radzen.Blazor 13.4.0,
`Microsoft.EntityFrameworkCore.DynamicLinq` 10.8.0. `Microsoft.Extensions.Logging.Abstractions` is no longer a
package reference (NU1510: the shared framework provides it). No migration: `has-pending-model-changes` is clean on
all three contexts. The new Blazor analysers are D504.

**Release notes (D18).** A site needs the .NET 11 SDK. `Zauber:SqlServerCompatibilityLevel` (default 150) is new.
`FluentValidationValidator.Validate` is obsolete; forms await `ValidateAsync`. Breaking: the packages target
`net11.0`.

**Verification.** Release build 0 warnings. Tests 2859 (2856 passed, 2 skipped: the ZA-472 tests; the SDK-pin test
failed on the old `10.0` pattern, was updated, and then passed) on SQLite, SQL Server LocalDB, PostgreSQL and Redis.
Template smoke test passed. EF models have no pending change. Hot reload on the dev site (`dotnet watch`, a scratch
SQLite file, the installer): a Razor markup edit and a C# method-body edit applied without a restart (831ms, then
403ms) and the next response had both; `admin.css` applied as a static asset in 9ms (`No managed code changes`).
Nothing in this repo stopped it. A second watch on a template-created site was not run; that site is the same SDK
and the smoke test already built and served one.

Owner instructions for this phase (2026-11-25), followed above:
- **Read the release notes first.** Before this move, and before every future .NET version change, read the
  official "What's new" / release notes and breaking changes for .NET, ASP.NET Core, Blazor, EF Core and C# of that
  version, and write a short summary of what affects ZauberCMS into this file before changing any code.
- **Investigate the async change.** The owner understands a new .NET release makes async work happen in the runtime
  "by default" (believed to be the runtime-async feature), which may change how async code should be written here.
  Establish from the release notes what it actually is, whether it is on by default in .NET 11, and what (if
  anything) should change in this codebase. Do not remove `async`/`await` on an assumption — confirm first.
- **Hot reload.** Check that hot reload works well for ZauberCMS in the dev site and in a template-built site
  (Razor, C# and CSS edits, admin and front-end), and fix what stops it.

### UI programme phase PB — Backend fixes: compositions and element types (2026-12-01)

The tasks, their acceptance tests and status are in [ui-ux/ROADMAP.md](ui-ux/ROADMAP.md) ("PB. Backend fixes");
the findings in [ui-ux/REVIEW.md](ui-ux/REVIEW.md) §3.1; the rules in [Services.md](Services.md) "Content types and
compositions". No migration.

**Release notes (D18):**
- RB.3: a content type save refuses a composition it adds that is not a composition (gone, a page or element type,
  the type itself) and any composition on a composition; ids already stored that are no longer compositions are
  dropped. Two of a type's compositions with a property of one alias are refused on the type (they were accepted, and
  the pages then held two values under one alias). The server sets `PropertyType.IsFromComposition`, and a copy of a
  composition's property in a type's own list is no longer kept. Every place that works out a type's properties
  (validation, block walks, tags, labels, the sitemap, the editors) takes them only from types that are compositions.
  New public type: `ZauberCMS.Core.Content.ContentTypeCompositions`.
- RB.4: restoring a version brings back a block's values of its compositions' properties (they were left as they
  were, or lost for a block the restore made again). An export with content now carries the pages' composition
  values, and an import maps them; a package's composition alias that names a page or element type on the site is
  skipped with a warning instead of being added as a composition.
- RB.2: renaming a property's alias keeps its values (GitHub #50): the type save renames every stored value and
  draft of that property, on every type using a composition. A content type save now runs in a transaction with
  those changes, so `IBeforeEntitySave<ContentPropertyValue>` / `<UnpublishedContent>` hooks see them and can veto the
  type save. Restoring a version no longer brings back a value of a property the type no longer has.
- RB.6: deleting a content type takes its id out of other types' allowed children, Block List allowed element types
  and content picker allowed types, in the same change (those types' save hooks run, and their `DateUpdated` moves).
- RB.1: deleting an element type decides by reachability (GitHub #86). Blocks a page holds, live, only in a pending
  draft (those were deleted with the type before, losing the draft's blocks) or on a page in the recycle bin, refuse
  the delete, and the message names the pages with their state; blocks no page reaches (left by a removed property or
  composition) are deleted with the type instead of refusing it for ever. The text key `content_elementTypeInUse` is
  replaced by `content_elementTypeInUseOn` (plural forms) and `content_usage*`: a language pack that translated it
  needs the new keys.
- RB.7: new `QueryContentTypesParameters.UsingCompositionId` (the types that use a composition, by name) and
  `IncludeUsage`, which fills the new `ContentType.Usage` (not stored, not serialised) with the new public type
  `ContentTypeUsage`. Deleting a composition checks its use with an existence query instead of loading every type.
- RB.5: a content type save that takes off a property, a tab with its properties or a composition (or a property
  of a composition) now deletes those values on every page and block of the type, and of every type using the
  composition, with the blocks they held and their tag links, in the same save. The site stopped showing them
  before only when each page was saved again. A content type import over an existing alias deletes the data of the
  properties the package no longer has. New: `SaveContentTypeParameters.ImpactOnly` (a dry run) and
  `RemovalImpact`, with the new public type `ContentTypeRemovalImpact`; a screen should show the impact and ask
  before such a save (R5.17). A page save leaves out a value whose property id its type no longer has (code that
  sets values by alias only, with no property id, is not affected).
- Found in review and fixed (ZA-661 to ZA-664): a composition that types use can no longer be turned into a plain type (the
  save is refused); a type save from a copy older than the stored type is refused when it would delete content; an
  alias rename leaves a type that no longer uses the composition alone; an element-type delete counts blocks past
  the nesting limit of an older stored tree as reached.
- Found in the second review and fixed (ZA-671, ZA-673): a type with compositions, pages or blocks can no longer be turned
  into a composition (its compositions were dropped and their values deleted). An import over an existing type
  that would delete content is now refused, with the counts in its result, unless the new
  `ImportContentTypeParameters.AllowRemovals` is set (new public type and a new `IContentService` overload with a
  default implementation, so implementers still compile). Properties are matched by alias, so a property renamed on
  the site since the export counts as removed; the outdated-copy check does not apply to an import.
- Also from the second review (ZA-672, ZA-674 to ZA-679): an element-type delete finds a block's page at any depth; the usage query and
  the element-type delete read in batches; a composition's properties are its own by membership whatever flag was
  stored with them (only compositions the type had or has: a property sharing an id with another is the type's own);
  a value set by code by its alias only gets its property's id when the page is saved; RB.5 deletes
  blocks below a kept block that only a removed value held; a type save that only moves the type keeps its
  `DateUpdated` (a type page open through a Move can still remove properties); `ImpactOnly` no longer changes the type
  it is given.
- From the third review: a type save leaves out only copies of the properties of compositions the type had or has
  (ZA-675; a property sharing an id with another composition is the type's own, and its values stay); an import's
  removal check is made by the save itself, so a value filled in meanwhile is not deleted (ZA-680); the lookup of
  values naming a block ignores case on every provider (ZA-681); the climb and many-page walks hold less (ZA-682);
  values stored with no property id get theirs from the daily clean-up, once per site (ZA-683, new `GlobalData` row
  `ZauberPropertyValueIdsFilled`).
- Follow-ups (ZA-687): the daily step that fills stored values' property ids works in batches of 500 by value id,
  keeping its progress in its row, so a site with many such values gets short saves and a stopped run carries on.
- ZA-688: the same step fills the values in pending drafts too, so a draft saved before ZA-676 no longer brings a
  value back past a rename or removal when it is published.
- ZA-689: the climb from blocks to their pages ends a looped chain by a cycle check per start, not after as many
  steps as rows read (an element-type delete or usage on a large site with looped data no longer slows down).
- ZA-690: a content type save opens its transaction before it reads what it renames or removes, so an import's
  refusal and every removal read the content as close to the write as Read Committed allows.
- ZA-691: the lookup of the values naming an unreached block looks for each id written lower and upper case instead
  of lowering every value in every term (cheaper on large sites, the same on every provider).
- From the P1 review (ZA-699): the step's drafts batch reads and writes inside one repeatable-read transaction, so a
  draft an editor saves while it runs is no longer overwritten by the step's older copy.
- RB.8 (1 Dec, P3d): changing a content type's alias writes the new one to its pages and blocks
  (`Content.ContentTypeAlias`), their pending drafts and their versions, in the type save; the
  `IBeforeEntitySave<Content>`, `<UnpublishedContent>` and `<ContentVersion>` hooks see those rows and can veto it.
  Before, they kept the old alias, so a block's view, and site code matching the alias, no longer found them. A site's
  own `IContentBlockView` / `IContentBlockPreview` keeps the alias it declares: change it with the type. A content save
  now always stores its type's alias (one the caller sends is replaced), and a version restore gives a block its
  type's alias now. Pages of a type whose alias changed before this release keep the old one until they are saved
  again. A type save that changes the alias to one another type has is refused (`content_contentTypeAliasExists`,
  ZA-790), as a new type's was.

### UI redesign P3 — Created by on content (R3.11's backend, SB9, `Docs/ui-ux/ROADMAP.md`)

- **Schema change:** a new nullable column `ZauberContent.CreatedById`, a key to `ZauberUsers` with its index, by the
  migration `AddContentCreatedById` on SQL Server, SQLite and PostgreSQL; it runs at start-up. It is EF Core 11's first
  migration here, so the three model snapshots are rewritten in EF 11's layout (Data.md "Making a schema change").
- **Release notes (D18):** new `Content.CreatedById`: the signed-in user when a save, an import or a version restore
  creates the item, and whoever copies it for a copy (its blocks too); no later save changes it, and a value the
  caller sends is ignored. Content stored before this release, and content created with nobody signed in, has none
  (code that creates content in a job records a user with `ICurrentUserAccessor.RunAs`). `ContentMappingExtensions.MapTo`
  copies it. The admin's Info view shows it in R3.11.

### UI redesign P3 — publishing (the backend of R3.6, R3.10 and R3.13, `Docs/ui-ux/ROADMAP.md`)

- **Behaviour change (R3.6, RV-140):** a save that publishes a page (`SaveContentAsync` with `Published = true` and
  its values, or one that makes a page published) is refused while its parent, or a page above it, is not published
  or is in the recycle bin, as Umbraco refuses it. The result fails with `content_publishRefusedParentNotPublished`
  (or `content_publishRefusedAncestorNotPublished`) and nothing is saved. Code that creates or publishes pages under
  an unpublished one (a seeder, an import of its own, a starter kit) publishes the parent first, or saves the pages
  unpublished. A root page is never refused; "Save only", sort, move, restore and culture saves of a page already
  published are not checked; the content type import writes its pages as exported.
- **Behaviour change (R3.10, RV-26, RV-141):** `IContentVersioningService.PublishVersionAsync` (the admin's Restore)
  no longer publishes a published page: it saves the version as the page's draft (its blocks' drafts too), so the
  live page stays as it is until the draft is published, and the page is "Published, with changes"
  (`UnpublishedContentId`). The audit row is written with the draft and the draft version is commented "Restored from
  version N". An unpublished page's restore is unchanged.
- **New API (R3.13, RV-143–RV-145):** `IContentPublishingService` (registered scoped, replaceable) with
  `PublishContentWithDescendantsAsync(PublishContentWithDescendantsParameters)` → `HandlerResult<PublishWithDescendantsResult>`,
  and the types `PublishWithDescendantsResult`, `PublishWithDescendantsPage` and `PublishWithDescendantsProgress`: the
  saved versions of a page and the pages under it, published top-down through `SaveContentAsync`; unpublished pages
  only with `IncludeUnpublished`; nothing when the top page can't be published; each page that fails with its reason.
  Services do no authorisation: the caller checks the Content section first.
- **New API (R3.10, RV-142):** `QueryRedirectsParameters.ContentId`, the redirects whose To URL is a page's address.
- **Fix (ZA-800):** a redirect's save and delete write their audit row in their own save, so a vetoed or failed one
  leaves none.

### Audit rows in the change's own save (ZA-801, ZA-880, ZA-881; P3l)

- **Fix:** a language's save, a dictionary item's save and delete, a media item's save, and a tag's save and delete
  and a tag link's delete wrote their audit row in a save of its own before the change, so a vetoed or failed change
  still read as done in the audit. Each row is now written by the change's own save, or not at all. The media recycle
  bin, restore, permanent delete and emptied bin and the user delete, which wrote theirs after the change, write it
  in the change too.
- **Behaviour a site may notice:** the audit row is a row of the change (Services.md "Audit"): a site's
  `IBeforeEntitySave<Audit>` and `IAfterEntitySave<Audit>` hooks run in that change's save, and one that refuses the
  row stops the change, as it already did for content. The public `AuditExtensions.AddAudit` is unchanged (a row in a
  save of its own).

### UI redesign P3 — the preview of a saved draft (R3.12's route, SB1, `Docs/ui-ux/ROADMAP.md`)

- **New:** `/admin/content/preview/{id}`, the page's saved draft as the site renders it, in a frame under ZauberCMS's
  preview bar, for users who may open Content (RV-150–RV-156; Docs/FrontEnd.md "Preview of a saved draft"). No schema
  change. New public API: `IContentService.GetContentPreviewAsync` and `GetContentPreviewParameters`, `ContentPreview`
  (routes, `Url`, `PageUrl`, `WindowName`, `IsPreviewPath`), `Urls.AdminContentPreview`, `Content.IsPreview` (read
  only), `EntryPage.PreviewContentId`, and the two pages `ContentPreviewTab`, `ContentPreviewFrame`. Not breaking: the
  new `IContentService` member has a default implementation (RV-157), so a class that implements `IContentService`
  itself still compiles; its preview fails with a `NotSupportedException` until it implements the method.
- **Behaviour a site may notice:** `GetBlocks` on a page with `IsPreview` reads the blocks' saved drafts (only the
  preview sets it). The preview's two responses are `no-store`, `X-Robots-Tag: noindex, nofollow`; the frame's page
  is `frame-ancestors 'self'` where every other page ZauberCMS renders is `'none'`. An interactive component in the
  preview's frame runs in the page's language (its circuit is under `/admin`). A site that sends its own `frame-ancestors 'none'` or
  `X-Frame-Options: DENY` on every response must leave `/admin/content/preview` out.
- **ZA-810, fixed:** a page with no language of its own took the language of the root-most page above it that has
  one, not the nearest, against this documentation. It takes the nearest now: a site whose section page sets another
  language than its root page shows that section's pages in the section's language.

### UI redesign P1 — theme foundation (R1.1–R1.9, `Docs/ui-ux/ROADMAP.md`)

The admin redesign has its own plan, `Docs/ui-ux/ROADMAP.md` (tasks, status, owner decisions), and guide,
`Docs/ui-ux/UI-UX-GUIDE.md`. Decisions that change a fact in these docs are recorded in this file's register.

- **R1.1** (D505): Radzen's Standard theme, light and dark, without the WCAG file; old theme cookies mapped.
- **R1.2** (D506): `zauber-theme.css` (the tokens and the selector layer) and `zauber-components.css`, loaded after
  Radzen's theme; `data-zauber-theme` on `<html>` from the cookie, and from the toggle without a reload.
- **R1.3** (D507): Inter from Radzen's fonts folder and the seven type tokens; `admin-type.css` folded into the two
  files and removed; the installer's font is Inter.
- **R1.5**: inputs, selects, switches, checkboxes, radios and validation on the tokens. Every `--rz-*` input and
  checkbox variable of UI-UX guide §4.10 is set from them; `validation.css` is folded into the two files: an input in
  error has a 2px danger edge kept on hover and focus, with the focus ring outside it (`zauber-theme.css`), and the
  field message, the form's summary (the danger notice's look) and a tab's error count are on the danger tokens
  (`zauber-components.css`); the account pages' messages and the upload panel's errors use `color-danger-text`.
- **R1.6**: no Tailwind in the admin. The rules the admin still used from the Tailwind build (`admin.css`, compiled
  from `Tailwind/input.css`) are on the tokens in `zauber-components.css` (the plain and tree buttons, the current
  section's fill), `zauber-theme.css` (the toast's width) and the vendored modal's own CSS (the side panel's place);
  `App.razor` no longer links `admin.css`, and `admin.css`, `Tailwind/`, `tailwind.config.js`, `package.json` and
  `package-lock.json` are gone, with the `npm run site-css` step. The shared classes three or more screens repeated
  are one `zauber-*` class each (AdminUI.md "Styling").
- **R1.4**: every admin button in the vocabulary of UI-UX guide §6.1 (primary filled; Success only for "Save and
  publish"; secondary outlined, tertiary text; danger filled in a confirm; Medium and Small only).
- **R1.7**: one design-system guard (`TypographyGuardTests`) with no list of known offenders: each rule fails with the
  file and line, and its few exemptions name their reason (AdminUI.md "Typography and page layout").
- **R1.8**: the admin's English text in sentence case and UK spelling (430 values; no key renamed).
- **R1.9**: the editor picker and a property row's chip show one name per editor.
- **Release notes (D18):**
  - The admin and the default account pages are on Radzen's free Standard theme (`standard`, `standard-dark`) in place
    of material with its WCAG file. A user's light or dark choice is kept: the `ZauberAdminTheme` cookie's old values
    are read as the new themes and written again. A site's own account layout that loads `RadzenTheme
    Theme="material"` keeps working, but no longer looks like the admin: use `Theme="standard"` (AdminUI.md "Typography
    and page layout").
  - `AdminTheme.FromCookie` returns `standard` or `standard-dark`, never null; `AdminTheme.Light`, `AdminTheme.Dark`,
    `AdminTheme.CookieDuration`, `AdminTheme.IsDark` and `AdminTheme.TokenMode` are new.
  - The admin's look changes: Inter in place of Roboto Flex, the Zauber blue accent, neutral surfaces and hairlines,
    a shadcn-like dark theme, sentence-case buttons, underline tabs, full-width tree rows. A plugin's stylesheet
    still loads last and can use the new `--zauber-*` tokens (AdminUI.md "Styling"); one that set Radzen's material
    colours or sizes may need a look.
  - Outside the admin, `<html>` gets `data-zauber-theme="dark"` when that browser's admin was left dark (the account
    pages follow it). A site page that does not load `zauber-theme.css` is unchanged.
  - `admin-type.css` is removed: a site's own account layout or a plugin's own layout that linked it links
    `zauber-theme.css` and `zauber-components.css` instead (AdminUI.md "Typography and page layout"). The role classes
    keep their names (`zauber-page-title`, `zauber-label`, `zauber-help` …); their sizes are the new type scale.
  - The installer is in Inter: it serves `/_content/Radzen.Blazor/fonts/InterVariable.woff2` (was `RobotoFlex.woff2`).
  - Breaking: the custom properties of `admin-type.css` are gone. A plugin stylesheet that used them moves to the
    tokens: `--zauber-font-family` → `--zauber-font-sans`; `--zauber-type-page-title`, `-box-title`, `-group-title`,
    `-help`, `-meta` → `--zauber-type-title`, `-heading`, `-heading`, `-small`, `-small`; `--zauber-title-color`,
    `--zauber-text-color`, `--zauber-help-color` → `--zauber-color-text-title`, `--zauber-color-text`,
    `--zauber-color-text-secondary`. The type tokens no longer hold the family: write
    `font: var(--zauber-type-label) var(--zauber-font-sans)` (a `font` with `var(--zauber-type-label)` alone is
    invalid and falls back to the inherited font).
  - **Breaking (R1.6):** the admin no longer loads Tailwind (`_content/ZauberCMS.Components/css/admin.css` is gone).
    A plugin's admin page or editor that used Tailwind's utility classes from it (`flex`, `items-center`, `gap-2`,
    `p-4`, `mb-2`, `grid-cols-2`, `w-full`, `rounded`, `text-sm` …) loses that layout: use the tokens
    (`var(--zauber-space-*)`, `var(--zauber-radius-*)` …) in its own stylesheet, the shared `zauber-*` classes
    (`zauber-row`, `zauber-stack`, `zauber-full-width` …; AdminUI.md "Styling") and a `RadzenStack`'s `Gap`, or ship
    its own stylesheet. A plugin layout that linked `admin.css` drops the link.
  - `_content/ZauberCMS.Components/css/validation.css` is gone (R1.5): its rules are in `zauber-theme.css` and
    `zauber-components.css`, which a page in the admin's layout already loads. A plugin layout that linked
    `validation.css` drops the link (and links the two files, if it does not yet). An error message is now
    `--zauber-color-danger-text`, and an input in error has a 2px danger edge.
  - The custom properties ZauberCMS's components set from code are named `--zc-<component>-<name>`, apart from the
    design tokens (`--zauber-*`, each in `tokens.json`): `--zauber-picker-icon-size` → `--zc-picker-item-icon-size`,
    `--zauber-swatch-colour` → `--zc-swatch-colour`, `--zauber-note-colour` → `--zc-editor-note-colour`,
    `--zauber-version-colour` → `--zc-version-colour`, `--zauber-code-height` → `--zc-code-editor-height`,
    `--zauber-drop-x` → `--zc-drop-zone-x`, the image cropper's `--zauber-focal-*`, `--zauber-crop-*` and
    `--zauber-preview-*` → `--zc-cropper-focal-*`, `-crop-*`, `-preview-*`. A site stylesheet that read or set one
    uses the new name; the editors' settings are unchanged.
  - Changed defaults of public components (R1.4): `IconButton`'s `ButtonStyle` and `Variant` default to `Base` and
    `Text` (they were `Primary` and `Filled`), so a plugin's `<IconButton>` that set neither turns from a filled
    button into a text button: set both for another role. `AdminFooterActions`' Save is primary and filled (it was
    Success) and its Cancel outlined (it was text). `PickerItem.DefaultIconFontSize` keeps its name but has no default
    (it was `1.7rem`): left empty, the icon is the stylesheet's size, `--zauber-space-6` (24px).
  - The admin's English text changed (R1.8): sentence case and UK spelling ("Global settings", "Colour"). The keys are
    the same, so a language pack or a site's own `ZauberText` overrides are unaffected; a site test or script that
    matches the old English text needs the new wording.
  - Every admin data grid is named with `RadzenDataGrid`'s own `AriaLabel` (ZA-685): the audit log's, a page's
    version history's and Culture and domains' had no accessible name. A grid that set the rework's
    `data-zauber-grid-label` (no released package had it) sets `AriaLabel` instead; the script that copied it is gone.

### UI redesign P2 — shell and side panels, part 1 (R3.1, R2.1–R2.4, R2.13, `Docs/ui-ux/ROADMAP.md`)

The rest of P2 (the trees, R2.5–R2.8, R2.14, R2.15, and Your account, R2.10) follows in part 2. The plan's decisions
for this part are RV-62–RV-81 in `Docs/ui-ux/ROADMAP.md`.

- **R3.1** (moved into P2, RV-48): one side-panel shell, the vendored modal's side-panel mode (AdminUI.md): the one
  width, stacked panels 64px a level with a peek where they fit, a breadcrumb and Back from the second level, the
  panels below `inert`, one scrim, the panel's own surfaces and its `AdminFooterActions` as the sticky footer.
- **R2.1, R2.13**: the header on its ink, the sections as links with `aria-current`, the user's initials as the
  avatar; a section load failure shows in place of the links with "Try again".
- **R2.2**: landmarks (`header`, `nav`, `main`) and a skip link to the main region.
- **R2.3**: the sidebar's frame: 296px, resized from 240 to 480px with the pointer or the keys, collapsed to a 48px
  rail with Ctrl+[ or by dragging the divider to the window's edge.
- **R2.4**: at 768px and below the sections are tiles in a navigation drawer (ZA-657).
- **Status colours** (the P1 review): ZA-706–ZA-709 and ZA-711 (`.audit/history.md`).
- **Release notes (D18):**
  - One side-panel shell (R3.1). Every side panel has one width, `min(1200px, window − 64px)` (it was 80% of the
    window, 60% from 1400px), and fills the screen at 768px and below. It has a header with a breadcrumb and Back
    when panels are stacked, and a sticky footer. Panels under the top one move 64px left with a peek, and can't be
    used until the panels over them close.
  - `DialogExtensions.OpenSidePanel` no longer passes `ModalSize.Large`; a size given to a side panel is ignored.
  - New: `OpenSidePanel<T>(title, subtitle, icon, parameters)`, and `ModalOptions.Subtitle` and `ModalOptions.Icon`.
  - `BlazoredModalInstance.SetTitle` now changes the panel's title (ZA-712), and a `RequestCloseAsync` asked for
    twice asks once.
  - A panel's content is no longer handed its parameters again while panels open and close over it.
  - The modal's centred mode is on the tokens: sizes 320, 512, 768 and 1120px (they were 300, 500, 800 and 1140),
    32px margins (were 28), a 12px radius and 200ms fades (were 300ms). Its overlay uses the scrim token.
  - New token `--zauber-z-panel`.
  - `ISection` gains `Icon`, with a default of `apps`: a plugin section can return its own Material Symbols name,
    declared on the class that implements `ISection`.
  - Settings sorts after Structure. The header's order changes, and so does the `/admin` landing for a role that has
    both Structure and Settings but neither Content nor Media.
  - The header's avatar shows the user's initials and no longer requests a Gravatar.
  - The sidebar's width range is 240–480px (it was 200–720); a saved width outside it is clamped. New: the Ctrl+[
    rail and the drawer at 768px and below.
  - `SectionLinks` gains a `Tiles` parameter and renders its own `<nav>`.
  - Text (`ZauberText`): `layout_sectionsFailed` reads "The sections could not be shown"; `layout_navigationWidthHint`
    is reworded; `layout_toggleNavigation` is removed. New keys: `layout_brandName`, `layout_brandLink`,
    `layout_skipToContent`, `layout_sidebarLabel`, `layout_showNavigation`, `layout_openNavigation`,
    `layout_closeNavigation`.
  - Warning and info toasts are drawn as success and error already were: the raised surface, on-tint text and a
    semantic icon (they were white on the amber and on the accent fill). The version list's and the comparison's
    status badges are the tint with its on-tint text.

### UI redesign P2 — trees and the account menu, part 2 (R2.5–R2.8, R2.10, R2.14, R2.15, `Docs/ui-ux/ROADMAP.md`)

The plan's decisions for this part are RV-82–RV-99 in `Docs/ui-ux/ROADMAP.md`; its findings (ZA-651, ZA-702–ZA-705,
ZA-715–ZA-751) are in `.audit/history.md`.

- **R2.5**: the mock-ups' tree states: a draft in italics, a lock for a protected page, a skeleton while a level
  loads, "Show N more" as text, an empty state that runs its group's Create, 44px rows at 768px and below.
- **R2.6**: each node's "…" and "+", menus in parts (`ContextMenuGroup`) with separators, Shift+F10 and the Menu key.
- **R2.7**: Publish and Unpublish from the content tree.
- **R2.8**: an amber dot on a page that has unsaved changes.
- **R2.14**: the Users tree is one Roles group, each role with its own icon.
- **R2.15**: the nav-group actions for Users (Create role) and Settings (Create language, Create dictionary item).
- **R2.10**: the account menu (Your account, Sign out) and Your account in the side-panel shell.
- **The integrated review** (ZA-717–ZA-730, ZA-733–ZA-737) and the lead's fixes (ZA-731, ZA-732, ZA-738).
- **Release notes (D18):**
  - Tree nodes have "…" and "+" buttons; menus come in parts with separators; Shift+F10 or the Menu key opens a
    node's menu.
  - New `ContextMenuGroup Group` member, with a default, on `ITreeContextMenu` and `ISectionNavGroupAction`: a site's
    existing items show as General, before the destructive ones.
  - Publish and Unpublish from the content tree. From the tree or a page's Actions menu they refuse a page with a
    required property that has no value (one added to the type after the page was saved), as the editor does
    (ZA-720).
  - Users tree: one Roles group with each role's own icon. A role on an existing site has no icon, and shows
    `shield_person` until one is chosen.
  - Create language and Create dictionary item open their page's Create panel.
  - Content tree: no status dots, drafts in italics, a lock for protected pages, an amber dot for unsaved changes.
  - New public types (in the `PublicApiTests` snapshot): `ContextMenuGroup`, `PublishContentContextMenu`,
    `UnpublishContentContextMenu`, `CreateDictionaryItemContextMenu`, `CreateRoleNavMenu`, `CreateLanguageNavMenu`,
    `CreateDictionaryItemNavMenu`, `SectionNavGroupActions`, `SectionSidebarHead`, `TreeEmptyState`,
    `TreeNodeActions`. New optional parameter `EmptyContent` on `ContentTree`, `MediaTree` and `ContentTypeTree`.
    `UsersTree` is no longer used (it is kept).
  - `TreeEmptyState`'s button runs its group's Create actions (`GroupAlias`) as the caption's or header's "+" does, a
    site's own included; with several (Media, Structure) it opens a menu of them (ZA-724).
  - **Breaking (v5):** menu labels changed ("Copy…", "Move…", "Sort children…", "Culture and hostnames…", "Move to
    recycle bin" on media). Text keys removed: `contextMenus_cultureAndDomains`, `contextMenus_culture`,
    `contextMenus_createLanguage`, `layout_logout`; `sections_usersGroup` reads "Roles" and `trees_pageUnpublished`
    ", draft". The CSS classes `zauber-tree-restricted` and `zauber-tree-load-more-icon` are gone. `SectionTrees`'
    public injected properties (`ModalService`, `ContextMenuService`, `NotificationService`, `Logger`) are gone.
  - The account menu reads "Your account" and "Sign out" ("Sign out" replaces "Logout"). At 768px and below it starts
    with the appearance item, and the header hides its own toggle.
  - The appearance button is named by the theme it switches to ("Switch to dark theme", "Switch to light theme"), and
    the avatar button by the user's initials ("AA, your account menu").
  - The header's appearance control is our `IconButton` (class `zauber-appearance-toggle`), no longer Radzen's
    `RadzenAppearanceToggle`, and it has no `aria-pressed`: a site that styled Radzen's toggle button
    (`.rz-toggle-button`) in the header loses that (ZA-730).
  - Your account opens in the side-panel shell: the name as its sub line, the forms on cards, Close in the footer. Save
    language is outlined, and off with its reason until another language is picked. The panel sets its own sub line,
    so a plugin that opens `CurrentUserPanel` need not pass one (ZA-736). New: `BlazoredModalInstance.SetSubtitle`.
  - `UserProfile` has a `Narrow` parameter, which `SectionLayout` gives it (ZA-735).
  - A plugin section's nav group whose every nav item the user may not use is no longer counted by the sidebar's
    header (ZA-723); a plugin's head action that throws shows in the navigation's error box, not the page's (ZA-721).
  - Admin pages no longer use Blazor's enhanced navigation; a link clicked while the admin is still starting waits for
    it (ZA-732).
  - A sitemap file that is open for a download no longer stops its update until the next run (Windows; ZA-731).
  - Side panels take the focus, Tab and Escape as soon as they are drawn: an Escape pressed right after a panel
    opens (on a slow connection, or from a menu) closes it, and a panel opened while the admin is still loading
    no longer loses its focus handling or gives the focus back to the page instead of to what opened it
    (ZA-740).
  - At 768px and below every button in a page's or side panel's footer (`AdminFooterActions`) is a 44px touch
    target; a plugin page that uses `AdminFooterActions` gets it too (ZA-742).
  - Action-menu rows are 32px on a desktop and 44px at 768px and below, 10px in from their sides: a tree's "…" menu,
    the sidebar's head and caption menus and the account menu, with a plugin's `ITreeContextMenu` and
    `ISectionNavGroupAction` items (ZA-743, ZA-750).
  - Your account's cards have the designed spacing around their fields and buttons (ZA-744).
  - A side panel's close button is drawn as Back is: the secondary text colour, an 18px icon, the standard focus ring
    (ZA-745).
  - An outlined (secondary) button's edge is the control-border colour, 3:1 or more in both themes (it was 1.25:1 in
    light and 1.7:1 in dark), and its text is the body text colour; a plugin's Base + Outlined buttons change with
    it. A site's own rule on `.rz-button.rz-variant-outlined.rz-base` now needs `.rz-shade-default` too to win
    (ZA-746, ZA-749).
  - Radzen's confirms (`DialogService.Confirm`, a plugin's too) draw Cancel as a secondary button, and both buttons
    are 44px targets at 768px and below (ZA-748).
  - The admin's own keys work as soon as a page is drawn: the Menu key and Shift+F10 on a tree, the arrow keys on the
    account and Actions buttons, and Enter in a Reorder sort order box no longer do nothing (or save the content
    type) when pressed before the page has fully loaded, and a menu opened that early opens below its button, not in
    the window's corner (ZA-747).
  - The Image Cropper's arrow and +/- keys no longer scroll the page, and Escape on a crop's area no longer closes
    the side panel it is in, when pressed before the editor has fully loaded (ZA-751).

### UI redesign P3a — the content workspace's header band, cards and property rows (R3.4 in part, R3.5, `Docs/ui-ux/ROADMAP.md`)

The plan's decisions for this part are RV-100–RV-106 in `Docs/ui-ux/ROADMAP.md`; its finding (ZA-752) is in
`.audit/history.md`.

- **R3.4** (in part): the content page is the workspace of the one editor surface: the header band (Back, the type's
  icon, the name, the status, Content | Info, Actions) with the content type's tabs inside it, the canvas under it.
  Loading (`c02-b`) and not found in place (`c02-c`) follow in P3's second wave, with the states kit (R3.3).
- **R3.5**: one card per content type tab; `EditorRow` is the property row.
- **Release notes (D18):**
  - The content page has a header band: Back (to the parent page, or to the Content section's start), the type's
    icon, the name in the display size (a long name ends in an ellipsis; its tooltip is the whole name), the status as
    a badge (Published; Published, with changes; Not published) and "Unsaved changes" while there are edits, Content |
    Info as a select bar (radios, no longer tabs) and Actions. The content type's tabs are in the band, and each tab's
    properties are on a card under it. "Last updated" is no longer under the page's name (Info has it). The page no
    longer scrolls as a whole: the band stays and the canvas under it scrolls.
  - A content page's property rows show the property's name, a star when it is required, and its description; the
    alias is no longer shown there (the content type page has it).
  - `EditorRow` (public) is the property row: a 240px label column, the editor, the row's actions, a hairline between
    rows; the label goes above the editor in a row narrower than 700px and at 768px and below. `FullWidth` now shows
    the label above the editor (it hid it). `LeftColumnSize`, `CentreColumnSize` and `RightColumnSize` are
    `[Obsolete]` and ignored. A plugin page's `EditorRow`s change with it. The CSS classes `zauber-editor-row` and
    `zauber-editor-row-column` are gone (`zauber-prop-row`, `zauber-prop`, `zauber-prop-label`, `zauber-prop-editor`,
    `zauber-prop-actions`). The row's outer element is a size container
    (`container-type: inline-size`): it takes the width of where it sits, so a row placed where its width comes from
    its content (a horizontal stack, an inline-flex item) needs a width of its own.
  - `PropertyInfo` has a `Required` parameter: a star after the name, and ", required" for screen readers.
  - Text: `content_workspaceViews` reads "Workspace view"; new keys `content_backTo`, `content_unsavedChanges`,
    `content_typeTabs`, `shared_requiredSuffix`.
  - A block list's insert point no longer grows when hovered or focused, and its add button is 24px: it reached over
    the rows beside it (ZA-752).
### UI redesign P3 — the states kit and our confirm (R3.3, R3.9's component, `Docs/ui-ux/ROADMAP.md`)

The plan's decisions for this part are RV-110–RV-116 in `Docs/ui-ux/ROADMAP.md`; its finding (ZA-770) is in
`.audit/history.md`. How to use the parts: [AdminUI.md](AdminUI.md) "Loading, empty and failed regions" and
"Dialogs, confirms, notifications".

- **R3.3**: the states kit in `ZauberCMS.Components/Shared`: `AdminLoadRegion` (the skeleton after 300 ms, the
  inline error with Retry, "{0} loaded." for screen readers), `AdminLoadError`, `AdminEmptyState` and
  `AdminStateButton` (busy and success on the button that was pressed); `AdminFooterActions`' Save is one.
- **R3.9** (the component; the leave prompt comes with the workspace): `DialogService.ConfirmAsync` and
  `AdminConfirm`, our confirm, first used by the tree's Move to recycle bin.
- **Release notes (D18):**
  - New public types (in the `PublicApiTests` snapshot): `AdminConfirm`, `AdminConfirmExtensions`
    (`DialogService.ConfirmAsync`), `AdminConfirmOptions`, `AdminConfirmTone`, `AdminEmptyState`, `AdminLoadError`,
    `AdminLoadRegion`, `AdminStateButton`. A plugin page can use them as the admin's own screens do.
  - `AdminFooterActions`: its Save has no icon, and shows "Saving…" while its `Save` runs (aria-busy, never
    disabled, so the keyboard focus stays on it), with Cancel disabled. New optional parameter `SaveAsync`
    (`Func<Task<bool>>`): true shows "Saved" for 2 s. A plugin page's footer changes with it; `IsBusy` now shows the
    busy face instead of Radzen's disabled spinner.
  - The tree's Move to recycle bin asks "Move '{page}' to the recycle bin?" with "You can restore it from the
    recycle bin.", Cancel and "Move to recycle bin" (it was "Move this content to the recycle bin?" with Yes and No);
    the focus starts on Cancel and Escape cancels.
  - **Breaking (v5):** text keys removed: `contextMenus_moveContentToRecycleBinConfirm`,
    `contextMenus_moveContentWithChildrenToRecycleBinConfirm` (a site's translation of them is no longer read).
  - New tokens `--zauber-motion-spin`, `--zauber-size-dialog`, `--zauber-size-icon-lg`; new text keys
    `general_saving`, `general_saved`, `general_retry`, `shared_loadFailed`, `shared_loaded`,
    `content_moveToRecycleBinDetail`.
### UI redesign P3 — one toast helper (R3.2, `Docs/ui-ux/ROADMAP.md`)

The plan's decisions for this part are RV-120–RV-124 in `Docs/ui-ux/ROADMAP.md`; its findings ZA-780 and ZA-782 are
in `.audit/history.md`, ZA-781 (toast wording) and ZA-783 in `.audit/report.md`.

- **R3.2**: one toast helper, `AdminToast`, and its host, `AdminToastHost`, as `screens-05-12/s12-a`, `s12-e`, `s12-f`.
- **Release notes (D18):**
  - Toasts sit bottom right (bottom centre at 768px and below), above a page's or side panel's footer, the newest
    nearest the corner: an icon, a title, at most one sentence and Close. Success and info toasts close after six
    seconds and wait while the pointer is over the toasts or the focus is in them; warnings and errors stay until
    closed (every toast closed after four seconds before). The same toast again takes the open one's place and is
    announced again (Radzen kept only the first of two equal messages).
  - A plugin's `NotificationService.Notify` (and `NotificationServiceExtensions`) is shown the same way, by the same
    rule: its `Duration` no longer applies. `SummaryContent` and `DetailContent` still show; `Click`, `CloseOnClick`
    and `ShowProgress` do nothing (Close is the only action).
  - `SectionLayout` no longer renders `<RadzenComponents />`: it renders `RadzenDialog`, `AdminContextMenu`,
    `RadzenTooltip`, `RadzenChartTooltip` and `AdminToastHost`. An admin circuit that ends with a context menu open no
    longer logs "Unhandled exception in circuit … JSDisconnectedException" (Radzen's `RadzenContextMenu` closes its
    menus through JavaScript when disposed; `AdminContextMenu` lets a closed browser go, ZA-782). Radzen's `RadzenNotification` is not on admin pages;
    a plugin page that renders its own would show each message twice.
  - New public types (in the `PublicApiTests` snapshot): `AdminToast` (`ZauberCMS.Core.Extensions`: `ToastSuccess`,
    `ToastInfo`, `ToastWarning`, `ToastError`, `Toast`, `ToastMessages`, `ToastNotSaved`, `ToastResult`) and the
    components `AdminToastHost` and `AdminContextMenu`. New overload `ValidateService<T>.CanSave(item, validation, bool notify)`.
  - A save refused for problems the form shows (under its fields and in its summary) no longer shows the "Not saved"
    notification: it is kept for reasons the form does not show, or a save that failed with nothing said at all. The
    content page keeps it until its rebuild (R3.8); a plugin form that calls `CanSave(item, validation)` keeps it too,
    and passes `notify: false` for the new behaviour.
  - Culture and hostnames says "The page's language was saved; the domains with a message were not." in its summary,
    no longer in a toast.
  - The tree's Move to recycle bin says "Moved to the recycle bin" and a permanent delete "'…' deleted" (both said
    "Success"). Emptying an empty content recycle bin says "The recycle bin is empty" (it said "Recycle bin emptied",
    ZA-780).
  - A delete in Languages or Dictionary that fails shows a toast per reason, and one that fails without a reason
    says "Action failed".
  - New token `--zauber-z-toast` (Radzen's notification layer, 1002). The theme's `.rz-notification` and
    `.rz-notification-content` rules are gone.
  - **Breaking (v5):** text keys removed: `contextMenus_recycleBinEmpty`, `contextMenus_noItemsToDelete`. New key
    `layout_notifications`.

### UI redesign P3 — the content workspace's states, footer and Ctrl S (R3.4, R3.6, R3.7, R3.9, R3.21, `Docs/ui-ux/ROADMAP.md`)

The plan's decisions for this part are RV-160–RV-166 in `Docs/ui-ux/ROADMAP.md`; its findings (ZA-820–ZA-822) are
in `.audit/history.md`. How it works: [AdminUI.md](AdminUI.md) "The content and content-type workspaces", "Loading,
empty and failed regions", "Unsaved changes" and the footer under "Typography and page layout".

- **R3.4**: a content page loads with its header band (Back) and the skeleton, and an address with no page says
  "Content not found" in place, with Go to Content (`AdminPageState`).
- **R3.6** (in part), **R3.21**: the footer's breadcrumb, Save, and Save and publish with its ▾ (Clear changes with a
  saved draft, Unpublish when published), opening upward. Save and preview and Publish with descendants follow.
- **R3.7**: Ctrl S saves in every workspace page, through its footer.
- **R3.9**: leaving with unsaved changes asks with our confirm.
- **Release notes (D18):**
  - An address under `/admin/content/updatecontent/` with no page now shows "Content not found" in place, at that
    address; it used to show an error toast and go to the Content section's start.
  - `AdminFooterActions` on a page (not in a side panel) with a Save shows "Ctrl S to save" and Ctrl S (⌘ S) presses
    that Save; a plugin page's footer gets both. New optional parameter `SaveShortcut`: `true` for a footer whose
    Save is in its content (mark that button `data-zauber-save`), `false` to leave Ctrl S and the hint out. The type, role and user editors' Save is the footer's own now
    (`SaveSubmitsForm`), so it has no icon, as every footer Save.
  - The unsaved-changes prompt (`IUnsavedChangesPrompt`'s default, every editor and panel) is our confirm: "Keep
    editing" (focused) and a red "Discard", where it was Radzen's with "Stay" and "Discard changes". A site's own
    `IUnsavedChangesPrompt` is untouched.
  - The content editor's footer: Save is the secondary button and Save and publish has a ▾ menu of our own
    (`zauber-publish-menu`), not Radzen's split button; Clear changes moved into it; Save and publish shows
    "Publishing…" and "Published". A refused save no longer leaves the status saying what is not stored (ZA-820).
  - New public type `AdminPageState`, and `AdminLoadRegion.SkeletonChanged` (in the `PublicApiTests` snapshot).
  - **Breaking (v5):** text keys removed: `shared_stay`, `shared_discardChanges`; `content_saveOptions` is now
    `content_publishOptions` ("More publishing options"). A site's translation of the old keys is no longer read.
  - New text keys `content_notFoundTitle`, `content_notFoundText`, `content_goToContent`, `content_publishing`,
    `content_publishOptions`, `shared_saveShortcutKeys`, `shared_saveShortcutHint`, `shared_keepEditing`,
    `shared_discard`.
### UI redesign P3 — the recycle bin's link and pages (R3.22, R3.16's C14 and C15, `Docs/ui-ux/ROADMAP.md`)

The plan's decisions for this part are RV-200–RV-207 in `Docs/ui-ux/ROADMAP.md`; its findings ZA-783 and ZA-870 are
in `.audit/history.md`, ZA-871 in `.audit/report.md`. How a plugin's items reach a bin: [AdminUI.md](AdminUI.md)
"Recycle bins".

- **R3.22**: the recycle bin is a page, `/admin/content/recyclebin` and `/admin/media/recyclebin`, opened from a link
  pinned to the foot of the Content and Media sidebars with a count; the bins are no longer trees in the sidebar.
- **C14, C15**: the recycled-item notice and Restore to a chosen place as the mock-ups draw them; Delete in a bin asks
  with our confirm.
- **Release notes (D18):**
  - The recycle bins moved out of the sidebar's trees to their own pages, each in its section (the section's access
    applies). A plugin's `ITreeContextMenu` for `RecycleBinTree` or `MediaRecycleBinTree` keeps working: its items show
    in each row's "…" on the bin page, given the item as the tree gave it (a `TreeBranch` in the content bin, the
    `Media` in the media bin), and an item for the bin's top-level node (`TreeStub` with `RecycleBinRootId` or
    `MediaRecycleBinRootId`) shows in the page header's "Actions" menu.
  - **Obsolete:** `RecycleBinTree` and `MediaRecycleBinTree` (`[Obsolete]`; they go in a later major version). They no
    longer implement `ISectionNav`, so they are not in the sidebar; a site that placed one itself still can.
  - `DeleteAllContentContextMenu` and `EmptyMediaRecycleBinContextMenu` set `ShowInActionsMenu` to false (the bin page
    has Empty recycle bin as a button). Empty recycle bin asks "Empty recycle bin?" with a red "Empty recycle bin"; a
    bin's Delete asks "Delete '…'?" with what goes and a red Delete (it was Yes and No, and media's item was "Delete
    permanently").
  - Every `AdminBox` card has its 1px divider edge, as the mock-ups draw it (ZA-870: Radzen drew none on a filled
    card). A plugin page's boxes get it too.
  - `RecycledItemNotice` is the warning notice with the bin's icon and Restore inside it (a polite status), and
    Restore to a chosen place shows the places in a box, the names in bold, and Restore for its button.
  - New public types (in the `PublicApiTests` snapshot): `ContentRecycleBin`, `MediaRecycleBin` (the pages),
    `RecycleBinList`, `RecycleBinLink`. New constants `Urls.AdminContentRecycleBin`, `Urls.AdminMediaRecycleBin`.
  - **Breaking (v5):** text keys removed: `contextMenus_deleteAll`, `contextMenus_deletePermanently`,
    `contextMenus_deleteItem` (a site's translation of them is no longer read); `contextMenus_deletePermanentlyConfirm`
    reworded. New keys `contextMenus_deletePermanentlyTitle`, `contextMenus_deletePermanentlyConfirmWithChildren`,
    `contextMenus_emptyRecycleBinTitle`, `layout_recycleBinItems_one`/`_other`, `shared_pagerNavigation`,
    `shared_pagerNext`, `shared_pagerPrevious`, `shared_pagerRange`, `shared_recycleBinEmptyContentHelp`,
    `shared_recycleBinEmptyMediaHelp`, `shared_recycleBinExpand`, `shared_restorePlaces`.

### UI redesign P3n — validation, Save and preview, Publish with descendants (R3.8, R3.6, R3.12, R3.13, `Docs/ui-ux/ROADMAP.md`)

The decisions are RV-225–RV-229 in `Docs/ui-ux/ROADMAP.md`; the findings (ZA-900–ZA-902) are in `.audit/history.md`
and `.audit/report.md`. How it works: [AdminUI.md](AdminUI.md) "Validation next to the field", "Dialogs, confirms,
notifications" and the content workspace's footer.

- **R3.8**: a content page's refused save shows a summary over the cards ("Fix N problems before publishing", or
  "… before this page can be saved"), each problem its field's label as a link to the field, then its message; the
  focus goes to the first field in error. No toast for it.
- **R3.6**: a Save and publish under a page that isn't published is refused (P3j's rule) and says why in the "Not
  saved" toast.
- **R3.12**: Save and preview in the content footer (Ctrl Shift P) saves, then shows the draft in the page's preview
  tab.
- **R3.13**: Publish with descendants… in the Save and publish menu, on every saved page: a confirm with "Include
  unpublished pages", then its progress and a summary.
- **Release notes (D18):**
  - The content editor and its block panels show no "Not saved" toast for a save refused for field problems: the
    summary and the fields say it. A refusal they cannot show (a page above not published, a site's save hook) is the
    "Not saved" toast with its reason. A published page's toast says "'{0}' published", an unpublished one's
    "'{0}' unpublished".
  - The Save and publish ▾ is on every saved page now (its first item is Publish with descendants…).
  - `FormErrorSummary` draws the danger notice's icon; new optional parameters `Fields`, `Title` and `FieldChosen`
    list each problem as a link to its field. `FieldMessage` tells the form's validation the input it is under.
  - `AdminConfirmOptions` gains `Body`, `RunAsync`, `RunningTitle`, `BusyText` and `ProgressLabel`: a confirm that
    stays open for the progress and the result of what it starts. New public types `AdminConfirmProgress`,
    `AdminConfirmResult`, `FormErrorSummaryField`, and the components `PublishDescendantsQuestion` and
    `PublishDescendantsSummary` (in the `PublicApiTests` snapshot).
  - New tokens `size-dialog-wide` (480px) and `size-dialog-summary` (560px).
  - A field message's icon and text are 6px apart and 6px under the field (`space-icon-gap`); a property editor whose
    control marks itself (`aria-invalid`) has no danger line beside it.
  - New text keys `content_fixProblems_*`, `content_fixProblemsSave_*`, `content_problemOnTab`,
    `content_itemPublished`, `content_itemUnpublished`, `content_saveAndPreview`, `content_saveAndPreviewTooltip`,
    `content_saveAndPreviewKeys`, `content_publishWithDescendants`, `content_publishDescendants*` and
    `shared_problemItem`.
### UI redesign P3 — the content flows (R3.16, `Docs/ui-ux/ROADMAP.md`)

The plan's decisions for this part are RV-170–RV-177 in `Docs/ui-ux/ROADMAP.md`; its findings ZA-840, ZA-843, ZA-844
and ZA-841 (in part) are in `.audit/history.md`, ZA-841's rest and ZA-842 in `.audit/report.md`. Restore and Delete
permanently (C14, C15) come with the recycle bin pages (R3.22).

- **R3.16**: Create, Copy, Move, Sort children, Public access and Culture and hostnames as side panels, and the list
  view, as `workspace/c08`–`c12` and `screens-05-12/s09-*`.
- **Release notes (D18):**
  - Create content is a side panel of the content types allowed where the page goes (its icon, name and
    description), from the tree's Create and "+", the section's Create, the empty tree's action, the dashboard's
    Create content and the list view's Create; with one type allowed the editor opens at once. A new page's editor
    opens at `/admin/content/createcontent/{parentId}?contentType={typeId}` (`?contentType=` at the top level); the
    address without a type still lists the types.
  - Copy and Move choose a place in a tree where the places that can't take the page are greyed out: the page and the
    pages below it, a page whose type doesn't allow the page's type, and the top level for a type not allowed there.
    Move no longer moves when "Move to root" is pressed: the top level is chosen, then Move pressed. Copy offers the
    top level too. Copy's Include descendants is a checkbox. A root page copied under another page is no longer a root
    page itself (ZA-844). The panel copies or moves and says "'…' copied" or "'…' moved" (it said "Content
    copied", "Content moved").
  - Create, Copy, Move and Public access are offered on every saved page, not only on published ones; Public access
    no longer needs the page to have a view.
  - Sort children opens its panel with any number of children: with none it says "There are no children" (a toast
    said "Hmmmm"); the root's Sort content opens it with one root page too. The rows show the date each page was
    created. Media's Sort children is unchanged.
  - Public access lists the roles as checkboxes (a pick list before); on a page whose access is set on a page above
    it, the panel says so and shows the roles, with nothing to save.
  - Culture and hostnames has that title on every page (it said "Culture: …" or "Culture and domains: …"); a stored
    domain's Delete asks with the admin's confirm and a red Delete.
  - The list view: the page's name in the workspace's header with Actions, Edit and "Create <type>"; one "Filter by
    name" over the list (the column filter pop-ups are gone); 20 pages a page with a pager, and at 768px and below a
    stacked list with "Show N more"; a row's "…" holds Move to recycle bin, asked first as the tree asks. Its "Last
    updated …" line under the name is gone.
  - Every card (`.rz-card.zauber-box`) has its 1px hairline (ZA-840).
  - New: `DataGridContentParameters.SearchTerm` (pages whose name contains it, matched as text);
    `CopyContentParameters.CopyToTopLevel` (the copy at the top level); `ContentTree`'s
    `Selectable` and `AriaDescribedBy` and `BaseTree`'s `AriaDescribedBy` parameters; `SortRows`' `RowColumns`;
    `SortChilden`'s `ParentName` and `EmptyText`; `ContentEditor`'s `ContentTypeId`; `TreeExtensions.TreeItemOffAttribute`.
    New public types (in the `PublicApiTests` snapshot): the components `ContentPlacePicker` and `CreateContentPanel`.
  - **Breaking (v5):** `CopyContentContextMenu`, `MoveContentContextMenu`, `RestrictAccessContextMenu`,
    `CreateContentContextMenu` and `CreateContentNavMenu` take other constructor arguments (discovery builds them);
    the `MoveContent` and `CopyContent` panels move and copy themselves and close with the result (`MoveContent.ParentId`
    is obsolete and not read); `ContentListView.RefreshPage` is obsolete and not read. Text keys removed:
    `content_lastUpdatedWhen`, `content_moveNamedToRecycleBin`, `content_moveToRecycleBin`,
    `content_moveWithChildrenToRecycleBinConfirm`, `content_publicationStatus`, `content_rolesLabel`,
    `content_selectedRolesLabel`, `content_deleteDomainConfirm`, `contextMenus_contentCopied`,
    `contextMenus_contentMoved`, `contextMenus_contentTypeNotAllowedAtRoot`, `contextMenus_copyContent`,
    `contextMenus_onlyOneRootContent`, `contextMenus_sorry`, `contextMenus_sortRootItems`,
    `contextMenus_cultureAndDomainsOf`, `contextMenus_cultureOf`.

### UI redesign P3o — Unpublish takes the stored page off the site (ZA-902, `Docs/ui-ux/ROADMAP.md`)

The decision is RV-235 in `Docs/ui-ux/ROADMAP.md`; the finding (ZA-902) is in `.audit/history.md`. How it works:
[Services.md](Services.md) "Unpublishing" and [AdminUI.md](AdminUI.md) on the tree's Publish and Unpublish.

- **Release notes (D18):**
  - Unpublish no longer saves the editor's edits or validates: the content page's ▾ Unpublish and the tree's take the
    stored page off the site, as Umbraco's do, with no field validation (a page with an empty required field can be
    unpublished); unsaved edits stay in the editor, still unsaved. A saved draft over the page stays a draft (it used
    to become the page's values), and no version is made. A site's `IBeforeEntitySave<Content>` hook still runs and
    can refuse it.
  - Its audit row says "… Unpublished …" (it was "… Updated …"); new `AuditExtensions.AuditAction.Unpublish`.
  - New `IContentPublishingService.UnpublishContentAsync` and `UnpublishContentParameters` (in the `PublicApiTests`
    snapshot): a site that replaced `IContentPublishingService` (new in v5) implements it. `ContentPublishingService`
    takes `ICacheService` and `ICurrentUserAccessor` too, and `UnpublishContentContextMenu` takes
    `IContentPublishingService` in place of `IContentService` and `ValidateService<Content>`.

## Open questions for the owner

- Answered: SVG uploads (D6), sanitiser policy (D7), Phase 6 design (D13–D16), ZA-044 hotfix (D17), v5 (D18), installer (D19–D23),
  the Phase 11 audit's two (2026-11-27): antiforgery attributes, register the view features (D60); background
  jobs, a `Zauber:Jobs` setting (D61).
- Closed 2026-11-27 (the owner asked for nothing to be left parked):
  - From Phase 7, kept as built unless the owner says otherwise: the installer does not restart the site; an Admin
    Email Address is promoted by a social login or by setting the password from an emailed link, not by an opened
    confirmation link; starter content ships in the template only; `IMembershipService.RegisterUserAsync` does not
    check `AllowRegistration` (the built-in page and the external sign-in do, so a site's own form keeps working, as
    Umbraco's member service does not check either).
  - Answered: the installer keeps writing `appsettings.json` (D40); its pages stay fixed (D39, ZA-151 declined).
- From the Phase 10i audit (2026-11-28), proposals for the owner (full text in `.audit/report.md`):
  - **ZP-021** an Actions menu on the content and media pages with the tree's context-menu items (as Umbraco's
    workspace "Actions"): answered (owner, 2026-11-28, "build it Umbraco-style"), built in Phase 10o (D220–D224).
  - ZP-020 (an image cropper, crops as data; from Phase 10i): answered (owner, 2026-11-28, build it Umbraco-style),
    built in Phase 10q (D240–D244).
  - ZP-022, ZP-024, ZP-026 (panel titles, page titles, a full picker) were built in Phase 10m (D207–D209), ZP-023
    (validation by the field) in Phase 10p (D230–D234), ZP-025 (block labels) in Phase 10n (D212–D215).
- From Phase 10m, proposals for the owner: ZP-040 (the unsaved-changes question in the other editors); ZP-041
  (dictionary keys looked up in any case) was built in Phase 10u (D280), delegated to Umbraco parity.
