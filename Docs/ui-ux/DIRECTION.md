# ZauberCMS backoffice: target direction (Stage 1)

Design Manager, Mon 30 Nov 2026. Scope: admin/backoffice only, branch `rework-2026` (audit at commit `fee5f1f`). Specs only; nothing is built until Lee approves.
**Status (1 Dec 2026):** the design track is finished. This direction carried through every batch, and every mock-up is approved (`README.md`); the mock-ups are frozen (`mockups/src/README.md`). Where this Stage 1 text differs from a later call, `UI-UX-GUIDE.md` and the `ROADMAP.md` decision register win.
Base: **Radzen.Blazor 13.4.0, free Standard theme** plus our own tokens (`tokens/overrides.css`). No premium theme (Lee confirmed 30 Nov 15:40).
Benchmarks: Umbraco 14–17 backoffice (live 17.8.2 screenshots in `reference/`), Linear, Stripe dashboard, Shopify Polaris.

## Character
Calm, editorial and precise. Neutral cool surfaces, one confident accent, sentence case throughout, flat in the page, and elevation only on things that float. The content is the loudest thing on screen; the chrome steps back.
It replaces stock Material 2: no purple/pink, no UPPERCASE letter-spaced buttons, no Material shadows on every card.

## Type
- **Inter Variable**, self-hosted from Radzen.Blazor's own `fonts/InterVariable.woff2`, so there's no new font dependency or CDN.
- Seven roles only. **Display 24/32 600** is used once, for the workspace name. **Title 18/26 600** for page and panel titles. **Heading 15/22 600** for card headlines and the sidebar title. **Body 14/20 400** for values, tree rows and buttons (500). **Label 14/20 500** for property labels, which are quieter than today's 600 and so no longer shout. **Small 13/18** for help, meta and breadcrumb. **Caption 12/16 600** for group titles and badges.
- Tabular numerals for dates, counts and IDs. GUIDs use the system monospace.

## Colour
- **Surfaces.** Light uses canvas `#F4F5F7`, cards `#FFFFFF` and the sidebar `#F9FAFB`. Dark uses `#0F1117`, `#171A22` and `#13151C`. One set of semantic tokens drives both modes.
- **Accent: Zauber blue.** `#3B55E6` light and `#4A63E8` dark (fill), with `#9AABFF` for dark text and links. It's used for primary actions, selection bars, focus and links. Nothing else is blue.
- **Header:** ink `#121527`, dark in both modes, like Umbraco. The logo star is amber `#F2B544`, and it's the only place that colour appears.
- **Status:** positive green (only **Save and publish**, published), amber (unsaved changes, draft), red (errors, destructive). Status always comes as a tint plus a dot or icon, never colour alone.
- Every pair is measured in `contrast.md`: **104 pairs, 0 failures** (WCAG 2.2 AA, both modes).

## Density and space
- 4px base scale (`--zauber-space-1…10`). One system replaces today's Tailwind, `rz-p-*` and unitless `Gap` mix.
- Controls are 36px (32px small). Tree rows are 32px. The header is 56px. The workspace header and footer are 64px each.
- Property rows use a 240px label column and a fluid editor, with 20px vertical padding and a hairline between rows. Below 768px they stack.

## Elevation
- Page level: none. Cards are white with a 1px `#E4E6EB` hairline and a radius of 8.
- Level 2 is for menus, popovers and toasts: a soft two-layer shadow plus a 1px ring.
- Level 3 is for side panels and dialogs, over a 48% ink scrim.
- Radii: 4 (badges), 6 (controls, rows), 8 (cards, menus), 12 (dialogs).

## Iconography
- One family: **Material Symbols Outlined**, which Radzen ships. Weight 400, optical size 20.
- 20px in the UI and 18px in the tree and menus. Icons always sit next to a label, except in icon buttons with an `aria-label`.
- No second icon set (audit L8).

## Shell
- **Header (56px).** The logo, then the sections as real links (`<a href>` with `aria-current`) with a 3px indicator bar. Then the appearance toggle and the account menu. No search and no help: neither is in this programme (ROADMAP SB5, SB10).
- **Landmarks.** There's a skip link, and `banner`, `navigation` and `main` roles are passed through `@attributes`.
- **Sidebar (296px, resizable 240–480px, Dev Mgr 30 Nov).** Truncated node names show the full name in a tooltip (`title`). It sits on surface-alt, with the section title and its "…"/"+" actions at the top and the Recycle bin pinned at the bottom with a count.

## Tree
- **Rows:** full-width 32px rows. Indentation is 16px per `aria-level` and is pure CSS, so `RadzenTree` keeps its keyboard model.
- **Hover/focus:** shows **"…" (entity actions)** and **"+" (create)** as 24px targets inside the `RadzenTreeLevel` template.
- **Selected:** accent tint, a 3px bar and weight 500.
- **States:**
  - Unsaved: an amber dot with a text alternative.
  - Draft: italic secondary text.
  - Scheduled or protected: 16px icons.
  - Loading: skeleton rows, shown after 300 ms.
  - Empty: a compact empty state with Create.
  - Paging: a "Show N more" row.
- Everything is drawn in `mockups/png/02b-tree-states-*`.

## Workspace
- **Header band.** Back, a type icon tile, and the **name as a borderless display input** that shows a border on hover and focus. Then the status (Published badge and "Unsaved changes"), the **views as a segmented control** (Content | Info, `RadzenSelectBar`) and **Actions ▾**.
- **Tabs.** Content-type tabs sit under the header as underline tabs, each with an error-count badge.
- **Property groups are visual only** (Lee, 30 Nov 15:40). The data model has tabs, not groups, so **each existing tab renders as one card** of property rows. No group headings are invented, and there's no data-model change. If groups arrive later, each group becomes its own headed card in the same pattern.
- **Picked items** (media, content, members) share one card with a thumbnail or icon, name, meta and inline actions.
- **Footer action bar (64px, full width, sticky).**
  - Left: the breadcrumb.
  - Right: a "Ctrl S to save" hint, then **Save and preview** (tertiary), **Save** (secondary) and **Save and publish ▾** (positive split). Its menu opens upward: Publish with descendants…, Clear changes (only with a saved draft), then Unpublish last (only when the page is published), neutral, with no separator, as Umbraco's publish menu (ROADMAP RV-24, 1 Dec). Save and preview and Publish with descendants came back as R3.12 and R3.13 (RV-30, RV-31); Schedule publish is not in this programme (SCREENS.md C18).
  - `scroll-padding-bottom` keeps focused fields clear of the bar (SC 2.4.11).
- **Validation.** There's an error summary at the top with links to each field, an inline message under the field, a red 2px edge, and count badges on the tabs.
- **Info view.** Two columns. On the left are Links (URL, culture, redirects) and a History timeline (avatar, who, action badge, note, time, version menu, Roll back). On the right are General (status, dates with "by", content-type and template links, ID with copy) and Referenced by. It's read-only: Created is no longer an editable date picker.

## Mobile (≤768px, Radzen's own `.rz-sidebar-responsive` breakpoint)
- **Header.** Menu button, the logo mark and the current section name, then the account avatar. The appearance toggle moves into the account menu. Every touch target on the mobile screens is 44px or larger (checked in the browser at 390 and 375).
- **Navigation drawer.** The sidebar becomes an overlay drawer (`min(336px, 88vw)`) under the header with a 48% scrim. Its top row is the five sections as icon-and-label tiles, then the section's tree with 44px rows. There's no hover on touch, so every row shows its "…" as a 44px target, and Create moves into that menu. Recycle bin stays pinned at the bottom. Drawn in `02c-shell-mobile-390-drawer-*`.
- **Workspace.** The header stacks: back plus name, then status, then the Content | Info segmented control and Actions. Tabs stay in one row with 44px targets. Property rows stack label over editor. The footer keeps Save and a full-width Save and publish split; the breadcrumb and shortcut hint drop. Drawn in `02d-shell-mobile-390-workspace-light`.

## Buttons
| Role | Radzen | Use |
|---|---|---|
| Primary | `ButtonStyle.Primary`, Filled | One per view: Create, Submit in panels |
| Publish | `ButtonStyle.Success`, Filled / SplitButton | Save and publish only |
| Secondary | `ButtonStyle.Base`, Outlined | Save, Cancel, Roll back |
| Tertiary | `ButtonStyle.Base`, Text | Save and preview, toolbar actions, icon buttons |
| Danger | `ButtonStyle.Danger`, Filled (confirm) / Flat + Lighter (toolbar) | Delete |

- Two sizes only: md 36 and sm 32.
- Labels are sentence case, weight 500, with no letter-spacing.
- Icons are 18px with a 6px gap.

## States
- **Hover:** a neutral `#EEF0F3` fill (rows, menu items, text buttons), or a darker fill on solid buttons.
- **Focus:** a single **2px ring at 2px offset** (`--rz-outline-*`). It's inset on tree rows and tabs, and uses `#9AABFF` in the dark header. This meets 2.4.11 and the 2.4.13 thickness and contrast.
- **Disabled:** 45% opacity.
- **Busy:** an inline spinner plus the "Saving…" label.
- **Selected:** tint plus bar or underline plus weight. It never relies on colour alone.
- **Motion:** 120 ms for hover, 200 ms for menus and the tree, 280 ms for panels. All of it drops to 0 under `prefers-reduced-motion`.

## Self-critique (what I challenged and changed)
- **Workspace views.** I first drew Content/Info as Umbraco-style icon tabs. Stacked over the content-type tabs, that put two underline indicators on top of each other, so I changed the views to a segmented control.
- **Group cards.** I first drew three invented group cards. Lee then ruled groups visual only, so these became one card per real tab.
- **Contrast fixes.** Dark hover states on primary, positive and danger first went lighter and failed white-text contrast (3.3–4.1:1). They now go darker. The light input border failed on the canvas (2.93:1) and was darkened to `#848A9A`.
- **Tree actions** show only on hover and focus, not on the selected row, so long names keep their width.

## Weak spots (honest)
- On mobile the page name is a single-line input, so long names truncate in the header until it's focused. A two-line auto-growing name field would be better, but it isn't a stock Radzen input.
- Long node names still truncate at 296px. The sidebar is resizable, but a tooltip with the full name is needed.
- The underline-tab and tree-row looks rely on a small selector layer over Radzen internals (see `RADZEN-FLAGS.md`). That needs visual snapshots to survive Radzen upgrades.
- Dark mode needs one line of Dev glue: a `data-zauber-theme` attribute set from the same cookie that swaps `standard`/`standard-dark`.
- Only screens 1–4 and the mobile shell are drawn. Side panels, media, dashboards and empty states are Stage 2, after Lee's approval. (Done since: every screen is drawn and approved, 1 Dec; batches 2–12 in `README.md`.)
- The hero image in the mock-ups is an AI-generated stand-in (gptimg) for realistic content. It isn't a ZauberCMS asset.
