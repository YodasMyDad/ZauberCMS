# Item 11: "feature not present" screens (list only, no UI)

SCREENS.md's hard rule (Lee, 16:04) says a screen marked **Feature not present** gets **no UI and no mock-up** until Lee approves the feature. None of the rows below says otherwise, so none is drawn. This file is the list, read from `../../SCREENS.md` on 30 Nov.

| ID | Screen | What ZauberCMS has today instead | Drawn where |
|---|---|---|---|
| C17 | Save and preview / Preview on site | Nothing; save, then open the page. **Approved 30 Nov (SB1): to be drawn in M3.5, built in R3.12** | — |
| C18 | Schedule publish | Nothing | — |
| C19 | Publish with descendants | Nothing. **Approved 30 Nov (SB2): to be drawn in M3.5, built in R3.13** | — |
| C20 | Create from blueprint / blueprints | Nothing (SCREENS.md: "Recommended: drop") | — |
| F15 | Data types (list and editor) | Editor settings per property (F09/F10). Shared data types: dropped by Lee (30 Nov 19:14, B9) | F10 forms: batch 6 `f10-*` |
| F16 | Media types (list and editor) | `MediaType` is a fixed enum (Folder, Image, Video, Audio, PDF, Document, Spreadsheet, Presentation, Archive, Text, Unknown) | It appears as a choice in Media picker settings (`f10-k`) and as G01's Type column (batch 5 `p09-a`) |
| F17 | Member types | A role's own tabs and properties (I04) | Batch 5 `p02-a`, `p02-b` |
| H06 | System log viewer (application logs) | The audit log (H05) | Batch 5 `p07-a`, `p07-b` |
| I05 | Invite user | Nothing; registration (H02 Identity) or creating a user | — |
| I06 | Members as a separate section | Users in member roles (I02–I04) | Batch 5 `p05-*` |
| I07 | Granular permissions (per node, per action) | Section access per role, and per-page "Public access" for members | Batch 5 `p04-f`, `p04-g` |

Each of these needs Lee's approval and, apart from C20 (drop), new backend. If one is approved, it gets the next B number (B12 onwards) and a scope mock-up.
