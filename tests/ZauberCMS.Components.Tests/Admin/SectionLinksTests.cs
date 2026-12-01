using System.Security.Claims;
using Bunit;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ZauberCMS.Components.Admin.Layout;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Sections.Interfaces;
using ZauberCMS.Core.Shared;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// The header's section links (UI redesign R2.1, R2.13; guide Â§6.9, Â§7.1): real links with <c>aria-current</c>, the
/// drawer's icon-and-label tiles, and when the sections cannot be read, the error in their place with a Try again that
/// reads them again (A10).
/// </summary>
public class SectionLinksTests
{
    [Fact]
    public void Failure_shows_retry_and_retry_reloads()
    {
        using var context = new AdminTestContext();
        var calls = 0;
        context.Services.AddLogging();
        context.Services.AddSingleton<AuthenticationStateProvider>(new SignedIn());
        context.Services.AddSingleton(Fake<IBackOfficeAccessService>.Create((_, _) => ++calls == 1
            ? Task.FromException<IReadOnlyList<ISection>>(new InvalidOperationException("Database is down"))
            : Task.FromResult<IReadOnlyList<ISection>>([new TestSection("Content", "content", "/admin/content", "article"),
                new TestSection("Media", "media", "/admin/media", "photo_library")])));

        var links = context.Render<SectionLinks>(p => p.Add(l => l.CurrentSection, "media"));

        // The error in the links' place, said at once, with Try again (a secondary button, small: guide Â§6.1)
        var alert = links.Find("nav[aria-label=Sections] [role=alert]");
        Assert.Contains("The sections could not be shown", alert.TextContent, StringComparison.Ordinal);
        Assert.DoesNotContain("Database is down", links.Markup, StringComparison.Ordinal);
        Assert.Empty(links.FindAll("a"));
        var retry = links.Find("[role=alert] button");
        Assert.Equal("Try again", retry.TextContent.Replace("refresh", "", StringComparison.Ordinal).Trim());
        Assert.Contains("rz-variant-outlined", retry.ClassName, StringComparison.Ordinal);
        Assert.Equal(1, calls);

        retry.Click();

        // Read again: the links replace the error
        Assert.Equal(2, calls);
        Assert.Empty(links.FindAll("[role=alert]"));
        var anchors = links.FindAll("nav[aria-label=Sections] a");
        Assert.Equal(["Content", "Media"], anchors.Select(a => a.TextContent.Trim()));
        Assert.Equal(["/admin/content", "/admin/media"], anchors.Select(a => a.GetAttribute("href")));
        Assert.Null(anchors[0].GetAttribute("aria-current"));
        Assert.Equal("page", anchors[1].GetAttribute("aria-current"));
        Assert.Empty(links.FindAll("button"));
    }

    [Fact]
    public void The_sections_are_links_not_buttons_and_the_tiles_show_each_section_s_icon()
    {
        using var context = new AdminTestContext();
        context.Services.AddLogging();
        context.Services.AddSingleton<AuthenticationStateProvider>(new SignedIn());
        context.Services.AddSingleton(Fake<IBackOfficeAccessService>.Create((_, _) =>
            Task.FromResult<IReadOnlyList<ISection>>([new TestSection("Content", "content", "/admin/content", "article"),
                new PluginSection()])));

        var header = context.Render<SectionLinks>(p => p.Add(l => l.CurrentSection, "content"));
        var tiles = context.Render<SectionLinks>(p => p.Add(l => l.CurrentSection, "content").Add(l => l.Tiles, true));

        Assert.Empty(header.FindAll("button"));
        Assert.Equal("zauber-nav", header.Find("nav").ClassName);
        Assert.Equal(["Content", "Plugin"], header.FindAll("a").Select(a => a.TextContent.Trim()));
        Assert.Empty(header.FindAll("a .rzi"));

        Assert.Equal("zauber-drawer-sections", tiles.Find("nav").ClassName);
        var tileLinks = tiles.FindAll("a");
        Assert.Equal("page", tileLinks[0].GetAttribute("aria-current"));
        // A section that sets no icon shows ISection's own (apps); the icon is decoration, the name is the link's
        Assert.Equal(["article", "apps"], tileLinks.Select(a => a.QuerySelector(".rzi")!.TextContent.Trim()));
        Assert.All(tileLinks, a => Assert.Equal("true", a.QuerySelector(".rzi")!.GetAttribute("aria-hidden")));
        Assert.Equal(["Content", "Plugin"], tileLinks.Select(a => a.QuerySelector("span")!.TextContent.Trim()));
    }

    [Fact]
    public void A_plain_click_on_a_section_clears_the_tree_selection_and_a_click_for_a_new_tab_leaves_it()
    {
        using var context = new AdminTestContext();
        context.Services.AddLogging();
        context.Services.AddSingleton<AuthenticationStateProvider>(new SignedIn());
        context.Services.AddSingleton(Fake<IBackOfficeAccessService>.Create((_, _) =>
            Task.FromResult<IReadOnlyList<ISection>>([new TestSection("Content", "content", "/admin/content", "article")])));
        var tree = context.Services.GetRequiredService<TreeState>();

        var links = context.Render<SectionLinks>();
        tree.TreeValue = "selected";
        links.Find("a").Click(new MouseEventArgs { CtrlKey = true });
        Assert.Equal("selected", tree.TreeValue);

        links.Find("a").Click();
        Assert.Null(tree.TreeValue);
    }

    private sealed class SignedIn : AuthenticationStateProvider
    {
        public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
            Task.FromResult(new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.Name, "editor")], "Test"))));
    }

    private sealed class TestSection(string name, string alias, string indexUrl, string icon) : ISection
    {
        public string Name => name;
        public string Alias => alias;
        public string IndexUrl => indexUrl;
        public int SortOrder => 0;
        public string Icon => icon;
    }

    // A plugin's section that sets no icon
    private sealed class PluginSection : ISection
    {
        public string Name => "Plugin";
        public string Alias => "plugin";
        public string IndexUrl => "/admin/plugin";
        public int SortOrder => 9;
    }
}
