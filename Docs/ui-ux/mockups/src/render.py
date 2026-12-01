"""Render the mock-up HTML pages to PNG.

    python Docs/ui-ux/mockups/src/render.py                      # every current page (html/ folders), @1x
    python Docs/ui-ux/mockups/src/render.py admin/html/p08-a*    # some pages (globs, relative to mockups/ or absolute)
    python Docs/ui-ux/mockups/src/render.py --2x ...             # also write @2x (gitignored: never commit them)
    python Docs/ui-ux/mockups/src/render.py --out DIR ...        # write the PNGs to DIR instead (for before/after checks)

Needs Python Playwright with Chromium (pip install playwright; python -m playwright install chromium).

Conventions (keep them, so every render matches the others):
  - <batch>/html/<name>.html renders to <batch>/png/<name>@1x.png; html-superseded and html-deferred to
    png-superseded and png-deferred. Those frozen folders are rendered only when named explicitly.
  - Viewport 1440x900; 390x844 when the page name contains "390"; 1280x800 when it contains "1280". Full-page screenshot, so tall pages
    (reference sheets) keep their height.
  - The HTML is the source. Light and dark are separate pages (data-zauber-theme on <html>, and the matching
    Radzen standard / standard-dark stylesheet). Edit both.
"""
import argparse
import glob
import os
import sys

from playwright.sync_api import sync_playwright

HERE = os.path.dirname(os.path.abspath(__file__))
MOCKUPS = os.path.dirname(HERE)


def pages(patterns):
    if not patterns:
        found = glob.glob(os.path.join(MOCKUPS, "html", "*.html"))
        found += glob.glob(os.path.join(MOCKUPS, "*", "html", "*.html"))
        return sorted(found)
    found = []
    for p in patterns:
        hits = glob.glob(p if os.path.isabs(p) else os.path.join(MOCKUPS, p))
        if not hits:
            sys.exit("no page matches %s" % p)
        found += [h for h in hits if h.endswith(".html")]
    return sorted(set(os.path.abspath(f) for f in found))


def target(html, scale, out_dir):
    name = os.path.splitext(os.path.basename(html))[0] + "@%dx.png" % scale
    if out_dir:
        return os.path.join(out_dir, name)
    folder = os.path.basename(os.path.dirname(html))  # html, html-superseded, html-deferred
    png = os.path.join(os.path.dirname(os.path.dirname(html)), folder.replace("html", "png", 1))
    return os.path.join(png, name)


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("pages", nargs="*")
    ap.add_argument("--2x", dest="two", action="store_true", help="also render @2x")
    ap.add_argument("--out", help="write PNGs to this folder instead of the batch png folder")
    args = ap.parse_args()
    todo = pages(args.pages)
    scales = [1, 2] if args.two else [1]
    if args.out:
        os.makedirs(args.out, exist_ok=True)
    with sync_playwright() as pw:
        browser = pw.chromium.launch()
        for scale in scales:
            contexts = {}
            for html in todo:
                base = os.path.basename(html)
                size = (390, 844) if "390" in base else (1280, 800) if "1280" in base else (1440, 900)
                if size not in contexts:
                    contexts[size] = browser.new_context(viewport={"width": size[0], "height": size[1]},
                                                         device_scale_factor=scale)
                page = contexts[size].new_page()
                page.goto("file:///" + html.replace("\\", "/"), wait_until="load")
                page.evaluate("document.fonts.ready")
                page.wait_for_timeout(150)
                out = target(html, scale, args.out)
                os.makedirs(os.path.dirname(out), exist_ok=True)
                page.screenshot(path=out, full_page=True)
                page.close()
                print(os.path.relpath(out, MOCKUPS if not args.out else args.out))
        browser.close()
    print("rendered %d page(s)" % (len(todo) * len(scales)))


if __name__ == "__main__":
    main()
