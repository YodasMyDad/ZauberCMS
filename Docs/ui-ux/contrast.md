# WCAG 2.2 AA contrast table: ZauberCMS backoffice tokens

Computed with the WCAG 2.x relative-luminance formula from the token values in `tokens/tokens.json`, the source of truth in the repo (the script, `build_tokens.py`, lives outside the repo until ROADMAP task M0.3 brings it in).
Thresholds: text 4.5:1 (all admin text is ≤18.66px bold or <24px, so the large-text 3:1 allowance is never relied on); UI component boundaries, state indicators and focus rings 3:1.

**Result: 104 pairs measured (52 per mode), 0 failures.**

## Light

| Pair | Foreground | Background | Criterion | Min | Ratio | Result |
|---|---|---|---|---|---|---|
| Body text on surface | `color-text` #2B2F3A | `color-surface` #FFFFFF | 1.4.3 text | 4.5:1 | **13.37:1** | Pass |
| Body text on canvas | `color-text` #2B2F3A | `color-canvas` #F4F5F7 | 1.4.3 text | 4.5:1 | **12.26:1** | Pass |
| Body text in sidebar | `color-text` #2B2F3A | `color-surface-alt` #F9FAFB | 1.4.3 text | 4.5:1 | **12.80:1** | Pass |
| Body text on hover row | `color-text` #2B2F3A | `color-surface-hover` #EEF0F3 | 1.4.3 text | 4.5:1 | **11.71:1** | Pass |
| Title on surface | `color-text-title` #12141C | `color-surface` #FFFFFF | 1.4.3 text | 4.5:1 | **18.38:1** | Pass |
| Title on canvas | `color-text-title` #12141C | `color-canvas` #F4F5F7 | 1.4.3 text | 4.5:1 | **16.85:1** | Pass |
| Secondary on surface | `color-text-secondary` #555B6A | `color-surface` #FFFFFF | 1.4.3 text | 4.5:1 | **6.79:1** | Pass |
| Secondary on canvas | `color-text-secondary` #555B6A | `color-canvas` #F4F5F7 | 1.4.3 text | 4.5:1 | **6.23:1** | Pass |
| Secondary in sidebar | `color-text-secondary` #555B6A | `color-surface-alt` #F9FAFB | 1.4.3 text | 4.5:1 | **6.50:1** | Pass |
| Secondary on hover row | `color-text-secondary` #555B6A | `color-surface-hover` #EEF0F3 | 1.4.3 text | 4.5:1 | **5.95:1** | Pass |
| Tertiary / placeholder on surface | `color-text-tertiary` #60667A | `color-surface` #FFFFFF | 1.4.3 text | 4.5:1 | **5.71:1** | Pass |
| Tertiary on canvas | `color-text-tertiary` #60667A | `color-canvas` #F4F5F7 | 1.4.3 text | 4.5:1 | **5.23:1** | Pass |
| Tertiary in sidebar | `color-text-tertiary` #60667A | `color-surface-alt` #F9FAFB | 1.4.3 text | 4.5:1 | **5.46:1** | Pass |
| Tertiary on menu (raised) | `color-text-tertiary` #60667A | `color-surface-raised` #FFFFFF | 1.4.3 text | 4.5:1 | **5.71:1** | Pass |
| Link / accent text on surface | `color-accent-text` #3348D1 | `color-surface` #FFFFFF | 1.4.3 text | 4.5:1 | **7.03:1** | Pass |
| Link / accent text on canvas | `color-accent-text` #3348D1 | `color-canvas` #F4F5F7 | 1.4.3 text | 4.5:1 | **6.44:1** | Pass |
| Text on primary button | `color-on-accent` #FFFFFF | `color-accent` #3B55E6 | 1.4.3 text | 4.5:1 | **5.79:1** | Pass |
| Text on primary button (hover) | `color-on-accent` #FFFFFF | `color-accent-hover` #2F47CC | 1.4.3 text | 4.5:1 | **7.26:1** | Pass |
| Text on primary button (pressed) | `color-on-accent` #FFFFFF | `color-accent-pressed` #263CB0 | 1.4.3 text | 4.5:1 | **8.91:1** | Pass |
| Selected tree row text on tint | `color-on-accent-tint` #2236B0 | `color-accent-tint` #ECEFFE | 1.4.3 text | 4.5:1 | **8.25:1** | Pass |
| Text on Save and publish | `color-on-accent` #FFFFFF | `color-positive` #0E7A46 | 1.4.3 text | 4.5:1 | **5.40:1** | Pass |
| Text on Save and publish (hover) | `color-on-accent` #FFFFFF | `color-positive-hover` #0B6B3D | 1.4.3 text | 4.5:1 | **6.59:1** | Pass |
| Text on danger button | `color-on-accent` #FFFFFF | `color-danger` #C62B3B | 1.4.3 text | 4.5:1 | **5.51:1** | Pass |
| Text on danger button (hover) | `color-on-accent` #FFFFFF | `color-danger-hover` #A82331 | 1.4.3 text | 4.5:1 | **7.12:1** | Pass |
| Published badge | `color-on-positive-tint` #0B5E36 | `color-positive-tint` #E7F4EC | 1.4.3 text | 4.5:1 | **6.95:1** | Pass |
| Draft badge | `color-on-warning-tint` #7A4800 | `color-warning-tint` #FFF4E0 | 1.4.3 text | 4.5:1 | **7.00:1** | Pass |
| Error badge / summary | `color-on-danger-tint` #A3202F | `color-danger-tint` #FCECEE | 1.4.3 text | 4.5:1 | **6.55:1** | Pass |
| Error message on surface | `color-danger-text` #C62B3B | `color-surface` #FFFFFF | 1.4.3 text | 4.5:1 | **5.51:1** | Pass |
| Destructive menu item on raised | `color-danger-text` #C62B3B | `color-surface-raised` #FFFFFF | 1.4.3 text | 4.5:1 | **5.51:1** | Pass |
| Positive text on surface | `color-positive-text` #0E7A46 | `color-surface` #FFFFFF | 1.4.3 text | 4.5:1 | **5.40:1** | Pass |
| Header link (unselected) | `color-header-text` #A9AFC2 | `color-header-bg` #121527 | 1.4.3 text | 4.5:1 | **8.26:1** | Pass |
| Header link (hover fill) | `color-header-text-active` #FFFFFF | `color-header-hover` #1E2236 | 1.4.3 text | 4.5:1 | **15.70:1** | Pass |
| Header link (selected) | `color-header-text-active` #FFFFFF | `color-header-bg` #121527 | 1.4.3 text | 4.5:1 | **18.07:1** | Pass |
| Input border on surface | `color-border-control` #848A9A | `color-surface` #FFFFFF | 1.4.11 non-text | 3.0:1 | **3.45:1** | Pass |
| Input border on canvas (bare inputs) | `color-border-control` #848A9A | `color-canvas` #F4F5F7 | 1.4.11 non-text | 3.0:1 | **3.16:1** | Pass |
| Input border (hover) on surface | `color-border-control-hover` #5B6170 | `color-surface` #FFFFFF | 1.4.11 non-text | 3.0:1 | **6.20:1** | Pass |
| Checkbox/outlined button border on surface | `color-border-control` #848A9A | `color-surface` #FFFFFF | 1.4.11 non-text | 3.0:1 | **3.45:1** | Pass |
| Primary button fill vs surface | `color-accent` #3B55E6 | `color-surface` #FFFFFF | 1.4.11 non-text | 3.0:1 | **5.79:1** | Pass |
| Save and publish fill vs surface | `color-positive` #0E7A46 | `color-surface` #FFFFFF | 1.4.11 non-text | 3.0:1 | **5.40:1** | Pass |
| Selected tree bar (accent) vs sidebar | `color-accent` #3B55E6 | `color-surface-alt` #F9FAFB | 1.4.11 non-text | 3.0:1 | **5.54:1** | Pass |
| Selected tab underline vs surface | `color-accent` #3B55E6 | `color-surface` #FFFFFF | 1.4.11 non-text | 3.0:1 | **5.79:1** | Pass |
| Selected section bar vs header | `color-header-indicator` #8D9BFF | `color-header-bg` #121527 | 1.4.11 non-text | 3.0:1 | **7.11:1** | Pass |
| Published dot vs surface | `color-positive` #0E7A46 | `color-surface` #FFFFFF | 1.4.11 non-text | 3.0:1 | **5.40:1** | Pass |
| Draft dot (warning) vs surface | `color-warning` #B26A00 | `color-surface` #FFFFFF | 1.4.11 non-text | 3.0:1 | **4.24:1** | Pass |
| Invalid input border vs surface | `color-danger` #C62B3B | `color-surface` #FFFFFF | 1.4.11 non-text | 3.0:1 | **5.51:1** | Pass |
| Tree caret vs sidebar | `color-text-tertiary` #60667A | `color-surface-alt` #F9FAFB | 1.4.11 non-text | 3.0:1 | **5.46:1** | Pass |
| Focus ring vs surface | `color-focus` #3B55E6 | `color-surface` #FFFFFF | 1.4.11 / 2.4.13 focus | 3.0:1 | **5.79:1** | Pass |
| Focus ring vs canvas | `color-focus` #3B55E6 | `color-canvas` #F4F5F7 | 1.4.11 / 2.4.13 focus | 3.0:1 | **5.31:1** | Pass |
| Focus ring vs sidebar | `color-focus` #3B55E6 | `color-surface-alt` #F9FAFB | 1.4.11 / 2.4.13 focus | 3.0:1 | **5.54:1** | Pass |
| Focus ring vs selected tint | `color-focus` #3B55E6 | `color-accent-tint` #ECEFFE | 1.4.11 / 2.4.13 focus | 3.0:1 | **5.06:1** | Pass |
| Focus ring in header | `color-focus-on-dark` #9AABFF | `color-header-bg` #121527 | 1.4.11 / 2.4.13 focus | 3.0:1 | **8.30:1** | Pass |
| Focus ring vs primary fill (offset ring sits on surface) | `color-focus` #3B55E6 | `color-surface` #FFFFFF | 1.4.11 / 2.4.13 focus | 3.0:1 | **5.79:1** | Pass |

## Dark

| Pair | Foreground | Background | Criterion | Min | Ratio | Result |
|---|---|---|---|---|---|---|
| Body text on surface | `color-text` #DADDE5 | `color-surface` #171A22 | 1.4.3 text | 4.5:1 | **12.80:1** | Pass |
| Body text on canvas | `color-text` #DADDE5 | `color-canvas` #0F1117 | 1.4.3 text | 4.5:1 | **13.89:1** | Pass |
| Body text in sidebar | `color-text` #DADDE5 | `color-surface-alt` #13151C | 1.4.3 text | 4.5:1 | **13.42:1** | Pass |
| Body text on hover row | `color-text` #DADDE5 | `color-surface-hover` #252A37 | 1.4.3 text | 4.5:1 | **10.55:1** | Pass |
| Title on surface | `color-text-title` #F2F3F6 | `color-surface` #171A22 | 1.4.3 text | 4.5:1 | **15.68:1** | Pass |
| Title on canvas | `color-text-title` #F2F3F6 | `color-canvas` #0F1117 | 1.4.3 text | 4.5:1 | **17.01:1** | Pass |
| Secondary on surface | `color-text-secondary` #A3A9B8 | `color-surface` #171A22 | 1.4.3 text | 4.5:1 | **7.39:1** | Pass |
| Secondary on canvas | `color-text-secondary` #A3A9B8 | `color-canvas` #0F1117 | 1.4.3 text | 4.5:1 | **8.02:1** | Pass |
| Secondary in sidebar | `color-text-secondary` #A3A9B8 | `color-surface-alt` #13151C | 1.4.3 text | 4.5:1 | **7.75:1** | Pass |
| Secondary on hover row | `color-text-secondary` #A3A9B8 | `color-surface-hover` #252A37 | 1.4.3 text | 4.5:1 | **6.09:1** | Pass |
| Tertiary / placeholder on surface | `color-text-tertiary` #8C93A3 | `color-surface` #171A22 | 1.4.3 text | 4.5:1 | **5.65:1** | Pass |
| Tertiary on canvas | `color-text-tertiary` #8C93A3 | `color-canvas` #0F1117 | 1.4.3 text | 4.5:1 | **6.13:1** | Pass |
| Tertiary in sidebar | `color-text-tertiary` #8C93A3 | `color-surface-alt` #13151C | 1.4.3 text | 4.5:1 | **5.92:1** | Pass |
| Tertiary on menu (raised) | `color-text-tertiary` #8C93A3 | `color-surface-raised` #1F2330 | 1.4.3 text | 4.5:1 | **5.08:1** | Pass |
| Link / accent text on surface | `color-accent-text` #9AABFF | `color-surface` #171A22 | 1.4.3 text | 4.5:1 | **7.99:1** | Pass |
| Link / accent text on canvas | `color-accent-text` #9AABFF | `color-canvas` #0F1117 | 1.4.3 text | 4.5:1 | **8.67:1** | Pass |
| Text on primary button | `color-on-accent` #FFFFFF | `color-accent` #4A63E8 | 1.4.3 text | 4.5:1 | **4.95:1** | Pass |
| Text on primary button (hover) | `color-on-accent` #FFFFFF | `color-accent-hover` #3F59DA | 1.4.3 text | 4.5:1 | **5.75:1** | Pass |
| Text on primary button (pressed) | `color-on-accent` #FFFFFF | `color-accent-pressed` #3650CC | 1.4.3 text | 4.5:1 | **6.61:1** | Pass |
| Selected tree row text on tint | `color-on-accent-tint` #C3CCFF | `color-accent-tint` #232A4A | 1.4.3 text | 4.5:1 | **8.93:1** | Pass |
| Text on Save and publish | `color-on-accent` #FFFFFF | `color-positive` #13804B | 1.4.3 text | 4.5:1 | **4.98:1** | Pass |
| Text on Save and publish (hover) | `color-on-accent` #FFFFFF | `color-positive-hover` #0F7343 | 1.4.3 text | 4.5:1 | **5.91:1** | Pass |
| Text on danger button | `color-on-accent` #FFFFFF | `color-danger` #D0384A | 1.4.3 text | 4.5:1 | **4.83:1** | Pass |
| Text on danger button (hover) | `color-on-accent` #FFFFFF | `color-danger-hover` #B92E3F | 1.4.3 text | 4.5:1 | **5.96:1** | Pass |
| Published badge | `color-on-positive-tint` #8EE3B4 | `color-positive-tint` #14301F | 1.4.3 text | 4.5:1 | **9.37:1** | Pass |
| Draft badge | `color-on-warning-tint` #F8CD86 | `color-warning-tint` #33260F | 1.4.3 text | 4.5:1 | **9.87:1** | Pass |
| Error badge / summary | `color-on-danger-tint` #FFB3BA | `color-danger-tint` #3A1A1F | 1.4.3 text | 4.5:1 | **9.21:1** | Pass |
| Error message on surface | `color-danger-text` #FF8A95 | `color-surface` #171A22 | 1.4.3 text | 4.5:1 | **7.72:1** | Pass |
| Destructive menu item on raised | `color-danger-text` #FF8A95 | `color-surface-raised` #1F2330 | 1.4.3 text | 4.5:1 | **6.95:1** | Pass |
| Positive text on surface | `color-positive-text` #5FD394 | `color-surface` #171A22 | 1.4.3 text | 4.5:1 | **9.30:1** | Pass |
| Header link (unselected) | `color-header-text` #A9AFC2 | `color-header-bg` #0A0C11 | 1.4.3 text | 4.5:1 | **8.94:1** | Pass |
| Header link (hover fill) | `color-header-text-active` #FFFFFF | `color-header-hover` #171A24 | 1.4.3 text | 4.5:1 | **17.36:1** | Pass |
| Header link (selected) | `color-header-text-active` #FFFFFF | `color-header-bg` #0A0C11 | 1.4.3 text | 4.5:1 | **19.56:1** | Pass |
| Input border on surface | `color-border-control` #737B8E | `color-surface` #171A22 | 1.4.11 non-text | 3.0:1 | **4.10:1** | Pass |
| Input border on canvas (bare inputs) | `color-border-control` #737B8E | `color-canvas` #0F1117 | 1.4.11 non-text | 3.0:1 | **4.45:1** | Pass |
| Input border (hover) on surface | `color-border-control-hover` #9AA1B1 | `color-surface` #171A22 | 1.4.11 non-text | 3.0:1 | **6.71:1** | Pass |
| Checkbox/outlined button border on surface | `color-border-control` #737B8E | `color-surface` #171A22 | 1.4.11 non-text | 3.0:1 | **4.10:1** | Pass |
| Primary button fill vs surface | `color-accent` #4A63E8 | `color-surface` #171A22 | 1.4.11 non-text | 3.0:1 | **3.51:1** | Pass |
| Save and publish fill vs surface | `color-positive` #13804B | `color-surface` #171A22 | 1.4.11 non-text | 3.0:1 | **3.49:1** | Pass |
| Selected tree bar (accent) vs sidebar | `color-accent` #4A63E8 | `color-surface-alt` #13151C | 1.4.11 non-text | 3.0:1 | **3.68:1** | Pass |
| Selected tab underline vs surface | `color-accent` #4A63E8 | `color-surface` #171A22 | 1.4.11 non-text | 3.0:1 | **3.51:1** | Pass |
| Selected section bar vs header | `color-header-indicator` #8D9BFF | `color-header-bg` #0A0C11 | 1.4.11 non-text | 3.0:1 | **7.70:1** | Pass |
| Published dot vs surface | `color-positive` #13804B | `color-surface` #171A22 | 1.4.11 non-text | 3.0:1 | **3.49:1** | Pass |
| Draft dot (warning) vs surface | `color-warning` #F5B454 | `color-surface` #171A22 | 1.4.11 non-text | 3.0:1 | **9.56:1** | Pass |
| Invalid input border vs surface | `color-danger` #D0384A | `color-surface` #171A22 | 1.4.11 non-text | 3.0:1 | **3.60:1** | Pass |
| Tree caret vs sidebar | `color-text-tertiary` #8C93A3 | `color-surface-alt` #13151C | 1.4.11 non-text | 3.0:1 | **5.92:1** | Pass |
| Focus ring vs surface | `color-focus` #9AABFF | `color-surface` #171A22 | 1.4.11 / 2.4.13 focus | 3.0:1 | **7.99:1** | Pass |
| Focus ring vs canvas | `color-focus` #9AABFF | `color-canvas` #0F1117 | 1.4.11 / 2.4.13 focus | 3.0:1 | **8.67:1** | Pass |
| Focus ring vs sidebar | `color-focus` #9AABFF | `color-surface-alt` #13151C | 1.4.11 / 2.4.13 focus | 3.0:1 | **8.37:1** | Pass |
| Focus ring vs selected tint | `color-focus` #9AABFF | `color-accent-tint` #232A4A | 1.4.11 / 2.4.13 focus | 3.0:1 | **6.42:1** | Pass |
| Focus ring in header | `color-focus-on-dark` #9AABFF | `color-header-bg` #0A0C11 | 1.4.11 / 2.4.13 focus | 3.0:1 | **8.98:1** | Pass |
| Focus ring vs primary fill (offset ring sits on surface) | `color-focus` #9AABFF | `color-surface` #171A22 | 1.4.11 / 2.4.13 focus | 3.0:1 | **7.99:1** | Pass |

## Failures found and fixed during design

| Mode | Pair | Before | Fix | After |
|---|---|---|---|---|
| Dark | White on primary hover | `#5B73F0` 4.07:1 | Hover goes darker, not lighter: `#3F59DA` | 5.75:1 |
| Dark | White on primary pressed | `#6E84F5` 3.34:1 | `#3650CC` | 6.61:1 |
| Dark | White on Save and publish hover | `#18935A` 3.92:1 | `#0F7343` | 5.91:1 |
| Dark | White on danger hover | `#DE4A5B` 4.01:1 | `#B92E3F` | 5.96:1 |
| Light | Input border on canvas | `#8A90A0` 2.93:1 | `#848A9A` | 3.16:1 (3.45:1 on white) |

## Focus (2.4.7, 2.4.11, 2.4.13)

- One focus indicator everywhere: a 2px solid ring at 2px offset (`--rz-outline-width: 2px`, `--rz-outline-offset: 2px`, `--rz-outline-color: --zauber-color-focus`). Tree rows and tabs use an inset ring so overflow never clips it. The dark header uses `--zauber-color-focus-on-dark` (`#9AABFF`).
- **2.4.13 (AAA, aimed for):** the ring is ≥2px thick around the whole perimeter and ≥3:1 against the adjacent surfaces (table above). The ring adds a new colour, so the unfocused/focused change is also ≥3:1.
- **2.4.11 Focus not obscured (AA):** the sticky workspace footer (64px) and header could hide focused fields. `scroll-padding-bottom: calc(64px + 16px)` and `scroll-padding-top: 16px` on `html` and on the workspace scroll container (`.zauber-ws-scroll`) keep the focused control in view. Menus and side panels move focus into themselves, so nothing behind them takes focus.
- Inputs: a 1px accent border plus a 1px accent ring gives a 2px accent edge (5.79:1 on white).
- Target size (2.5.8): the smallest targets are 24×24 (tree row actions) with ≥4px spacing. Every other control is 32 or 36px.

## Not covered by token maths (check in the built UI with axe and Playwright)

- Text over the hero thumbnail (none is drawn), and disabled controls (exempt) are not measured.
- Translucent overlays (scrim) only dim; nothing sits on the scrim except the panel itself.
