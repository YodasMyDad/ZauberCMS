# Batch 4 (types): flags, scope and decisions

Mock-ups: `html/*.html`, `png/*@1x.png` and `*@2x.png`, light and dark. Everything sits on the shared editor surface: the pages link the existing files in `Docs/ui-ux/mockups/` (`../css/`, `../vendor/`, `../blocklist/css/`, `../screens-05-12/css/`), which Design checked byte-identical by sha256 after the token fix (06bd3ec7) and the s06 second round.

## 1. Backend scope (magenta B# marker on mock-ups; numbering continues from B7)

| # | What | Drawn | Size | Status | Notes |
|---|---|---|---|---|---|
| **B8** | **"Used by" for compositions**: list the types whose `CompositionIds` include this composition, plus a count in the header ("Used by 4 content types") | t08-a (header), t08-b (card) | small | **Pending with Lee** | A read query over `ContentType.CompositionIds`; no schema change. Also lets Delete warn before it breaks types. |
| B9 (candidate, not drawn) | Shared data types | no | huge | **Pending with Lee** | = F15 / R5.8, Lee decision (recommended defer or drop). Today editor config is per property. |
| B10 (candidate, not drawn) | Categories in the property editor picker | no | small | **Pending with Lee** | Today `ListContentTypeProperties` is a flat list; drawn flat with search. |
| B11 | Property groups inside a tab | no | medium | **Not planned** (Dev Mgr, 30 Nov) | Conflicts with Lee's 15:40 call: groups are visual only, one card per tab. |

Nothing in t01–t10 needs backend apart from B8. Every action drawn exists in today's ZauberCMS.

## 2. Radzen flags

| # | Where | Today | Drawn | Why |
|---|---|---|---|---|
| **T1** (pending with Lee) | Allowed child content types (t05), Allowed views (t06), Compositions (t07-a), Content picker → Content types (t03-a) | `RadzenListBox` Multiple, 250px tall, with checkboxes | `RadzenDropDown Multiple Chips` (closed state, chips with ×, "Add …" affordance) | Mostly-empty 250px boxes dominate the view; checkboxes are parked in main states (B7). Same component and binding, so it's a markup swap. |
| T2 | Property editor picker (t02, t10-b) | `ListContentTypeProperties` custom list | Same custom markup on the shared list: search, count (live region), icon, name, description, active row, keyboard hint | Not a Radzen component; keep it custom. Count says "N editors" / "N of 19 editors". |
| T3 | Type views (all) | Select bar | Shared `.zauber-viewbar` | At 390, four views don't fit with icons: `zauber-types.css` hides the view icons and keeps labels (proposed for the surface, see §4). |
| T4 | Dialogs (t02–t04) | Blazored side panels | `zpanel` S/M on the shared surface; full-screen sheet at ≤768 | Unchanged pattern from screens 5–12. |
| T5 | Sort order (t08-a), Max items (t03-a), Tab sort order (t04-a) | `RadzenNumeric` | `RadzenNumeric` with stacked steppers | Desktop-only steppers; on mobile the input itself is the 44px target. |
| T6 | Pattern (t03-b) | `RadzenDropDown` presets + `RadzenTextBox` | Same; pattern in monospace | — |
| T7 | Switches (row flags, root, list view, element type) | `RadzenSwitch` | `RadzenSwitch` + On/Off text in forms | Row flags keep the label only. |

## 3. Decisions for Lee and Dev

1. **Real row, inline names (done in t01 and s06).** The Design view draws today's `PropertyEditor.razor` row: name inline, alias under it, description, read-only editor chip, Value required and Full width, Validation. The s06 second round (`../screens-05-12/` `s06-a`, `s06-b`) now matches t01: the "Change editor" swap button is gone (ZauberCMS can't change a property's editor) and so is the old "names are edited in Settings" note. The row CSS lives once, in `../screens-05-12/css/zauber-screens.css`.
2. **Compositions live in Settings**, Structure is permissions only (the guide's R5.6 said otherwise; patched).
3. **Element types and compositions: Design and Settings only** (t07-b, t08).
4. **Groups are visual only**, one tabcard per tab (Lee 15:40). Empty tab state (t01-b) offers Add property and Delete this tab.
5. **No data-type library.** The picker (t02) and the per-property settings panel (t03-a) carry the config; t03-a says so in its info line.
6. **T1 chips instead of ListBox:** pending with Lee (markup only).
7. **B8 Used by:** pending with Lee (small). **B9** (shared data types) and **B10** (picker categories) are also pending with Lee. **B11** (groups inside tabs) is not planned.
8. **Templates has no editor** (views are code); t06 says so in an info note.
9. **Structure Info tab (t09)** shows the three terms in the shared card; the real dashboard is a static explainer.

## 4. Token fix (done)

`--zauber-size-content-wide` (1280px) is in `../../tokens/overrides.css` (commit 06bd3ec7). The mock-ups' `../vendor/_content/ZauberCMS.Components/css/zauber-theme.css` is an exact copy of it; Design's token build check keeps them identical.
