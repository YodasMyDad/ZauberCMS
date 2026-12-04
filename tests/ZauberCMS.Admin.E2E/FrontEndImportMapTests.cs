using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Components;

namespace ZauberCMS.Admin.E2E;

/// <summary>
/// Verifies that front-end pages omit ZauberCMS's back-office-only packages (BlazorMonaco, ZauberCMS.RTE,
/// ZauberCMS.Components, Radzen.Blazor, TinyMCE.Blazor) from <c>&lt;script type="importmap"&gt;</c>, while keeping
/// <c>_framework/</c>, the consumer site's own JS / collocated <c>.razor.js</c> modules, and third-party front-end
/// Razor class libraries intact, and keeping the full import map on <c>/admin</c>.
/// </summary>
public class FrontEndImportMapTests(AdminSite site)
{
    private static readonly string[] AlwaysOmittedPrefixes =
    [
        "_content/BlazorMonaco/",
        "_content/Radzen.Blazor/",
        "_content/TinyMCE.Blazor/",
        "_content/ZauberCMS.RTE/",
    ];

    [Fact]
    public void Filter_removes_zauber_admin_packages_from_imports_scopes_and_integrity_while_keeping_site_modules()
    {
        var source = new ImportMapDefinition(
            imports: new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["./_content/BlazorMonaco/jsInterop.js"] = "./_content/BlazorMonaco/jsInterop.aaa111.js",
                ["/_content/Radzen.Blazor/Radzen.Blazor.js"] = "/_content/Radzen.Blazor/Radzen.Blazor.bbb222.js",
                ["_content/TinyMCE.Blazor/TinyMce.Blazor.lib.module.js"] = "_content/TinyMCE.Blazor/TinyMce.Blazor.lib.module.ccc333.js",
                ["./_content/ZauberCMS.Components/Trees/BaseTree.razor.js"] = "./_content/ZauberCMS.Components/Trees/BaseTree.ddd444.razor.js",
                ["./_content/ZauberCMS.Components/ZauberCMS.Components.lib.module.js"] = "./_content/ZauberCMS.Components/ZauberCMS.Components.lll111.lib.module.js",
                ["./_content/zaubercms.rte/js/editor.js"] = "./_content/zaubercms.rte/js/editor.eee555.js",
                ["./_framework/blazor.web.js"] = "./_framework/blazor.web.fff666.js",
                ["./js/site.js"] = "./js/site.ggg777.js",
                ["./Pages/HomeView.razor.js"] = "./Pages/HomeView.hhh888.razor.js",
                ["./MySite.lib.module.js"] = "./MySite.iii999.lib.module.js",
                ["./_content/MyFrontEndLib/widget.js"] = "./_content/MyFrontEndLib/widget.jjj000.js",
                ["./_content/ZauberCMS.MyPlugin/front.js"] = "./_content/ZauberCMS.MyPlugin/front.kkk111.js",
            },
            scopes: new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.Ordinal)
            {
                ["./_content/ZauberCMS.RTE/"] = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["dompurify"] = "./_content/ZauberCMS.RTE/js/lib/purify.es.mjs",
                },
                ["./_content/MyFrontEndLib/"] = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["dep"] = "./_content/MyFrontEndLib/dep.123.js",
                    ["admin-only"] = "./_content/BlazorMonaco/jsInterop.aaa111.js",
                },
            },
            integrity: new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["./_content/BlazorMonaco/jsInterop.js"] = "sha256-monaco",
                ["./_content/BlazorMonaco/jsInterop.aaa111.js"] = "sha256-monaco",
                ["./_content/ZauberCMS.Components/Trees/BaseTree.ddd444.razor.js"] = "sha256-tree",
                ["./_content/ZauberCMS.Components/ZauberCMS.Components.lll111.lib.module.js"] = "sha256-pagescript",
                ["./_content/ZauberCMS.RTE/js/editor.eee555.js"] = "sha256-rte",
                ["./_framework/blazor.web.fff666.js"] = "sha256-blazor",
                ["./js/site.ggg777.js"] = "sha256-site",
                ["./_content/MyFrontEndLib/widget.jjj000.js"] = "sha256-widget",
                ["./_content/ZauberCMS.MyPlugin/front.kkk111.js"] = "sha256-plugin",
            });

        var filtered = FrontEndImportMap.Filter(source);

        Assert.NotNull(filtered);
        Assert.True(FrontEndImportMap.HasEntries(filtered));

        var imports = Assert.IsAssignableFrom<IReadOnlyDictionary<string, string>>(filtered.Imports);
        Assert.Equal(7, imports.Count);
        Assert.Contains("./_framework/blazor.web.js", imports.Keys);
        Assert.Contains("./_content/ZauberCMS.Components/ZauberCMS.Components.lib.module.js", imports.Keys);
        Assert.Contains("./js/site.js", imports.Keys);
        Assert.Contains("./Pages/HomeView.razor.js", imports.Keys);
        Assert.Contains("./MySite.lib.module.js", imports.Keys);
        Assert.Contains("./_content/MyFrontEndLib/widget.js", imports.Keys);
        Assert.Contains("./_content/ZauberCMS.MyPlugin/front.js", imports.Keys);
        Assert.All(imports.Keys, key => Assert.False(FrontEndImportMap.IsAdminAsset(key), key));

        var scopes = Assert.IsAssignableFrom<IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>>(filtered.Scopes);
        Assert.Single(scopes);
        Assert.True(scopes.TryGetValue("./_content/MyFrontEndLib/", out var keptScope));
        Assert.Single(keptScope);
        Assert.Equal("./_content/MyFrontEndLib/dep.123.js", keptScope["dep"]);

        var integrity = Assert.IsAssignableFrom<IReadOnlyDictionary<string, string>>(filtered.Integrity);
        Assert.Equal(5, integrity.Count);
        Assert.Contains("./_framework/blazor.web.fff666.js", integrity.Keys);
        Assert.Contains("./_content/ZauberCMS.Components/ZauberCMS.Components.lll111.lib.module.js", integrity.Keys);
        Assert.Contains("./js/site.ggg777.js", integrity.Keys);
        Assert.Contains("./_content/MyFrontEndLib/widget.jjj000.js", integrity.Keys);
        Assert.Contains("./_content/ZauberCMS.MyPlugin/front.kkk111.js", integrity.Keys);
    }

    [Fact]
    public void Filter_handles_null_and_admin_only_import_maps_and_caches_results()
    {
        Assert.Null(FrontEndImportMap.Filter(null));
        Assert.False(FrontEndImportMap.HasEntries(null));

        var adminOnly = new ImportMapDefinition(
            imports: new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["./_content/BlazorMonaco/jsInterop.js"] = "./_content/BlazorMonaco/jsInterop.aaa111.js",
            },
            scopes: null,
            integrity: new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["./_content/BlazorMonaco/jsInterop.aaa111.js"] = "sha256-monaco",
            });

        var filteredAdminOnly = FrontEndImportMap.Filter(adminOnly);
        Assert.NotNull(filteredAdminOnly);
        Assert.False(FrontEndImportMap.HasEntries(filteredAdminOnly));
        Assert.Same(filteredAdminOnly, FrontEndImportMap.Filter(adminOnly));

        var siteOnly = new ImportMapDefinition(
            imports: new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["./js/site.js"] = "./js/site.ggg777.js",
            },
            scopes: null,
            integrity: null);

        Assert.Same(siteOnly, FrontEndImportMap.Filter(siteOnly));
    }

    [Fact]
    public async Task Public_and_account_pages_omit_admin_packages_while_site_es_modules_still_import()
    {
        await using var context = await site.NewContextAsync(1280, 800, signedIn: false);
        var page = await context.NewPageAsync();
        var errors = new List<string>();
        page.Console += (_, msg) =>
        {
            if (string.Equals(msg.Type, "error", StringComparison.OrdinalIgnoreCase))
            {
                errors.Add(msg.Text);
            }
        };
        page.PageError += (_, message) => errors.Add(message);

        var loadedUrls = new List<string>();
        page.Response += (_, response) =>
        {
            if (response.Status == 200)
            {
                loadedUrls.Add(response.Url);
            }
        };

        await page.GotoAsync("/e2e-public-page");
        var publicMapJson = await page.Locator("script[type='importmap']").TextContentAsync();
        Assert.False(string.IsNullOrWhiteSpace(publicMapJson));

        using (var doc = JsonDocument.Parse(publicMapJson))
        {
            AssertNoAdminPackages(doc.RootElement);

            var imports = doc.RootElement.GetProperty("imports");
            Assert.True(imports.TryGetProperty("./_framework/blazor.web.js", out _),
                "Front-end import map must keep _framework/blazor.web.js");
            Assert.True(imports.TryGetProperty("./_content/ZauberCMS.Components/ZauberCMS.Components.lib.module.js", out _),
                "Front-end import map must keep _content/ZauberCMS.Components/ZauberCMS.Components.lib.module.js for <PageScript>");
            Assert.True(imports.TryGetProperty("./PublicSiteTestPage.razor.js", out var mappedModule),
                "Front-end import map must keep the host site's collocated .razor.js module");

            var fingerprintedPath = mappedModule.GetString();
            Assert.False(string.IsNullOrWhiteSpace(fingerprintedPath));
            Assert.NotEqual("./PublicSiteTestPage.razor.js", fingerprintedPath);

            // Prove Chromium resolves and executes the site's ES module through the filtered import map
            var pingResult = await page.EvaluateAsync<string>(
                "async () => (await import('./PublicSiteTestPage.razor.js')).ping()");
            Assert.Equal("public-module-ok", pingResult);

            var expectedSegment = fingerprintedPath.TrimStart('.', '/');
            Assert.Contains(loadedUrls, url => url.Contains(expectedSegment, StringComparison.Ordinal));
        }

        // Account pages (SSR outside /admin) also omit back-office packages from their import map
        await page.GotoAsync("/Account/Login");
        var accountMapJson = await page.Locator("script[type='importmap']").TextContentAsync();
        Assert.False(string.IsNullOrWhiteSpace(accountMapJson));
        using (var doc = JsonDocument.Parse(accountMapJson))
        {
            AssertNoAdminPackages(doc.RootElement);
            Assert.True(doc.RootElement.GetProperty("imports").TryGetProperty("./_framework/blazor.web.js", out _));
        }

        Assert.Empty(errors);
    }

    [Fact]
    public async Task Admin_pages_keep_full_import_map_for_back_office_packages()
    {
        await using var context = await site.NewContextAsync(1280, 800, signedIn: true);
        var page = await context.NewPageAsync();
        await page.GotoAsync("/admin/content");

        var adminMapJson = await page.Locator("script[type='importmap']").TextContentAsync();
        Assert.False(string.IsNullOrWhiteSpace(adminMapJson));

        using var doc = JsonDocument.Parse(adminMapJson);
        var importKeys = doc.RootElement.GetProperty("imports")
            .EnumerateObject()
            .Select(p => p.Name)
            .ToList();

        Assert.Contains(importKeys, k => k.StartsWith("./_content/ZauberCMS.Components/", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(importKeys, k => k.StartsWith("./_content/ZauberCMS.RTE/", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(importKeys, k => k.StartsWith("./_content/BlazorMonaco/", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(importKeys, k => k.StartsWith("./_content/Radzen.Blazor/", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(importKeys, k => k.Equals("./_framework/blazor.web.js", StringComparison.Ordinal));
    }

    private static void AssertNoAdminPackages(JsonElement root)
    {
        foreach (var sectionName in new[] { "imports", "integrity" })
        {
            if (!root.TryGetProperty(sectionName, out var section) || section.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            foreach (var entry in section.EnumerateObject())
            {
                foreach (var prefix in AlwaysOmittedPrefixes)
                {
                    Assert.DoesNotContain(prefix, entry.Name, StringComparison.OrdinalIgnoreCase);
                    if (entry.Value.ValueKind == JsonValueKind.String)
                    {
                        Assert.DoesNotContain(prefix, entry.Value.GetString()!, StringComparison.OrdinalIgnoreCase);
                    }
                }

                Assert.False(FrontEndImportMap.IsAdminAsset(entry.Name), entry.Name);
                if (entry.Value.ValueKind == JsonValueKind.String)
                {
                    Assert.False(FrontEndImportMap.IsAdminAsset(entry.Value.GetString()!), entry.Value.GetString());
                }
            }
        }
    }
}
