# ZauberCMS admin UI & UX guide

> **Mandatory for any work on the ZauberCMS admin/backoffice UI.** Any agent (Claude Code, Cursor, Codex and so on) or person must read this guide in full before changing an admin screen, and follow it end to end. It's written so you need no other context. Where it points to another file, that file lives in this folder (`Docs/ui-ux/`).

- **Status:** design stage 1 approved by Lee on 30 Nov 2026 (16:02). **The build is not yet approved.** No app code until Lee says go (see §15 and the Progress log, §17).
- **Baseline:** `rework-2026` at `fee5f1f021b5e96336cd7a00e9aa40879a64e51f` (30 Nov 2026).
- **Companion files:**
  - [`ROADMAP.md`](ROADMAP.md): every task, phase by phase, with its status. Update it as you work.
  - [`SCREENS.md`](SCREENS.md): every admin screen and state, with its ID and mock-up status.
  - [`PLAN.md`](PLAN.md): the short plan for Lee.
  - [`AUDIT.md`](AUDIT.md): why this work exists.
  - [`BLOCKLIST-CURRENT.md`](BLOCKLIST-CURRENT.md): how the block list works today.
  - [`DIRECTION.md`](DIRECTION.md): the design direction.
  - [`tokens/`](tokens/): the source of every value.
  - [`contrast.md`](contrast.md): the contrast measurements.
  - [`RADZEN-FLAGS.md`](RADZEN-FLAGS.md): what the design needs from Radzen.
  - [`mockups/`](mockups/): the approved screens.
  - [`reference/`](reference/): the Umbraco captures.

## Contents
1. Purpose, scope and quality bar
2. Hard rules
3. Design principles
4. Token specification
5. Theme architecture
6. Component rules (per Radzen component)
7. Screen specs
8. Block list editor
9. Accessibility
10. Responsive rules
11. Radzen limits and workarounds
12. Feature inventory (what exists behind each control)
13. Phases 0–9 (tasks, backend work, acceptance, done)
14. Testing method
15. Working rules for agents
16. Significant new backend (Lee's scope decisions)
17. Progress and handover log
18. File index

---

## 1. Purpose, scope and quality bar
**Purpose.** Redesign the ZauberCMS admin so it looks and works at the level of Umbraco 17's backoffice ("Bellissima"), on our own design system, without leaving Radzen Blazor.

**Scope**
- **In scope:** the admin/backoffice only. That's everything under `/admin`, the account pages (`/Account/*`), the installer, and the site fallback pages that share the account card (`ZauberCMS.Components/Pages/{NewSite,MissingView,NotFound404}.razor`). The full list is in `SCREENS.md`.
- **Out of scope:** public front-end sites and starter-kit views.
- **UI library:** stays on **Radzen Blazor**. The free **Standard** theme is the base. The guide and mock-ups use **13.4.0**; the version actually used is whatever `Directory.Packages.props` says, and you never hard-code a version in code. On top sits our own **`zauber-theme.css`** layer (tokens + a small selector layer). **No paid premium theme** (Material 3, Fluent, Zen). Lee decided this at 15:40 on 30 Nov.
- **Font:** **Inter Variable**, served from Radzen's own package (`_content/Radzen.Blazor/fonts/InterVariable.woff2`). Nothing is downloaded from a CDN and there's no new licence.
- **Icons:** Material Symbols Outlined, which Radzen already ships. There's no second icon set.
- **Property groups are visual only.** The data model has tabs, not groups. Each existing content-type tab renders as one card. Groups mean **no data-model change** (Lee, 15:40).
- **Branch:** `rework-2026` only. There are no feature branches.

**Quality bar**
- **Umbraco 17-level, enterprise grade, finished to a top London studio's standard.** Every screen must survive a side-by-side with Umbraco 17.8.2 (captures in `reference/`) and with Linear, Stripe and Shopify Polaris.
- **Concretely:**
  - pixel-faithful to the approved mock-up in both themes and at all four widths;
  - zero axe WCAG 2.2 AA failures;
  - every control works end to end;
  - every state is designed: empty, loading, error, read-only, long names, many items, narrow screens and dark mode.

## 2. Hard rules
These override anything else in this guide, and anything a mock-up appears to show.

1. **No dead or placeholder UI ships** (Lee, 30 Nov 16:04). Every control is fully wired to working functionality and tested end to end on the scratch database. A control whose feature isn't built is **left out**. It's never stubbed, never "coming soon" and never disabled for show.
   - The mock-ups draw some of Umbraco's controls that ZauberCMS doesn't have (for example Schedule publish, Create from blueprint, Publish with descendants). They appear in the UI **only** when §12 says *Full*, or when the backend in §16 has been approved and built.
   - Disabled is allowed only for a real, temporary condition, such as "Save" while nothing has changed or while a save is running. When you use it, say why with a tooltip or helper text.
2. **No screen is built without an approved mock-up.** A task moves to *Ready* in `ROADMAP.md` only when every screen ID it lists in `SCREENS.md` has an approved mock-up in light and dark. If a mock-up is missing, stop and ask for one; don't design it in code.
3. **Lee decides scope** for anything in §16 and for every `ROADMAP.md` task marked ⚑ Lee.
4. **Never push, merge or force-push** without Lee's explicit OK. Small local commits on `rework-2026` only.
5. **Values come from the tokens.** Never invent a colour, size, space, radius, shadow, duration or z-index. If you need a new one, add it as a token (§5.5) and record it in the Progress log.
6. **No `!important`, no new inline `Style=`, and no Tailwind spacing or colour utilities in admin markup.** The design-system guard test enforces this.
7. **Local scratch database only.** Never point the app or a test at a live database or the working `app.db`.
8. **Keep `ROADMAP.md` and the Progress log (§17) current.** Update them before you stop, every time.
9. **One editor surface, everywhere** (Lee, 30 Nov 17:13). Every workspace uses the same tab bar, background, group cards and property rows as the content workspace (§6.14). No screen gets its own tab style, its own canvas, or a different card or row. If a screen seems to need one, extend §6.14 instead.

## 3. Design principles
1. **The content is the loudest thing on screen.** The chrome steps back: neutral cool surfaces and hairlines instead of shadows, with one confident accent (Zauber blue).
2. **Calm, editorial, precise.** Sentence case everywhere, no letter-spaced capitals, six type roles and a 4px spacing grid.
3. **One way to do each thing.**
   - one button vocabulary;
   - one side-panel shell;
   - one list style;
   - one empty state;
   - one toast helper;
   - one picked-item card.
   If you're building a second way, stop.
4. **Status is never colour alone.** Always use a tint plus a dot, icon or word.
5. **Flat in the page, elevation only for things that float.** Menus, popovers and toasts are level 2; side panels and dialogs are level 3.
6. **Keyboard first.** Everything a mouse can do, a keyboard can do, with a visible 2px focus ring and a sensible order.
7. **Real data or nothing.** Empty and loading states come from real empty and loading results. Dashboards show only real numbers, and links go only to real screens.
8. **Familiar to Umbraco users.** Use Umbraco 17's patterns (sections, tree with "…" and "+", workspace with views and a sticky footer, stacked side panels). Restyle them to our tokens; don't reinvent them.
9. **Responsive by design.** Every screen works at 390, 768, 1280, 1440 and 1920 wide, with 44px touch targets on small screens.
10. **Honest about limits.** If Radzen can't do something cleanly, follow §11. Don't hack around it with `!important` or by copying Radzen internals.

## 4. Token specification
**The source of truth** is `tokens/tokens.json`, with explanations in `tokens/tokens.md`. The implementation is `tokens/overrides.css`, which becomes `zauber-theme.css` (§5). The tables below are copied from those files exactly. If they ever disagree, `tokens.json` wins: fix this guide in the same commit.

**How tokens are named**
- Our tokens are CSS custom properties named `--zauber-<group>-<name>`. The tables drop the `--zauber-` prefix: `color-canvas` means `--zauber-color-canvas`.
- **Dark values** apply under `:root[data-zauber-theme="dark"]` (§5.3).
- **"Radzen variables it drives"** lists the `--rz-*` variables that `zauber-theme.css` sets from the token, so Radzen components pick it up with no selector overrides.

**Known value mismatch to fix during the build.**
- The mock-up component CSS uses `rgba(10, 12, 17, 0.48)` for the mobile drawer scrim (`mockups/css/zauber-components.css`).
- The token `color-scrim` is `rgba(13,15,24,0.48)` in light and `rgba(0,0,0,0.6)` in dark.
- **Use the token.**
- Likewise, `RADZEN-FLAGS.md` flag 5 says the name field is 22px/600. The token `type-display` is **600 24px/32px**, and the token wins.

### 4.1 Colour (light and dark)
| Token (`--zauber-*`) | Light | Dark | Radzen variables it drives | Use |
|---|---|---|---|---|
| `color-canvas` | `#F4F5F7` | `#0F1117` | `--rz-body-background-color` | Page background behind cards (RadzenBody). |
| `color-surface` | `#FFFFFF` | `#171A22` | `--rz-base-background-color`, `--rz-card-background-color`, `--rz-input-background-color`, `--rz-input-hover-background-color`, `--rz-input-focus-background-color`, `--rz-tabs-background-color`, `--rz-tabs-tab-selected-background-color`, `--rz-dialog-background-color`, `--rz-dialog-title-background-color`, `--rz-panel-background-color` | Cards, workspace header band, footer, inputs, dialogs. |
| `color-surface-alt` | `#F9FAFB` | `#13151C` | `--rz-sidebar-background-color`, `--rz-tree-background-color`, `--rz-card-flat-background-color`, `--rz-input-disabled-background-color` | Tree sidebar, flat cards, disabled inputs. |
| `color-surface-raised` | `#FFFFFF` | `#1F2330` | `--rz-dropdown-open-background-color`, `--rz-menu-background-color` | Menus, popovers, split-button menu (with elevation-2). |
| `color-surface-hover` | `#EEF0F3` | `#252A37` | `--rz-tree-node-hover-background-color`, `--rz-menu-item-hover-background-color`, `--rz-dropdown-item-hover-background-color`, `--rz-button-base-background-color` | Hover fill for rows, menu items, text buttons. |
| `color-divider` | `#E4E6EB` | `#2A2E3A` | `--rz-base-200` | Hairlines: card borders, header/footer rules, table rows. Decorative, not a control boundary. |
| `color-border-control` | `#848A9A` | `#737B8E` | — (used by the component layer / composed components) | Input, checkbox and outlined-button borders (WCAG 1.4.11 ≥3:1). |
| `color-border-control-hover` | `#5B6170` | `#9AA1B1` | — (used by the component layer / composed components) | Input border on hover. |
| `color-text-title` | `#12141C` | `#F2F3F6` | `--rz-text-title-color` | Workspace name, card headings, selected header tab. |
| `color-text` | `#2B2F3A` | `#DADDE5` | `--rz-text-color`, `--rz-input-value-color`, `--rz-menu-item-color`, `--rz-tabs-tab-color`, `--rz-grid-cell-color`, `--rz-button-base-color` | Body text, values, menu items. |
| `color-text-secondary` | `#555B6A` | `#A3A9B8` | `--rz-text-secondary-color` | Help text, meta, unselected icons. |
| `color-text-tertiary` | `#60667A` | `#8C93A3` | `--rz-text-tertiary-color`, `--rz-input-placeholder-color`, `--rz-tree-node-toggle-color` | Placeholders, captions, tree carets. Still ≥4.5:1. |
| `color-text-disabled` | `#8A90A0` | `#6E7588` | `--rz-text-disabled-color` | Disabled text only (exempt from 1.4.3). |
| `color-accent` | `#3B55E6` | `#4A63E8` | `--rz-primary`, `--rz-secondary`, `--rz-info`, `--rz-splitbutton-background-color` | Primary actions, selected indicators, links on light. |
| `color-accent-hover` | `#2F47CC` | `#3F59DA` | `--rz-primary-dark`, `--rz-secondary-dark`, `--rz-info-dark`, `--rz-primary-light`, `--rz-secondary-light`, `--rz-info-light` | Hover on primary fill. |
| `color-accent-pressed` | `#263CB0` | `#3650CC` | `--rz-primary-darker`, `--rz-secondary-darker`, `--rz-info-darker` | Pressed primary. |
| `color-accent-text` | `#3348D1` | `#9AABFF` | `--rz-link-color` | Links and accent-coloured text on surfaces. |
| `color-accent-tint` | `#ECEFFE` | `#232A4A` | `--rz-primary-lighter`, `--rz-secondary-lighter`, `--rz-info-lighter`, `--rz-tree-node-selected-background-color`, `--rz-dropdown-item-selected-background-color`, `--rz-dropdown-item-selected-hover-background-color` | Selected row fill (tree, list, menu). |
| `color-on-accent` | `#FFFFFF` | `#FFFFFF` | `--rz-on-primary`, `--rz-on-primary-dark`, `--rz-on-primary-darker`, `--rz-on-secondary`, `--rz-on-info` | Text and icons on accent fill. |
| `color-on-accent-tint` | `#2236B0` | `#C3CCFF` | `--rz-on-primary-lighter`, `--rz-on-secondary-lighter`, `--rz-on-info-lighter`, `--rz-tree-node-selected-color`, `--rz-dropdown-item-selected-color`, `--rz-dropdown-item-selected-hover-color` | Text on the selected tint. |
| `color-positive` | `#0E7A46` | `#13804B` | `--rz-success`, `--rz-success-light` | Save and publish fill; published dot. |
| `color-positive-hover` | `#0B6B3D` | `#0F7343` | `--rz-success-dark` | Hover on positive fill. |
| `color-positive-pressed` | `#095A33` | `#0D6B3E` | `--rz-success-darker` | Pressed positive. |
| `color-positive-text` | `#0E7A46` | `#5FD394` | — (used by the component layer / composed components) | Positive text on surfaces. |
| `color-positive-tint` | `#E7F4EC` | `#14301F` | `--rz-success-lighter` | Published badge fill, success toast. |
| `color-on-positive-tint` | `#0B5E36` | `#8EE3B4` | `--rz-on-success-lighter` | Text on positive tint. |
| `color-danger` | `#C62B3B` | `#D0384A` | `--rz-danger`, `--rz-danger-light` | Destructive confirm fill; error borders. |
| `color-danger-hover` | `#A82331` | `#B92E3F` | `--rz-danger-dark`, `--rz-danger-darker` | Hover on danger fill. |
| `color-danger-text` | `#C62B3B` | `#FF8A95` | — (used by the component layer / composed components) | Error messages, destructive menu items. |
| `color-danger-tint` | `#FCECEE` | `#3A1A1F` | `--rz-danger-lighter` | Error summary, invalid tab badge. |
| `color-on-danger-tint` | `#A3202F` | `#FFB3BA` | `--rz-on-danger-lighter` | Text on danger tint. |
| `color-warning` | `#B26A00` | `#F5B454` | `--rz-warning`, `--rz-warning-light`, `--rz-warning-dark`, `--rz-warning-darker` | Warning icon, unsaved-changes dot. |
| `color-warning-tint` | `#FFF4E0` | `#33260F` | `--rz-warning-lighter` | Draft/unsaved badge fill. |
| `color-on-warning-tint` | `#7A4800` | `#F8CD86` | `--rz-on-warning-lighter` | Text on warning tint. |
| `color-header-bg` | `#121527` | `#0A0C11` | `--rz-header-background-color` | 56px section header. |
| `color-header-text` | `#A9AFC2` | `#A9AFC2` | `--rz-header-color` | Unselected section links, header icons. |
| `color-header-text-active` | `#FFFFFF` | `#FFFFFF` | — (used by the component layer / composed components) | Selected section link. |
| `color-header-hover` | `#1E2236` | `#171A24` | — (used by the component layer / composed components) | Header link/icon hover fill. |
| `color-header-indicator` | `#8D9BFF` | `#8D9BFF` | — (used by the component layer / composed components) | 3px selected-section bar. |
| `color-spark` | `#F2B544` | `#F2B544` | — (used by the component layer / composed components) | Logo star only. Never a UI colour. |
| `color-focus` | `#3B55E6` | `#9AABFF` | `--rz-outline-color` | Focus ring on surfaces. |
| `color-focus-on-dark` | `#9AABFF` | `#9AABFF` | — (used by the component layer / composed components) | Focus ring inside the dark header. |
| `color-scrim` | `rgba(13,15,24,0.48)` | `rgba(0,0,0,0.6)` | — (used by the component layer / composed components) | Backdrop behind side panels and dialogs. |

### 4.2 Neutral ramp (Radzen `--rz-base-*`)

| Step | Light | Dark | Why |
|---|---|---|---|
| 50 | `#FFFFFF` | `#F2F3F6` |  |
| 100 | `#F4F5F7` | `#DADDE5` | light body bg |
| 200 | `#E4E6EB` | `#C4C8D2` | light dividers |
| 300 | `#D5D8DF` | `#A3A9B8` |  |
| 400 | `#B4B9C4` | `#8C93A3` |  |
| 500 | `#848A9A` | `#737B8E` | control borders (both) |
| 600 | `#60667A` | `#2A2E3A` |  |
| 700 | `#555B6A` | `#1F2330` |  |
| 800 | `#2B2F3A` | `#171A22` | light text / dark surface |
| 900 | `#12141C` | `#0F1117` | light title / dark canvas |


### 4.3 Type
Six roles plus the font settings. Use tabular numerals (`font-variant-numeric: tabular-nums`) for dates, counts and IDs, and the system monospace for GUIDs. Buttons use `type-body` at weight 500.

| Token (`--zauber-*`) | Light | Dark | Radzen variables it drives | Use |
|---|---|---|---|---|
| `font-sans` | `"Inter", "Segoe UI", system-ui, -apple-system, sans-serif` | same | `--rz-text-font-family` | Inter Variable, self-hosted from Radzen.Blazor's own fonts folder. |
| `font-features` | `"cv11", "ss01"` | same | — (used by the component layer / composed components) | Inter single-storey a off; open digits. Applied on body. |
| `type-display` | `600 24px/32px` | same | — (used by the component layer / composed components) | Workspace name (borderless input). letter-spacing -0.015em. |
| `type-title` | `600 18px/26px` | same | `--rz-dialog-title-font-size` | Page title on non-workspace pages, side-panel and dialog titles. |
| `type-heading` | `600 15px/22px` | same | `--rz-text-subtitle1-font-size` | Card (group) headline. |
| `type-body` | `400 14px/20px` | same | `--rz-body-font-size`, `--rz-input-font-size` | Body, values, tree rows, buttons (500). |
| `type-label` | `500 14px/20px` | same | — (used by the component layer / composed components) | Property label. Quieter than the old 600. |
| `type-small` | `400 13px/18px` | same | — (used by the component layer / composed components) | Help text, meta, breadcrumb, timeline detail. |
| `type-caption` | `600 12px/16px` | same | `--rz-text-caption-font-size`, `--rz-badge-font-size` | Sidebar group titles, badges, column headers. Sentence case, +0.01em. |

### 4.4 Spacing (4px base)
The only spacing in admin markup. It replaces Tailwind `p-*`/`gap-*`, Radzen `rz-p-*` utilities and unitless `Gap` values.

| Token (`--zauber-*`) | Light | Dark | Radzen variables it drives | Use |
|---|---|---|---|---|
| `space-1` | `4px` | same | — (used by the component layer / composed components) | 4px base scale. Replaces Tailwind p-*/gap-*, rz-p-* and RadzenStack Gap mixes. |
| `space-2` | `8px` | same | — (used by the component layer / composed components) | 4px base scale. Replaces Tailwind p-*/gap-*, rz-p-* and RadzenStack Gap mixes. |
| `space-3` | `12px` | same | — (used by the component layer / composed components) | 4px base scale. Replaces Tailwind p-*/gap-*, rz-p-* and RadzenStack Gap mixes. |
| `space-4` | `16px` | same | — (used by the component layer / composed components) | 4px base scale. Replaces Tailwind p-*/gap-*, rz-p-* and RadzenStack Gap mixes. |
| `space-5` | `20px` | same | — (used by the component layer / composed components) | 4px base scale. Replaces Tailwind p-*/gap-*, rz-p-* and RadzenStack Gap mixes. |
| `space-6` | `24px` | same | — (used by the component layer / composed components) | 4px base scale. Replaces Tailwind p-*/gap-*, rz-p-* and RadzenStack Gap mixes. |
| `space-7` | `32px` | same | — (used by the component layer / composed components) | 4px base scale. Replaces Tailwind p-*/gap-*, rz-p-* and RadzenStack Gap mixes. |
| `space-8` | `40px` | same | — (used by the component layer / composed components) | 4px base scale. Replaces Tailwind p-*/gap-*, rz-p-* and RadzenStack Gap mixes. |
| `space-9` | `48px` | same | — (used by the component layer / composed components) | 4px base scale. Replaces Tailwind p-*/gap-*, rz-p-* and RadzenStack Gap mixes. |
| `space-10` | `64px` | same | — (used by the component layer / composed components) | 4px base scale. Replaces Tailwind p-*/gap-*, rz-p-* and RadzenStack Gap mixes. |

### 4.5 Radii
| Token (`--zauber-*`) | Light | Dark | Radzen variables it drives | Use |
|---|---|---|---|---|
| `radius-sm` | `4px` | same | `--rz-badge-border-radius` | Badges, checkboxes, skeleton bars. |
| `radius-md` | `6px` | same | `--rz-border-radius`, `--rz-button-border-radius`, `--rz-input-border-radius`, `--rz-tree-node-selected-border-radius`, `--rz-splitbutton-border-radius`, `--rz-chip-border-radius`, `--rz-tabs-border-radius` | Buttons, inputs, tree rows, menu items. |
| `radius-lg` | `8px` | same | `--rz-card-border-radius`, `--rz-panel-border-radius`, `--rz-notification-border-radius` | Cards, menus, toasts. |
| `radius-xl` | `12px` | same | `--rz-dialog-border-radius` | Centred dialogs. |
| `radius-full` | `999px` | same | — (used by the component layer / composed components) | Avatars, status dots, count pills. |

### 4.6 Elevation (shadows)
| Token (`--zauber-*`) | Light | Dark | Radzen variables it drives | Use |
|---|---|---|---|---|
| `elevation-0` | `none` | `none` | `--rz-card-shadow`, `--rz-header-shadow`, `--rz-button-shadow`, `--rz-button-hover-shadow`, `--rz-button-focus-shadow`, `--rz-button-active-shadow`, `--rz-panel-shadow`, `--rz-shadow-0` | Everything in the page: cards sit on the canvas with a 1px divider, no shadow. |
| `elevation-1` | `0 1px 2px rgba(18,20,28,0.06)` | `0 1px 2px rgba(0,0,0,0.4)` | `--rz-shadow-1` | Sticky workspace header/footer once content scrolls under them. |
| `elevation-2` | `0 0 0 1px rgba(18,20,28,0.08), 0 4px 8px -2px rgba(18,20,28,0.08), 0 12px 24px -4px rgba(18,20,28,0.12)` | `0 0 0 1px rgba(255,255,255,0.06), 0 4px 8px -2px rgba(0,0,0,0.4), 0 12px 24px -4px rgba(0,0,0,0.5)` | `--rz-shadow-2`, `--rz-shadow-3`, `--rz-splitbutton-menu-shadow`, `--rz-dropdown-panel-shadow`, `--rz-notification-shadow` | Menus, popovers, split-button menu, toasts. |
| `elevation-3` | `0 24px 64px -12px rgba(18,20,28,0.28), 0 0 0 1px rgba(18,20,28,0.06)` | `0 24px 64px -12px rgba(0,0,0,0.7), 0 0 0 1px rgba(255,255,255,0.06)` | `--rz-dialog-shadow`, `--rz-shadow-4`, `--rz-shadow-5` | Side panels and dialogs. |

### 4.7 Motion
Everything drops to 0ms under `prefers-reduced-motion: reduce` (the rule is already in `overrides.css`).

| Token (`--zauber-*`) | Light | Dark | Radzen variables it drives | Use |
|---|---|---|---|---|
| `motion-fast` | `120ms cubic-bezier(0.2, 0, 0, 1)` | same | `--rz-transition` | Hover, focus, toggles. |
| `motion-base` | `200ms cubic-bezier(0.2, 0, 0, 1)` | same | — (used by the component layer / composed components) | Menus, tree expand, tabs. |
| `motion-panel` | `280ms cubic-bezier(0.2, 0, 0, 1)` | same | — (used by the component layer / composed components) | Side-panel slide-in. 0ms under prefers-reduced-motion. |

### 4.8 Focus ring
One ring for everything: 2px wide at a 2px offset, using `color-focus` (in the dark header, `color-focus-on-dark`). It's inset on tree rows and tabs so it isn't clipped. It meets SC 2.4.11 and the 2.4.13 thickness and contrast.

| Token (`--zauber-*`) | Light | Dark | Radzen variables it drives | Use |
|---|---|---|---|---|
| `focus-width` | `2px` | same | `--rz-outline-width` | Ring thickness (meets 2.4.13 ≥2px perimeter). |
| `focus-offset` | `2px` | same | `--rz-outline-offset` | Gap between control and ring. |

### 4.9 Sizes
| Token (`--zauber-*`) | Light | Dark | Radzen variables it drives | Use |
|---|---|---|---|---|
| `size-header` | `56px` | same | `--rz-header-min-height` | Section header height. |
| `size-sidebar` | `296px` | same | `--rz-sidebar-width` | Tree sidebar default width (still resizable 240–480). |
| `size-tree-row` | `32px` | same | — (used by the component layer / composed components) | Tree row height. |
| `size-control-md` | `36px` | same | `--rz-button-size-md`, `--rz-input-size-md` | Default control height. |
| `size-control-sm` | `32px` | same | `--rz-button-size-sm`, `--rz-input-size-sm` | Small control and icon-button height (target ≥24px, SC 2.5.8). |
| `size-icon` | `20px` | same | `--rz-icon-size` | UI icon size. Tree and menu icons 18px. |
| `size-workspace-header` | `64px` | same | — (used by the component layer / composed components) | Workspace header band. |
| `size-workspace-footer` | `64px` | same | — (used by the component layer / composed components) | Workspace footer / action bar. Also scroll-padding-bottom (SC 2.4.11). |
| `size-label-column` | `240px` | same | — (used by the component layer / composed components) | Property label column at ≥1024px; stacks below 768px. |
| `size-content-max` | `1120px` | same | — (used by the component layer / composed components) | Max width of the property area inside the workspace. |

### 4.10 Other `--rz-*` settings (not 1:1 with a token)

| Radzen variable | Value |
|---|---|
| `--rz-text-font-family` | `var(--zauber-font-sans)` |
| `--rz-body-line-height` | `1.4286` |
| `--rz-border-normal` | `var(--rz-border-width) solid var(--zauber-color-divider)` |
| `--rz-card-border` | `var(--rz-border-width) solid var(--zauber-color-divider)` |
| `--rz-tabs-border` | `none` |
| `--rz-border-hover` | `var(--rz-border-width) solid var(--zauber-color-border-control-hover)` |
| `--rz-border-focus` | `var(--rz-border-width) solid var(--zauber-color-accent)` |
| `--rz-border-disabled` | `var(--rz-border-width) solid var(--zauber-color-divider)` |
| `--rz-input-border` | `var(--rz-border-width) solid var(--zauber-color-border-control)` |
| `--rz-input-border-block-end` | `var(--rz-border-width) solid var(--zauber-color-border-control)` |
| `--rz-input-hover-border` | `var(--rz-border-width) solid var(--zauber-color-border-control-hover)` |
| `--rz-input-focus-border` | `var(--rz-border-width) solid var(--zauber-color-focus)` |
| `--rz-input-focus-shadow` | `0 0 0 1px var(--zauber-color-focus)` |
| `--rz-input-padding-inline` | `0.75rem` |
| `--rz-input-padding-inline-md` | `0.75rem` |
| `--rz-input-disabled-opacity` | `1` |
| `--rz-outline-focus` | `var(--rz-outline-width) solid var(--rz-outline-color)` |
| `--rz-header-border` | `none` |
| `--rz-sidebar-color` | `var(--zauber-color-text)` |
| `--rz-sidebar-border-inline-end` | `var(--rz-border-width) solid var(--zauber-color-divider)` |
| `--rz-layout-body-padding` | `0` |
| `--rz-card-padding` | `var(--zauber-space-6)` |
| `--rz-tree-node-padding-block` | `0.375rem` |
| `--rz-tree-node-padding-inline` | `0.5rem` |
| `--rz-tree-node-margin-block` | `0` |
| `--rz-tree-node-margin-inline` | `0` |
| `--rz-tree-node-toggle-width` | `1.25rem` |
| `--rz-tree-node-toggle-hover-color` | `var(--zauber-color-text-title)` |
| `--rz-tabs-tab-font-weight` | `500` |
| `--rz-tabs-tab-padding-block` | `0.75rem` |
| `--rz-tabs-tab-padding-inline` | `0` |
| `--rz-tabs-tab-background-color` | `transparent` |
| `--rz-tabs-tab-selected-color` | `var(--zauber-color-text-title)` |
| `--rz-tabs-tab-selected-top-border-color` | `transparent` |
| `--rz-tabs-tab-focus-background-color` | `transparent` |
| `--rz-tabs-tab-focus-color` | `var(--zauber-color-text-title)` |
| `--rz-tabs-padding` | `0` |
| `--rz-tabs-tab-hover-background-color` | `transparent` |
| `--rz-tabs-tab-hover-color` | `var(--zauber-color-text-title)` |
| `--rz-tree-node-hover-color` | `var(--zauber-color-text-title)` |
| `--rz-menu-item-padding-block` | `0.5rem` |
| `--rz-menu-item-padding-inline` | `0.75rem` |
| `--rz-menu-item-border-radius` | `var(--zauber-radius-md)` |
| `--rz-menu-item-hover-color` | `var(--zauber-color-text-title)` |
| `--rz-menu-item-icon-color` | `var(--zauber-color-text-secondary)` |
| `--rz-menu-item-icon-hover-color` | `var(--zauber-color-text-title)` |
| `--rz-dropdown-item-hover-color` | `var(--zauber-color-text-title)` |
| `--rz-dropdown-panel-border` | `none` |
| `--rz-splitbutton-menu-min-width` | `15rem` |
| `--rz-selectbar-border` | `var(--rz-border-width) solid var(--zauber-color-border-control)` |
| `--rz-selectbar-selected-border` | `var(--rz-border-width) solid var(--zauber-color-accent)` |
| `--rz-selectbar-border-radius` | `var(--zauber-radius-md)` |
| `--rz-selectbar-color` | `var(--zauber-color-text-secondary)` |
| `--rz-checkbox-border-radius` | `var(--zauber-radius-sm)` |
| `--rz-checkbox-checked-background-color` | `var(--zauber-color-accent)` |
| `--rz-checkbox-checked-hover-background-color` | `var(--zauber-color-accent-hover)` |
| `--rz-checkbox-checked-color` | `var(--zauber-color-on-accent)` |
| `--rz-checkbox-checked-border` | `var(--rz-border-width) solid var(--zauber-color-accent)` |
| `--rz-checkbox-checked-hover-border` | `var(--rz-border-width) solid var(--zauber-color-accent-hover)` |
| `--rz-checkbox-checked-icon-background-color` | `transparent` |
| `--rz-badge-font-weight` | `600` |
| `--rz-badge-text-transform` | `none` |
| `--rz-badge-letter-spacing` | `0.01em` |
| `--rz-badge-padding` | `0.125rem 0.5rem` |
| `--rz-badge-line-height` | `1rem` |
| `--rz-link-hover-color` | `var(--zauber-color-accent-text)` |
| `--rz-link-text-decoration` | `none` |
| `--rz-link-hover-text-decoration` | `underline` |
| `--rz-button-line-height` | `1.25rem` |
| `--rz-button-disabled-opacity` | `0.45` |
| `--rz-icon-weight` | `400` |
| `--rz-icon-optical-size` | `20` |
| `--rz-timeline-point-size` | `0.625rem` |
| `--rz-timeline-line-color` | `var(--zauber-color-divider)` |
| `--rz-timeline-line-width` | `1px` |
| `--rz-timeline-point-background-color` | `var(--zauber-color-border-control)` |
| `--rz-timeline-axis-size` | `1.5rem` |
| `--rz-dialog-title-font-weight` | `600` |
| `--rz-dialog-title-letter-spacing` | `-0.01em` |
| `--rz-dialog-title-padding-block` | `1.25rem` |
| `--rz-dialog-title-padding-inline` | `1.5rem` |
| `--rz-dialog-content-padding` | `1.5rem` |
| `--rz-notification-padding` | `0.875rem 1rem` |
| `--rz-notification-success-color` | `var(--zauber-color-on-positive-tint)` |
| `--rz-notification-success-background-color` | `var(--zauber-color-surface-raised)` |
| `--rz-notification-success-icon-color` | `var(--zauber-color-positive-text)` |
| `--rz-notification-error-color` | `var(--zauber-color-on-danger-tint)` |
| `--rz-notification-error-background-color` | `var(--zauber-color-surface-raised)` |
| `--rz-notification-error-icon-color` | `var(--zauber-color-danger-text)` |
| `--rz-skeleton-background-color` | `var(--zauber-color-surface-hover)` |
| `--rz-skeleton-border-radius` | `var(--zauber-radius-sm)` |
| `--rz-on-success` | `#FFFFFF` |
| `--rz-on-success-dark` | `#FFFFFF` |
| `--rz-on-success-darker` | `#FFFFFF` |
| `--rz-on-danger` | `#FFFFFF` |
| `--rz-on-danger-dark` | `#FFFFFF` |
| `--rz-on-danger-darker` | `#FFFFFF` |

### 4.11 Z-index layers
`tokens.json` has **no z-index tokens yet**.
- **Mock-up values:** the mock-ups use these values (`mockups/css/zauber-components.css`). Adopt them as tokens in R1.2 (`--zauber-z-*`), keeping the same values.
- **Radzen's own layers:** Radzen popups, dialogs and notifications keep Radzen's own z-index. Never raise ours above them.
- **Blazored.Modal side panels:** they keep their library layer, so the R3.1 side-panel shell must sit above the drawer and scrim.

| Layer | Value in the mock-ups | Use |
|---|---|---|
| Raised item inside a control | `1` | Selected segment of the select bar; timeline avatar over its line |
| Skip link | `10` | `.zauber-skip` when focused |
| Menus (composed) | `20` | `.zauber-menu` entity menus |
| Mobile scrim | `35` | `.zauber-scrim` under the drawer |
| Mobile drawer | `40` | `.rz-sidebar.zauber-sidebar` at ≤768px |

### 4.12 Breakpoints
**There are no breakpoint tokens.** CSS custom properties can't be used in media queries, so use these literal values everywhere, and only these.

| Name | Query | What changes |
|---|---|---|
| Mobile | `max-width: 768px` | Radzen's own `.rz-sidebar-responsive` breakpoint. The sidebar becomes an overlay drawer (`min(336px, 88vw)`), the header compacts, property rows stack label over editor, and targets are 44px |
| Tablet / small desktop | `769px – 1023px` | Sidebar inline. The property-row layout here isn't drawn yet (the token gives the 240px column from 1024px and stacking below 768px). **Design Manager confirms it in stage 2.** Until then, stack the rows |
| Desktop | `min-width: 1024px` | 240px label column (`size-label-column`) |
| Test widths | 390, 768, 1280, 1440, 1920 | Snapshots run at 390/1280/1440/1920. 768 is checked by hand and in the mobile journey |

## 5. Theme architecture

### 5.1 Where things live (proposed repo paths)
| File | Path in the repo | Served as |
|---|---|---|
| Our theme layer (tokens + selector layer) | `ZauberCMS.Components/wwwroot/css/zauber-theme.css` (from `Docs/ui-ux/tokens/overrides.css`) | `_content/ZauberCMS.Components/css/zauber-theme.css` |
| Composed-component styles (header, tree row actions, workspace band, footer, cards, menus, drawer) | `ZauberCMS.Components/wwwroot/css/zauber-components.css` (from `Docs/ui-ux/mockups/css/zauber-components.css`, cleaned: no `!important`, no `.spec-note`, token values only) | `_content/ZauberCMS.Components/css/zauber-components.css` |
| Radzen base theme | Radzen package (`standard` / `standard-dark`) through `<RadzenTheme>` | `_content/Radzen.Blazor/css/standard*.css` |
| Inter font | Radzen package (`_content/Radzen.Blazor/fonts/InterVariable.woff2`), declared by `@font-face` in `zauber-theme.css` | — |
| Token source | `Docs/ui-ux/tokens/tokens.json`, `tokens.md` | not served |

**Component-scoped styles** (`*.razor.css`) are still allowed for layout that belongs to one component. They must use only `var(--zauber-*)` and `var(--rz-*)` values.
**`admin-type.css`** is folded into `zauber-theme.css` in R1.3 and then deleted.
**`admin.css`** (compiled Tailwind) is removed from the admin in R1.6, once the guard shows nothing in the admin needs it.

### 5.2 Load order (`ZauberCMS/Components/App.razor`, admin head)
1. **`<RadzenTheme Theme="standard" …>`**, driven by `CookieThemeService`. The dark theme is `standard-dark`.
   - Today the line is `Theme="material" Wcag="true"`.
   - The mock-ups and `contrast.md` were measured on **`standard.css` / `standard-dark.css` without Radzen's WCAG variant**, and our tokens provide the AA contrast. So set `Wcag="false"` (or drop the flag).
   - If a later agent wants `Wcag="true"`, re-run the contrast table and the snapshots first.
2. **`zauber-theme.css`**. It must come after the Radzen theme so our `--rz-*` values win without `!important`.
3. **`zauber-components.css`**.
4. **`ZauberCMS.Components.bundle.scp.css`** (scoped component CSS).
5. **`validation.css`**, until it's folded into the layer.
6. **Plugin stylesheets** (the existing loop in `App.razor`) last, so plugins can use our tokens.

### 5.3 Dark-mode glue
- **Where tokens switch:** values change on `:root[data-zauber-theme="dark"]`.
- **Where the attribute is set:** set `data-zauber-theme` on `<html>` from **the same cookie** (`ZauberAdminTheme`, `ZauberCMS.Components/Admin/Layout/AdminTheme.cs`) that makes `RadzenTheme` choose `standard-dark`, in the **same render**. Do it server-side in `App.razor` and in the existing pre-render script (`App.razor` ≈ line 83), or dark pages flash light tokens.
- **Cookie mapping:** `AdminTheme.FromCookie` must map old values (`material` → `standard`, `material-dark` → `standard-dark`, and any other old value → `standard`), so existing users keep their choice (R1.1).
- **The toggle:** `RadzenAppearanceToggle` keeps working through `CookieThemeService`. Update the attribute on toggle (one JS call) so the switch happens without a reload.

### 5.4 Selector-layer rules
- **Variables first.** If Radzen exposes a `--rz-*` variable for something, set it in `zauber-theme.css`. Write a selector only when no variable exists.
- **The selector layer stays small** (it's 118 lines in the mock-ups), in one clearly commented block at the end of `zauber-theme.css`, with a comment naming the Radzen version it was written against.
- **No `!important`. Ever.** The mock-up components file has two (red text for the Unpublish and Move to recycle bin menu items). In the build, give those items a class (`zauber-menu-item--danger`) and a selector specific enough to win.
- **No new inline `Style=`** and no `style="…"` in admin markup. Layout goes in a class.
- **No Tailwind spacing or colour utilities** in admin files (`p-*`, `m-*`, `gap-*`, `text-*` colours, `bg-*`, `grid-cols-*` and so on). Use tokens through classes.
- **No `rz-p-*` / `rz-m-*` utilities** and **no unitless `Gap="…"`** on `RadzenStack`. Set `Gap` only to a token (for example `Gap="var(--zauber-space-4)"`).
- **No raw hex, rgb or px values** outside `zauber-theme.css`'s token block. Write `var(--zauber-…)` instead.
- **Don't copy Radzen's internal markup or CSS.** Style through classes on the component (`class=` / `@attributes`).
- **Version note:** every selector that targets a Radzen internal class (`.rz-treenode-content`, `.rz-tabview-nav` …) carries a comment saying which component and state it targets. That way a Radzen upgrade can be checked against the snapshots.

### 5.5 How to add or change a token
1. Add it to `Docs/ui-ux/tokens/tokens.json` (name, light, dark, use) and `tokens.md` (the same row).
2. Add it to the token block in `zauber-theme.css` (light under `:root`, dark under `:root[data-zauber-theme="dark"]`), plus any `--rz-*` variable it drives.
3. If it's a colour used for text or a control boundary, add the pair to `contrast.md` and measure it (AA: 4.5:1 for text, 3:1 for large text and UI). Do this in both themes.
4. Update the table in §4 of this guide.
5. Commit all four files together, with a Progress log row.
6. **Never rename or remove a token** without searching the whole repo (including plugins) and updating every use in the same commit.

## 6. Component rules (per Radzen component)
Where a rule names a size, colour or space, it's a token from §4. "Composed" means our own markup and classes around Radzen parts, styled in `zauber-components.css`.

### 6.1 Buttons (`RadzenButton`)
| Role | Radzen | Use it for |
|---|---|---|
| **Primary** | `ButtonStyle.Primary`, `Variant.Filled` | The one main action in a view or panel: Create, Submit, Choose. **One per view** |
| **Publish** | `ButtonStyle.Success`, `Variant.Filled` (split button in the footer) | **Save and publish only** |
| **Secondary** | `ButtonStyle.Base`, `Variant.Outlined` | Save, Cancel, Roll back, Close |
| **Tertiary** | `ButtonStyle.Base`, `Variant.Text` | Save and preview, toolbar actions, icon buttons |
| **Danger** | `ButtonStyle.Danger`, `Variant.Filled` in confirms; `Variant.Flat` + `Shade.Lighter` in toolbars | Delete, Empty bin, Delete permanently |

- **Sizes:** only two: md (36px, the default) and sm (32px: toolbars, rows, panels). There's no xs, and no lg except the mobile footer's 44px.
- **Labels:** sentence case, weight 500, no letter-spacing, and a verb first ("Save and publish", "Move to recycle bin"). Never use UPPERCASE.
- **Icons:** 18px with a 6px gap.
- **Icon-only buttons** must have an `aria-label` and a matching tooltip, with a target of at least 24px (44px on mobile).
- **Busy:** an inline spinner plus "Saving…" (or the verb + "…"). The button keeps its width.
- **Success:** a brief check ("Saved"), then it returns to normal. The timing comes from the K02/K03 mock-up. Never disable a button just to show success.
- **Disabled:** 45% opacity, and only for a real reason that's explained (§2.1).
- **Order:** in footers and panels, the tertiary actions go left of the secondary ones, and the primary or publish action is rightmost. In confirms, Cancel comes first and the action last.

### 6.2 Inputs (`RadzenTextBox`, `TextArea`, `Numeric`, `DropDown`, `DatePicker`, `CheckBox`, `RadioButtonList`, `Switch`, `ColorPicker`)
- **Height:** 36px (md), with 12px inline padding.
- **Border:** `color-border-control`, changing to `color-border-control-hover` on hover. On focus the border turns accent and the 2px focus ring shows.
- **Labels** are real `<label for>` (or `aria-labelledby`), never just placeholder text. Placeholders are examples, not instructions.
- **Help text:** `type-small`, `color-text-secondary`, under the label. Link it with `aria-describedby`.
- **Errors:** a 2px `color-danger` edge on the control, a `FieldMessage` underneath with an icon and text (`aria-describedby`), and `aria-invalid="true"`.
- **Read-only:** the value as text on `color-surface-alt`, with no border. Use this in the recycle bin and for locked fields; don't just disable the input.
- **Workspace name field:** a borderless `RadzenTextBox` in `type-display` that shows its border on hover and focus. It must have a label (visually hidden "Name").
- **Checkboxes and switches** are themed only through `--rz-checkbox-*` / switch variables. A switch means an immediate on/off setting; use a checkbox in forms that have a Save.

### 6.3 Tree (`RadzenTree`, `RadzenTreeLevel`)
- **Rows:** full width, 32px (44px on mobile), indented 16px per `aria-level` (pure CSS), with icons at 18px.
- **Row actions** sit in the `RadzenTreeLevel` template:
  - **"…"** opens the entity actions menu; **"+"** opens Create (or creates directly when there's only one choice).
  - Both are `RadzenButton` tertiary icon buttons at 24px, shown on `:hover` and `:focus-within`, and **always** on touch (where "+" moves into the "…" menu).
  - They're `tabindex="-1"`. The keyboard route is **Shift+F10 or the Menu key** on the focused node.
  - Their click handlers must call `stopPropagation`, so they don't also select the node.
- **States:** see §7.2 (14 states, drawn in `mockups/png/02b-tree-states-*`).
- **Menus** show **only actions ZauberCMS really has** (§12). The mock-up shows Umbraco's full set, so don't copy it.
- **Paging:** keep the "Show N more" row (`TreeLevelPages`).
- **Long names:** truncate with an ellipsis and show the full name in a tooltip (and in `title` / accessible name).
- **ZA-472** (focus lost after a redraw): keep our keyboard script (`BaseTree.razor.js`). The issue is **held**; don't raise it upstream without Lee.

### 6.4 Tabs (`RadzenTabs`)
- Content-type tabs are **underline tabs**: a 2px accent indicator, weight 500, no boxes, with padding 12px block and 0 inline. All of this is set through the `--rz-tabs-*` variables in §4.10, plus the layer.
- **Error count badge:** each tab shows a danger badge when it holds invalid fields (`FieldErrorCount`).
- **Workspace views (Content | Info)** are a **`RadzenSelectBar`** (segmented control), **not** tabs, so two underline indicators never stack (DIRECTION self-critique).
- **Overflow:** at 390px the tab row scrolls horizontally, and the indicator must sit inside the scroll box.

### 6.5 DataGrid (`RadzenDataGrid`) and lists
- **One shared default** for every admin list. It's a composed wrapper or shared parameters, so each page doesn't set its own.
  - **Rows:** the height comes from the stage 2 list mock-up (until then, Radzen Standard's default), with a `color-divider` hairline.
  - **Header:** `type-caption` in sentence case, on `color-surface`.
  - **Hover:** `color-surface-hover`.
  - **Row actions:** at the end, as tertiary icon buttons or a "…" menu.
- **Paging:** Radzen's pager with our tokens, or "Show more" for long lists.
- **Empty:** the shared empty state (§7.9) **inside** the grid's area, with a real action. Never show a bare "No records to display".
- **Loading:** skeleton rows after 300ms, not a spinner over the grid.
- **Bulk selection** only if Lee approves B7 (parked; SB8, §16).
- **Sorting and filtering** only where the query supports it server-side.

### 6.6 Dialog and side panel
- **Side panels** (all editing in an overlay: pickers, block editing, copy/move, settings) use **one shell** (`AdminSidePanel`, R3.1) on the existing **Blazored.Modal** stack (`DialogExtensions.OpenSidePanel`):
  - **Sizes:** four (S, M, L, XL), each capped at `100vw`. The widths aren't designed yet. They come from the stage 2 side-panel mock-up (K04) and are then added as `size-panel-*` tokens. Don't pick widths in code.
  - **Stacking:** each new panel offsets the one below and dims it.
  - **Layout:** header (title `type-title`, close button), a scrolling body, and a sticky footer (the actions, in button order).
  - **Elevation and scrim:** `elevation-3` over the `color-scrim` scrim.
  - **Motion:** `motion-panel` slide-in.
  - **Focus:** trapped inside the panel and returned to the opener on close. Escape closes the top panel, asking first if it has unsaved changes.
- **Radzen `DialogService`** is used **only for confirms and short alerts**:
  - centred, `radius-xl`, `elevation-3`;
  - the title says what will happen ("Delete 'Home'?");
  - the body says the consequence;
  - the buttons are Cancel (secondary) and the verb (primary, or danger for destructive actions).
- **Never mix the systems** for the same job, and never open a Radzen dialog to edit content.

### 6.7 Notifications and toasts (`NotificationService`)
- **Use one helper** (`AdminToast`, R3.2) with four kinds: success, info, warning and error. The ≈60 existing direct calls move onto it.
- **Appearance:** bottom right (bottom centre on mobile), `elevation-2`, `radius-lg`, an icon in the semantic text colour, and a title plus optional detail.
- **Timing:** success and info close by themselves, after a duration Design Manager sets in the K03 mock-up (then a token). Warnings and errors stay until dismissed. Toasts are announced politely (errors assertively).
- **Wording:** say what happened and to what ("'Home' published"), and offer an action only if it works (for example "Undo" only when undo exists).
- **Don't use a toast for validation errors.** Those go to the summary and the fields.

### 6.8 SplitButton (`RadzenSplitButton`)
- **Footer use:** Save and publish ▾ (Success style).
- **Menu items, only the real ones:** Unpublish and Clear changes today. Schedule, Publish with descendants and Preview appear only once they're built (§12, §16).
- **Separator and danger:** a separator goes before destructive items, and Unpublish is red text, set with a class, not `!important`.
- **The menu must open upward** from the footer (L6). Check it in the browser. If Radzen doesn't flip it, use a `RadzenButton` plus `ContextMenuService` (the `EntityActionsMenu` pattern).
- **Keyboard:** Enter runs the main action, and Alt+Down or the arrow part opens the menu. Escape closes it and returns focus to the button.

### 6.9 Layout, Sidebar and Header (`RadzenLayout`, `RadzenHeader`, `RadzenSidebar`, `RadzenBody`)
- **Header:** 56px, ink `color-header-bg` in **both** themes (text `color-header-text`, active `color-header-text-active`, indicator `color-header-indicator`).
  - **Contents, in order:** the logo, then the section links, then search (only if SB5 is built), help (only with a real URL), the appearance toggle and the account menu.
  - **Section links are `<a href>`** (or `RadzenLink`/`NavLink`) with `aria-current="page"` and a 3px indicator. They're never buttons.
- **Landmarks** go on the layout parts through `@attributes`: `role="banner"` on the header, `role="navigation"` plus `aria-label` on the sidebar, and `role="main"` on the body. A skip link comes first in the body.
- **Sidebar:**
  - 296px by default, resizable from 240 to 480 px (`admin-sidebar.js`), with a 48px rail when collapsed (Ctrl+[).
  - It sits on `color-surface-alt` with a `color-divider` edge.
  - The section title and its "…"/"+" sit at the top. The Recycle bin is a link pinned to the bottom of the sidebar with a count badge, as on `s07-a`, in both the Content and Media sidebars; it is never a sidebar group (U5, Lee, 30 Nov 19:15, via Jarvis, verified by DM).
- **Mobile (≤768px):** the sidebar is an overlay drawer driven by `@bind-Expanded` / `rz-sidebar-expanded`, with our scrim as a sibling of `RadzenLayout`. See §10.

### 6.10 HtmlEditor (`RadzenHtmlEditor`)
- **Toolbar:** a flat single row of 32px icon buttons with group separators and a paragraph-format select, restyled in the layer (flag 8, R3.18). Snapshot it.
- **Content area:** it uses the site's preview stylesheets where configured. It needs a visible focus ring around the whole editor and a label linked to the editable area.
- **Insert link and Insert media** open in the side-panel shell.

### 6.11 Badge (`RadzenBadge`)
- **Shape:** `type-caption`, `radius-sm` and 2px/8px padding, in sentence case.
- **Status badges** are a semantic tint plus text in the matching `on-*-tint` colour. Use Published (positive), Draft or Unsaved (warning/amber), Error or Trashed (danger), and Info (accent).
- Always include the word. A dot alone isn't enough except in the tree, where the dot has a text alternative.
- **Counts** (tab errors, the bin count) use the `radius-full` pill.

### 6.12 ProgressBar, spinner and skeleton (`RadzenProgressBar`, `RadzenSkeleton`)
- **Skeleton:** `RadzenSkeleton` with `color-surface-hover` and `radius-sm`, used for lists, trees, cards and the workspace while loading.
- **Show it only after 300ms**, so fast loads don't flash. Keep it for at least 300ms once shown.
- **Busy controls:** use the button busy state (§6.1), not a page spinner.
- **Real progress** (uploads): use `RadzenProgressBar` with a value and a text percentage. Use the indeterminate bar only for long operations with no known progress.
- **Region announcements:** loading regions set `aria-busy="true"` and announce when they finish.

### 6.13 Other components in use
- **`RadzenCard`:** property group cards and dashboard cards. Use `radius-lg`, a 1px `color-divider` border, 24px padding and no shadow.
- **`RadzenSelectBar`:** workspace views. The selected item gets a tint plus an accent edge.
- **`RadzenBreadcrumb`:** the footer breadcrumb and the panel stack breadcrumb, in `type-small`.
- **`RadzenTimeline`:** the Info history. Use the timeline variables in §4.10.
- **`RadzenDataList`:** the media grid view (L7).
- **`RadzenMenu`, `ContextMenuService`:** entity menus. Rows are 36px, with a title row, separators, and danger items last.
- **`RadzenAppearanceToggle`:** the theme toggle. See §5.3.
- **`RadzenUpload`:** inside `MultipleMediaUpload` only. Restyle the drop zone; don't replace it.

### 6.14 One editor surface (every workspace)
Lee, 30 Nov 17:13: *"there needs to be consistency."* The content type editor had a white tab strip on a grey band, then properties on separate white bubbles. That didn't match the content workspace. There is now **one** editor surface. Every screen that shows a workspace uses it, and nothing else restyles it:
- content and Info
- block editing panels
- content, element and media type editors
- data types
- settings pages
- dashboards
- list views
- media folders
- every later screen

| Part | What it looks like | Mock-up class (single source) | Tokens |
|---|---|---|---|
| Header | White band, 1px divider below. Back, icon tile, then the name (borderless `zauber-name-input`) or a read-only title with a meta line, then the view `RadzenSelectBar`, then Actions | `.zauber-ws-head > .zauber-ws-row`; `.zauber-ws-name` (`.zauber-ws-sub` + `.zauber-ws-meta` for alias and description; `.zauber-ws-title h1 + .meta` for read-only pages); `.zauber-viewbar`; `.zauber-ws-actions` | `color-surface`, `color-divider`, `size-workspace-header`, `space-3`/`space-4` |
| Tab bar | `RadzenTabs` underline tabs, **inside the white header**, never on the grey canvas. Counts are **error counts only**. Tools that act on tabs (Add tab, Edit tab, Reorder) sit at the right end of the same row | `.zauber-ws-tabs` (+ `.zauber-ws-tools`). In a side panel it's the same class, inset `space-6` (`.zp-head .zauber-ws-tabs`) | `--rz-tabs-*` (§4.10), `space-8` inset, `color-danger` count |
| Background | The grey canvas fills everything under the header. Content sits in one centred column | `.rz-body.zauber-body`, `.zauber-ws-scroll` (`.no-foot` when there's no footer), `.zauber-ws-inner` (`.wide` for grids, lists and dashboards) | `color-canvas`, `size-content-max` (1120), `size-content-wide` (1280), `space-6`/`space-8`, `space-5` gap |
| Group card | One white `RadzenCard` per tab (groups are visual only), 1px divider border, `radius-lg`, no shadow. Optional head (h3 + one line) | `.rz-card.zauber-box` (`.zauber-tabcard` for property cards) `> .zauber-box-head` / `.zauber-box-body` (`.pad`, `.flush` for lists) | `color-surface`, `color-divider`, `radius-lg`, `space-6` |
| Property row | `EditorRow`: label column (label, required star, help) then the editor. Hairline between rows. A type editor adds a fixed 160px row-actions column; the property's alias sits under its name | `.zauber-prop` (`.zauber-prop-label`, `.zauber-prop-editor`; `.has-actions` + `.zauber-prop-actions`; `.is-inherited`; `.zauber-alias`); `.zauber-prop-add` closes a type card | `size-label-column` (240), `space-7` column gap, `space-5` row padding |
| Footer | Sticky 64px bar: breadcrumb, Ctrl S hint, buttons | `.zauber-ws-foot`, `.zauber-hint`, `.zauber-foot-btns` | `size-workspace-footer`, `color-surface`, `color-divider` |

**Mobile (≤768px):**
- The header row wraps.
- The icon tile hides.
- The tabs scroll.
- Every target is 44px.
- Property rows stack into one column.
- The canvas inset drops to `space-3`.

These rules all live in the same file.

**How it's kept from drifting:**
- In the mock-ups, every batch builds its workspace from one shared surface builder (kept in Design Manager's working folder, not in the repo) and styles it only with `mockups/css/zauber-surface.css`, which every batch imports.
- Batch CSS (`zauber-blocks.css`, `zauber-screens.css`) may style **content inside** a card or a row. It may not style the header, tabs, canvas, card or row themselves.
- In the app, build it once as shared workspace components:
  - the header plus `RadzenTabs`
  - the scroll area
  - `AdminBox` on `RadzenCard`
  - `EditorRow`
  - the footer
- Every editor composes those components. Review checks the before and after screenshots against `03-workspace-content-*`.

## 7. Screen specs
- **What the IDs mean:** each spec names its screen IDs (from `SCREENS.md`) and mock-up files (`mockups/png/<name>@1x.png` / `@2x.png`, with live HTML in `mockups/html/<name>.html`). Open the HTML in a browser to inspect the exact markup and CSS.
- **Mock-up pending:** where the spec says **mock-up pending, Design Manager stage 2**, the rules below apply. Building still waits for the mock-up (§2.2).
- **Screens 5–12 (batch 3, 30 Nov):** [`mockups/screens-05-12/`](mockups/screens-05-12/README.md) (side panel shell, type editor, media, dashboards, list views, empty states, global settings and sign-in, feedback). The rows it covers are marked in `SCREENS.md`.
- **Design decisions (30 Nov):**
  - confirm buttons are labelled with the action verb, and red only when the action can't be undone;
  - no Undo in toasts;
  - Grid/Table view is remembered per user in localStorage;
  - drop-anywhere upload;
  - a static sign-in photo with a fallback;
  - 'Show more' on mobile lists.
- **Bulk select (B7): parked (Lee, 30 Nov 17:14).** `s07-e-media-bulk-B7` is kept as a parked reference. **Hard rule (Lee, 30 Nov 17:14):** no checkboxes, bulk bar or bulk actions are built until Lee approves B7.

### 7.1 Shell, header and navigation (A02–A05, A08–A10). Mock-ups: `02-shell-tree-light/dark`, `02c-shell-mobile-390-drawer-light/dark`
- **Header (56px, ink in both themes):**
  - **Left:** the Zauber logo (the amber `color-spark` star is the only use of that colour), then the five sections as links: Content, Media, Structure, Settings, Users.
    - Only show sections the user's role can open; `ISection` already gives role-based access.
    - The active link has `aria-current="page"`, `color-header-text-active` and a 3px `color-header-indicator` bar.
  - **Right:**
    - **Search** ("Search", Ctrl K): only if SB5 is built.
    - **Help:** only with a real docs URL (SB10).
    - **Appearance toggle:** the moon/sun icon, with an `aria-label` "Switch to dark/light theme".
    - **Account avatar (initials)**, which opens the account menu (A08): Your account (opens the current-user panel: name, email, change password, admin language), then Sign out. *Account menu mock-up pending, Design Manager stage 2.*
- **Skip link:** "Skip to content" is the first focusable element. It's visible on focus and moves focus to `main`.
- **Sidebar:**
  - The section title (`type-heading`) has the section's "…" (group menus: `SectionNavGroups`) and "+" (create at root).
  - Nav groups have caption headings (`type-caption`), as in Settings (Settings, Languages, Advanced, SEO) and Structure (Content types, Element types, Compositions).
  - The Recycle bin is a link pinned to the bottom of the sidebar with a count badge (as on `s07-a`), in the Content and Media sidebars, not a sidebar group (U5, Lee, 30 Nov 19:15, via Jarvis, verified by DM; R2.9).
- **Section load failure (A10):** an inline message in the header area, "Sections couldn't load", with Retry. *Mock-up pending.*
- **Mobile:** see §10.

### 7.2 Tree: all 14 states and its actions (B01–B08). Mock-ups: `02b-tree-states-light/dark`, `02-shell-tree-*`
| # | State | Look | Notes |
|---|---|---|---|
| 1 | Default | 32px row, 18px icon, `type-body` | Indent 16px per `aria-level` |
| 2 | Hover | `color-surface-hover` fill; "…" and "+" appear | 24px targets |
| 3 | Keyboard focus | 2px ring, inset | Actions reachable by Shift+F10 / Menu key |
| 4 | Selected | `color-accent-tint` + 3px accent bar + weight 500 + `aria-selected` | Never colour alone |
| 5 | Expanded / collapsed | The chevron rotates 90° (`motion-base`) | `aria-expanded` |
| 6 | Loading children | `RadzenSkeleton` rows after 300ms | `aria-busy` on the group |
| 7 | Empty section | Compact empty state: "No pages yet", one line of help, and a "Create page" button that works | Real only (§2.1) |
| 8 | Unsaved changes | Amber dot with the text alternative ", unsaved changes" | For the node open in the editor (R2.8) |
| 9 | Draft (never published) | Italic, `color-text-secondary`, with ", draft" for screen readers | `zauber-tree-pending` (TreeExtensions) |
| 10 | Scheduled | 16px `schedule` icon | **Only when SB3 is built.** Not shown today |
| 11 | Protected | 16px `lock` icon | `zauber-tree-restricted` (Public access) |
| 12 | Paging | "Show N more" row after a page of children | Existing `TreeLevelPages` / `TreeLoadMore.PageSize` |
| 13 | Trashed | Inside the Recycle bin; row menu has Restore and Delete permanently | `RecycleBinTree` |
| 14 | Context menu open | The "…" stays pressed while its menu is open | `aria-expanded` on the button |
| — | Sidebar collapsed | 48px rail, Ctrl+[ toggles | Drawn in the same file |

**The "…" menu shows the node's real actions, by section** (from `ZauberCMS.Components/ContextMenus/*`):

| Section | Actions |
|---|---|
| Content | Create, Copy, Move, Sort children, Public access, Culture and hostnames, Refresh, SEO checker, Move to recycle bin; plus Publish / Unpublish once R2.7 is built |
| Content bin | Restore (including "Restore to a chosen place"), Delete permanently, Empty recycle bin |
| Media | Create folder, Upload, Move, Sort, Refresh, Move to recycle bin |
| Media bin | The same as the content bin |
| Structure | Create (type, element type, composition, folder), Copy, Move, Delete |
| Settings | Create language and the other existing items |
| Users | Delete user, Delete role, plus the existing create items |

**Order and layout:** the menu's title row is the node name. Group the actions, put a separator before destructive actions, and keep danger items last, in red (by class).

### 7.3 Content workspace (C02–C05, A06). Mock-ups: `03-workspace-content-light/dark`, `03-workspace-content-validation-light`, `02d-shell-mobile-390-workspace-light`
- **Header band (64px, `color-surface`, `elevation-1` once content scrolls under it):**
  - **Back** (to the parent or list).
  - **Type icon tile.**
  - **Name:** a borderless display input, `type-display`.
  - **Status:** a Published / Draft badge, and an "Unsaved changes" amber badge while dirty.
  - **Views:** Content | Info as a `RadzenSelectBar` with icons.
  - **Actions ▾:** `EntityActionsMenu`, with the same real actions as the tree menu.
- **Content-type tabs** sit under the band as underline tabs (Content, SEO, Settings …), each with an error-count badge.
- **Group cards (visual only):** one `RadzenCard` per tab holds that tab's property rows. There are no invented group headings, and no data change.
- **Property row:**
  - **Label column (240px at ≥1024):** the label is `type-label`; mandatory fields show `*` with an `aria-hidden` star and "required" for screen readers; help text is `type-small` and secondary.
  - **Editor:** fluid, with a max content width of `size-content-max` (1120px).
  - **Row padding** is 20px, from DIRECTION (`space-5`), with a hairline between rows.
  - Below 768px the label stacks over the editor.
  - Character counters (for example "136 / 160") sit bottom right, in `type-small`.
- **Picked-item card** (media, content, members): a thumbnail or icon, the name, a meta line (for example "1536 × 1024 · JPG · 377 KB · Media › Projects › Hackney") and inline actions (crop, open, remove), each as an icon button with an `aria-label`.
- **Footer action bar (64px, full width, sticky, outside the scroll area):**
  - **Left:** the breadcrumb.
  - **Right:** the "Ctrl S to save" hint, then:
    - **Save and preview** (tertiary): **only when SB1 is built**;
    - **Save** (secondary);
    - **Save and publish ▾** (publish split), with Unpublish and Clear changes today. Schedule and Publish with descendants come only when SB3 / SB2 are built.
  - `scroll-padding-bottom: var(--zauber-size-workspace-footer)` on the scroll container keeps focused fields visible (SC 2.4.11).
- **Validation (C03):**
  - **Summary:** on Save or Publish, an error summary appears at the top of the content area (`FormErrorSummary`), titled "Fix N problems before publishing". Each item links to its field (switching tab if needed) and focus moves to the summary.
  - **Fields:** each one shows a 2px danger edge and a `FieldMessage`.
  - **Tabs:** they show counts.
  - **Clearing:** fixing a field clears its message live.
- **Unsaved changes (C05):**
  - **Status:** the amber badge and the tree dot.
  - **Leaving:** leaving with changes (a link, the tree, Back or closing the tab) prompts "Discard unsaved changes?" with "Keep editing" (secondary, default focus) and "Discard" (danger). This uses `UnsavedChangesGuard`. *The prompt's mock-up is pending.*
- **Ctrl+S** saves (as Save). **Ctrl+Shift+P** previews (only with SB1).
- **Busy and success:** the pressed button shows busy, then a success toast ("'Retrofit first…' saved" or "… published").
- **Mobile (A06):** the header stacks (back + name, then status, then the views and Actions). The tabs scroll. The footer keeps Preview (icon, only with SB1), Save, and a full-width Save and publish.

### 7.4 Info view (C06, C07). Mock-ups: `04-workspace-info-light/dark`
A two-column, read-only view.
- **Left: Links.**
  - The page URL, per culture, with a copy button.
  - Redirects that point here: path, "redirects here", code and date, with a "…" menu. This needs a per-page query from the SEO redirects (R3.10).
- **Left: History.**
  - A `RadzenTimeline` of **versions**: avatar, who, action badge (Saved, Published …), note, time and a "…" menu (Compare, Roll back).
  - It's headed "N versions. Roll back to any saved or published version." with a "Roll back…" button.
  - The data comes from `ContentVersions` / `ContentVersion` (`CreatedBy`, status).
  - The **Scheduled** entries in the mock-up appear only with SB3. Per-page *actions* beyond versions (moves, access changes) appear only with SB6.
- **Right: General.**
  - Status, Created (date; "by" only with SB9), Last updated (date and by, from `LastUpdatedBy`), the content type (a link to its editor), the template (view) and the ID with copy.
  - The fields are text, not inputs. The old editable Created date picker goes.
- **Right: Referenced by.** Shown on **media only** (from `MediaUsage`), unless SB7 is built.
- **Version comparison (C07):** opens in the side-panel shell (L size). *Mock-up pending.*

### 7.5 Content flows (C08–C16). Mock-up pending, Design Manager stage 2
- **Create content (C08):** a side panel (M size) listing the types allowed here (`AllowAtRoot` / `AllowedChildContentTypes`). Each shows its icon, name and description, with search when the list is long (Design Manager sets the threshold in the mock-up). If only one type is allowed, skip the panel and open the editor.
- **List view (C09):** the shared grid (§6.5), showing name, status badge, updated date and by, and row actions. Bulk appears only if Lee approves B7 (parked).
- **Copy, Move, Sort (C10):** side panels with a destination tree picker and the options that exist today. Sort is drag plus Move up/down buttons (`SortableList`, with keyboard support).
- **Public access (C11)** and **Culture and hostnames (C12):** side panels, restyled only. They keep their current behaviour.
- **Recycle bin item (C14):** the read-only workspace, with the notice "This page is in the recycle bin" (`RecycledItemNotice`) and the actions Restore and Restore to a chosen place. Mock-ups (batch 5): [`mockups/admin/`](mockups/admin/README.md) `p08-a`, `p08-b`, `p08-f`.
- **Confirms (C15):** Radzen confirm dialogs, written as in §6.6.
- **SEO checker (C16):** a side panel (P7).

### 7.6 Property editors (E01–E14). Partly drawn in `03-*`; the rest is mock-up pending, Design Manager stage 2
- **Every editor:**
  - uses the input rules (§6.2);
  - has the default, hover, focus, error, read-only and (where it applies) empty states;
  - is labelled through the property row.
- **Pickers** (content, media, navigation items, API keys) use the picked-item card and open the side-panel shell to choose. The card has remove and reorder (drag plus keyboard buttons).
- **Rich text:** §6.10. **Code editor:** a monospace font, the theme follows light/dark, and a visible focus ring.
- **Image cropper:** focal point and named crops in a side panel (L size), with keyboard nudging of the focal point (arrow keys).
- **Each editor's settings panel** is in P5 (F09/F10). Mock-ups (batch 6): [`mockups/editor-settings/`](mockups/editor-settings/README.md) `f10-a`…`f10-r` (all 17 forms) and mobile `f10-s`; `f10-a` replaces batch 4 `t03-a`.

### 7.7 Dashboards (C01, C13, F01, G01, H01, I01). Mock-up pending, Design Manager stage 2
- **Layout:** card-based on the canvas, in a responsive grid (one column at 390, two at 768 and up, and three where the cards allow, per the mock-up).
- **Content dashboard cards:**
  - **Welcome:** static text whose links go only to real screens.
  - **Continue editing:** your recent drafts, from a new small "my drafts" query.
  - **Recent activity** and **Your activity:** from the existing `LoadAllUserData` / `LoadYourUserData`.
  - **Stat tiles:** only real counts (unpublished exists; others need small count queries).
  - **Unpublished content:** opens C13.
- **Other sections:** Media, Structure, Settings and Users keep their existing dashboards (`MainMediaDashboard`, `MainStructureDashboard`, `StructureInfoDashboard`, `LatestUsersDashboard`, `LatestRolesDashboard`), restyled as cards.
- **No fake charts and no sample numbers.**

### 7.8 Media (G01–G07). Mock-up pending, Design Manager stage 2
- **Folder (G02):**
  - **Grid view** (`RadzenDataList`) of thumbnail cards (from `GetResizeUrl`), showing name and type/size.
  - **Table view** on the shared grid, with a toggle that's remembered per user (local storage).
  - "Show more" paging, and empty and loading states.
- **Upload (G03):** dropping files anywhere on the folder shows a full-area drop target ("Drop files to upload to *Folder*"). Uploads show per-file progress and per-file errors (type, size). It uses the `MultipleMediaUpload` path. The separate Upload tab goes.
- **Media item (G05):** the workspace pattern. It shows a preview (image with focal point / file icon / SVG), properties, and an Info view with **Referenced by** (usage).
- **Bulk (G04):** only if Lee approves B7 (parked).

### 7.9 Lists, empty, loading and error states (K01–K03, A11, A12, J06, J07). Mock-up pending, Design Manager stage 2
- **Empty state (`AdminEmptyState`, R3.3):** an icon, a title ("No pages yet"), one line of help, and **one real primary action** (for example Create page or Upload). A compact variant is used in trees and cards. No action at all is better than a fake one.
- **Loading:** a skeleton matching the final layout after 300ms; button busy states; `aria-busy`.
- **Errors:**
  - **Inline:** a `color-danger-tint` box with an icon, what failed, and Retry where a retry works.
  - **Error boundary (`AdminErrorBoundary`):** "Something went wrong in *region*", with Reload region.
  - **Blazor error bar:** restyled as a danger toast-style bar with Reload.
- **404 / 403 (J06):** the workspace area shows "Page not found" or "You don't have access to this section", with a link back to the section's start. There's no stack trace.

### 7.10 Structure, Settings, Users and Account (F*, H*, I*, J*). Mock-up pending, Design Manager stage 2
- **Type editors (F02–F14):** the same workspace pattern as content, on the one editor surface (§6.14). Mock-ups: [`mockups/types/`](mockups/types/README.md) (batch 4; scope and flags in `mockups/types/FLAGS.md`). Content types have four views: Design, Structure, Templates and Settings (a select bar). **Element types and compositions have only Design and Settings.**
  - **Design:** one tabcard per tab (groups are visual only). Each property is the real `PropertyEditor.razor` row on `.zauber-prop.has-actions`: the name is edited **inline**, the alias sits under it (click to change, with a warning panel), then a description textarea; the editor chip is read-only (**there is no "change editor"**: delete and re-add); Value required and Full width switches; Validation opens its panel. Row actions: move up/down, settings, move to tab, delete. Properties from a composition show "From {composition}" and no actions.
  - **Structure** is the permissions view: Allowed at root, Allowed child content types, Enable list view. **Compositions are in Settings, not Structure.**
  - **Templates:** Allowed views only. Views are code; there is no template editor.
  - **Settings:** compositions, element type (with preview image and block label for element types), Details.
  - **No shared data types:** editor configuration lives per property, in the property's settings panel (`ZC/Editors/Settings/*`). Draw the editor picker and the per-property settings panel, never a data-type library.
  - **Multi-selects:** the Structure tab's Allowed child content types is a closed `RadzenDropDown` Multiple with Chips, **not** the 250px `RadzenListBox` with checkboxes (T1, Lee, 30 Nov, via Jarvis, verified by DM). This is the only chips multi-select: allowed views, compositions and the F10 editor settings forms stay today's `RadzenListBox` unless Lee says otherwise.
  - **Compositions "Used by"** (B8, Lee, 30 Nov, via Jarvis, verified by DM): composition Settings lists the types that use it, the header shows the count, and deleting a composition in use names those types (R5.12, R5.13).
  - **Property editor picker** groups the editors by category, and search spans every group (B10, Lee, 30 Nov, via Jarvis, verified by DM; R5.14).
  - Reorder mode is a toggle. Details are in `ROADMAP.md` P5.
- **Settings screens (H02–H09):** the workspace pattern for forms (Global settings with its tabs) and the shared list pattern for lists (languages, dictionary, audit log, redirects, sitemaps), with side panels for create and edit. Mock-ups (batch 5): [`mockups/admin/`](mockups/admin/README.md) `p06-*` (Global settings Media and Identity tabs), `p03-*` (languages, dictionary), `p07-*` (audit log).
- **Users (I02–I04):** the shared list for users per role. The user editor and role editor use the workspace pattern. Section access in the role editor is a checkbox list with each section's icon and name. Mock-ups (batch 5): [`mockups/admin/`](mockups/admin/README.md) `p04-*` (users, user and role editors), `p02-*` (role tabs and properties), `p05-*` (members as users).
- **Account pages (J01–J04, J08):** a centred card on the canvas with the logo, and labels above the fields. Errors use the summary and field rules. "Forgot password" is a link. External logins appear only when configured.
- **Installer (J05):** the same card pattern, with a step indicator.

## 8. Block list editor
**Today:** see `BLOCKLIST-CURRENT.md`. In short:
- **Data model:** each block is a full `Content` row, the order is a JSON list of ids, and nesting works to **20 levels** (`NestedContentTree.MaxDepth`).
- **Saving and editing:** saves are one transaction. Editing happens in stacked side panels with commit/rollback per level (`ContentEditScope`).
- **Interaction:** drag and keyboard reorder, live announcements, a catalogue with cover images and search, label templates, and previews rendered in a shadow root.
- **Missing:** collapse, copy/paste, block settings, min/max, hard allowed types, validation that bubbles up from nested blocks, a panel breadcrumb and a design-system pass.

**Design:** the block list mock-up pack is [`mockups/blocklist/`](mockups/blocklist/README.md) (D01–D15; start at its README, then [`FLAGS.md`](mockups/blocklist/FLAGS.md)). Drawn and QA'd 30 Nov; with Lee for review. Nothing in P4 is built until they're approved.

**Recommendation (Design Manager, `mockups/blocklist/FLAGS.md` §1):** edit every block in a side panel, stacked; nothing is edited inline.

**Lee scope calls (Lee, 30 Nov 16:43):**
- **B1 copy/paste/clipboard (SB12): not in scope now. Deferred** (see `ROADMAP.md` Deferred). Its mock-ups are kept and marked DEFERRED: `bl-06-clipboard-paste-deferred` and the deferred variants `bl-01x-list-deferred-clipboard`, `bl-02x-catalogue-deferred-clipboard` and `bl-09x-empty-deferred-clipboard`. The main states `bl-01`, `bl-02` and `bl-09` have no Copy, Clipboard or Paste.
- **Hard rule (Lee, 30 Nov 16:43):** no Copy icon, Clipboard tab or Paste button is built until Lee approves B1 (no dead UI).
- **B2 per-block settings tab (SB13): yes.** Each block's settings are stored as a separate Content row, saved, versioned, copied and deleted with the tree. This is a **data-model change**.
- **B3: yes** to picker groups, cover images and panel size per block type.
- **B4 (SB15): yes** to min/max counts and allowed types, enforced on save.
- **B5 (SB11):** P4 validates opened blocks only (client-side bubbling). Whole-tree server validation is deferred to a later phase (`ROADMAP.md` Deferred).
- **Nesting depth (SB14):** keep the 20-level safety limit.
- **B6 block grid:** out of this phase. Deferred.

**UI spec (rules that apply whatever the mock-ups show):**
1. **Block row (D01, D02):**
   - A compact card on `color-surface` with a `color-divider` border and `radius-lg`.
   - **Left:** a drag handle (it's also a "Move" button for screen readers, with the existing Move up/down buttons).
   - **Then:** the type icon, the **label** (`IBlockLabelService` output, `type-label`), the type name (`type-small`, secondary) and a status badge (Unpublished).
   - **Right:** Edit, a "…" menu (Move up, Move down and Delete; Copy is deferred, B1) and collapse.
   - The actions show on hover and focus and are always visible on touch.
   - The **preview** (`BlockPreview`, inert, in a shadow root) shows under the header when the row is expanded.
   - The whole row is a labelled group (`aria-label` = label).
2. **Collapse (D12):** each row collapses to its header row, and the list has a "Collapse all / Expand all" toggle. The state is kept for the editor session (no data). A collapsed block with errors still shows its error mark.
3. **Insert points (D03):** between rows, an "Add block here" button appears on hover and focus (always on touch). The "Add block" button at the end of the list is secondary, full width.
4. **Drag (D04):** while dragging, the row lifts (`elevation-2`) and a 2px accent insertion line shows the drop point. Invalid targets show nothing. Keyboard users use Move up/down, with live announcements (existing).
5. **Catalogue (D05):** a side panel (M or L). It has a search field (focused on open), cards with the cover image or icon, name and description, and allowed types only. The empty result reads "No block types match". Paste is deferred (B1): not built.
6. **Editing panel (D06–D08):**
   - It uses the side-panel shell, one per level, stacked with offsets.
   - The panel header shows a **breadcrumb** (Page › Block › Block), from the `ContentEditScope` chain.
   - The footer has **Save** (commit to the parent level, secondary), **Cancel** (roll back everything inside, tertiary) and the **Published** switch.
   - A breadcrumb click on a parent level asks "Save changes to *Block*?" (Save / Discard / Keep editing) and never loses work silently.
   - A nested block list inside a block renders the same list component, at any depth up to the limit.
7. **Validation (D09, SB11):**
   - P4 validates opened blocks only (client-side bubbling, Lee 30 Nov). Whole-tree server validation, including blocks that were never opened, is deferred (`ROADMAP.md` Deferred).
   - An invalid block shows a danger edge and "N problems" on its row; each parent block shows "Contains problems"; the property row shows the total; the tab count and the page's summary include it.
   - The summary link opens the panel stack down to the invalid block and focuses the field.
8. **Limits (D11, D15, SB15):** at max, the Add controls are left out and replaced by the text "Maximum of N blocks reached". Under min, a list message shows on save. Disallowed types never appear in the catalogue, and a save that contains one is refused with a message. At the depth limit (20), Add is left out with the text "Blocks can't be nested deeper than 20 levels".
9. **Read-only (D10):** in the recycle bin, rows show their previews and an "Open" button. The panel shows Close only.
10. **Copy/paste (D13, SB12, B1): deferred (Lee, 30 Nov).** Nothing is built until Lee approves B1: no Copy icon, Clipboard tab or Paste button.
11. **Block settings (D14, SB13, B2): approved (Lee, 30 Nov).** A Settings tab in the block panel; each block's settings are a separate Content row, saved, versioned, copied and deleted with the tree (data-model change).
12. **List settings panel (D16):** in the type editor's property settings (P5). It holds stylesheets and allowed element types, plus min/max once SB15 is built.

**Backend / feature work (P4, Lee's calls 30 Nov):** client-side validation bubbling for opened blocks (SB11 whole-tree server validation deferred), SB15 min/max and allowed types enforced on save (small), SB13 block settings as a separate Content row per block (large, **data-model change**) and B3 catalogue groups, cover images and panel size per block type. Depth stays at 20 (SB14). Deferred: SB12 copy/paste (B1) and B6 block grid. Everything else in P4 is UI only.

**Scope commit finding (read-only code check, 30 Nov, at `50364219`):** today a block level can't be committed to its parent while it has validation errors. `ContentEditScope.Commit()` itself has no validation check (`ZauberCMS.Components/Editors/Models/ContentEditScope.cs` L72–80), but the only path that commits a level is the block editor's Save, and that stops on `ValidateService.CanSave` (`ZauberCMS.Components/Admin/ContentSection/ContentEditor.razor` L910–913: `if (!await ValidateService.CanSave(WorkingCopy!, _validation)) { SelectFirstInvalidTab(); return; }`): the panel stays open with its edits, and nothing reaches the parent. `mockups/blocklist/FLAGS.md` §5.2 ("Back keeps changes", even with errors) needs a new commit path that skips `CanSave` and marks the block invalid (ROADMAP R4.12). **No Back button ships without it.**

**Acceptance (P4):** see `ROADMAP.md` R4.1–R4.12. **Key end-to-end tests:**
- `BlockListTests.Add_edit_move_delete_block_and_save_page`;
- `NestedBlocksTests.Edit_three_levels_deep_save_and_reload`;
- `NestedBlocksTests.Cancel_at_level_2_rolls_back_level_3`;
- `NestedBlocksTests.Summary_link_opens_invalid_nested_block`;
- `BlockListTests.Collapse_all_then_expand_one_keeps_order`.

The existing `BlockListKeyboardTests`, `ContentTreeSaveTests`, `ContentEditScopeTests` and `BlockListStateTests` must still pass.

**Where it sits:** its own phase, **P4**, after P3's side-panel shell and workspace. It's large, plus large for SB13 block settings (approved 30 Nov); copy/paste is deferred.

## 9. Accessibility (WCAG 2.2 AA, required)
- **Target:** WCAG 2.2 level AA on every admin screen, in both themes, at every width. The axe run must show **zero violations** (tags `wcag2a`, `wcag2aa`, `wcag21a`, `wcag21aa`, `wcag22aa`), with menus, panels and dialogs both open and closed.
- **Landmarks:** one `banner` (header), one `navigation` with `aria-label` (sidebar; the section links are a second `navigation` labelled "Sections"), one `main`, plus `contentinfo` only if a real footer region exists. Side panels and dialogs use `role="dialog"`, `aria-modal="true"` and `aria-labelledby` set to their title.
- **Skip link:** the first focusable element, "Skip to content", which moves focus to `main`.
- **Headings:** one `h1` per view (the workspace name's label or the page title), then `h2` for cards and panels. Never skip levels.
- **Keyboard map:**

| Where | Keys | Does |
|---|---|---|
| Anywhere | Tab / Shift+Tab | Move through controls in visual order |
| Anywhere | Ctrl+K | Open search (only with SB5) |
| Anywhere | Ctrl+[ | Collapse / expand the sidebar |
| Workspace | Ctrl+S | Save |
| Workspace | Ctrl+Shift+P | Preview (only with SB1) |
| Tree | ↑ / ↓ | Previous / next visible node |
| Tree | → / ← | Expand / collapse (or go to child / parent) |
| Tree | Home / End | First / last node |
| Tree | Enter | Open the node |
| Tree | **Shift+F10 or Menu key** | Open the node's "…" actions menu |
| Menus | ↑ / ↓, Enter, Esc | Move, run, close (focus returns to the opener) |
| Tabs / select bar | ← / → | Move between tabs or views |
| Side panel / dialog | Esc | Close the top one (asking first if it has unsaved changes) |
| Block list | Move up / Move down buttons; Enter on the handle | Reorder with announcements |
| Split button | Alt+↓ | Open the publish menu |

- **Focus management:**
  - Opening a panel, dialog or menu moves focus into it; closing it returns focus to the opener.
  - After a delete, focus goes to the next item (as the block list does).
  - After a save, focus stays where it was.
  - After a validation failure, focus goes to the error summary.
  - On navigation, focus goes to the new view's `h1` or main.
  - ZA-472: keep the tree's focus script.
- **Focus visible and not obscured (2.4.7, 2.4.11):**
  - The 2px ring is on every focusable control.
  - Sticky bars never cover the focused element. Use `scroll-padding-top` (header plus workspace header) and `scroll-padding-bottom` (footer) on the scroll container.
- **Contrast (1.4.3, 1.4.11):** every pair is in `contrast.md` (104 pairs, 0 fails). New pairs are measured before use. Control boundaries use `color-border-control` (3:1 against the canvas), not `color-divider`.
- **Target size (2.5.8):** at least 24×24px everywhere, and 44×44px at ≤768px (§10).
- **Labels and names:**
  - Every input has a programmatic label.
  - Icon buttons have an `aria-label` that matches the tooltip.
  - Status icons and dots have a text alternative.
  - Links say where they go.
- **Live regions:**
  - **Toasts:** polite, or assertive for errors.
  - **Block moves, adds and removes:** polite (existing).
  - **Loading finished:** polite.
  - **Validation:** focus the summary rather than announcing.
- **Dragging (2.5.7):** every drag action has a single-pointer and keyboard alternative (Move buttons, the Sort panel, the Upload button).
- **Reflow (1.4.10):** no horizontal scrolling at 320 CSS px, except data grids and the tab row, which scroll inside their own box.
- **Reduced motion:** under `prefers-reduced-motion: reduce`, every transition and animation is 0ms (the rule in `zauber-theme.css`). Skeletons don't shimmer.
- **Language:** `lang` is set from the admin language, and content in another culture gets its own `lang` where it's shown.

## 10. Responsive rules
| Width | Rules |
|---|---|
| **390** (mobile) | The header shows the menu button, logo mark, current section name, search icon (only with SB5) and avatar. Help and the appearance toggle move into the account menu. Sidebar becomes an overlay drawer, `min(336px, 88vw)`, under the header with the scrim; its top row is the sections as icon-and-label tiles; tree rows are 44px; "…" is always visible as a 44px target and Create moves into it. The workspace header stacks. Property rows stack. The footer shows Save and a full-width Save and publish. **All targets are 44px or more** |
| **768** | The same as mobile (Radzen's breakpoint is `max-width: 768px`). The drawer is still an overlay |
| **1024+** | Sidebar inline (296px, resizable 240–480). The property label column is 240px |
| **1280 / 1440** | The main design widths (the mock-ups are drawn at 1440) |
| **1920** | The property area is capped at `size-content-max` (1120px) and centred in the workspace. Dashboards may add a column |

- **Touch:** never rely on hover. Anything shown on hover is always visible on touch (`@media (hover: none)`).
- **Long text:** names truncate with a tooltip. Labels wrap. Never clip text.
- **Data grids:** at ≤768 they keep the key columns and scroll horizontally inside their card. Where the mock-up shows it, they use a stacked card layout instead.

## 11. Radzen limits and workarounds
| # | Limit | Workaround | Status |
|---|---|---|---|
| **L1** | The tree has no row-action slot and uses `aria-activedescendant`; focus is lost after a redraw (ZA-472) | "…" and "+" `RadzenButton`s in the `RadzenTreeLevel` template, shown on hover/focus and always on touch, with `stopPropagation` and `tabindex="-1"`; keyboard route Shift+F10 / Menu key; indent by CSS on `[aria-level]`. Keep our focus script. **ZA-472 stays held; don't raise it upstream without Lee** | Works with that caveat |
| **L2** | The premium themes are paid | Free Standard plus our tokens (Lee, 15:40) | Resolved |
| **L3** | `DialogService.OpenSideAsync` is single-panel | Keep the Blazored.Modal stack for side panels inside one `AdminSidePanel` shell; Radzen dialogs for confirms only | Stage 2 mock-up pending |
| **L4** | Overrides over Radzen internals are fragile | Variables first; one small selector layer with version notes; no `!important`; snapshots catch drift on upgrade | Needs the snapshot suite (P0) |
| **L5** | Layout parts render plain `<div>`s; the breakpoint is fixed at 768px | Roles through `@attributes`; use Radzen's own 768 breakpoint; our own scrim element | Works |
| **L6** | The SplitButton popup opens downward and has no separators | Check that it flips upward in the footer; otherwise use `RadzenButton` + `ContextMenuService`. Separator: a styled divider item | Check in the browser (R3.6) |
| **L7** | The DataGrid has no card view or bulk bar | Media grid from `RadzenDataList`; bulk bar composed (only if Lee approves B7 (parked)) | Stage 2 |
| **L8** | Only Material Symbols | One icon set, weight 400, size 20 (18 in the tree and menus) | Resolved |

**New flags from design stage 1** (`RADZEN-FLAGS.md`):
1. Property groups are visual only: one card per tab.
2. The dark-mode glue (§5.3).
3. Workspace views as a `RadzenSelectBar`.
4. Content-type tabs as underline tabs, with error badges in the tab template.
5. The name field as a borderless `RadzenTextBox` in `type-display`. On mobile it truncates; a two-line auto-growing field isn't stock Radzen.
6. The sticky footer sits outside the scroll area, with `scroll-padding-bottom`.
7. The tree entity menu uses `ContextMenuService`, anchored to the row's "…".
8. The `RadzenHtmlEditor` toolbar is restyled (R3.18).
9. Inter comes from Radzen's fonts folder.
10. Checkbox, switch, inputs and badges are themed only through variables.
11. Dark-mode hovers on primary, positive and danger go darker, not lighter, and the button hover gradient is turned off.
12. Mobile tree rows are 44px and "…" is always shown; on narrow screens the tab row scrolls, with the indicator inside the scroll box.

**Context menus show only the actions ZauberCMS actually has** (§7.2, §12). The mock-ups show Umbraco's full set for reference only.

## 12. Feature inventory (what exists behind each control)

Checked against a fresh read-only clone of `origin/rework-2026` at **`fee5f1f021b5e96336cd7a00e9aa40879a64e51f`** (30 Nov 2026, deleted after use). Paths are relative to the repo root. `ZC` = `ZauberCMS.Components`.
Status: **Full** = the feature works today, so only the UI changes. **Partly** = some of the data or behaviour exists and some must be built. **None** = it doesn't exist, so the control is left out until the feature is built (hard rule).

| # | Control (mock-up / spec) | Status | Evidence at `fee5f1f0` | Work needed to wire it |
|---|---|---|---|---|
| 1 | Footer **Save** (draft) | Full | `ZC/Admin/ContentSection/ContentEditor.razor` footer `Save(SaveDraftItem, false)`; `IContentService.SaveContentAsync` (`SaveContentParameters.SaveUnpublishedOnly`) | UI only |
| 2 | Footer **Save and publish** | Full | `ContentEditor.razor` `RadzenSplitButton` / `RadzenButton` `Save(null, false)` | UI only |
| 3 | Publish menu **Unpublish** | Full | `ContentEditor.razor` split item `UnpublishValue` | UI only |
| 4 | **Clear changes** (drop the draft). Not in the mock-up but real | Full | `ContentEditor.razor` `ClearUnpublishedChanges`; `IContentService.ClearUnpublishedContentAsync` | Keep it: add it to the publish menu or as a tertiary footer button |
| 5 | **Save and preview** / **Preview on site** (Ctrl+Shift+P) | None | No page-preview route in `ZauberCMS.Routing`. Only block previews exist (`ZauberCMS.Core/Content/Interfaces/IContentBlockPreview.cs`, `ContentExtensions.cs` "admin preview path") | New backend: signed-in draft rendering (see table below) |
| 6 | **Schedule publish…** | None | `ContentVersionStatus.Scheduled` is an enum value only (`ZauberCMS.Core/Content/Models/ContentVersion.cs:100`). No publish date and no job (`ZauberCMS.Core/Jobs/` has only `DailyJob.cs`) | New backend (table below) |
| 7 | **Publish with descendants…** | None | No API in `IContentService`. Publishing is per item through `SaveContentAsync` | New backend (table below) |
| 8 | **Ctrl+S** to save | Partly | Save exists. No key handler anywhere in `ZC/wwwroot/js` or `ZC/Admin` | Small JS handler that calls the footer's Save |
| 9 | Header **Search (Ctrl+K)** | None | No cross-entity search service. Per-entity queries exist (`IContentService.QueryContentAsync`, media and user queries, grid filters) | New backend (table below) |
| 10 | **Unsaved-changes** guard and the "Unsaved changes" status | Full | `ZC/Shared/UnsavedChangesGuard.razor` (+`.razor.js`), `ZC/Shared/UnsavedChangesNavigation.cs`, `ZC/Admin/ContentSection/ContentChangeTracker.cs` | UI only |
| 11 | Tree **"+"** / menu **Create…** | Full | `ZC/ContextMenus/ContentMenus/CreateContentContextMenu.cs`; `SectionNavGroups/Create*NavMenu.cs`; `MediaMenus/CreateFolderContextMenu.cs`, `UploadMediaContextMenu.cs`; `Structure/CreateContentType*ContextMenu.cs`; `SettingsMenus/CreateLanguageContextMenu.cs` | UI only. "+" shows only where a create menu applies to that node |
| 12 | **Create from blueprint…** | None | No blueprint concept anywhere in the repo | Leave out (table below) |
| 13 | **Move to…** | Full (content, media, content types) | `ContentMenus/MoveContentContextMenu.cs`, `MediaMenus/MoveMediaContextMenu.cs`, `Structure/MoveContentTypeContextMenu.cs` | UI only |
| 14 | **Copy to…** | Full (content, content types). None for media | `ContentMenus/CopyContentContextMenu.cs`, `Structure/CopyContentTypeContextMenu.cs` | UI only. No Copy on media |
| 15 | **Sort children…** | Full | `ContentMenus/SortContentContextMenu.cs`, `MediaMenus/SortMediaContextMenu.cs`, `SectionNavGroups/SortRootContentContextMenu.cs` | UI only |
| 16 | Tree menu **Publish… / Unpublish** | Partly | Publishing exists in the editor (`SaveContentAsync`). There's no tree context menu for it | Small: two `ITreeContextMenu`s that call the same save path, with the same permission checks and audit |
| 17 | **Public access…** | Full | `ContentMenus/RestrictAccessContextMenu.cs`; `IContentService.SetContentRolesAsync` | UI only |
| 18 | **Culture and hostnames…** | Full | `ContentMenus/CultureDomainsContentContextMenu.cs`, `ZC/Admin/ContentSection/Dialogs/CultureDomains.razor`; `IContentService` domain APIs | UI only (restyle the dialog as a side panel) |
| 19 | **Move to recycle bin**, Restore, Delete permanently, Empty bin | Full | `ContentMenus/DeleteContentContextMenu.cs`, `RecycleBinMenus/{Restore,FinalDeleteContent,DeleteAllContent}ContextMenu.cs`, `MediaMenus/DeleteMediaContextMenu.cs`, `MediaRecycleBinMenus/*` | UI only |
| 20 | **Refresh**, **SEO checker**, Delete user and Delete role. ZauberCMS has these but the mock-ups don't | Full | `ContentMenus/RefreshContentContextMenu.cs`, `SeoCheckerContextMenu.cs`, `MediaMenus/RefreshMediaContextMenu.cs`, `UsersMenus/Delete{User,Role}ContextMenu.cs` | Keep them in the menus (real features) |
| 21 | Tree state: **Draft / not published** (italic) | Full | `ZC/Core/Extensions/TreeExtensions.cs:135-180` (`zauber-tree-pending`) | UI only |
| 22 | Tree state: **Protected** (lock) | Full | `TreeExtensions.cs:144-147` (`zauber-tree-restricted`) | UI only |
| 23 | Tree state: **Unsaved changes** (amber dot) | Partly | A saved draft is known per node (`UnpublishedContentId`). In-editor unsaved edits exist only inside the open editor (`ContentChangeTracker.cs`) | Small: a dot for the open node from the tracker. Saved drafts use the Draft treatment, not the dot |
| 24 | Tree state: **Scheduled** (clock) | None | Depends on #6 | Leave out until #6 is built |
| 25 | Tree state: **Trashed** (inside Recycle bin) | Full | `ZC/Admin/ContentSection/Navigation/RecycleBinTree.razor`, `MediaSection/Navigation/MediaRecycleBinTree.razor` | UI only |
| 26 | Tree: selected, expanded, focus, Shift+F10 / Menu key | Full | `ZC/Trees/BaseTree.razor`, `BaseTree.razor.js` (ZA-472 focus caveat) | UI only |
| 27 | Tree **"Show N more"** paging | Full | `ZC/Trees/TreeLevelPages.cs`; `IContentService.GetContentTreeLevelAsync` | UI only |
| 28 | Tree loading skeleton / empty section | Partly | Data calls exist (`AnyContentAsync`, `HasChildContentAsync`). No skeleton or empty component | UI only, driven by real loading and empty results |
| 29 | Sidebar **collapse** (+ Ctrl+[) and resize | Partly | `RadzenSidebarToggle` in `ZC/Admin/Layout/SectionLayout.razor`; resize `ZC/wwwroot/js/admin-sidebar.js`. No Ctrl+[ | Tiny: the shortcut and the 48px rail |
| 30 | **Recycle bin pinned with a count** | Partly | The bin trees exist. The count is available: `TreeLevel.TotalItems` from `GetContentTreeLevelAsync` / `GetMediaTreeLevelAsync` with `InRecycleBin = true` | UI only (R2.9) |
| 31 | Header **section links** | Full | `ZC/Admin/Layout/SectionLinks.razor` (buttons today) | UI only: render as `<a href>` |
| 32 | Header **user menu** (your account, admin language, log out) | Full | `ZC/Admin/Layout/UserProfile.razor`, `CurrentUserPanel.razor`, `ZC/Admin/UsersSection/YourAdminLanguage.razor` | UI only |
| 33 | Header **Help** | None | No help destination in the admin | Tiny if a real docs URL exists. Otherwise leave it out |
| 34 | Header **dark-mode toggle** | Full | `RadzenAppearanceToggle` in `SectionLayout.razor`; `ZC/Admin/Layout/AdminTheme.cs`, Radzen `CookieThemeService` (injected in `SectionLayout.razor`) | Small: theme names move to `standard`/`standard-dark`, old cookie values are mapped, plus the `data-zauber-theme` glue |
| 35 | Workspace **Back**, **Content \| Info** views, **Actions ▾** | Full | Breadcrumb data in `ContentEditor.razor`; `_showInfo`; `ZC/Admin/Shared/EntityActionsMenu.razor` | UI only |
| 36 | **Validation**: summary, field message, tab counts | Full | `ZC/Shared/FormErrorSummary.razor`, `FieldMessage.razor`, `FieldErrorCount` | UI only |
| 37 | **Busy / success** state on Save | Partly | Busy exists (`ZC/Shared/AdminFooterActions.razor`, ZA-533). No success state | Tiny UI |
| 38 | Info: **Links** (URL, culture, redirects) | Partly | URL on the content (`ContentEditor.razor` Info); domains (`IContentService.GetCachedDomainsAsync`); redirects in `ZC/Seo/` (`SeoRedirects.razor`), not per page | Small: a per-page redirects query |
| 39 | Info: **History timeline** with Roll back | Partly | Versions with author, status, compare and restore: `ZC/Admin/ContentSection/ContentVersions.razor`, `Dialogs/VersionComparison.razor`, `ContentVersion.cs` (`CreatedBy`). The audit log exists (`ZauberCMS.Core/Audit/Services/AuditService.cs`) but isn't per page | Small for a timeline from versions. Medium for full per-page action history (table below) |
| 40 | Info: **General** box (status, dates "by", type link, template, ID copy) | Partly | Id, DateCreated, DateUpdated, `LastUpdatedBy` (`ZauberCMS.Core/Content/Models/Content.cs:40,45`), `ViewComponent`. **No CreatedBy on Content** | "Created by" needs a schema change (three migrations). Leave it out or build it (small). Everything else is UI only |
| 41 | Info: **Referenced by** | Partly | Media usage exists (`ZauberCMS.Core/Media/Models/MediaUsage.cs`, `GetMediaUsageParameters`). No content-to-content references | Show it on media only, or new backend (table below) |
| 42 | Media **grid view** and table toggle | Partly | Folder data and resized thumbnails exist (`ZC/Admin/MediaSection/Folder.razor`, `GetResizeUrl`) | UI only |
| 43 | Media **drag-and-drop upload** onto the folder | Partly | A drop zone and paste exist on the Upload tab (`ZC/Editors/MultipleMediaUpload.razor:38-148`) | Small: a page-wide drop target using the same upload path |
| 44 | **Bulk bar** (select many; move, delete, restore) | None | Only single-item move and delete menus exist | New backend, small (table below) |
| 45 | Dashboard **recent activity** / **your activity** | Full | `ZC/Admin/Dashboards/MainContentDashboard.razor` (`LoadAllUserData`, `LoadYourUserData`) | UI only |
| 46 | Dashboard **continue editing** (your open drafts) | Partly | "Your activity" lists your recent edits. Drafts are known (`UnpublishedContentId`) | Small: a "my drafts" query |
| 47 | Dashboard **stat tiles** | Partly | The unpublished count exists (`MainContentDashboard.razor`). Other counts need queries | Small: count queries |
| 48 | Dashboard **welcome / getting started** | Partly | No content | Tiny: static text whose links go only to real screens |
| 49 | **Empty states** and **loading states** | Partly | Data and loading flags exist (`IsLoading` on grids and editors, `AnyContentAsync`). No components | UI only, shown from real empty and loading results |
| 50 | **Side panels** stacked | Full | `ZC/Core/Extensions/DialogExtensions.cs` (Blazored.Modal, `side-panel`) | UI only (one shell) |
| 51 | **Toasts** | Full | Radzen `NotificationService` (≈60 calls) | UI only (one helper) |
| 52 | Block list: **add** block (catalogue with cover images and search) and **insert between** | Full | `ZC/Editors/BlockListEditorProperty.razor`, `Components/BlockListDropZone.razor`, `Dialogs/ListContentTypes.razor` | UI only |
| 53 | Block list: **edit in a side panel**, stacked for nested blocks, Save commits and Cancel rolls back | Full | `ContentEditor.razor` (`IsBlockList`), `ContentEditScope` (`BeginChild`), `ModalService.OpenSidePanel` (`BlockListEditorProperty.razor:524`) | UI only (the panel shell) |
| 54 | Block list: **nesting** to any depth | Partly | `NestedContentTree.MaxDepth = 20`, `MaxBlocks = 5000`; one-transaction save (`ContentService.Save.cs`) | 20 levels work today. "Unlimited" is a scope decision (table below) |
| 55 | Block list: **drag to reorder**, Move up/down, live announcements | Full | `Components/BlockListItem.razor:10-11` (HTML5 drag), `tests/…/BlockListKeyboardTests.cs` | UI only (drop indicators) |
| 56 | Block list: **delete** with confirm | Full | `BlockListEditorProperty.razor:384` `DialogService.Confirm` | UI only |
| 57 | Block list: **label** templates and **preview** | Full | `IBlockLabelService`, `ContentType.BlockLabel`, `Components/BlockPreview.razor` (shadow root, list stylesheets) | UI only |
| 58 | Block list: **unpublished** mark and per-block **Published** switch | Full | `BlockListItem.razor`; block-mode footer in `ContentEditor.razor` | UI only |
| 59 | Block list: **read-only** (recycle bin) | Full | `BlockListEditorProperty.razor` `ReadOnly`; `Docs/BlockListEditor.md` §11 | UI only |
| 60 | Block list: **collapse / expand**, collapse all | None | Nothing in the block list files | UI-only feature (state per editor session, no data). Lee approves the mock-up |
| 61 | Block list: **copy / paste / clipboard** | None | Nothing in the block list files. `ContentService.Copy.cs` can clone a subtree with new ids | New backend (table below) |
| 62 | Block list: **validation bubbling** from nested blocks to the list, tab count and summary | None | No block-aware path in `ZC/Shared/FormValidation.cs`, `ZC/Core/Shared/Services/ValidateService.cs` | New backend and UI (table below) |
| 63 | Block list: **min / max** blocks | None | `ZC/Editors/Models/BlockListEditorSettingsModel.cs` has only stylesheets and `AllowedElementTypeIds` | Small: two settings fields, a check on save, a message at the list |
| 64 | Block list: **allowed types enforced** | Partly | `AllowedElementTypeIds` filters the catalogue. A save is "a warning only" (`Docs/BlockListEditor.md` §4) | Small: turn the warning into a refusal with a message |
| 65 | Block list: **block settings** (a second element per block) | None | One `Content` row per block, no settings element | New backend (table below) |
| 66 | Block list: **panel breadcrumb** (page › block › block) | Partly | The scope stack knows its parents (`ContentEditScope`) | Small UI |
| 67 | Type editor: name, alias (lock), icon, **Design / Structure / Templates / Settings** views | Full | `ZC/Admin/StructureSection/ContentTypeEditor.razor:30-100` | UI only |
| 68 | Type editor: **tabs** add/rename/delete and **reorder mode** | Full | `Dialogs/AddTab.razor`, `ChangeTab.razor`, `ContentTypeReorder.razor` (+`.js`) | UI only |
| 69 | Type editor: **property editor picker** and **property settings** (per-property config, validation, alias) | Full | `Dialogs/ListContentTypeProperties.razor`, `ContentTypePropertySettingsEditor.razor`, `ZC/Editors/Settings/*` (17), `Admin/Shared/Dialogs/PropertyValidationSettings.razor`, `ChangeAlias.razor` | UI only |
| 70 | Type editor: **allowed at root / allowed children / compositions** | Full | `ContentType.AllowAtRoot`, `AllowedChildContentTypes` (`ZauberCMS.Core/Content/Models/ContentType.cs:53,94`), compositions view | UI only |
| 71 | Type editor: **templates** (choose views) | Full | `ContentTypeEditor.razor` Templates view. Views are code, there is no template editor | UI only. No template editor (code-first) |
| 72 | Type editor: **create / copy / move / delete / folders / export-import** | Full | `/admin/structure/create*`, `copycontentype` routes, `Dialogs/MoveContentType.razor`, `Structure/*ContextMenu.cs`, `IContentService` export/import (`tests/…/ContentDataTests.cs`) | UI only |
| 73 | **Property groups** in the type editor | None (by decision) | Tabs only. Lee's 15:40 decision: groups are visual only | The type editor shows one card per tab, with no group editing |
| 74 | **Data types** (shared editor configurations) | None | Editor config lives on each property (`PropertyType.Settings`) | Dropped (Lee, 30 Nov 19:14): not planned |
| 75 | **Media types** / **member types** | None | `MediaType` is a fixed enum. No member types (roles carry tabs and properties: `RoleEditor.razor`) | Scope decision (table below) |
| 76 | Users: list per role, **user editor**, **role editor** with **section access** | Full | `UsersList.razor`, `UserEditor.razor`, `RoleEditor.razor:79` (section access), `Dialogs/UpdateRoles.razor`, `ChangePassword.razor` | UI only |
| 77 | Users: **invite user**, separate **Members** section, **granular permissions** | None | Nothing found (`rg -i invite` returns nothing). Members are users in member roles | Scope decision (table below) |
| 78 | Settings: **global settings**, **languages**, **dictionary**, **audit log**, SEO **redirects / sitemaps / page checker** | Full | `ZC/Admin/SettingsSection/*.razor`, `ZC/Seo/*.razor` | UI only |
| 79 | Settings: **system log viewer** | None | Only the audit log (`AuditLog.razor`) | Scope decision (table below) |

Hard rule §2.1 applies to every **None** row and to the missing part of every **Partly** row. The control appears only when its work is built and tested.

## 13. Phases 0–9
This is a summary of `ROADMAP.md`, which holds the live status of every task. If they differ, `ROADMAP.md` wins: fix this section in the same commit.
- **Order:** P0 → P1 → P2 → P3 → P4, then P5, P6 and P7 in any order, then P8 → P9.
- **Re-phasing:** the plan Lee first saw had Phases 0–5. This was re-phased on 30 Nov so the block list (P4) and the type editors (P5) each have a clear home. Media (P6) and settings/users (P7) split out of the old Phase 4, and the old Phase 5 polish became P9.
- **Rules for every phase:** no task starts until its mock-ups are approved (§2.2). ⚑ tasks wait for Lee's scope call (§16).

**Definition of done (every phase):**
1. Every in-scope task's acceptance test passes locally on the scratch DB.
2. The full existing test suite, the design-system guard, the snapshots (390/1280/1440/1920, light and dark) and axe (0 violations) are all green.
3. The keyboard journeys for the phase pass.
4. A fresh doublecheck review has run on the phase's whole diff and its findings are fixed.
5. Before/after pairs are saved for Lee.
6. `ROADMAP.md` statuses and the Progress log (§17) are updated.
7. Lee has signed off, if sign-off is per phase (§15).

### P0. Baseline and test harness (size: small)
**Goal:** Nothing changes visually. It gives every later phase a safety net and a 'before' picture.
**Screens:** none.

**Tasks** (UI work · *backend/feature work* → acceptance test):
- [ ] **R0.1** (Testing, small): (no UI) · *Backend: Create `tests/ZauberCMS.Admin.E2E` (Playwright .NET, xUnit). Add a fixture that starts the app on a **scratch SQLite DB** seeded with fixed sample content (pages with nested blocks 3 deep, media, types, users, roles, languages), signs in as admin and tears down. It never touches `app.db` or a live DB.* → E2E `SmokeTests.Admin_signs_in_and_opens_every_section` passes locally, twice in a row, with a fresh DB each time
- [ ] **R0.2** (Testing, small): (no UI) · *Backend: Before-snapshots of about 25 screens (A02–A05, B01, C02–C06, D01, D06, F02, F09, G02, G05, H02–H05, I02–I04, J01) at 4 widths, light and dark. An axe report and a keyboard baseline, saved as artefacts (not committed) and shared with Lee.* → E2E `BaselineSnapshotTests` writes the full set. Known axe failures are listed in the Progress log
- [ ] **R0.3** (Testing, tiny): (no UI) · *Backend: Design-system guard baseline: count today's inline `Style=`, Tailwind classes in admin files, `!important`, raw hex and off-vocabulary buttons into an allow-list that may only shrink* → Unit `DesignSystemGuardTests.Violations_never_exceed_baseline` passes, and fails when one inline style is added

### P1. Foundation: theme, tokens, buttons, forms, Tailwind out (size: large)
**Goal:** Every admin screen renders on Radzen Standard plus `zauber-theme.css`, with no Material look left.
**Screens:** A01.

**Tasks** (UI work · *backend/feature work* → acceptance test):
- [ ] **R1.1** (Theme, small): Switch to Radzen **Standard** / **standard-dark** (free, 13.4.0 or the version in `Directory.Packages.props`) · *Backend: `AdminTheme.cs`: new theme names; old cookie values (`material`, `material-dark` …) map to the new ones; `CookieThemeService` setup* → Unit `AdminThemeTests.Old_cookie_maps_to_standard`; E2E `ThemeTests.Dark_toggle_persists_after_reload`
- [ ] **R1.2** (Theme, medium): Add `zauber-theme.css` (the tokens from `tokens/overrides.css` + the selector layer) at the RCL path in the guide, loaded after the Radzen theme. Add the dark-mode glue (`data-zauber-theme`) → Guard `Theme_file_has_no_important_and_only_token_values`; Snap of C02 compared with `03-workspace-content-*`; Axe contrast passes in both themes
- [ ] **R1.3** (Type, small): Inter from Radzen's own fonts folder; move `admin-type.css` onto the type tokens (`type-display` 600 24/32 …) → Guard `No_font_size_outside_type_tokens`; Snap C02
- [ ] **R1.4** (Buttons, medium): Sentence case; the button vocabulary (primary, secondary, tertiary/text, danger; default and small); migrate every `RadzenButton` → Guard `Buttons_use_the_vocabulary`; bUnit `ButtonVocabularyTests`
- [ ] **R1.5** (Forms, small): Inputs, selects, switches, checkboxes, radios and validation colours on tokens → Snap of the inputs on C02/C03; Axe
- [ ] **R1.6** (Clean-up, large): Remove Tailwind and inline `Style=` from the admin (about 215 inline styles, 156 Tailwind utilities) onto tokens and the selector layer. Remove Tailwind from the admin build only if nothing else uses it · *Backend: Build: drop the admin Tailwind input once unused* → Guard baseline reaches 0 for admin files; all R0.2 screens re-snapped and reviewed with no layout regressions
- [ ] **R1.7** (Testing, small): (no UI) · *Backend: Extend the guard: no `!important`, no new inline `Style=`, no Tailwind spacing in admin files, no raw hex, buttons in the vocabulary* → Guard tests fail on a seeded violation and pass on the tree
- [ ] **R1.8** (Copy, small): Sentence-case copy pass on the resource strings (`.resx`), to match the mock-ups · *Backend: Resource files only* → Unit `ZauberTextResourceTests` (existing) pass
- [ ] **R1.9** (Copy, tiny): One display name per editor from `Editors.resx`, the same in the property editor picker and the property row's editor chip (both read `IContentProperty.Name` today; the mock-ups draw "Textbox" and "Text box") · *Backend: Resource files only* → Unit `ZauberTextResourceTests` (existing) pass; bUnit `EditorDisplayNameTests.Picker_and_property_row_show_the_same_editor_name`

### P2. Shell, navigation, tree and search (size: large (+medium for SB5))
**Goal:** The header, sidebar and trees match stage 1, and every tree action is reachable by keyboard.
**Screens:** A02, A03, A04, A05, A07, A08, A09, A10, B01, B02, B03, B04, B04–B08, B05.

**Tasks** (UI work · *backend/feature work* → acceptance test):
- [ ] **R2.1** (Header, small): Dark neutral header; section tabs as real `<a href>` with an accent underline and `aria-current`; right-hand tools → E2E `HeaderTests.Section_links_are_links_and_navigate`; Snap A02; Axe
- [ ] **R2.2** (A11y, tiny): Landmarks (`header`, `nav`, `main`) via attributes; a skip link to main → E2E `ShellA11yTests.Skip_link_moves_focus_to_main`; Axe landmark rules
- [ ] **R2.3** (Sidebar, small): Sidebar surface, nav groups, 296px default, resize 240–480, 48px rail when collapsed, tooltips on truncated names · *Backend: Ctrl+[ toggles the sidebar (JS)* → E2E `SidebarTests.Collapse_with_ctrl_bracket_and_resize_persists`
- [ ] **R2.4** (Mobile, small): Drawer navigation at 390 and 768; 44px targets → E2E `MobileShellTests.Drawer_opens_navigates_and_closes` at 390
- [ ] **R2.5** (Tree, medium): The 13 states we support (Scheduled waits for SB3) in every section tree; 'Show N more' paging → Snap B01 per state; E2E `TreeTests.Show_more_loads_next_page`; Axe
- [ ] **R2.6** (Tree, medium): '…' and '+' row actions in the RadzenTreeLevel template, shown on hover/focus; Shift+F10 / Menu key; menus list **only real ZauberCMS actions** → E2E `TreeActionsTests.Every_menu_action_runs` (create, copy, move, sort, public access, culture and hostnames, refresh, SEO checker, bin, restore, delete) and `TreeKeyboardTests.Menu_key_opens_actions`
- [ ] **R2.7** (Tree, small): 'Publish' and 'Unpublish' in the content tree menu · *Backend: Two `ITreeContextMenu`s that call the same save path, permission checks and audit as the editor* → E2E `TreeActionsTests.Publish_from_tree_publishes_and_audits`
- [ ] **R2.8** (Tree, small): Unsaved-changes dot on the node that's open in the editor · *Backend: Read `ContentChangeTracker` for the open node* → E2E `TreeTests.Editing_shows_unsaved_dot_and_save_clears_it`
- [ ] **R2.9** (Tree, small): Recycle bin as a link pinned to the bottom of the Content and Media sidebars with a count badge, as on `s07-a` (U5, Lee, 30 Nov 19:15, via Jarvis, verified by DM); not a sidebar group · *Backend: none new; the count is `TreeLevel.TotalItems` from the existing bin tree-level queries, refreshed on `AppState` content and media events* → E2E `TreeTests.Bin_count_updates_after_delete_and_restore`
- [ ] **R2.10** (Account, small): Account menu and current-user panel (name, email, password, admin language, sign out) → E2E `AccountMenuTests.Change_admin_language_and_sign_out`
- [ ] **R2.11** (Header, tiny) **⚑ Lee**: Help link · *Backend: SB10: a real docs URL* → E2E `HeaderTests.Help_opens_docs_in_new_tab`
- [ ] **R2.12** (Search, medium) **⚑ Lee**: Ctrl+K command palette: empty, typing, results grouped by section, no results, keyboard · *Backend: SB5: a search service across content, media, types and users (name and alias) using existing queries, filtered by section access* → E2E `SearchTests.CtrlK_finds_page_by_name_and_opens_it` and `Search_hides_sections_without_access`
- [ ] **R2.13** (Shell, tiny): Section load failure with Retry → bUnit `SectionLinksTests.Failure_shows_retry_and_retry_reloads`

### P3. Content workspace, side panels, states kit and property editors (size: huge (+medium each for SB1, SB2))
**Goal:** Editing a page matches stage 1 end to end: header band, cards, footer, validation, Info, panels and every property editor.
**Screens:** A06, C02, C03, C04, C05, C06, C07, C08–C12, C14, C15, C17, C18, C19, C20, E01–E14, E07, K01, K02, K03, K04.

**Tasks** (UI work · *backend/feature work* → acceptance test):
- [ ] **R3.1** (Side panel, medium): One side-panel shell (S/M/L/XL, stacked offsets, header/body/footer, focus trap and return) on Blazored.Modal; Radzen dialogs for confirms only → E2E `SidePanelTests.Stacked_panels_trap_and_return_focus`; Axe with a panel open
- [ ] **R3.2** (Feedback, small): One toast helper (success, info, warning, error) and the confirm-dialog style · *Backend: Route the ≈60 `NotificationService` calls through the helper* → bUnit `ToastHelperTests`; E2E `ContentWorkspaceTests.Save_shows_success_toast`
- [ ] **R3.3** (States kit, small): Skeleton (after 300ms), empty-state, error-state components; busy and success states on buttons → bUnit `StatesKitTests.Skeleton_waits_300ms` and `Empty_state_requires_a_real_action`
- [ ] **R3.4** (Workspace, medium): Header band: back, icon, name (type-display), Content/Info views as tabs, Actions ▾ → E2E `ContentWorkspaceTests.Rename_and_switch_views`; Snap C02
- [ ] **R3.5** (Workspace, medium): Visual-only group cards (one per content-type tab, no data change); responsive `EditorRow` (label above the field below 768) → Snap C02 and A06; bUnit `EditorRowTests.Stacks_below_768`
- [ ] **R3.6** (Footer, small): Full-width sticky footer: Save, Save and publish ▾ (Unpublish, Clear changes). Only real items → E2E `ContentWorkspaceTests.Save_draft_then_publish_then_unpublish` and `Clear_changes_restores_published`
- [ ] **R3.7** (Keyboard, tiny): Ctrl+S saves · *Backend: A JS key handler that calls the footer's Save* → E2E `ContentWorkspaceTests.CtrlS_saves_draft`
- [ ] **R3.8** (Validation, small): Summary with links, field messages, tab error counts → E2E `ContentWorkspaceTests.Required_field_blocks_publish_and_summary_link_focuses_field`
- [ ] **R3.9** (Unsaved, small): Unsaved status and the 'Discard changes?' prompt on leave → E2E `UnsavedChangesTests.Leaving_with_changes_prompts_and_stay_keeps_edits`
- [ ] **R3.10** (Info, medium): Info view: links (URL, culture, redirects), history timeline from versions (compare, restore), general box (status, dates, updated by, type link, template, ID copy) · *Backend: A per-page redirects query (small)* → E2E `InfoViewTests.History_restore_rolls_back` and `Links_show_redirects_for_page`; Snap C06
- [ ] **R3.11** (Info, small) **⚑ Lee**: 'Created … by' in the general box · *Backend: SB9: `CreatedById` on content, with three migrations (SQLite, SQL Server, PostgreSQL)* → Unit `ContentCreatedByTests`; E2E `InfoViewTests.Shows_created_by`
- [ ] **R3.12** (Preview, medium) **⚑ Lee**: Save and preview, Preview on site, Ctrl+Shift+P · *Backend: SB1: signed-in draft rendering route* → E2E `PreviewTests.Preview_shows_unsaved_draft_not_published`
- [ ] **R3.13** (Publish, medium) **⚑ Lee**: Publish with descendants… (with a summary) · *Backend: SB2: recursive publish with permissions, a progress summary and audit* → Unit `PublishDescendantsTests`; E2E `PublishTests.Publish_with_descendants_publishes_children`
- [ ] **R3.14** (Schedule, large) **⚑ Lee (recommend defer)**: Schedule publish… and the tree clock state · *Backend: SB3: publish and expiry dates, background job, time zones* → E2E `ScheduleTests.Scheduled_page_publishes_at_time` (fake clock)
- [ ] **R3.15** (Blueprints, large) **⚑ Lee (recommend drop)**: Create from blueprint… · *Backend: SB4* → —
- [ ] **R3.16** (Content flows, medium): Create content (type chooser), list view, copy/move/sort panels, public access, culture and hostnames, recycle-bin read-only notice and Restore to place, delete confirms → E2E `ContentFlowsTests.Create_copy_move_sort_restrict_domains_bin_restore` (one test per flow)
- [ ] **R3.17** (Property editors, large): Restyle every property editor and its dialogs; one picked-item card for content, media and blocks; default, focus, error and read-only states → bUnit per editor (`<Editor>VisualStateTests`); E2E `PropertyEditorsTests.Every_editor_saves_and_reloads_its_value`
- [ ] **R3.18** (RTE, small): Radzen HtmlEditor toolbar restyle; Insert link / Insert media panels → E2E `RichTextTests.Insert_link_and_media_and_save`

### P4. Block list editor, including nesting (size: large (+medium for SB12))
**Goal:** Building a page out of blocks, nested several levels deep, is fast, clear and safe, and an error anywhere in the tree can't be missed.
**Screens:** D01, D02, D03, D04, D05, D06, D07, D08, D09, D10, D11, D12, D13, D14, D15.

**Tasks** (UI work · *backend/feature work* → acceptance test):
- [ ] **R4.1** (Block list, medium): Block row redesign: compact card with icon, label, type, status, preview; drag handle; actions visible on hover/focus; move up/down; Tailwind and inline styles out of the block list files → E2E `BlockListTests.Add_edit_move_delete_block_and_save_page`; `BlockListKeyboardTests` (existing) still pass; Snap D01/D02
- [ ] **R4.2** (Block list, small): Insert points between blocks; clear drag drop indicators → E2E `BlockListTests.Drag_block_to_new_position_and_insert_between`
- [ ] **R4.3** (Block list, small): Block catalogue as a side panel: search, cover images, keyboard, empty state → E2E `BlockCatalogueTests.Search_and_pick_with_keyboard`
- [ ] **R4.4** (Block list, medium): Block panel stack on the R3.1 shell: offsets, a breadcrumb (page › block › block), Back, the block footer (Save, Cancel, Published); nested lists inside blocks · *Backend: Breadcrumb reads the `ContentEditScope` chain. Leaving via the breadcrumb asks to save or discard (no silent loss)* → E2E `NestedBlocksTests.Edit_three_levels_deep_save_and_reload` and `Cancel_at_level_2_rolls_back_level_3`
- [ ] **R4.5** (Block list, small): Collapse / expand and Collapse all (state per editor session, no data) → E2E `BlockListTests.Collapse_all_then_expand_one_keeps_order`
- [ ] **R4.6** (Block list, medium): Error marks on the block, its parents, the list, the tab count and the summary, with a link that opens the panel stack at the invalid block · *Backend: SB11: validate the whole block tree on page save, including unopened blocks; map errors to block paths* → Unit `BlockTreeValidationTests.Invalid_level3_block_fails_page_publish`; E2E `NestedBlocksTests.Summary_link_opens_invalid_nested_block`
- [ ] **R4.7** (Block list, small): Min/max messages at the list; allowed-type refusal message · *Backend: SB15: min/max settings fields and a save check; allowed types become a hard refusal* → Unit `BlockListLimitsTests`; E2E `BlockListTests.Max_reached_hides_add_and_explains`
- [ ] **R4.8** (Block list, tiny): Read-only (recycle bin) and limit (depth 20, 5,000 blocks) messages → E2E `BlockListTests.Binned_page_blocks_open_read_only`
- [ ] **R4.9** (Block list, medium) **Deferred (B1, Lee 30 Nov): moved to `ROADMAP.md` Deferred; not built**: B1 / SB12 copy / paste / clipboard (D13). Not in scope now. No Copy icon, Clipboard tab or Paste button until Lee approves B1 · *Backend: copy a block subtree with new ids; paste at any depth with allowed-type and depth checks; per-user clipboard* → tests to create when scheduled: Unit `BlockClipboardTests.Paste_remaps_ids_and_respects_allowed_types`; E2E `BlockClipboardTests.Copy_nested_block_paste_into_other_page`
- [ ] **R4.10** (Block list, large) **Yes (Lee, 30 Nov)**: Block Settings tab in the panel · *Backend: SB13 (**data-model change**): each block's settings are a separate Content row, saved, versioned, copied and deleted with the tree* → —
- [ ] **R4.11** (Block list, small–medium) **Keep the 20-level limit (Lee, 30 Nov): not built**: Nesting past 20 levels · *Backend: SB14: raise `NestedContentTree.MaxDepth` after a performance proof* → Unit `NestedContentTreeTests.Depth_limit_configurable`
- [ ] **R4.12** (Block list, small–medium): Back, a peek or a breadcrumb link commits the level and keeps its changes even when it has errors; the errors bubble (`mockups/blocklist/FLAGS.md` §5.2). **No Back button ships without this task** · *Backend: A new commit path that skips `CanSave` and marks the block invalid. Today `CanSave` blocks the commit (`ContentEditor.razor` L910–913); `ContentEditScope.Commit()` has no check (`ContentEditScope.cs` L72–80)* → bUnit `ContentEditorBlockBackTests.Back_with_errors_commits_and_marks_block_invalid`; E2E `NestedBlocksTests.Back_with_errors_keeps_changes_and_shows_error`

### P5. Structure: content, element type and composition editors (size: large)
**Goal:** Building and changing types feels like the content workspace, and every editor's settings form follows one pattern.
**Screens:** D16, F02, F02–F05, F03, F06, F07, F08, F09–F11, F12–F14, F15, F16, F17.

**Tasks** (UI work · *backend/feature work* → acceptance test):
- [ ] **R5.1** (Type editor, medium): Workspace header band (icon picker, name, alias lock) and the Design / Structure / Templates / Settings views as tabs → E2E `TypeEditorTests.Create_type_rename_and_switch_views`; Snap F02
- [ ] **R5.2** (Type editor, medium): Design view: one tabcard per tab, property rows as today's `PropertyEditor.razor` on the shared row (inline name, alias, description, read-only editor chip, Value required and Full width switches, Validation), empty tab state, Add property, Add/edit tab, move to tab → E2E `TypeEditorTests.Add_tab_and_property_then_save_and_use_in_content`
- [ ] **R5.3** (Type editor, small): Reorder mode for tabs, properties and compositions → E2E `TypeEditorTests.Reorder_properties_persists`
- [ ] **R5.4** (Type editor, small): Property editor picker panel: search, icons, descriptions → E2E `TypeEditorTests.Pick_editor_by_search`
- [ ] **R5.5** (Type editor, medium): Property settings panel; the 17 editor settings forms on one form pattern (crops and block list designed separately); validation settings; change alias → E2E `PropertySettingsTests.Every_editor_settings_form_saves` (one case per editor); bUnit `PropertySettingsChangesTests` still pass
- [ ] **R5.6** (Type editor, small): Structure view: allowed at root, allowed children, list view; compositions picker in Settings; Allowed child content types as `RadzenDropDown` Multiple + Chips (T1); allowed views and compositions stay today's `RadzenListBox` → E2E `TypeStructureTests.Allowed_children_limit_create_menu`
- [ ] **R5.7** (Type flows, small): Create type / element type / composition / folder, copy, move, delete confirm (a composition in use names the types that use it, B8), export/import; "Used by" on composition Settings and the header count (B8) → E2E `TypeFlowsTests.Create_copy_move_delete_export_import`
- ~~**R5.8** (Data types, huge): Data types list and editor · *Backend: SB16*~~ **Dropped (Lee, 30 Nov, via Jarvis, verified by DM, as B9)**; see `ROADMAP.md` Dropped
- [ ] **R5.9** (Media types, large) **⚑ Lee (recommend defer)**: Media types list and editor · *Backend: SB17* → —
- [ ] **R5.10** (Member types, large) **⚑ Lee (recommend drop)**: Member types · *Backend: SB18* → —
- [ ] **R5.12** (Type flows, small) **new backend scope (B8)**: Composition "Used by" on Settings plus the header count · *Backend: expose the existing private composition-usage query on `IContentService`; no model or migration change* → Unit `CompositionUsageTests.Used_by_lists_types_that_include_the_composition`; E2E `TypeFlowsTests.Composition_settings_lists_used_by_and_header_count`
- [ ] **R5.13** (Type flows, tiny) **new backend scope (B8)**: Delete guard for a composition in use, naming its types · *Backend: the service guard exists; the confirm calls R5.12's query and the refusal message names the types* → Unit `CompositionDeleteGuardTests.In_use_composition_is_refused_and_named`; E2E `TypeFlowsTests.Delete_composition_in_use_names_its_types_and_keeps_it`
- [ ] **R5.14** (Type editor, small) **new backend scope (B10)**: Property editor picker grouped by category · *Backend: a `Category` default member on `IContentProperty`, set on the built-in editors; no database* → bUnit `ListContentTypePropertiesTests.Editors_are_grouped_by_category_and_search_spans_groups`; bUnit `ContentPropertyCategoryTests.Editor_without_category_is_in_Common`

### P6. Media (size: medium; bulk select parked, B7)
**Goal:** Media is a visual library with grid, upload by drop and a proper item workspace.
**Screens:** C09, G02, G03, G04, G05, G06, G07.

**Tasks** (UI work · *backend/feature work* → acceptance test):
- [ ] **R6.1** (Media, medium): Folder grid view (Radzen DataList) with a table toggle; 'Show more' paging; empty and loading states → E2E `MediaFolderTests.Toggle_grid_table_and_page`; Snap G02
- [ ] **R6.2** (Media, small): Page-wide drag-and-drop upload with progress and errors · *Backend: Reuse the `MultipleMediaUpload` upload path* → E2E `MediaUploadTests.Drop_two_files_uploads_both_and_reports_bad_type`
- [ ] **R6.3** (Media, small): Media item workspace (image, file, SVG) with Referenced by (usage) → E2E `MediaItemTests.Edit_alt_text_and_see_usage`
- [ ] **R6.4** (Media, small): Create media and folder, move panel, delete, empty bin, restore → E2E `MediaFlowsTests.Create_move_bin_restore`
- [ ] **R6.5** (Bulk, small + small) **Parked (B7, Lee 30 Nov): moved to `ROADMAP.md` Deferred; not built**: Bulk selection bar for media and the content list view (move, delete, restore) · *Backend: SB8: bulk actions with one confirm, per-item permission checks and audit* → Unit `BulkActionsTests`; E2E `BulkTests.Select_three_and_move`

### P7. Settings, languages, dictionary, SEO, logs, users and roles (size: large)
**Goal:** Every settings and user screen follows the workspace and list patterns, with no stock grids left.
**Screens:** C16, H02, H03, H04, H05, H06, H07–H09, I02, I03, I04, I05, I06, I07.

**Tasks** (UI work · *backend/feature work* → acceptance test):
- [ ] **R7.1** (Settings, small): Global settings (General, Media, Identity tabs; API keys; admin IP allow-list) on the workspace pattern → E2E `GlobalSettingsTests.Change_setting_saves_and_reloads`
- [ ] **R7.2** (Languages, small): Languages list and Create language panel → E2E `LanguagesTests.Add_language_and_set_default`
- [ ] **R7.3** (Dictionary, small): Dictionary list and Save item panel → E2E `DictionaryTests.Add_item_with_two_languages`
- [ ] **R7.4** (Logs, small): Audit log on the shared grid defaults, filters and empty state → E2E `AuditLogTests.Filter_by_user_shows_their_save`
- [ ] **R7.5** (SEO, medium): Page checker, redirects (+ add/edit), sitemaps (+ new), SEO checker panel → E2E `SeoTests.Add_redirect_and_it_redirects`, `New_sitemap_lists_page`, `Page_checker_runs`
- [ ] **R7.6** (Users, small): Users list per role on the shared list pattern → E2E `UsersTests.List_shows_role_members`
- [ ] **R7.7** (Users, small): User editor: profile, roles, change password, admin language, delete → E2E `UsersTests.Edit_user_roles_and_password`
- [ ] **R7.8** (Roles, medium): Role editor: name, section access, role tabs and properties → E2E `RolesTests.Remove_section_access_hides_section_for_user`
- [ ] **R7.9** (Users, small–medium) **⚑ Lee (recommend defer)**: Invite user · *Backend: SB19: email invite, set-password link, expiry* → E2E `InviteTests.Invite_link_sets_password` (fake email sender)
- [ ] **R7.10** (Members, large) **⚑ Lee (recommend drop)**: Separate Members section · *Backend: SB18* → —
- [ ] **R7.11** (Permissions, huge) **⚑ Lee (recommend defer)**: Per-node, per-action permission matrix · *Backend: SB20* → —
- [ ] **R7.12** (Logs, medium) **⚑ Lee (recommend defer)**: System log viewer · *Backend: SB21* → —

### P8. Dashboards, sign-in, installer, system and empty states (size: medium)
**Goal:** Every landing page is useful, every empty list offers a real next step, and sign-in and the error pages match the brand.
**Screens:** A11, A12, C01, C13, F01, G01, H01, I01, J01–J04, J05, J06, J07, J08, K01.

**Tasks** (UI work · *backend/feature work* → acceptance test):
- [ ] **R8.1** (Empty states, small): Apply the R3.3 empty state to every list, tree, folder, search and bin, each with a real action → E2E `EmptyStatesTests.Every_empty_list_shows_a_working_action` (fresh DB)
- [ ] **R8.2** (Dashboard, medium): Content dashboard: welcome (links to real screens only), continue editing, recent activity, your activity, stat tiles; unpublished list panel · *Backend: 'My drafts' query; count queries (small)* → E2E `ContentDashboardTests.Continue_editing_opens_my_draft` and `Stat_tiles_match_counts`
- [ ] **R8.3** (Dashboards, small): Media, Structure, Settings and Users landings on the card pattern · *Backend: Count queries where tiles need them* → E2E `DashboardsTests.Each_section_landing_links_work`
- [ ] **R8.4** (Account, small): Sign in, forgot/reset password, register, confirm email, external login, access denied; site fallback pages in the same card → E2E `AccountTests.Sign_in_wrong_password_then_right` and `Forgot_password_sends_link` (fake email)
- [ ] **R8.5** (Installer, small): Installer steps, messages and notices → E2E `InstallerTests.Fresh_install_completes_on_empty_db`
- [ ] **R8.6** (System, small): Admin 404 and 403 pages, error boundary panel, Blazor error bar; decide whether the IP refusal gets a page → E2E `SystemStatesTests.Unknown_admin_route_shows_404_with_way_back`; bUnit `AdminErrorBoundaryTests`

### P9. Accessibility and polish sweep (size: medium)
**Goal:** Zero axe failures, every keyboard journey passes, and Lee signs off the final before/after pairs.
**Screens:** B01.

**Tasks** (UI work · *backend/feature work* → acceptance test):
- [ ] **R9.1** (A11y, medium): WCAG 2.2 AA sweep: focus not obscured by sticky bars (2.4.11), 24px targets (2.5.8), reflow at 320 (1.4.10), contrast, labels → Axe across the whole E2E suite: 0 violations; E2E `KeyboardJourneyTests` (all) pass
- [ ] **R9.2** (Motion, tiny): Reduced motion respected → E2E `MotionTests.Reduced_motion_disables_transitions`
- [ ] **R9.3** (Theme, small): Dark-theme pass on every screen → Snap dark set reviewed; Axe contrast in dark
- [ ] **R9.4** (Wording, small): Wording pass: sentence case, verbs on buttons, plain messages · *Backend: Resource files only* → Unit `ZauberTextResourceTests` (existing) pass; review list in the Progress log
- [ ] **R9.5** (Sign-off, small): Final before/after pairs for Lee → Lee's sign-off recorded in the Progress log
- [ ] **R9.6** (Tree, tiny): ZA-472 (tree focus after redraw): keep our workaround; **held, not raised upstream without Lee** → E2E `TreeKeyboardTests.Focus_survives_expand_and_refresh`

## 14. Testing method
**Principle:** every control is proven to work end to end before it's called done (§2.1). Tests run **locally** against a **scratch database only**.

### 14.1 Scratch database
- The E2E fixture (R0.1) creates a **fresh SQLite database per run**, in a temp folder, and seeds fixed sample data:
  - a site with about 40 pages, including one page with blocks nested 3 levels deep, drafts, a protected page and binned items;
  - media folders with images and files;
  - content, element and composition types;
  - two languages and dictionary items;
  - users in three roles (admin, editor, member);
  - redirects and a sitemap.
- Seed through the real services (`IContentService`, `IMediaService`, `IMembershipService` …), not raw SQL, so the data is valid.
- **Never** connect a test or a manual run to a live database or to the working `app.db`. Never commit a database file (`app.db` is never committed).
- Fake external services in tests: the email sender, and the clock where scheduling is tested.

### 14.2 Tools
| Kind | Tool | Where | What it proves |
|---|---|---|---|
| End-to-end | **Playwright for .NET** + xUnit | `tests/ZauberCMS.Admin.E2E/` (new, R0.1) | Each control works on the running app (click, type, save, reload, check the data) |
| Visual snapshots | Playwright screenshots, compared with approved baselines | Same project, `Snapshots/` | Each screen matches its approved mock-up at **390, 1280, 1440 and 1920**, in **light and dark**. Dates, avatars and other moving data are masked |
| Accessibility | **axe-core** (`Deque.AxeCore.Playwright`), WCAG 2.2 AA tags | Same project, `Accessibility/` | 0 violations on every screen, with menus, panels and dialogs open and closed |
| Keyboard journeys | Playwright, keyboard only | Same project, `Keyboard/` | Each journey works by keyboard, with focus visible and in order. Journeys: shell (skip link → sections → tree → Shift+F10 menu); workspace (name → tabs → fields → Ctrl+S → publish menu → panel and focus return); block list (add, move, nest 3 deep, cancel); media upload by button; settings form |
| Components | **bUnit** | `tests/ZauberCMS.Components.Tests/` (existing) | New shared components (side-panel shell, toast helper, states kit, empty state, editor row, block row) render the right markup, roles and states |
| Core | xUnit | `tests/ZauberCMS.Core.Tests/` (existing) | The backend for each feature (save, copy, validation bubbling, bulk, queries) |
| Design-system guard | xUnit over the source tree | `tests/ZauberCMS.Components.Tests/` (extend the existing guard, R0.3/R1.7) | No `!important`, no new inline `Style=`, no Tailwind spacing or colour in admin files, no raw hex, buttons in the vocabulary, every `--zauber-*` used exists in `tokens.json` |

### 14.3 Before and after pairs
- **When:** P0 captures the "before" set. Each phase captures "after" for every screen it changed.
- **What:** a side-by-side PNG pair per screen (before | after) at 1440 light, plus 390 and dark where they changed, saved as artefacts for Lee.
- **Not committed by default.** Commit them only if Lee asks; they're big.

### 14.4 How to run (fill in the exact commands in R0.1)
- **Build:** `dotnet build`. **All tests:** `dotnet test`.
- **E2E only:** `dotnet test tests/ZauberCMS.Admin.E2E`. Install the Playwright browsers once with the script that the build puts in `bin/`.
- **Updating a snapshot baseline** is allowed only after Lee has approved the screen's new look. Say so in the commit message.

## 15. Working rules for agents
1. **Read this guide in full** before any admin UI work, then read `ROADMAP.md` (to find the next *Ready* task) and the task's mock-ups.
2. **Where:** Developer works on Morpheus in `C:\Projects\ZauberCMS`, branch **`rework-2026` only**. There are no feature branches. Never push or merge `main-static`.
3. **Commits:** small, one logical step each, following the repo's own commit rules (see `AGENTS.md`). Commit the code, its tests, the `ROADMAP.md` status change and the Progress log row together.
4. **Never push, merge or force-push without Lee's explicit OK.** Never rewrite pushed history.
5. **Model:** use the best available coding model with high reasoning, and confirm it with Lee before coding starts.
6. **Order:** take tasks in `ROADMAP.md` order within a phase, respecting the dependencies. Don't start a task whose mock-ups aren't approved (§2.2), or a ⚑ task without Lee's scope decision.
7. **No dead UI** (§2.1). If you find that a control's feature doesn't exist, leave the control out and record it in the Progress log.
8. **Review:** at the end of each phase, run a **fresh doublecheck review** (a new agent with no build context, over the phase's whole diff) and fix what it finds.
9. **Phase approval:** Lee approves each phase's result (before/after pairs and the test report) before the next phase starts, unless he says otherwise.
   - **Sign-off style:** _to be decided by Lee (per phase, or the whole plan once; see `PLAN.md` §6)_.
10. **Keep values in tokens** (§5.5). Keep Radzen upgrades out of UI tasks: an upgrade is its own task with a full snapshot run.
11. **Don't touch the front-end sites or starter kits** as part of this work.
12. **Before you stop:** add a Progress log row (§17) with the date, who you are, the phase, the commit, what you did, the next step and any blockers. Leave the working tree clean or explain why not.
13. **If you're unsure:** stop and ask Lee (through the owning agent) rather than guess. Write the question in the Progress log's Blockers column.

## 16. Significant new backend (Lee's scope decisions)
These features don't exist today and need substantial backend work. Their controls stay out of the UI until Lee approves and they're built. Record decisions in `ROADMAP.md` ("Record each decision here").

| # | Feature | Controls it unlocks | Size | Recommendation |
|---|---|---|---|---|
| SB1 | **Preview on site** (signed-in rendering of the draft) | Save and preview, Preview on site, Ctrl+Shift+P | medium | **Build in this programme (P3).** It's a core editorial action. Until it ships, the footer shows no preview control |
| SB2 | **Publish with descendants** (recursive publish with permission checks, a progress summary and an audit entry) | Publish menu item | medium | **Build in this programme (P3)**, or defer if Lee wants a smaller P3 |
| SB3 | **Scheduled publish / unpublish** (publish and expiry dates on content, a background job, time zones, status, tree clock icon, permissions) | Schedule publish…, Scheduled tree state | large | **Defer.** Leave it out of the menu and the tree until it's built as its own feature |
| SB4 | **Blueprints** (save a page as a template and create from it) | Create from blueprint… | large | **Drop from the UI.** Revisit as a separate feature if Lee wants it |
| SB5 | **Global search** (Ctrl+K across content, media, content types and users, by name and alias, filtered by section permission, using existing queries, no index) | Header search, command palette | medium | **Build in this programme (P2).** A full-text search index would be a separate large item; defer it |
| SB6 | **Per-page action history** (moves, publishes, unpublishes and access changes from the audit log on the Info timeline) | Full Info history | medium | **Defer.** P3 builds the timeline from versions (small), which is real data |
| SB7 | **Content references** ("Referenced by" between pages) | Info: Referenced by | medium | **Defer.** Show Referenced by on media items only, where usage already exists |
| SB8 | **Bulk actions** (move, delete and restore many, in one confirm, with per-item permission checks and audit) | Media and list bulk bar | small | **Parked (Lee, 30 Nov 17:14, as B7).** `ROADMAP.md` Deferred |
| SB9 | **Created by** on content (schema, three migrations) | Info: "Created … by" | small | **Build in P3** if Lee wants it, otherwise show the date only |
| SB10 | Help destination | Header Help | tiny | **Build only if there's a real docs URL**, otherwise drop |
| SB11 | **Block validation bubbling** (validate the whole block tree on page save, including unopened blocks; map errors to block paths; marks on the block, parents, list, tab count and summary; a link that opens the panel stack) | Block error marks, summary links | medium | **Lee, 30 Nov:** P4 validates opened blocks only (client-side bubbling). Whole-tree server validation is deferred (`ROADMAP.md` Deferred) |
| SB12 | **Block copy / paste / clipboard** (copy one or many blocks with their subtree, paste into any list at any depth, new ids, allowed-type and depth checks; clipboard per user, kept for the session) | Copy, Paste, Clipboard in the block menu and catalogue | medium | **Lee, 30 Nov: deferred** (not in P4; `ROADMAP.md` Deferred). No Copy icon, Clipboard tab or Paste button until Lee approves B1 |
| SB13 | **Block settings** (an optional second element type per block for layout options, saved with the block, shown in the panel's Settings tab, versioned and copied with the block) | Block "Settings" tab | large | **Lee, 30 Nov: yes (P4).** Each block's settings are a separate Content row, saved, versioned, copied and deleted with the tree (data-model change) |
| SB14 | **Unlimited block depth** (lift `NestedContentTree.MaxDepth = 20`) | Nesting past 20 levels | small (code) / medium (performance proof) | **Lee, 30 Nov: keep the 20-level safety limit**, with a clear message at the limit |
| SB15 | **Block min / max and hard allowed types** | List limit messages | small | **Lee, 30 Nov: yes (P4)**, min/max counts and allowed types enforced on save |
| SB16 | **Data types** (shared, named editor configurations reused across properties, with "used by") | Data types list and editor | huge | **Dropped (Lee, 30 Nov, via Jarvis, verified by DM, as B9).** ZauberCMS configures editors per property (F09), which works. `ROADMAP.md` Dropped |
| SB17 | **Media types** (user-defined media types with their own properties) | Media types list and editor | large | **Defer.** `MediaType` is a fixed enum today |
| SB18 | **Member types** and a separate **Members** section | Member types, Members list and editor | large | **Drop for now.** Members are users in member roles, and roles already carry properties |
| SB19 | **Invite user** (email invite, set-password link, expiry) | Users: Invite | small–medium | **Defer** unless Lee wants it. It needs the email sender to be configured |
| SB20 | **Granular permissions** (per node and per action, like Umbraco's user group permissions) | Permission matrix in the role editor | huge | **Defer.** Section access per role exists today |
| SB21 | **System log viewer** (application logs, filters, levels) | Settings: Logs | medium | **Defer.** The audit log covers editor actions |
| SB22 | **Template editor** | Structure: Templates editor | — | **Drop.** Views are code (code-first by design) |
| — | Culture and hostnames | Menu item | — | Already exists. No new backend |

## 17. Progress and handover log
**Every agent adds a row before stopping.** Newest at the bottom. Dates are UK time.

| Date | Agent | Phase | Commit | What was done | Next step | Blockers |
|---|---|---|---|---|---|---|
| 30 Nov 2026 | Design Manager + Development (docs) | Design stage 1 / docs | — (docs staged; Developer to commit to `rework-2026` locally) | Stage 1 mock-ups approved by Lee (16:02): tokens, shell and tree (14 states), content workspace (with validation), Info view, mobile shell. Wrote `AUDIT.md`, `PLAN.md`, `BLOCKLIST-CURRENT.md`, `SCREENS.md`, `ROADMAP.md` and this guide. Feature inventory taken at `fee5f1f0` | Developer copies `Docs/ui-ux/` into the repo and commits it. Design Manager draws stage 2 (block list first, then side panel, prompts and the rest of `SCREENS.md`). Lee decides the build go-ahead, sign-off style and §16 scope | **The build isn't approved yet**; §16 scope decisions; sign-off style |
| 30 Nov 2026 | Developer (docs) | Design batch 2 / docs | Local commit on `rework-2026`, not pushed (see `git log`) | Added the block list mock-up pack [`mockups/blocklist/`](mockups/blocklist/README.md) (D01–D15), updated `SCREENS.md` and `RADZEN-FLAGS.md`, and the re-rendered DIRECTION and Stage 1 mock-ups. Recommendation: stacked side panels, nothing edited inline | Lee reviews the block list mock-ups | — |
| 30 Nov 2026 | Developer (docs) | P4 scope / docs | Local commit on `rework-2026`, not pushed (see `git log`) | **Lee scope calls (16:43):** B1 copy/paste deferred (mock-ups kept, marked DEFERRED; no Copy icon, Clipboard tab or Paste button until Lee approves B1); B2 per-block settings yes (separate Content row, data-model change); B3 yes (picker groups, cover images, panel size per block type); B4 yes (min/max and allowed types enforced on save); B5 opened blocks only in P4, whole-tree server validation deferred; depth stays 20; B6 block grid deferred. Recorded in `ROADMAP.md` (P4, Deferred, decisions table) and `SCREENS.md` | — | B1 needs Lee's approval before any copy/paste UI |
| 30 Nov 2026 | Developer (docs) | Design batch 3 / docs | Local commit on `rework-2026`, not pushed (see `git log`) | Added screens 5–12 mock-ups [`mockups/screens-05-12/`](mockups/screens-05-12/README.md) and refreshed `SCREENS.md` and `RADZEN-FLAGS.md` (flags 20–27). Recorded the design decisions in §7 and R1.8 (sentence-case copy pass, P1). **B7 bulk select parked (Lee, 17:14):** R6.5 moved to `ROADMAP.md` Deferred, G04 and `s07-e` marked PARKED; hard rule: no checkboxes, bulk bar or bulk actions until Lee approves B7 | — | B7 parked until Lee approves |
| 30 Nov 2026 | Developer (docs) | Design batch 4 / docs | Local commit on `rework-2026`, not pushed (see `git log`) | Added the type editor mock-ups [`mockups/types/`](mockups/types/README.md) (batch 4: F01–F11, 18 pages) on the shared surface, and the s06 second round (today's `PropertyEditor.razor` row, no "Change editor"). Applied the §7.10, R5.2 and R5.6 changes; refreshed `SCREENS.md`; `ROADMAP.md` P5 links the batch. Scope: B8 Used by, B9 shared data types, B10 picker categories and T1 chips multi-select awaiting Lee; B11 groups inside a tab not planned (clashes with Lee's 15:40 visual-only call) | Lee reviews batch 4 and decides B8–B10 and T1 | T1 and B8–B10 await Lee |
| 30 Nov 2026 | Developer (docs) | Design batch 5 / docs | Local commit on `rework-2026`, not pushed (see `git log`) | Added batch 5 mock-ups [`mockups/admin/`](mockups/admin/README.md) (32 pages: users, roles, members, languages, dictionary, Global settings Media and Identity, audit log, recycle bins with Restore to a chosen place, Media dashboard) on the shared surface. Applied Design's `SCREENS.md` changes (B08, C14, F16, F17, G01, G07, H02–H05, I01, I03, I04, I06, K07; F17 now points to I04). `ROADMAP.md` P7 links the batch; U1–U6, C1–C7 and D1–D2 recorded as awaiting Lee. No guide rule changes | Lee reviews batch 5; **U5 needs one answer before the build** (bin as a sidebar group in `p08` or a foot link in `p09`) | U1–U6, C1–C7, D1–D2 await Lee |
| 30 Nov 2026 | Developer (docs) | Design batch 6 / docs | Local commit on `rework-2026`, not pushed (see `git log`) | Added batch 6 mock-ups [`mockups/editor-settings/`](mockups/editor-settings/README.md) (F10: all 17 editor settings forms `f10-a`…`f10-r`, mobile `f10-s`) and the "feature not present" list (`FEATURE-NOT-PRESENT.md`, nothing drawn). `f10-a` replaces batch 4 `t03-a` (marked in `SCREENS.md` and `mockups/types/README.md`). Applied Design's `SCREENS.md` changes (F10, H02). `ROADMAP.md` P5 links the batch; S1–S6, B6-C1, B6-C2 and B6-R2 recorded as awaiting Lee; code bug R5.11 (Google Maps default longitude `0.1278` → `-0.1278`) recorded, docs only. No guide rule changes | Lee reviews batch 6 and decides S1–S6, B6-C1, B6-C2, B6-R2; R5.11 waits for the build go-ahead | S1–S6, B6-C1, B6-C2, B6-R2 await Lee |
| 30 Nov 2026 | Developer (docs) | P5 scope, U5 / docs | Local commit on `rework-2026`, not pushed (see `git log`) | **Lee's scope calls (Lee, 30 Nov, via Jarvis, verified by DM):** B8 "Used by" for compositions yes (new backend scope R5.12 usage query, R5.13 delete guard); B10 picker categories yes (R5.14, code only); T1 chips yes for the Structure tab's Allowed child content types only (views, compositions and F10 forms stay ListBox); B9 / SB16 shared data types dropped (R5.8 to `ROADMAP.md` Dropped). **U5 (Lee, 30 Nov 19:15, via Jarvis, verified by DM):** the recycle bin is a link pinned to the bottom of the Content and Media sidebars with a count badge, as on `s07-a`; no new backend (R2.9). §7.10 and the sidebar rules updated; `SCREENS.md` marks the redraws | Design Manager redraws batch 7: `t02-a`, `t02-b`, `t10-b`, `t06`, `t07-a`, `t08-a`, `t08-b`, a composition delete confirm, and batch 5 `p08-*` | — |
| 30 Nov 2026 | Developer (docs) | Design batch 7 / docs | Local commit on `rework-2026`, not pushed (see `git log`) | Added batch 7 to [`mockups/types/`](mockups/types/README.md) (9 pages, light and dark; `css/zauber-b7.css`): B10 picker with categories (`t02-a-editor-picker-categories-B10`, `t02-b-editor-picker-search-B10`, `t10-b-mobile-390-editor-picker-B10`), B8 Used by (`t08-a-composition-design-B8`, `t08-b-composition-settings-B8`) and composition delete confirms (`t11-a-delete-composition-in-use-B8`, `t11-b-delete-composition-unused`), T1 ListBox back on `t06` and `t07-a`. Same-name pages overwritten in place; renamed ones added and batch 4's marked replaced. `SCREENS.md` F02–F05, F08, F09, F13 and the ROADMAP P5 rows updated; batch 7 redraw marks cleared | U5, B9 and the rest (next commit) | — |
| 30 Nov 2026 | Developer (docs) | U5, B9, R1.9 / docs | Local commit on `rework-2026`, not pushed (see `git log`) | U5 drawn: main `02b-tree-states` (bin foot link, `../css/zauber-components.css` current style), batch 5 `p08-a`…`p08-e` re-rendered and `p08-g`…`p08-j` added (bin list, empty, mobile). s11-a API keys as today's control and s12-f re-rendered (`zauber-screens.css`). B9 traces removed: batch 4 `t03-a`, 18 batch 6 `f10-*` forms. ROADMAP R2.9, R3.16, R6.4 and the U5 row updated; new copy task R1.9 (one editor display name, with code citations). Lee attributions now read "via Jarvis, verified by DM" | Lee's review of the round 7 mock-ups; the open U, C, D, S and B6 flags | — |

## 18. File index (`Docs/ui-ux/`)

| Path | What it is |
|---|---|
| `UI-UX-GUIDE.md` | This guide (mandatory) |
| `ROADMAP.md` | Every task by phase, with its status. Agents update it |
| `SCREENS.md` | Every admin screen and state, with ID and mock-up status (Design Manager's work list) |
| `PLAN.md` | The short plan for Lee |
| `AUDIT.md` | The audit at `fee5f1f0`: findings, evidence, Umbraco reference |
| `BLOCKLIST-CURRENT.md` | How the block list editor works today, and what's missing |
| `DIRECTION.md`, `DIRECTION.pdf`, `DIRECTION.png`, `DIRECTION@2x.png` | Design direction (stage 1) |
| `README.md` | Design Manager's index of the design package |
| `RADZEN-FLAGS.md` | What the design needs from Radzen; L1–L8 cross-check and new flags |
| `contrast.md` | WCAG 2.2 AA contrast measurements (104 pairs, 0 fails) |
| `tokens/tokens.json` | Token source of truth |
| `tokens/tokens.md` | Token explanations and Radzen mapping |
| `tokens/overrides.css` | Token and selector layer, the basis of `zauber-theme.css` |
| `mockups/png/*@1x.png`, `*@2x.png` | Approved stage 1 screens (00 direction, 01 tokens, 02 shell and tree, 02b tree states, 02c/02d mobile, 03 workspace, 04 Info) |
| `mockups/html/*.html` | Live HTML of the same screens (open in a browser) |
| `mockups/css/zauber-components.css` | Composed-component CSS used by the mock-ups (basis of the build's `zauber-components.css`) |
| `mockups/vendor/_content/…` | Radzen Standard CSS, fonts and icons the HTML needs to render |
| `mockups/assets/` | Sample image used in the mock-ups (AI-generated stand-in, not a ZauberCMS asset) |
| `reference/board.png`, `reference/raw/*.png`, `reference/SOURCES.md` | Umbraco 17.8.2 reference captures and their sources |
