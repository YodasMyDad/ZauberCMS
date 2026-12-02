# ZauberCMS admin UI & UX guide

> **Mandatory for any work on the ZauberCMS admin/backoffice UI.** Any agent (Claude Code, Cursor, Codex and so on) or person must read this guide in full before changing an admin screen, and follow it end to end. It's written so you need no other context. Where it points to another file, that file lives in this folder (`Docs/ui-ux/`).

- **Status:** the design track finished on 1 Dec 2026: every mock-up is approved (stage 1 by Lee on 30 Nov, 16:02; the rest by Lee on 1 Dec, the last ones under his pre-approval L-8 in `ROADMAP.md`). The build starts from `ROADMAP.md` P0, with PB beside it (OL-1, settled by L-8; §13, §17). Reviewed on 30 Nov: the findings are in [`REVIEW.md`](REVIEW.md), and the fixes are tasks in `ROADMAP.md`.
- **Baseline:** `rework-2026` at `fee5f1f021b5e96336cd7a00e9aa40879a64e51f` (30 Nov 2026).
- **Companion files:**
  - [`ROADMAP.md`](ROADMAP.md): every task, phase by phase, with its status. Update it as you work.
  - [`SCREENS.md`](SCREENS.md): every admin screen and state, with its ID and mock-up status.
  - [`REVIEW.md`](REVIEW.md): the 30 Nov review of the plan, mock-ups and compositions code.
  - [`history/AUDIT.md`](history/AUDIT.md): why this work exists (frozen). [`history/PLAN.md`](history/PLAN.md): the first plan for Lee (superseded by `ROADMAP.md`).
  - [`BLOCKLIST-CURRENT.md`](BLOCKLIST-CURRENT.md): how the block list works today.
  - [`DIRECTION.md`](DIRECTION.md): the design direction.
  - [`tokens/`](tokens/): the source of every value.
  - [`contrast.md`](contrast.md): the contrast measurements.
  - [`RADZEN-FLAGS.md`](RADZEN-FLAGS.md): what the design needs from Radzen.
  - [`mockups/`](mockups/): the mock-ups, every batch approved (1 Dec). Superseded and deferred pages sit in each batch's `*-superseded/` and `*-deferred/` folders. Never build from those.
  - **The mock-ups are frozen (Lee, 1 Dec).** After the design-track commit, `mockups/` is the record of the approved design; M0.9 was the last shared-CSS pass. A later change to `mockups/css`, `tokens/` or the app's CSS never means re-rendering the PNGs. Only a screen whose design changes gets its own pages redrawn (`mockups/src/render.py` with a glob of those pages). CSS drift is caught in the real app by the Playwright snapshot tests (§14), not by the mock-ups. See [`mockups/src/README.md`](mockups/src/README.md).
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
13. Phases (in `ROADMAP.md`)
14. Testing method
15. Working rules for agents
16. Scope decisions (in `ROADMAP.md`)
17. Progress and handover log
18. File index (in `README.md`)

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
   - The mock-ups draw some of Umbraco's controls that ZauberCMS doesn't have (for example Schedule publish, Create from blueprint, Publish with descendants). They appear in the UI **only** when §12 says *Full*, or when their `ROADMAP.md` task is in a phase and built. Preview on site and Publish with descendants are approved (R3.12, R3.13). Schedule, blueprints, search and Help are not in this programme.
   - Disabled is allowed only for a real, temporary condition, such as "Save" while nothing has changed or while a save is running. When you use it, say why with a tooltip or helper text.
2. **No screen is built without an approved mock-up.** A task moves to *Ready* in `ROADMAP.md` only when every screen ID it lists in `SCREENS.md` has an approved mock-up in light and dark. If a mock-up is missing, stop and ask for one; don't design it in code.
3. **Lee decides scope.** Nothing in `ROADMAP.md`'s "Deferred" or "Not in this programme" is built until Lee moves it into a phase.
4. **Never push, merge or force-push** without Lee's explicit OK. Small local commits on `rework-2026` only.
5. **Values come from the tokens.** Never invent a colour, size, space, radius, shadow, duration or z-index. If you need a new one, add it as a token (§5.5) and record it in the Progress log.
6. **No `!important`, no new inline `Style=`, and no Tailwind spacing or colour utilities in admin markup.** The design-system guard test enforces this.
7. **Local scratch database only.** Never point the app or a test at a live database or the working `app.db`.
8. **Keep `ROADMAP.md` and the Progress log (§17) current.** Update them before you stop, every time.
9. **One editor surface, everywhere** (Lee, 30 Nov 17:13). Every workspace uses the same tab bar, background, group cards and property rows as the content workspace (§6.14). No screen gets its own tab style, its own canvas, or a different card or row. If a screen seems to need one, extend §6.14 instead.

## 3. Design principles
1. **The content is the loudest thing on screen.** The chrome steps back: neutral cool surfaces and hairlines instead of shadows, with one confident accent (Zauber blue).
2. **Calm, editorial, precise.** Sentence case everywhere, no letter-spaced capitals, seven type roles and a 4px spacing grid.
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
- The scrims in the mock-ups use the token `color-scrim` (fixed 1 Dec).
- Likewise, `RADZEN-FLAGS.md` flag 5 says the name field is 22px/600. The token `type-display` is **600 24px/32px**, and the token wins.

### 4.1 Colour (light and dark)
| Token (`--zauber-*`) | Light | Dark | Radzen variables it drives | Use |
|---|---|---|---|---|
| `color-canvas` | `#F4F5F7` | `#09090B` | `--rz-body-background-color` | Page background behind cards (RadzenBody). |
| `color-surface` | `#FFFFFF` | `#18181B` | `--rz-base-background-color`, `--rz-card-background-color`, `--rz-input-background-color`, `--rz-input-hover-background-color`, `--rz-input-focus-background-color`, `--rz-tabs-background-color`, `--rz-tabs-tab-selected-background-color`, `--rz-panel-background-color` | Cards, workspace header band, footer, inputs. |
| `color-surface-alt` | `#F9FAFB` | `#1C1C1F` | `--rz-sidebar-background-color`, `--rz-tree-background-color`, `--rz-card-flat-background-color`, `--rz-input-disabled-background-color` | Tree sidebar, flat cards, disabled inputs. |
| `color-surface-raised` | `#FFFFFF` | `#1C1C1F` | `--rz-dropdown-open-background-color`, `--rz-menu-background-color`, `--rz-dialog-background-color`, `--rz-dialog-title-background-color` | Menus, popovers, split-button menu (with elevation-2), dialogs (with elevation-3; one surface for the title bar and the body, so dark shows no seam). |
| `color-surface-hover` | `#EEF0F3` | `#27272A` | `--rz-tree-node-hover-background-color`, `--rz-menu-item-hover-background-color`, `--rz-dropdown-item-hover-background-color`, `--rz-button-base-background-color` | Hover fill for rows, menu items, text buttons. |
| `color-divider` | `#E4E6EB` | `rgba(255,255,255,0.1)` | `--rz-base-200` | Hairlines: card borders, header/footer rules, table rows. Decorative, not a control boundary. |
| `color-border-control` | `#848A9A` | `#71717A` | — (used by the component layer / composed components) | Input, checkbox and outlined-button borders (WCAG 1.4.11 ≥3:1). |
| `color-border-control-hover` | `#5B6170` | `#A1A1AA` | — (used by the component layer / composed components) | Input border on hover. |
| `color-text-title` | `#12141C` | `#FAFAFA` | `--rz-text-title-color` | Workspace name, card headings, selected header tab. |
| `color-text` | `#2B2F3A` | `#E4E4E7` | `--rz-text-color`, `--rz-input-value-color`, `--rz-menu-item-color`, `--rz-tabs-tab-color`, `--rz-grid-cell-color`, `--rz-button-base-color` | Body text, values, menu items. |
| `color-text-secondary` | `#555B6A` | `#A1A1AA` | `--rz-text-secondary-color` | Help text, meta, unselected icons. |
| `color-text-tertiary` | `#60667A` | `#8B8B94` | `--rz-text-tertiary-color`, `--rz-input-placeholder-color`, `--rz-tree-node-toggle-color` | Placeholders, captions, tree carets. Still ≥4.5:1. |
| `color-text-disabled` | `#8A90A0` | `#63636B` | `--rz-text-disabled-color` | Disabled text only (exempt from 1.4.3). |
| `color-accent` | `#3B55E6` | `#4A63E8` | `--rz-primary`, `--rz-secondary`, `--rz-info`, `--rz-splitbutton-background-color` | Primary actions, selected indicators, links on light. |
| `color-accent-hover` | `#2F47CC` | `#3F59DA` | `--rz-primary-dark`, `--rz-secondary-dark`, `--rz-info-dark`, `--rz-primary-light`, `--rz-secondary-light`, `--rz-info-light` | Hover on primary fill. |
| `color-accent-pressed` | `#263CB0` | `#3650CC` | `--rz-primary-darker`, `--rz-secondary-darker`, `--rz-info-darker` | Pressed primary. |
| `color-accent-text` | `#3348D1` | `#8C9EFF` | `--rz-link-color` | Links and accent-coloured text on surfaces. |
| `color-accent-tint` | `#ECEFFE` | `#27272A` | `--rz-primary-lighter`, `--rz-secondary-lighter`, `--rz-info-lighter`, `--rz-tree-node-selected-background-color`, `--rz-dropdown-item-selected-background-color`, `--rz-dropdown-item-selected-hover-background-color` | Selected row fill (tree, list, menu). |
| `color-on-accent` | `#FFFFFF` | same | `--rz-on-primary`, `--rz-on-primary-dark`, `--rz-on-primary-darker`, `--rz-on-secondary`, `--rz-on-info` | Text and icons on accent fill. |
| `color-on-accent-tint` | `#2236B0` | `#FAFAFA` | `--rz-on-primary-lighter`, `--rz-on-secondary-lighter`, `--rz-on-info-lighter`, `--rz-tree-node-selected-color`, `--rz-dropdown-item-selected-color`, `--rz-dropdown-item-selected-hover-color` | Text on the selected tint. |
| `color-positive` | `#0E7A46` | `#13804B` | `--rz-success`, `--rz-success-light` | Save and publish fill; published dot. |
| `color-positive-hover` | `#0B6B3D` | `#0F7343` | `--rz-success-dark` | Hover on positive fill. |
| `color-positive-pressed` | `#095A33` | `#0D6B3E` | `--rz-success-darker` | Pressed positive. |
| `color-positive-text` | `#0E7A46` | `#5FD394` | — (used by the component layer / composed components) | Positive text on surfaces. |
| `color-positive-tint` | `#E7F4EC` | `#1A2E25` | `--rz-success-lighter` | Published badge fill, success toast. |
| `color-on-positive-tint` | `#0B5E36` | `#8EE3B4` | `--rz-on-success-lighter` | Text on positive tint. |
| `color-danger` | `#C62B3B` | `#D0384A` | `--rz-danger`, `--rz-danger-light` | Destructive confirm fill; error borders. |
| `color-danger-hover` | `#A82331` | `#B92E3F` | `--rz-danger-dark`, `--rz-danger-darker` | Hover on danger fill. |
| `color-danger-text` | `#C62B3B` | `#FF6467` | — (used by the component layer / composed components) | Error messages, destructive menu items. |
| `color-danger-tint` | `#FCECEE` | `#342124` | `--rz-danger-lighter` | Error summary, invalid tab badge. |
| `color-on-danger-tint` | `#A3202F` | `#FFB3BA` | `--rz-on-danger-lighter` | Text on danger tint. |
| `color-warning` | `#B26A00` | `#F5B454` | `--rz-warning`, `--rz-warning-light`, `--rz-warning-dark`, `--rz-warning-darker` | Warning icon, unsaved-changes dot. |
| `color-warning-tint` | `#FFF4E0` | `#332B22` | `--rz-warning-lighter` | Draft/unsaved badge fill. |
| `color-on-warning-tint` | `#7A4800` | `#F8CD86` | `--rz-on-warning-lighter` | Text on warning tint. |
| `color-header-bg` | `#121527` | `#09090B` | `--rz-header-background-color` | 56px section header. |
| `color-header-text` | `#A9AFC2` | `#A1A1AA` | `--rz-header-color` | Unselected section links, header icons. |
| `color-header-text-active` | `#FFFFFF` | `#FAFAFA` | — (used by the component layer / composed components) | Selected section link. |
| `color-header-hover` | `#1E2236` | `#18181B` | — (used by the component layer / composed components) | Header link/icon hover fill. |
| `color-header-indicator` | `#8D9BFF` | `#4A63E8` | — (used by the component layer / composed components) | 3px selected-section bar. |
| `color-spark` | `#F2B544` | same | — (used by the component layer / composed components) | Logo star only. Never a UI colour. |
| `color-focus` | `#3B55E6` | `#7185F4` | `--rz-outline-color` | Focus ring on surfaces. |
| `color-focus-on-dark` | `#9AABFF` | `#7185F4` | — (used by the component layer / composed components) | Focus ring inside the dark header. |
| `color-scrim` | `rgba(13,15,24,0.48)` | `rgba(0,0,0,0.6)` | — (used by the component layer / composed components) | Backdrop behind side panels and dialogs. |

### 4.2 Neutral ramp (Radzen `--rz-base-*`)

| Step | Light | Dark | Why |
|---|---|---|---|
| 50 | `#FFFFFF` | `#FAFAFA` |  |
| 100 | `#F4F5F7` | `#E4E4E7` | light body bg |
| 200 | `#E4E6EB` | `#D4D4D8` | not written: set from `color-divider` (below) |
| 300 | `#D5D8DF` | `#A1A1AA` |  |
| 400 | `#B4B9C4` | `#8B8B94` |  |
| 500 | `#848A9A` | `#71717A` | control borders (both) |
| 600 | `#60667A` | `#3F3F46` |  |
| 700 | `#555B6A` | `#27272A` |  |
| 800 | `#2B2F3A` | `#18181B` | light text / dark surface |
| 900 | `#12141C` | `#09090B` | light title / dark canvas |

**Step 200 comes from `color-divider`, in both modes.** The radzen map sets `--rz-base-200` to `color-divider` (§4.1), and `build_tokens.py` leaves a ramp step the map sets to the map. When the ramp wrote step 200 too, the dark block's stronger selector won, so dark `--rz-base-200` was `#D4D4D8` instead of the divider (ZA-666). Light is unchanged: `#E4E6EB` either way.

### 4.3 Type
Seven roles plus the font settings. Use tabular numerals (`font-variant-numeric: tabular-nums`) for dates, counts and IDs, and the system monospace (`font-mono`) for GUIDs. Buttons use `type-body` at weight 500.

| Token (`--zauber-*`) | Light | Dark | Radzen variables it drives | Use |
|---|---|---|---|---|
| `font-sans` | `"Inter", "Segoe UI", system-ui, -apple-system, sans-serif` | same | `--rz-text-font-family` | Inter Variable, self-hosted from Radzen.Blazor's own fonts folder. |
| `font-features` | `"cv11", "ss01"` | same | — (used by the component layer / composed components) | Inter single-storey a off; open digits. Applied on body. |
| `font-mono` | `ui-monospace, "Cascadia Mono", "Segoe UI Mono", Menlo, monospace` | same | — (used by the component layer / composed components) | The system monospace: GUIDs, aliases, code, a pattern or a path. |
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
| `space-icon-gap` | `6px` | same | — (used by the component layer / composed components) | The gap between an icon and its text: buttons, the view bar, badges, field messages (§6.1). |
| `space-button-inline` | `14px` | same | — (used by the component layer / composed components) | The inline padding of a default (md) button; a small button uses `space-3`. |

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
| `elevation-0` | `none` | same | `--rz-card-shadow`, `--rz-header-shadow`, `--rz-button-shadow`, `--rz-button-hover-shadow`, `--rz-button-focus-shadow`, `--rz-button-active-shadow`, `--rz-panel-shadow`, `--rz-shadow-0` | Everything in the page: cards sit on the canvas with a 1px divider, no shadow. |
| `elevation-1` | `0 1px 2px rgba(18,20,28,0.06)` | `0 1px 2px rgba(0,0,0,0.4)` | `--rz-shadow-1` | Sticky workspace header/footer once content scrolls under them. |
| `elevation-2` | `0 0 0 1px rgba(18,20,28,0.08), 0 4px 8px -2px rgba(18,20,28,0.08), 0 12px 24px -4px rgba(18,20,28,0.12)` | `0 0 0 1px rgba(255,255,255,0.1), 0 4px 6px -1px rgba(0,0,0,0.3), 0 2px 4px -2px rgba(0,0,0,0.3)` | `--rz-shadow-2`, `--rz-shadow-3`, `--rz-splitbutton-menu-shadow`, `--rz-dropdown-panel-shadow`, `--rz-notification-shadow` | Menus, popovers, split-button menu, toasts. |
| `elevation-3` | `0 24px 64px -12px rgba(18,20,28,0.28), 0 0 0 1px rgba(18,20,28,0.06)` | `0 24px 64px -12px rgba(0,0,0,0.6), 0 0 0 1px rgba(255,255,255,0.1)` | `--rz-dialog-shadow`, `--rz-shadow-4`, `--rz-shadow-5` | Side panels and dialogs. |

### 4.7 Motion
Everything drops to 0ms under `prefers-reduced-motion: reduce` (the rule is already in `overrides.css`).

| Token (`--zauber-*`) | Light | Dark | Radzen variables it drives | Use |
|---|---|---|---|---|
| `motion-fast` | `120ms cubic-bezier(0.2, 0, 0, 1)` | same | `--rz-transition` | Hover, focus, toggles. |
| `motion-base` | `200ms cubic-bezier(0.2, 0, 0, 1)` | same | — (used by the component layer / composed components) | Menus, tree expand, tabs. |
| `motion-panel` | `280ms cubic-bezier(0.2, 0, 0, 1)` | same | — (used by the component layer / composed components) | Side-panel slide-in. 0ms under prefers-reduced-motion. |
| `motion-spin` | `800ms linear` | same | — (used by the component layer / composed components) | One turn of the busy spinner (`.zauber-spin`; Umbraco's `uui-loader-circle` turns in 800ms). 0ms under prefers-reduced-motion: the spinner stands still and the busy text says it. |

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
| `size-icon-sm` | `18px` | same | — (used by the component layer / composed components) | Icons in buttons, tree rows and menus (§6.1, §6.3). |
| `size-icon-lg` | `28px` | same | — (used by the component layer / composed components) | The empty state's icon in its 56px tile (`AdminEmptyState`, `s10-a`, `s09-c`). |
| `size-workspace-header` | `64px` | same | — (used by the component layer / composed components) | Workspace header band. |
| `size-workspace-footer` | `64px` | same | — (used by the component layer / composed components) | Workspace footer / action bar. Also scroll-padding-bottom (SC 2.4.11). |
| `size-label-column` | `240px` | same | — (used by the component layer / composed components) | Property label column at ≥1024px; stacks below 768px. |
| `size-content-max` | `1120px` | same | — (used by the component layer / composed components) | Max width of the property area inside the workspace. |
| `size-content-wide` | `1280px` | same | — (used by the component layer / composed components) | Max width of the wide column (lists, grids, dashboards). |
| `size-panel` | `1200px` | same | — (used by the component layer / composed components) | Side-panel width: every slide-out panel, capped at the window minus `space-10` (L-6). |
| `size-indicator` | `3px` | same | — (used by the component layer / composed components) | The bar that marks the selected section link and the selected tree row. |
| `size-underline` | `2px` | same | — (used by the component layer / composed components) | The underline of the selected tab or workspace view. |
| `size-touch-target` | `44px` | same | — (used by the component layer / composed components) | The smallest target at 768px and below (§9, §10): a touch row, the block list's insert point. |
| `size-toast` | `380px` | same | — (used by the component layer / composed components) | A toast's width (`s12` toasts); a narrow window keeps `space-4` free each side. |
| `size-listbox` | `256px` | same | — (used by the component layer / composed components) | The fixed height of a `RadzenListBox` of choices that scrolls inside (`zauber-listbox`: allowed views, compositions, the editor settings forms; it was 250px). |
| `size-dialog` | `460px` | same | — (used by the component layer / composed components) | A confirm's width (`AdminConfirm`, `s12-a`): centred, capped at the window less `space-4` each side; at ≤768 a sheet at the bottom, `space-3` each side (`s12-d`). |
| `size-dialog-wide` | `480px` | same | — (used by the component layer / composed components) | A confirm that stays open to show what it started (`AdminConfirm` with `RunAsync`; Publish with descendants, `workspace/c19-a`, `c19-b`, `c19-d`): centred, capped at the window; at ≤768 full width at the top (`c19-e`). |
| `size-dialog-summary` | `560px` | same | — (used by the component layer / composed components) | That confirm's summary of what it did (`workspace/c19-c`). |

### 4.10 Other `--rz-*` settings (not 1:1 with a token)

Two of these are set from tokens since P1: `--rz-switch-background-color` is `color-border-control`, so an off switch's track is a control boundary at 3:1 in both themes (ZA-692, RV-58; Radzen drew it in `--rz-base-200`), and `--rz-button-disabled-opacity` is `opacity-disabled` (§4.13).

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
| `--rz-switch-background-color` | `var(--zauber-color-border-control)` |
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
| `--rz-button-disabled-opacity` | `var(--zauber-opacity-disabled)` |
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
The layers are tokens (`--zauber-z-*`), with the values the mock-ups use (`mockups/css/zauber-components.css`); P1 added them, with `z-sticky` and `z-error`, and R3.1 added `z-panel`.
- **Radzen's own layers:** Radzen popups and dialogs keep Radzen's own z-index. Never raise ours above them; only an error goes above them (`z-error`). The toasts, which replace Radzen's notifications, take its notification layer (`z-toast`, R3.2, RV-124).
- **Blazored.Modal side panels:** the R3.1 shell and the modal's overlay are on `z-panel`, over the drawer and its scrim and under Radzen's dialogs, so a confirm opened from a panel shows over it.

| Token (`--zauber-*`) | Light | Dark | Radzen variables it drives | Use |
|---|---|---|---|---|
| `z-raised` | `1` | same | — (used by the component layer / composed components) | A raised item inside a control (the selected select-bar segment; an avatar over its line). |
| `z-sticky` | `5` | same | — (used by the component layer / composed components) | A sticky bar over the page's content (the workspace footer): above the content's own sticky parts, Radzen's grid header and footer (2) and its scheduler headers (3); under the skip link. |
| `z-skip` | `10` | same | — (used by the component layer / composed components) | The skip link when focused. |
| `z-menu` | `20` | same | — (used by the component layer / composed components) | Composed entity menus. Radzen's popups, dialogs and notifications keep Radzen's own layers. |
| `z-scrim` | `35` | same | — (used by the component layer / composed components) | The mobile scrim under the drawer. |
| `z-drawer` | `40` | same | — (used by the component layer / composed components) | The mobile drawer (the sidebar at ≤768px). |
| `z-panel` | `100` | same | — (used by the component layer / composed components) | Side panels and the vendored modal's overlay: over the drawer and its scrim, under Radzen's dialogs (1000–1002) and popups (2000), so a confirm opened from a panel shows over it. |
| `z-toast` | `1002` | same | — (used by the component layer / composed components) | The toasts (`AdminToastHost`, R3.2): Radzen's own notification layer, which they replace, so a toast shows over side panels and dialogs (1000–1002) and under Radzen's popups (2000) and the error bar. |
| `z-error` | `2100` | same | — (used by the component layer / composed components) | Blazor's error bar and the dialog error: over everything, Radzen's dialogs (1000–1002) and popups (2000) included. Only an error goes above Radzen's layers. |

### 4.12 Breakpoints
**There are no breakpoint tokens.** CSS custom properties can't be used in media queries, so use these literal values everywhere, and only these.

| Name | Query | What changes |
|---|---|---|
| Mobile | `max-width: 768px` | Radzen's own `.rz-sidebar-responsive` breakpoint. The sidebar becomes an overlay drawer (`min(336px, 88vw)`), the header compacts, property rows stack label over editor, and targets are 44px |
| Tablet / small desktop | `769px – 1023px` | Sidebar inline. The property-row layout here isn't drawn yet (the token gives the 240px column from 1024px and stacking below 768px). **Design Manager confirms it in stage 2.** Until then, stack the rows |
| Desktop | `min-width: 1024px` | 240px label column (`size-label-column`) |
| Test widths | 390, 768, 1280, 1440, 1920 | Snapshots run at all five (`BaselineSnapshotTests`, RV-9). 768 is also checked in the mobile journey |

### 4.13 Opacity
| Token (`--zauber-*`) | Light | Dark | Radzen variables it drives | Use |
|---|---|---|---|---|
| `opacity-disabled` | `0.45` | same | `--rz-button-disabled-opacity` | A disabled control (§6.1): a button, and the buttons and rich text of a read-only form. |
| `opacity-drag` | `0.4` | same | — (used by the component layer / composed components) | What is being moved: a dragged row's place, the dragged block, the sidebar's divider while it is dragged. |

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
- **The toggle:** the header's appearance button, an `IconButton` (class `zauber-appearance-toggle`) calling `ThemeService.SetTheme` (ZA-730, RV-92), keeps working through `CookieThemeService`. Update the attribute on toggle (one JS call) so the switch happens without a reload.

### 5.4 Selector-layer rules
- **Variables first.** If Radzen exposes a `--rz-*` variable for something, set it in `zauber-theme.css`. Write a selector only when no variable exists.
- **The selector layer stays small** (it's 126 lines in the mock-ups; dark-only `--rz-*` settings go at its end under `:root[data-zauber-theme="dark"]`), in one clearly commented block at the end of `zauber-theme.css`, with a comment naming the Radzen version it was written against.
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
3. If it's a colour used for text or a control boundary, add the pair to `tokens/src/contrast.py` and run `python Docs/ui-ux/tokens/src/contrast.py --write`, which rewrites `contrast.md` (AA: 4.5:1 for text, 3:1 for large text and UI, both themes). `build_tokens.py` writes the CSS (`tokens/src/README.md`).
4. Update the table in §4 of this guide.
5. Commit all four files together, with a Progress log row.
6. **Never rename or remove a token** without searching the whole repo (including plugins) and updating every use in the same commit.

## 6. Component rules (per Radzen component)
Where a rule names a size, colour or space, it's a token from §4. "Composed" means our own markup and classes around Radzen parts, styled in `zauber-components.css`.

**Mock-up classes are the spec for the product's CSS** (RV-47). The shared ones live in `mockups/css/zauber-components.css` and `zauber-surface.css` (M0.6, M0.9) and are named in the rule they belong to below. Where two batches still draw one thing two ways, build one component in the look RV-47 names. `.zauber-sheet*` (the states-sheet layout) and `.spec-note` are mock-up only, never product CSS.

### 6.1 Buttons (`RadzenButton`)
| Role | Radzen | Use it for |
|---|---|---|
| **Primary** | `ButtonStyle.Primary`, `Variant.Filled` | The one main action in a view or panel: Create, Submit, Choose, Restore in the version comparison, Done in a block panel (§8.6), and Save where it is the only save (`AdminFooterActions`: settings, users, side panels; today `ButtonStyle.Success`). **One per view**, except that an empty state's one action (§7.9) stays primary beside a header or footer primary (`types/t01-b`, `s10-a`) |
| **Publish** | `ButtonStyle.Success`, `Variant.Filled` (split button in the footer) | **Save and publish only** |
| **Secondary** | `ButtonStyle.Base`, `Variant.Outlined` | Save beside Save and publish (the content footer, as the approved `03` draws it), Cancel, Close |
| **Tertiary** | `ButtonStyle.Base`, `Variant.Text` | Save and preview, toolbar actions, icon buttons |
| **Danger** | `ButtonStyle.Danger`, `Variant.Filled` in confirms; `Variant.Flat` + `Shade.Lighter` (light red) in page headers and toolbars | Delete, Empty recycle bin, Discard: only what can't be undone (Move to recycle bin and Unpublish are not red) |

- **Sizes:** only two: md (36px, the default) and sm (32px: toolbars, rows, panels). There's no xs, and no lg except the mobile footer's 44px.
- **Labels:** sentence case, weight 500, no letter-spacing, and a verb first ("Save and publish", "Move to recycle bin"). Never use UPPERCASE.
- **Icons:** 18px with a 6px gap.
- **Icon-only buttons** must have an `aria-label` and a matching tooltip, with a target of at least 24px (44px on mobile).
- **Busy:** only the pressed button: an inline spinner plus "Saving…" (or the verb + "…"), `aria-busy`, and `aria-disabled`, never `disabled`, so focus stays on it (Radzen's `IsBusy` sets `disabled`; R3.3). The button keeps the width of its longest label: every face it can show sits in one grid cell (mock-up classes `.zauber-btn-state` and `.zauber-btn-face`; the spinner is `.zauber-spin`, `.on-primary` on a filled button). Mock-up: `screens-05-12/s12-g`.
- **Success:** a check and "Saved" (or "Published") for 2 s, then it returns to normal (RV-32). Never disable a button just to show success. A refused or failed save goes straight back to normal.
- **Disabled:** 45% opacity, and only for a real reason that's explained (§2.1).
- **Order:** in footers and panels, the tertiary actions go left of the secondary ones, and the primary or publish action is rightmost. A panel's own destructive action (Delete tab, a danger text button) sits at the start of the footer, apart from Cancel and Save (`types/t04-c`; R5.2). In confirms, Cancel comes first and the action last.

### 6.2 Inputs (`RadzenTextBox`, `TextArea`, `Numeric`, `DropDown`, `DatePicker`, `CheckBox`, `RadioButtonList`, `Switch`, `ColorPicker`)
- **Height:** 36px (md), with 12px inline padding.
- **Border:** `color-border-control`, changing to `color-border-control-hover` on hover. On focus the border turns accent and the 2px focus ring shows; a field in error keeps its danger edge inside the ring. Mock-ups draw keyboard focus on any control with `.is-focus` (e.g. `.rz-textbox.is-focus`, `.rz-button.is-focus`) and the error edge with `.is-invalid` or `aria-invalid="true"` (inset on an outlined button): mock-up classes for `:focus-visible` and `aria-invalid` (M0.9).
- **Labels** are real `<label for>` (or `aria-labelledby`), never just placeholder text. Placeholders are examples, not instructions (the account pages lose theirs, R8.4). One exception: an empty value may say what being empty does, as the dictionary item's "No text yet: pages in this language show nothing" (`admin/p03-e`, M7.4).
- **Help text:** `type-small`, `color-text-secondary`, under the label. Link it with `aria-describedby`.
- **Errors:** a 2px `color-danger` edge on the control, a `FieldMessage` underneath with an icon and text (`aria-describedby`), and `aria-invalid="true"` where the control's role supports it (a text box, combo box or spin button). Pickers, colour pickers, swatch groups and checkbox groups get `aria-describedby` only.
- **Read-only:** the value as text on `color-surface-alt`, with no border (mock-up class `.zauber-ro`; `.multi` for several lines, `.rte` for rich text); a picked item is a read-only card (`.zauber-picked.zauber-card-ro`). Use this in the recycle bin, for locked fields and for an editor's read-only state; don't just disable the input. The bin pages follow it (`p08-a`, `p08-f`, `media/k07-a`; RV-46).
- **Workspace name field:** a borderless `RadzenTextBox` in `type-display` that shows its border on hover and focus. It must have a label (visually hidden "Name").
- **Numeric** (`RadzenNumeric`): a compact stepper, with the two arrows stacked at the right behind a 1px divider. At ≤768px the two buttons sit side by side as "−" then "+", each 44×44 (the same two actions, the decrease first, as `e01-b` draws them; RV-285), and the control is at least 200px wide. Mock-up class `.zauber-num` in `mockups/css/zauber-components.css` (S3).
- **Dropdown** (`RadzenDropDown`, closed): the input box above, the selected text truncating, the arrow in `color-text-secondary`; 44px high at ≤768. Its width comes from where it sits, never from the component. Mock-up class `.zauber-dd` (M0.6). A multi-select drop-down with chips (Dropdown list, Tags, the component picker, Allowed child content types) is `.zauber-chips`, with `.zauber-chips-ph` as its placeholder (M0.9).
- **Checkboxes and switches** are themed only through `--rz-checkbox-*` / switch variables. **A stored true/false value uses the switch:** a property's value (`SwitchProperty`, Umbraco's toggle editor) and page fields such as Hide from navigation (`04`). **An option in a form or dialog that takes effect on Save or confirm uses a checkbox:** Include descendants (`c10-a`), Include unpublished pages (`c19-a`), the roles in Public access (`c11-a`).

### 6.3 Tree (`RadzenTree`, `RadzenTreeLevel`)
- **Rows:** full width, 32px (44px on mobile), indented 16px per `aria-level` (pure CSS), with icons at 18px.
- **Row actions** sit in the `RadzenTreeLevel` template:
  - **"…"** opens the entity actions menu; **"+"** opens Create (or creates directly when there's only one choice).
  - Both are `RadzenButton` tertiary icon buttons at 24px, shown on `:hover` and `:focus-within`, and **always** on touch (where "+" moves into the "…" menu).
  - They're `tabindex="-1"`. The keyboard route is **Shift+F10 or the Menu key** on the focused node.
  - Their click handlers must call `stopPropagation`, so they don't also select the node.
  - While its menu is open, a "…" or "+" stays pressed (mock-up class `.rz-button.rz-button-icon-only.is-open`): on tree rows, the sidebar head and group captions, list rows and the panel breadcrumb.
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
- **Section dashboards:** tabs only when a section has two or more dashboards (Structure, Users); one dashboard (Content, Media) shows straight under the header, with no tab strip (RV-45, R8.2).

### 6.5 DataGrid (`RadzenDataGrid`) and lists
- **One shared default** for every admin list. It's a composed wrapper or shared parameters, so each page doesn't set its own.
  - **Rows:** the height the list mock-ups draw (`s09-a`, `p07-a`), with a `color-divider` hairline.
  - **Header:** `type-caption` in sentence case, on `color-surface-alt` (the mock-ups' own CSS, RV-430).
  - **Hover:** `color-surface-hover`.
  - **Row actions:** at the end, in a row "…" menu (Umbraco's entity-actions column; its label "Actions for {0}", `general_actionsFor`), never inline buttons: the content list view, languages, dictionary, redirects, sitemaps and the bins (RV-46). Form rows in a panel (domains) and type-designer rows keep their inline actions.
- **Paging:** Radzen's pager with our tokens, or "Show more" for long lists.
- **Empty:** the shared empty state (§7.9) **inside** the grid's area, filling the grid body, with a real action. Never show a bare "No records to display".
- **Loading:** skeleton rows after 300ms, not a spinner over the grid.
- **Bulk selection** only if Lee approves B7 (parked; SB8, `ROADMAP.md` Deferred).
- **Sorting and filtering** only where the query supports it server-side.
- **Filter:** one text filter in the toolbar over the grid (for example "Filter by name", `shared_filterByName`), never Radzen's column filter pop-ups (`AllowFiltering` off); none at 390 (RV-43, RV-46). Column sorting only where the server sorts (users sort by date only, so none; media by Name and Last updated, RV-41, RV-42).

### 6.6 Dialog and side panel
- **Side panels** (all editing in an overlay: pickers, block editing, copy/move, settings) use **one shell** (`AdminSidePanel`: the vendored modal's side-panel mode, `zauber-panel-*`; R3.1) on the existing **Blazored.Modal** stack (`DialogExtensions.OpenSidePanel`):
  - **Width:** one width for every side panel, `min(size-panel, 100% − space-10)`: 1200px, leaving a 64px gap on smaller windows (Lee, 1 Dec, L-6; Umbraco's large sidebar and its 64px left gap). No per-panel or per-block size. At ≤768 a panel is a full-screen sheet. Don't pick widths in code.
  - **Body:** laid out like the workspace at the panel's width, with no extra centred column; lists and card grids use auto-fill columns.
  - **Stacking:** each panel below moves 64px left a level (Umbraco's `uui-modal-container`, sidebar gap 64). Its visible 64px edge is a peek with the level and name, which goes back to that level (R4.4). At most three peeks, and only those that fit the window. At ≤768 there are no peeks: the panel breadcrumb folds to "… / parent / current", and its 44px "…" opens a bottom sheet of the hidden levels (`blocklist/bl-24`, `bl-25`; RV-36). A single panel shows its title and sub line, with no crumbs (`workspace/c10-b`; RV-38).
  - **Layout:** header (title `type-title`, close button), a scrolling body, and a sticky footer (the actions, in button order). A panel's error summary sits a step (`space-5`) above its first card (`.zp-body > .zauber-alert`).
  - **Elevation and scrim:** `elevation-3` over the `color-scrim` scrim.
  - **Motion:** `motion-panel` slide-in.
  - **Focus:** trapped inside the panel and returned to the opener on close. Escape closes the top panel, asking first if it has unsaved changes.
- **Radzen `DialogService`** is used **only for confirms and short alerts**, through our own confirm component (R3.9: Radzen's `Confirm` can't make the OK button red or set the first focus):
  - centred, `radius-xl`, `elevation-3`, on `color-surface-raised` (the title bar and the body alike);
  - the title says what will happen and ends with "?" ("Delete 'Home'?");
  - the body says the consequence;
  - the buttons are Cancel (secondary) and the verb (primary, or danger for what can't be undone);
  - **focus starts on Cancel**, and Escape cancels (RV-32: Umbraco focuses the confirm button, but the accessibility rule wins);
  - a confirm may **stay open to show the progress and result** of what it started: no Cancel while it runs, then the result and Close (Publish with descendants, `c19-b`, `c19-c`; that one stays its own wider dialog, R3.13, and reuses the confirm's lead tones, RV-47);
  - mock-up classes: `.zauber-dlg` (with `.zauber-dlg-wrap`; `.lead`, `.lead.warn` or `.lead.info` for the optional lead icon; `.btns`, which wrap), and `.zauber-dlg-inset` on `.rz-dialog-content` to line the body up under the title after a lead icon, never an inline padding (M0.9). Every confirm uses them.
- **At ≤768** Radzen's own rule shows every dialog except a confirm full width at the top (`.rz-dialog:not(.rz-dialog-confirm)`); a confirm docks to the bottom as a sheet (`s12-d`), so R3.9's component must keep that. The Publish with descendants dialog is full width at the top (`c19-e`, `c19-f`).
- **Never mix the systems** for the same job, and never open a Radzen dialog to edit content.

### 6.7 Notifications and toasts (`NotificationService`)
- **Use one helper** (`AdminToast`, R3.2) with four kinds: success, info, warning and error: `NotificationService.ToastSuccess(title, text)`, `ToastInfo`, `ToastWarning`, `ToastError`; `ToastMessages(result.Messages, L)` for a service's messages; `ToastNotSaved(validation, others, L)` for a save that failed for a reason the form does not show; `ToastResult(result, successTitle, L)`. `AdminToastHost` in `SectionLayout` shows them, and every other `NotificationService` message the same way (RV-121). The direct calls outside the content workspace are on it; the workspace's move in wave 2.
- **Appearance:** bottom right, above a workspace footer (bottom centre at ≤768), stacking upward with the newest nearest the corner; every kind on `color-surface-raised` with its on-tint text (ZA-706), `elevation-2`, `radius-lg`, an icon in the semantic text colour, a title and at most one sentence, and a Close button (`s12-a`, `s12-e`, `s12-f`; RV-32). Mock-up classes `.zauber-toasts` and `.zauber-toast` (`.ok`, `.info`, `.warn`, `.err`; `.over-foot` above a workspace footer).
- **Timing:** success and info close after 6 s, and hold while hovered or focused (leaving the toasts starts the 6 s again); warnings and errors stay until closed (RV-32, RV-120). The kind decides, never a caller's duration. Toasts are announced politely (errors assertively), from two live regions always on the page (RV-123).
- **Wording:** say what happened and to what ("'Home' saved"). No action buttons: Close only (no Undo).
- **No toast for a validation refusal.** A save refused for field problems shows the summary and the field messages only (`03-workspace-content-validation`, `c12-b`). The "Not saved" error toast is for a save that fails for another reason (`s12-f`). Each failure has one way to show: the table on `s12-g`. A form with a summary calls `CanSave(item, validation, notify: false)` and `ToastNotSaved` (RV-122); the content page does since R3.8. The one exception is the user page's roles save, which keeps "Not saved" with its field messages: the roles just chosen are dropped with the refusal, and nothing else says so (`Docs/AdminUI.md` "Validation next to the field").

### 6.8 SplitButton (`RadzenSplitButton`)
- **Footer use:** Save and publish ▾ (Success style), after Save and preview and Save (RV-24).
- **Menu items, only the real ones:** Publish with descendants… (R3.13), then Clear changes only when a saved draft exists, then Unpublish last and only when the page is published. The ▾ shows on every saved page, not on a new one. Schedule is not in this programme. Mock-ups: `03-*` (no saved draft), `workspace/c02-a` (with Clear changes).
- **No separator and no danger colour:** Unpublish is neutral text; it can be undone, and Umbraco draws it neutral (RV-24).
- **The menu must open upward** from the footer (L6). Check it in the browser. If Radzen doesn't flip it, use a `RadzenButton` plus `ContextMenuService` (the `EntityActionsMenu` pattern).
- **Keyboard:** Enter runs the main action, and Alt+Down or the arrow part opens the menu. Escape closes it and returns focus to the button.

### 6.9 Layout, Sidebar and Header (`RadzenLayout`, `RadzenHeader`, `RadzenSidebar`, `RadzenBody`)
- **Header:** 56px on `color-header-bg` (text `color-header-text`, active `color-header-text-active`, indicator `color-header-indicator`): ink in light; in dark it is the page background with a `color-divider` hairline under it, shadcn's site header (L-7, RADZEN-FLAGS flag 28).
  - **Contents, in order:** the logo, then the section links, then the appearance toggle and the account menu. There is no Search (SB5) and no Help (SB10): neither is in this programme.
  - **Section links are `<a href>`** (or `RadzenLink`/`NavLink`) with `aria-current="page"` and a 3px indicator. They're never buttons.
- **Landmarks** go on the layout parts through `@attributes`: `role="banner"` on the header, `role="navigation"` plus `aria-label` on the sidebar, and `role="main"` on the body. A skip link comes first in the body.
- **Sidebar:**
  - 296px by default, resizable from 240 to 480 px (`admin-sidebar.js`), with a 48px rail when collapsed (Ctrl+[).
  - It sits on `color-surface-alt` with a `color-divider` edge.
  - The section title and its "…"/"+" sit at the top. A nav group's caption carries its own "…" and "+" where the section has them (Structure, Settings; mock-up classes `.zauber-group-head`, `.zauber-group-actions`; 44px at ≤768). The Recycle bin is a link pinned to the bottom of the sidebar with a count badge, as on `s07-a`, in both the Content and Media sidebars; it is never a sidebar group (U5, Lee, 30 Nov 19:15).
- **Mobile (≤768px):** the sidebar is an overlay drawer driven by `@bind-Expanded` / `rz-sidebar-expanded`, with our scrim as a sibling of `RadzenLayout`. See §10.

### 6.10 HtmlEditor (`RadzenHtmlEditor`)
- **Toolbar:** a flat single row of 32px icon buttons with group separators and a paragraph-format select, restyled in the layer (flag 8, R3.18). Snapshot it.
- **Content area:** it uses the site's preview stylesheets where configured. It needs a visible focus ring around the whole editor and a label linked to the editable area.
- **Insert link and Insert media** open in the side-panel shell.

### 6.11 Badge (`RadzenBadge`)
- **Shape:** `type-caption`, `radius-sm` and 2px/8px padding, in sentence case.
- **Status badges** are a semantic tint plus text in the matching `on-*-tint` colour. Use Published (positive); Draft, Unsaved changes and "Published, with changes" (warning/amber); Error or Trashed (danger); and Info (accent).
- Always include the word. A dot alone isn't enough except in the tree, where the dot has a text alternative.
- **Counts** (tab errors, the bin count) use the `radius-full` pill.

### 6.12 ProgressBar, spinner and skeleton (`RadzenProgressBar`, `RadzenSkeleton`)
- **Skeleton:** `RadzenSkeleton` with `color-surface-hover` and `radius-sm`, used for lists, trees, cards and the workspace while loading.
- **Show it only after 300ms**, so fast loads don't flash. Keep it for at least 300ms once shown.
- **Busy controls:** use the button busy state (§6.1), not a page spinner.
- **Uploads never show a percentage** (RV-5, RV-41): each queued file is Waiting, Uploading… (the spinner, `.zauber-spin`; `.is-wait` while queued) and then Uploaded (`s07-d`, `s07-g`).
- **Real progress** with a known value (Publish with descendants, `c19-b`): `RadzenProgressBar` on our tokens (track `color-surface-hover`, value accent, `space-2` high, fully round; the shared `.rz-progressbar` rule). Use the indeterminate bar only for long operations with no known progress.
- **Region announcements:** loading regions set `aria-busy="true"` and announce when they finish.

### 6.13 Other components in use
- **`RadzenCard`:** property group cards and dashboard cards. Use `radius-lg`, a 1px `color-divider` border, 24px padding and no shadow.
- **`RadzenSelectBar`:** workspace views. The selected item gets a tint plus an accent edge.
- **`RadzenBreadcrumb`:** the footer breadcrumb and the panel stack breadcrumb, in `type-small`. The footer breadcrumb is the ancestors and then the current item; the last name shrinks and ends in an ellipsis (RV-27; `zauber-surface.css`, `c19-d`).
- **The Info history** is a list of rows with a pager of 10 (`04`, RV-25), not a `RadzenTimeline`.
- **`RadzenDataList`:** the media grid view (L7).
- **`RadzenMenu`, `ContextMenuService`:** entity menus. Rows are 32px as drawn (`.zauber-menu .item`; 44px targets at ≤768, §10), with a title row, separators, and the destructive item last, in red, after a separator (`.zauber-menu .item.danger`; RV-23). The unused `.rz-menuitem.zauber-danger` rule, which needed `!important`, was removed in M0.9.
- **The header's appearance button:** our `IconButton` (class `zauber-appearance-toggle`) calling `ThemeService.SetTheme`, named and tooltipped by the theme it switches to, with no `aria-pressed`. Not `RadzenAppearanceToggle`, which marks itself pressed in dark (ZA-730, RV-92). See §5.3.
- **File input:** Blazor's `InputFile`, not `RadzenUpload` (ZauberCMS uses none): `MultipleMediaUpload` (`ZC/Editors/MultipleMediaUpload.razor:44`), the media item's file (`ZC/Admin/MediaSection/Dialogs/UpdateMediaForm.razor:60`) and the type import panel (`types/t36-c`). The drop target is the whole folder view or panel, with an outlined Upload button as the keyboard path (`s07-c`, `s07-g`; RV-41).
- **Inline notices** (mock-up class `.zauber-alert`, M0.6): danger by default (the validation summary, `FormErrorSummary`). The `.info` and `.warn` tones change only the colours: the tone's tint, its on-tint text, and an edge at 30% (info) or 45% (warn) of the tone. In-page only, never as a toast (§6.7).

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
| Header | White band, 1px divider below. Back, icon tile, then the name (borderless `zauber-name-input`) or a read-only title with a meta line, then the view `RadzenSelectBar`, then Actions. A header without view tabs is the same plain row (there is no `.no-tabs` variant since M0.9); with no Actions the row keeps the Actions slot's right-hand gap by itself, never an empty slot | `.zauber-ws-head > .zauber-ws-row` (`.zauber-ws-row:not(:has(> .zauber-ws-actions))` keeps the gap); `.zauber-ws-name` (`.zauber-ws-sub` + `.zauber-ws-meta` for alias and description; `.zauber-ws-title h1 + .meta` for read-only pages); `.zauber-viewbar`; `.zauber-ws-actions` | `color-surface`, `color-divider`, `size-workspace-header`, `space-3`/`space-4` |
| Tab bar | `RadzenTabs` underline tabs, **inside the white header**, never on the grey canvas. Counts are **error counts only**. Tools that act on tabs (Add tab, Edit tab, Reorder) sit at the right end of the same row; in reorder mode only "Done reordering" is there (`s06-b`, RV-38). A section with one dashboard has no tab strip (§6.4) | `.zauber-ws-tabs` (+ `.zauber-ws-tools`). In a side panel it's the same class, inset `space-6` (`.zp-head .zauber-ws-tabs`) | `--rz-tabs-*` (§4.10), `space-8` inset, `color-danger` count |
| Background | The grey canvas fills everything under the header. Content sits in one centred column | `.rz-body.zauber-body`, `.zauber-ws-scroll` (`.no-foot` when there's no footer), `.zauber-ws-inner` (`.wide` for grids, lists and dashboards) | `color-canvas`, `size-content-max` (1120), `size-content-wide` (1280), `space-6`/`space-8`, `space-5` gap |
| Group card | One white `RadzenCard` per tab (groups are visual only), 1px divider border, `radius-lg`, no shadow. Optional head (**h2** + one line; h3 inside a side panel, under the panel's h2 title): card titles are `h2` under the page's `h1` (§9) | `.rz-card.zauber-box` (`.zauber-tabcard` for property cards) `> .zauber-box-head` (styles `h2` and `h3`) / `.zauber-box-body` (`.pad`, `.flush` for lists) | `color-surface`, `color-divider`, `radius-lg`, `space-6` |
| Property row | `EditorRow`: label column (label, required star, help) then the editor. Hairline between rows. A type editor adds a fixed 160px row-actions column; the property's alias sits under its name | `.zauber-prop` (`.zauber-prop-label`, `.zauber-prop-editor`; `.has-actions` + `.zauber-prop-actions`; `.is-inherited`; `.zauber-alias`); `.zauber-prop-add` closes a type card | `size-label-column` (240), `space-7` column gap, `space-5` row padding |
| Property row in a side panel | The same rule as the workspace: **a row narrower than 700px stacks the label above the control** (Umbraco's `umb-property-layout`, RV-19). Panels are 1200px wide (L-6), so their rows use the label column; at ≤768 and in narrow windows they stack. In the app `EditorRow` does this with a container query on the row | `.zauber-prop` (no panel-specific rule); `.zauber-rows` is the rows' container, the query's box (under 700px the rows stack; M0.9) | `size-label-column`, `space-2` row gap |
| Full-width property row | A property set to Full width (the type editor's switch; `ContentEditor.razor:109` passes it to `EditorRow`) has its label above and the editor across the whole card, as Umbraco's label on top: no editor hides its label. SEO is full width by default (`SeoProperty`, `IContentProperty.FullWidth`) and keeps its label above its tabs; `editors/e13-a` draws none, and the build differs from it there (RV-256) | `.zauber-prop.is-full` (in `zauber-surface.css` since M0.9) | as the property row |
| Footer | Sticky 64px bar: breadcrumb (the last name ends in an ellipsis, §6.13), Ctrl S hint, buttons | `.zauber-ws-foot`, `.zauber-hint`, `.zauber-foot-btns` | `size-workspace-footer`, `color-surface`, `color-divider` |

**Mobile (≤768px):**
- The header row wraps.
- The icon tile hides.
- The tabs scroll.
- Every target is 44px.
- Property rows stack into one column.
- The canvas inset drops to `space-3`.
- **View bar:** with two views (Content | Info) it keeps its icons and shares the row with Actions. With three or more (a content type's Design, Structure, Templates, Settings) it takes its own full-width row and shows labels only, so every view fits at 390 (TY-9).
- **Header meta:** the description box takes its own line, and the dot separator hides.
- **Actions and tab tools** wrap onto a second line instead of overflowing; a property row's actions sit left, under the stacked row.

These rules all live in the same file.

**How it's kept from drifting:**
- In the mock-ups, every page styles its workspace only with `mockups/css/zauber-surface.css`, which every batch imports. The pages are hand-kept HTML, rendered by `mockups/src/render.py` (`mockups/src/README.md`).
- Batch CSS (each batch's own `css/` folder) may style **content inside** a card or a row. It may not style the header, tabs, view bar, canvas, card or row themselves, in a side panel either (M0.2 moved the last such rules into the shared files; M0.9 moved every rule two batches shared).
- In the app, build it once as shared workspace components:
  - the header plus `RadzenTabs`
  - the scroll area
  - `AdminBox` on `RadzenCard`
  - `EditorRow`
  - the footer
- Every editor composes those components. Review checks the before and after screenshots against `03-workspace-content-*`.

## 7. Screen specs
- **What the IDs mean:** each spec names its screen IDs (from `SCREENS.md`) and mock-up files (`mockups/png/<name>@1x.png`, with live HTML in `mockups/html/<name>.html`; @2x renders are made on demand and not committed). Open the HTML in a browser to inspect the exact markup and CSS.
- **Mock-up status:** `SCREENS.md` holds the status of every screen's mock-up and wins over anything written here. Mock-ups live in `mockups/html|png` (stage 1) and in each batch folder (`mockups/<batch>/html|png`). Building waits for an approved mock-up (§2.2). Since 1 Dec every screen in the programme has one (L-8), and the mock-ups are frozen (see the companion files at the top of this guide).
- **Screens 5–12 (batch 3, 30 Nov):** [`mockups/screens-05-12/`](mockups/screens-05-12/README.md) (side panel shell, type editor, media, dashboards, list views, empty states, global settings and sign-in, feedback). The rows it covers are marked in `SCREENS.md`.
- **Design decisions (30 Nov):**
  - confirm buttons are labelled with the action verb, and red only when the action can't be undone;
  - no Undo in toasts;
  - Grid/Table view is remembered per user in localStorage;
  - drop-anywhere upload;
  - a static sign-in photo with a fallback;
  - 'Show more' on mobile lists.
- **Bulk select (B7): parked (Lee, 30 Nov 17:14).** `s07-e-media-bulk-B7` is kept as a parked reference in `mockups/screens-05-12/html-deferred/`. **Hard rule (Lee, 30 Nov 17:14):** no checkboxes, bulk bar or bulk actions are built until Lee approves B7.

### 7.1 Shell, header and navigation (A02–A05, A08–A10). Mock-ups: `02-shell-tree-light/dark`, `02c-shell-mobile-390-drawer-light/dark`
- **Header (56px; ink in light, the page background with a hairline in dark, L-7):**
  - **Left:** the Zauber logo (the amber `color-spark` star is the only use of that colour), then the five sections as links: Content, Media, Structure, Settings, Users.
    - Only show sections the user's role can open; `ISection` already gives role-based access.
    - The active link has `aria-current="page"`, `color-header-text-active` and a 3px `color-header-indicator` bar.
  - **Right:**
    - No Search and no Help (SB5, SB10: not in this programme, Lee 30 Nov).
    - **Appearance toggle:** shows the mode it switches to: the moon with "Switch to dark theme" in light, the sun with "Switch to light theme" in dark (RV-22).
    - **Account avatar (initials)**, which opens the account menu (A08): Your account (opens the current-user panel: name, email, change password, admin language), then Sign out. At ≤768 the appearance toggle is the menu's first item. Mock-ups: `mockups/shell/a08-*` (RV-20).
- **Skip link:** "Skip to content" is the first focusable element. It's visible on focus and moves focus to `main`.
- **Sidebar:**
  - The section title (`type-heading`) has the section's "…" (group menus: `SectionNavGroups`) and "+" (create at root).
  - Nav groups have caption headings (`type-caption`), as in Settings (in code order: Settings, SEO, Languages, Advanced) and Structure (Content types, Element types, Compositions). Structure's captions and Settings' Languages caption carry their own "…" and "+" (§6.9; `shell/b06-a`, `b07-a`).
  - The Recycle bin is a link pinned to the bottom of the sidebar with a count badge (as on `s07-a`), in the Content and Media sidebars, not a sidebar group (U5, Lee, 30 Nov 19:15; R2.9).
- **Section load failure (A10):** an inline error in place of the section links, "The sections could not be shown", with "Try again". Mock-ups: `mockups/shell/a10-*`.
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
| 13 | Trashed | Not a tree state any more (U5). Binned items are rows on the recycle bin page (C21, G08), opened from the link pinned to the sidebar foot; the row menu has Restore and Delete | Bin pages (R3.22) |
| 14 | Context menu open | The "…" stays pressed while its menu is open (`.is-open`, §6.3) | `aria-expanded` on the button |
| — | Sidebar collapsed | 48px rail, Ctrl+[ toggles | Drawn in the same file |

**The "…" menu shows the node's real actions, by section** (from `ZauberCMS.Components/ContextMenus/*`):

| Section | Actions |
|---|---|
| Content | Create, Copy, Move, Sort children, Public access, Culture and hostnames, Refresh, SEO checker, Move to recycle bin; plus Publish / Unpublish once R2.7 is built |
| Content bin | Restore (including "Restore to a chosen place"), Delete permanently, Empty recycle bin, on the bin page (R3.22) |
| Media | Folder: Create folder…, Upload media… · Move…, Sort children… · Refresh · Move to recycle bin. Image or file: Move… · Move to recycle bin. "+" on folders only |
| Media bin | The same as the content bin, on the bin page (R3.22) |
| Structure | Folder: Create content type / element type / composition… (by tree), Create folder… · Move… · Delete. Type: Copy…, Move…, Export · Delete (Export downloads at once, RV-39). "+" on folders only |
| Settings | Languages node: Create… (a language); Dictionary node: Create dictionary item… (R2.15). No other node has items, so no "…" |
| Users | Role: Delete; the Admin role has none, so no "…". No user nodes (R2.14); Delete user is on the user's page |
| Section header and group captions | Content: Create content…, Sort content…. Media: Create folder…, Create media…. Structure, each caption: Create (kind)…, Create folder… · Import… (after a separator; not on "+", RV-39). Users header: Create role…. Settings › Languages caption: Create language…, Create dictionary item… (R2.15) |

**Content sample (1 Dec):** a node whose type has list view on shows no caret, and its pages are never in the tree; a page under it leaves it closed with nothing selected (`ContentTree.razor:389-390`, ZA-470). In the mock-ups the sample "Journal" is a list view on the list-view pages (`s05-b`/`c`/`d`, `s09-a`/`d`, `s12-b`/`d`/`e`) and an ordinary folder of pages elsewhere (`02-shell-tree` and most pages). Both follow the rule, so nothing was redrawn (RV-46).

**Order and layout:** the menu's title row is the node name. Create first, then Copy and Move, Sort children, Refresh; a separator before destructive actions, which come last, in red (by class) (RV-23). "+" runs the node's Create action. Mock-ups: `mockups/shell/b03-a-tree-menus-*` (menus), `b05-a`, `b06-a`, `b07-a` (Media, Structure, Settings tree states), `../screens-05-12/html/s09-b-*` (Users).

### 7.3 Content workspace (C02–C05, A06). Mock-ups: `03-workspace-content-light/dark`, `03-workspace-content-validation-light/dark`, `02d-shell-mobile-390-workspace-light/dark`; states [`mockups/workspace/`](mockups/workspace/README.md) `c02-*`
- **Header band (64px, `color-surface`, `elevation-1` once content scrolls under it):**
  - **Back** (to the parent or list).
  - **Type icon tile.**
  - **Name:** a borderless display input, `type-display`. A long name truncates with a tooltip (`c02-d`).
  - **Status:** a Published / Draft badge ("Published, with changes" in amber when a saved draft sits over the published page, `c02-a`), and an "Unsaved changes" amber badge while dirty.
  - **Views:** Content | Info as a `RadzenSelectBar` with icons.
  - **Actions ▾:** `EntityActionsMenu`, with the same real actions as the tree menu.
- **Content-type tabs** sit under the band as underline tabs (Content, SEO, Settings …), each with an error-count badge.
- **Loading:** the header band stays and the rest is skeleton (`c02-b`). **Not found:** "Content not found" in place, with Go to Content (`c02-c`) (RV-27).
- **Group cards (visual only):** one `RadzenCard` per tab holds that tab's property rows. There are no invented group headings, and no data change.
- **Property row:**
  - **Label column (240px at ≥1024):** the label is `type-label`; mandatory fields show `*` with an `aria-hidden` star and "required" for screen readers; help text is `type-small` and secondary.
  - **Editor:** fluid, with a max content width of `size-content-max` (1120px).
  - **Row padding** is 20px, from DIRECTION (`space-5`), with a hairline between rows.
  - Below 768px the label stacks over the editor.
  - Character counters (for example "136 / 160") sit bottom right, in `type-small`, always shown (not Umbraco's "N characters left" on focus; RV-33).
- **Picked-item card** (media, content, members): a thumbnail or icon, the name, a meta line (for example "1536 × 1024 · JPG · 377 KB"; no folder path, since nothing loads it: `editors/e05-a`) and inline actions (crop, open, remove), each as an icon button with an `aria-label`. A picked page that isn't published shows a "Draft" badge; Add and Replace are a dashed placeholder button (RV-33).
- **Footer action bar (64px, full width, sticky, outside the scroll area):**
  - **Left:** the breadcrumb: the ancestors, then the current page, truncating with an ellipsis (RV-27).
  - **Right:** the "Ctrl S to save" hint, then, in this order (RV-24):
    - **Save and preview** (tertiary; R3.12, C17);
    - **Save** (secondary);
    - **Save and publish ▾** (publish split): Publish with descendants…, Clear changes (only with a saved draft), Unpublish (only when published; neutral) (§6.8). Schedule is not in this programme.
  - `scroll-padding-bottom: var(--zauber-size-workspace-footer)` on the scroll container keeps focused fields visible (SC 2.4.11).
- **Validation (C03):**
  - **Summary:** on Save or Publish, an error summary appears at the top of the content area (`FormErrorSummary`) with one title string per action (plural forms): Save and publish says "Fix N problems before publishing" (R3.8); a refused Save says "Fix N problems before this page can be saved" (`content_fixProblemsSave_one`/`_other`; `blocklist/bl-27`; RV-37). Each item is the field's label as a link (switching tab if needed), then the field's own message. **Focus moves to the first field in error**, as `FormErrorSummary` does. No toast (§6.7).
  - **Fields:** each one shows a 2px danger edge and a `FieldMessage`.
  - **Tabs:** they show counts.
  - **Clearing:** fixing a field clears its message live.
- **Unsaved changes (C05):**
  - **Status:** the amber badge and the tree dot.
  - **Leaving:** leaving with changes (a link, the tree, Back or closing the tab) prompts "Discard unsaved changes?" with "Keep editing" (secondary, default focus) and "Discard" (danger). This uses `UnsavedChangesGuard`. Mock-up: `s12-a` (M3.3).
- **Ctrl+S** saves (as Save). **Ctrl+Shift+P** is Save and preview (R3.12; Firefox keeps it for a private window, so the button is the main route).
- **Busy and success:** the pressed button shows busy, then success for 2 s with a success toast ("'Retrofit first…' saved" or "… published") (§6.1, `s12-g`).
- **Mobile (A06):** the header stacks (back + name, then status, then the views and Actions). The tabs scroll. The footer keeps Save and preview (an icon), Save, and a full-width Save and publish (`02d-*`, `c17-e`).

### 7.4 Info view (C06, C07). Mock-ups: `04-workspace-info-light/dark`, `workspace/c06-*`, `c07-*`
Two columns, `1fr 350px` as Umbraco's: Links and History on the left, General and Page on the right (RV-25). Read-only, except Template and the Page card (R3.20).
- **Left: Links.**
  - The page URL, per culture, with a copy button.
  - Redirects that point here: path, "redirects here", code and date, with a "…" menu (Edit, Delete; `c06-a`). This needs a per-page query from the SEO redirects (R3.10).
- **Left: History** ("Version history").
  - The **versions**, one row each: avatar, who, a Draft or Published badge, "Version N · comment" (the comment as stored), the absolute date and time, and a "…" menu with Compare and Restore. The newest is marked Current. A pager of 10.
  - No "N versions" heading, no roll-back button in the heading (Restore is on each version), no Saved/Unpublished badges, and no Refresh (the list reloads on save).
  - The data comes from `ContentVersions` / `ContentVersion` (`CreatedBy`, status).
  - Scheduled entries appear only with SB3. Per-page *actions* beyond versions (moves, access changes) appear only with SB6.
- **Right: General.**
  - Status, Created (date and by: SB9, R3.11), Last updated (date and by, from `LastUpdatedBy`), the content type (a link to its editor), Template (a dropdown, R3.20) and the ID with copy.
  - The other fields are text, not inputs. The old editable Created date picker goes.
- **Right: Page.** URL, Hide from navigation (a switch) and Internal redirect: today's editable page fields (R3.20).
- **Referenced by** is shown on **media only** (from `MediaUsage`), unless SB7 is built.
- **Version comparison (C07):** opens from a history row's Compare, in the side panel (the one width): the two versions' status, author and comment; field changes, property changes, and block changes by block (Modified, Added, Removed); the block list property's raw JSON row is skipped. The footer has Close and **Restore version N** (primary). Restore saves that version as the draft and never publishes; a published page then shows "Published, with changes" (RV-26).

### 7.5 Content flows (C08–C16). Mock-ups: `workspace/c08`–`c15`, `admin/p08-*`; status in `SCREENS.md`
- **Create content (C08):** a side panel (the one width) listing the types allowed here (`AllowAtRoot` / `AllowedChildContentTypes`): one row each with icon, name and description; Cancel only (RV-29). With no type allowed, the empty state with Go to Structure (`c08-c`). No search: it isn't drawn, and Umbraco's create dialog has none. If only one type is allowed, skip the panel and open the editor.
- **List view (C09):** the shared grid (§6.5), showing name, status badge, updated date (as `Humanize()` writes it) and by, and a row "…" with Move to recycle bin (RV-46); Filter by name above it, no column filters; 20 rows a page, "Show N more" at 390; no "Sorted by…" caption and no "List view · N articles" meta (`s09-*`). Bulk appears only if Lee approves B7 (parked).
- **Copy, Move, Sort (C10):** side panels (`c10-*`). Copy and Move show the tree; places the page can't go (a type that doesn't allow it, its own subtree) are disabled, so the refusal comes before the button; a status line says where it goes; the button says the verb. Copy has "Include descendants" (a checkbox). Move has "The top level" first and moves only when Move is pressed. Sort children: four Sort by buttons, then a drag handle, Name, Created and Move up/down on each row (`SortableList`, with keyboard support), a status line, Cancel and Sort; with no children, "There are no children" (RV-29).
- **Public access (C11):** a side panel (`c11-a`): the roles as a checkbox list; tick none to open the page to everyone. When an ancestor already restricts access, the panel says so on opening. No login or error page choice: visitors go to ZauberCMS's sign-in page.
- **Culture and hostnames (C12):** a side panel (`c12-a`), labelled "Culture and hostnames" on every page: Language, then Domains (root pages only) with Add domain. A refused domain shows the summary and the field message, no toast (`c12-b`).
- **Recycle bin item (C14):** the read-only workspace with its view bar and Actions ▾, the notice "This item is in the recycle bin. It can't be changed here. Restore it to edit it again." (`RecycledItemNotice`) and Restore, which asks where when the old parent is in the bin (Restore to a chosen place). Mock-ups (batch 5): [`mockups/admin/`](mockups/admin/README.md) `p08-a`, `p08-b`, `p08-f`.
- **Recycle bin pages (C21, G08):** the title only in the header; Empty recycle bin as a light red button when the bin has items, and plugin items for the bin's top-level node in an "Actions ▾" only when there are any; columns Name and Last updated, 50 rows a page, children inside their row; each row's "…" has Restore and Delete (RV-28, R3.22). Mock-ups: `p08-g` list, `p08-c` row menu, `p08-l` descendants, `p08-m` second page, `p08-n` Empty recycle bin confirm, `p08-o` Delete confirm, `p08-h` empty, `p08-j` at 390, `p08-i` drawer link; media `p08-d`, `p08-e`, `p08-k`.
- **Confirms (C15):** our confirm component, written as in §6.6: "Delete 'Materials'?" with a with-children text, Cancel and a red Delete (`c15-a`, `p08-o`); "Empty recycle bin?" (`p08-n`); the move-to-bin confirm (`s12-a`, `s12-b`, `s12-d`).
- **SEO checker (C16):** a side panel over the page, with the checks' results as status rows (`admin/p26-a`; RV-43, R7.5).

### 7.6 Property editors (E01–E14). Mock-ups: [`mockups/editors/`](mockups/editors/README.md) `e01`–`e14`
- **Every editor:**
  - uses the input rules (§6.2);
  - has the default, hover, focus, error, read-only and (where it applies) empty states; read-only is the value as text;
  - is labelled through the property row.
- **Content and media pickers** use the picked-item card and open the side panel to choose. The card has remove and reorder (drag plus keyboard buttons); Add and Replace are a dashed placeholder button; a picked page that isn't published shows a "Draft" badge (RV-33). In the content picker's panel, search results replace the tree as you type, types not allowed are greyed out, and the footer is Cancel / Choose (`e04-b`). The media picker's panel: R3.17 restyles today's tree, where one click picks (`e05-i`); R6.6 replaces it with Umbraco's grid (`e05-b`, search `e05-e`, at the maximum `e05-f`, 390 `e05-g`, states `e05-h`): a folder card opens, a file card chooses, search spans every folder, choices up to the editor's maximum, footer Cancel / Choose. Its Upload tab uploads on drop into the chosen folder, then shows the new files chosen on the Media tab (`e05-d`; RV-41).
- **Navigation items** are a tree in the row, each with "…" and "+", opening the item in a side panel (`e09-*`); deleting an item asks first. The **API key picker** is a dropdown of key names (`e11-a`). Both as the code has them (RV-34).
- **Character counter:** always shown, "46 / 70" (§7.3).
- **Rich text:** §6.10; TinyMCE's skin follows the admin theme. **Code editor:** a monospace font, the theme follows light/dark (`vs-dark` in dark), and a visible focus ring (`e08-a`).
- **Image cropper:** inline in the property row: the image with its focal point and the crops beside it (`e06-a`), not a panel; arrow keys move the focal point (1%, Shift 10%). The media picker's per-pick crops open in a side panel (`e05-c`).
- **Each editor's settings panel** is in P5 (F09/F10). Mock-ups (batch 6): [`mockups/editor-settings/`](mockups/editor-settings/README.md) `f10-a`…`f10-r` (all 17 forms) and mobile `f10-s`; the block list's `f10-b` v2 and `f10-b-2`…`f10-b-6` (P4, §8.12); the list Data tab `f10-j`, Datasource `f10-j-b`, 390 `f10-j-c`; `f10-a` replaces batch 4 `t03-a` (now in `mockups/types/html-superseded/`).
- **SEO property:** its SEO checker tab is `admin/p26-b` (M7.9).

### 7.7 Dashboards (C01, C13, F01, G01, H01, I01). Mock-up status: `SCREENS.md`
- **Layout:** card-based on the canvas, in a responsive grid (one column at 390, two at 768 and up, and three where the cards allow, per the mock-up).
- **Tabs:** a section with one dashboard (Content, Media) shows it straight under the header, with no tab strip; with two or more (Structure, Users) the tabs sit in the page header (RV-45, R8.2).
- **Content dashboard cards** (`s08-a`, `s08-c`; new site `s10-b`):
  - **Welcome:** the user's name and one line ("Welcome, Lee M"), with no links and no time-of-day greeting; shown on a new site too (RV-45).
  - **Recent activity** and **Your activity:** lists from `LoadAllUserData` / `LoadYourUserData` with the parent and status included (R8.2), the type icon (pages have no image), and dates as `Humanize()` writes them.
  - **No stat tiles and no Continue editing** (Umbraco has neither; RV-6).
  - **Unpublished content:** a sentence card with an outlined "Show the list", hidden at 0. It opens C13, the collection table in a side panel: Name, Status, Last updated, Updated by, 50 a page (`workspace/c13-a`…`c13-e`).
- **Other sections:** Media, Structure and Users keep their existing dashboards (`MainMediaDashboard`, `MainStructureDashboard`, `StructureInfoDashboard`, `LatestUsersDashboard`, `LatestRolesDashboard`), restyled as cards, each grid with one toolbar filter and none at 390 (`p09-a`, `p09-b`, `s08-b`, `types/t09`, `p04-a`; R8.3).
- **Settings landing (H01):** an administrator goes to Global settings; a non-administrator with no Settings dashboard sees an empty-state card with no action (`admin/p40-a`, `p40-b`; RV-45).
- **No fake charts and no sample numbers.**

### 7.8 Media (G01–G08, K07). Mock-up status: `SCREENS.md`; folder and upload `screens-05-12/s07-*`, the rest [`mockups/media/`](mockups/media/README.md)
- **Folder (G02):**
  - **Grid view** (`RadzenDataList`) of thumbnail cards (from `GetResizeUrl`), showing name and type/size; folder cards show no counts.
  - **Table view** on the shared grid, with a toggle that's remembered per user (local storage). The table sorts by Name and Last updated only.
  - **Sort** menu with the seven orders; the default is Last updated, newest first (a release note; RV-41). Filter by name.
  - "Show more" paging, the grid skeleton, empty and could-not-load states (`s07-h`, `s10-a`).
- **Upload (G03):** dropping files anywhere on the folder shows a full-area drop target ("Drop files to upload to *Folder*"). Files dropped or chosen with the Upload button (outlined, at the end of the toolbar; the keyboard path) upload at once, one at a time: each queued file is Waiting, Uploading… and then Uploaded, never a percentage. Files refused at pick time (type, size) are listed as "These files weren't added", each with its reason. It uses the `MultipleMediaUpload` path. There is no Upload tab and no staging step (RV-5, RV-41; `s07-c`, `s07-d`, `s07-g`).
- **Create (G06):** Create folder is a side panel with one name field and a primary "Create folder" (`media/g06-a`, `g06-b`). Upload media and Create media open the one upload panel, which uploads on drop as the folder does and has Close only (`g06-c`, `g06-d`; RV-40, RV-41).
- **Media item (G05):** the workspace pattern, with the name in the header, the views Details | Info, Save only and an Actions ▾ (nothing is created under a file). Details: the file row (its name and Remove image or Remove file) above the preview, the focal point with Centre (none on an SVG), then the properties. Info: Links and Referenced by on the left (10 a page; a use inside a block names its page), General on the right (`media/g05-a`…`g05-g`; RV-40).
- **Move (G07):** the item, its subtree and every file are greyed; the top level is allowed; choose, then press Move (`g07-a`, `g07-b`).
- **Binned item (K07):** read-only (§6.2), the bin notice with Restore, no footer; Info puts Status first (`k07-a`, `k07-b`).
- **Bulk (G04):** only if Lee approves B7 (parked).

### 7.9 Lists, empty, loading and error states (K01–K03, A11, A12, J06, J07). Mock-up status: `SCREENS.md`
- **Empty state (`AdminEmptyState`, R3.3):** an icon, a title ("No pages yet", `type-heading`), one line of help (`type-body`), and **one real primary action** (for example Create page or Upload). Mock-up class `.zauber-empty` (`.tile`, `.tile.neutral`; inside a grid it fills the grid body). A compact variant is used in trees and cards. No action at all is better than a fake one: an empty recycle bin keeps only its help line (RV-28).
- **Loading:** a skeleton matching the final layout after 300ms, kept at least 300ms once shown; button busy states; `aria-busy` (`s12-g`).
- **Errors:**
  - **Inline:** in place of a region's content when its load fails: the region keeps its title; "{0} could not be loaded", the log line, and Retry (`general_retry`) only where a retry works; Retry shows the skeleton and moves focus to the region (`s12-g`, `s09-c`).
  - **Error boundary (`AdminErrorBoundary`):** "{0} could not be shown" and "The details are in the site's log.", with Try again, as the code has it (`s12-a`, `s12-c`).
  - **Blazor error bar:** restyled, fixed to the bottom, with Reload (`s12-a`).
  - **One way per failure** (the table on `s12-g`): a load → the inline error; a part that throws → the error boundary; a save → the fields and the summary, or the "Not saved" toast when the server fails; a tree or Actions menu action → the "Action failed" toast; the connection or the app → the error bar.
- **404 / 403 (J06):** the workspace area shows "Page not found" or "You don't have access to this section", with a primary button back to the section's start (as `c02-c`). There's no stack trace. The 404 keeps the shell and the section's sidebar (`account/j06-a`); the 403 shows the shell with no sidebar (`j06-b`), and a signed-in user with at least one section who is refused an admin address goes there, not to `/Account/AccessDenied` (R8.6; RV-44).
- **IP allow-list refusal (J07):** a static page in the account card, rendered outside `/admin` (`account/j07-a`; RV-11, R8.6).

### 7.10 Structure, Settings, Users and Account (F*, H*, I*, J*). Mock-up status: `SCREENS.md`
- **Type editors (F02–F14):** the same workspace pattern as content, on the one editor surface (§6.14). Mock-ups: [`mockups/types/`](mockups/types/README.md) (batch 4; scope and flags in `mockups/types/FLAGS.md`). Content types have four views: Design, Structure, Templates and Settings (a select bar). **Element types and compositions have only Design and Settings.**
  - **Design:** one tabcard per tab (groups are visual only). Each property is the real `PropertyEditor.razor` row on `.zauber-prop.has-actions`: the name is edited **inline**, the alias sits under it (click to change, with a warning panel), then a description textarea; the editor chip is read-only and shows the editor's name in sentence case and its full alias (`ZauberCMS.Textbox`) (**there is no "change editor"**: delete and re-add); Value required and Full width switches; Validation opens its panel. Row actions: move up/down, settings, move to tab, delete; Settings only when the editor has settings, its slot kept so the actions line up (RV-16, `t21-a`). Properties from a composition show "From {composition}" and no actions.
  - **Alias:** a type's or property's alias follows its name until the first save, then locks; the lock button unlocks it for editing in place (`t20-a`…`t20-c`; RV-38). Alias clashes and tab error counts: `t35-a`…`t35-d`.
  - **Structure** is the permissions view: Allowed at root, Allowed child content types, Enable list view. **Compositions are in Settings, not Structure.**
  - **Templates:** Allowed views only. Views are code; there is no template editor.
  - **Settings:** compositions, element type (with the block label for element types; no preview row, `t07-b`), Details. Is element type is read-only, with its reason, while the type is in use (`t34-a`).
  - **No shared data types:** editor configuration lives per property, in the property's settings panel (`ZC/Editors/Settings/*`). Draw the editor picker and the per-property settings panel, never a data-type library.
  - **Multi-selects:** the Structure tab's Allowed child content types is a closed `RadzenDropDown` Multiple with Chips, **not** the 250px `RadzenListBox` with checkboxes (T1, Lee, 30 Nov). This is the only chips multi-select: allowed views, compositions and the F10 editor settings forms stay today's `RadzenListBox` unless Lee says otherwise.
  - **Compositions "Used by"** (B8, Lee, 30 Nov): composition Settings lists the types that use it, the header shows the count, and deleting a composition in use names those types (R5.12, R5.13).
  - **Property editor picker** groups the editors by category, and search spans every group (B10, Lee, 30 Nov; R5.14). Groups and editors are in name order under plain headings, with no counts (RV-38).
  - Reorder mode is a toggle; in it the tab row holds only "Done reordering" (`s06-b`, `t38-a` at 390). Details are in `ROADMAP.md` P5.
  - **Create, copy, folders, move (F12, F13):** a new type opens with one "Content" tab (`t30-a`…`t30-c`); Create folder is a side panel and a folder has its own page (`t30-d`, `t30-e`); Copy opens an unsaved copy (`t30-f`); Move lists folders only, the top level first (`t31-a`) (RV-39).
  - **Deletes (F13):** a type in use, a folder with types and an element type in use are refused with what uses them (`t32-a`…`t32-d`); deleting a property or a tab asks first, and when data would go the confirm counts the values, pages and blocks (`t33-a`, `t33-b`, `t39-a`…`t39-d`). An own tab is deleted from the Edit tab panel's footer (Delete tab, `t04-c`, `t04-d`) after the confirm; a tab that holds properties gets the counted confirm (`t39-d`); a composition's tab can't be deleted from a type (RV-39).
  - **Export and import (F14):** Export on a type's "…" downloads at once; Import… on each Structure caption's "…" opens a panel with a drop zone; an existing alias is refused, and warnings keep the panel open with the report (`t36-a`…`t36-g`; RV-39).
- **Settings screens (H02–H09):** the workspace pattern for forms (Global settings with its tabs) and the shared list pattern for lists (languages, dictionary, audit log, redirects, sitemaps), with side panels for create and edit; each list has a row "…" menu and one toolbar filter (§6.5), and every list inside a form is the E11 list editor, Add last (RV-34, RV-43). Mock-ups: `screens-05-12/s11-a` (General) and batch 5 [`mockups/admin/`](mockups/admin/README.md) `p06-*` (Global settings Media and Identity tabs), `p22-a` (the IP allow-list without your own address), `p03-*` and `p20-*` (languages, dictionary), `p07-*` and `p21-*` (audit log), `p23-*` (SEO checker), `p24-*` (redirects), `p25-*` (sitemaps), `p26-*` (SEO checker panel and tab).
- **Users (I02–I04):** the shared list for users per role: one filter over username and email, no column filters or sorting, newest updated first, 50 a page (RV-42). The user editor and role editor use the workspace pattern. Section access in the role editor is today's checkbox list with each section's name. There are no icons: `ISection` has none, and hard-coding ours would favour built-ins over plugins (RV-7).
  - **Role editor:** Sections is the first tab, the role's own tabs follow; Add tab, Edit tab and Add property (outlined) sit at the right of the tab row (`p02-a`, `p04-f`).
  - **User editor:** Account is the first tab when the user's roles have tabs (`p05-*`, `p11-e`); Update roles is a header button; Change password is in Actions ▾ (for yourself it opens Your account); there is no Delete on your own user (`p04-b`, `p11-a`, `p11-h`).
  - **Not found and no access** (D68) are shown in place with Go to Users (`p11-b`, `p11-c`, `p12-c`; RV-27).
  - Mock-ups (batch 5): [`mockups/admin/`](mockups/admin/README.md) `p04-*` (users, user and role editors), `p02-*` (role tabs and properties), `p05-*` (members as users), `p10-*` (users list states), `p11-*` (user editor states), `p12-*` (role editor states); the list `screens-05-12/s09-b`.
- **Account pages (J01–J04, J08):** a split: the bundled image (decorative) beside the account card, the image hidden at ≤768; the card has the Zauber mark and labels above the fields; a site replaces the layout through `IAccountLayout` (RV-11). Errors use the summary and field rules; a typed password is cleared after a refusal; Show password is an icon button inside the box. "Forgot password" is a link. External logins appear only when configured, as a sentence with no icon (RV-44). Mock-ups: `screens-05-12/s11-b`…`s11-h`, [`mockups/account/`](mockups/account/README.md) `j02`–`j04`, `j08`.
- **Installer (J05):** a rail of steps beside a centred sheet; Back on the left and the primary on the right; the existing-site path (D500) (`account/j05-a`…`j05-o`; RV-44).

## 8. Block list editor
**Today:** see `BLOCKLIST-CURRENT.md`. In short:
- **Data model:** each block is a full `Content` row, the order is a JSON list of ids, and nesting works to **20 levels** (`NestedContentTree.MaxDepth`).
- **Saving and editing:** saves are one transaction. Editing happens in stacked side panels with commit/rollback per level (`ContentEditScope`).
- **Interaction:** drag and keyboard reorder, live announcements, a catalogue with cover images and search, label templates, and previews rendered in a shadow root.
- **Missing:** collapse, copy/paste, block settings, min/max, hard allowed types, validation that bubbles up from nested blocks, a panel breadcrumb and a design-system pass.

**Design:** the block list mock-up pack is [`mockups/blocklist/`](mockups/blocklist/README.md) (D01–D15; start at its README, then [`FLAGS.md`](mockups/blocklist/FLAGS.md)). Approved 1 Dec (L-8; M4.1–M4.7) and frozen; every page was aligned the same day (RV-35–RV-37).

**Recommendation (Design Manager, `mockups/blocklist/FLAGS.md` §1):** edit every block in a side panel, stacked; nothing is edited inline.

**Lee scope calls (Lee, 30 Nov 16:43):**
- **B1 copy/paste/clipboard (SB12): deferred on 30 Nov; scheduled in P4 on 2 Dec** (L-13, `ROADMAP.md` R4.9). Its old mock-ups are kept, marked DEFERRED, and redrawn to M4.7's rules before the build (M4.8), in `mockups/blocklist/html-deferred/`: `bl-06-clipboard-paste-deferred` and the deferred variants `bl-01x-list-deferred-clipboard`, `bl-02x-catalogue-deferred-clipboard` and `bl-09x-empty-deferred-clipboard`. The main states `bl-01`, `bl-02` and `bl-09` have no Copy, Clipboard or Paste.
- **Hard rule (Lee, 30 Nov 16:43):** no Copy icon, Clipboard tab or Paste button appears until R4.9 has built them end to end (no dead UI; Lee approved B1 on 2 Dec, L-13).
- **B2 per-block settings tab (SB13): yes.** Each block's settings are stored as a separate Content row, saved, versioned, copied and deleted with the tree. This is a **data-model change**.
- **B3: yes** to picker groups and cover images. Panel size per block type was dropped on 1 Dec: every panel has one width (L-6).
- **B4 (SB15): yes** to min/max counts and allowed types, enforced on save.
- **B5 (SB11):** P4 validates opened blocks first (client-side bubbling, R4.6). Whole-tree server validation, deferred on 30 Nov, is in P4 since 2 Dec (L-13, `ROADMAP.md` R4.18).
- **Nesting depth (SB14):** keep the 20-level safety limit.
- **B6 block grid:** out of this phase. Deferred.

**UI spec (rules that apply whatever the mock-ups show):**
1. **Block row (D01, D02):**
   - A compact card on `color-surface` with a `color-divider` border and `radius-lg`.
   - **Left:** a drag handle (it's also a "Move" button for screen readers, with the existing Move up/down buttons).
   - **Then:** the type icon (neutral: no per-type tint), the **label** (`IBlockLabelService` output, `type-label`), a meta line of type name · description (`type-small`, secondary; never counts or values) and a status badge (Unpublished).
   - **Right:** Edit, Settings (only when the type has a settings element type), a ⋮ menu button (`aria-haspopup="menu"`: Edit, Settings, Move up, Move down, Delete…; no Move to position; Copy is deferred, B1) and collapse (RV-35).
   - The actions show on hover and focus and are always visible on touch.
   - The **preview** (`BlockPreview`, inert, in a shadow root) shows under the header when the row is expanded.
   - The whole row is a labelled group (`aria-label` = label).
2. **Collapse (D12):** each row collapses to its header row, and the list has a "Collapse all / Expand all" toggle. The state is kept for the editor session only (no data, no localStorage). A collapsed block with errors still shows its error mark.
3. **Insert points (D03):** before each row (none after the last), an "Add here" button labelled "Add a block before …" appears on hover and focus (always on touch). The "Add block" button at the end of the list is secondary, not full width (`bl-01`).
4. **Drag (D04):** while dragging, the row lifts (`elevation-2`) and a dashed drop slot shows where it will land (`bl-08`; R4.2). Invalid targets show nothing. Keyboard users use Move up/down, with live announcements (existing).
5. **Catalogue (D05):** its own side panel (the one width, L-6), whose breadcrumb ends "Add block". It has a search field over name and description (always shown, focused on open), one card layout with the cover image or, where there is none, the type's icon, name and description, and allowed types only, with no disabled cards. Group headings only when a listed type sits in a folder; at ≤768 cards are at least 160px. The empty result reads "No block types match". One allowed type skips the catalogue; a new block's panel is titled "Add {type}" (`bl-02`, `bl-13`…`bl-15`, `bl-18`; RV-35). Paste is deferred (B1): not built.
6. **Editing panel (D06–D08):**
   - It uses the side-panel shell, one per level, stacked with offsets.
   - The panel header shows a **breadcrumb** (page › block › block), from the `ContentEditScope` chain, never the property's name. At ≤768 it folds to "… / parent / current" and the "…" opens a sheet of the hidden levels (`bl-24`, `bl-25`).
   - There is no Name box: the stored name stays the label fallback (R4.4).
   - The footer has **Done** (commit to the parent level, **primary**), **Cancel** (roll back everything inside, secondary) and the **Published** switch (Lee, 30 Nov 16:43; RV-36, as the frames and Umbraco's block workspace draw it).
   - **Back, a peek or a breadcrumb link** commits the level and keeps its changes, even with errors; the errors are marked and bubble (R4.12). Done validates its own block and stays open if it's invalid. **Close all** asks Stay, Discard changes or Keep changes (`bl-16`, `bl-17`).
   - When the block's type has a settings element type, the panel header has **Content | Settings** views (R4.10d); each view shows its element type's own tabs below (`bl-20`, `bl-21`; a type without settings has no switch, `bl-22`).
   - A nested block list inside a block renders the same list component, at any depth up to the limit.
7. **Validation (D09, SB11):**
   - P4 validates opened blocks in the browser (client-side bubbling, R4.6) and, since L-13 (2 Dec), the whole tree on the server, including blocks that were never opened (R4.18), with the same marks and summary.
   - An invalid block shows a danger edge and "N problems" on its row; each parent block shows "Contains problems"; the property row shows the total; the tab count and the page's summary include it.
   - The summary link opens the panel stack down to the invalid block and focuses the field.
   - A refused page Save says "Fix N problems before this page can be saved", the items as paths (`bl-27`); back at level 2 after Back with errors, the child's row is marked and focused (`bl-28`). A nested list checks its own min/max in the browser, so its count error joins the same summary (`bl-29`; RV-37).
8. **Limits (D11, D15, SB15):** at max, the Add controls are left out and replaced by the text "Maximum of N blocks reached". Under min, a list message shows on save. Disallowed types never appear in the catalogue, and a save that contains one is refused with a message. At the depth limit (20), Add is left out with the text "Blocks can't be nested deeper than 20 levels". A nested list with a maximum shows its count in its bar ("2 of 3 blocks"), never a note under Add. The page-wide 5,000-block cap is a save refusal with its own message (R4.13).
9. **Read-only (D10):** in the recycle bin, rows show their previews and an "Open" button. The panel keeps its Content | Settings views, shows values as text and has Close only (`bl-23`).
10. **Copy/paste (D13, SB12, B1): deferred on 30 Nov, scheduled in P4 on 2 Dec (L-13, R4.9).** The design follows M4.8's redraws; until R4.9 is built there is no Copy icon, Clipboard tab or Paste button.
11. **Block settings (D14, SB13, B2): approved (Lee, 30 Nov).** A Settings view in the panel header (§8.6; `bl-20`…`bl-23`, `bl-26`); each block's settings are a separate Content row, saved, versioned, copied and deleted with the tree (data-model change).
12. **List settings panel (D16):** in the type editor's property settings, built in P4 (R4.10c): Blocks (one row per type: the element type and its optional settings element type; Add block type opens a picker with the types already listed greyed out), Number of blocks (one minimum–maximum range, refused when the minimum is higher), Add button label and Stylesheets. No panel size (L-6). Mock-ups `editor-settings/f10-b`, `f10-b-2`…`f10-b-6` (RV-37).

**Backend / feature work (P4, Lee's calls 30 Nov):** client-side validation bubbling for opened blocks (SB11 whole-tree server validation added by L-13, R4.18), SB15 min/max and allowed types enforced on save (small), SB13 block settings as a separate Content row per block (large, **data-model change**) and B3 catalogue groups and cover images (panel size per block type dropped, L-6). Depth stays at 20 (SB14). SB12 copy/paste (B1) added by L-13 (R4.9). Deferred: B6 block grid. Everything else in P4 is UI only.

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
- **Headings:** one `h1` per view (the workspace name's label or the page title), then `h2` for cards and panels; a card inside a side panel, under the panel's `h2` title, is `h3` (§6.14). Never skip levels.
- **Keyboard map:**

| Where | Keys | Does |
|---|---|---|
| Anywhere | Tab / Shift+Tab | Move through controls in visual order |
| Anywhere | Ctrl+[ | Collapse / expand the sidebar |
| Workspace | Ctrl+S | Save |
| Workspace | Ctrl+Shift+P | Save and preview (R3.12) |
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
  - Opening a panel, dialog or menu moves focus into it (a confirm's first focus is Cancel, RV-32); closing it returns focus to the opener.
  - After a delete, focus goes to the next item (as the block list does).
  - After a save, focus stays where it was.
  - After a validation failure, focus goes to the first field in error (the summary above lists them all).
  - On navigation, focus goes to the new view's `h1` or main.
  - ZA-472: keep the tree's focus script.
- **Focus visible and not obscured (2.4.7, 2.4.11):**
  - The 2px ring is on every focusable control.
  - Sticky bars never cover the focused element. Use `scroll-padding-top` (header plus workspace header) and `scroll-padding-bottom` (footer) on the scroll container.
- **Contrast (1.4.3, 1.4.11):** every pair is in `contrast.md` (116 pairs, 0 fails; the code editor's colours on Monaco's backgrounds among them, ZA-1013). New pairs are measured before use. Control boundaries use `color-border-control` (3:1 against the canvas), not `color-divider`.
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
  - **Validation:** move focus to the first field in error rather than announcing.
- **Dragging (2.5.7):** every drag action has a single-pointer and keyboard alternative (Move buttons, the Sort panel, the Upload button).
- **Reflow (1.4.10):** no horizontal scrolling at 320 CSS px, except data grids and the tab row, which scroll inside their own box.
- **Reduced motion:** under `prefers-reduced-motion: reduce`, every transition and animation is 0ms (the rule in `zauber-theme.css`). Skeletons don't shimmer.
- **Language:** `lang` is set from the admin language, and content in another culture gets its own `lang` where it's shown.

## 10. Responsive rules
| Width | Rules |
|---|---|
| **390** (mobile) | The header shows the menu button, logo mark, current section name and avatar. The appearance toggle moves into the account menu (there is no Help, SB10). Sidebar becomes an overlay drawer, `min(336px, 88vw)`, under the header with the scrim; its top row is the sections as icon-and-label tiles; tree rows are 44px; "…" is always visible as a 44px target and Create moves into it. The workspace header stacks. Property rows stack. The footer shows Save and preview (an icon), Save and a full-width Save and publish. **All targets are 44px or more** |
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
| **L3** | `DialogService.OpenSideAsync` is single-panel | Keep the Blazored.Modal stack for side panels inside one `AdminSidePanel` shell; Radzen dialogs for confirms only | Drawn (`s05-*`, one width, M0.7); built in R3.1 |
| **L4** | Overrides over Radzen internals are fragile | Variables first; one small selector layer with version notes; no `!important`; snapshots of the real admin catch drift on upgrade (the frozen mock-ups are never re-rendered for it) | Needs the snapshot suite (P0) |
| **L5** | Layout parts render plain `<div>`s; the breakpoint is fixed at 768px | Roles through `@attributes`; use Radzen's own 768 breakpoint; our own scrim element | Works |
| **L6** | The SplitButton popup opens downward and has no separators | Check that it flips upward in the footer; otherwise use `RadzenButton` + `ContextMenuService`. Separator: a styled divider item | Check in the browser (R3.6) |
| **L7** | The DataGrid has no card view or bulk bar | Media grid from `RadzenDataList`; bulk bar composed (only if Lee approves B7 (parked)) | Grid drawn (`s07-a`, M6.4); bulk parked |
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

> What is built in this programme is decided in `ROADMAP.md`, not here. This table records what existed at `fee5f1f0`. Rows 9 (Search), 33 (Help), 46 (Continue editing) and 47 (stat tiles) are not in this programme.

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
| 34 | Header **dark-mode toggle** | Full | an `IconButton` (`zauber-appearance-toggle`, calling `ThemeService.SetTheme`) in `SectionLayout.razor` (ZA-730); `ZC/Admin/Layout/AdminTheme.cs`, Radzen `CookieThemeService` (injected in `SectionLayout.razor`) | Small: theme names move to `standard`/`standard-dark`, old cookie values are mapped, plus the `data-zauber-theme` glue |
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
| 48 | Dashboard **welcome / getting started** | Partly | No content | Tiny: the user's name and one line, no links (RV-45) |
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

## 13. Phases
The phases, every task (`R…`, `RB…`), the mock-up tasks (`M…`), the Definition of Done and the scope all live in [`ROADMAP.md`](ROADMAP.md), the one phased plan. This guide holds the rules and specs those tasks build to.

- **Order:** P0 and PB first. PB, the composition and element-type fixes, runs beside P0–P4 and must be done before P5. Then P1 → P2 → P3 → P4; P5, P6 and P7 in any order; then P8 → P9.
- **Every phase:** no task starts until the build go-ahead is given and its mock-ups are approved (§2.2).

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
| Visual snapshots | Playwright screenshots, compared with approved baselines | Same project, `Snapshots/` | Each screen matches its approved mock-up at **390, 768, 1280, 1440 and 1920**, in **light and dark**. Dates, avatars and other moving data are masked |
| Accessibility | **axe-core** (`Deque.AxeCore.Playwright`), WCAG 2.2 AA tags | Same project, `Accessibility/` | 0 violations on every screen, with menus, panels and dialogs open and closed |
| Keyboard journeys | Playwright, keyboard only | Same project, `Keyboard/` | Each journey works by keyboard, with focus visible and in order. Journeys: shell (skip link → sections → tree → Shift+F10 menu); workspace (name → tabs → fields → Ctrl+S → publish menu → panel and focus return); block list (add, move, nest 3 deep, cancel); media upload by button; settings form |
| Components | **bUnit** | `tests/ZauberCMS.Components.Tests/` (existing) | New shared components (side-panel shell, toast helper, states kit, empty state, editor row, block row) render the right markup, roles and states |
| Core | xUnit | `tests/ZauberCMS.Core.Tests/` (existing) | The backend for each feature (save, copy, validation bubbling, bulk, queries) |
| Design-system guard | xUnit over the source tree | `tests/ZauberCMS.Components.Tests/` (extend the existing guard, R0.3/R1.7) | No `!important`, no new inline `Style=`, no Tailwind spacing or colour in admin files, no raw hex, buttons in the vocabulary, every `--zauber-*` used exists in `tokens.json` |

### 14.3 Before and after pairs
- **When:** P0 captures the "before" set. Each phase captures "after" for every screen it changed.
- **What:** a side-by-side PNG pair per screen (before | after) at 1440 light, plus 390 and dark where they changed, saved as artefacts for Lee.
- **Not committed by default.** Commit them only if Lee asks; they're big.

### 14.4 How to run
From the repository root, in PowerShell. `<tfm>` is the target framework in `Directory.Build.props`.
- **Build:** `dotnet build ZauberCMS.sln -c Release`. **All tests:** `dotnet test --solution ZauberCMS.sln -c Release` (the E2E project is in the solution, RV-57).
- **Chromium, once per machine and after a Playwright update:** `powershell -File tests/ZauberCMS.Admin.E2E/bin/Release/<tfm>/playwright.ps1 install chromium` (the build writes the script next to the test assembly; CI runs it).
- **E2E only:** `dotnet test --project tests/ZauberCMS.Admin.E2E -c Release`. One site per run on a new SQLite database (§14.1); the snapshot suite is skipped.
- **Snapshots, axe and keyboard reports:** `$env:ZAUBER_E2E_SNAPSHOTS='1'; $env:ZAUBER_E2E_ARTIFACTS='<absolute dir>'; dotnet test --project tests/ZauberCMS.Admin.E2E -c Release -- --filter-class "*BaselineSnapshotTests"`. The folder must be new or empty; it refuses one with files unless `ZAUBER_E2E_ARTIFACTS_OVERWRITE=1`, which replaces the suite's own output there. With no folder set, each run writes a new `artifacts/e2e/<time>-<commit>` (gitignored). The sets so far: `C:/Projects/ZauberCMS-artifacts/before` (P0) and `after-p1`, with the pairs in `pairs-p1`.
- **The guard:** `dotnet test --project tests/ZauberCMS.Components.Tests -c Release -- --filter-class "*TypographyGuardTests"`. **Tokens:** `python Docs/ui-ux/tokens/src/build_tokens.py --check`.
- **SQL Server variants:** set `ZAUBER_TEST_SQLSERVER` to a connection string without a database whose login may create databases (for example `Server=myserver;Integrated Security=true;TrustServerCertificate=true`); without it they are skipped. **PostgreSQL** (and Redis) run in Docker through Testcontainers; without Docker those tests are skipped, except on CI, where they fail.
- **Updating a snapshot baseline** is allowed only after Lee has approved the screen's new look. Say so in the commit message.

## 15. Working rules for agents
1. **Read this guide in full** before any admin UI work, then read `ROADMAP.md` (to find the next *Ready* task) and the task's mock-ups.
2. **Where:** your local clone of the repository, branch **`rework-2026` only**; parallel parts go in their own git worktrees. There are no feature branches. Never push or merge `main-static`.
3. **Commits:** small, one logical step each, following the repo's own commit rules (see `AGENTS.md`). Commit the code, its tests, the `ROADMAP.md` status change and the Progress log row together.
4. **Never push, merge or force-push without Lee's explicit OK.** Never rewrite pushed history.
5. **Model:** use the best available coding model with high reasoning, and confirm it with Lee before coding starts.
6. **Order:** take tasks in `ROADMAP.md` order within a phase, respecting the dependencies. Don't start a task whose mock-ups aren't approved (§2.2), or a ⚑ task without Lee's scope decision.
7. **No dead UI** (§2.1). If you find that a control's feature doesn't exist, leave the control out and record it in the Progress log.
8. **Review:** at the end of each phase, run a **fresh doublecheck review** (a new agent with no build context, over the phase's whole diff) and fix what it finds.
9. **Phase approval:** Lee approves each phase's result (before/after pairs and the test report) before the next phase starts, unless he says otherwise.
   - **Sign-off style:** per phase (Lee, 30 Nov; `ROADMAP.md` OL-4), except P0, PB, P1 and P2, signed off together at the end of P2 (L-9).
10. **Keep values in tokens** (§5.5). Keep Radzen upgrades out of UI tasks: an upgrade is its own task with a full snapshot run.
11. **Don't touch the front-end sites or starter kits** as part of this work.
12. **Before you stop:** add a Progress log row (§17) with the date, who you are, the phase, the commit, what you did, the next step and any blockers. Leave the working tree clean or explain why not.
13. **If you're unsure:** stop and ask Lee (through the owning agent) rather than guess. Write the question in the Progress log's Blockers column.

## 16. Scope decisions
Every scope decision lives in [`ROADMAP.md`](ROADMAP.md): its **Decision register**, and its "Deferred" and "Not in this programme" tables. That covers what is built, deferred, not in this programme or dropped. A control whose feature is deferred or not in the programme never appears in the UI. On 30 Nov Lee approved Preview on site (SB1), Publish with descendants (SB2) and Created by (SB9). Search, scheduling, blueprints, invite, the log viewer, media and member types, granular permissions and the Help link are not in this programme.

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
| 30 Nov 2026 | Developer (docs) | P5 scope, U5 / docs | Local commit on `rework-2026`, not pushed (see `git log`) | **Lee's scope calls (Lee, 30 Nov):** B8 "Used by" for compositions yes (new backend scope R5.12 usage query, R5.13 delete guard); B10 picker categories yes (R5.14, code only); T1 chips yes for the Structure tab's Allowed child content types only (views, compositions and F10 forms stay ListBox); B9 / SB16 shared data types dropped (R5.8 to `ROADMAP.md` Dropped). **U5 (Lee, 30 Nov 19:15):** the recycle bin is a link pinned to the bottom of the Content and Media sidebars with a count badge, as on `s07-a`; no new backend (R2.9). §7.10 and the sidebar rules updated; `SCREENS.md` marks the redraws | Design Manager redraws batch 7: `t02-a`, `t02-b`, `t10-b`, `t06`, `t07-a`, `t08-a`, `t08-b`, a composition delete confirm, and batch 5 `p08-*` | — |
| 30 Nov 2026 | Developer (docs) | Design batch 7 / docs | Local commit on `rework-2026`, not pushed (see `git log`) | Added batch 7 to [`mockups/types/`](mockups/types/README.md) (9 pages, light and dark; `css/zauber-b7.css`): B10 picker with categories (`t02-a-editor-picker-categories-B10`, `t02-b-editor-picker-search-B10`, `t10-b-mobile-390-editor-picker-B10`), B8 Used by (`t08-a-composition-design-B8`, `t08-b-composition-settings-B8`) and composition delete confirms (`t11-a-delete-composition-in-use-B8`, `t11-b-delete-composition-unused`), T1 ListBox back on `t06` and `t07-a`. Same-name pages overwritten in place; renamed ones added and batch 4's marked replaced. `SCREENS.md` F02–F05, F08, F09, F13 and the ROADMAP P5 rows updated; batch 7 redraw marks cleared | U5, B9 and the rest (next commit) | — |
| 30 Nov 2026 | Developer (docs) | U5, B9, R1.9 / docs | Local commit on `rework-2026`, not pushed (see `git log`) | U5 drawn: main `02b-tree-states` (bin foot link, `../css/zauber-components.css` current style), batch 5 `p08-a`…`p08-e` re-rendered and `p08-g`…`p08-j` added (bin list, empty, mobile). s11-a API keys as today's control and s12-f re-rendered (`zauber-screens.css`). B9 traces removed: batch 4 `t03-a`, 18 batch 6 `f10-*` forms. ROADMAP R2.9, R3.16, R6.4 and the U5 row updated; new copy task R1.9 (one editor display name, with code citations). Lee attributions simplified to "Lee, date" | Lee's review of the round 7 mock-ups; the open U, C, D, S and B6 flags | — |
| 30 Nov 2026 | Claude (review agent) | Review / docs | Local commit on `rework-2026`, not pushed (see `git log`) | Reviewed the whole plan, all seven mock-up batches and the compositions code: [`REVIEW.md`](REVIEW.md) (COMP, BL, SC, TY, AD, DOC findings; 7 composition defects confirmed by tests; GitHub #86 and #50 still reproduce). Lee's scope calls: SB1, SB2, SB9 built; SB3–SB5, SB10, SB17–SB21 not in this programme. `ROADMAP.md` rewritten as the one plan: new phase PB (composition fixes), M-tasks for every redraw, the P4 block settings design, one decision register (review decisions RV-1…RV-17). Guide §13, §16 and §18 are now pointers; §7 and §8 fixed. Superseded, deferred and parked mock-ups moved to `*-superseded/`, `*-deferred/` and `png-before/`; `PLAN.md` and `AUDIT.md` moved to `history/`; `SCREENS.md` statuses normalised, with C21 and G08 added; `README.md` is the single index | Lee: the build go-ahead (OL-1). Lee decided OL-3 (@2x renders dropped from the unpushed commits and gitignored) and OL-4 (sign-off per phase). Design Manager: M0.3 first, then the M-tasks. On go-ahead: P0 and PB in parallel | OL-1, OL-2 |
| 1 Dec 2026 | Claude (design agent) | M0.1–M0.4 / mock-ups | Local commit on `rework-2026`, not pushed (see `git log`) | **M0.3:** the Design Manager's builders weren't available, so the HTML pages are now the source (RV-18): added `mockups/src/render.py` and `tokens/src/build_tokens.py` (+ `layer.css`, READMEs); the token build reproduces `overrides.css` byte for byte, and `--check` guards it and `tokens.md`. **M0.1:** Search and Help removed from 238 headers (every current and deferred page); `00-direction`, `DIRECTION.md` (also "seven roles"), `DIRECTION.png` and `DIRECTION.pdf` updated. **M0.4:** `02b` Protected cell only, "100 children a page"; `02` menu without "Del"; paging rows use the real `shared_treeShowMore` string. **M0.2:** side-panel rows by panel size (RV-19); numeric stepper as `.zauber-num` (§6.2, S3); 390 view bar, header meta, actions and tab tools in `zauber-surface.css` (§6.14). Every current page was rendered before and after on the same machine and diffed: 141 changed in the header only, 71 not at all (header covered or absent), 36 in the body exactly where intended. **Lee approved M0.1–M0.4 on 1 Dec**; RV-19 confirmed against Umbraco's `property-layout.element.ts` (rows under 700px stack) | M2.1–M2.5 (P2 gate) | OL-1, OL-2 |
| 1 Dec 2026 | Claude (design lead, 3 drawing agents) | M2.1–M2.5, M2.3 / mock-ups | Local commit on `rework-2026`, not pushed (see `git log`) | New batch 8 [`mockups/shell/`](mockups/shell/README.md): A08 account menu and Your account panel (7 pages incl. 390 and the appearance item), A10 section load failure (2), B03 tree menus sheet, B05–B07 Media, Structure and Settings tree-state sheets; every control traced to code or a task. M2.5: the Users sidebar redrawn on 26 batch 5 pages and `s09-b` (only the sidebar changed, by before/after diff). Appearance toggle fixed on every dark page (sun, "Switch to light theme"; 61 renders changed, nothing below the header). Design calls decided the Umbraco way from its source (RV-20–RV-23); build notes for R2.5, R2.6, R2.10, R2.13–R2.15 in the batch README. Found: the sidebars on `s06`/`s07`/`s11-a` predate the code (M2.6); shared CSS candidates (M0.6) **Lee approved M2.1–M2.5 on 1 Dec** | M0.6 and M3.* (P3 gate); M2.6 before P5 | OL-1, OL-2 |
| 1 Dec 2026 | Claude (design lead, 2 agents) | M0.7, M0.8 / mock-ups | Local commit on `rework-2026`, not pushed (see `git log`) | **Lee's calls:** every side panel one width (L-6: `min(1200px, window − 64px)`, Umbraco's large sidebar; per-block panel size dropped, R4.16 struck) and a shadcn-like dark theme (L-7). M0.7: 92 pages lose their size class; stacked panels 64px a level (Umbraco `uui-modal-container`); catalogue and editor picker auto-fill; `s05-a` is now a width sheet; new token `size-panel`. M0.8: dark tokens and ramp to shadcn zinc, accent kept; header in dark = page background + hairline; `tokens/src/contrast.py` regenerates `contrast.md` (104 pairs, 0 failures); scrims use `color-scrim` in both themes; guide §4 tables synced from `tokens.json`. Light pages re-rendered only where the picture changed (before/after against HEAD); every dark page re-rendered **Lee approved M0.7 and M0.8 on 1 Dec** | M0.6 and M3.* (P3 gate) | OL-1, OL-2 |
| 1 Dec 2026 | Claude (design lead) | M0.6 / mock-ups | Local commit on `rework-2026`, not pushed (see `git log`) | **Lee approved M2.1–M2.5, M0.7 and M0.8.** M0.6: the closed dropdown (`.zauber-dd`, 36px, 12px inline padding per §6.2, 44px at ≤768), the `.info`/`.warn` alert tones and the drawn focus state (`.rz-textbox.is-focus`; a field in error keeps its danger edge) moved into `mockups/css/zauber-components.css`; the batch copies in `zauber-b5`, `zauber-types`, `zauber-b6`, `zauber-shell` and `zauber-screens` removed, each batch keeping only the width it sets. Alert icon rules now reach only the alert's own icon, which fixes the red Restore icon in the bin notice (`p08-a`, `p08-f`). Every page rendered before and after: 38 PNGs changed (dropdown text 2px right, info notices at body size, the Restore icon); guide §6.2 and §6.13 | M3.* (P3 gate); M2.6 before P5 | OL-1, OL-2 |
| 1 Dec 2026 | Claude (design lead, 7 drawing agents) | M3.1–M3.8 / mock-ups | Local commit on `rework-2026`, not pushed (see `git log`) | New batches 9 [`mockups/workspace/`](mockups/workspace/README.md) (31 pages: workspace states, Info, version comparison, create, copy, move, sort, public access, culture and hostnames, delete, preview, publish with descendants) and 10 [`mockups/editors/`](mockups/editors/README.md) (30 pages: every property editor's states and panels). Redrawn: the `03` footer and menu, `04` Info, new dark twins of `02d` and `03-workspace-content-validation`; `screens-05-12` `s09`, `s10-a`, `s12-a`…`f` and a new `s12-g` states kit; `admin` `p08-a`…`j` and new `p08-k`…`o`. Every control traced to code or a task; design calls decided the Umbraco way from its source (RV-24–RV-34). Dialogs moved to `color-surface-raised` (the dark seam; §4.1, `tokens.md`). ROADMAP: the R3 tasks rewritten to build exactly what the pages show; new M0.9 (second shared-CSS pass), M3.9 (states decided but not drawn), M6.6 and R6.6 (the media picker panel like Umbraco's), SB23–SB25 (Umbraco features not drawn; Lee can add them). R3.9 now builds our own confirm (Radzen's can't make OK red or set focus), so R3.13, R3.16 and R3.22 depend on it; R3.16 adds `AdminFooterActions.SaveText` for R5.2. Guide §6.1, §6.2, §6.6–§6.8, §6.11, §6.13, §6.14, §7.3–§7.6, §7.9, §9 and §10 now say what the pages show **Lee approved M3.1–M3.8 and M0.6 on 1 Dec** (review page) | M3.9; then M0.9, M2.6 and M4.* | OL-1, OL-2 |
| 1 Dec 2026 | Claude (design lead, 1 drawing agent) | M3.9 / mock-ups | Local commit on `rework-2026`, not pushed (see `git log`) | M3.9 drawn, awaiting Lee: the states the M3 decisions need (`workspace/c10-f` Move with places greyed out, `c10-g` Sort with no children, `c11-b` access set on a page above, `c07-c` comparison loading, `c07-d` no differences; `editors/e04-d` types not allowed, `e06-b` image missing, `e11-c` refused list and dictionary entries). Data nothing loads taken off the frames: the media card's folder path (34 PNGs) and the Author card's "Associate director · Studio › Team", now the page's address as `e04-a` shows it (20 page pairs); both touch the approved `03` pages. `s12-a` empty-bin confirm, `s10-a` bin cell, `DIRECTION.md` and `RADZEN-FLAGS.md` follow RV-24 and RV-28 | Lee reviews M3.9; then M0.9, M2.6 and M4.* | OL-1, OL-2 |
| 1 Dec 2026 | Claude (design lead, 10 drawing agents, 2 alignment agents, 1 CSS agent, 2 docs agents) | M2.6, M4–M8, M0.9 / mock-ups and docs | Local commit on `rework-2026`, not pushed (see `git log`) | **The design track is finished.** Drawn and approved under L-8 (Lee's pre-approval, 1 Dec): M2.6, M3.9, M4.1–M4.7, M5.1–M5.9, M6.1–M6.6, M7.1–M7.10, M8.1–M8.5 and M0.9, so every M-task is approved and every screen in the programme has a mock-up (`SCREENS.md`). New batches 11 [`mockups/media/`](mockups/media/README.md) and 12 [`mockups/account/`](mockups/account/README.md); new pages in `blocklist/`, `types/`, `editor-settings/`, `admin/`, `screens-05-12/`, `workspace/` and `editors/`. The older pages were aligned the same day: sidebars (M2.6), one dashboard with no tab strip, upload on drop, a row "…" menu, one toolbar filter, read-only values as text. M0.9 moved the shared rules into `mockups/css/` (§6 names each class; `.no-tabs` and `.rz-menuitem.zauber-danger` gone; 44 PNGs changed on purpose). Design calls RV-35–RV-47; guide §6–§9 now say what the pages show (h2 card titles, Done primary, the dashed drop slot, no upload %). **Lee's rule (1 Dec): the mock-ups are frozen.** A later change to `mockups/css`, `tokens/` or the app's CSS never re-renders them; only a screen whose design changes gets its own pages redrawn; CSS drift is caught by the Playwright snapshots (`mockups/src/README.md`) | The build starts from `ROADMAP.md` P0, with PB beside it. The build session's P1 docs commit adds 11 tokens and their §4 rows (and the tree indent fix in `tokens/src/layer.css`) | — |
| 1 Dec 2026 | Claude (build lead, test agent) | P0 / harness | `6d117f6f` (R0.1), `60d1ed69` (R0.3), `459487fc` (R0.2); review `983351e8`…`8ae46d2d`. On `ui-int`, not pushed | **R0.1:** `tests/ZauberCMS.Admin.E2E` (Playwright for .NET, xUnit), in the solution (RV-57): one site per run on Kestrel with a new SQLite database, installed and filled through the services (`Infrastructure/AdminSite`, `SampleSite`); `SmokeTests.Admin_signs_in_and_opens_every_section`. **R0.2:** `BaselineSnapshotTests`: 25 screens at 390, 768, 1280, 1440 and 1920 in both themes, axe at 390 and 1440, a keyboard baseline at 1440, run only with `ZAUBER_E2E_SNAPSHOTS=1` (§14.4). The "before" set is `C:/Projects/ZauberCMS-artifacts/before` (not committed). Known axe failures: `label-content-name-mismatch` on 5 screens (the rich text editor's "Headings" button, ZA-654) and `color-contrast` in dark on F02 and F09 (ZA-653, ZA-666). Keyboard: Tab cannot leave the trees (ZA-651) or the data grids (ZA-652). **R0.3:** `DesignSystemGuardTests` and its baseline, which R1.7 folded into `TypographyGuardTests`. The review's five rounds: a run never writes over another set, the snapshot suite runs alone, the smoke test checks each section and the site log, the seeded site is checked through the services, a focus indicator is a change on focus | P1, with PB beside it (L-9) | — |
| 1 Dec 2026 | Claude (backend agent, 3 review rounds) | PB / Core | `26549caa` (RB.3), `6afb3013` (RB.4), `817f2eaa` (RB.2), `8df26de7` (RB.6), `bd3eb3b5` (RB.1), `611f27ce` (RB.7), `e7b82f26` (RB.5); review fixes `2dd31cc3`…`0243eca7`, numbered in `343d7f04`; follow-ups `2343c060`…`3aa1033a`. On `ui-int`, not pushed | RB.1–RB.7 built in Core, no migrations; release notes in `Docs/Roadmap.md`, the rules in `Docs/Services.md`. GitHub #86 (RB.1) and #50 (RB.2) fixed. Three review rounds, each finding fixed with a regression test (`.audit/history.md`): ZA-661…ZA-664, ZA-671…ZA-679, then ZA-680…ZA-683 and a regression of ZA-675; follow-ups ZA-687…ZA-691 (the property id step in batches and over drafts, the climb's cycle check, the type save's transaction, the holder lookup without `LOWER()`). Decisions RV-49–RV-51 (`ImportContentTypeParameters.AllowRemovals`; one `IContentService` overload with a default implementation). The tests run on SQLite, PostgreSQL and SQL Server. RB.5's `CompositionRemovalTests.Removal_impact_counts_a_tabs_own_properties` was added after the P1 review (`42dd8506`) | RB.8 before R5.1 | — |
| 1 Dec 2026 | Claude (build lead; theme, copy, folder, review and guard agents) | P1 / theme, copy, folders, guard | `e68fa77d` (R1.1), `ef2ec1a8` (R1.2), `cd78b938` (R1.3); `3bb5747f`, `304580db`, `56d0ff5c` (R1.8); folder parts `503ef1ad`…`6a6d8f28`; consolidation `b1cc2e59`…`0a1543a0`; review fixes `7003736d`…`1dd21d39`, numbered in `8f45f6b4`; `fb4a593f` (R1.4), `b5761910` (R1.9); `0d9ee2ab`…`51a11385` (R1.7). On `ui-int`, not pushed | **Theme (R1.1–R1.3, D505–D507):** Radzen Standard and standard-dark (old cookie values map to them); `zauber-theme.css` (the generated token block and the selector layer) and `zauber-components.css`, the dark tokens on `data-zauber-theme`; Inter and the seven type tokens, `admin-type.css` folded in. Theme findings ZA-666–ZA-668 fixed. **Copy (R1.8, R1.9):** sentence case and UK spelling in the English `.resx`, 431 keys in 20 files (per-key diff in `C:/Projects/ZauberCMS-artifacts/r1.8-key-diff.md`; RV-53–RV-55); one editor name in the picker and the property row. **Folder parts (R1.4–R1.6):** every admin folder, the property editors, the account pages and the installer on the tokens and the button vocabulary (`ButtonVocabularyTests`). **Consolidation:** the shared classes in `zauber-components.css`; z-index and opacity on tokens; Tailwind and its build input out of the admin; component custom properties are `--zc-*` (RV-52); inputs and validation on tokens (`validation.css` folded in); 18 new tokens (§4). **Review:** the P1 re-snap found ZA-686 and ZA-692–ZA-698 (RV-58–RV-60); with ZA-650, ZA-652, ZA-653, ZA-655, ZA-656, ZA-658–ZA-660, ZA-665, ZA-669, ZA-670, ZA-684 and ZA-685 they are fixed, each with a regression test. **R1.7:** one guard with no allow-list, in `TypographyGuardTests` (RV-61). Snapshots after P1: `C:/Projects/ZauberCMS-artifacts/after-p1`, before/after pairs in `pairs-p1`. Axe after P1: the one rule left is `label-content-name-mismatch` on the rich text editor's "Headings" button (ZA-654); `color-contrast` and `target-size` are at 0. Tests: the last full run on SQLite, PostgreSQL and SQL Server, before C1 (the re-snap fixes), was 2994 passed, 27 skipped, 5 failed (the guard being replaced, and three SQL Server create and drop timeouts that ZA-665 fixes); the final run is pending | P2, with R3.1 (RV-48); ZA-651 and ZA-657 are fixed there. Lee signs off P0–P2 together at the end of P2 (L-9) | — |
| 1 Dec 2026 | Claude (P2c agent) | P2 / R3.1 | `1ce7732c`…`87662e75`. On `ui-int`, not pushed | The one side-panel shell (K04) on the vendored Blazored.Modal: one width, stacked 64px a level with peeks, a breadcrumb, Back, the panels below `inert`, one scrim, its own surfaces, the sticky footer; token `z-panel`; the `OpenSidePanel` overload with a sub line and an icon; `SetTitle` fixed (ZA-712); a fresh review's findings fixed (`87662e75`). Decisions RV-62–RV-72. E2E `SidePanelTests` (axe clean with panels open), bUnit `SidePanelShellTests`; snapshots of K04 at 1440 in light and dark and at 390, compared with `s05-b`, `s05-c` and `s05-d` | R2.10 (P2c) | — |
| 1 Dec 2026 | Claude (P2a agent) | P2 / R2.1–R2.4, R2.13 | `e0dd265d`…`43459edd`. On `ui-int`, not pushed | The header on its ink with the sections as links and an initials avatar; landmarks and a skip link; the sidebar's frame, 240–480px with a 48px rail and Ctrl+[; the drawer at ≤768; the section load failure with Try again; ZA-657 and ZA-710 fixed; `ISection.Icon`; Settings after Structure; the shell section of `Docs/AdminUI.md`. Decisions RV-73–RV-81. Full suite green; axe 0 on the shell's parts; snapshots compared with A02, A04 and A05. Left for the trees' part: tooltips on truncated names (R2.5), the 44px tree rows and the always-visible "…" (R2.5, R2.6) | P2b, the trees inside the frame; R2.10 hides the header's appearance toggle at ≤768 (RV-78) | — |
| 1 Dec 2026 | Claude (lead) | P1 review / ZA-706…ZA-711 | `dfdacf97`. On `ui-int`, not pushed | Status colours AA in both themes: every toast kind on `color-surface-raised` (ZA-706), the status badges the tint with its on-tint text, the block's Unpublished badge (ZA-707), the redirect panel's link `rz-link` (ZA-708), the note's icon chooser (ZA-709), the read-only fields' scoped rules (ZA-711). `StatusColourContrastTests`, `ReadOnlyEditorsAndSortTests.ZA711_…` | — | — |
| 1 Dec 2026 | Claude (P2b agent) | P2 / R2.5–R2.8, R2.14, R2.15 | `49aebcbc`…`d4f5f861`, numbered in `7b13c9af`. On `ui-int`, not pushed | The tree states, the row's "…" and "+", menus in parts, Publish and Unpublish from the tree, the unsaved dot, the Users tree as one Roles group, the nav-group actions; ZA-651 and ZA-702–ZA-705 fixed, ZA-715 and ZA-716 found and fixed. Decisions RV-82–RV-91. E2E (the trees, axe, the keyboard) and unit tests; snapshots compared with `b03`–`b07`, `02`, `02b` and `s09-b`; the template smoke test passed | The bin link goes with R3.22 (RV-90) | — |
| 1 Dec 2026 | Claude (P2c agent) | P2 / R2.10 | `5eccfad3`…`0ca196be`. On `ui-int`, not pushed | The account menu (Your account, Sign out; at ≤768 the appearance item, and the header's toggle hidden); Your account in the R3.1 shell as `a08-b`…`f`; `SetSubtitle`; ZA-712's test named; the avatar button named by its initials (ZA-717, WCAG 2.5.3); the snapshot masks skip what a panel covers; the A08 snapshots (`C:/Projects/ZauberCMS-artifacts/p2c-r210`) compared with `a08-a`…`g`. Decisions RV-92–RV-96 | P3 moves the panel onto AdminBox and EditorRow (RV-94) | — |
| 1 Dec 2026 | Claude (fix agent) | P2 review / ZA-717–ZA-730, ZA-733–ZA-737 | `68920af0`…`234cdb5a`. On `ui-int`, not pushed | The integrated P2 review's findings (ZA-718–ZA-730) and the R2.10 review's (ZA-733–ZA-737), each with a test that failed before its fix; ZA-717 numbered. Ctrl+[ under a panel, the drawer's Tab loop, the picker without row actions, the tree's Publish and a required property, the empty state's Create, the sidebar's head inside the navigation's boundary, the focus back to the tree, 44px rows in a panel's tree, the menu script's disposal, one read of the sections, the appearance button (RV-92), the account menu's place and items, Your account's sub line and status regions. Release build 0 warnings; Components 898 passed, Core 1906 passed, E2E 115 passed, 0 failed (gated and provider tests skipped). Decisions RV-97, RV-98 | — | — |
| 1 Dec 2026 | Claude (lead; a flake agent for ZA-732) | P2 / ZA-731, ZA-732, ZA-738 | `5d705281`, `0c6aec0b`, `30607479`. On `ui-int`, not pushed | A sitemap file open for a download is written once it is closed (ZA-731, the flaky `SitemapFilesTests` takeover test); a link clicked before the router is ready no longer sends the user back (ZA-732, the flaky smoke test's section walk: admin pages leave Blazor's enhanced navigation, and `admin-navigation.js` holds an early click for the router); a row's menu focused before the panels' script came still gives the focus back (ZA-738) | The after-P2 snapshots; Lee's sign-off of P0–P2 (L-9) | — |
| 1 Dec 2026 | Claude (lead; fix agents) | P2 / after-P2 snapshots, ZA-739–ZA-741 | `eee7c2bc`, `6343ccf3`, `c79d74e5`. On `ui-int`, not pushed | The after-P2 snapshots in `C:/Projects/ZauberCMS-artifacts/after-p2` (32 screens; axe finds only ZA-654; the keyboard walk, with ZA-741's fix, finds no stop without a focus indicator) and their pairs with the mock-ups in `pairs-p2` (its README gives each verdict): five defects, fixed as ZA-742…ZA-746 (next row). ZA-739 (the tests wait for an address without Playwright's race), ZA-740 (a side panel takes the focus and Escape as soon as it is drawn), ZA-741 (the keyboard walk sees a ring a parent draws); ZP-340 proposed (the snapshot screens still missing) | ZA-742…ZA-751 and the final full run (next row) | — |
| 1 Dec 2026 | Claude (lead; fix agents) | P2 / the pairs' defects, ZA-742–ZA-751; the final run | `94a62678`…`3c7fedd2`. On `ui-int`, fast-forwarded into `rework-2026`, not pushed | ZA-742…ZA-746, the five defects the pairs with the mock-ups found (a footer's and a menu's rows as 44px targets at 768px and below, Your account's card spacing, the panel's close drawn as Back, an outlined button's edge at 3:1, RV-99); ZA-748…ZA-750, three their fix found (Radzen's confirm's Cancel and its 44px buttons, the outlined text rule, a menu row's 10px inset); ZA-747 and ZA-751, keys pressed before a control's script came (a tree's Menu key, the avatar's and Actions button's arrows, Enter in Reorder, the Image Cropper's keys), now in `admin-accessibility.js` from the first render. The full run on `3c7fedd2` (SQLite, PostgreSQL and SQL Server): 3426 tests, 3392 passed, 34 skipped (the 32 gated snapshot screens and the two ZA-472 tests), 0 failed; release build 0 warnings. The after-P2 snapshots taken again on it | Lee's sign-off of P0–P2 (L-9); then P3 | — |
| 1 Dec 2026 | Claude (lead) | P0–P2 sign-off / docs | This commit. Not pushed | **Lee signed off P0, PB, P1 and P2** (L-11) after walking the built admin on a scratch copy of the sample site (`ZauberCMS.Web` on port 5177, the tracked `app.db` untouched). P3 starts, its independent parts in parallel worktrees | P3 wave 1: R3.2, R3.3 with R3.9's confirm component, R3.4, RB.8 | — |
| 1 Dec 2026 | Claude (P3d, backend agent) | P3 / RB.8, R3.11 backend | `941b0aa4`, `98346bb4` and the docs commit on `ui-p3d`, not pushed | **RB.8 done:** a type's alias change writes the new alias to its pages and blocks, their drafts and their version snapshots in the type save; a save and a restore take the type's alias now (RV-130). Found and fixed ZA-790: a changed alias another type has was accepted (RV-131). **R3.11's backend:** `Content.CreatedById`, migration `AddContentCreatedById` on the three providers (EF 11's first, so the snapshots are in its layout), set on create and on copy (the copier), never changed after (RV-132, RV-133). Tests on SQLite, PostgreSQL and SQL Server: `TypeAliasRenameTests`, `ContentCreatedByTests`, and `PropertyAliasRenameTests` now on all three; the counts, the full Core run and the template smoke are in `.audit/history.md` | R3.11's display in the Info view and `InfoViewTests.Shows_created_by` (a later wave): read `Content.CreatedById`, then `MembershipService.GetUser(content.CreatedById)`; null shows the date only | — |
| 1 Dec 2026 | Claude (P3a agent) | P3 / R3.4 (in part), R3.5 | `7db06769` (R3.5, the property row), `8ca7d81f` (ZA-752), `55d360a6` (R3.4, the workspace), then the docs commit. On `ui-p3a`, not pushed | The content page is the workspace of §6.14: the header band (Back, the type's icon, the name with its tooltip, the status badge and Unsaved changes, Content \| Info as a select bar, Actions), the content type's tabs inside it, one card per tab on the canvas, the footer under the canvas; `EditorRow` is the property row everywhere (the 240px label column, hairlines, stacking under 700px and at 768 and below, Full width with its label above), `PropertyInfo.Required`. Decisions RV-100–RV-106; ZA-752 found (by `SidePanelTests`' axe run) and fixed. Compared 1440 (light, dark, Unsaved changes, Info), 1280 (`c02-d`'s long name) and 390 (light, dark) screenshots from the E2E site with `03`, `c02-d` and `02d`: the band, tabs, card and rows match; the differences are R3.6's footer and R3.17's editors. Tests: Components 908 passed, 2 skipped; E2E 156 passed, 33 skipped (the gated snapshots and the wave-2 test), 0 failed; release build 0 warnings | R3.4 wave 2: loading (`c02-b`) and not found in place (`c02-c`) with R3.3's states kit, un-skipping `ContentWorkspaceTests.Unknown_page_shows_not_found_in_place`. RV-94's move of Your account onto AdminBox and EditorRow goes with the first task that builds AdminBox's head and body (R3.10) | — |
| 1 Dec 2026 | Claude (P3b agent) | P3 / R3.3, R3.9's component | `b7af1079`…`03ae1b1d` and the docs commit after them, on `ui-p3b`. Not pushed | The states kit in `ZauberCMS.Components/Shared`: `AdminLoadRegion` (skeleton after 300 ms, kept 300 ms, the polite "{0} loaded.", the inline error and Retry with the focus to the region), `AdminLoadError`, `AdminEmptyState` (only real actions), `AdminStateButton` (busy without `disabled`, success for 2 s); `AdminFooterActions`' Save is one, with no icon. Our confirm: `DialogService.ConfirmAsync(AdminConfirmOptions)` and `AdminConfirm` (the focus on Cancel and held in it, Escape cancels, a red verb with `Danger`, a sheet at 768px and below), first used by the tree's Move to recycle bin. Tokens `motion-spin`, `size-dialog`, `size-icon-lg` (§4.7, §4.9). Decisions RV-110–RV-116; ZA-770 found and fixed. Tests: release build 0 warnings; Components 908 passed (2 skipped, ZA-472); Core public API and text 24 passed; E2E `ConfirmTests`, `TreeActionsTests`, `TreeTests`, `SidePanelTests`, `AccountMenuTests`, `ContentActionsMenuTests`, `SmokeTests` passed; the confirm compared in the browser with `s12-a` (1440) and `s12-d` (390) | Wave 2: the workspace lane uses `AdminLoadRegion` and `AdminEmptyState` (c02-b, c02-c) and builds the "Discard unsaved changes?" prompt on `ConfirmAsync` (R3.9, `UnsavedChangesTests`); R3.6 puts Save and Save and publish on `AdminStateButton` ("Publishing…"/"Published"); R3.7 calls `AdminStateButton.RunAsync`; the other confirms move onto `ConfirmAsync` screen by screen | — |
| 1 Dec 2026 | Claude (P3j, backend agent) | P3 / R3.6, R3.10, R3.13 backend (SB2) | `f6dabd47`, `1d8d86eb`, `6a21c713`, `dedc088f`, `a76211c6` and the docs commit on `ui-p3j`, not pushed | **R3.6's rule:** a save that publishes is refused while a page above it is not published or is in the recycle bin, in `SaveContentAsync`, so the editor, the tree's Publish and the descendants publish all meet it; a root page never (RV-140). **R3.10's backend:** Restore of a published page saves the version as its draft ("Published, with changes"), never publishes (RV-26, RV-141); `QueryRedirectsParameters.ContentId` gives the redirects that point to a page (RV-142). **SB2:** `IContentPublishingService.PublishContentWithDescendantsAsync`, saved versions top-down, drafts skipped unless included, nothing when the top page can't be, each failure with its reason, progress per page (RV-143–RV-145). Found and fixed ZA-800 (a redirect's audit row was written before the change); ZA-801 open (the same in LanguageService). Tests: the full Core suite on SQLite, PostgreSQL and SQL Server, 2481 passed, 0 failed, 0 skipped (`ContentPublishTests` 7, `PublishDescendantsTests` 10, `ContentVersionRestoreTests` 5, `RedirectsToContentTests` 4, `RedirectAuditTests` 1, each a provider); E2E `TreeActionsTests` 31 passed, none changed; release build 0 warnings; template smoke passed. Restore tests that relied on a restore publishing now publish the saved draft first (`.audit/history.md`) | The UI lanes: R3.6's footer, R3.10's Info view, R3.13's dialog, with their E2E (the API each calls is in the R3.6, R3.10 and R3.13 rows) | — |
| 1 Dec 2026 | Claude (P3k agent) | P3 / R3.12 route (SB1) | `6adf9bb0`, `aff07df0`, `00afd46f`, `114d5ab3`, `71802734` and the docs commit on `ui-p3k`, not pushed | **The preview route is built:** `/admin/content/preview/{id}` is the preview tab (`c17-b`): the page in a frame, as Umbraco's preview frames it, and the 40px bar under it ("Preview mode", Exit preview, which closes the tab or, where the browser keeps it, goes to the editor). The frame (`…/page`) renders the saved draft through `EntryPage` with its own view and layout, its blocks' drafts too (`Content.IsPreview`), static, in the page's language (no domain); never cached, `noindex`; Content's users only (`c17-c`, `c17-d`). Decisions RV-150–RV-156; ZA-810 (a page took its root-most ancestor's language) found and fixed. E2E `PreviewTests` (5, axe on the bar in both themes), Core `ContentPreviewTests` | The workspace lane's Save and preview (R3.6): open `ContentPreview.WindowName(id)` on the click, then point it at `NavigationManager.ToSiteUrl(ContentPreview.Url(id))` after the save (RV-156) | — |
| 1 Dec 2026 | Claude (P3c agent, 3 routing agents) | P3 / R3.2 | `8c2062b2`…`ebb7e146` and the docs commit after. On `ui-p3c`, not pushed | The one toast helper: `AdminToast` (extension methods on `NotificationService`) and `AdminToastHost` in `SectionLayout` in place of `RadzenNotification`, as `s12-a`, `s12-e`, `s12-f`: bottom right above a footer, bottom centre at ≤768, the newest nearest the corner; success and info close after 6 s and hold while hovered or focused, warning and error stay; every `NotificationService` message shown this way (RV-120, RV-121). Every call outside the content workspace routed; no toast for a refusal the form shows (RV-122). Live regions (RV-123); new token `z-toast` (RV-124). ZA-780 and ZA-782 fixed; ZA-781 (toast wording) and ZA-783 open. bUnit `ToastHelperTests` (21), E2E `ContentWorkspaceTests.Save_shows_success_toast`; Components 925 passed, 2 skipped; five full E2E runs clean (155 passed, 32 gated skipped); release build 0 warnings | The workspace lane routes the calls left in `ContentEditor.razor`, `EditContent.razor` and `ContentVersions.razor` (wave 2; R3.8 the content page's "Not saved"); a copy task for ZA-781 | — |
| 1 Dec 2026 | Claude (P3e agent) | P3 / R3.4 (rest), R3.6 (in part), R3.7, R3.9, R3.21 | `a428cd50` (R3.4), `53c574ee` (R3.9), `947f194f` (R3.6, R3.7, R3.21, ZA-820…822), then the docs commit. On `ui-p3e`, not pushed | Loading as `c02-b` (the band with Back, the rest skeleton on `AdminLoadRegion`'s timing through its new `SkeletonChanged`; only the cards are the form now) and not found in place as `c02-c` (new shared `AdminPageState`). The footer as `03`/`02d`/`c02-a`: breadcrumb with a CSS ellipsis, "Ctrl S to save", Save and Save and publish as `AdminStateButton`s, the ▾ (our own menu opening upward, top-end; only Clear changes with a draft and Unpublish when published). Ctrl S in every page workspace through `AdminFooterActions`. "Discard unsaved changes?" on our confirm for every guard. RV-160–RV-166; ZA-820–ZA-822 fixed with tests. Compared 1440 and 390, light and dark: the footer and menu with `03`, `02d`, `c02-a`, `c02-d`; loading with `c02-b`; not found with `c02-c` | The next wave: Save and preview (R3.12) before Save in `ContentEditor.PageFooter`; Publish with descendants (R3.13) as the first `PublishMenuItems` entry; the parent-not-published refusal (`ui-p3j`), then un-skip `ContentWorkspaceTests.Publish_under_unpublished_parent_is_refused`; R3.6 to *Done* then | — |
| 1 Dec 2026 | Claude (P3i agent) | P3 / R3.22, R3.16 C14 and C15, ZA-783 | `dc3ce77e`…`01540764` and the docs commit after them, on `ui-p3i`. Not pushed | The recycle bin link at the foot of the Content and Media sidebars with its count (`RecycleBinLink`), current on the bin's page and a binned item's; the bin pages `/admin/content/recyclebin` and `/admin/media/recyclebin` (`RecycleBinList`): the title only, Empty recycle bin (light red) while the bin has items, the plugins' items for the bin root in Actions, Name and Last updated, 50 a page with Radzen's pager, an item's pages in its row, a list at 390, each row's "…" the bin's `ITreeContextMenu` items by tree alias; the empty bin's help line. Our confirm for Delete (C15, "Delete '{0}'?") and Empty recycle bin; the recycled-item notice and Restore to a chosen place (C14, `p08-a`, `p08-b`). The two bin trees `[Obsolete]`. Decisions RV-200–RV-207; ZA-870 (AdminBox cards had no edge) found and fixed, ZA-783 fixed, ZA-871 (the D94 guard fails on `ContentEditor.razor`) recorded. Screenshots from the E2E site compared with `p08-g`, `p08-l`, `p08-o`, `p08-n`, `p08-h`, `p08-b`, `p08-a`, `p08-d` (1440) and `p08-j`, `p08-i`, `p08-f` (390), light and dark: they match but for the sample data; the row menu opens under its button's end. Tests: E2E `RecycleBinPageTests` (5), `ContentRestoreFlowTests` (2), `TreeTests` (axe on the page, its menu, the notice and the panel) | The content workspace lane: a binned page's Back to the bin's page ("Back to Recycle bin", `Urls.AdminContentRecycleBin`); the editors' read-only values as text (R3.17); K07 with the media workspace (P6) | ZA-871 is the workspace lane's |
| 1 Dec 2026 | Claude (P3n agent) | P3 / R3.8, R3.6 (rest), R3.12 (button), R3.13 (dialog) | `9079fc6b`, `4fcb33e3`, `eafef8f0`, `0b8f618c`, `4dfa1685` (review fixes), with the docs commit `5e02808a`. On `ui-p3n`, not pushed | R3.8 as `03-workspace-content-validation`: the summary lists each problem as its field's label linked to the field (its tab shown first), one title per action, the focus on the first field in error, no toast (RV-226); the workspace's toasts through `AdminToast` (RV-229). R3.6: the parent refusal is the "Not saved" toast, no summary (RV-225); its E2E un-skipped. R3.12 as `c17-a`, `c17-e`: Save and preview, first in the footer, its tooltip, Ctrl Shift P, the tab opened on the click (RV-228). R3.13 as `c19-a`…`c19-f`: our confirm extended to stay open (`RunAsync`, progress, result; tokens `size-dialog-wide`, `size-dialog-summary`) (RV-227). ZA-900, ZA-901 fixed; ZA-902 open. Compared at 1440 and 390, light and dark, with `03`-validation, `c17-a`, `c17-e`, `c19-a`, `c19-b`, `c19-c`, `c19-d`, `c19-e`, `c19-f` | The lead merges `ui-p3n` (shared with `ui-p3m` in `ContentEditor.razor`: the Info view untouched); ZA-902 (Unpublish) | — |
| 1 Dec 2026 | Claude (P3f agent) | P3 / R3.16 | `399665de`…, the docs commit after them, on `ui-p3f`. Not pushed | The content flows as side panels: Create (`CreateContentPanel`, skipped with one type; the new page's editor at `?contentType=`), Copy and Move on one place picker whose refused places are greyed out (`ContentTree.Selectable`, `aria-disabled`; Move's The top level too), Sort children (one card; "There are no children"), Public access (checkboxes; the page above that sets it), Culture and hostnames (one title, rows on columns, our confirm), the list view (band, Filter by name, a pager, the stacked list at 390, the row's "…"). Copy, Move, Public access and Create on every saved page (RV-170). Decisions RV-170–RV-177; ZA-840 (no card had its hairline), ZA-843 and ZA-844 (a copied root page stayed a root page) fixed, ZA-841 in part, ZA-842 and ZA-845 open. The review's fixes: one list load wins, Show more once at a time, Copy's top level, Create checks its type. E2E `ContentFlowsTests` 10 passed; the last full run: Components 938 passed (2 skipped), Core 2036 passed (480 skipped, no SQL Server given) and 1 failed (ZA-841's last line, `ui-p3e`'s), E2E 173 passed (33 skipped) and 1 failed (`ZA718_ctrl_bracket…`, ZA-845: passes alone, twice); release build 0 warnings. Compared 1440 and 390, light and dark, with `c08-a`, `c10-a`, `c10-c`, `c10-d`, `c10-f`, `c10-g`, `c11-a`, `c11-b`, `c12-a`, `s09-a`, `s09-d`: the panels match but for the sample's data; the differences left are the dropdown's arrow (the theme's, not this part's) and the wider verb buttons (`AdminStateButton` keeps the busy face's width) | Restore (C14) and Delete permanently (C15) with the bin pages (`ui-p3i`); the lead sets R3.16 Done at merge; ZA-841's last line goes with `ui-p3e`'s footer | ZA-842 (a Core rule) |
| 2 Dec 2026 | Claude (P3o agent) | P3 / ZA-902 (R3.6's ▾ Unpublish, R2.7's tree Unpublish) | `2a81e068`, with the docs commit `49f2257b`. On `ui-p3o`, not pushed | Unpublish takes the stored page off the site, as Umbraco's: the new `IContentPublishingService.UnpublishContentAsync` changes the row's published state alone with its audit row ("… Unpublished …"), no field validation, no values saved, a saved draft stays a draft, no version, the save hooks run (RV-235). The tree's Unpublish and the footer ▾'s both call it through `ContentPublishing.UnpublishAsync` after the Content section check; the editor keeps its unsaved edits on top, still unsaved, and shows "Not published" (`ContentEditor.razor`: `SaveKind.Unpublish` gone, a new `UnpublishAsync`). Tests: Core `ContentUnpublishTests` (4, on SQLite, PostgreSQL and SQL Server), E2E `ContentWorkspaceTests.ZA902_an_edited_invalid_page_unpublishes_and_keeps_its_edits_unsaved` and `TreeActionsTests.ZA902_unpublish_from_tree_takes_a_stored_page_with_an_empty_required_field_off_the_site` (all failed before); `ContentWorkspaceTests`, `TreeActionsTests`, `PublishTests`, `ContentActionsMenuTests` 51 passed; Components 940 passed, 2 skipped (ZA-472) | The lead merges `ui-p3o` | None |
| 1 Dec 2026 | Claude (P3m agent, one subagent for RV-94) | P3 / R3.10, R3.11, R3.20, RV-94 | `2a9f4c53` (Info, the comparison, AdminBox's card, ZA-890), `9cf20eff` (Your account, ZA-891), `722c7069` (review fixes), then the docs commit. On `ui-p3m`, not pushed | The Info view as `04`, `c06-a`, `c06-b` (`ContentInfoView`): Links (the page's addresses, Copy link; the redirects to it with Edit and Delete), the version history (pages of 10, Current, Compare and Restore in a row's "…"), General (Status, Created … by, Last updated … by, the type, Template, ID with Copy ID) and the Page card; the comparison as `c07-a`…`d` in the side panel, Restore saving and never publishing. `AdminBox` with `Body` is the one surface's card; Your account moved onto it and `EditorRow` (RV-94); every card has its 1px edge (ZA-891); the empty summary's extra step over the workspace's first card is gone (ZA-890). RV-215–RV-224. 1440 and 390 compared in both themes with `04`, `c06-a`, `c06-b`, `c07-a`, `c07-b`, `c07-d`, `a08-b`, `a08-e` | The lead merges `ui-p3m`; in `ContentEditor.razor` only the Info view's place (`<div hidden="@(!_showInfo)">@InfoView</div>`) and the `InfoView` fragment changed | — |
| 2 Dec 2026 | Claude (P3p agent) | P3 / R3.16 (ZA-842), the E2E harness (ZA-845) | `febb8737`, `0a0a2544`, `603d1744`, with the docs commit after them, on `ui-p3p`. Not pushed | ZA-842: the content service refuses a move or copy to a place that doesn't take the page's type, for every caller (the bin's restore to another place too), its reason naming the page and the place as the error toast's text (`c10-e`); one rule with the picker, `ContentType.AllowsChildContentType` (RV-240, Umbraco's `TryGetAndValidateParentIdAsync`). ZA-845: `ZA718_ctrl_bracket…` waits for the account menu to open before choosing Your account, and reads through `Expect` waits. ZA-915 (a new page isn't checked), ZA-916 (Restore to another place doesn't grey out refusing places) and ZA-917 (a preview test failed once in a full run) recorded, open. Tests: release build 0 warnings; `ContentPlaceTests` 12 passed on each of SQLite, PostgreSQL and SQL Server, `ContentIntegrityTests` with `ContentRestorePlaceTests` 39 on each; `ZauberTextResourceTests` and `PublicApiTests` 16 passed; Components 941 passed (2 skipped, ZA-472); `MobileShellTests` ten times in a row, 6 of 6 each; the full E2E suite twice: 198 passed, 32 skipped, 1 failed (`PreviewTests.Preview_shows_saved_draft_not_published`, ZA-917, which passes alone), then 199 passed, 32 skipped, 0 failed; `ContentFlowsTests` 11 passed. Compared the refusal's toast with `c10-e` (the E2E test reads it): the title Error, the reason as its one sentence | The lead merges `ui-p3p`; ZA-916 with the bin's restore panel (C14); ZA-915, a Core task, after its callers are checked | — |
| 2 Dec 2026 | Claude (P3g agent, 4 helper agents) | P3 / R3.17 (E01–E06), R3.19 | `f15cb2ca`…`61bc593c` and the docs commit after, on `ui-p3g`, not pushed | **E01–E06 and the content picker panel are built** as `editors/e01`–`e06`, `e04-b`–`e04-d`: each editor's default, focus, error and read-only state (read-only as text; an editor draws its own error edge, RV-180); the counter "46 / 70"; the numeric stepper; chips; the colour's hex; the one picked-item card `PickedItemCard` with `PickedItemList` and the dashed `PickerAddButton` (RV-182) for the content and media pickers; the media tree panel as `e05-i`; the cropper's crops beside the image; the content picker panel with search, several chosen and greyed-out types (RV-183). A required switch must be on (RV-181). ZA-850–ZA-856 fixed. Compared at 1440 and 390, light and dark, with `e01-a`, `e02-a`, `e04-b`, `e05-i`, `e06-a`: the stepper, the chips, the stars, the card's address and the media tabs were fixed to match | R3.17 is Done when `ui-p3h`'s E07–E14 merge; the block list (P4) takes `PickedItemCard` | The checkbox list's visible "Select all" isn't built (RV-186, a Radzen limit); `ZauberTextResourceTests.D94_the_converted_folders_keep_no_hard_coded_text` fails on the base for `ContentEditor.razor` (not this lane's) |
| 2 Dec 2026 | Claude (lead's merge agent) | P3 / P3g's merge (R3.17 E01–E06, R3.19) | `7c7b6c7d`…`0c24196c` (P3g's 14 commits, cherry-picked), `11501817` and this docs commit, on `rework-2026`. Not pushed | P3g merged. `ContentTree`'s two "can't be chosen" rules are one: P3f's `Selectable` (greyed out, row `aria-disabled`, now also said ", can't be chosen"); P3g's `Choosable` folded into it, its `Chosen` tick kept; the picker panel passes `CanToggle` so a pick no longer allowed can be unchosen. The Info view's dashed Add (RV-224) is `PickerAddButton`; P3g's read-only checklist is `zauber-ro-lines` (P3f owns `zauber-ro-list`). Release build 0 warnings; Components 1025 passed, 2 skipped; `ZauberTextResourceTests`/`PublicApiTests` 16 passed; E2E (the eight classes touching the merge) 56 passed. R3.19 Done, R3.17 In progress | `ui-p3h` (E07–E14) merges next: its editor CSS goes after P3g's E05–E06 block, and its rich text Insert link card moves onto `PickedItemCard`; `ui-p3q` keeps `Selectable` | — |
| 2 Dec 2026 | Claude (P3q agent) | P3 / R3.22's rest, ZA-915, ZA-916, ZA-917, ZA-920 | `8a0afefb` (ZA-915), `ce30a66f` (ZA-920), `d542cec9` (R3.22), `77133f85` (ZA-916), `8881c5f5` (ZA-917), `032e4a06` (review: Back after Restore), with the docs commit after them, on `ui-p3q`. Not pushed | R3.22 **Done**: a binned page opens read-only in the content workspace as `p08-a` (Back to the bin's page, "Back to Recycle bin"; no status badge; name and values through `IsReadOnly`, each editor's read-only state; the view bar, Actions and notice; no footer, `.no-foot`; RV-247); K07 is R6.3's. ZA-915: the content service refuses a new page where its type isn't allowed, the move's rule and messages (RV-246; callers checked, two E2E setups and one Core test adjusted). ZA-916: Restore to another place greys out the pages that refuse the page, with the line that says why (RV-245). ZA-917: the preview test waits for the frame's page and the settled layout. Triage of "an unpublished page's Restore adds no history version": a bug, ZA-920, fixed (RV-248: every save writes a version, so the restore does). ZA-921 (a new page or a move under a binned page, Umbraco's `InTrash`) found, open. Tests: release build 0 warnings; Core content classes on SQLite, PostgreSQL and SQL Server 776 passed; `ZauberTextResourceTests`, `PublicApiTests` 18 passed; Components 947 passed (2 skipped); full E2E 209 passed, 33 skipped (gated snapshots), 0 failed; `PreviewTests` ten runs in a row, 7 of 7 each; the bin and flow classes again after the review, 20 passed | The lead merges `ui-p3q`; ZA-921 (a Core task); the picked items' read-only cards come with R3.17's picker editors | — |
| 1 Dec 2026 | Claude (P3h lead; E11–E14 and E09 agents) | P3 / R3.17 (E07–E14), R3.18 | `fea38c97`…`4fef79b3` and the docs commit after them, on `ui-p3h`. Not pushed | **R3.18 done:** the Radzen editor's tools in the site's groups with the text style first, one frame with the ring and the danger edge, read-only the sanitised HTML as text; Insert link (Content and Manual, the chosen page as a card, Add or Update) and Insert image (`InsertMediaPanel`: the media tree and Close). **R3.17, E07–E14:** TinyMCE, the ZauberCMS editor and the code editor follow the admin's theme and its switch, read-only as text; navigation as `e09-*` (Delete asks first); the link panel's "Switch to Content?" (our confirm); List and Dictionary with refused entries said under their box; the API key, map and SEO warning alerts; the icon picker as one button; the note on the tones. The For-Lee items decided (RV-196–RV-198). Decisions RV-190–RV-199; ZA-654 fixed; ZA-860…ZA-867 and ZA-869 found and fixed; ZA-868 open. Tests: release build 0 warnings; Components 1051 passed, 2 skipped; Core `PublicApiTests` and `ZauberTextResourceTests` 15 of 16 (the `ContentEditor.razor` D94 failure is the workspace lane's); E2E 210 tests, 177 passed, 33 skipped (the gated snapshot screens and the ZA-472 test), 0 failed (at `4fef79b3`). Compared 1440 and 390, light and dark, with `e07-a`…`d`, `e08-a`, `e09-*`, `e10-a`, `e10-b`, `e11-*`…`e14-*` (screenshots in `C:/Projects/ZauberCMS-artifacts/p3h/`): they match but for the ZauberCMS editor's text size (the package's 16px, `e08-a` draws 15) and the map (not loaded without a key, by RV-196) | The lead merges; the link panel's chosen page and the navigation's dashed Add move onto `ui-p3g`'s picked-item card and `PickerAddButton`; ZA-868 | — |
| 2 Dec 2026 | Claude (lead's merge agent) | P3 / P3h's merge (R3.17 E07–E14, R3.18) | `6f853be5`…`434b66bd` (P3h's 26 commits, cherry-picked), `9476a0eb`, `b6a1e647`, `a220b65d`, `69264371` and this docs commit, on `rework-2026`. Not pushed | P3h merged. P3h's editor CSS is one block after P3g's E05–E06, on rework-2026's `.zauber-ro`, `.multi`, chips and editor states (its own `.zauber-ro.rte` and `.code` kept; its `.zauber-sort-name` scoped to its Sort box). The link panel's chosen page is `PickedItemCard` and the navigation editor's Add is `PickerAddButton` (with `FocusAsync`); one `EditorHost` serves both lanes' bUnit state tests; `EditorTestPage` allows its type under Legal (ZA-915); `general_sort` kept for Sort children. `PropertyEditorsE08E14Tests` stays its own class. Release build 0 warnings; Components 1141 (1139 passed, 2 skipped); `ZauberTextResourceTests`/`PublicApiTests` 16 passed; the whole E2E project 259 (226 passed, 33 skipped: the gated snapshots and ZA-472), 0 failed. R3.17 and R3.18 Done. Logged from P3h's report: ZA-940, ZA-941, ZA-942 (open, with ZA-868) | R3.17's follow-up: ZA-868, ZA-940–ZA-942 | — |
| 2 Dec 2026 | Claude (P3r agent) | P3 / ZA-921 (a Core task after R3.22) | `00fa6ed3`, with the docs commit after it, on `ui-p3r`. Not pushed | ZA-921: the content service refuses a new page (not a block), a move and a copy (in place too) under a page in the recycle bin, for every caller, with `content_placeRefusedParentInBin` ("{page} can't go under {place}, because {place} is in the recycle bin: restore it first"); nothing is saved. One rule with the type rule in `ContentPlaceRules`, asked first, as Umbraco's `TryGetAndValidateParentIdAsync` (`InTrash`; RV-250). The bin's restore in place keeps "Restore the parent page first"; restore elsewhere and permanent delete unchanged. No admin screen changes (the pickers list live pages; a binned page is read-only). Tests: release build 0 warnings; Core content classes on SQLite, PostgreSQL and SQL Server 734 passed (`ContentPlaceTests` 21 a provider, the three ZA-921 refusals failing before the fix); `ZauberTextResourceTests`, `PublicApiTests` 16 passed; E2E `ContentFlowsTests`, `ContentRestoreFlowTests`, `RecycleBinPageTests` 20 passed | The lead merges `ui-p3r` | — |
| 2 Dec 2026 | Claude (P3v agent) | P3 / the P3 review's editor fixes (ZA-985, ZA-986, ZA-989, ZA-990, ZA-992, ZA-993) | `933d2a44`, `b37bbb17`, `faeb727e`, `ef901dc2`, `a3b92ba9`, `38012c51`, `f1f2d455`, with the docs commit after them, on `ui-p3v`. Not pushed | A content picker of one's tree follows a choice made in the search (ZA-990). A read-only navigation item shows "Open in new window" as On or Off text (ZA-992, §6.2). A folder clicked in the media panel opens and sets the upload's folder; a Media Picker picks one only when its settings tick Folder (ZA-993, RV-276). The version history's avatars keep each person's tone in both themes: the list view's avatar rule scoped to `.zauber-list-who`, and dark rules for the positive and warning tones (ZA-985). "N of M things" sentences are plural forms with the total as the count, `{1} of {0} pages` (ZA-986, RV-275; three keys replaced, a release note), and the localisation guard refuses the bare shape. Two E2E checks made sound (ZA-989): a version count for E11's Enter, an `Expect` after a round trip for ZA902's toast, each checked against a mutation | The lead merges `ui-p3v` into `rework-2026` (`ContentEditor.razor`: one line, the progress value's `L.Plural`) | None |
| 2 Dec 2026 | Claude (P3t agent) | P3 review's fixes / ZA-960–ZA-963 (Core and the preview, no new screen) | `421e14c2`, `c57c7d7c`, `610dece5`, `de9ca58d`, with the docs commit after them, on `ui-p3t`. Not pushed | ZA-960: a page is served only when every page above it is published and not in the recycle bin, as Umbraco's published cache (RV-265): the URL lookup, an internal redirect's target, a content finder's page, the sitemap and the content picker helpers; unpublishing a page takes the pages under it off the site until it is published again (release note). ZA-961: a block an unpublished page's restore makes again is created by the user who restores. ZA-962: a type alias change reads versions a batch at a time as their id and the snapshot it rewrites, and writes that column alone (RV-266). ZA-963: the preview doesn't ask the page's member roles (RV-267). Tests: release build 0 warnings; Core 2659 passed on SQLite, PostgreSQL and SQL Server (0 skipped, 0 failed); Components 1139 passed, 2 skipped (ZA-472); E2E PreviewTests, SmokeTests, PublishTests, ContentWorkspaceTests, TreeActionsTests, ContentActionsMenuTests, InfoViewTests 67 passed; template smoke passed. A `git stash` swap with P3u (shared `refs/stash`) was undone; no stash since | Lee's review of P3, with the other fix lanes | None |
| 2 Dec 2026 | Claude (P3s agent, one subagent for ZA-781's sweep) | P3 / R3.17's follow-up (ZA-868, ZA-940–ZA-942), ZA-781 | `aed77fd7` (ZA-940), `ed1c3258` (ZA-941), `694fc44f` (ZA-868), `9873a3c2` (ZA-942), `ff3092b8`, `28e359bc` (ZA-781), with the docs commit after them, on `ui-p3s`. Not pushed | A navigation row that opened its item is no longer left selected (RV-258). A page item stores the page's link, `/about-us`, through `ContentUrl.NavigationItemUrl` (new), at every level and in `NavigationItems()`, an old `about-us` too (RV-255, release note). A required List, Dictionary or component picker left `[]`/`{}` is refused, as Umbraco's mandatory check reads an empty JSON value (RV-257). The SEO row keeps its label above its tabs, Umbraco's label on top; `e13-a` draws none and the build differs there (RV-256; the §6.14 row says so). Toasts: each title says what happened to what, each text one sentence, 37 keys new and 25 removed, and a guard over the calls (RV-259, release note). Tests: release build 0 warnings; Components 1152 (1150 passed, 2 skipped: ZA-472); Core on SQLite: the content classes 340 and `ZauberTextResourceTests`, `PublicApiTests`, `PropertyPatternTests`, `FieldValidationTests`, `PluralTests` 130, all passed; the whole E2E project 259 (226 passed, 33 skipped: the gated snapshot screens and ZA-472), 0 failed | The lead merges `ui-p3s` | — |
| 2 Dec 2026 | Claude (P3u agent) | P3 / the P3 review's ZA-964…ZA-974 and ZA-991 | `96de042e` (recorded), `449f4932`, `98dcdbfb`, `c822b1a9`, `8be7d7ad`, `ae6f0660`, `c8b3cf36`, `f34800ef`, `c908716b`, `ce2b2beb`, `2e89d420`, `5dcca6b9` and the docs commit, on `ui-p3u`. Not pushed | A region that loads again keeps its content while it waits, the skeleton after 300 ms with the region taking the focus first (ZA-964, RV-270: the list view's sort and pager, the bin's pager); the list view's failed Move to recycle bin is logged and said (ZA-965); Empty recycle bin is busy "Emptying…" once confirmed, runs once and gives the lost focus to the bin's region, `p08-n` unchanged (ZA-966, RV-271; `AdminStateButton.BusyOnClick`); Save and preview's keys only on the page, and Ctrl Shift P keeps the field's focus (ZA-967, ZA-968); a focused toast replaced lets the others close (ZA-969); the running confirm's bar alone is busy (ZA-970); a failed content load shows the inline error with Retry (ZA-971, RV-272); JS teardown catches (ZA-972); the history loads once a save (ZA-973); discarded edits go only once Clear changes or a restore worked (ZA-974); a bin row opened during a reload stays open (ZA-991). No screen's design changed. Tests: release build 0 warnings; Components 1161 (1159 passed, 2 skipped: ZA-472); `ZauberTextResourceTests`, `PublicApiTests` 16 passed; the whole E2E project 261 tests at `2e89d420`: 228 passed, 33 skipped (the gated snapshot screens and ZA-472), 0 failed; after the review fix (`5dcca6b9`) the content workspace, footer, preview, flows, bin and restore classes again, 42 passed; each fix's regression test seen failing against the code before it (two guards passed before, said in `.audit/history.md`) | The lead merges `ui-p3u`; `ContentEditor.razor` (load, footer, discard), `RecycleBinList.razor` and `AdminLoadRegion.razor` are the files other lanes may also touch | None. A shared `git stash` swapped files with `ui-p3t` once; both put back, the lead told |
| 2 Dec 2026 | Claude (P3w agent) | P3 / the docs pass (ZA-987, ZA-988; no screen) | `2bbb8bd4` (both recorded), `84ad5ab2` (ZA-987), `011d48c2` (ZA-988), with the docs commit after them, on `ui-p3w`. Not pushed | ZA-987: the content page calls `AdminToast` since R3.8, and the only call left into `NotificationServiceExtensions` is `ShowSaveRefused`, from the two-argument `CanSave`, which the user page's roles save makes on purpose (the roles just chosen are dropped with a refusal): named as the one exception to "no toast for a refusal the form shows" in AdminUI.md, Services.md, §6.7 above and P3c's release note; Services.md "Audit" names the unpublish's `StageAudit` and the version restore's inline row ("Unknown" with no user). ZA-988: the "UI redesign P3w" release notes: `ContentListView` is `IAsyncDisposable` and its `Dispose()` is gone (breaking, v5); the new parameters no note named (`AdminFooterActions.SaveText`/`SaveBusyText`, `MediaPickerItemCrops.PropertyName`, `MultipleMediaUpload.AdditionalAttributes`, `EditContent.ContentTypeId`, the editors' cascading `Host`); the 230 text keys P3 added, by `.resx` file (the 80 removed were all named already); `PublicTypes.txt` at `098d5b05` and `aef188f3`: 42 types added, each in a note, none removed; P3h's notes out of "Open questions for the owner". The duplicates noted in `history.md`: ZA-890 is ZA-900, ZA-891 is ZA-870 and ZA-840. Every P3 row in `ROADMAP.md` is Done, R3.14 and R3.15 struck. Tests: release build 0 warnings; Core `ZauberTextResourceTests` and `PublicApiTests` 17 passed; Components `ToastHelperTests` 21 passed | The lead merges `ui-p3w`; Lee signs P3 off (`ROADMAP.md`'s "Where things stand" still says "P3 is in progress") | — |
| 2 Dec 2026 | Claude (P3x agent) | P3 / the after-P3 comparison with the mock-ups (ZA-1005–ZA-1018, RV-280–RV-286) | `13242edf` (recorded), `59716878`, `e89284b8`, `bfb31f21`, `9194b7d7`, `ccf874df`, `bc9dbb7c`, `7f543a5e`, `7fbf8b3e`, `74338603`, `64b1ab0e`, `b0a3a371`, `d7fb35bc`, `716a3287`, `ab86aa28` (ZA-1005…ZA-1018), `7298084c`, `2bed143f`, `1fb3e586` (RV-281, RV-283, RV-284), `9d88e8bb`, `b39efbdc` (the review's), then the docs commit, on `ui-p3x`. Not pushed | `pairs-p3`'s fourteen defects fixed, each in its own commit with an E2E test (`MockupPairsTests`, every one failing before its fix): destructive menu icons red (Radzen's variables), fields 44px and text areas 128px at 768 and below, Back 4px down, every closed drop-down's grey `expand_more`, the publish menu's 16px icon gap and 248px, notices padded 14px (10px small) with outlined Material icons, the flows' head as a box head, Publish with descendants' title on its lead, the code editor's Monaco themes from the tokens at 4.5:1 in both themes (`contrast.md` 116 pairs), the stepper "−" then "+" at 768 and below, the navigation item's Sort order a 120px stepper, the picker cards' edge, no browser clear button in a search box, one line under the media picker's tabs. Notes decided the Umbraco way: N1 the empty last crumb kept (RV-280); N2 the picker's tree with icons (`MediaTree.Thumbnails`, RV-281); N3 the panel head tile neutral (RV-282); N4 a pressed ZauberCMS editor tool outlined (RV-283); N5 TinyMCE's fallback named by its property, no could-not-load state (RV-284). The fixed pairs: `ZauberCMS-artifacts/pairs-p3/fixed/`. Tests: release build 0 warnings; Components 1188 (1186 passed, 2 skipped: ZA-472); Core `ZauberTextResourceTests` (the toast guard with them) and `PublicApiTests` 17 passed; the whole E2E project at `b39efbdc` 282 tests: 249 passed, 33 skipped (the gated snapshot screens and ZA-472), 0 failed; the gated snapshot suite (`ZAUBER_E2E_SNAPSHOTS=1`) 33 screens passed, axe 0 violations (132 runs) and the keyboard walk clean; the re-shot P3 states axe 0 violations (64 runs, E08 TinyMCE and the code editor included); `contrast.py --check` 116 pairs, 0 failures; `build_tokens.py --check` ok. | Lee reviews the fixed pairs with P3 | — |
| 2 Dec 2026 | Claude (lead; lanes P3a–P3x, four reviewers, two merge agents, a snapshot agent) | P3 / end of phase | `098d5b05`…`83eb459b`. On `rework-2026`, not pushed | **P3 built:** R3.1–R3.22 *Done* (R3.14, R3.15 not in programme), in parallel worktree lanes merged by cherry-pick; the fresh review of the whole phase (ZA-960…ZA-991, ZA-987, ZA-988) and the after-P3 pairs (ZA-1005…ZA-1018) fixed; open findings ZA-472 and ZA-713 only. Full run on `83eb459b` (three providers): 4152 tests, 4117 passed, 35 skipped, 0 failed; release build 0 warnings; axe 0; keyboard walk clean. Sets: `C:/Projects/ZauberCMS-artifacts/after-p3`, `pairs-p3` (README, `fixed/`). Lesson: `git stash` is shared by every worktree (two lanes swapped work once; restored), so lanes never stash | Lee's sign-off of P3 (OL-4); RV-267 to confirm; then P4–P7 | — |
| 2 Dec 2026 | Claude (lead) | P3 sign-off / P4–P7 start | This commit. On `rework-2026`, not pushed | **Lee signed off P3** ("ok continue", L-12) after the P3 summary; RV-267 (the preview does not ask the page's member roles) was the one call put to him with it and stays as built. P4, P5, P6 and P7 start in parallel worktree lanes from this commit (lanes and ranges in `C:/Projects/ZauberCMS-artifacts/p4-p7-checkpoint.md`) | The P4–P7 lanes | — |
| 2 Dec 2026 | Claude (lane p5b) | P5 / R5.4, R5.5, R5.11, R5.14, R5.15 | `3e03ecff`, `69d0f003`, `286d5930`, `a7c823f2` and the docs commit after them, on `ui-p5b`, not pushed | **Built:** the editor picker in groups by `IContentProperty.Category` (a default member, `Common`), search across every group, focused on open, Cancel (`t02-a`, `t02-b`, `t10-b`); every editor settings form on one public pattern, `PropertySettingsForm` (views as header tabs, the summary, the line with the editor's chip and whose settings these are, one card, the footer), the panel titling itself (`SetIcon` added beside `SetSubtitle`); the list Data view as `f10-j`/`f10-j-b` with its two bugs fixed; the Tags settings' "Saved at once" card and a red Remove tag; Validation (Done) and Change alias on the pattern; the Google map at London's `-0.1278`; the RTE Images row back. ZA-1075 fixed (a list box's filter box a 44px target at 768 and below); RV-320–RV-328. **Tests:** release build 0 warnings; Components 1195 (1193 passed, 2 skipped); Core `PublicApiTests` and `ZauberTextResourceTests` 17 passed; E2E `PropertySettings.*` (picker, 20 settings cases, keyboard pass, axe on 23 screens at 1440 light and dark and 390: 0 violations) with `SidePanelTests`, `ContentTypeReorderTests`, `UnsavedChangesTests`, `WorkspaceKeysTests`, `ContentWorkspaceFooterTests`, `PropertyEditorsE08E14Tests`: 80, 79 passed, 1 skipped (the gated shots); after the last change `PropertySettings.*` and `SidePanelTests` again: 69, 68 passed, 1 skipped. Shots (66, the gated `PropertySettingsShots`): `C:/Projects/ZauberCMS-artifacts/after-p4p7/p5b`. | At the merge: the type editor (lane p5a) and the role editor (p7c) pass `OwnerName` to `ContentTypePropertySettingsEditor` for "on <type>"; lane p4a's block list settings wrap their rows in `PropertySettingsForm` (OnSave, Validation) and drop their own form and footer; lane p5a's `TypeEditorTests` and this lane's (namespace `PropertySettings`) can be one class | — |
| 2 Dec 2026 | Claude (lane p7b) | P7 / R7.5, the SEO pages (H07–H09, C16, E13) | `18a545b4`, `c9bf4ecc`, `d012939b`, `b17f8b16`, `10c9d45e`, `43ba7d23`, with the docs commit after them, on `ui-p7b`. Not pushed | R7.5 **Done**: the SEO checker as `p23-*`, `p26-a` and `p26-b` (one `SeoChecker` laid out by the new public `SeoCheckerLayout`: the address as a labelled row, Run busy with Stop, Umbraco's health-check rows with a skeleton row, the field error and the danger notice; the panel runs as it opens and its checks get the stored page); redirects as `p24-*` (the shared list with one From URL filter, sortable columns, a row "…" with Delete on our confirm, the focus to the next row; the panel's required From and To in monospace, a loop refused under To URL); sitemaps as `p25-*` (Name, Website root, File; the panel naming the file as it is typed, the localhost warning under Domain, Save waiting with its reason). ZA-1180–ZA-1183 found and fixed with their tests; RV-390–RV-398. Tests: release build 0 warnings; Components 1198 (1196 passed, 2 skipped: ZA-472); Core on SQLite, PostgreSQL and SQL Server 2686 (2682 passed; 4 SQL Server tests failed creating their database, "Could not obtain exclusive lock on database 'model'" while other lanes ran theirs, and passed when run again, 12 of 12 on the three providers); `ZauberTextResourceTests`, `PublicApiTests`, `WordCountCheckTests` 21 passed; the whole E2E project 290 tests: 257 passed, 33 skipped (the gated snapshot screens and ZA-472), 0 failed, `SeoTests` 8 of 8 with axe 0 violations on every SEO screen and panel (1440 and 390) and the keyboard flows (delete by keyboard, the checker run by keyboard, a panel's focus returned). Screens: `C:/Projects/ZauberCMS-artifacts/after-p4p7/p7b/` (README) | The lead merges `ui-p7b` (shared: `ContentInfoView.razor`, `ListDeleteAndOpenTests`, `ZauberTextResourceTests` NotText, `PublicTypes.txt`, `AdminUI.md`, ROADMAP, this log, `Docs/Roadmap.md`, `.audit/history.md`) | None |
| 2 Dec 2026 | Claude (lane p7c) | P7 / R7.6–R7.8 | `e4871987`…(this commit), on `ui-p7c`, not pushed | **R7.6–R7.8 *Done*:** the users list (`UsersList`: the list view's pattern, server paging 50 a page, one filter over username and email, the stacked list at 390), the user page (`UserEditor` on the one editor surface: band, role tabs with Account first, Update roles, `ChangePasswordContextMenu` in Actions, no Delete on yourself, the admin language only for a user who opens the admin, not found and no access in place) and the role page (`RoleEditor`: Sections the first tab, the tab tools in the tab row, "Add a tab first"). Core: user search over email too, a stable order. Every page's Actions menu drawn as a tree's (RV-353). Decisions RV-350–RV-356; ZA-1120–ZA-1123 fixed. Tests: Core 2685 (3 DBs) passed; Components 1194 (2 skipped, ZA-472); E2E (whole project) 294: 261 passed, 33 skipped, 0 failed; axe 0 on every Users screen; keyboard pass (`UsersKeyboardTests`). Screens: `C:/Projects/ZauberCMS-artifacts/after-p4p7/p7c` (50 shots, README) | Lead merges; p5a/p5b restyle `PropertyEditor` (the role page's property rows) | Shared files: `EntityActionsMenu.razor`, `zauber-components.css` (one block at the end; `.zauber-ws-tools` and `.zauber-ws-sub`/`.zauber-ws-meta` may also come from p5a), `ContentActionsMenuTests`, `DataGridKeyboardTests`, `SidePanelTests`, `AccountMenuTests`, resx guards, `PublicTypes.txt` |
| 2 Dec 2026 | Claude (P7a agent) | P7 / R7.1–R7.4: Global settings, languages, dictionary, audit log (ZA-1105, RV-340–RV-344) | `d360ec4d` (R7.1, ZA-1105), `5950358d` (R7.2–R7.4), `35feef56` (self-review), then the docs commit, on `ui-p7a`. Not pushed | Global settings on the one editor surface: the header band with its General, Media and Identity tabs, a card per tab, the footer's breadcrumb, Ctrl S and Save ("Saved"); API keys as the E11 key/value grid; the numbers with their units; `ListEditor.Placeholder` (additive) with each list's example; the IP warning from the request's own address (`App` → `Routes.RemoteAddress` → the cascading `"ZauberRemoteAddress"`; RV-340). Languages, Dictionary and the audit log on the list pattern: the header band, one server-side toolbar filter (`SettingsFilters`), the list's table and stacked rows, a row "…" (`SettingsRowMenu`, the focus to the next row's "…" after a delete), the empty and no-match states, the pager; the language refusal as `AdminConfirmOptions.Alert` (additive; RV-341; `types/t11-a` can use it); the Create/Edit language and dictionary item panels as drawn; audit dates as `AdminDateText` (RV-344). ZA-1105: a list editor's and the API keys' new boxes kept the value just added (fixed, tested failing before). ZA-801 was already fixed (P3l). Tests: release build 0 warnings; Components (bUnit) 1194: 1192 passed, 2 skipped (ZA-472); the whole Core suite on SQLite, PostgreSQL (Docker) and SQL Server (MORPHEUS), 2682 tests: 2675 passed, 7 SQL Server tests failed to create their database ("Could not obtain exclusive lock on database 'model'": the shared server busy with the other lanes), and their seven classes run again on SQL Server passed, 74 of 74; the whole E2E project at `5950358d`, 286 tests: 253 passed, 33 skipped (the gated snapshot screens and ZA-472), 0 failed; after `35feef56` the Settings E2E classes (`GlobalSettingsTests`, `LanguagesTests`, `DictionaryTests`, `AuditLogTests`) 7 of 7; the gated snapshot suite (`ZAUBER_E2E_SNAPSHOTS=1`, into `C:/Projects/ZauberCMS-artifacts/after-p4p7/p7a-snapshots`) 33 screens passed, axe 0 violations on every screen in both themes at 390 and 1440 (H02–H05 included), the keyboard walk with no stop without a focus indicator; axe 0 on every state the Settings E2E tests open (panels, menus, dialogs, 390). Leftovers: none; the dictionary's and audit log's empty states and the dictionary's pager are not drawn (RV-343, RV-344); the lane-local screenshot class is not committed | The lead merges `ui-p7a`. Shared files touched: `ListEditor.razor`, `AdminConfirm.razor`, `AdminConfirmOptions.cs`, `App.razor`, `Routes.razor`, `Shared.resx`, `General.resx`, Core `Languages.resx`, `Screens.cs`, `DataGridKeyboardTests.cs`, `ListDeleteAndOpenTests.cs`, `LanguageDeleteTests.cs` | — |
| 2 Dec 2026 | Claude (lane p5a) | P5 / R5.1, R5.2, R5.3, R5.17, R5.19 | `365ded26`…`544dc250` on `ui-p5a`, not pushed (the lead merges) | **The content type workspace:** the type page is the content workspace (band with icon, name, alias lock, description, views, Actions; tabs with their tools; one card per tab; the views as cards; Details with Last updated by; footer breadcrumb); the Design view's rows are `PropertyEditor` on the shared row; Add tab, Edit tab (Delete tab at the footer's start), Move to another tab; Reorder as two cards; deletes and a composition taken off ask first with RB.5's count; Is element type read only while in use (and refused by the service); the type's validation messages named and under their fields. Tests: release build 0 warnings; Core on SQLite, PostgreSQL and SQL Server 2697 passed, 0 failed (before the review fixes; the Core files changed after it, `SlugHelper`, pass in `SlugHelperTests` 14 and `TypeValidationMessageTests` 4); Components 1191 passed, 2 skipped (ZA-472); the whole E2E 299: 265 passed, 34 skipped (the gated snapshot suite and a dev helper), 0 failed, among them `TypeEditorTests` 16 (axe 0 violations on Design, a confirm, Edit tab, Reorder, Settings, light, dark and 390). ZA-1060…ZA-1066 found and fixed (`.audit/history.md`); RV-310…RV-313. After shots: `C:/Projects/ZauberCMS-artifacts/after-p4p7/p5a` (README) | R5.4–R5.7, R5.12–R5.14, R5.16, R5.18 (p5b and the later P5 lane); the role page should pass `ChangeTab` its property and role names and the property's tab (p7c) | Enter in the unlocked alias box does not save (Ctrl S and Save do, locking it first); not looked into. The Radzen tabs' `aria-controls` points at their own empty panels, as on the content workspace |
| 2 Dec 2026 | Claude (lane p5c) | P5 / R5.13, R5.16 (in part), R5.18 | `f411fa25`, `bf135a5f`, `d05567e0`, `17ea0fbb`, `c5a4369a`, `93ec6b20`, `4437366a` (ZA-1151), `91badbe3`, `45996075` and the docs commit after them, on `ui-p5c` (rebased onto `rework-2026` at `af009fbf` to use P7a's `AdminConfirmOptions.Alert`), not pushed | **Built:** a type's, folder's or composition's delete says what holds it back before any red confirm, in the short alert with Close only (`t11-a`, `t32-a`…`t32-d`; `ContentTypeUsage.BlockPages`), only an unused item getting the red confirm (`t11-b`); the service's composition refusal names the types; the Move panel lists folders only, a folder's own subtree greyed out (`t31-a`; `ContentTypeTree.FoldersOnly`, `Selectable`); Export on every type's "…" downloads `{alias}.json`, Import… on each Structure caption opens the import panel (`t36-a`…`t36-g`); an import refuses an existing alias unless `ImportContentTypeParameters.UpdateExisting` (release note). ZA-1150 (a non-JSON file threw out of the import) and ZA-1151 (a merge left a 768px block of `zauber-components.css` open, so the Users pages' rules applied at 768px and below only) fixed with their tests; RV-370–RV-375. **Tests:** release build 0 warnings; Core on SQLite, PostgreSQL and SQL Server 2704 passed, 0 skipped, 0 failed; Components 1218 (1216 passed, 2 skipped: ZA-472); `PublicApiTests`, `ZauberTextResourceTests` 17 passed; E2E `TypeFlowsTests` 8 passed (axe 0 on every state at 1440 and 390, the keyboard pass `Type_flows_by_keyboard`); the whole E2E project 362: 326 passed, 35 skipped (the gated shots and ZA-472), 1 failed: `LanguagesTests` (P7a's), axe reading a confirm's button mid-fade, a different test of the class each run and passing on a rerun while other lanes' E2E runs loaded the machine. Shots: `C:/Projects/ZauberCMS-artifacts/after-p4p7/p5c` (README) | R5.16's property and tab delete confirms (TY-11, `t33-a`, `t33-b`) for the lane that builds the Design view; the lead merges `ui-p5c` | — |
| 2 Dec 2026 | Claude (P6a agent, one review agent) | P6 / R6.1, R6.2, R6.4, R6.6 | `893cfdec` (Core), `ed6af2af`, `828a2943`, `602316b6` (review fixes, ZA-1090) and the docs commit, on `ui-p6a`. Not pushed | **R6.1, R6.2, R6.4, R6.6 Done.** The folder view as `s07-a`/`b`/`c`/`d`/`f`/`h` and `s10-a` (`Folder.razor`; one card `Shared/MediaCard.razor` with the picker, RV-47): the band, Filter by name, the seven orders (Last updated newest first by default, a release note), Grid \| Table kept per user (RV-333), a hundred a page with Show more, the states. Upload on drop (`MultipleMediaUpload`: no staging, the refused list, the queue, the canvas the drop target, the Upload buttons opening the chooser in the click). Create folder, Upload media and Create media side panels everywhere (`MediaPanels`, `CreateMediaFolderPanel`), Move with the item, its subtree and every file greyed (`MediaTree.Selectable`), Move to recycle bin with our confirm. The grid media picker (`MediaTreeWithUpload`), the Image Cropper's too. Core: a file as a parent refused, the provider's reasons, stable media pages. Decisions RV-330–RV-338; ZA-1090 found by the fresh review and fixed. Tests: release build 0 warnings; Core 2708 passed on SQLite, PostgreSQL and SQL Server; Components 1190 passed (2 skipped, ZA-472); E2E `MediaFolderTests`, `MediaUploadTests`, `MediaFlowsTests`, `MediaPickerTests`, `MediaAccessibilityTests` (axe 0 in light, dark and 390; the keyboard route) and the classes that drove the old picker and panels (`TreeActionsTests`, `ImageCropperTests`, `PropertyEditorsTests`, `MockupPairsTests`, `RecycleBinPageTests`, `SidePanelTests`, `DataGridKeyboardTests`, `SmokeTests`) pass; the gated snapshot suite with G02 run. Shots for the pairs: `C:/Projects/ZauberCMS-artifacts/after-p4p7/p6a` (README) | R6.3 starts from this: it moves `/admin/media/createfolder`'s two routes off `UpdateMedia.razor` (not edited here) to a page that redirects with `?panel=createfolder`, which `Folder` and `MediaIndex` open | — |
| 2 Dec 2026 | Claude (lane p4b) | P4 / R4.1, R4.2, R4.5, R4.13, R4.15 | `b50ee5b8`, `2d55c163`, `36161d63`, `fa610d56` and the docs commit, on `ui-p4b` (from `3aedef0e`), not pushed | **The block list's rows:** compact cards (handle, toggle, neutral icon, label over the type's name and description, Unpublished badge, Edit, Settings only with a settings view, ⋮ menu: Edit, Settings, Move up, Move down, Delete…), closed until opened (preview with a skeleton, or the blocks a block holds), Expand all / Collapse all for the session only; "+ Add here" before each row; the dashed 56px slot while dragging; the keyboard's grab mode on the handle, Alt+↑/↓ and Delete; R3.9's delete confirm; "Add block" secondary; public `BlockLimits` and `ContentEditScope.Depth`, the list's depth limit and a save refusal per limit. ZA-1045, ZA-1046 fixed; RV-300–RV-307. A fresh review of the diff found a blur-drop race and stale drag state, fixed in `fa610d56`. Tests: release build 0 warnings; Components 1196 (1194 passed, 2 skipped: ZA-472); Core on three providers 2683 passed, 0 failed, 0 skipped; E2E at `fa610d56` 288 tests: 253 passed, 35 skipped (the gated snapshot screens and ZA-472), 0 failed; the gated snapshot suite with D02 and D04 added: 35 screens at five widths in both themes, axe 0 violations on every one (`after-p4p7/p4b-snapshots`). Shots for the pairs in `C:/Projects/ZauberCMS-artifacts/after-p4p7/p4b` | p4c: R4.3 catalogue and R4.4 panel stack replace what `AddBlockAtAsync` and `OpenBlockAtAsync` open; R4.14 makes an open block's child rows links; at the merge with p4a, Add reads `CreateLabel` (`AddLabel`), the bar takes R4.7's count, and `ReadBlockIds` and `NestedIdsOf` read the new value format (`BlockListValue`) | — |
| 2 Dec 2026 | Claude (P4a agent) | P4 / block list value, settings rows, the list's settings and limits (R4.10a, R4.10b, R4.10c, R4.10e, R4.7; RV-290–RV-293) | `610aeb36` (R4.10a), `b2920c26` (R4.10b, R4.7 Core), `416f79de` (R4.10e), `30749b16` (R4.10c), `7c0f3099` (R4.7 editor), `db9d857c` (review fixes), with this row's commit, on `ui-p4a`. Not pushed | `BlockListValue` reads both formats and writes ids while no block has settings; the reference provider gives each block's settings row, so trees save, draft, version, copy, restore and delete it; a save refuses a list it changes that breaks its minimum, maximum, types or settings types under the list (`ValidationFields.BlockPropertyValue` inside a block), an unchanged list and a version restore only warn (RV-290); `GetBlockItems`/`BlockItem`, opt-in `IContentBlockSettings` on `RenderBlock` and `BlockPreview`; the `f10-b` form with the element-type picker (`ElementTypePickerPanel`, `ContentTypeTree.Selectable`/`Chosen`), min over max refused, Remove asks first; the list's count, minimum, maximum in the editor and the Add label from `CreateLabel`; nested refusals in the page's summary. Tests: release build 0 warnings; Core whole project on SQLite, PostgreSQL and SQL Server 2741 (2721 passed; the 19 SQL Server failures were timeouts under load and passed rerun, 166/166; the text guard's one fixed); my SQL Server classes 47/47; bUnit 1195 (1193 passed, 2 skipped); E2E 285 (252 passed, 33 skipped, 0 failed); axe 0 on `f10-b`, `f10-b-2`, `-3`, `-6` and the full list, light, dark, 390; keyboard pass clean. Shots: `C:/Projects/ZauberCMS-artifacts/after-p4p7/p4a` | The lead merges `ui-p4a` with `ui-p4b` (`BlockListEditorProperty.razor`, `BlockPreview.razor`, `Editors.resx`, `ReadOnlyEditorsAndSortTests` overlap); R4.10d hands `BlockPreview` its settings and creates the rows | The settings-type drop-down takes effect in the editor with R4.10d; the live check of open blocks' lists and the row's "Not allowed" badge go with R4.6 and R4.1 |
| 2 Dec 2026 | Claude (lane p4m) | P4 / the merge of lanes p4b and p4a (R4.7, R4.10c; ZA-1205–ZA-1207; RV-405–RV-407) | `bc1187b2`…`9ee0fa2f` (p4b, cherry-picked), `ad31928f`…`7526869f` (p4a, cherry-picked; its CSS appended whole at the file's end), then `903d1cc1`, `753c58b4`, `740520f5`, `d21fbc2f`, `35c3a6c2`, `b64c1269` and the docs commit, on `ui-p4m` (from `af009fbf`), not pushed | **Merged:** p4b's rows and p4a's value, settings and rules, conflicts by hand in `BlockListEditorProperty.razor` (p4b's markup kept) and `ReadOnlyEditorsAndSortTests` (both asserts), the docs by the merge tools. **Integration:** the count at the start of p4b's bar with Expand all at its end, the count kept at 768 and below (RV-405); `MaxReached` in `CanAdd`; the maximum's line beside the nesting limit's, which wins (RV-406); "At least N" by Add block, which reads `CreateLabel`; the count, minimum and maximum on the list's scoped CSS (p4a's `.zauber-block-*` rules gone); `ReadBlockIds`/`NestedIdsOf` through `BlockListValue` (ZA-1205); R4.7's "Not allowed" row (a danger edge and pill, the reason under the list once per type, none read-only; RV-407); the f10-b form on `PropertySettingsForm`; the sample FAQ preview on `BlockListValue` (ZA-1206; the template's views read no list). The base's `zauber-components.css` keeps its one open rule (fixed on `rework-2026`, not here). **Tests:** release build 0 warnings; bUnit 1237 (1235 passed, 2 skipped; new `BlockListRulesTests` 5); Core 2752 passed on SQLite, SQL Server (MORPHEUS) and PostgreSQL; E2E 362 (326 passed, 36 skipped: the gated snapshot suite, 0 failed), with ZA-1207 (a flaky axe check on the languages page, on the base too) fixed in its test. | The lead merges `ui-p4m` onto `rework-2026`. R4.7's live check of an open block's lists waits for R4.6 | — |
| 2 Dec 2026 | Claude (lane p7f) | P7 / the P7 review's fixes (ZA-1210–ZA-1221, RV-410–RV-415; no new screen) | `db5845b0` (recorded), `92f55aee`, `afdbef4b`, `9e6dd4e3`, `808a45d0`, `b53f49fc`, `28e220ba`, `9d93f029`, `b0ab54ec` and the docs commit, on `ui-p7f` (rebased on `971713d2`). Not pushed | Users: Change password and both Deletes ask the D68 check again at the write (RV-410); Delete only on a role you may delete (RV-411); the users list drops a role no longer at its address and keeps the pages Show more added. Lists: after Show N more an edit, a delete or a change keeps the rows and the focus goes to the next row (`ListPages`, RV-412: the list view, the dictionary, the redirects, a role's users). Sitemaps: a repeated website root reads as the first (RV-413). SEO checker: Run takes the focus when Stop goes with it (`AdminStateButton.FocusAsync`, RV-414). The confirm: an alert reads neither `Danger` nor `RunAsync` (RV-415). Tests: the users' paging test depends on its order by id, a misnamed test, AdminUI.md's lists sentence; `LanguagesTests` waits for the confirm's fade before axe (ZA-1221 = the P4 merge lane's ZA-1207). Each fix with a test failing without it. Release build 0 warnings; bUnit 1254 (1252 passed, 2 skipped: ZA-472); Core provider, API, text and access tests 161 on three providers; E2E whole project 394 (358 passed, 35 skipped: snapshots; `UsersTreeTests.Role_opens…` failed once as the run's first test and passed on three reruns) | The lead merges ZA-1221 with ZA-1207 | — |
| 2 Dec 2026 | Claude (lane p6b, one review agent) | P6 / R6.3, R6.4's last part | `a221fefa` (Core), `dc5e8b77`, `599ddd57`, `dc0cacb9` (review fixes) and the docs commit, on `ui-p6b`. Not pushed | **R6.3 Done; R6.4's routes moved.** The media item is the content workspace's surface (`UpdateMediaForm`, as `media/g05-a`…`g05-g`, `k07-a`, `k07-b`): the band (Back to the folder, the start or the bin; the type's tile; the name box; Details \| Info; Actions, no Create), one Details card (the file's bar with Remove image or Remove file over the Image Cropper's focal point, `FileName` and `FileActions` new on the cropper; an SVG's picture; a file's tile; the single-file drop zone after Remove), Info (`MediaInfoView`: Links, Referenced by ten a page with links by section access, General with Status first in the bin) and the footer Media › folders › item with Save; a folder's item page has Info only (RV-380); binned: values as text, the focal point read-only, no footer. Core names a block's page for a media use (ZA-1166, RV-381). `/admin/media/createfolder[/{parent}]` are `CreateMediaFolder`'s, opening the Create folder panel. Decisions RV-380–RV-385. Tests: release build 0 warnings; Core on SQLite, PostgreSQL and SQL Server (MORPHEUS) 2750 passed, 0 skipped, 0 failed; Components 1233 passed, 2 skipped (ZA-472); E2E the whole suite before the review fixes 404: 367 passed, 36 skipped (gated shots and snapshots), 1 failed (`LanguagesTests.Default_has_no_delete_and_used_language_says_why`, axe on a dialog still animating; passed when run again); after them `MediaItemTests` 10 and `LanguagesTests` 3 passed, and `MediaItemTests`, `MediaFolderTests`, `MediaFlowsTests`, `MediaUploadTests`, `MediaPickerTests`, `MediaAccessibilityTests`, `RecycleBinPageTests`, `ImageCropperTests`, `ConfirmTests`, `TreeActionsTests` 69 passed; axe 0 violations on the item, its Info, the no-file refusal, a file with Actions open and a binned item in light, dark and 390; the keyboard route. Shots: `C:/Projects/ZauberCMS-artifacts/after-p4p7/p6b` (README) | The lead merges; ZA-1165 (a view bar keeps the first Tab, every workspace) is open for a shared fix | ZA-1165 needs one fix across the content, type and media workspaces and the folder's Grid \| Table (a script or a view bar component), outside p6b's files |
| 2 Dec 2026 | Claude (lane p5d) | P5 / R5.6, R5.7, R5.12, R5.16 | `30048e60`, `47bc1fc1`, `b9fdcfeb`, `486c2565`, `6825d074` and the docs commit after them, on `ui-p5d`, not pushed (the lead merges) | **R5.6:** the Structure view's allowed child types are the chips drop-down (T1), each type switch says On or Off (T7), a composition that would clash is off with why (RV-400, RV-403). **R5.12:** a composition's Used by in its header and Settings, the Design view's note, and a type page that takes a composition's save live, keeping its edits (COMP-12; RV-401, RV-404). **R5.7:** new types open with a "Content" tab, a copy's alias follows its name until the first save, Create folder is a side panel (`CreateTypeFolderPanel`, `StructurePanels`; RV-402); the folder Settings bug was already fixed by p5a, tested here. **R5.16:** the property and tab confirms were p5a's; the empty tab's has its test. ZA-1195 (Enter after Unlock) and ZA-1196 (a refused count said "no values") fixed, each with a test seen failing first. No Core change. Tests: release build 0 warnings; the whole E2E 408: 372 passed, 36 skipped (gated), 0 failed (before the review fixes); after them `TypeStructureTests` 6, `TypeFlowsTests` 16, `TypeEditorTests` 19, all passed (axe 0 on the lane's screens at 1440 light and dark and 390); Components 1225 (1223 passed, 2 skipped, ZA-472); Core `PublicApiTests` 9, `ZauberTextResourceTests` 8. After shots: `C:/Projects/ZauberCMS-artifacts/after-p4p7/p5d` (README) | P5 done but for the lead's merge | The new type's icon tile shows the model's default icon (`description`), not `t30-a`'s "add" placeholder (p5a's tile; `ContentType.Icon`'s default is public): left for the lead |
| 2 Dec 2026 | Claude (lane p4c) | P4 / the block catalogue and the block panel stack (R4.3, R4.4, R4.12, R4.14; ZA-1135; RV-360–RV-365) | `f3c47464` (R4.3), `1233681b` (R4.4, R4.12, R4.14, ZA-1135), `ee53447c` (docs), `4144289c` (review fixes, the catalogue's page crumb, shots and axe), with this row's commit, on `ui-p4c` (from `a6820366`). Not pushed | **R4.3:** `ListContentTypes` is the catalogue in its own panel (one card layout, folder groups with "Other" last, search over names and descriptions, the arrows, no match with Clear search, the page's crumb); one allowed type skips it; the block opens on the chosen type, "Add {type}", first field focused (RV-360). **R4.4:** block panels are levels of the shell (`ISidePanelLevel`): the page first in the breadcrumb, the level chip, Back from level 2, no name box, the type's tabs in the header band, Published / "Kept until you save the page" / Cancel / Done; the × is Close all (Stay / Discard changes / Keep changes, RV-361); at 390 "… / parent / current" with the levels' menu (RV-362); one going back at a time (RV-363). **R4.12:** Back, a peek, a crumb and Keep commit a changed level with its problems in its scope; the row's "N problems"; Done checks its own block only; the page's Save refused while a reached block has problems, the path as the summary's link (RV-364). **R4.14:** summary links and child links open the panels down to the block, its field focused; focus back on the row (RV-365). **ZA-1135:** the list read its blocks twice after every move (the scope's cascade re-gave the old value); it now loads only a value it was not given. Tests: release build 0 warnings; bUnit 1253 (1251 passed, 2 skipped); E2E whole project 417 (378 passed, 38 skipped, 1 failed: `ContentFlowsTests.Move_picker_disables_places_that_refuse_the_page`, a forced click on the Move panel's top place, passed alone and with its class, and in the run before; not in this lane's code); guards (`TypographyGuardTests`, `ZauberTextResourceTests`, `PublicApiTests`) pass; axe 0 on the catalogue (1440 light/dark, 390), the stack at 390 with the levels' menu, Close all's question and the refused summary; shots in `after-p4p7/p4c` | Left for R4.6: "Contains problems" on ancestors, "N problems in these blocks", the tab count, the focus on the first row in error after a refused save, the live min/max of open blocks' lists (bl-29's from the browser). R4.10d uses the title row's slot (`SetTitleBar`). No Core change |
| 2 Dec 2026 | Claude (lane p4d) | P4 / a block's settings in its panel and a binned page's blocks read-only (R4.10d, R4.8; RV-420–RV-424) | `60451c45` (R4.10d), `828419f0`, `f6f78ddf` (tests, shots), the review and docs commits after them, and `931c6181` (the lead's ZA-1330 axe wait, cherry-picked from `44b5a648`), on `ui-p4d` (from `4e8b41f1`). Not pushed | **R4.10d Done:** a block whose list gives its type a settings type has Content \| Settings views in its panel's title row (the shell's `SetTitleBar` slot; a full-width row of 44px halves at 768 and below), each with its element type's own tabs; `ContentPropertyForm` (taken out of `ContentEditor`) is the page's or block's form and the settings row's second one; the panel makes the settings row (new block, none yet, another type) and keeps it only with itself; Done checks the block then its settings and shows the view with the problem, Back and Keep keep both with their problems; the panel gives back `BlockEditResult` (API); the list writes the pair, reads each block's row for its preview and its panel, and its rows' Settings open the Settings view (RV-420–RV-422, RV-424). **R4.8 Done:** a binned page's rows, child links and Settings view open read-only, values as text, Close only (RV-423). Tests: bUnit 1294 passed, 2 skipped (`BlockSettingsEditTests` 4, `TypographyGuardTests`), `ZauberTextResourceTests` and `PublicApiTests` 17; E2E `BlockLists` 26 passed, 2 skipped (`BlockSettingsTests` 6, `BlockListTests`' read-only 4), the bin's 9, `Workspace.BlockListTests` 4; the whole E2E project 415 passed, 41 skipped, 1 failed (`PreviewTests.Preview_shows_saved_draft_not_published`, a navigation cancelled under load: 3 runs of `PreviewTests` alone all pass). Shots: `ZauberCMS-artifacts/after-p4p7/p4d/` (bl-20–bl-23, bl-26). **Left:** ZA-1165 (a select bar keeps the first Tab) for the block views is lane p6f's shared fix (`aa1208bb`, not on `rework-2026` yet); the summary path of a settings problem names the block, not the settings field (BlockPaths knows the block's own type only; for p4e's R4.18); p4g's copy must carry the settings row (`BlockListEntry.SettingsId`) |
| 2 Dec 2026 | Claude (lane p7x) | P7 / the after-P7 comparison with the mock-ups (ZA-1240–ZA-1258, RV-430–RV-436) | `ac417693` (ZA-1241, ZA-1242), `46d05870` (ZA-1240), `ad88e74d` (ZA-1243–ZA-1257), `dc2ef827` (ZA-1258), `cfb235a7`, `dc5d5cf9`, `29885433` (the re-shoot's two finds), `8a1c0ec4` (self-review), then the docs commit, on `ui-p7x` (from `e9ce38b8`). Not pushed | Every P7 screen (70 mock-up states, light and dark) shot from the base and paired with its mock-up in `C:/Projects/ZauberCMS-artifacts/pairs-p7` (README with each pair's verdict: 48 states (a), 18 (b), 3 (c), 1 ok before the fixes); every (a) fixed with a test that failed before it (`P7MockupPairsTests`, 16): the Global settings stepper, the dictionary key at 13px, a card's first row and the tab underline at 768px and below, the list's pager and stacked rows, the settings row menus end-aligned under their buttons, the sidebar's group captions, a side panel's summary and footer, the redirect panel and table, the sitemap's content types, the SEO property's tab rows, the user page's band, the users' checkboxes and panel cards, a role's small tab tools and its first/last Move buttons; the open calls RV-430–RV-435 (list heads on surface-alt and §6.5 with it, the users no-match heads, Show more tertiary, the lone Save at the end at 390, a panel's first focus, a list box's ring, the sitemap's list box). The lead's items: a role property's Move and Settings panels as the type editor's (ZA-1241, ZA-1242); the SEO redirect test's flake, a confirm that took a moved-on focus back to Cancel (ZA-1258, `ConfirmTests`). The fixed pairs in `pairs-p7/fixed/`. Tests: release build 0 warnings; bUnit 1274 (1272 passed, 2 skipped: ZA-472); Core `ZauberTextResourceTests` and `PublicApiTests` 17 passed; the whole E2E project at `cfb235a7` 425 tests: 385 passed, 39 skipped, 1 failed (`ImageCropperTests.ZA854_…`, "the test's data was not all removed: the media folder", under the full run's load; passed 3 of 3 alone; not P7, for the lead); after `dc5d5cf9`, `29885433`, `8a1c0ec4` the users, settings, SEO, confirm, editor and pairs classes again: all passed; the gated snapshot suite 35 screens passed, axe 0; the capture class 286 axe runs, 0 violations; 84 keyboard journeys clean but the list box's ring the walk does not read (RV-435) | The lead merges; content list view's row "…" may anchor as the settings rows did; a content picker card for the site's root reads "/home"; the suite's "Workspace view" keyboard trap (since P3x) | — |

## 18. File index
The index of every file in `Docs/ui-ux/` is [`README.md`](README.md).
