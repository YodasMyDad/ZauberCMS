using System.Text.Json;
using Microsoft.Playwright;

namespace ZauberCMS.Admin.E2E.Keyboard;

/// <summary>
/// A keyboard baseline: Tab from the top of a freshly loaded page and record each stop in order: where it is (header,
/// sidebar, workspace, dialog), what it is, whether <c>:focus-visible</c> applies, and whether focus shows. Focus
/// shows when the element's outline or box shadow, or its parent's (a ring drawn through :focus-within, ZA-741), differs
/// between focused and not (a resting shadow, such as a Radzen button's, is not an indicator): each stop's look is
/// compared after the focus has left it.
/// The walk stops a few stops into the workspace, or when the focus comes back round. When Tab cannot leave a stop (a
/// keyboard trap), the trap is recorded and the focus is moved to the next element by script, so the rest of the
/// order is still recorded.
/// </summary>
public static class KeyboardWalk
{
    public const int MaxStops = 40;
    public const int WorkspaceStops = 6;

    // The page-side helpers: how an element looks (outline, box shadow) once its transitions have finished
    private const string Helpers =
        """
        window.__e2eKeyboard ??= {
          async settle(el) {
            if (!el || !el.getAnimations) return;
            const done = Promise.all(el.getAnimations().map(a => a.finished.catch(() => null)));
            await Promise.race([done, new Promise(r => setTimeout(r, 1000))]);
          },
          look(el) {
            const s = getComputedStyle(el);
            const outline = s.outlineStyle !== 'none' && parseFloat(s.outlineWidth) > 0
              ? `${s.outlineStyle} ${s.outlineWidth} ${s.outlineColor}` : '';
            const boxShadow = s.boxShadow && s.boxShadow !== 'none' ? s.boxShadow : '';
            // A ring its parent draws through :focus-within counts too: Radzen's DataGrid rings the grid's box, not the
            // focused div.rz-data-grid-data (ZA-741; DataGridKeyboardTests checks that ring)
            const p = el.parentElement ? getComputedStyle(el.parentElement) : null;
            const around = p ? `${p.outlineStyle} ${p.outlineWidth} ${p.outlineColor}|${p.boxShadow}` : '';
            return { outline, boxShadow, around };
          },
          // Whether the previous stop's look changed now that the focus has left it (null: it is gone, or still focused)
          async previousChanged(current) {
            const previous = this.previous;
            if (!previous || previous.el === current || !previous.el.isConnected) return null;
            await this.settle(previous.el);
            const rest = this.look(previous.el);
            return rest.outline !== previous.focused.outline || rest.boxShadow !== previous.focused.boxShadow ||
              rest.around !== previous.focused.around;
          }
        };
        """;

    // The focused element, and whether the previous stop showed its focus
    private const string DescribeFocus =
        """
        async () => {
          const k = window.__e2eKeyboard;
          const el = document.activeElement;
          const onPage = el && el !== document.body && el !== document.documentElement;
          if (onPage) await k.settle(el);
          const previousIndicator = await k.previousChanged(onPage ? el : null);
          if (!onPage) { k.previous = null; return { previousIndicator, stop: null }; }
          const focused = k.look(el);
          k.previous = { el, focused };
          const region = el.closest('[role=dialog], .rz-dialog, .bm-container') ? 'dialog'
            : el.closest('.rz-header') ? 'header'
            : el.closest('.rz-sidebar') ? 'sidebar'
            : el.closest('.rz-body') ? 'workspace' : 'page';
          const name = (el.getAttribute('aria-label') || el.getAttribute('title') || el.textContent || el.value || el.getAttribute('placeholder') || '')
            .replace(/\s+/g, ' ').trim().slice(0, 60);
          const classes = [...el.classList].filter(c => !/[0-9a-f]{8}/i.test(c)).slice(0, 4).join('.');
          const rect = el.getBoundingClientRect();
          return {
            previousIndicator,
            stop: {
              region,
              element: el.tagName.toLowerCase() + (classes ? '.' + classes : ''),
              role: el.getAttribute('role') || '',
              name,
              focusVisible: el.matches(':focus-visible'),
              outline: focused.outline,
              boxShadow: focused.boxShadow,
              key: el.tagName + '|' + name + '|' + Math.round(rect.top) + '|' + Math.round(rect.left) + '|' + (el.getAttribute('aria-activedescendant') || '')
            }
          };
        }
        """;

    // At the end: take the focus off the last stop, to compare its look
    private const string FinishWalk =
        """
        async () => {
          const k = window.__e2eKeyboard;
          if (!k.previous) return null;
          k.previous.el.blur();
          return await k.previousChanged(null);
        }
        """;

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

    /// <summary>The stops in order, and why the walk ended.</summary>
    public static async Task<(List<FocusStop> Stops, string Ended)> RunAsync(IPage page)
    {
        await page.EvaluateAsync(Helpers);
        await page.Mouse.MoveAsync(0, 0);
        var stops = new List<FocusStop>();
        var (ended, lastStopFocused) = await WalkAsync(page, stops);

        // The last stop's indicator: compared once the focus is off it
        if (lastStopFocused && stops.Count > 0 && stops[^1].Indicator == null)
        {
            stops[^1] = stops[^1] with { Indicator = await page.EvaluateAsync<bool?>(FinishWalk) };
        }

        return (stops, ended);
    }

    // Why the walk ended, and whether the last stop recorded still has the focus
    private static async Task<(string Ended, bool LastStopFocused)> WalkAsync(IPage page, List<FocusStop> stops)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var inWorkspace = 0;
        string? last = null;
        for (var i = 0; i < MaxStops; i++)
        {
            await page.Keyboard.PressAsync("Tab");
            var stop = await NextStopAsync(page, stops, "");
            if (stop == null)
            {
                continue; // on the page itself (between the last stop and the first)
            }

            if (stop.Key == last)
            {
                // A keyboard trap: Tab stays on the stop. Record it and go on from the next element.
                var trapped = stops[^1];
                stops[^1] = trapped with { Note = "keyboard trap: Tab does not leave this stop" };
                if (!await page.EvaluateAsync<bool>(FocusNextOutside))
                {
                    return ($"keyboard trap at stop {trapped.Index}, nothing after it", true);
                }

                stop = await NextStopAsync(page, stops, $"reached by script: Tab could not leave stop {trapped.Index}");
                if (stop == null)
                {
                    continue;
                }
            }

            last = stop.Key;
            if (!seen.Add(stop.Key))
            {
                return ($"back to an earlier stop ({stop.Element} \"{stop.Name}\")", false);
            }

            stops.Add(stop);
            if (stop.Region is "workspace" or "dialog" && ++inWorkspace >= WorkspaceStops)
            {
                return ($"{WorkspaceStops} stops into the workspace", true);
            }
        }

        return ($"{MaxStops} presses of Tab", true);
    }

    // Describes the focused element (null: the page itself), and settles the previous stop's indicator
    private static async Task<FocusStop?> NextStopAsync(IPage page, List<FocusStop> stops, string note)
    {
        var result = await page.EvaluateAsync<JsonElement>(DescribeFocus);
        if (result.GetProperty("previousIndicator") is { ValueKind: JsonValueKind.True or JsonValueKind.False } changed &&
            stops.Count > 0 && stops[^1].Indicator == null)
        {
            stops[^1] = stops[^1] with { Indicator = changed.GetBoolean() };
        }

        if (result.GetProperty("stop") is not { ValueKind: JsonValueKind.Object } s)
        {
            return null;
        }

        return new FocusStop(stops.Count + 1, Text(s, "region"), Text(s, "element"), Text(s, "role"), Text(s, "name"),
            s.GetProperty("focusVisible").GetBoolean(), Text(s, "outline"), Text(s, "boxShadow"), null, Text(s, "key"), note);
    }

    private static string Text(JsonElement element, string name) => element.GetProperty(name).GetString() ?? "";
}

/// <summary>
/// One Tab stop. <see cref="Outline"/> and <see cref="BoxShadow"/> are its look while focused; <see cref="Indicator"/>
/// is whether either differs from its look unfocused (null: it could not be compared, the element went away).
/// </summary>
public sealed record FocusStop(
    int Index, string Region, string Element, string Role, string Name, bool FocusVisible, string Outline,
    string BoxShadow, bool? Indicator, string Key, string Note = "");
