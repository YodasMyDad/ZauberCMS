using Bunit;
using ZauberCMS.Components.Admin.Layout;
using ZauberCMS.Components.Tests.Shared;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// Modern .NET 11 Blazor setup across <c>App.razor</c>, <c>Routes.razor</c>, <c>ZauberNotFound.razor</c> and
/// <c>AdminReconnectModal</c>: <c>&lt;BasePath /&gt;</c>, <c>&lt;ResourcePreloader /&gt;</c>, <c>&lt;ImportMap /&gt;</c>
/// ahead of <c>&lt;HeadOutlet /&gt;</c>, admin viewport/charset meta tags, host scoped CSS loading, fixed
/// <c>IsAdmin</c> cascade, <c>NotFoundPage</c> routing, and token-styled localised SignalR reconnection UI.
/// </summary>
public class BlazorModernizationTests
{
    [Fact]
    public void App_razor_uses_modern_net11_head_components_and_reconnect_modal_order()
    {
        var app = ReadFile("ZauberCMS", "Components", "App.razor");

        Assert.Contains("<meta charset=\"utf-8\"/>", app, StringComparison.Ordinal);
        Assert.Contains("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1.0\"/>", app, StringComparison.Ordinal);
        Assert.Contains("<BasePath />", app, StringComparison.Ordinal);
        Assert.Contains("<ResourcePreloader />", app, StringComparison.Ordinal);
        Assert.DoesNotContain("<base href=", app, StringComparison.Ordinal);
        Assert.Contains("<CascadingValue Value=\"IsAdmin\" IsFixed=\"true\">", app, StringComparison.Ordinal);

        AssertInOrder(app,
            "<BasePath />",
            "<ResourcePreloader />",
            "<ImportMap />",
            "<HeadOutlet @rendermode=\"RenderModeForPage\" />",
            "ZauberCMS.Components.bundle.scp.css",
            "HostStylesheet",
            "@foreach (var style in PageStyles)",
            "<AdminReconnectModal />",
            "_framework/blazor.web.js");
    }

    [Fact]
    public void Routes_razor_uses_NotFoundPage_and_ZauberNotFound_protects_admin_and_delegates_frontend_404()
    {
        var routes = ReadFile("ZauberCMS", "Components", "Routes.razor");
        Assert.Contains("NotFoundPage=\"@typeof(ZauberNotFound)\"", routes, StringComparison.Ordinal);
        Assert.DoesNotContain("<NotFound>", routes, StringComparison.Ordinal);

        var notFound = ReadFile("ZauberCMS", "Components", "ZauberNotFound.razor");
        Assert.Contains("@page \"/_zauber/not-found\"", notFound, StringComparison.Ordinal);
        Assert.Contains("@attribute [AllowAnonymous]", notFound, StringComparison.Ordinal);
        Assert.Contains("Policy=\"@SectionPolicies.BackOffice\"", notFound, StringComparison.Ordinal);
        Assert.Contains("<ZauberCMS.Components.Admin.AdminNotFound />", notFound, StringComparison.Ordinal);
        Assert.Contains("<ZauberCMS.Components.Pages.EntryPage ForceNotFound=\"true\" />", notFound, StringComparison.Ordinal);
    }

    [Fact]
    public void AdminReconnectModal_renders_net11_contract_ids_accessible_dialog_and_localised_copy()
    {
        using var context = new AdminTestContext();
        var cut = context.Render<AdminReconnectModal>();

        var script = cut.Find("script[type=\"module\"]");
        Assert.Contains("AdminReconnectModal.razor.js", script.GetAttribute("src"), StringComparison.Ordinal);

        var dialog = cut.Find("dialog#components-reconnect-modal");
        Assert.Equal("alertdialog", dialog.GetAttribute("role"));
        // Native <dialog> gets modal semantics from showModal(); static aria-modal="true" on a closed <dialog>
        // would falsely trip admin-sidebar.js's overlay guard and block Ctrl+[.
        Assert.False(dialog.HasAttribute("aria-modal"));
        Assert.Equal("assertive", dialog.GetAttribute("aria-live"));
        Assert.False(string.IsNullOrWhiteSpace(dialog.GetAttribute("aria-label")));
        Assert.True(dialog.HasAttribute("data-nosnippet"));

        Assert.NotNull(cut.Find("#components-seconds-to-next-attempt"));
        Assert.Equal("Retry", cut.Find("button#components-reconnect-button").TextContent.Trim());
        Assert.Equal("Resume", cut.Find("button#components-resume-button").TextContent.Trim());
        Assert.Equal("Reload", cut.Find("button#components-reconnect-reload-button").TextContent.Trim());
        Assert.Equal("Reload", cut.Find("button#components-resume-reload-button").TextContent.Trim());
        Assert.Contains("Rejoining the server", cut.Find(".components-reconnect-first-attempt-visible").TextContent, StringComparison.Ordinal);
        Assert.Contains("Trying again in", cut.Find(".components-reconnect-repeated-attempt-visible").TextContent, StringComparison.Ordinal);
    }

    private static void AssertInOrder(string text, params string[] parts)
    {
        var at = -1;
        foreach (var part in parts)
        {
            var next = text.IndexOf(part, StringComparison.Ordinal);
            Assert.True(next >= 0, $"Not found: {part}");
            Assert.True(next > at, $"Out of order: {part}");
            at = next;
        }
    }

    private static string ReadFile(params string[] segments) =>
        File.ReadAllText(Path.Combine([RepositoryRoot(), .. segments]));

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "ZauberCMS.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("ZauberCMS.sln not found above the test output.");
    }
}
