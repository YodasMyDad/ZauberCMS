# Batch 4 (types): flags, scope and decisions

> **Status (30 Nov 2026 review):** every flag here now has a decision in [ROADMAP.md](../../ROADMAP.md) → "Decision register". Where this file says "awaiting Lee" or "recommend", the register wins.

Mock-ups: `html/*.html`, `png/*@1x.png` (@2x on demand, not committed), light and dark; the five batch 4 pages that batch 6 and 7 replaced are in `html-superseded/` and `png-superseded/`. Everything sits on the shared editor surface: the pages link the existing files in `Docs/ui-ux/mockups/` (`../css/`, `../vendor/`, `../blocklist/css/`, `../screens-05-12/css/`), which Design checked byte-identical by sha256 after the token fix (06bd3ec7) and the s06 second round.

## 1. Backend scope (magenta B# marker on mock-ups; numbering continues from B7)

| # | What | Drawn | Size | Status | Notes |
|---|---|---|---|---|---|
| **B8** | **"Used by" for compositions**: list the types whose `CompositionIds` include this composition, plus a count in the header ("Used by 4 content types") | t08-a (header), t08-b (card) | small | **Yes** (Lee, 19:14): finished in batch 7 (`t08-a-composition-design-B8`, `t08-b-composition-settings-B8`, delete confirms `t11-a-delete-composition-in-use-B8`, `t11-b-delete-composition-unused`) | A read query over `ContentType.CompositionIds`; no schema change. Also lets Delete warn before it breaks types. |
| B9 | Shared data types | no | — | **Dropped** (Lee, 30 Nov 19:14) | Not drawn, not planned. Editor config stays per property. |
| B10 | Categories in the property editor picker | batch 7 `t02-a-editor-picker-categories-B10`, `t02-b-editor-picker-search-B10`, `t10-b-mobile-390-editor-picker-B10` | small | **Yes** (Lee, 19:14) | Today `ListContentTypeProperties` is a flat list. Batch 7 draws all 29 real editors in categories. |
| B11 | Property groups inside a tab | no | medium | **Not planned** (Dev Mgr, 30 Nov) | Conflicts with Lee's 15:40 call: groups are visual only, one card per tab. |

Nothing in t01–t10 needs backend apart from B8. Every action drawn exists in today's ZauberCMS.

## 2. Radzen flags

| # | Where | Today | Drawn | Why |
|---|---|---|---|---|
| **T1** (Lee, 19:14: yes for Allowed child content types only) | Allowed child content types (t05): chips, batch 7. Allowed views (t06), Compositions (t07-a), Content picker → Content types (t03-a, superseded, `html-superseded/`; replaced by batch 6 `f10-a`): stay ListBox / CheckBoxList (batch 7 `t06`, `t07-a`; batch 6 `f10-a`) | `RadzenListBox` Multiple, 250px tall, with checkboxes | `RadzenDropDown Multiple Chips` (closed state, chips with ×, "Add …" affordance) | Mostly-empty 250px boxes dominate the view; checkboxes are parked in main states (B7). Same component and binding, so it's a markup swap. |
| T2 | Property editor picker (t02, t10-b) | `ListContentTypeProperties` custom list | Same custom markup on the shared list: search, count (live region), icon, name, description, active row, keyboard hint | Not a Radzen component; keep it custom. Count says "N editors" / "N of 19 editors". |
| T3 | Type views (all) | Select bar | Shared `.zauber-viewbar` | At 390, four views don't fit with icons: `zauber-types.css` hides the view icons and keeps labels (proposed for the surface, see §4). |
| T4 | Dialogs (t02–t04) | Blazored side panels | `.zp` at the one panel width (min(1200px, window − 64px), Lee 1 Dec 2026) on the shared surface; full-screen sheet at ≤768 | Unchanged pattern from screens 5–12. |
| T5 | Sort order (t08-a), Max items (t03-a), Tab sort order (t04-a) | `RadzenNumeric` | `RadzenNumeric` with stacked steppers | Desktop-only steppers; on mobile the input itself is the 44px target. |
| T6 | Pattern (t03-b) | `RadzenDropDown` presets + `RadzenTextBox` | Same; pattern in monospace | — |
| T7 | Switches (row flags, root, list view, element type) | `RadzenSwitch` | `RadzenSwitch` + On/Off text in forms | Row flags keep the label only. |

## 3. Decisions for Lee and Dev

1. **Real row, inline names (done in t01 and s06).** The Design view draws today's `PropertyEditor.razor` row: name inline, alias under it, description, read-only editor chip, Value required and Full width, Validation. The s06 second round (`../screens-05-12/` `s06-a`, `s06-b`) now matches t01: the "Change editor" swap button is gone (ZauberCMS can't change a property's editor) and so is the old "names are edited in Settings" note. The row CSS lives once, in `../screens-05-12/css/zauber-screens.css`.
2. **Compositions live in Settings**, Structure is permissions only (the guide's R5.6 said otherwise; patched).
3. **Element types and compositions: Design and Settings only** (t07-b, t08).
4. **Groups are visual only**, one tabcard per tab (Lee 15:40). Empty tab state (t01-b) offers Add property and Delete this tab.
5. **No data-type library.** The picker (t02) and the per-property settings panel (t03-a) carry the config; t03-a says so in its info line.
6. **T1 chips instead of ListBox:** Lee said yes for the Structure tab's Allowed child content types only (19:14). Batch 7 draws it; every other multi-select stays ListBox.
7. **B8 Used by:** yes (Lee, 19:14), finished in batch 7. **B9** (shared data types) was dropped by Lee (19:14). **B10** (picker categories): yes, drawn in batch 7. T1: yes, finished in batch 7. **B11** (groups inside tabs) is not planned.
8. **Templates has no editor** (views are code); t06 says so in an info note.
9. **Structure Info tab (t09)** shows the three terms in the shared card; the real dashboard is a static explainer.

## 4. Token fix (done)

`--zauber-size-content-wide` (1280px) is in `../../tokens/overrides.css` (commit 06bd3ec7). The mock-ups' `../vendor/_content/ZauberCMS.Components/css/zauber-theme.css` is an exact copy of it; Design's token build check keeps them identical.

## 5. Batch 7 (30 Nov, round 7): flags

The batch 7 pages are in this folder (see `README.md`, Batch 7).

### Backend markers
| # | What | Drawn | Size | Status |
|---|---|---|---|---|
| **B8** | Composition "Used by": the types whose `CompositionIds` include this one (header count, Settings list), and Delete checks it before confirming | `t08-a`, `t08-b`, `t11-a`, `t11-b` | small (a read query; no schema change) | Yes (Lee, 19:14) |
| **B10** | Editor groups: a small new member on `IContentProperty` (for example `Group`), set on the 29 editors; plugins can set it too. Ungrouped editors would go under an "Other" group | `t02-a`, `t02-b`, `t10-b` | small | Yes (Lee, 19:14) |
| B9 | Shared data types | — | — | Dropped (Lee, 19:14). Its traces ("There are no shared data types.") were removed from main, batch 4 `t03-a` and batch 6 `f10-*` |

### Decisions
- **T1 (Lee 19:14; correction from the Development Manager 19:21):** chips replace the long list of *Allowed child content types* on the Structure view only (batch 4 `t05`, unchanged). Allowed views (`t06`) and Compositions (`t07-a`) go back to today's control from `ContentTypeEditor.razor`: `RadzenListBox Multiple AllowFiltering SelectAllText`, 250 px tall. The F10 settings forms (batch 6) stay ListBox / CheckBoxList.
- **F13 today:** `DeleteContentTypeContextMenu` asks "Delete the content type SEO? This cannot be undone." (red Delete). Only then does the service refuse, with a warning toast: "Unable to delete, because there are content types using this composition, remove it first" (`content_compositionInUse`). With B8 the dialog checks first (`t11-a`). For an unused composition the confirm is today's, unchanged (`t11-b`).
- **The B10 group filter is a RadzenDropDown,** not a row of pills, so the only chips in the admin stay on Allowed child content types.
- **Editor names in the picker are the classes' real names** (for example "Textbox", "Numeric Text Field", "Api Key Picker"). The property rows behind the panel still use batch 4's short names on the editor chip ("Text box"). Pick one before build: the class names are what the admin shows today.
- **Batch 4 drew 19 editors; the code has 29.** Missing were True/False, Colour Theme Picker, Simple Dictionary Manager, Google Map Picker, Navigation Tree, Material Icon Picker, Api Key Picker and Custom Component Picker (8), and the three rich text editors (Radzen, TinyMCE, ZauberCMS RTE) were drawn as one "Rich text editor" (+2).

### Weak spots
- `t11-a` has only a Close button. A "Go to Used by" button could save a step, but Close keeps the dialog honest: nothing in it acts.
- The picker's first screen shows two groups; the dropdown is how you jump. With 29 editors, search stays the fast path.
