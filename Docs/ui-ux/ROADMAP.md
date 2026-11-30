# ZauberCMS admin UI & UX: roadmap (every task, phase by phase)

**What this is:** the full work breakdown for the admin/backoffice redesign. It covers every screen in `SCREENS.md`, the UI work, the backend/feature work each control needs, the block list (including nesting), the content/element type editors and everything else.
**Read with:**
- `UI-UX-GUIDE.md`: the rules, tokens and component specs. It's mandatory.
- `SCREENS.md`: screen IDs and mock-up status.
- `PLAN.md`: the short plan for Lee.
- `BLOCKLIST-CURRENT.md`: how the block list works today.
- [`mockups/screens-05-12/`](mockups/screens-05-12/README.md): screens 5–12 mock-ups (batch 3, 30 Nov). Its design decisions are recorded in `UI-UX-GUIDE.md` §7.

Baseline: `origin/rework-2026` at `fee5f1f0` (30 Nov 2026).

## Rules that apply to every task
1. **No dead or placeholder UI ships.** Every control is wired to working functionality and tested end to end on the scratch DB. If a control's feature isn't built, the control is left out. It is never stubbed or shown disabled for show.
2. **No build without an approved mock-up.** A task that touches a screen can't move to *Ready* until every screen ID it lists is mocked up (light and dark) and Lee has seen it.
3. **Lee decides scope.** Tasks marked **⚑ Lee** are "feature not present" or significant new backend. They stay *Not started* until Lee says build. If he says drop, the task is struck through, with the date, and its controls never appear.
4. **Update this file as you work.** Change the Status cell when a task starts and when it finishes, put the commit hash in the Progress log in `UI-UX-GUIDE.md`, and commit the change with the work. Never mark a task *Done* until its acceptance test passes locally.

**Status values** (use exactly these):
- *Not started*: no blocker except build approval.
- *Mock-up pending*: waiting for Design Manager or Lee.
- *Ready*: mock-ups approved, dependencies done and the phase is approved to build.
- *In progress*.
- *Done*.

**Sizes:** tiny, small, medium, large or huge. These are relative effort, never hours.

**Tests:**
- **E2E** means Playwright for .NET in the new project `tests/ZauberCMS.Admin.E2E` (created in R0.1). It runs against the app on a **scratch database only**.
- **bUnit** means `tests/ZauberCMS.Components.Tests`.
- **Unit** means `tests/ZauberCMS.Core.Tests`.
- **Guard** means the design-system guard test (R0.3 / R1.7).
- **Snap** means a visual snapshot at 390/1280/1440/1920 in light and dark.
- **Axe** means axe-core WCAG 2.2 AA.
- Test names are the names to create. Keep them, so this file stays traceable.

**Phase order and size**

| Phase | Name | Size | Starts when |
|---|---|---|---|
| P0 | Baseline and test harness | small | Lee approves the build |
| P1 | Foundation: theme, tokens, buttons, forms, Tailwind out | large | P0 done |
| P2 | Shell, navigation, tree and search | large (+medium if SB5 search approved) | P1 done (+ Lee's sign-off if per-phase) |
| P3 | Content workspace, side panels, states kit, property editors | huge (+medium for each of SB1, SB2 approved) | P2 done |
| P4 | Block list editor, incl. nesting | large (+large for SB13 block settings, approved 30 Nov; SB12 copy/paste deferred) | P3's side-panel shell (R3.1) and workspace (R3.4–R3.8) done; block mock-ups approved |
| P5 | Structure: content, element type and composition editors | large | P3 done (it reuses the workspace) |
| P6 | Media | medium (bulk select parked: B7/SB8, Lee 30 Nov) | P3 done |
| P7 | Settings, languages, dictionary, SEO, logs, users and roles | large | P3 done |
| P8 | Dashboards, sign-in, installer, system and empty states | medium | P6 and P7 done |
| P9 | Accessibility and polish sweep | medium | All above done |

P5, P6 and P7 can run in any order after P3. Each still needs its own mock-ups and Lee's approval.
**Why it was re-phased from PLAN v1 (Phases 0–5):**
- The block list and the type editors each got their own phase (P4, P5).
- Media, settings and users split out of the old "Phase 4".
- The old "Phase 5" polish became P9.
- The old Phase 3 is now P3 (content workspace) only.

## P0. Baseline and test harness

**Size:** small. **Goal:** Nothing changes visually. It gives every later phase a safety net and a 'before' picture.

| ID | Phase | Area | Screens | UI work | Backend / feature work | Depends on | Size | Acceptance (end-to-end proof) | Status | Lee scope |
|---|---|---|---|---|---|---|---|---|---|---|
| R0.1 | P0 | Testing | — | — | Create `tests/ZauberCMS.Admin.E2E` (Playwright .NET, xUnit). Add a fixture that starts the app on a **scratch SQLite DB** seeded with fixed sample content (pages with nested blocks 3 deep, media, types, users, roles, languages), signs in as admin and tears down. It never touches `app.db` or a live DB. | Lee approves the build | small | E2E `SmokeTests.Admin_signs_in_and_opens_every_section` passes locally, twice in a row, with a fresh DB each time | Not started | — |
| R0.2 | P0 | Testing | All in SCREENS.md that exist today | — | Before-snapshots of about 25 screens (A02–A05, B01, C02–C06, D01, D06, F02, F09, G02, G05, H02–H05, I02–I04, J01) at 4 widths, light and dark. An axe report and a keyboard baseline, saved as artefacts (not committed) and shared with Lee. | R0.1 | small | E2E `BaselineSnapshotTests` writes the full set. Known axe failures are listed in the Progress log | Not started | — |
| R0.3 | P0 | Testing | — | — | Design-system guard baseline: count today's inline `Style=`, Tailwind classes in admin files, `!important`, raw hex and off-vocabulary buttons into an allow-list that may only shrink | R0.1 | tiny | Unit `DesignSystemGuardTests.Violations_never_exceed_baseline` passes, and fails when one inline style is added | Not started | — |

**P0 definition of done:**
- Every non-⚑ task is *Done*, and every approved ⚑ task too.
- The full test suite, the guard, Snap and Axe are green locally.
- A fresh doublecheck review has been run and its findings fixed.
- Before/after pairs are saved.
- The Progress log row is written.
- Lee has signed off (if sign-off is per phase).

## P1. Foundation: theme, tokens, buttons, forms, Tailwind out

**Size:** large. **Goal:** Every admin screen renders on Radzen Standard plus `zauber-theme.css`, with no Material look left.

| ID | Phase | Area | Screens | UI work | Backend / feature work | Depends on | Size | Acceptance (end-to-end proof) | Status | Lee scope |
|---|---|---|---|---|---|---|---|---|---|---|
| R1.1 | P1 | Theme | A01 | Switch to Radzen **Standard** / **standard-dark** (free, 13.4.0 or the version in `Directory.Packages.props`) | `AdminTheme.cs`: new theme names; old cookie values (`material`, `material-dark` …) map to the new ones; `CookieThemeService` setup | R0.* | small | Unit `AdminThemeTests.Old_cookie_maps_to_standard`; E2E `ThemeTests.Dark_toggle_persists_after_reload` | Not started | — |
| R1.2 | P1 | Theme | A01 | Add `zauber-theme.css` (the tokens from `tokens/overrides.css` + the selector layer) at the RCL path in the guide, loaded after the Radzen theme. Add the dark-mode glue (`data-zauber-theme`) | — | R1.1 | medium | Guard `Theme_file_has_no_important_and_only_token_values`; Snap of C02 compared with `03-workspace-content-*`; Axe contrast passes in both themes | Not started | — |
| R1.3 | P1 | Type | A01 | Inter from Radzen's own fonts folder; move `admin-type.css` onto the type tokens (`type-display` 600 24/32 …) | — | R1.2 | small | Guard `No_font_size_outside_type_tokens`; Snap C02 | Not started | — |
| R1.4 | P1 | Buttons | A01 | Sentence case; the button vocabulary (primary, secondary, tertiary/text, danger; default and small); migrate every `RadzenButton` | — | R1.2 | medium | Guard `Buttons_use_the_vocabulary`; bUnit `ButtonVocabularyTests` | Not started | — |
| R1.5 | P1 | Forms | A01 | Inputs, selects, switches, checkboxes, radios and validation colours on tokens | — | R1.2 | small | Snap of the inputs on C02/C03; Axe | Not started | — |
| R1.6 | P1 | Clean-up | All | Remove Tailwind and inline `Style=` from the admin (about 215 inline styles, 156 Tailwind utilities) onto tokens and the selector layer. Remove Tailwind from the admin build only if nothing else uses it | Build: drop the admin Tailwind input once unused | R1.2–R1.5 | large | Guard baseline reaches 0 for admin files; all R0.2 screens re-snapped and reviewed with no layout regressions | Not started | — |
| R1.7 | P1 | Testing | — | — | Extend the guard: no `!important`, no new inline `Style=`, no Tailwind spacing in admin files, no raw hex, buttons in the vocabulary | R1.6 | small | Guard tests fail on a seeded violation and pass on the tree | Not started | — |
| R1.8 | P1 | Copy | All | Sentence-case copy pass on the resource strings (`.resx`), to match the mock-ups (`mockups/screens-05-12/README.md`, Copy) | Resource files only | R1.4 | small | Unit `ZauberTextResourceTests` (existing) pass | Not started | — |
| R1.9 | P1 | Copy | F02, F08, F09 | One display name per editor: each editor shows the one `Editors.resx` name in both the property editor picker and the property row's editor chip. Settle the wording in the R1.8 sentence-case pass. The mock-ups disagree today: the picker draws "Textbox" (batch 7 `t02-a-editor-picker-categories-B10`, the real name) and the row chip "Text box" (batch 4 `t01-a-type-design`); align the mock-up text when they are next touched (no redraw now) | Resource files only (`ZauberCMS.Components/Resources/ZauberText/Editors.resx`). Read-only citations at `fee5f1f`: the picker label is `ItemChooser … Text="@(p => p.Name)"` in `ZauberCMS.Components/Admin/StructureSection/Dialogs/ListContentTypeProperties.razor` line 5 (list built from `ExtensionManager.GetInstances<IContentProperty>(true)`, ordered by `Name`, lines 20–21); the row label is `@(ContentProperty.Name)` in `ZauberCMS.Components/Admin/Shared/PropertyEditor.razor` line 32, the editor found by `property.Component` in `ZauberCMS.Components/Admin/StructureSection/ContentTypeEditor.razor` line 175. Both read `IContentProperty.Name`; for the text box that is `Name => _name ?? _text["editors_textbox"].Value` (`ZauberCMS.Components/Editors/TextProperty.razor` line 50), value "Textbox" (`Editors.resx` lines 830–831; `editors_textboxInfo` "Standard text box", lines 833–834, is the description). So the admin already shows one name per editor; the fix is the resx wording and the mock-ups | R1.8 | tiny | Unit `ZauberTextResourceTests` (existing) pass; bUnit `EditorDisplayNameTests.Picker_and_property_row_show_the_same_editor_name` | Not started | — |

**P1 definition of done:**
- Every non-⚑ task is *Done*, and every approved ⚑ task too.
- The full test suite, the guard, Snap and Axe are green locally.
- A fresh doublecheck review has been run and its findings fixed.
- Before/after pairs are saved.
- The Progress log row is written.
- Lee has signed off (if sign-off is per phase).

## P2. Shell, navigation, tree and search

**Size:** large (+medium for SB5). **Goal:** The header, sidebar and trees match stage 1, and every tree action is reachable by keyboard.

| ID | Phase | Area | Screens | UI work | Backend / feature work | Depends on | Size | Acceptance (end-to-end proof) | Status | Lee scope |
|---|---|---|---|---|---|---|---|---|---|---|
| R2.1 | P2 | Header | A02 | Dark neutral header; section tabs as real `<a href>` with an accent underline and `aria-current`; right-hand tools | — | P1 | small | E2E `HeaderTests.Section_links_are_links_and_navigate`; Snap A02; Axe | Not started | — |
| R2.2 | P2 | A11y | A09 | Landmarks (`header`, `nav`, `main`) via attributes; a skip link to main | — | R2.1 | tiny | E2E `ShellA11yTests.Skip_link_moves_focus_to_main`; Axe landmark rules | Not started | — |
| R2.3 | P2 | Sidebar | A03, A04 | Sidebar surface, nav groups, 296px default, resize 240–480, 48px rail when collapsed, tooltips on truncated names | Ctrl+[ toggles the sidebar (JS) | R2.1 | small | E2E `SidebarTests.Collapse_with_ctrl_bracket_and_resize_persists` | Not started | — |
| R2.4 | P2 | Mobile | A05 | Drawer navigation at 390 and 768; 44px targets | — | R2.3 | small | E2E `MobileShellTests.Drawer_opens_navigates_and_closes` at 390 | Not started | — |
| R2.5 | P2 | Tree | B01, B04–B08 | The 13 states we support (Scheduled waits for SB3) in every section tree; 'Show N more' paging | — | R2.3 | medium | Snap B01 per state; E2E `TreeTests.Show_more_loads_next_page`; Axe | Mock-up partly done (B01, B04 stage 1; B08 batch 5; B05–B07 pending) | — |
| R2.6 | P2 | Tree | B02, B03 | '…' and '+' row actions in the RadzenTreeLevel template, shown on hover/focus; Shift+F10 / Menu key; menus list **only real ZauberCMS actions** | — | R2.5 | medium | E2E `TreeActionsTests.Every_menu_action_runs` (create, copy, move, sort, public access, culture and hostnames, refresh, SEO checker, bin, restore, delete) and `TreeKeyboardTests.Menu_key_opens_actions` | Mock-up pending | — |
| R2.7 | P2 | Tree | B02 | 'Publish' and 'Unpublish' in the content tree menu | Two `ITreeContextMenu`s that call the same save path, permission checks and audit as the editor | R2.6 | small | E2E `TreeActionsTests.Publish_from_tree_publishes_and_audits` | Not started | — |
| R2.8 | P2 | Tree | B01 | Unsaved-changes dot on the node that's open in the editor | Read `ContentChangeTracker` for the open node | R2.5 | small | E2E `TreeTests.Editing_shows_unsaved_dot_and_save_clears_it` | Not started | — |
| R2.9 | P2 | Tree | B04, B05 | Recycle bin as a link pinned to the bottom of the Content and Media sidebars with a count badge, as on `s07-a` (U5, Lee, 30 Nov 19:15, via Jarvis, verified by DM); not a sidebar group | No new backend: the count is `TreeLevel.TotalItems` (`ZauberCMS.Core/Shared/Models/TreeLevel.cs` line 16) from the existing `GetContentTreeLevelAsync` / `GetMediaTreeLevelAsync` with `InRecycleBin = true` and `Take = 1` (`IContentService.cs` line 60, `IMediaService.cs` line 32; `DeleteAllContentContextMenu.cs` lines 49–54 already reads the bin this way). It refreshes on `AppState.OnContentChanged` / `OnMediaChanged` (`ZauberCMS.Core/Shared/AppState.cs` lines 59, 71; `AppState` is a singleton, `ZauberSetup.cs` line 317), as the bin trees do (`RecycleBinTree.razor` line 53, `MediaRecycleBinTree.razor` line 54) | R2.5 | small | E2E `TreeTests.Bin_count_updates_after_delete_and_restore` | Mock-up done (main `02b-tree-states`; batch 5 `p08-g`…`p08-j`, as `s07-a`); code not started | — |
| R2.10 | P2 | Account | A08 | Account menu and current-user panel (name, email, password, admin language, sign out) | — | R2.1, R3.1 | small | E2E `AccountMenuTests.Change_admin_language_and_sign_out` | Mock-up pending | — |
| R2.11 | P2 | Header | A02 | Help link | SB10: a real docs URL | R2.1 | tiny | E2E `HeaderTests.Help_opens_docs_in_new_tab` | Not started | ⚑ Lee |
| R2.12 | P2 | Search | A07 | Ctrl+K command palette: empty, typing, results grouped by section, no results, keyboard | SB5: a search service across content, media, types and users (name and alias) using existing queries, filtered by section access | R2.1 | medium | E2E `SearchTests.CtrlK_finds_page_by_name_and_opens_it` and `Search_hides_sections_without_access` | Mock-up pending | ⚑ Lee |
| R2.13 | P2 | Shell | A10 | Section load failure with Retry | — | R2.1 | tiny | bUnit `SectionLinksTests.Failure_shows_retry_and_retry_reloads` | Mock-up pending | — |

**P2 definition of done:**
- Every non-⚑ task is *Done*, and every approved ⚑ task too.
- The full test suite, the guard, Snap and Axe are green locally.
- A fresh doublecheck review has been run and its findings fixed.
- Before/after pairs are saved.
- The Progress log row is written.
- Lee has signed off (if sign-off is per phase).

## P3. Content workspace, side panels, states kit and property editors

**Size:** huge (+medium each for SB1, SB2). **Goal:** Editing a page matches stage 1 end to end: header band, cards, footer, validation, Info, panels and every property editor.

| ID | Phase | Area | Screens | UI work | Backend / feature work | Depends on | Size | Acceptance (end-to-end proof) | Status | Lee scope |
|---|---|---|---|---|---|---|---|---|---|---|
| R3.1 | P3 | Side panel | K04 | One side-panel shell (S/M/L/XL, stacked offsets, header/body/footer, focus trap and return) on Blazored.Modal; Radzen dialogs for confirms only | — | P2 | medium | E2E `SidePanelTests.Stacked_panels_trap_and_return_focus`; Axe with a panel open | Mock-up pending | — |
| R3.2 | P3 | Feedback | K03 | One toast helper (success, info, warning, error) and the confirm-dialog style | Route the ≈60 `NotificationService` calls through the helper | R3.1 | small | bUnit `ToastHelperTests`; E2E `ContentWorkspaceTests.Save_shows_success_toast` | Mock-up pending | — |
| R3.3 | P3 | States kit | K01, K02 | Skeleton (after 300ms), empty-state, error-state components; busy and success states on buttons | — | P1 | small | bUnit `StatesKitTests.Skeleton_waits_300ms` and `Empty_state_requires_a_real_action` | Mock-up pending | — |
| R3.4 | P3 | Workspace | C02 | Header band: back, icon, name (type-display), Content/Info views as tabs, Actions ▾ | — | R3.1 | medium | E2E `ContentWorkspaceTests.Rename_and_switch_views`; Snap C02 | Not started | — |
| R3.5 | P3 | Workspace | C02, A06 | Visual-only group cards (one per content-type tab, no data change); responsive `EditorRow` (label above the field below 768) | — | R3.4 | medium | Snap C02 and A06; bUnit `EditorRowTests.Stacks_below_768` | Not started | — |
| R3.6 | P3 | Footer | C04 | Full-width sticky footer: Save, Save and publish ▾ (Unpublish, Clear changes). Only real items | — | R3.4 | small | E2E `ContentWorkspaceTests.Save_draft_then_publish_then_unpublish` and `Clear_changes_restores_published` | Not started | — |
| R3.7 | P3 | Keyboard | C04 | Ctrl+S saves | A JS key handler that calls the footer's Save | R3.6 | tiny | E2E `ContentWorkspaceTests.CtrlS_saves_draft` | Not started | — |
| R3.8 | P3 | Validation | C03 | Summary with links, field messages, tab error counts | — | R3.5 | small | E2E `ContentWorkspaceTests.Required_field_blocks_publish_and_summary_link_focuses_field` | Not started | — |
| R3.9 | P3 | Unsaved | C05 | Unsaved status and the 'Discard changes?' prompt on leave | — | R3.4 | small | E2E `UnsavedChangesTests.Leaving_with_changes_prompts_and_stay_keeps_edits` | Mock-up pending | — |
| R3.10 | P3 | Info | C06, C07 | Info view: links (URL, culture, redirects), history timeline from versions (compare, restore), general box (status, dates, updated by, type link, template, ID copy) | A per-page redirects query (small) | R3.4 | medium | E2E `InfoViewTests.History_restore_rolls_back` and `Links_show_redirects_for_page`; Snap C06 | Mock-up pending | — |
| R3.11 | P3 | Info | C06 | 'Created … by' in the general box | SB9: `CreatedById` on content, with three migrations (SQLite, SQL Server, PostgreSQL) | R3.10 | small | Unit `ContentCreatedByTests`; E2E `InfoViewTests.Shows_created_by` | Not started | ⚑ Lee |
| R3.12 | P3 | Preview | C17 | Save and preview, Preview on site, Ctrl+Shift+P | SB1: signed-in draft rendering route | R3.6 | medium | E2E `PreviewTests.Preview_shows_unsaved_draft_not_published` | Mock-up pending | ⚑ Lee |
| R3.13 | P3 | Publish | C19 | Publish with descendants… (with a summary) | SB2: recursive publish with permissions, a progress summary and audit | R3.6 | medium | Unit `PublishDescendantsTests`; E2E `PublishTests.Publish_with_descendants_publishes_children` | Mock-up pending | ⚑ Lee |
| R3.14 | P3 | Schedule | C18 | Schedule publish… and the tree clock state | SB3: publish and expiry dates, background job, time zones | R3.6 | large | E2E `ScheduleTests.Scheduled_page_publishes_at_time` (fake clock) | Not started | ⚑ Lee (recommend defer) |
| R3.15 | P3 | Blueprints | C20 | Create from blueprint… | SB4 | — | large | — | Not started | ⚑ Lee (recommend drop) |
| R3.16 | P3 | Content flows | C08–C12, C14, C15 | Create content (type chooser), list view, copy/move/sort panels, public access, culture and hostnames, recycle-bin read-only notice and Restore to place, delete confirms | — | R3.1, R3.4 | medium | E2E `ContentFlowsTests.Create_copy_move_sort_restrict_domains_bin_restore` (one test per flow) | Mock-up partly done (C14 batch 5 `p08-a`…`p08-j`, redrawn 30 Nov for U5: the bin is the pinned foot link with a count badge, as on `s07-a`, not a sidebar group (U5, Lee, 30 Nov 19:15, via Jarvis, verified by DM, R2.9); C15 partly screens 5–12; C08, C10–C12 pending) | — |
| R3.17 | P3 | Property editors | E01–E14 | Restyle every property editor and its dialogs; one picked-item card for content, media and blocks; default, focus, error and read-only states | — | R3.5 | large | bUnit per editor (`<Editor>VisualStateTests`); E2E `PropertyEditorsTests.Every_editor_saves_and_reloads_its_value` | Mock-up pending | — |
| R3.18 | P3 | RTE | E07 | Radzen HtmlEditor toolbar restyle; Insert link / Insert media panels | — | R3.17 | small | E2E `RichTextTests.Insert_link_and_media_and_save` | Mock-up pending | — |

**P3 definition of done:**
- Every non-⚑ task is *Done*, and every approved ⚑ task too.
- The full test suite, the guard, Snap and Axe are green locally.
- A fresh doublecheck review has been run and its findings fixed.
- Before/after pairs are saved.
- The Progress log row is written.
- Lee has signed off (if sign-off is per phase).

## P4. Block list editor, including nesting

**Size:** large (+large for SB13). **Goal:** Building a page out of blocks, nested several levels deep, is fast, clear and safe, and an error anywhere in the tree can't be missed.

**Mock-ups:** [`mockups/blocklist/`](mockups/blocklist/README.md) (D01–D15), with Lee for review. Recommendation: stacked side panels, nothing edited inline ([`FLAGS.md`](mockups/blocklist/FLAGS.md) §1).

**Lee scope calls (Lee, 30 Nov 16:43):** B1 copy/paste deferred (R4.9 moved to Deferred); B2 per-block settings yes; B3 yes (picker groups, cover images, panel size per block type); B4 yes (min/max and allowed types, enforced on save); B5 opened blocks only in P4 (client-side bubbling), whole-tree server validation deferred; nesting depth stays 20; B6 block grid deferred. **Hard rule (Lee, 30 Nov 16:43):** no Copy icon, Clipboard tab or Paste button is built until Lee approves B1 (no dead UI).

| ID | Phase | Area | Screens | UI work | Backend / feature work | Depends on | Size | Acceptance (end-to-end proof) | Status | Lee scope |
|---|---|---|---|---|---|---|---|---|---|---|
| R4.1 | P4 | Block list | D01, D02 | Block row redesign: compact card with icon, label, type, status, preview; drag handle; actions visible on hover/focus; move up/down; Tailwind and inline styles out of the block list files | — | R3.17, block mock-ups approved | medium | E2E `BlockListTests.Add_edit_move_delete_block_and_save_page`; `BlockListKeyboardTests` (existing) still pass; Snap D01/D02 | Mock-up pending | — |
| R4.2 | P4 | Block list | D03, D04 | Insert points between blocks; clear drag drop indicators | — | R4.1 | small | E2E `BlockListTests.Drag_block_to_new_position_and_insert_between` | Mock-up pending | — |
| R4.3 | P4 | Block list | D05 | Block catalogue as a side panel: search, cover images, keyboard, empty state; picker groups | B3 (Lee yes, 30 Nov): picker groups, cover images and panel size per block type | R3.1, R4.1 | small | E2E `BlockCatalogueTests.Search_and_pick_with_keyboard` | Mock-up pending | — |
| R4.4 | P4 | Block list | D06, D07, D08 | Block panel stack on the R3.1 shell: offsets, a breadcrumb (page › block › block), Back, the block footer (Save, Cancel, Published); nested lists inside blocks | Breadcrumb reads the `ContentEditScope` chain. Leaving via the breadcrumb asks to save or discard (no silent loss) | R3.1, R4.1 | medium | E2E `NestedBlocksTests.Edit_three_levels_deep_save_and_reload` and `Cancel_at_level_2_rolls_back_level_3` | Mock-up pending | — |
| R4.5 | P4 | Block list | D12 | Collapse / expand and Collapse all (state per editor session, no data) | — | R4.1 | small | E2E `BlockListTests.Collapse_all_then_expand_one_keeps_order` | Mock-up pending | — |
| R4.6 | P4 | Block list | D09 | Error marks on the block, its parents, the list, the tab count and the summary, with a link that opens the panel stack at the invalid block | Client-side bubbling for opened blocks only (Lee, 30 Nov). SB11 whole-tree server validation is deferred (see Deferred) | R4.4, R3.8 | medium | E2E `NestedBlocksTests.Summary_link_opens_invalid_nested_block` | Mock-up pending | Opened blocks only (Lee, 30 Nov) |
| R4.7 | P4 | Block list | D11, D15 | Min/max messages at the list; allowed-type refusal message | SB15: min/max settings fields and a save check; allowed types become a hard refusal (enforced on save) | R4.1 | small | Unit `BlockListLimitsTests`; E2E `BlockListTests.Max_reached_hides_add_and_explains` | Mock-up pending | Yes (Lee, 30 Nov) |
| R4.8 | P4 | Block list | D10, D11 | Read-only (recycle bin) and limit (depth 20, 5,000 blocks) messages | — | R4.1 | tiny | E2E `BlockListTests.Binned_page_blocks_open_read_only` | Mock-up pending | — |
| R4.10 | P4 | Block list | D14 | Block Settings tab in the panel | SB13 (**data-model change**): each block's settings are a separate Content row, saved, versioned, copied and deleted with the tree | R4.4 | large | — | Not started | Yes (Lee, 30 Nov) |
| R4.11 | P4 | Block list | D07 | Nesting past 20 levels | SB14: raise `NestedContentTree.MaxDepth` after a performance proof | R4.4 | small–medium | Unit `NestedContentTreeTests.Depth_limit_configurable` | Not started | Keep the 20-level limit (Lee, 30 Nov): not built |
| R4.12 | P4 | Block list | D06, D07 | Back, a peek or a breadcrumb link commits the level and keeps its changes even when it has errors; the errors bubble (`mockups/blocklist/FLAGS.md` §5.2). **No Back button ships without this task** | A new commit path that skips `CanSave` and marks the block invalid. Today `CanSave` blocks the commit (`ContentEditor.razor` L910–913); `ContentEditScope.Commit()` has no check (`ContentEditScope.cs` L72–80) | R4.4, R4.6 | small–medium | bUnit `ContentEditorBlockBackTests.Back_with_errors_commits_and_marks_block_invalid`; E2E `NestedBlocksTests.Back_with_errors_keeps_changes_and_shows_error` | Mock-up pending | — |

**P4 definition of done:**
- Every non-⚑ task is *Done*, and every approved ⚑ task too.
- The full test suite, the guard, Snap and Axe are green locally.
- A fresh doublecheck review has been run and its findings fixed.
- Before/after pairs are saved.
- The Progress log row is written.
- Lee has signed off (if sign-off is per phase).

## P5. Structure: content, element type and composition editors

**Size:** large. **Goal:** Building and changing types feels like the content workspace, and every editor's settings form follows one pattern.

**Mock-ups (batch 4, 30 Nov):** [`mockups/types/`](mockups/types/README.md) (F01–F11, 18 pages, light and dark; scope and Radzen flags in `mockups/types/FLAGS.md`), plus the s06 second round in `mockups/screens-05-12/` (`s06-a`, `s06-b`). Element types and compositions have only Design and Settings; compositions are in Settings, not Structure. **Lee's scope calls (Lee, 30 Nov, via Jarvis, verified by DM):** B8 "Used by" for compositions **yes** (new backend scope R5.12, R5.13); B10 categories in the property editor picker **yes** (new backend scope R5.14); T1 chips **yes** for the Structure tab's Allowed child content types (`t05`); other multi-selects (allowed views `t06`, compositions `t07-a`) stay today's `RadzenListBox` unless Lee says otherwise; B9 shared data types (= SB16, R5.8) **dropped** (see Dropped). **Batch 7 (30 Nov, round 7), in `mockups/types/`:** the picker with categories `t02-a-editor-picker-categories-B10`, `t02-b-editor-picker-search-B10`, `t10-b-mobile-390-editor-picker-B10` (B10); `t08-a-composition-design-B8`, `t08-b-composition-settings-B8` and the composition delete confirms `t11-a-delete-composition-in-use-B8`, `t11-b-delete-composition-unused` (B8); `t06`, `t07-a` back to `RadzenListBox` (T1). **Not planned:** B11 property groups inside a tab (clashes with Lee's 15:40 call: groups are visual only, one card per tab). See the decisions table below.

**Mock-ups (batch 6, 30 Nov):** [`mockups/editor-settings/`](mockups/editor-settings/README.md) (F10: all 17 editor settings forms, `f10-a`…`f10-r`, plus mobile `f10-s`, light and dark; flags in `mockups/editor-settings/FLAGS.md`; the "feature not present" list, unchanged and not drawn, in `mockups/editor-settings/FEATURE-NOT-PRESENT.md`). `f10-a` replaces batch 4 `t03-a` (S1). No new backend. **Awaiting Lee:** S1–S6, B6-C1, B6-C2 and B6-R2 (batch 6 FLAGS C1, C2 and R2; prefixed `B6-` so they don't clash with batch 5's C1–C7). **Code bug:** R5.11 (batch 6 FLAGS R1), docs only until Lee's build go-ahead.

| ID | Phase | Area | Screens | UI work | Backend / feature work | Depends on | Size | Acceptance (end-to-end proof) | Status | Lee scope |
|---|---|---|---|---|---|---|---|---|---|---|
| R5.1 | P5 | Type editor | F02–F05 | Workspace header band (icon picker, name, alias lock) and the Design / Structure / Templates / Settings views as tabs | — | P3 | medium | E2E `TypeEditorTests.Create_type_rename_and_switch_views`; Snap F02 | Mock-up done (batch 4 `t01`, `t05`–`t07`) | — |
| R5.2 | P5 | Type editor | F02, F07 | Design view: one tabcard per tab, property rows as today's `PropertyEditor.razor` on the shared row (inline name, alias, description, read-only editor chip, Value required and Full width switches, Validation), empty tab state, Add property, Add/edit tab, move to tab | — | R5.1 | medium | E2E `TypeEditorTests.Add_tab_and_property_then_save_and_use_in_content` | Mock-up done (batch 4 `t01`, `t04`, `t08-a`, `t10-a`; `s06-a` second round) | — |
| R5.3 | P5 | Type editor | F06 | Reorder mode for tabs, properties and compositions | — | R5.2 | small | E2E `TypeEditorTests.Reorder_properties_persists` | Mock-up done (`s06-b` second round) | — |
| R5.4 | P5 | Type editor | F08 | Property editor picker panel: search, icons, descriptions | — | R5.2, R3.1 | small | E2E `TypeEditorTests.Pick_editor_by_search` | Mock-up done (batch 7 `t02-a-editor-picker-categories-B10`, `t02-b-editor-picker-search-B10`, `t10-b-mobile-390-editor-picker-B10`; replace batch 4 `t02`, `t10-b`) | B10 yes (Lee, 30 Nov, via Jarvis, verified by DM): grouped by category, backend R5.14 |
| R5.5 | P5 | Type editor | F09–F11, D16 | Property settings panel; the 17 editor settings forms on one form pattern (crops and block list designed separately); validation settings; change alias | — | R5.4 | medium | E2E `PropertySettingsTests.Every_editor_settings_form_saves` (one case per editor); bUnit `PropertySettingsChangesTests` still pass | Mock-up done (batch 4 `t03-b`, `t03-c`; batch 6 `f10-a`–`f10-s`, all 17 forms; `f10-a` replaces `t03-a`) | B6-C1, B6-C2 copy awaiting Lee |
| R5.6 | P5 | Type editor | F03, F05 | Structure view: allowed at root, allowed children, list view; compositions picker in Settings; Allowed child content types as `RadzenDropDown` Multiple + Chips (T1); allowed views and compositions stay today's `RadzenListBox` | — | R5.1 | small | E2E `TypeStructureTests.Allowed_children_limit_create_menu` | Mock-up done (batch 4 `t05`; batch 7 `t06`, `t07-a`, today's ListBox) | T1 yes for the Structure tab (Lee, 30 Nov, via Jarvis, verified by DM) |
| R5.7 | P5 | Type flows | F12–F14 | Create type / element type / composition / folder, copy, move, delete confirm (a composition in use names the types that use it, B8), export/import; "Used by" on composition Settings and the header count (B8) | — | R5.1 | small | E2E `TypeFlowsTests.Create_copy_move_delete_export_import` | Mock-up partly done (batch 7: Used by `t08-a-composition-design-B8`, `t08-b-composition-settings-B8`; delete confirms `t11-a-delete-composition-in-use-B8`, `t11-b-delete-composition-unused`); create, copy, move panel and export/import not drawn | B8 yes (Lee, 30 Nov, via Jarvis, verified by DM): backend R5.12, R5.13 |
| R5.9 | P5 | Media types | F16 | Media types list and editor | SB17 | — | large | — | Not started (not drawn: feature not present, `MediaType` is a fixed list) | ⚑ Lee (recommend defer) |
| R5.10 | P5 | Member types | F17 | Member types | SB18 | — | large | — | Not started (no screen: member types are role tabs, I04, batch 5 `p02-*`, FLAGS U2) | ⚑ Lee (recommend drop) |
| R5.11 | P5 | Bug (code) | F10 | Google Maps picker default longitude is `0.1278` (east of Greenwich); London is `-0.1278` (latitude `51.5074` is London). Today: `ZauberCMS.Components/Editors/Models/GoogleMapsSettingsModel.cs` line 6 (`DefaultLng = 0.1278`) and the fallback in `ZauberCMS.Components/Editors/GoogleMapsProperty.razor` line 87 (`Lng = 0.1278`). Docs only: no code fix until Lee's build go-ahead (batch 6 FLAGS R1; `f10-g` draws the value as the code stores it) | Default value fix only | — | tiny | Unit `GoogleMapsSettingsModelTests.Default_longitude_is_London` | Not started | Awaiting Lee's build go-ahead |
| R5.12 | P5 | Type flows (new backend scope, B8) | F02, F05 | Composition "Used by": the content and element types whose `CompositionIds` include it, on composition Settings, plus the header count | **New backend scope.** Model: none (`ContentType.CompositionIds`, `ZauberCMS.Core/Content/Models/ContentType.cs` line 130, is already a JSON column, `ContentTypeDbMapping.cs` line 26). Migration: none. Service: the query exists but is private, `ContentService.ContentTypes.cs` lines 499–504 (private `QueryContentTypesForCompositionAsync`, over `DbContextExtensions.WhereHasCompositionsUsing`, `ZauberCMS.Core/Extensions/DbContextExtensions.cs` line 34, raw SQL over the `CompositionIds` JSON column, provider-tested in `tests/ZauberCMS.Core.Tests/Data/ProviderQueryTests.cs` line 72); expose it on `IContentService` (`ZauberCMS.Core/Content/Interfaces/IContentService.cs`, beside lines 30–31) as `GetCompositionUsageAsync(compositionId)` returning id, name, icon and kind, ordered by name. API: none (the admin calls `IContentService` directly; there is no content-type HTTP endpoint) | R5.7 | small | Unit `CompositionUsageTests.Used_by_lists_types_that_include_the_composition` (SQLite, SQL Server, PostgreSQL, as `ProviderQueryTests`); E2E `TypeFlowsTests.Composition_settings_lists_used_by_and_header_count` | Mock-up done (batch 7 `t08-a-composition-design-B8`, `t08-b-composition-settings-B8`); code not started | B8 yes (Lee, 30 Nov, via Jarvis, verified by DM) |
| R5.13 | P5 | Type flows (new backend scope, B8) | F13 | Delete guard for a composition in use: the delete confirm names the types that use it and offers no Delete; the service refusal stays as the safety net | **New backend scope (small).** The guard already exists: `DeleteContentTypeAsync` refuses a composition in use (`ContentService.ContentTypes.cs` lines 431–439, message `content_compositionInUse`, `ZauberCMS.Core/Resources/ZauberText/Content.resx` lines 38–39, which names no types). Change: `DeleteContentTypeContextMenu.cs` (`ZauberCMS.Components/ContextMenus/Structure/`, confirm at lines 60–64, refusal toast at lines 70–75) calls R5.12's query before the confirm; the refusal message gains the type names (resx). Model and migration: none | R5.12 | tiny | Unit `CompositionDeleteGuardTests.In_use_composition_is_refused_and_named`; E2E `TypeFlowsTests.Delete_composition_in_use_names_its_types_and_keeps_it` | Mock-up done (batch 7 `t11-a-delete-composition-in-use-B8`, `t11-b-delete-composition-unused`); code not started | B8 yes (Lee, 30 Nov, via Jarvis, verified by DM) |
| R5.14 | P5 | Type editor (new backend scope, B10) | F08 | Property editor picker grouped by category, with search across every group | **New backend scope (code, no database).** Data source: the editors themselves, found by `ExtensionManager.GetInstances<IContentProperty>(true)` and listed flat by name (`ZauberCMS.Components/Admin/StructureSection/Dialogs/ListContentTypeProperties.razor` lines 20–21, shown with `ItemChooser` at lines 5–6). Model: add `string Category => "Common";` to `IContentProperty` (`ZauberCMS.Components/Core/Content/Interfaces/IContentProperty.cs` lines 6–35; a default member like `ReadOnly` at line 34, so plugin editors still compile) and set it on the 29 built-in editors in `ZauberCMS.Components/Editors/` (beside `Name`, `Icon`, `Description`, e.g. `TextProperty.razor` lines 50–53), with localised category names in `ZauberCMS.Components/Resources/ZauberText/Editors.resx`. UI: `ZauberCMS.Components/Shared/ItemChooser.razor` (parameters at lines 53–65) gains an optional group key and group headings. Migration and API: none. Category names come from batch 7 | R5.4 | small | bUnit `ListContentTypePropertiesTests.Editors_are_grouped_by_category_and_search_spans_groups`; bUnit `ContentPropertyCategoryTests.Editor_without_category_is_in_Common` | Mock-up done (batch 7 `t02-a-editor-picker-categories-B10`, `t02-b-editor-picker-search-B10`, `t10-b-mobile-390-editor-picker-B10`); code not started | B10 yes (Lee, 30 Nov, via Jarvis, verified by DM) |

**P5 definition of done:**
- Every non-⚑ task is *Done*, and every approved ⚑ task too.
- The full test suite, the guard, Snap and Axe are green locally.
- A fresh doublecheck review has been run and its findings fixed.
- Before/after pairs are saved.
- The Progress log row is written.
- Lee has signed off (if sign-off is per phase).

## P6. Media

**Size:** medium (bulk select parked: B7/SB8, Lee 30 Nov; R6.5 moved to Deferred). **Goal:** Media is a visual library with grid, upload by drop and a proper item workspace.

| ID | Phase | Area | Screens | UI work | Backend / feature work | Depends on | Size | Acceptance (end-to-end proof) | Status | Lee scope |
|---|---|---|---|---|---|---|---|---|---|---|
| R6.1 | P6 | Media | G02 | Folder grid view (Radzen DataList) with a table toggle; 'Show more' paging; empty and loading states | — | P3 | medium | E2E `MediaFolderTests.Toggle_grid_table_and_page`; Snap G02 | Mock-up pending | — |
| R6.2 | P6 | Media | G03 | Page-wide drag-and-drop upload with progress and errors | Reuse the `MultipleMediaUpload` upload path | R6.1 | small | E2E `MediaUploadTests.Drop_two_files_uploads_both_and_reports_bad_type` | Mock-up pending | — |
| R6.3 | P6 | Media | G05 | Media item workspace (image, file, SVG) with Referenced by (usage) | — | R6.1, R3.4 | small | E2E `MediaItemTests.Edit_alt_text_and_see_usage` | Mock-up pending | — |
| R6.4 | P6 | Media | G06, G07 | Create media and folder, move panel, delete, empty bin, restore | — | R6.1 | small | E2E `MediaFlowsTests.Create_move_bin_restore` | Mock-up partly done (G07 batch 5 `p08-d`, `p08-e`, redrawn 30 Nov for the pinned bin link with a count badge, Empty recycle bin in the bin page header (U5, Lee, 30 Nov 19:15, via Jarvis, verified by DM, R2.9); G06 and the move panel pending) | — |

**P6 definition of done:**
- Every non-⚑ task is *Done*, and every approved ⚑ task too.
- The full test suite, the guard, Snap and Axe are green locally.
- A fresh doublecheck review has been run and its findings fixed.
- Before/after pairs are saved.
- The Progress log row is written.
- Lee has signed off (if sign-off is per phase).

## P7. Settings, languages, dictionary, SEO, logs, users and roles

**Size:** large. **Goal:** Every settings and user screen follows the workspace and list patterns, with no stock grids left.

**Mock-ups (batch 5, 30 Nov):** [`mockups/admin/`](mockups/admin/README.md) (36 pages since the U5 redraw, light and dark; flags in `mockups/admin/FLAGS.md`): users and roles (`p04-*`, `p02-*`), members as users (`p05-*`), languages and dictionary (`p03-*`), Global settings Media and Identity (`p06-*`), audit log (`p07-*`). The same batch covers the Users tree (B08, R2.5), recycle bin and Restore to a chosen place (C14, G07, K07: R3.16, R6.4) and the Media dashboard (G01, R8.3). No new backend. **Awaiting Lee:** U1–U4, U6, C1–C7, D1–D2 (decisions table below). **U5 decided** (Lee, 30 Nov 19:15, via Jarvis, verified by DM): bin list and mobile pages `p08-g`…`p08-j` added, `p08-a`…`p08-e` re-rendered.

| ID | Phase | Area | Screens | UI work | Backend / feature work | Depends on | Size | Acceptance (end-to-end proof) | Status | Lee scope |
|---|---|---|---|---|---|---|---|---|---|---|
| R7.1 | P7 | Settings | H02 | Global settings (General, Media, Identity tabs; API keys; admin IP allow-list) on the workspace pattern | — | P3 | small | E2E `GlobalSettingsTests.Change_setting_saves_and_reloads` | Mock-up done (General `s11-a`; Media and Identity batch 5 `p06-*`) | — |
| R7.2 | P7 | Languages | H03 | Languages list and Create language panel | — | P3 | small | E2E `LanguagesTests.Add_language_and_set_default` | Mock-up done (batch 5 `p03-a`–`p03-c`) | — |
| R7.3 | P7 | Dictionary | H04 | Dictionary list and Save item panel | — | R7.2 | small | E2E `DictionaryTests.Add_item_with_two_languages` | Mock-up done (batch 5 `p03-d`–`p03-f`) | — |
| R7.4 | P7 | Logs | H05 | Audit log on the shared grid defaults, filters and empty state | — | P3 | small | E2E `AuditLogTests.Filter_by_user_shows_their_save` | Mock-up done (batch 5 `p07-*`) | — |
| R7.5 | P7 | SEO | H07–H09, C16 | Page checker, redirects (+ add/edit), sitemaps (+ new), SEO checker panel | — | P3 | medium | E2E `SeoTests.Add_redirect_and_it_redirects`, `New_sitemap_lists_page`, `Page_checker_runs` | Mock-up pending | — |
| R7.6 | P7 | Users | I02 | Users list per role on the shared list pattern | — | P3 | small | E2E `UsersTests.List_shows_role_members` | Mock-up pending | — |
| R7.7 | P7 | Users | I03 | User editor: profile, roles, change password, admin language, delete | — | R7.6 | small | E2E `UsersTests.Edit_user_roles_and_password` | Mock-up done (batch 5 `p04-b`–`p04-e`, `p04-h`) | — |
| R7.8 | P7 | Roles | I04 | Role editor: name, section access, role tabs and properties | — | R7.6 | medium | E2E `RolesTests.Remove_section_access_hides_section_for_user` | Mock-up done (batch 5 `p04-f`, `p04-g`, `p02-*`) | — |
| R7.9 | P7 | Users | I05 | Invite user | SB19: email invite, set-password link, expiry | R7.7 | small–medium | E2E `InviteTests.Invite_link_sets_password` (fake email sender) | Not started | ⚑ Lee (recommend defer) |
| R7.10 | P7 | Members | I06 | Separate Members section | SB18 | — | large | — | Not started (no section: members drawn as users, batch 5 `p05-*`, FLAGS U3) | ⚑ Lee (recommend drop) |
| R7.11 | P7 | Permissions | I07 | Per-node, per-action permission matrix | SB20 | R7.8 | huge | — | Not started | ⚑ Lee (recommend defer) |
| R7.12 | P7 | Logs | H06 | System log viewer | SB21 | — | medium | — | Not started | ⚑ Lee (recommend defer) |

**P7 definition of done:**
- Every non-⚑ task is *Done*, and every approved ⚑ task too.
- The full test suite, the guard, Snap and Axe are green locally.
- A fresh doublecheck review has been run and its findings fixed.
- Before/after pairs are saved.
- The Progress log row is written.
- Lee has signed off (if sign-off is per phase).

## P8. Dashboards, sign-in, installer, system and empty states

**Size:** medium. **Goal:** Every landing page is useful, every empty list offers a real next step, and sign-in and the error pages match the brand.

| ID | Phase | Area | Screens | UI work | Backend / feature work | Depends on | Size | Acceptance (end-to-end proof) | Status | Lee scope |
|---|---|---|---|---|---|---|---|---|---|---|
| R8.1 | P8 | Empty states | K01 | Apply the R3.3 empty state to every list, tree, folder, search and bin, each with a real action | — | R3.3, P5–P7 | small | E2E `EmptyStatesTests.Every_empty_list_shows_a_working_action` (fresh DB) | Mock-up pending | — |
| R8.2 | P8 | Dashboard | C01, C13 | Content dashboard: welcome (links to real screens only), continue editing, recent activity, your activity, stat tiles; unpublished list panel | 'My drafts' query; count queries (small) | R3.3 | medium | E2E `ContentDashboardTests.Continue_editing_opens_my_draft` and `Stat_tiles_match_counts` | Mock-up pending | — |
| R8.3 | P8 | Dashboards | G01, F01, H01, I01 | Media, Structure, Settings and Users landings on the card pattern | Count queries where tiles need them | R8.2 | small | E2E `DashboardsTests.Each_section_landing_links_work` | Mock-up partly done (F01 batch 4; G01, I01 batch 5; H01 pending) | — |
| R8.4 | P8 | Account | J01–J04, J08 | Sign in, forgot/reset password, register, confirm email, external login, access denied; site fallback pages in the same card | — | P1 | small | E2E `AccountTests.Sign_in_wrong_password_then_right` and `Forgot_password_sends_link` (fake email) | Mock-up pending | — |
| R8.5 | P8 | Installer | J05 | Installer steps, messages and notices | — | P1 | small | E2E `InstallerTests.Fresh_install_completes_on_empty_db` | Mock-up pending | — |
| R8.6 | P8 | System | A11, A12, J06, J07 | Admin 404 and 403 pages, error boundary panel, Blazor error bar; decide whether the IP refusal gets a page | — | P2 | small | E2E `SystemStatesTests.Unknown_admin_route_shows_404_with_way_back`; bUnit `AdminErrorBoundaryTests` | Mock-up pending | — |

**P8 definition of done:**
- Every non-⚑ task is *Done*, and every approved ⚑ task too.
- The full test suite, the guard, Snap and Axe are green locally.
- A fresh doublecheck review has been run and its findings fixed.
- Before/after pairs are saved.
- The Progress log row is written.
- Lee has signed off (if sign-off is per phase).

## P9. Accessibility and polish sweep

**Size:** medium. **Goal:** Zero axe failures, every keyboard journey passes, and Lee signs off the final before/after pairs.

| ID | Phase | Area | Screens | UI work | Backend / feature work | Depends on | Size | Acceptance (end-to-end proof) | Status | Lee scope |
|---|---|---|---|---|---|---|---|---|---|---|
| R9.1 | P9 | A11y | All | WCAG 2.2 AA sweep: focus not obscured by sticky bars (2.4.11), 24px targets (2.5.8), reflow at 320 (1.4.10), contrast, labels | — | P1–P8 | medium | Axe across the whole E2E suite: 0 violations; E2E `KeyboardJourneyTests` (all) pass | Not started | — |
| R9.2 | P9 | Motion | All | Reduced motion respected | — | P1–P8 | tiny | E2E `MotionTests.Reduced_motion_disables_transitions` | Not started | — |
| R9.3 | P9 | Theme | All (K05) | Dark-theme pass on every screen | — | P1–P8 | small | Snap dark set reviewed; Axe contrast in dark | Not started | — |
| R9.4 | P9 | Wording | All | Wording pass: sentence case, verbs on buttons, plain messages | Resource files only | P1–P8 | small | Unit `ZauberTextResourceTests` (existing) pass; review list in the Progress log | Not started | — |
| R9.5 | P9 | Sign-off | All | Final before/after pairs for Lee | — | R9.1–R9.4 | small | Lee's sign-off recorded in the Progress log | Not started | — |
| R9.6 | P9 | Tree | B01 | ZA-472 (tree focus after redraw): keep our workaround; **held, not raised upstream without Lee** | — | R2.6 | tiny | E2E `TreeKeyboardTests.Focus_survives_expand_and_refresh` | Not started | — |

**P9 definition of done:**
- Every non-⚑ task is *Done*, and every approved ⚑ task too.
- The full test suite, the guard, Snap and Axe are green locally.
- A fresh doublecheck review has been run and its findings fixed.
- Before/after pairs are saved.
- The Progress log row is written.
- Lee has signed off (if sign-off is per phase).

## Deferred (later phase, after P9; not scheduled)

Out of this programme's phases by Lee's scope calls (Lee, 30 Nov 16:43). Nothing here is built, and none of its controls appear, until Lee schedules it.

| ID | From | Item | Mock-ups | Lee call |
|---|---|---|---|---|
| R4.9 | P4 | B1 / SB12 copy / paste / clipboard (D13): copy a block subtree with new ids; paste at any depth with allowed-type and depth checks; per-user clipboard. Tests to create when scheduled: Unit `BlockClipboardTests.Paste_remaps_ids_and_respects_allowed_types`; E2E `BlockClipboardTests.Copy_nested_block_paste_into_other_page` | Kept, marked DEFERRED: `bl-06-clipboard-paste-deferred` and the deferred variants `bl-01x-list-deferred-clipboard`, `bl-02x-catalogue-deferred-clipboard`, `bl-09x-empty-deferred-clipboard` (main states have no Copy, Clipboard or Paste) | Not in scope now. No Copy icon, Clipboard tab or Paste button until Lee approves B1 |
| D-SB11 | P4 | B5 / SB11 whole-tree server validation on page save, including blocks never opened; map errors to block paths. Test to create when scheduled: Unit `BlockTreeValidationTests.Invalid_level3_block_fails_page_publish` | `bl-07-validation-bubbled` (opened-block bubbling is in P4, R4.6) | Deferred to a later phase; P4 validates opened blocks only |
| D-B6 | P4 | B6 block grid layouts (areas, column spans) | Not drawn | Out of this phase |
| R6.5 | P6 | B7 / SB8 bulk select in Media and content lists, with "Move…" and "Move to recycle bin" (G04, C09). Tests to create when scheduled: Unit `BulkActionsTests`; E2E `BulkTests.Select_three_and_move` | Kept as a parked reference: `mockups/screens-05-12/` `s07-e-media-bulk-B7` | Parked for later (Lee, 30 Nov 17:14: "Park bulk select for later"). No checkboxes, bulk bar or bulk actions until Lee approves B7 |

## Dropped (Lee's scope calls; never built)

Struck through with the date (rule 3). None of these controls appear.

| ID | From | Item | Mock-ups | Lee call |
|---|---|---|---|---|
| ~~R5.8~~ | P5 | ~~Data types list and editor (F15; SB16 / B9 shared data types, huge)~~ | Not drawn | **Dropped, not deferred** (Lee, 30 Nov, via Jarvis, verified by DM). Editor configuration stays per property (F09, F10) |

## Cross-cutting screens (every phase)
- **K05 (dark), K06 (390/768), K07 (read-only) and K08 (focus, keyboard, reduced motion)** belong to every task that touches a screen. A task isn't *Done* until its screens pass Snap in both themes at all four widths, and Axe and keyboard checks pass. R9.1–R9.3 do the final sweep.
- **H10** (`/admin/forms`) is a URL constant only. There's no screen in this repo, so there's no task. A plugin's screens must follow the guide.
- **Coverage check:** every other screen ID in `SCREENS.md` is listed against at least one task above. When you add a screen to `SCREENS.md`, add or extend a task here in the same commit.

## Significant new backend: scope decisions for Lee
Tasks marked **⚑ Lee** depend on these. Sizes are relative; recommendations are ours, and the decisions are Lee's.

| # | Feature | Controls it unlocks | Size | Recommendation |
|---|---|---|---|---|
| SB1 | **Preview on site** (signed-in rendering of the draft) | Save and preview, Preview on site, Ctrl+Shift+P | medium | **Build in this programme (P3).** It's a core editorial action. Until it ships, the footer shows no preview control |
| SB2 | **Publish with descendants** (recursive publish with permission checks, a progress summary and an audit entry) | Publish menu item | medium | **Build in this programme (P3)**, or defer if Lee wants a smaller P3 |
| SB3 | **Scheduled publish / unpublish** (publish and expiry dates on content, a background job, time zones, status, tree clock icon, permissions) | Schedule publish…, Scheduled tree state | large | **Defer.** Leave it out of the menu and the tree until it's built as its own feature |
| SB4 | **Blueprints** (save a page as a template and create from it) | Create from blueprint… | large | **Drop from the UI.** Revisit as a separate feature if Lee wants it |
| SB5 | **Global search** (Ctrl+K across content, media, content types and users, by name and alias, filtered by section permission, using existing queries, no index) | Header search, command palette | medium | **Build in this programme (P2).** A full-text search index would be a separate large item; defer it |
| SB6 | **Per-page action history** (moves, publishes, unpublishes and access changes from the audit log on the Info timeline) | Full Info history | medium | **Defer.** P3 builds the timeline from versions (small), which is real data |
| SB7 | **Content references** ("Referenced by" between pages) | Info: Referenced by | medium | **Defer.** Show Referenced by on media items only, where usage already exists |
| SB8 | **Bulk actions** (move, delete and restore many, in one confirm, with per-item permission checks and audit) | Media and list bulk bar | small | **Parked (Lee, 30 Nov 17:14, as B7).** See Deferred |
| SB9 | **Created by** on content (schema, three migrations) | Info: "Created … by" | small | **Build in P3** if Lee wants it, otherwise show the date only |
| SB10 | Help destination | Header Help | tiny | **Build only if there's a real docs URL**, otherwise drop |
| SB11 | **Block validation bubbling** (validate the whole block tree on page save, including unopened blocks; map errors to block paths; marks on the block, parents, list, tab count and summary; a link that opens the panel stack) | Block error marks, summary links | medium | **Build in this programme (P4).** Without it, invalid nested blocks can be published unnoticed |
| SB12 | **Block copy / paste / clipboard** (copy one or many blocks with their subtree, paste into any list at any depth, new ids, allowed-type and depth checks; clipboard per user, kept for the session) | Copy, Paste, Clipboard in the block menu and catalogue | medium | **Build in this programme (P4)**: it's the biggest everyday time-saver. Lee to confirm |
| SB13 | **Block settings** (an optional second element type per block for layout options, saved with the block, shown in the panel's Settings tab, versioned and copied with the block) | Block "Settings" tab | large | **Defer.** Needs data-model work across save, copy, versions and rendering. Revisit after P4 |
| SB14 | **Unlimited block depth** (lift `NestedContentTree.MaxDepth = 20`) | Nesting past 20 levels | small (code) / medium (performance proof) | **Keep 20 for now** and show a clear message at the limit. Raise it only if a real site needs it |
| SB15 | **Block min / max and hard allowed types** | List limit messages | small | **Build in P4** |
| SB16 | **Data types** (shared, named editor configurations reused across properties, with "used by") | Data types list and editor | huge | **Dropped (Lee, 30 Nov, via Jarvis, verified by DM, as B9).** ZauberCMS configures editors per property (F09), which works. R5.8 is in Dropped |
| SB17 | **Media types** (user-defined media types with their own properties) | Media types list and editor | large | **Defer.** `MediaType` is a fixed enum today |
| SB18 | **Member types** and a separate **Members** section | Member types, Members list and editor | large | **Drop for now.** Members are users in member roles, and roles already carry properties |
| SB19 | **Invite user** (email invite, set-password link, expiry) | Users: Invite | small–medium | **Defer** unless Lee wants it. It needs the email sender to be configured |
| SB20 | **Granular permissions** (per node and per action, like Umbraco's user group permissions) | Permission matrix in the role editor | huge | **Defer.** Section access per role exists today |
| SB21 | **System log viewer** (application logs, filters, levels) | Settings: Logs | medium | **Defer.** The audit log covers editor actions |
| SB22 | **Template editor** | Structure: Templates editor | — | **Drop.** Views are code (code-first by design) |
| — | Culture and hostnames | Menu item | — | Already exists. No new backend |

**Record each decision here** (date, decision, by). Then update the task's Status, or strike it through if dropped.

| SB | Decision | Date | By |
|---|---|---|---|
| SB12 (B1) | Copy/paste: not in scope now; deferred (R4.9 to Deferred). No Copy icon, Clipboard tab or Paste button until approved | 30 Nov 2026 | Lee (16:43, via Jarvis, verified by DM) |
| SB13 (B2) | Yes: per-block settings tab; each block's settings a separate Content row, saved, versioned, copied and deleted with the tree | 30 Nov 2026 | Lee (16:43, via Jarvis, verified by DM) |
| B3 | Yes: picker groups, cover images and panel size per block type | 30 Nov 2026 | Lee (16:43, via Jarvis, verified by DM) |
| SB15 (B4) | Yes: min/max counts and allowed types, enforced on save | 30 Nov 2026 | Lee (16:43, via Jarvis, verified by DM) |
| SB11 (B5) | P4 validates opened blocks only (client-side bubbling); whole-tree server validation deferred | 30 Nov 2026 | Lee (16:43, via Jarvis, verified by DM) |
| SB14 | Keep the 20-level safety limit | 30 Nov 2026 | Lee (16:43, via Jarvis, verified by DM) |
| B6 | Block grid: out of this phase, deferred | 30 Nov 2026 | Lee (16:43, via Jarvis, verified by DM) |
| B7 (SB8) | Bulk select (Media and content lists; Move…, Move to recycle bin): parked for later (R6.5 to Deferred) | 30 Nov 2026 | Lee (17:14, via Jarvis and DM) |
| B8 | **Decided (yes).** "Used by" for compositions: the types whose `CompositionIds` include it, plus a header count, and a delete guard that names them (new backend scope R5.12, R5.13; drawn in batch 7: `t08-a-composition-design-B8`, `t08-b-composition-settings-B8`, `t11-a`, `t11-b`) | 30 Nov 2026 | Lee, 30 Nov, via Jarvis, verified by DM |
| B9 (SB16) | **Dropped** (not deferred). Shared data types (F15, R5.8 to Dropped); editor configuration stays per property | 30 Nov 2026 | Lee, 30 Nov, via Jarvis, verified by DM |
| B10 | **Decided (yes).** Categories in the property editor picker (new backend scope R5.14, code only; drawn in batch 7: `t02-a-editor-picker-categories-B10`, `t02-b-editor-picker-search-B10`, `t10-b-mobile-390-editor-picker-B10`) | 30 Nov 2026 | Lee, 30 Nov, via Jarvis, verified by DM |
| T1 | **Decided (yes) for the Structure tab.** Allowed child content types (`t05`) as `RadzenDropDown` Multiple + Chips instead of the 250px `RadzenListBox`. Allowed views (`t06`), compositions (`t07-a`) and the F10 editor settings forms stay `RadzenListBox` unless Lee says otherwise (`t06`, `t07-a` drawn as ListBox in batch 7) | 30 Nov 2026 | Lee, 30 Nov, via Jarvis, verified by DM |
| B11 | **Not planned** (clashes with Lee's 15:40 visual-only call: groups are visual only, one card per tab). Property groups inside a tab | 30 Nov 2026 | Dev Manager |
| U1 | **Awaiting Lee.** Checkbox lists stay as today's form control: role sections (I04) and Update roles (I03) use today's `RadzenCheckBoxList`, drawn as one control (not bulk selection, so parked B7 doesn't apply) (batch 5, `mockups/admin/FLAGS.md`) | — | Pending |
| U2 | **Awaiting Lee.** Member types (F17) drawn as roles: a role's own tabs and properties (I04, `p02`); on a member they appear under the account box (`p05`). No new screen, no backend (batch 5, `mockups/admin/FLAGS.md`) | — | Pending |
| U3 | **Awaiting Lee.** Members (I06) drawn as users in a member role: the real `UserEditor` (`p05`); no Account tab, no Roles row (roles change in Update roles) (batch 5, `mockups/admin/FLAGS.md`) | — | Pending |
| U4 | **Awaiting Lee.** Account box and header tabs: role tabs sit in the header as on the content editor; the account card sits above each tab's card, so it shows on every tab as today; "Last updated" moves to the header meta line (batch 5, `mockups/admin/FLAGS.md`) | — | Pending |
| U5 | **Decided.** The recycle bin is a link pinned to the bottom of the sidebar with a count badge, as on `s07-a`, in both the Content and Media sidebars; not a sidebar group (R2.9; batch 5 `p08-a`…`p08-j`, redrawn 30 Nov) | 30 Nov 2026 | Lee, 30 Nov 19:15, via Jarvis, verified by DM |
| U6 | **Awaiting Lee.** Binned items have no "Create under" (+): since U5 they are rows in the bin page (`p08-g`), not tree nodes, and each row shows the ⋯ menu only (Restore; Delete, or Delete permanently for media) (batch 5, `mockups/admin/FLAGS.md`) | — | Pending |
| C1 | **Awaiting Lee.** Audit log wording drawn as stored by Core ("Recycle Binned" etc.); a sentence-case rewording needs a Core string change (Dev decision; old rows wouldn't change) (batch 5, `mockups/admin/FLAGS.md`) | — | Pending |
| C2 | **Awaiting Lee.** Delete user confirm drops "To stop someone signing in but keep the account, lock it instead." (there is no lock action; dead-UI rule) (batch 5, `mockups/admin/FLAGS.md`) | — | Pending |
| C3 | **Awaiting Lee.** Restore panel primary: "Save" drawn as "Restore" (batch 5, `mockups/admin/FLAGS.md`) | — | Pending |
| C4 | **Awaiting Lee.** Dictionary create button: "Create Dictionary" drawn as "Create dictionary item" (batch 5, `mockups/admin/FLAGS.md`) | — | Pending |
| C5 | **Awaiting Lee.** Delete language confirm OK button: "Delete" drawn as "Delete language" (batch 5, `mockups/admin/FLAGS.md`) | — | Pending |
| C6 | **Awaiting Lee.** Global settings labels and descriptions drawn in sentence case with tightened descriptions (facts unchanged) (batch 5, `mockups/admin/FLAGS.md`) | — | Pending |
| C7 | **Awaiting Lee.** Recycled-item notice: "cannot" drawn as "can’t" (batch 5, `mockups/admin/FLAGS.md`) | — | Pending |
| D1 | **Awaiting Lee.** Media dashboard Size shown as KB/MB instead of raw bytes (display only) (batch 5, `mockups/admin/FLAGS.md`) | — | Pending |
| D2 | **Awaiting Lee.** Max upload file size shows a "bytes · 20 MB" reading after the numeric box (display only; stored value stays in bytes) (batch 5, `mockups/admin/FLAGS.md`) | — | Pending |
| S1 | **Awaiting Lee.** `t03-a` (batch 4) is superseded by `f10-a`: Content picker "Content types" is today's vertical `RadzenCheckBoxList` (not chips with "Done"), and the footer is Cancel + Save (`AdminFooterActions`); t03-a's files are unchanged and marked replaced (batch 6, `mockups/editor-settings/FLAGS.md`) | — | Pending |
| S2 | **Awaiting Lee.** Label above the control in settings panels: the real forms use `EditorRow` (label column + control); inside the M/L side panels batch 6 stacks the label above the control (rule in `zauber-b6.css`; batch 5 uses the same rule for small panels) (batch 6, `mockups/editor-settings/FLAGS.md`) | — | Pending |
| S3 | **Awaiting Lee.** Mobile `RadzenNumeric`: Radzen's stacked arrows are about 24×21 px; at ≤768 px batch 6 draws them side by side at 44×44 in batch-local CSS. Proposal: move the rule into `mockups/css/zauber-components.css` so every numeric on mobile passes (batch 6, `mockups/editor-settings/FLAGS.md`) | — | Pending |
| S4 | **Awaiting Lee.** The "These settings belong to … on Article only." line (from t03-a) is kept on every form (batch 6, `mockups/editor-settings/FLAGS.md`) | — | Pending |
| S5 | **Awaiting Lee.** Tags settings: `TagEditor` saves an add, rename or remove straight away (site-wide), not with the form's Save. Remove asks "Are you sure?" with Yes / No (breaks the verb-label rule); copy proposal "Remove tag" / "Cancel"; help text says this in words (batch 6, `mockups/editor-settings/FLAGS.md`) | — | Pending |
| S6 | **Awaiting Lee.** Checkbox list Data tab: only "Manual data" is drawn; the "Datasource" view (data-source dropdown plus "Clear") isn't drawn as its own state. `ListPropertySettings` (Checkbox, Dropdown, Radio button lists) and `TextContentSettings` (Textbox, Text area) are drawn once each (batch 6, `mockups/editor-settings/FLAGS.md`) | — | Pending |
| B6-C1 | **Awaiting Lee.** (batch 6 FLAGS C1; not batch 5's C1) Settings labels in sentence case ("Max Allowed Items" → "Max allowed items"; "Amount Of Stars" → "Amount of stars") and descriptions tightened without changing facts (resx only) (batch 6, `mockups/editor-settings/FLAGS.md`) | — | Pending |
| B6-C2 | **Awaiting Lee.** (batch 6 FLAGS C2; not batch 5's C2) Colour spelling: RTE labels keep the code's US "Background Color" / "Font Color"; Editor notes reads "Background colour" (UK, per the guide). One spelling must be picked for the resx (batch 6, `mockups/editor-settings/FLAGS.md`) | — | Pending |
| B6-R2 | **Awaiting Lee.** (batch 6 FLAGS R2) Rich text editor "Images" row has hard-coded English (`Name="Images"`, "Insert an image (requires upload config)") and isn't in the resx; every other row is localised (batch 6, `mockups/editor-settings/FLAGS.md`) | — | Pending |

## How to update this file
1. **When you start a task:** set its Status to *In progress*.
2. **When it's finished:** set it to *Done* only when its acceptance test passes locally and the test name in the row exists in the codebase.
3. **If the work changes the size or the dependencies:** change the row and say why in the Progress log in `UI-UX-GUIDE.md`.
4. **New tasks:** take the next ID in the phase (for example R3.19). Never reuse an ID.
5. **Commit:** commit this file with the work it describes, on `rework-2026`. Never push.
