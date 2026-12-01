# Block list editor: flags, scope and decisions

> **Status (1 Dec):** every flag here has a decision in [ROADMAP.md](../../ROADMAP.md) → "Decision register" (RV-3, RV-35–RV-37, L-6), and every page is approved by Lee under L-8 (M4.1–M4.7). Where this file says "awaiting Lee" or "recommend", the register wins. Items the 1 Dec pages overtook are marked **Superseded** with the row that settles them.

Batch: block list editor (SCREENS.md D01–D16). Built on Stage 1 tokens, the free Radzen.Blazor Standard theme and today's ZauberCMS block list (`BLOCKLIST-CURRENT.md`).

## 1. Recommendation: side panels, stacked (one model only)

Every block opens in a side panel. Panels for nested blocks stack on top. Nothing is edited inline. The list shows compact rows that expand to a preview or a nested summary.

Why:
1. **It's what ZauberCMS already does.** Each panel is a child `ContentEditScope`: Done commits to the level above, Cancel rolls back everything under it, and nothing is stored until the page is saved. Inline editing would need a new scope model across 20 levels.
2. **Depth.** Inline nesting indents every level. By level 3 the editor column at 1440 is under 500px and the 240px label grid breaks. A panel gives every block the full width.
3. **Focus and a11y.** One panel is one modal dialog with a title, focus trap and return point; the breadcrumb and level chip say where you are.
4. **Errors.** The error summary link opens the exact panel stack at the field, at any depth.
5. **Mobile.** The panel becomes a full-screen sheet with the same breadcrumb. Inline nesting at 390 isn't usable.

What we take from inline: collapse/expand, previews and nested summaries in the list. The cost: a panel hides the page; peeks, breadcrumb and the "block 2 of 2 in …" subtitle offset that.

Stack rules: every panel, block or catalogue, has the one width, min(1200px, window − 64px) (Lee, 1 Dec 2026; Umbraco's large sidebar). Each parent sits 64px further left (Umbraco's stacked sidebars) and its edge shows as a 64px peek (level number and name), up to 3, only those that fit the window; deeper levels fold into the breadcrumb's "…" menu. Back, a peek or a breadcrumb link goes up and **keeps** changes. Cancel discards this level and everything under it. Close (×) "Close all panels" closes the whole stack; when any level has unsaved changes it asks "Close all block panels?" with Stay (first focus), Discard changes (red) and Keep changes (primary) (`bl-16`, `bl-17`; RV-36). The old "Keep changes from N panels?" wording is superseded.

At ≤768 there are no peeks (no room for 64px edges). The breadcrumb folds to "… / parent / current" whenever it doesn't fit, level 2 included, and the 44px "…" opens a bottom sheet of the hidden levels, the page first; picking one commits every level above it (`bl-24`, `bl-25`; RV-36). The breadcrumb is the panel stack, page › block › block, never the property's name; the catalogue's ends "Add block".

## 2. Backend scope (B# keys)

**Superseded (1 Dec): no B# pill on the main pages.** The magenta pills were annotations, not UI, and were removed from every main page; the backend behind each state is in ROADMAP (P4 and the RB tasks). `bl-00`'s table keeps B1–B6 as plain row keys, and `bl-00b`'s lede points at ROADMAP. Only the four deferred clipboard pages still show pills.

**Lee's calls (30 Nov 16:43):**
- B1: DEFERRED. Drawn only in the labelled variants `bl-01x-list-deferred-clipboard`, `bl-02x-catalogue-deferred-clipboard`, `bl-06-clipboard-paste-deferred` and `bl-09x-empty-deferred-clipboard` (all four in `html-deferred/` and `png-deferred/`). The main states have no Copy, Clipboard or Paste.
- B2: approved for P4, as a separate row per block.
- B3 and B4: approved.
- B5: phased. Opened blocks first; the whole tree later.
- B6 (block grid): OUT.
- Depth stays at 20. (Before 1 Dec the pill read "B# ✓" when the scope was approved and "B1 deferred" for B1; only the deferred pages keep it.)

| # | Feature | Where drawn | Backend needed |
|---|---|---|---|
| B1 | Clipboard: copy a block with everything nested in it; paste into any list at any level that allows the type; kept per user for 7 days | Row Copy icon (01, 00b), catalogue Clipboard tab (02, 06), Paste on the empty state (09) | Per-user clipboard storage; subtree clone with new ids; allowed-type check on paste |
| B2 | Block settings: a second element type per block | Row Settings icon and ⋮ Settings, only on a type with a settings type (01, 00b); the Content \| Settings view switch in the panel header (05, 20, 21, 23, 26); no switch without one (03, 22). The old "Settings tab" is superseded (RV-36) | Data model change: a settings Content row per block, saved, versioned, copied and deleted with the tree |
| B3 | Catalogue config per block type: groups, cover (no panel size: one width for every panel, Lee 1 Dec 2026) | Group headings and covers in the catalogue (02, 18); no headings and the type's icon when there are no folders or covers (14) | New fields on the block list settings model and its settings form (F10/D16, `../editor-settings/f10-b`) |
| B4 | Min/max per list; enforced allowed types | "6 of 8 blocks" bar (01), Related links "2 of 3 blocks" (04, 11), List full, Type not allowed (00b), "needs at least 1" (09), a nested list under its minimum (27, 29), the settings form (`f10-b`, `f10-b-3`) | Settings fields plus server validation on save, and the list's own check in the browser (RV-37). Small |
| B5 | Validation bubbling from any depth, including blocks never opened in this session | Error summary path, row "1 problem", "Contains problems" on parents, tab count and save bar link (07, 00b, 27, 28) | Server-side validation of the whole block tree on save, returning the block-id path to each error |
| B6 | Block grid layouts (areas, column spans) | Not drawn | A different editor; listed so it isn't lost |

Without B5, the drawn bubbling still works for blocks opened in this session (client scope), which is a fair first step.

## 3. Radzen flags

| Need | Radzen.Blazor | Plan |
|---|---|---|
| Side panel stack | No stacked side-panel component (`DialogService.OpenSideAsync` is single) | Keep Blazored.Modal `OpenSidePanel` (exists). Restyle with `.zp*` classes; add peek strips and breadcrumb in our panel shell (K04) |
| Content \| Settings views | `RadzenSelectBar` | In the panel's title row after the name; its own full-width row at ≤768 (R4.10d, RV-36). Superseded: the Content / Settings tabs |
| Element type's own tabs | `RadzenTabs` | Use it, under the view switch; drawn with one tab too (`bl-21`, `bl-22`) |
| Drag to reorder | No sortable list in Radzen | Keep today's HTML5 drag in `BlockListItem` / `BlockListDropZone`; restyle (ghost, dashed slot) |
| Keyboard reorder | None | New: handle button with Space/arrow/Esc in our component; live region exists |
| Catalogue cards and search | No card picker | Plain markup plus `RadzenTextBox`; arrow-key grid in our component |
| Delete confirm, Close-all confirm | `DialogService.Confirm` (today "Delete Block" / "Are you sure…" / Yes / No, `ZC/Editors/BlockListEditorProperty.razor:384-388`) | The R3.9 confirm component (`bl-00b` Delete confirm, `bl-16`): verb buttons, focus on Cancel or Stay (RV-32) |
| Published switch, Align segmented control | `RadzenSwitch`, `RadzenSelectBar` | Use them |
| Row ⋮ menu | `RadzenContextMenu` / `RadzenSplitButton` don't fit a row icon well | Small menu component (shared with the tree's context menu) |
| Tree | Not used here | — |

## 4. Weak spots (self-critique)

- **Mobile labels truncate.** At 390 a long summary ("FAQ section · 4 questions · 3 links") ellipsises. Labels stay whole on the sample, but a 40-character label will cut.
- **Mobile row menu is drawn open** in `bl-12-mobile-390-row-menu` as a bottom sheet: Edit, Move up, Move down, Delete…, Cancel. Settings shows only on a type with a settings type (the row drawn, a FAQ section, has none). There's no Copy (B1 deferred) and no "Move to position…" (dropped, RV-3, RV-35).
- **On mobile, expand/collapse is hidden** and containers always show their nested summary; long FAQ sections make long rows. Needs a check with real content.
- **Peeks cap at 3.** Level 7 of 20 shows 3 peeks plus "…" in the breadcrumb; it's the right call for width, but untested with users. At ≤768 there are no peeks at all: the "…" sheet replaces them (`bl-25`).
- **Empty labels. Superseded (RV-35):** answered by `bl-00b`'s real fallback. Today's chain is the label, else the block's name ("Block three", in normal style), else its place in words (`ZC/Editors/BlockListEditorProperty.razor:246-254`); a new block is named "Block {count + 1 in words}" (`:515`). The old "type + position in italics" was never the code. Umbraco falls back to the type name; ours stays, as a deliberate difference.
- **Drag has no Umbraco reference** (headless capture gap) and the drawn ghost is a static picture of a live interaction.
- **The schematic catalogue previews** are generic. Real cover images (today's ListContentTypes) will look busier; the card keeps a fixed 4:3 frame for that.
- **Contrast scan is automatic** (computed text colour against the nearest opaque background). It skips text on images, disabled controls and previews; those were checked by eye.

## 5. Decisions for Dev

1. **Footer wording (decided, Lee 16:43: Done everywhere):** rename the block footer's Save to **Done** (it only commits to the level above; "Save" suggests storing). Keep Cancel and Published. Done is primary and Cancel secondary (RV-36, 1 Dec; guide §8.6 follows). A read-only block has Close only (`bl-23`).
2. **Back keeps changes (decided, Lee 16:43: as drawn; P4 backend):** going up by Back, peek or breadcrumb commits the level (same as Done), even when it has errors; errors bubble. **Today `CanSave` blocks the commit:** the only path that commits a level is the block editor’s Save, which stops on `ValidateService.CanSave` (`ContentEditor.razor` L910–913), so the panel stays open and nothing reaches the parent (`ContentEditScope.Commit()` itself has no check, `ContentEditScope.cs` L72–80). Back-with-errors needs a **new commit path** that skips `CanSave` and marks the block invalid (UI-UX-GUIDE §8, ROADMAP R4.12). No Back button ships without it.
3. **Close (×) on a stack:** one confirm for the whole stack, asked only when a level has unsaved changes: "Close all block panels?" with Stay, Discard changes and Keep changes (`bl-16`, `bl-17`; RV-36). Keep commits every level, bottom-up, with errors marked (R4.12). The "Keep changes from N panels? Keep / Discard / Stay" wording is superseded.
4. **MaxDepth (decided: 20):** keep 20 (drawn) rather than unlimited.
5. **Collapse state. Superseded (RV-3, R4.5):** for the session only; nothing is stored. One Expand all / Collapse all toggle per list.
6. **Clipboard persistence (B1 DEFERRED; open for later):** server, per user, 7 days, vs browser-only. Drawn as server ("only for you, 7 days").
7. **Settings element (decided, Lee 16:43):** a separate Content row per block.
8. **Block grid (decided: OUT, B6).**
9. **Keyboard grab mode** is new UI on the handle; Move up / Move down stay in ⋮ as the simple path.
10. **Validation (decided, Lee 16:43: phased B5):** ship client-side bubbling for opened blocks first, server-side after.
11. **Rows and catalogue (decided 1 Dec, RV-35):** Settings only on a type with a settings type; the meta line is type name · description; neutral icons, no per-type tint; the ⋮ is a menu button (Edit, Settings, Move up, Move down, Delete…); no "Move to position…". The catalogue is its own panel: one card layout, the type's icon where there is no cover, group headings only when a type sits in a folder, search always shown, "No block types match", one allowed type skips it. **Superseded:** `bl-00`'s "disabled cards with the reason" (`bl-02` has no disabled card: only allowed types are listed, and at the maximum Add is left out).
12. **Block panels (decided 1 Dec, RV-36):** no Name box in block mode; the title is the block's label, or "Add {type}" for a new one; the breadcrumb is page › block › block; Content | Settings views; read-only keeps the views, Close only.
13. **List settings and limits (decided 1 Dec, RV-37):** the settings form is `../editor-settings/f10-b` (Blocks rows, Number of blocks, Add button label, Stylesheets; no panel size, L-6). The list checks its own min/max in the browser; the server refusal (R4.7) stays the backstop. A refused Save says "Fix N problems before this page can be saved"; Save and publish keeps "…before publishing" (R3.8).
14. **No B# pills (decided 1 Dec):** see §2. The backend is tracked in ROADMAP, not on the pictures.
