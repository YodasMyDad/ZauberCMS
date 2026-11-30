# Reference sources

All 10 screenshots are **LIVE** captures. None are sourced from the web.

- **Instance:** Umbraco CMS 17.8.2, created with `dotnet new umbraco` (.NET 10 SDK), SQLite, unattended install, the Umbraco Starter Kit, telemetry set to Minimal. It ran locally on the Design Manager's box at `https://127.0.0.1:5443` with the .NET dev certificate. A local scratch instance only: nothing was published or exposed.
- **Captured:** 30 Nov 2026 (Europe/London), with Playwright (Chromium), at 1440×900. The mobile shot is 390×844 at 2× (780×1688).
- **Remote content:** the dashboard's news cards are loaded by Umbraco from its own news feed; everything else is the local Starter Kit content.

| File | Shows | Notes |
|---|---|---|
| `raw/u17-tree-entity-actions.png` | Shell, tree, entity actions menu | Hover "…" menu open on Home |
| `raw/u17-workspace-content-view.png` | Content workspace | Group boxes, view switcher |
| `raw/u17-workspace-footer-publish-menu.png` | Footer and Save and publish menu | Menu opens upward |
| `raw/u17-workspace-info-view.png` | Info view | History reflects local publishes made during capture |
| `raw/u17-sidepanel-block-catalogue.png` | Side panel | Block catalogue |
| `raw/u17-sidepanel-stacked.png` | Stacked side panels | Block catalogue › Add Rich Text |
| `raw/u17-media-section-root.png` | Media section root | |
| `raw/u17-media-folder-grid.png` | Media folder card grid | |
| `raw/u17-dashboard-content-welcome.png` | Content dashboard | News cards are remote Umbraco content |
| `raw/u17-mobile-390-workspace.png` | Content workspace at 390px | Umbraco overflows at this width: not a mobile benchmark |

**Gap:** a block editor shown in place inside the workspace couldn't be captured cleanly (the stacked panel covers it); `u17-sidepanel-stacked.png` is the closest view.

`board.png` (2120×1605) combines them; `board.html` and `build_board.py` rebuild it.
