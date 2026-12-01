using System.Text.Json;
using Microsoft.Playwright;

namespace ZauberCMS.Admin.E2E.Keyboard;

/// <summary>
/// A keyboard baseline: Tab from the top of a freshly loaded page and record each stop in order (where it is: header,
/// sidebar, workspace, dialog; what it is; whether <c>:focus-visible</c> applies and whether anything shows it: an
/// outline or a box shadow). It stops a few stops into the workspace, or when focus comes back round. When Tab cannot
/// leave a stop (a keyboard trap), the trap is recorded and the walk moves the focus to the next element by script,
/// so the rest of the order is still recorded.
/// </summary>
public static class KeyboardWalk
{
    public const int MaxStops = 40;
    public const int WorkspaceStops = 6;

    private const string DescribeFocus =
        """
        () => {
          const el = document.activeElement;
          if (!el || el === document.body || el === document.documentElement) return null;
          const s = getComputedStyle(el);
          const region = el.closest('[role=dialog], .rz-dialog, .bm-container') ? 'dialog'
            : el.closest('.rz-header') ? 'header'
            : el.closest('.rz-sidebar') ? 'sidebar'
            : el.closest('.rz-body') ? 'workspace' : 'page';
          const name = (el.getAttribute('aria-label') || el.getAttribute('title') || el.textContent || el.value || el.getAttribute('placeholder') || '')
            .replace(/\s+/g, ' ').trim().slice(0, 60);
          const outline = s.outlineStyle !== 'none' && parseFloat(s.outlineWidth) > 0;
          const shadow = s.boxShadow && s.boxShadow !== 'none';
          const classes = [...el.classList].filter(c => !/[0-9a-f]{8}/i.test(c)).slice(0, 4).join('.');
          return {
            region,
            element: el.tagName.toLowerCase() + (classes ? '.' + classes : ''),
            role: el.getAttribute('role') || '',
            name,
            focusVisible: el.matches(':focus-visible'),
            outline: outline ? `${s.outlineStyle} ${s.outlineWidth} ${s.outlineColor}` : '',
            boxShadow: shadow ? s.boxShadow : '',
            indicator: outline || !!shadow,
            key: el.tagName + '|' + name + '|' + Math.round(el.getBoundingClientRect().top) + '|' + Math.round(el.getBoundingClientRect().left) + '|' + (el.getAttribute('aria-activedescendant') || '')
          };
        }
        """;

    /// <summary>The stops in order, and why the walk ended.</summary>
    // The next element Tab would reach after the focused one, outside it, in document order
    private const string FocusNextOutside =
        """
        () => {
          const current = document.activeElement;
          const next = [...document.querySelectorAll('a[href], button, input, select, textarea, [tabindex]')]
            .filter(e => e.tabIndex >= 0 && !e.disabled && e.getClientRects().length > 0 && !current.contains(e) &&
              (current.compareDocumentPosition(e) & Node.DOCUMENT_POSITION_FOLLOWING))[0];
          if (next) { next.focus(); }
          return !!next;
        }
        """;

    public static async Task<(List<FocusStop> Stops, string Ended)> RunAsync(IPage page)
    {
        var stops = new List<FocusStop>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var inWorkspace = 0;
        string? last = null;
        var note = "";
        await page.Mouse.MoveAsync(0, 0);
        for (var i = 0; i < MaxStops; i++)
        {
            await page.Keyboard.PressAsync("Tab");
            var focus = await page.EvaluateAsync<JsonElement?>(DescribeFocus);
            if (focus is not { ValueKind: JsonValueKind.Object } f)
            {
                continue; // on the page itself (between the last stop and the first)
            }

            var stop = new FocusStop(stops.Count + 1, Text(f, "region"), Text(f, "element"), Text(f, "role"),
                Text(f, "name"), f.GetProperty("focusVisible").GetBoolean(), Text(f, "outline"), Text(f, "boxShadow"),
                f.GetProperty("indicator").GetBoolean(), Text(f, "key"), note);
            note = "";

            if (stop.Key == last)
            {
                // A keyboard trap: Tab stays on the stop. Record it and go on from the next element.
                var trapped = stops[^1];
                stops[^1] = trapped with { Note = "keyboard trap: Tab does not leave this stop" };
                if (!await page.EvaluateAsync<bool>(FocusNextOutside))
                {
                    return (stops, $"keyboard trap at stop {trapped.Index}, nothing after it");
                }

                note = $"reached by script: Tab could not leave stop {trapped.Index}";
                last = null;
                await page.Keyboard.PressAsync("Shift");
                var moved = await page.EvaluateAsync<JsonElement?>(DescribeFocus);
                if (moved is not { ValueKind: JsonValueKind.Object } m)
                {
                    continue;
                }

                stop = new FocusStop(stops.Count + 1, Text(m, "region"), Text(m, "element"), Text(m, "role"),
                    Text(m, "name"), m.GetProperty("focusVisible").GetBoolean(), Text(m, "outline"), Text(m, "boxShadow"),
                    m.GetProperty("indicator").GetBoolean(), Text(m, "key"), note);
                note = "";
            }

            last = stop.Key;
            if (!seen.Add(stop.Key))
            {
                return (stops, $"back to an earlier stop ({stop.Element} \"{stop.Name}\")");
            }

            stops.Add(stop);
            if (stop.Region is "workspace" or "dialog" && ++inWorkspace >= WorkspaceStops)
            {
                return (stops, $"{WorkspaceStops} stops into the workspace");
            }
        }

        return (stops, $"{MaxStops} presses of Tab");
    }

    private static string Text(JsonElement element, string name) => element.GetProperty(name).GetString() ?? "";
}

public sealed record FocusStop(
    int Index, string Region, string Element, string Role, string Name, bool FocusVisible, string Outline,
    string BoxShadow, bool Indicator, string Key, string Note = "");
