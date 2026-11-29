# Phase 10ui — consistent fonts and UI (common addendum) — read in full

Owner, 2026-11-28 (verbatim): "When you are done, I want you to do a final check of the UI and make sure we have
consistent fonts. Because it looks like some of the pages you've added have weird fonts. Like headings and things
like that. There's no consistency. We must have consistent fonts and UI through everything."

That instruction covers **everything**: the admin, its side panels and dialogs, the account pages (default
`IAccountLayout`) and the installer. It is the owner's decision, so the installer and account pages follow the admin's
type and look too (no need to ask). Umbraco's way: one design system (UUI): type tokens, one workspace header, boxes
with headlines, one sidebar-modal headline, one property layout, Save/Actions in one place.

The survey (read it in full first): `scratchpad\uisurvey-findings.md` (same folder as this brief), with screenshots in
`scratchpad\uisurvey-shots\`, the computed styles in `uisurvey-sheets\`, the probe `uisurvey-probe.js` and the class
check prototype `uisurvey-classcheck.py`. Line numbers there are at `7efed56b`; re-find them in your base.

## The parts
| Part | Base | Does |
| --- | --- | --- |
| 10ui-1 foundation | `0ecb465b` | tokens + classes, shared components, side panel theme (dark fix), PropertyInfo/EditorRow/TailwindAlert, account pages + installer, the convention in `Docs/AdminUI.md`, the guard test **with a known-offenders list** |
| 10ui-2a/2b/2c conversions | after 10ui-1 (+10y-2, 10z-2) merge | convert their folders to the convention, delete their lines from the known-offenders list |
| 10ui-3 final check | after all | walk every screen (both themes, 3 widths), empty the list, the guard strict |

## Rules for every 10ui part
- Use only the convention in `Docs/AdminUI.md` "Typography and page layout" (written by 10ui-1): `admin-type.css`
  tokens/classes, `AdminPageHeader`, `AdminBox`, `AdminHeading`, `AdminFooterActions`, `PropertyInfo`. No inline font
  styles, no raw `<h*>`, no Radzen `TextStyle.H*`/`DisplayH*` in the admin, no Tailwind type/colour utilities, no
  hard-coded colours, no class names that don't exist.
- Visual change only: don't change behaviour, text keys (reuse existing keys; a new one only for genuinely new text),
  or public API beyond the new shared components. Keep the accessibility bar (D150–D156): heading levels form a
  proper outline (tag level independent of visual role), labels keep their ids, focus handling unchanged.
- Check both themes (material and material-dark) and the widths 1280, 1440 and 1920 in the browser on your screens,
  computed styles compared with the tokens (reuse `uisurvey-probe.js`), axe clean.
- Merge-friendly: other 10ui parts run beside you on other folders; touch only your folders plus your own lines of the
  known-offenders list.
