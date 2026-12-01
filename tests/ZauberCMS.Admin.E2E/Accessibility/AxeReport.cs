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
        var result = await page.RunAxe(new AxeRunOptions
        {
            RunOnly = new RunOnlyOptions { Type = "tag", Values = [.. Tags] },
            ResultTypes = [ResultType.Violations]
        });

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
