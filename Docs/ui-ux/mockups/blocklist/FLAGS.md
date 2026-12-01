# Block list editor: flags, scope and decisions

> **Status (30 Nov 2026 review):** every flag here now has a decision in [ROADMAP.md](../../ROADMAP.md) → "Decision register". Where this file says "awaiting Lee" or "recommend", the register wins.

Batch: block list editor (SCREENS.md D01–D16). Built on Stage 1 tokens, the free Radzen.Blazor 13.4.0 Standard theme and today's ZauberCMS block list (`BLOCKLIST-CURRENT.md`).

## 1. Recommendation: side panels, stacked (one model only)

Every block opens in a side panel. Panels for nested blocks stack on top. Nothing is edited inline. The list shows compact rows that expand to a preview or a nested summary.

Why:
1. **It's what ZauberCMS already does.** Each panel is a child `ContentEditScope`: Done commits to the level above, Cancel rolls back everything under it, and nothing is stored until the page is saved. Inline editing would need a new scope model across 20 levels.
2. **Depth.** Inline nesting indents every level. By level 3 the editor column at 1440 is under 500px and the 240px label grid breaks. A panel gives every block the full width.
3. **Focus and a11y.** One panel is one modal dialog with a title, focus trap and return point; the breadcrumb and level chip say where you are.
4. **Errors.** The error summary link opens the exact panel stack at the field, at any depth.
5. **Mobile.** The panel becomes a full-screen sheet with the same breadcrumb. Inline nesting at 390 isn't usable.

What we take from inline: collapse/expand, previews and nested summaries in the list. The cost: a panel hides the page; peeks, breadcrumb and the "block 2 of 2 in …" subtitle offset that.

Stack rules: every panel, block or catalogue, has the one width, min(1200px, window − 64px) (Lee, 1 Dec 2026; Umbraco's large sidebar). Each parent sits 64px further left (Umbraco's stacked sidebars) and its edge shows as a 64px peek (level number and name), up to 3, only those that fit the window; deeper levels fold into the breadcrumb's "…" menu. Back, a peek or a breadcrumb link goes up and **keeps** changes. Cancel discards this level and everything under it. Close (×) closes the whole stack and asks "Keep changes from N panels?" when anything changed.

## 2. Backend scope (magenta B# marker on mock-ups)

**Lee's calls (30 Nov 16:43):**
- B1: DEFERRED. Drawn only in the labelled variants `bl-01x-list-deferred-clipboard`, `bl-02x-catalogue-deferred-clipboard`, `bl-06-clipboard-paste-deferred` and `bl-09x-empty-deferred-clipboard` (all four in `html-deferred/` and `png-deferred/`). The main states have no Copy, Clipboard or Paste.
- B2: approved for P4, as a separate row per block.
- B3 and B4: approved.
- B5: phased. Opened blocks first; the whole tree later.
- B6 (block grid): OUT.
- Depth stays at 20. On a mock-up, the pill reads "B# ✓" when the scope is approved and "B1 deferred" for B1.

| # | Feature | Where drawn | Backend needed |
|---|---|---|---|
| B1 | Clipboard: copy a block with everything nested in it; paste into any list at any level that allows the type; kept per user for 7 days | Row Copy icon (01, 00b), catalogue Clipboard tab (02, 06), Paste on the empty state (09) | Per-user clipboard storage; subtree clone with new ids; allowed-type check on paste |
| B2 | Block settings: a second element type per block | Row Settings icon, Settings tab in the panel (03, 05) | Data model change: a settings Content row per block, saved, versioned, copied and deleted with the tree |
| B3 | Catalogue config per block type: groups, cover (no panel size: one width for every panel, Lee 1 Dec 2026) | Group headings in the catalogue (02) | New fields on the block list settings model and its settings form (F10/D16) |
| B4 | Min/max per list; enforced allowed types | "6 of 8 blocks" bar (01), Related links "2 of 3" (04, 11), List full, Type not allowed (00b), "needs at least 1" (09) | Settings fields plus server validation on save. Small |
| B5 | Validation bubbling from any depth, including blocks never opened in this session | Error summary path, row "1 error", tab badge and save bar link (07, 00b) | Server-side validation of the whole block tree on save, returning the block-id path to each error |
| B6 | Block grid layouts (areas, column spans) | Not drawn | A different editor; listed so it isn't lost |

Without B5, the drawn bubbling still works for blocks opened in this session (client scope), which is a fair first step.

## 3. Radzen flags

| Need | Radzen 13.4.0 | Plan |
|---|---|---|
| Side panel stack | No stacked side-panel component (`DialogService.OpenSideAsync` is single) | Keep Blazored.Modal `OpenSidePanel` (exists). Restyle with `.zp*` classes; add peek strips and breadcrumb in our panel shell (K04) |
| Panel tabs (Content / Settings) | `RadzenTabs` | Use it; restyle as Stage 1 tabs |
| Drag to reorder | No sortable list in Radzen | Keep today's HTML5 drag in `BlockListItem` / `BlockListDropZone`; restyle (ghost, dashed slot) |
| Keyboard reorder | None | New: handle button with Space/arrow/Esc in our component; live region exists |
| Catalogue cards and search | No card picker | Plain markup plus `RadzenTextBox`; arrow-key grid in our component |
| Delete confirm | `DialogService.Confirm` | Exists; restyle and set focus on Cancel |
| Published switch, Align segmented control | `RadzenSwitch`, `RadzenSelectBar` | Use them |
| Row ⋮ menu | `RadzenContextMenu` / `RadzenSplitButton` don't fit a row icon well | Small menu component (shared with the tree's context menu) |
| Tree | Not used here | — |

## 4. Weak spots (self-critique)

- **Mobile labels truncate.** At 390 a long summary ("FAQ section · 4 questions · 3 links") ellipsises. Labels stay whole on the sample, but a 40-character label will cut.
- **Mobile row menu is drawn open** in `bl-12-mobile-390-row-menu` as a bottom sheet: Settings (B2), Move up, Move down, Move to position… and Delete. There's no Copy (B1 deferred). Edit is the row tap.
- **On mobile, expand/collapse is hidden** and containers always show their nested summary; long FAQ sections make long rows. Needs a check with real content.
- **Peeks cap at 3.** Level 7 of 20 shows 3 peeks plus "…" in the breadcrumb; it's the right call for width, but untested with users.
- **Empty labels.** Fallback is "type + position" in italics (e.g. "Link card 2"). Umbraco shows an icon only. Ours is better, still not great: authors should be nudged to set a label template.
- **Drag has no Umbraco reference** (headless capture gap) and the drawn ghost is a static picture of a live interaction.
- **The schematic catalogue previews** are generic. Real cover images (today's ListContentTypes) will look busier; the card keeps a fixed 4:3 frame for that.
- **Contrast scan is automatic** (computed text colour against the nearest opaque background). It skips text on images, disabled controls and previews; those were checked by eye.

## 5. Decisions for Dev

1. **Footer wording (decided, Lee 16:43: Done everywhere):** rename the block footer's Save to **Done** (it only commits to the level above; "Save" suggests storing). Keep Cancel and Published.
2. **Back keeps changes (decided, Lee 16:43: as drawn; P4 backend):** going up by Back, peek or breadcrumb commits the level (same as Done), even when it has errors; errors bubble. **Today `CanSave` blocks the commit:** the only path that commits a level is the block editor’s Save, which stops on `ValidateService.CanSave` (`ContentEditor.razor` L910–913), so the panel stays open and nothing reaches the parent (`ContentEditScope.Commit()` itself has no check, `ContentEditScope.cs` L72–80). Back-with-errors needs a **new commit path** that skips `CanSave` and marks the block invalid (UI-UX-GUIDE §8, ROADMAP R4.12). No Back button ships without it.
3. **Close (×) on a stack:** one confirm for the whole stack ("Keep changes from N panels? Keep / Discard / Stay").
4. **MaxDepth (decided: 20):** keep 20 (drawn) rather than unlimited.
5. **Collapse state:** per list, per user, in localStorage (no backend).
6. **Clipboard persistence (B1 DEFERRED; open for later):** server, per user, 7 days, vs browser-only. Drawn as server ("only for you, 7 days").
7. **Settings element (decided, Lee 16:43):** a separate Content row per block.
8. **Block grid (decided: OUT, B6).**
9. **Keyboard grab mode** is new UI on the handle; Move up / Move down stay in ⋮ as the simple path.
10. **Validation (decided, Lee 16:43: phased B5):** ship client-side bubbling for opened blocks first, server-side after.
