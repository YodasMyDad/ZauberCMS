# Token build

`tokens/tokens.json` is the source of truth for every token value. `build_tokens.py` turns it into the theme
stylesheet.

```
python Docs/ui-ux/tokens/src/build_tokens.py           # write tokens/overrides.css and the mock-ups' zauber-theme.css
python Docs/ui-ux/tokens/src/build_tokens.py --check   # fail if either is stale, or if tokens.md disagrees
```

| File | What it holds |
|---|---|
| `tokens/tokens.json` | `light` and `dark` (every `--zauber-*` token per mode), `radzen` (each `--rz-*` variable and the token it takes) and `ramp` (Radzen's neutral `--rz-base-50…900` per mode) |
| `tokens/src/layer.css` | The component layer: the few Radzen rules that variables can't reach. Every selector here is listed in `RADZEN-FLAGS.md` |
| `tokens/overrides.css` | Generated. In the app it becomes `ZauberCMS.Components/wwwroot/css/zauber-theme.css` (P1) |
| `mockups/vendor/_content/ZauberCMS.Components/css/zauber-theme.css` | Generated. The same file, where the mock-ups load it |
| `tokens/tokens.md` | The human table: group, token, light, dark, the Radzen variables it drives, and use. Kept by hand; `--check` fails when its light or dark values differ from `tokens.json` |

The check also fails when:
- a `--rz-*` name isn't a variable of the vendored Radzen Standard theme (so a Radzen upgrade shows renamed
  variables);
- a Radzen mapping points at a token that doesn't exist;
- light and dark don't have the same tokens.

After changing a token:
1. Run the build.
2. Update its row in `tokens.md`.
3. Re-render the mock-ups that show it (`mockups/src/README.md`).
4. Re-check contrast: `python Docs/ui-ux/tokens/src/contrast.py --write` (rewrites `contrast.md`; `--check` fails on any pair under AA).
