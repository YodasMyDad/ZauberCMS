# ZauberCMS backoffice tokens → Radzen `--rz-*` map

Base theme: **Radzen.Blazor 13.4.0 Standard (free, MIT)**, `standard.css` / `standard-dark.css`. No premium theme is used or needed.
Source of truth: `tokens.json` (this folder). `src/build_tokens.py` generates `overrides.css` from it and `src/layer.css` (see `src/README.md`); `--check` fails if a `--rz-*` name is not a real Standard variable, or if this table's Light or Dark values differ from `tokens.json`. This table is kept by hand.
Radzen variables driven: **228** (`--rz-*` set in `overrides.css`) plus the 10-step neutral ramp per mode.

| Group | Token (`--zauber-*`) | Light | Dark | Radzen variables it drives | Use |
|---|---|---|---|---|---|
| Colour | `color-canvas` | `#F4F5F7` | `#09090B` | `--rz-body-background-color` | Page background behind cards (RadzenBody). |
| Colour | `color-surface` | `#FFFFFF` | `#18181B` | `--rz-base-background-color`, `--rz-card-background-color`, `--rz-input-background-color`, `--rz-input-hover-background-color`, `--rz-input-focus-background-color`, `--rz-tabs-background-color`, `--rz-tabs-tab-selected-background-color`, `--rz-panel-background-color` | Cards, workspace header band, footer, inputs. |
| Colour | `color-surface-alt` | `#F9FAFB` | `#1C1C1F` | `--rz-sidebar-background-color`, `--rz-tree-background-color`, `--rz-card-flat-background-color`, `--rz-input-disabled-background-color` | Tree sidebar, flat cards, disabled inputs. |
| Colour | `color-surface-raised` | `#FFFFFF` | `#1C1C1F` | `--rz-dropdown-open-background-color`, `--rz-menu-background-color`, `--rz-dialog-background-color`, `--rz-dialog-title-background-color` | Menus, popovers, split-button menu (with elevation-2), dialogs (with elevation-3; one surface for the title bar and the body, so dark shows no seam). |
| Colour | `color-surface-hover` | `#EEF0F3` | `#27272A` | `--rz-tree-node-hover-background-color`, `--rz-menu-item-hover-background-color`, `--rz-dropdown-item-hover-background-color`, `--rz-button-base-background-color` | Hover fill for rows, menu items, text buttons. |
| Colour | `color-divider` | `#E4E6EB` | `rgba(255,255,255,0.1)` | `--rz-base-200` | Hairlines: card borders, header/footer rules, table rows. Decorative, not a control boundary. Dark: translucent white, shadcn's `--border`, so it reads the same on every layer. |
| Colour | `color-border-control` | `#848A9A` | `#71717A` | — (used by the component layer / composed components) | Input, checkbox and outlined-button borders (WCAG 1.4.11 ≥3:1). |
| Colour | `color-border-control-hover` | `#5B6170` | `#A1A1AA` | — (used by the component layer / composed components) | Input border on hover. |
| Colour | `color-text-title` | `#12141C` | `#FAFAFA` | `--rz-text-title-color` | Workspace name, card headings, selected header tab. |
| Colour | `color-text` | `#2B2F3A` | `#E4E4E7` | `--rz-text-color`, `--rz-input-value-color`, `--rz-menu-item-color`, `--rz-tabs-tab-color`, `--rz-grid-cell-color`, `--rz-button-base-color` | Body text, values, menu items. |
| Colour | `color-text-secondary` | `#555B6A` | `#A1A1AA` | `--rz-text-secondary-color` | Help text, meta, unselected icons. |
| Colour | `color-text-tertiary` | `#60667A` | `#8B8B94` | `--rz-text-tertiary-color`, `--rz-input-placeholder-color`, `--rz-tree-node-toggle-color` | Placeholders, captions, tree carets. Still ≥4.5:1. |
| Colour | `color-text-disabled` | `#8A90A0` | `#63636B` | `--rz-text-disabled-color` | Disabled text only (exempt from 1.4.3). |
| Colour | `color-accent` | `#3B55E6` | `#4A63E8` | `--rz-primary`, `--rz-secondary`, `--rz-info`, `--rz-splitbutton-background-color` | Primary actions, selected indicators, links on light. |
| Colour | `color-accent-hover` | `#2F47CC` | `#3F59DA` | `--rz-primary-dark`, `--rz-secondary-dark`, `--rz-info-dark`, `--rz-primary-light`, `--rz-secondary-light`, `--rz-info-light` | Hover on primary fill. |
| Colour | `color-accent-pressed` | `#263CB0` | `#3650CC` | `--rz-primary-darker`, `--rz-secondary-darker`, `--rz-info-darker` | Pressed primary. |
| Colour | `color-accent-text` | `#3348D1` | `#8C9EFF` | `--rz-link-color` | Links and accent-coloured text on surfaces. |
| Colour | `color-accent-tint` | `#ECEFFE` | `#27272A` | `--rz-primary-lighter`, `--rz-secondary-lighter`, `--rz-info-lighter`, `--rz-tree-node-selected-background-color`, `--rz-dropdown-item-selected-background-color`, `--rz-dropdown-item-selected-hover-background-color` | Selected row fill (tree, list, menu). Dark: neutral, shadcn's active item; the accent bar or edge marks the selection. |
| Colour | `color-on-accent` | `#FFFFFF` | `#FFFFFF` | `--rz-on-primary`, `--rz-on-primary-dark`, `--rz-on-primary-darker`, `--rz-on-secondary`, `--rz-on-info` | Text and icons on accent fill. |
| Colour | `color-on-accent-tint` | `#2236B0` | `#FAFAFA` | `--rz-on-primary-lighter`, `--rz-on-secondary-lighter`, `--rz-on-info-lighter`, `--rz-tree-node-selected-color`, `--rz-dropdown-item-selected-color`, `--rz-dropdown-item-selected-hover-color` | Text on the selected tint. |
| Colour | `color-positive` | `#0E7A46` | `#13804B` | `--rz-success`, `--rz-success-light` | Save and publish fill; published dot. |
| Colour | `color-positive-hover` | `#0B6B3D` | `#0F7343` | `--rz-success-dark` | Hover on positive fill. |
| Colour | `color-positive-pressed` | `#095A33` | `#0D6B3E` | `--rz-success-darker` | Pressed positive. |
| Colour | `color-positive-text` | `#0E7A46` | `#5FD394` | — (used by the component layer / composed components) | Positive text on surfaces. |
| Colour | `color-positive-tint` | `#E7F4EC` | `#1A2E25` | `--rz-success-lighter` | Published badge fill, success toast. |
| Colour | `color-on-positive-tint` | `#0B5E36` | `#8EE3B4` | `--rz-on-success-lighter` | Text on positive tint. |
| Colour | `color-danger` | `#C62B3B` | `#D0384A` | `--rz-danger`, `--rz-danger-light` | Destructive confirm fill; error borders. |
| Colour | `color-danger-hover` | `#A82331` | `#B92E3F` | `--rz-danger-dark`, `--rz-danger-darker` | Hover on danger fill. |
| Colour | `color-danger-text` | `#C62B3B` | `#FF6467` | — (used by the component layer / composed components) | Error messages, destructive menu items. |
| Colour | `color-danger-tint` | `#FCECEE` | `#342124` | `--rz-danger-lighter` | Error summary, invalid tab badge. |
| Colour | `color-on-danger-tint` | `#A3202F` | `#FFB3BA` | `--rz-on-danger-lighter` | Text on danger tint. |
| Colour | `color-warning` | `#B26A00` | `#F5B454` | `--rz-warning`, `--rz-warning-light`, `--rz-warning-dark`, `--rz-warning-darker` | Warning icon, unsaved-changes dot. |
| Colour | `color-warning-tint` | `#FFF4E0` | `#332B22` | `--rz-warning-lighter` | Draft/unsaved badge fill. |
| Colour | `color-on-warning-tint` | `#7A4800` | `#F8CD86` | `--rz-on-warning-lighter` | Text on warning tint. |
| Colour | `color-header-bg` | `#121527` | `#09090B` | `--rz-header-background-color` | 56px section header. Dark: the page background, edged by a `color-divider` hairline (RADZEN-FLAGS flag 28). |
| Colour | `color-header-text` | `#A9AFC2` | `#A1A1AA` | `--rz-header-color` | Unselected section links, header icons. |
| Colour | `color-header-text-active` | `#FFFFFF` | `#FAFAFA` | — (used by the component layer / composed components) | Selected section link. |
| Colour | `color-header-hover` | `#1E2236` | `#18181B` | — (used by the component layer / composed components) | Header link/icon hover fill. |
| Colour | `color-header-indicator` | `#8D9BFF` | `#4A63E8` | — (used by the component layer / composed components) | 3px selected-section bar. |
| Colour | `color-spark` | `#F2B544` | `#F2B544` | — (used by the component layer / composed components) | Logo star only. Never a UI colour. |
| Colour | `color-focus` | `#3B55E6` | `#7185F4` | `--rz-outline-color` | Focus ring on surfaces. |
| Colour | `color-focus-on-dark` | `#9AABFF` | `#7185F4` | — (used by the component layer / composed components) | Focus ring inside the dark header. |
| Colour | `color-scrim` | `rgba(13,15,24,0.48)` | `rgba(0,0,0,0.6)` | — (used by the component layer / composed components) | Backdrop behind side panels and dialogs. |
| Type | `font-sans` | `"Inter", "Segoe UI", system-ui, -apple-system, sans-serif` | same | `--rz-text-font-family` | Inter Variable, self-hosted from Radzen.Blazor's own fonts folder. |
| Type | `font-features` | `"cv11", "ss01"` | same | — (used by the component layer / composed components) | Inter single-storey a off; open digits. Applied on body. |
| Type | `font-mono` | `ui-monospace, "Cascadia Mono", "Segoe UI Mono", Menlo, monospace` | same | — (used by the component layer / composed components) | The system monospace: GUIDs, aliases, code, a pattern or a path. |
| Type | `type-display` | `600 24px/32px` | same | — (used by the component layer / composed components) | Workspace name (borderless input). letter-spacing -0.015em. |
| Type | `type-title` | `600 18px/26px` | same | `--rz-dialog-title-font-size` | Page title on non-workspace pages, side-panel and dialog titles. |
| Type | `type-heading` | `600 15px/22px` | same | `--rz-text-subtitle1-font-size` | Card (group) headline. |
| Type | `type-body` | `400 14px/20px` | same | `--rz-body-font-size`, `--rz-input-font-size` | Body, values, tree rows, buttons (500). |
| Type | `type-label` | `500 14px/20px` | same | — (used by the component layer / composed components) | Property label. Quieter than the old 600. |
| Type | `type-small` | `400 13px/18px` | same | — (used by the component layer / composed components) | Help text, meta, breadcrumb, timeline detail. |
| Type | `type-caption` | `600 12px/16px` | same | `--rz-text-caption-font-size`, `--rz-badge-font-size` | Sidebar group titles, badges, column headers. Sentence case, +0.01em. |
| Space | `space-1` | `4px` | same | — (used by the component layer / composed components) | 4px base scale. Replaces Tailwind p-*/gap-*, rz-p-* and RadzenStack Gap mixes. |
| Space | `space-2` | `8px` | same | — (used by the component layer / composed components) | 4px base scale. Replaces Tailwind p-*/gap-*, rz-p-* and RadzenStack Gap mixes. |
| Space | `space-3` | `12px` | same | — (used by the component layer / composed components) | 4px base scale. Replaces Tailwind p-*/gap-*, rz-p-* and RadzenStack Gap mixes. |
| Space | `space-4` | `16px` | same | — (used by the component layer / composed components) | 4px base scale. Replaces Tailwind p-*/gap-*, rz-p-* and RadzenStack Gap mixes. |
| Space | `space-5` | `20px` | same | — (used by the component layer / composed components) | 4px base scale. Replaces Tailwind p-*/gap-*, rz-p-* and RadzenStack Gap mixes. |
| Space | `space-6` | `24px` | same | — (used by the component layer / composed components) | 4px base scale. Replaces Tailwind p-*/gap-*, rz-p-* and RadzenStack Gap mixes. |
| Space | `space-7` | `32px` | same | — (used by the component layer / composed components) | 4px base scale. Replaces Tailwind p-*/gap-*, rz-p-* and RadzenStack Gap mixes. |
| Space | `space-8` | `40px` | same | — (used by the component layer / composed components) | 4px base scale. Replaces Tailwind p-*/gap-*, rz-p-* and RadzenStack Gap mixes. |
| Space | `space-9` | `48px` | same | — (used by the component layer / composed components) | 4px base scale. Replaces Tailwind p-*/gap-*, rz-p-* and RadzenStack Gap mixes. |
| Space | `space-10` | `64px` | same | — (used by the component layer / composed components) | 4px base scale. Replaces Tailwind p-*/gap-*, rz-p-* and RadzenStack Gap mixes. |
| Space | `space-icon-gap` | `6px` | same | — (used by the component layer / composed components) | The gap between an icon and its text: buttons, the view bar, badges, field messages (guide §6.1). |
| Space | `space-button-inline` | `14px` | same | — (used by the component layer / composed components) | The inline padding of a default (md) button; a small button uses `space-3`. |
| Radius | `radius-sm` | `4px` | same | `--rz-badge-border-radius` | Badges, checkboxes, skeleton bars. |
| Radius | `radius-md` | `6px` | same | `--rz-border-radius`, `--rz-button-border-radius`, `--rz-input-border-radius`, `--rz-tree-node-selected-border-radius`, `--rz-splitbutton-border-radius`, `--rz-chip-border-radius`, `--rz-tabs-border-radius` | Buttons, inputs, tree rows, menu items. |
| Radius | `radius-lg` | `8px` | same | `--rz-card-border-radius`, `--rz-panel-border-radius`, `--rz-notification-border-radius` | Cards, menus, toasts. |
| Radius | `radius-xl` | `12px` | same | `--rz-dialog-border-radius` | Centred dialogs. |
| Radius | `radius-full` | `999px` | same | — (used by the component layer / composed components) | Avatars, status dots, count pills. |
| Size | `size-header` | `56px` | same | `--rz-header-min-height` | Section header height. |
| Size | `size-sidebar` | `296px` | same | `--rz-sidebar-width` | Tree sidebar default width (still resizable 240–480). |
| Size | `size-tree-row` | `32px` | same | — (used by the component layer / composed components) | Tree row height. |
| Size | `size-control-md` | `36px` | same | `--rz-button-size-md`, `--rz-input-size-md` | Default control height. |
| Size | `size-control-sm` | `32px` | same | `--rz-button-size-sm`, `--rz-input-size-sm` | Small control and icon-button height (target ≥24px, SC 2.5.8). |
| Size | `size-icon` | `20px` | same | `--rz-icon-size` | UI icon size. Tree and menu icons 18px. |
| Size | `size-icon-sm` | `18px` | same | — (used by the component layer / composed components) | Icons in buttons, tree rows and menus (guide §6.1, §6.3). |
| Size | `size-icon-lg` | `28px` | same | — (used by the component layer / composed components) | The empty state's icon in its 56px tile (`AdminEmptyState`, `s10-a`, `s09-c`). |
| Size | `size-workspace-header` | `64px` | same | — (used by the component layer / composed components) | Workspace header band. |
| Size | `size-workspace-footer` | `64px` | same | — (used by the component layer / composed components) | Workspace footer / action bar. Also scroll-padding-bottom (SC 2.4.11). |
| Size | `size-label-column` | `240px` | same | — (used by the component layer / composed components) | Property label column at ≥1024px; stacks below 768px. |
| Size | `size-content-max` | `1120px` | same | — (used by the component layer / composed components) | Max width of the property area inside the workspace. |
| Size | `size-content-wide` | `1280px` | same | — (used by the component layer / composed components) | Max width of the wide column (lists, grids, dashboards): .zauber-ws-inner.wide. |
| Size | `size-panel` | `1200px` | same | — (used by the component layer / composed components) | Side-panel width: every slide-out panel, capped at the window minus `space-10` (L-6). |
| Size | `size-indicator` | `3px` | same | — (used by the component layer / composed components) | The bar that marks the selected section link and the selected tree row. |
| Size | `size-underline` | `2px` | same | — (used by the component layer / composed components) | The underline of the selected tab or workspace view. |
| Size | `size-touch-target` | `44px` | same | — (used by the component layer / composed components) | The smallest target at 768px and below (guide §9, §10): a touch row, the block list's insert point. |
| Size | `size-toast` | `380px` | same | — (used by the component layer / composed components) | A toast's width (`s12` toasts); a narrow window keeps `space-4` free each side. |
| Size | `size-listbox` | `256px` | same | — (used by the component layer / composed components) | The fixed height of a `RadzenListBox` of choices that scrolls inside (`zauber-listbox`: allowed views, compositions, the editor settings forms; it was 250px). |
| Size | `size-dialog` | `460px` | same | — (used by the component layer / composed components) | A confirm's width (`AdminConfirm`, `s12-a`): centred, capped at the window less `space-4` each side; at ≤768 a sheet at the bottom, `space-3` each side (`s12-d`). |
| Size | `size-dialog-wide` | `480px` | same | — (used by the component layer / composed components) | A confirm that stays open to show what it started (`AdminConfirm` with `RunAsync`; Publish with descendants, `workspace/c19-a`, `c19-b`, `c19-d`): centred, capped at the window; at ≤768 full width at the top (`c19-e`). |
| Size | `size-dialog-summary` | `560px` | same | — (used by the component layer / composed components) | That confirm's summary of what it did (`workspace/c19-c`). |
| Focus | `focus-width` | `2px` | same | `--rz-outline-width` | Ring thickness (meets 2.4.13 ≥2px perimeter). |
| Focus | `focus-offset` | `2px` | same | `--rz-outline-offset` | Gap between control and ring. |
| Motion | `motion-fast` | `120ms cubic-bezier(0.2, 0, 0, 1)` | same | `--rz-transition` | Hover, focus, toggles. |
| Motion | `motion-base` | `200ms cubic-bezier(0.2, 0, 0, 1)` | same | — (used by the component layer / composed components) | Menus, tree expand, tabs. |
| Motion | `motion-panel` | `280ms cubic-bezier(0.2, 0, 0, 1)` | same | — (used by the component layer / composed components) | Side-panel slide-in. 0ms under prefers-reduced-motion. |
| Motion | `motion-spin` | `800ms linear` | same | — (used by the component layer / composed components) | One turn of the busy spinner (`.zauber-spin`; Umbraco's `uui-loader-circle` turns in 800ms). 0ms under prefers-reduced-motion: the spinner stands still and the busy text says it. |
| Elevation | `elevation-0` | `none` | `none` | `--rz-card-shadow`, `--rz-header-shadow`, `--rz-button-shadow`, `--rz-button-hover-shadow`, `--rz-button-focus-shadow`, `--rz-button-active-shadow`, `--rz-panel-shadow`, `--rz-shadow-0` | Everything in the page: cards sit on the canvas with a 1px divider, no shadow. |
| Elevation | `elevation-1` | `0 1px 2px rgba(18,20,28,0.06)` | `0 1px 2px rgba(0,0,0,0.4)` | `--rz-shadow-1` | Sticky workspace header/footer once content scrolls under them. |
| Elevation | `elevation-2` | `0 0 0 1px rgba(18,20,28,0.08), 0 4px 8px -2px rgba(18,20,28,0.08), 0 12px 24px -4px rgba(18,20,28,0.12)` | `0 0 0 1px rgba(255,255,255,0.1), 0 4px 6px -1px rgba(0,0,0,0.3), 0 2px 4px -2px rgba(0,0,0,0.3)` | `--rz-shadow-2`, `--rz-shadow-3`, `--rz-splitbutton-menu-shadow`, `--rz-dropdown-panel-shadow`, `--rz-notification-shadow` | Menus, popovers, split-button menu, toasts. |
| Elevation | `elevation-3` | `0 24px 64px -12px rgba(18,20,28,0.28), 0 0 0 1px rgba(18,20,28,0.06)` | `0 24px 64px -12px rgba(0,0,0,0.6), 0 0 0 1px rgba(255,255,255,0.1)` | `--rz-dialog-shadow`, `--rz-shadow-4`, `--rz-shadow-5` | Side panels and dialogs. |
| Opacity | `opacity-disabled` | `0.45` | same | `--rz-button-disabled-opacity` | A disabled control (guide §6.1): a button, and the buttons and rich text of a read-only form. |
| Opacity | `opacity-drag` | `0.4` | same | — (used by the component layer / composed components) | What is being moved: a dragged row's place, the dragged block, the sidebar's divider while it is dragged. |
| Layer | `z-raised` | `1` | same | — (used by the component layer / composed components) | A raised item inside a control (the selected select-bar segment; an avatar over its line). |
| Layer | `z-sticky` | `5` | same | — (used by the component layer / composed components) | A sticky bar over the page's content (the workspace footer): above the content's own sticky parts, Radzen's grid header and footer (2) and its scheduler headers (3); under the skip link. |
| Layer | `z-skip` | `10` | same | — (used by the component layer / composed components) | The skip link when focused. |
| Layer | `z-menu` | `20` | same | — (used by the component layer / composed components) | Composed entity menus. Radzen's popups, dialogs and notifications keep Radzen's own layers. |
| Layer | `z-scrim` | `35` | same | — (used by the component layer / composed components) | The mobile scrim under the drawer. |
| Layer | `z-drawer` | `40` | same | — (used by the component layer / composed components) | The mobile drawer (the sidebar at ≤768px). |
| Layer | `z-panel` | `100` | same | — (used by the component layer / composed components) | Side panels and the vendored modal's overlay: over the drawer and its scrim, under Radzen's dialogs (1000–1002) and popups (2000), so a confirm opened from a panel shows over it. |
| Layer | `z-toast` | `1002` | same | — (used by the component layer / composed components) | The toasts (`AdminToastHost`, R3.2): Radzen's own notification layer, which they replace, so a toast shows over side panels and dialogs (1000–1002) and under Radzen's popups (2000) and the error bar. |
| Layer | `z-error` | `2100` | same | — (used by the component layer / composed components) | Blazor's error bar and the dialog error: over everything, Radzen's dialogs (1000–1002) and popups (2000) included. Only an error goes above Radzen's layers. |

## Dark mode layering (Lee, 1 Dec 2026: "more like shadcn dark")

The dark values are shadcn/ui's **zinc** dark theme (v4 `oklch` values converted to hex; zinc rather than neutral, because
the light theme's greys are cool and the brand is blue). The brand blue stays on primary actions and on the indicators
that mark a state (focus ring, selected bar, tab underline, checkbox, switch, links); everything else is neutral.

| Layer | Dark token | shadcn variable |
|---|---|---|
| Header | `color-header-bg` `#09090B`, a `color-divider` hairline under it | `--background`, site header `border-b` |
| Page canvas (behind cards, side-panel body) | `color-canvas` `#09090B` | `--background` |
| Cards, workspace header and footer bands, inputs | `color-surface` `#18181B` | `--card` |
| Sidebar and tree, quiet fills (table header, read-only, toolbars) | `color-surface-alt` `#1C1C1F` | `--sidebar` (a hair above the card, as light's alt is a hair off white) |
| Menus, popovers, toasts, dialogs | `color-surface-raised` `#1C1C1F` + `elevation-2` (1px white/10% ring + shadow-md) | `--popover` + `border` + `shadow-md` |
| Side panels, dialogs | `elevation-3` (1px white/10% ring + soft shadow) | sheet `border-l` + `shadow-lg` |
| Hover, selected row | `color-surface-hover` = `color-accent-tint` `#27272A` | `--accent` / `--sidebar-accent` |
| Hairlines | `color-divider` `rgba(255,255,255,0.1)` | `--border` |
| Control borders | `color-border-control` `#71717A` | `--ring` (zinc-500); shadcn's `--input` (white/15%) is under 3:1, so AA needs this |
| Text | `color-text-title` `#FAFAFA`, `color-text` `#E4E4E7`, `color-text-secondary` `#A1A1AA` | `--foreground`, zinc-200, `--muted-foreground` |
| Focus ring | `color-focus` `#7185F4` (brand hue, solid 2px) | `--ring` in shadcn's coloured themes; a solid ring because 2.4.13 needs ≥3:1 |
| Danger text | `color-danger-text` `#FF6467` | `--destructive` |

Fills keep the light theme's structure (bands and cards on `surface`, the canvas between them, the sidebar on `alt`), so
no page layout or component CSS differs between modes. Contrast: `contrast.md` (`src/contrast.py`).

## Neutral ramp (`--rz-base-*`)

| Step | Light | Dark | Why |
|---|---|---|---|
| 50 | `#FFFFFF` | `#FAFAFA` |  |
| 100 | `#F4F5F7` | `#E4E4E7` | light body bg |
| 200 | `#E4E6EB` | `#D4D4D8` | light dividers |
| 300 | `#D5D8DF` | `#A1A1AA` |  |
| 400 | `#B4B9C4` | `#8B8B94` |  |
| 500 | `#848A9A` | `#71717A` | control borders (both) |
| 600 | `#60667A` | `#3F3F46` | dark: switch track, inactive fills (zinc-700) |
| 700 | `#555B6A` | `#27272A` | dark: grid cell borders (zinc-800) |
| 800 | `#2B2F3A` | `#18181B` | light text / dark surface |
| 900 | `#12141C` | `#09090B` | light title / dark canvas |

## Other `--rz-*` settings (not 1:1 with a token)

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

## Type scale

| Role | Spec | Where |
|---|---|---|
| `type-display` | 600 24px/32px | Workspace name (borderless input). letter-spacing -0.015em. |
| `type-title` | 600 18px/26px | Page title on non-workspace pages, side-panel and dialog titles. |
| `type-heading` | 600 15px/22px | Card (group) headline. |
| `type-body` | 400 14px/20px | Body, values, tree rows, buttons (500). |
| `type-label` | 500 14px/20px | Property label. Quieter than the old 600. |
| `type-small` | 400 13px/18px | Help text, meta, breadcrumb, timeline detail. |
| `type-caption` | 600 12px/16px | Sidebar group titles, badges, column headers. Sentence case, +0.01em. |
