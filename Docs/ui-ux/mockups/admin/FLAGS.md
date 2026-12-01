# Batch 5 flags (items 1–9)

> **Status (30 Nov 2026 review):** every flag here now has a decision in [ROADMAP.md](../../ROADMAP.md) → "Decision register". Where this file says "awaiting Lee" or "recommend", the register wins.

Pending with Lee unless marked otherwise. No flag here is approved; an agent's say-so is not Lee's approval.

## New backend
- **None.** No magenta marker is drawn in batch 5, and the B# series stays at B11. The next new-backend item will be B12.

## Decisions for Lee / Dev Mgr
- **U1. Checkbox lists stay as today's form control.** Role sections (I04) and Update roles (I03) use today's `RadzenCheckBoxList`, drawn as one control. This is a form control, not bulk selection: there are no row checkboxes, select-all or bulk bar anywhere, so parked B7 doesn't apply. It follows Dev Mgr's "draw as today's" (the same call as T1). Update roles is vertical, as `Orientation.Vertical` in `UpdateRoles.razor`. Role sections are horizontal (`Orientation.Horizontal` in `RoleEditor.razor`).
- **T1 (Lee, 19:14: chips for Structure › Allowed child content types only).** Every other multi-select stays today's ListBox. Batch 5 draws no chips. The only "chip" in the HTML is `zt-chip`, the editor chip in the t01/s06 PropertyEditor row.
- **U2. Member types (F17) are drawn as roles.** ZauberCMS has no member types. A role's own tabs and properties (`RoleEditor.razor`, row I04) do that job. p02 draws them with the exact s06/t01 PropertyEditor row. On a member, those tabs appear under the account box (p05). This needs no new screen and no backend.
- **U3. Members (I06) are drawn as users in a member role.** p05 is the real `UserEditor`: name in the header, then Email and Admin language (the AdminBox), then the role's tabs. There is no "Account" tab and no "Roles" row; roles change in Update roles.
- **U4. Account box and header tabs.** The real UserEditor puts the role tabs inside the box, under the account fields. The shared surface puts tabs in the header, as on the content editor. The account card sits above each tab's card, so it shows on every tab, as it does today. "Last updated" moves to the header meta line, as on content.
- **U5. Recycle bin in the sidebar: RESOLVED (Lee, 30 Nov 19:15).** The bin is the link pinned to the bottom of the sidebar with a count badge, exactly as s07-a, in both Content and Media. It is never a tree group. Opening it lists the binned items in the workspace (`p08-g`), with the link shown as current; each row keeps a Restore / Delete menu, the same in both bins (`p08-c`, `p08-d`), and an item still opens read-only with Restore (`p08-a`, `p08-b`). The bin root's action is Empty recycle bin in both bins (content's was labelled "Delete All"), a light red button in the bin page's header (guide §6.1), shown only when the bin has items; plugin menu items on the bin's top-level node go in an "Actions ▾" beside it, only when there are any (RV-28, M3.8). Empty: no badge, no header action, the empty state with its help line (`p08-h`, media `p08-k`). Since M3.8 the bin page also has `p08-l` (an item with descendants), `p08-m` (a second page), `p08-n` (the Empty recycle bin confirm) and `p08-o` (the Delete confirm). Mobile: the drawer with the link at its foot (`p08-i`) and the list (`p08-j`). The badge is a plain number from existing tree data (`TreeLevel.TotalItems`): no new backend. Fixed once in the shared sidebar (`../css/zauber-components.css` current style; main `02b-tree-states` redrawn the same way). p08-a to p08-e were re-rendered; p08-f's pixels did not change at 390, so its PNGs were kept. Design's before copies stay in Design Manager's working folder.
- **U6. Binned items have no "Create under" (+).** Since U5 they are rows in the bin page, not tree nodes. Each row shows the ⋯ menu only: Restore and Delete, in both bins (media's "Delete permanently" became "Delete", RV-28).

## Copy flags (resx text only; no backend)
- **C1. Audit log wording** is written by Core (`AuditExtensions.ActionWording`, `ContentService.AddAuditIfUser`) as "{Name} Updated X", "Recycle Binned", "Language (de-AT)". It is drawn **as stored**, because it is data. A sentence-case rewording needs a Core string change, which needs Dev's decision. The old rows wouldn't change.
- **C2. Delete user confirm.** The real text ends "To stop someone signing in but keep the account, lock it instead." The admin has no lock action, so the drawn copy drops that sentence (dead-UI rule).
- **C3. Restore panel primary.** Real: "Save". Drawn: "Restore".
- **C4. Dictionary create button.** Real: "Create Dictionary". Drawn: "Create dictionary item".
- **C5. Delete language confirm.** Real OK button: "Delete". Drawn: "Delete language".
- **C6. Global settings labels and descriptions** are title case in the resx ("Max Upload File Size"). They are drawn in sentence case with the descriptions tightened. Facts are unchanged; the IP-list "empty = any" behaviour is confirmed in `AdminAccessMiddleware`.
- **C7. Recycled-item notice.** Real: "It cannot be changed here." Drawn: "can’t".

## Small display changes (no new data)
- **D1. Media dashboard Size.** Real shows raw bytes; drawn formatted as KB/MB.
- **D2. Max upload file size** shows a "bytes · 20 MB" reading after the numeric box. It is display only; the stored value stays in bytes.

## Not drawn (hard rule: feature not present, no UI until Lee approves)
- **F16 Media types:** `MediaType` is a fixed enum (Folder, Image, Video, Audio, Pdf, Document, Spreadsheet, Presentation, Archive, Text, Unknown). It shows only as the Type thumbnail column (p09) and indirectly through Allowed file types (p06-a).
- **F17 Member types** and **I06 Members section:** see U2 and U3. No separate screens.
- **H06 System log viewer:** not present. "Logs" is drawn as the audit log (H05).

## Follow-ups outside batch 5 (reported, not fixed)
- **s11-a** (`../screens-05-12/`) drew "Default language" as a dropdown; the real control is a RadzenTextBox with MaxLength 14. **Fixed** in the next round.
- **Header logo tap target (fixed in the next round: `min-width: 44px` in `../css/zauber-components.css`).** The shared `.zauber-brand` measures **43.56 × 44 px** at 390 and 375 (Playwright `getBoundingClientRect`). That is 0.44 px under the 44 px house rule; WCAG 2.2 AA 2.5.8 (24 px) passes. Batch 4's README called it "exactly 44x44 (a pass)", which is wrong. The fix belongs in `../css/zauber-components.css` (a min-width of 44px). Batch 5 doesn't override shared CSS, so its pages stay byte-aligned with the main mock-ups.
- **SCREENS.md F17 note** points to "(G04)" for role tabs. G04 is the parked media bulk bar; the row that holds role tabs is **I04**. (Fixed in `../../SCREENS.md`.)
