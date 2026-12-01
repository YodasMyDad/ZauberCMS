# Batch 6 flags (item 10: F10 editor settings forms)

> **Status (30 Nov 2026 review):** every flag here now has a decision in [ROADMAP.md](../../ROADMAP.md) → "Decision register". Where this file says "awaiting Lee" or "recommend", the register wins.

All of these are pending with Lee or Dev. An agent's say-so is not approval.

## New backend
- **None.** No magenta marker is drawn. The B# series stays at B11, so the next one would be B12.

## Decisions
- **T1 (Lee 19:14: chips only on Structure › Allowed child content types): multi-selects here stay today's `RadzenListBox`.** Batch 6 draws no chips. Block list "Allowed element types" and the TinyMCE menu bar and toolbar lists are drawn as Radzen draws `ListBox Multiple + AllowFiltering + SelectAllText`: a header with the select-all box and a filter, then the items, each with its check box. Like U1 in batch 5, this is a form control, not bulk selection (B7).
- **S1. Batch 4 `t03-a` is superseded by `f10-a`** (`t03-a-property-editor-settings` now lives in `../types/html-superseded/`). t03-a drew Content picker "Content types" as chips with a "Done" button. The real control is a vertical `RadzenCheckBoxList`, and the footer is Cancel + Save (`AdminFooterActions`). f10-a draws it that way. **Developer/Dev Mgr:** treat t03-a as replaced (I didn't edit batch 4's t03-a).
- **S2. Label column in settings panels (redrawn 1 Dec 2026).** The real forms use `EditorRow` (label column + control). Every side panel now has one width, min(1200px, window − 64px) (Lee), so the rows keep the label column as in the workspace; RV-19 stacks a row narrower than 700px, which in a panel means ≤768 only. The old rule that stacked rows in S and M panels is gone.
- **S3. Mobile RadzenNumeric.** Radzen's stacked arrow buttons are about 24×21 px. At ≤768 px, batch 6 draws them side by side at 44×44 (same two actions), in batch-local CSS. **Proposal for main:** move the rule into `../css/zauber-components.css` so every numeric on mobile passes.
- **S4. The "These settings belong to … on Article only." line** (from t03-a) is kept on every form. Its second sentence ("There are no shared data types.") was removed on 30 Nov after Lee dropped B9 (19:14).
- **S5. Tags settings: the tag list changes site-wide at once.** `TagEditor` saves an add, rename or remove straight away, not with the form's Save. Remove asks "Are you sure?" with **Yes / No** buttons, which breaks the verb-label rule. Copy proposal: "Remove tag" / "Cancel". The help text says this in words.
- **S6. Checkbox list Data tab.** Only "Manual data" is drawn. The "Datasource" view (a data-source dropdown plus a "Clear" link) isn't drawn as a separate state. The same `ListPropertySettings` form serves Checkbox list, Dropdown list and Radio button list, and `TextContentSettings` serves Textbox and Text area. They are drawn once each.

## Real-code findings (for Dev)
- **R1. Google map picker default longitude is `0.1278`** (`GoogleMapsSettingsModel`). That is east of Greenwich; London is `-0.1278`, and the latitude 51.5074 is London. It is drawn as the code stores it. A code fix is suggested.
- **R2. Rich text editor "Images" row** has hard-coded English (`Name="Images"`, "Insert an image (requires upload config)") and isn't in the resx. Every other row is localised.

## Copy (resx only; no backend)
- **C1.** Labels are in sentence case ("Max Allowed Items" → "Max allowed items"; "Amount Of Stars" → "Amount of stars"), and descriptions are tightened without changing facts. For example, "Set a minimum starting value" becomes "The lowest value allowed".
- **C2.** "Background Color" / "Font Color" keep the code's US spelling in RTE labels. The Editor notes row reads "Background colour" (UK) to match the guide. One spelling must be picked for the resx.
