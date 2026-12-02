using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Radzen;
using ZauberCMS.Components.Seo;
using ZauberCMS.Components.Seo.Models;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Data.Interfaces;
using ZauberCMS.Core.Data.Models;
using ZauberCMS.Core.Data.Parameters;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Shared.Models;
using ContentItem = ZauberCMS.Core.Content.Models.Content;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// ZA-587 (Roadmap D452): the Sitemaps page saved its own copy of the whole list, so a second admin's save wrote back
/// the list as their page had loaded it and the first one's added, changed or deleted sitemap was lost. Each change is
/// now applied to the stored list, as Umbraco saves each item on its own; one that no longer fits it is refused.
/// </summary>
public class SitemapListTests
{
    private static readonly ServiceProvider TextServices = AdminRenderer.CreateServices(_ => { });
    private static IStringLocalizer<ZauberText> Text => TextServices.GetRequiredService<IStringLocalizer<ZauberText>>();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static readonly Guid Home = Guid.NewGuid();
    private static readonly Guid Shop = Guid.NewGuid();
    private static readonly Guid Blog = Guid.NewGuid();

    [Fact]
    public async Task ZA587_two_admins_changes_to_different_sitemaps_both_stay()
    {
        var store = new GlobalDataStore();
        store.Set([Sitemap("Main", Home)]);
        // Both admins have the page open with one sitemap; the first adds one
        Assert.True((await SeoSitemapList.AddAsync(store.Service, Text, Sitemap("Shop", Shop), Ct)).Success);

        // The second, whose page still shows only Main, renames it: the first one's sitemap stays
        var renamed = await SeoSitemapList.ReplaceAsync(store.Service, Text, Sitemap("Main", Home), Sitemap("Main site", Home), Ct);

        Assert.True(renamed.Success, string.Join("; ", renamed.Messages.Select(m => m.Message)));
        Assert.Equal([("Main site", "main-site"), ("Shop", "shop")], store.Get().Select(s => (s.Name!, s.FileName!)));
        Assert.Equal(store.Get().Select(s => s.Name), renamed.Entity!.Select(s => s.Name));

        // And deleting Shop from a page that never showed it leaves the rename
        Assert.True((await SeoSitemapList.DeleteAsync(store.Service, Text, Shop, Ct)).Success);
        Assert.Equal(["Main site"], store.Get().Select(s => s.Name!));
        // One already gone is not an error, and changes nothing
        Assert.True((await SeoSitemapList.DeleteAsync(store.Service, Text, Shop, Ct)).Success);
        Assert.Equal(["Main site"], store.Get().Select(s => s.Name!));
    }

    [Fact]
    public async Task ZA587_an_edit_of_a_sitemap_deleted_meanwhile_is_refused_and_not_saved_again()
    {
        var store = new GlobalDataStore();
        store.Set([Sitemap("Main", Home)]);
        Assert.True((await SeoSitemapList.DeleteAsync(store.Service, Text, Home, Ct)).Success);
        var saves = store.Saves;

        var edited = await SeoSitemapList.ReplaceAsync(store.Service, Text, Sitemap("Main", Home), Sitemap("Main page", Home), Ct);

        Assert.False(edited.Success);
        Assert.Equal("The sitemap Main is no longer there: someone else deleted it. The list shows the sitemaps as they are now.",
            Assert.Single(edited.Messages).Message);
        Assert.Empty(store.Get());
        Assert.Equal(saves, store.Saves);
    }

    [Fact]
    public async Task ZA587_a_root_page_or_a_file_name_another_sitemap_has_is_refused()
    {
        var store = new GlobalDataStore();
        store.Set([Sitemap("Blog", Home)]);

        // Another admin made a sitemap for the root page since this page loaded
        var sameRoot = await SeoSitemapList.AddAsync(store.Service, Text, Sitemap("Shop", Home), Ct);
        Assert.False(sameRoot.Success);
        Assert.Equal(Text["seo_sitemapContentExists"].Value, Assert.Single(sameRoot.Messages).Message);

        // Two names that make one file wrote one file, each over the other's
        var sameFile = await SeoSitemapList.AddAsync(store.Service, Text, Sitemap("BLOG", Shop), Ct);
        Assert.False(sameFile.Success);
        var message = Assert.Single(sameFile.Messages);
        Assert.Equal(("Another sitemap writes the file /blog.xml. Give this one another name.", nameof(SeoSitemap.Name)),
            (message.Message, message.Field));

        var noFile = await SeoSitemapList.AddAsync(store.Service, Text, Sitemap("!!!", Blog), Ct);
        Assert.False(noFile.Success);
        Assert.Equal(nameof(SeoSitemap.Name), Assert.Single(noFile.Messages).Field);

        // Its own file name is not taken: a sitemap moved to another root keeps its name
        var moved = await SeoSitemapList.ReplaceAsync(store.Service, Text, Sitemap("Blog", Home), Sitemap("Blog", Blog), Ct);
        Assert.True(moved.Success, string.Join("; ", moved.Messages.Select(m => m.Message)));
        Assert.Equal([(Blog, "blog")], store.Get().Select(s => (s.RootContentId, s.FileName!)));

        // Nor a root another sitemap takes in the same edit
        store.Set([Sitemap("Blog", Blog), Sitemap("Shop", Shop)]);
        var taken = await SeoSitemapList.ReplaceAsync(store.Service, Text, Sitemap("Blog", Blog), Sitemap("Blog", Shop), Ct);
        Assert.False(taken.Success);
        Assert.Equal(Text["seo_sitemapContentExists"].Value, Assert.Single(taken.Messages).Message);
    }

    [Fact]
    public async Task ZA587_the_list_is_read_as_stored_and_saved_without_a_copy_of_each_root_page()
    {
        var store = new GlobalDataStore();
        var old = Sitemap("Main", Home);
        old.RootContent = new ContentItem { Name = "The whole home page" };
        store.Set([old]);

        Assert.True((await SeoSitemapList.AddAsync(store.Service, Text, Sitemap("Shop", Shop), Ct)).Success);

        // Never a server's cached copy: another server of a farm without Redis may have changed it
        Assert.All(store.Reads, cached => Assert.False(cached));
        Assert.DoesNotContain("The whole home page", store.Data, StringComparison.Ordinal);
        Assert.Equal(["Main", "Shop"], store.Get().Select(s => s.Name!));
    }

    [Fact]
    public async Task ZA587_a_stored_list_that_cannot_be_read_is_never_saved_over()
    {
        var store = new GlobalDataStore();
        store.SetRaw("{ not a list");

        Assert.Null(await SeoSitemapList.ReadAsync(store.Service, Ct));
        var added = await SeoSitemapList.AddAsync(store.Service, Text, Sitemap("Shop", Shop), Ct);

        Assert.False(added.Success);
        Assert.Equal("The stored sitemaps could not be read, so nothing was changed.", Assert.Single(added.Messages).Message);
        Assert.Equal("{ not a list", store.Data);
        Assert.Equal(0, store.Saves);
    }

    [Theory]
    [InlineData("Блог")] // the slug keeps a-z, 0-9, - and _ only
    [InlineData("- _ -")]
    [InlineData("!!!")]
    public void ZA587_a_name_that_makes_no_file_name_is_refused_in_the_panel(string name) =>
        Assert.Equal("The name needs a letter from a to z or a digit: the sitemap's file is named after it.",
            SeoSitemapList.NameRefusal(Text, name, []));

    [Fact]
    public void ZA587_a_name_whose_file_another_sitemap_writes_is_refused_in_the_panel()
    {
        Assert.Equal("Another sitemap writes the file /blog.xml. Give this one another name.",
            SeoSitemapList.NameRefusal(Text, "BLOG", ["main", "blog"]));
        Assert.Null(SeoSitemapList.NameRefusal(Text, "Blog posts", ["main", "blog"]));
    }

    // The page applies each change to the stored list through SeoSitemapList and then asks this server's generator
    // for a run (ZA-586); the panel gets the other sitemaps' file names (D452)
    [Fact]
    public void ZA587_the_sitemaps_page_never_saves_its_own_copy_of_the_list()
    {
        var root = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(root, "ZauberCMS.sln")))
        {
            root = Path.GetDirectoryName(root)!;
        }

        var page = File.ReadAllText(Path.Combine(root, "ZauberCMS.Components", "Seo", "SeoSitemaps.razor"));
        Assert.DoesNotContain("SaveGlobalDataAsync", page, StringComparison.Ordinal);
        foreach (var change in new[] { "SeoSitemapList.AddAsync(", "SeoSitemapList.ReplaceAsync(", "SeoSitemapList.DeleteAsync(" })
        {
            Assert.Contains(change, page, StringComparison.Ordinal);
        }

        Assert.Matches(@"if \(saveResult\.Success\)\s*\{[^}]*SitemapGenerator\.RequestRun\(\);", page);
        Assert.Equal(2, page.Split("nameof(NewSitemap.TakenFileNames)").Length - 1);
    }

    // ZA-1216: a released version could save two sitemaps with one website root (ZA-427: the panel edited the list's own
    // row). The page keys its rows by the root, so it could not be drawn ("More than one sibling … has the same key
    // value"), and the repeat could not be deleted from it
    [Fact]
    public async Task ZA1216_a_repeated_website_root_is_read_once_and_the_next_change_saves_the_list_without_it()
    {
        var store = new GlobalDataStore();
        store.Set([Sitemap("Main", Home), Sitemap("Main copy", Home), Sitemap("Shop", Shop)]);

        // The first stored for each root, whoever reads (the page, a change, the generator)
        Assert.Equal(["Main", "Shop"], (await SeoSitemapList.ReadAsync(store.Service, Ct))!.Select(s => s.Name!));
        Assert.True((await SeoSitemapList.DeleteAsync(store.Service, Text, Shop, Ct)).Success);
        Assert.Equal(["Main"], store.Get().Select(s => s.Name!));
    }

    [Fact]
    public async Task ZA1216_the_sitemaps_page_draws_a_stored_list_with_a_repeated_root()
    {
        var store = new GlobalDataStore();
        store.Set([Sitemap("Main", Home), Sitemap("Main copy", Home), Sitemap("Shop", Shop)]);

        var html = await AdminRenderer.RenderAsync<SeoSitemaps>(services =>
        {
            services.AddRadzenComponents();
            services.AddSingleton(store.Service);
            services.AddSingleton(Fake<ZauberCMS.Core.Content.Interfaces.IContentService>.Create((method, _) =>
                method.Name == nameof(ZauberCMS.Core.Content.Interfaces.IContentService.GetContentAsync)
                    ? Task.FromResult<ContentItem?>(new ContentItem { Name = "Home" })
                    : throw new InvalidOperationException($"{method.Name} was not expected")));
            services.AddSingleton(provider => new ZauberCMS.Components.Seo.Startup.SitemapGeneratorService(
                Microsoft.Extensions.Logging.Abstractions.NullLogger<ZauberCMS.Components.Seo.Startup.SitemapGeneratorService>.Instance,
                Fake<Microsoft.AspNetCore.Hosting.IWebHostEnvironment>.Create((method, _) => throw new InvalidOperationException($"{method.Name} was not expected")),
                provider, Microsoft.Extensions.Options.Options.Create(new ZauberCMS.Core.Settings.ZauberSettings())));
        });

        // One row a root, in both lists (the table and the stacked list), each control's id its own
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(html, $"id=\"sitemapOpen-{Home}\""));
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(html, $"id=\"sitemapOpenNarrow-{Home}\""));
        Assert.Contains("Main", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Main copy", html, StringComparison.Ordinal);
        Assert.Contains($"id=\"sitemapOpen-{Shop}\"", html, StringComparison.Ordinal);
    }

    private static SeoSitemap Sitemap(string name, Guid root) => new()
    {
        Name = name, Domain = "https://example.com", RootContentId = root, ContentTypeIds = [Guid.NewGuid()],
        FileName = SeoSitemapList.FileNameOf(name)
    };

    /// <summary>The stored <c>GlobalData</c> row of the sitemaps, as <see cref="IDataService"/> reads and saves it.</summary>
    private sealed class GlobalDataStore
    {
        public string? Data { get; private set; }
        public int Saves { get; private set; }
        public List<bool> Reads { get; } = [];

        public void Set(List<SeoSitemap> sitemaps) => Data = JsonSerializer.Serialize(sitemaps);

        public void SetRaw(string data) => Data = data;

        public List<SeoSitemap> Get() => JsonSerializer.Deserialize<List<SeoSitemap>>(Data!)!;

        public IDataService Service => Fake<IDataService>.Create((method, args) =>
        {
            switch (method.Name)
            {
                case nameof(IDataService.GetGlobalDataAsync):
                    var get = (GetGlobalDataParameters)args![0]!;
                    Assert.Equal(SeoConstants.SeoSitemapName, get.Alias);
                    Reads.Add(get.Cached);
                    return Task.FromResult<GlobalData?>(Data == null ? null : new GlobalData { Alias = get.Alias, Data = Data });
                case nameof(IDataService.SaveGlobalDataAsync):
                    var save = (SaveGlobalDataParameters)args![0]!;
                    Assert.Equal(SeoConstants.SeoSitemapName, save.Alias);
                    Data = save.Data;
                    Saves++;
                    return Task.FromResult(new HandlerResult<GlobalData> { Success = true });
                default:
                    throw new InvalidOperationException($"{method.Name} was not expected");
            }
        });
    }
}
