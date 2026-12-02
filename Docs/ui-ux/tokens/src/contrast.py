"""WCAG 2.x contrast of the backoffice token pairs, light and dark, from tokens/tokens.json.

    python Docs/ui-ux/tokens/src/contrast.py            # print every pair; exit 1 if one fails
    python Docs/ui-ux/tokens/src/contrast.py --write    # also rewrite the Light and Dark tables in contrast.md
    python Docs/ui-ux/tokens/src/contrast.py --check    # exit 1 if a pair fails or contrast.md is out of date

A colour with alpha (rgba(), #RRGGBBAA) is composited over what it sits on before the ratio is taken: a background
written "a > b" is b drawn over a, and the foreground is drawn over that. So a hairline or tint token can be
translucent and still be measured where it is used.

Thresholds: text 4.5:1 (1.4.3; all admin text is under 24px and under 18.66px bold, so the large-text 3:1 allowance is
never relied on); UI component boundaries, state indicators and focus rings 3:1 (1.4.11, 2.4.13).
"""
import io
import json
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
TOKENS = os.path.dirname(HERE)
UIUX = os.path.dirname(TOKENS)
CONTRAST_MD = os.path.join(UIUX, "contrast.md")

CRITERIA = {
    "text": ("1.4.3 text", 4.5),
    "ui": ("1.4.11 non-text", 3.0),
    "focus": ("1.4.11 / 2.4.13 focus", 3.0),
}

# (pair, foreground token, background token(s) bottom-up joined by " > ", criterion). Same pairs in both modes.
PAIRS = [
    ("Body text on surface", "color-text", "color-surface", "text"),
    ("Body text on canvas", "color-text", "color-canvas", "text"),
    ("Body text in sidebar", "color-text", "color-surface-alt", "text"),
    ("Body text on hover row", "color-text", "color-surface-hover", "text"),
    ("Title on surface", "color-text-title", "color-surface", "text"),
    ("Title on canvas", "color-text-title", "color-canvas", "text"),
    ("Secondary on surface", "color-text-secondary", "color-surface", "text"),
    ("Secondary on canvas", "color-text-secondary", "color-canvas", "text"),
    ("Secondary in sidebar", "color-text-secondary", "color-surface-alt", "text"),
    ("Secondary on hover row", "color-text-secondary", "color-surface-hover", "text"),
    ("Tertiary / placeholder on surface", "color-text-tertiary", "color-surface", "text"),
    ("Tertiary on canvas", "color-text-tertiary", "color-canvas", "text"),
    ("Tertiary in sidebar", "color-text-tertiary", "color-surface-alt", "text"),
    ("Tertiary on menu (raised)", "color-text-tertiary", "color-surface-raised", "text"),
    ("Link / accent text on surface", "color-accent-text", "color-surface", "text"),
    ("Link / accent text on canvas", "color-accent-text", "color-canvas", "text"),
    ("Text on primary button", "color-on-accent", "color-accent", "text"),
    ("Text on primary button (hover)", "color-on-accent", "color-accent-hover", "text"),
    ("Text on primary button (pressed)", "color-on-accent", "color-accent-pressed", "text"),
    ("Selected tree row text on tint", "color-on-accent-tint", "color-accent-tint", "text"),
    ("Text on Save and publish", "color-on-accent", "color-positive", "text"),
    ("Text on Save and publish (hover)", "color-on-accent", "color-positive-hover", "text"),
    ("Text on danger button", "color-on-accent", "color-danger", "text"),
    ("Text on danger button (hover)", "color-on-accent", "color-danger-hover", "text"),
    ("Published badge", "color-on-positive-tint", "color-positive-tint", "text"),
    ("Draft badge", "color-on-warning-tint", "color-warning-tint", "text"),
    ("Error badge / summary", "color-on-danger-tint", "color-danger-tint", "text"),
    ("Error message on surface", "color-danger-text", "color-surface", "text"),
    ("Destructive menu item on raised", "color-danger-text", "color-surface-raised", "text"),
    ("Positive text on surface", "color-positive-text", "color-surface", "text"),
    ("Header link (unselected)", "color-header-text", "color-header-bg", "text"),
    ("Header link (hover fill)", "color-header-text-active", "color-header-hover", "text"),
    ("Header link (selected)", "color-header-text-active", "color-header-bg", "text"),
    ("Input border on surface", "color-border-control", "color-surface", "ui"),
    ("Input border on canvas (bare inputs)", "color-border-control", "color-canvas", "ui"),
    ("Input border (hover) on surface", "color-border-control-hover", "color-surface", "ui"),
    ("Checkbox/outlined button border on surface", "color-border-control", "color-surface", "ui"),
    ("Switch track (off) on surface", "color-border-control", "color-surface", "ui"),
    ("Switch knob (white) on its off track", "color-on-accent", "color-border-control", "ui"),
    ("Primary button fill vs surface", "color-accent", "color-surface", "ui"),
    ("Save and publish fill vs surface", "color-positive", "color-surface", "ui"),
    ("Selected tree bar (accent) vs sidebar", "color-accent", "color-surface-alt", "ui"),
    ("Selected tab underline vs surface", "color-accent", "color-surface", "ui"),
    ("Selected section bar vs header", "color-header-indicator", "color-header-bg", "ui"),
    ("Published dot vs surface", "color-positive", "color-surface", "ui"),
    ("Draft dot (warning) vs surface", "color-warning", "color-surface", "ui"),
    ("Invalid input border vs surface", "color-danger", "color-surface", "ui"),
    ("Tree caret vs sidebar", "color-text-tertiary", "color-surface-alt", "ui"),
    ("Focus ring vs surface", "color-focus", "color-surface", "focus"),
    ("Focus ring vs canvas", "color-focus", "color-canvas", "focus"),
    ("Focus ring vs sidebar", "color-focus", "color-surface-alt", "focus"),
    ("Focus ring vs selected tint", "color-focus", "color-accent-tint", "focus"),
    ("Focus ring in header", "color-focus-on-dark", "color-header-bg", "focus"),
    ("Focus ring vs primary fill (offset ring sits on surface)", "color-focus", "color-surface", "focus"),
    # The code editor (CodeEditorProperty): Monaco paints its own background, so its themes (zauber-vs, zauber-vs-dark)
    # draw the tokens it drew under 4.5:1 in these colours (ZA-1013)
    ("Code editor: Monaco's reds (an attribute's name)", "color-danger-text", "monaco-background", "text"),
    ("Code editor: Monaco's greys", "color-text-secondary", "monaco-background", "text"),
    ("Code editor: Monaco's dim blues", "color-accent-text", "monaco-background", "text"),
    ("Code editor: Monaco's greens (a comment)", "color-positive-text", "monaco-background", "text"),
]

# Colours that are not tokens but sit under them, per mode: Monaco's own vs and vs-dark backgrounds
EXTERNAL = {
    "light": {"monaco-background": "#FFFFFE"},
    "dark": {"monaco-background": "#1E1E1E"},
}


def parse(value):
    """CSS colour -> (r, g, b, a) with r, g, b in 0-255 and a in 0-1."""
    v = value.strip()
    m = re.fullmatch(r"#([0-9a-fA-F]{3,8})", v)
    if m:
        h = m.group(1)
        if len(h) in (3, 4):
            h = "".join(c * 2 for c in h)
        r, g, b = (int(h[i:i + 2], 16) for i in (0, 2, 4))
        a = int(h[6:8], 16) / 255 if len(h) == 8 else 1.0
        return r, g, b, a
    m = re.fullmatch(r"rgba?\(([^)]*)\)", v)
    if m:
        parts = [p.strip() for p in m.group(1).replace("/", ",").split(",")]
        r, g, b = (float(p) for p in parts[:3])
        a = float(parts[3].rstrip("%")) / (100 if parts[3].endswith("%") else 1) if len(parts) > 3 else 1.0
        return r, g, b, a
    raise ValueError("not a colour this script reads: %s" % value)


def over(top, bottom):
    """Composite top (r, g, b, a) over an opaque bottom (r, g, b)."""
    r, g, b, a = top
    return tuple(a * c + (1 - a) * d for c, d in zip((r, g, b), bottom))


def luminance(rgb):
    def lin(c):
        c /= 255
        return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4
    r, g, b = (lin(c) for c in rgb)
    return 0.2126 * r + 0.7152 * g + 0.0722 * b


def ratio(a, b):
    la, lb = sorted((luminance(a), luminance(b)), reverse=True)
    return (la + 0.05) / (lb + 0.05)


def hexof(rgb):
    return "#%02X%02X%02X" % tuple(int(round(c)) for c in rgb)


def solid(chain, mode):
    """Resolve 'a > b > c' (bottom-up) to an opaque rgb."""
    names = [n.strip() for n in chain.split(">")]
    base = parse(mode[names[0]])
    if base[3] < 1:
        raise ValueError("%s is translucent, so it needs something under it (write 'surface > %s')" % (names[0], names[0]))
    rgb = base[:3]
    for n in names[1:]:
        rgb = over(parse(mode[n]), rgb)
    return rgb


def shown(token, mode, rgb):
    value = mode[token]
    if parse(value)[3] < 1:
        return "`%s` %s (%s)" % (token, value, hexof(rgb))
    return "`%s` %s" % (token, hexof(rgb))


def measure(mode):
    rows = []
    for label, fg, bg, kind in PAIRS:
        back = solid(bg, mode)
        fore = over(parse(mode[fg]), back)
        criterion, minimum = CRITERIA[kind]
        r = ratio(fore, back)
        top = bg.split(">")[-1].strip()
        under = [n.strip() for n in bg.split(">")[:-1]]
        bcell = shown(top, mode, back) + ("".join(" over `%s`" % n for n in reversed(under)) if under else "")
        rows.append((label, shown(fg, mode, fore), bcell, criterion, minimum, r))
    return rows


def table(rows):
    out = ["| Pair | Foreground | Background | Criterion | Min | Ratio | Result |", "|---|---|---|---|---|---|---|"]
    for label, f, b, criterion, minimum, r in rows:
        rounded = float("%.2f" % r)
        out.append("| %s | %s | %s | %s | %.1f:1 | **%.2f:1** | %s |"
                   % (label, f, b, criterion, minimum, r, "Pass" if rounded >= minimum else "**Fail**"))
    return "\n".join(out)


def rewrite(md, light, dark):
    total = len(light) + len(dark)
    fails = sum(1 for rows in (light, dark) for row in rows if float("%.2f" % row[5]) < row[4])
    md = re.sub(r"\*\*Result: [^*]*\*\*",
                "**Result: %d pairs measured (%d per mode), %d failure%s.**" % (total, len(light), fails, "" if fails == 1 else "s"),
                md, count=1)
    for heading, rows in (("## Light", light), ("## Dark", dark)):
        pattern = re.compile(r"(%s\n\n)\| Pair \|.*?\n(?=\n|\Z)" % re.escape(heading), re.S)
        if not pattern.search(md):
            raise SystemExit("contrast.md has no '%s' table to rewrite" % heading)
        md = pattern.sub(lambda m: m.group(1) + table(rows) + "\n", md, count=1)
    return md


def main():
    args = sys.argv[1:]
    with io.open(os.path.join(TOKENS, "tokens.json"), encoding="utf-8") as f:
        tokens = json.load(f)
    light = measure(dict(tokens["light"], **EXTERNAL["light"]))
    dark = measure(dict(tokens["dark"], **EXTERNAL["dark"]))
    failed = False
    for name, rows in (("light", light), ("dark", dark)):
        for label, f, b, criterion, minimum, r in rows:
            mark = "FAIL" if float("%.2f" % r) < minimum else ("  <5" if r < 5 else "    ")
            failed |= mark == "FAIL"
            print("%s %-5s %6.2f:1  %s  (%s on %s)" % (mark, name, r, label, f, b))
    with io.open(CONTRAST_MD, encoding="utf-8") as f:
        md = f.read()
    new = rewrite(md, light, dark)
    if "--write" in args and new != md:
        with io.open(CONTRAST_MD, "w", encoding="utf-8", newline="\n") as f:
            f.write(new)
        print("wrote contrast.md")
    elif "--check" in args and new != md:
        print("PROBLEM: contrast.md is out of date: run contrast.py --write")
        failed = True
    if failed:
        sys.exit(1)
    print("contrast ok: %d pairs per mode" % len(PAIRS))


if __name__ == "__main__":
    main()
