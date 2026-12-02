using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;
using Microsoft.Playwright;

namespace ZauberCMS.Admin.E2E.Accessibility;

/// <summary>An axe-core run on a page, limited to WCAG 2.2 AA (Docs/ui-ux/UI-UX-GUIDE.md §9, §14.2): its violations.</summary>
public static class AxeReport
{
    public static readonly string[] Tags = ["wcag2a", "wcag2aa", "wcag21a", "wcag21aa", "wcag22aa"];

    public static async Task<List<AxeViolation>> RunAsync(IPage page)
    {
        await SettledAsync(page);
        var result = await page.RunAxe(Options());
        return Violations(result);
    }

    /// <summary>The violations inside one part of the page (the header, the sidebar): the rules that need the whole
    /// page, such as one main landmark, are the page run's.</summary>
    public static async Task<List<AxeViolation>> RunAsync(ILocator part)
    {
        await SettledAsync(part.Page);
        return Violations(await part.RunAxe(Options()));
    }

    // Axe measures colours as they are drawn at that moment: a dialog or popup still fading in fails color-contrast
    // (ZA-1207 in one test, ZA-1330 for every run). Every timed animation on the page ends first; a spinner's (it runs
    // for ever) and a scroll-driven one (the workspace band's) are not waited for.
    private static Task SettledAsync(IPage page) => page.WaitForFunctionAsync(
        "() => !document.getAnimations().some(a => a.playState === 'running' && a.timeline === document.timeline && " +
        "a.effect?.getComputedTiming().iterations !== Infinity)");

    /// <summary>The violations of the named rules only, whatever their tags (axe's landmark rules are best practices,
    /// outside the WCAG tags).</summary>
    public static async Task<List<AxeViolation>> RunRulesAsync(IPage page, params string[] rules) =>
        Violations(await page.RunAxe(new AxeRunOptions
        {
            RunOnly = new RunOnlyOptions { Type = "rule", Values = [.. rules] },
            ResultTypes = [ResultType.Violations]
        }));

    private static AxeRunOptions Options() => new()
    {
        RunOnly = new RunOnlyOptions { Type = "tag", Values = [.. Tags] },
        ResultTypes = [ResultType.Violations]
    };

    private static List<AxeViolation> Violations(AxeResult result)
    {
        return result.Violations
            .Select(v => new AxeViolation(v.Id, v.Impact, v.Help, v.HelpUrl,
                v.Nodes.Select(n => new AxeNode(n.Target?.ToString() ?? "", Shorten(n.Html))).ToList()))
            .OrderBy(v => v.Rule, StringComparer.Ordinal)
            .ToList();
    }

    private static string Shorten(string? html) =>
        html == null ? "" : html.Length <= 200 ? html : html[..200] + "…";
}

public sealed record AxeViolation(string Rule, string? Impact, string Help, string HelpUrl, List<AxeNode> Nodes);

public sealed record AxeNode(string Target, string Html);
