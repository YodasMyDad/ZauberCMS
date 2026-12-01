using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ZauberCMS.Core.Content;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Content.Services;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Languages.Models;
using ZauberCMS.Core.Middleware;
using ZauberCMS.Core.Settings;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Tests.Infrastructure;
using ContentItem = ZauberCMS.Core.Content.Models.Content;

namespace ZauberCMS.Core.Tests.Content;

/// <summary>
/// UI redesign R3.12 (SB1): the preview of a page's saved draft (<see cref="IContentService.GetContentPreviewAsync"/>,
/// <c>/admin/content/preview/{id}</c>). It shows the draft, its blocks' drafts and the language the page has, and the
/// live site never shows any of it.
/// </summary>
public class ContentPreviewTests : IAsyncLifetime
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private TestSite _site = null!;
    private ContentType _pageType = null!;
    private ContentType _blockType = null!;

    public async ValueTask InitializeAsync()
    {
        _site = await TestSite.CreateAsync();
        _pageType = await CreateTypeAsync("previewPage", isElementType: false, TextBox("title"), BlockList("blocks"));
        _blockType = await CreateTypeAsync("previewBlock", isElementType: true, TextBox("text"), BlockList("children"));
    }

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    // ---- The addresses ----

    [Fact]
    public void The_preview_addresses_and_tab_name_are_built_from_the_page_id()
    {
        var id = Guid.Parse("0193b2c4-5e6f-7a81-9b2c-3d4e5f6a7b8c");

        Assert.Equal("/admin/content/preview/0193b2c4-5e6f-7a81-9b2c-3d4e5f6a7b8c", ContentPreview.Url(id));
        Assert.Equal("/admin/content/preview/0193b2c4-5e6f-7a81-9b2c-3d4e5f6a7b8c/page", ContentPreview.PageUrl(id));
        Assert.Equal("zauberpreview-0193b2c45e6f7a819b2c3d4e5f6a7b8c", ContentPreview.WindowName(id));
        Assert.Equal("/admin/content/preview/{Id:guid}", ContentPreview.Route);
        Assert.Equal("/admin/content/preview/{Id:guid}/page", ContentPreview.PageRoute);
    }

    [Theory]
    [InlineData("/admin/content/preview/0193b2c4-5e6f-7a81-9b2c-3d4e5f6a7b8c", true)]
    [InlineData("/admin/content/preview/0193b2c4-5e6f-7a81-9b2c-3d4e5f6a7b8c/", true)]
    [InlineData("/ADMIN/Content/Preview/0193b2c4-5e6f-7a81-9b2c-3d4e5f6a7b8c/page", true)]
    [InlineData("https://example.test/admin/content/preview/0193b2c4-5e6f-7a81-9b2c-3d4e5f6a7b8c?x=1", true)]
    [InlineData("/admin/content/preview", false)]
    [InlineData("/admin/content/preview/not-a-page", false)]
    [InlineData("/admin/content/preview/0193b2c4-5e6f-7a81-9b2c-3d4e5f6a7b8c/other", false)]
    [InlineData("/admin/content/previews", false)]
    [InlineData("/admin/content", false)]
    [InlineData("/admin/content/updatecontent/0193b2c4-5e6f-7a81-9b2c-3d4e5f6a7b8c", false)]
    [InlineData("/preview", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Only_the_preview_addresses_are_preview_paths(string? path, bool expected) =>
        Assert.Equal(expected, ContentPreview.IsPreviewPath(path));

    [Theory]
    [InlineData("/admin/content/preview/0193b2c4-5e6f-7a81-9b2c-3d4e5f6a7b8c/page", true)]
    [InlineData("/admin/content/preview/0193b2c4-5e6f-7a81-9b2c-3d4e5f6a7b8c/page/", true)]
    [InlineData("/Admin/Content/Preview/0193B2C4-5E6F-7A81-9B2C-3D4E5F6A7B8C/Page", true)]
    [InlineData("/admin/content/preview/0193b2c4-5e6f-7a81-9b2c-3d4e5f6a7b8c", false)]
    [InlineData("/admin/content/preview/0193b2c4-5e6f-7a81-9b2c-3d4e5f6a7b8c/other", false)]
    [InlineData("/admin/content/preview/0193b2c4-5e6f-7a81-9b2c-3d4e5f6a7b8c/page/more", false)]
    [InlineData("/admin/content/preview/not-a-page/page", false)]
    [InlineData("/about/0193b2c4-5e6f-7a81-9b2c-3d4e5f6a7b8c/page", false)]
    public void Only_the_frame_address_names_a_page(string path, bool expected)
    {
        Assert.Equal(expected, ContentPreview.TryGetPageContentId(new PathString(path), out var id));
        Assert.Equal(expected ? Guid.Parse("0193b2c4-5e6f-7a81-9b2c-3d4e5f6a7b8c") : Guid.Empty, id);
    }

    // ---- The lookup ----

    [Fact]
    public async Task The_preview_shows_the_saved_draft_and_the_live_site_keeps_the_published_page()
    {
        var page = await SavePageAsync(NewPage("Live name", "Live title"));
        var url = (await LoadAsync(page.Id)).Url!;
        // Looked up live first, so a cache entry exists that the preview must not change
        Assert.Equal("Live title", (await LiveAsync(url)).Content!.GetValue<string>("title"));

        var draft = await LoadAsync(page.Id);
        draft.Name = "Draft name";
        SetValue(draft, "title", "Draft title");
        Assert.True((await SaveTreeAsync(draft, [], draftOnly: true)).Success);

        var preview = await PreviewAsync(page.Id);
        Assert.Equal(page.Id, preview.Content!.Id);
        Assert.Equal("Draft name", preview.Content.Name);
        Assert.Equal("Draft title", preview.Content.GetValue<string>("title"));
        Assert.True(preview.Content.IsPreview);
        Assert.False(preview.LanguageIsoCode.IsNullOrWhiteSpace());

        // The live page, by its address, is the published one: nothing of the draft reached it
        var live = await LiveAsync(url);
        Assert.Equal("Live name", live.Content!.Name);
        Assert.Equal("Live title", live.Content.GetValue<string>("title"));
        Assert.False(live.Content.IsPreview);

        // A second Save only shows at once: the preview is never cached
        var second = await LoadAsync(page.Id);
        SetValue(second, "title", "Second draft");
        Assert.True((await SaveTreeAsync(second, [], draftOnly: true)).Success);
        Assert.Equal("Second draft", (await PreviewAsync(page.Id)).Content!.GetValue<string>("title"));
    }

    [Fact]
    public async Task A_page_that_was_never_published_is_previewed_as_it_is_saved()
    {
        var page = NewPage("Upcoming", "Not live yet");
        page.Published = false;
        await SavePageAsync(page);

        var preview = await PreviewAsync(page.Id);

        Assert.Equal("Not live yet", preview.Content!.GetValue<string>("title"));
        Assert.True(preview.Content!.IsPreview);
        Assert.Null((await LiveAsync((await LoadAsync(page.Id)).Url!)).Content);
    }

    [Fact]
    public async Task A_page_in_the_recycle_bin_a_block_or_no_page_has_no_preview()
    {
        var block = NewBlock("a block");
        var page = await SavePageAsync(NewPage("With a block", "x", blocks: [block]), [block]);
        var binned = await SavePageAsync(NewPage("Binned", "x"));
        using (var scope = _site.CreateScope())
        {
            var deleted = await scope.ServiceProvider.GetRequiredService<IContentService>().DeleteContentAsync(
                new DeleteContentParameters { ContentId = binned.Id, MoveToRecycleBin = true }, Ct);
            Assert.True(deleted.Success, TestSite.Describe(deleted.Messages));
        }

        Assert.NotNull((await PreviewAsync(page.Id)).Content);
        Assert.Null((await PreviewAsync(binned.Id)).Content);
        Assert.Null((await PreviewAsync(block.Id)).Content);
        Assert.Null((await PreviewAsync(Guid.NewGuid())).Content);
    }

    [Fact]
    public async Task The_preview_s_blocks_are_their_saved_drafts_and_only_those_switched_on()
    {
        var child = NewBlock("child live");
        var first = NewBlock("first live");
        var second = NewBlock("second live");
        var third = NewBlock("third", child);
        var page = await SavePageAsync(NewPage("Blocks", "x", blocks: [first, second, third]), [child, first, second, third]);

        // Save only: the first block edited, the second switched off, a new one added, the nested child edited
        var added = NewBlock("added in draft");
        var draftPage = await LoadAsync(page.Id);
        SetValue(draftPage, "blocks", Ids(first, second, third, added));
        var draftFirst = await LoadAsync(first.Id);
        SetValue(draftFirst, "text", "first draft");
        var draftSecond = await LoadAsync(second.Id);
        draftSecond.Published = false;
        var draftChild = await LoadAsync(child.Id);
        SetValue(draftChild, "text", "child draft");
        var saved = await SaveTreeAsync(draftPage, [draftFirst, draftSecond, draftChild, added], draftOnly: true);
        Assert.True(saved.Success, TestSite.Describe(saved.Messages));

        var preview = (await PreviewAsync(page.Id)).Content!;
        var previewBlocks = (await WithContentService(s => preview.GetBlocks("blocks", s))).ToList();
        Assert.Equal(["first draft", "third", "added in draft"], previewBlocks.Select(b => b.GetValue<string>("text")));
        Assert.All(previewBlocks, b => Assert.True(b.IsPreview));
        var nested = await WithContentService(s => previewBlocks[1].GetBlocks("children", s));
        Assert.Equal(["child draft"], nested.Select(b => b.GetValue<string>("text")));

        // The live page's blocks are the published ones
        var live = (await LiveAsync((await LoadAsync(page.Id)).Url!)).Content!;
        var liveBlocks = (await WithContentService(s => live.GetBlocks("blocks", s))).ToList();
        Assert.Equal(["first live", "second live", "third"], liveBlocks.Select(b => b.GetValue<string>("text")));
        Assert.All(liveBlocks, b => Assert.False(b.IsPreview));
        var liveNested = await WithContentService(s => liveBlocks[2].GetBlocks("children", s));
        Assert.Equal(["child live"], liveNested.Select(b => b.GetValue<string>("text")));
    }

    [Fact]
    public async Task The_preview_follows_the_draft_s_internal_redirect_to_that_page_s_draft()
    {
        var target = NewPage("Target", "Target live");
        target.Published = false;
        await SavePageAsync(target);
        var page = await SavePageAsync(NewPage("Redirecting", "Own title"));

        var draft = await LoadAsync(page.Id);
        draft.InternalRedirectId = target.Id;
        Assert.True((await SaveTreeAsync(draft, [], draftOnly: true)).Success);

        var preview = await PreviewAsync(page.Id);
        Assert.Equal(target.Id, preview.Content!.Id);
        Assert.Equal("Target live", preview.Content.GetValue<string>("title"));
        Assert.True(preview.Content.IsPreview);
        // The live page has no redirect: it shows itself
        Assert.Equal(page.Id, (await LiveAsync((await LoadAsync(page.Id)).Url!)).Content!.Id);
    }

    // ZA-810: a page took the language of the root-most page above it that has one, not the nearest
    [Fact]
    public async Task ZA810_a_page_takes_the_language_of_its_nearest_ancestor_on_the_site_and_in_the_preview()
    {
        var english = await AddLanguageAsync("en-GB");
        var french = await AddLanguageAsync("fr-FR");
        var root = await SavePageAsync(NewPage("Root", "x"));
        var section = await SavePageAsync(NewPage("Section", "x", parentId: root.Id));
        var page = await SavePageAsync(NewPage("Page", "x", parentId: section.Id));
        await UpdateRowAsync(root.Id, row => row.LanguageId = english);
        await UpdateRowAsync(section.Id, row => row.LanguageId = french);

        Assert.Equal("fr-FR", (await LiveAsync((await LoadAsync(page.Id)).Url!)).LanguageIsoCode);
        Assert.Equal("fr-FR", (await PreviewAsync(page.Id)).LanguageIsoCode);
        // The page's own language wins over its ancestors'
        await UpdateRowAsync(page.Id, row => row.LanguageId = english);
        ClearCache(nameof(ZauberCMS.Core.Content.Models.Content));
        Assert.Equal("en-GB", (await PreviewAsync(page.Id)).LanguageIsoCode);
    }

    [Fact]
    public async Task The_preview_is_on_no_domain_so_a_domain_s_language_does_not_apply()
    {
        var german = await AddLanguageAsync("de-DE");
        var root = await SavePageAsync(NewPage("Root", "x"));
        var page = await SavePageAsync(NewPage("Page", "x", parentId: root.Id));
        await _site.QueryDatabaseAsync(async db =>
        {
            db.Domains.Add(new Domain { Url = "example.test", ContentId = root.Id, LanguageId = german });
            return await db.SaveChangesAsync(Ct);
        });
        ClearCache(nameof(Domain));
        var url = (await LoadAsync(page.Id)).Url!;

        Assert.Equal("de-DE", (await LiveAsync(url, "http://example.test/" + url)).LanguageIsoCode);
        var onNoDomain = (await LiveAsync(url, "http://elsewhere.test/" + url)).LanguageIsoCode;
        Assert.NotEqual("de-DE", onNoDomain);
        Assert.Equal(onNoDomain, (await PreviewAsync(page.Id)).LanguageIsoCode);
    }

    // ---- The frame's request: CultureMiddleware ----

    [Fact]
    public async Task The_frame_s_request_keeps_the_preview_in_the_page_s_language_for_a_user_who_may_open_Content()
    {
        var french = await AddLanguageAsync("fr-FR");
        var page = await SavePageAsync(NewPage("Page", "Live"));
        await UpdateRowAsync(page.Id, row => row.LanguageId = french);
        var draft = await LoadAsync(page.Id);
        SetValue(draft, "title", "Draft");
        Assert.True((await SaveTreeAsync(draft, [], draftOnly: true)).Success);

        var (entry, culture) = await RunCultureMiddlewareAsync(ContentPreview.PageUrl(page.Id), Administrator());

        Assert.Equal("Draft", entry!.Content!.GetValue<string>("title"));
        Assert.True(entry.Content!.IsPreview);
        Assert.Equal("fr-FR", culture);
    }

    [Fact]
    public async Task The_frame_s_request_looks_nothing_up_for_a_user_who_may_not_open_Content()
    {
        var page = await SavePageAsync(NewPage("Page", "Live"));

        var (signedOut, _) = await RunCultureMiddlewareAsync(ContentPreview.PageUrl(page.Id), new ClaimsPrincipal());
        var (noSection, _) = await RunCultureMiddlewareAsync(ContentPreview.PageUrl(page.Id),
            new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, "max")], "Test")));
        // The tab's own address is the admin's, with no page looked up
        var (tab, _) = await RunCultureMiddlewareAsync(ContentPreview.Url(page.Id), Administrator());

        Assert.Null(signedOut);
        Assert.Null(noSection);
        Assert.Null(tab);
    }

    // ---- An interactive component in the frame: its circuit ----

    [Fact]
    public async Task An_interactive_component_in_the_frame_runs_in_the_page_s_language_not_the_admin_s()
    {
        var french = await AddLanguageAsync("fr-FR");
        var page = await SavePageAsync(NewPage("Page", "x"));
        await UpdateRowAsync(page.Id, row => row.LanguageId = french);
        using var scope = _site.CreateScope();
        var frame = new SiteNavigation(ContentPreview.PageUrl(page.Id));
        var tab = new SiteNavigation(ContentPreview.Url(page.Id));

        Assert.Equal("fr-FR", await CultureOfActivityAsync(ContentCircuit(scope, frame)));
        Assert.Null(await CultureOfActivityAsync(ContentCircuit(scope, tab)));
        // The admin's own handler leaves the frame to it, and keeps the tab, an admin page
        Assert.Null(await CultureOfActivityAsync(AdminCircuit(scope, frame)));
        Assert.NotNull(await CultureOfActivityAsync(AdminCircuit(scope, tab)));
    }

    // ---- helpers ----

    private static ZauberCMS.Core.Languages.ContentCultureCircuitHandler ContentCircuit(IServiceScope scope,
        NavigationManager navigation) =>
        new(navigation, scope.ServiceProvider.GetRequiredService<IContentService>(),
            scope.ServiceProvider.GetRequiredService<IOptions<ZauberSettings>>(),
            NullLogger<ZauberCMS.Core.Languages.ContentCultureCircuitHandler>.Instance);

    private static ZauberCMS.Core.Languages.AdminCultureCircuitHandler AdminCircuit(IServiceScope scope,
        NavigationManager navigation) =>
        new(navigation, scope.ServiceProvider.GetRequiredService<ZauberCMS.Core.Languages.Interfaces.IAdminLanguageService>(),
            scope.ServiceProvider.GetRequiredService<ZauberCMS.Core.Membership.Interfaces.ICurrentUserAccessor>(),
            NullLogger<ZauberCMS.Core.Languages.AdminCultureCircuitHandler>.Instance);

    // The culture an activity of the circuit runs in, or null when the handler sets none
    private static async Task<string?> CultureOfActivityAsync(CircuitHandler circuit)
    {
        var before = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        var marker = CultureInfo.GetCultureInfo("ja-JP");
        (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (marker, marker);
        try
        {
            string? seen = null;
            await circuit.CreateInboundActivityHandler(_ =>
            {
                seen = CultureInfo.CurrentUICulture.Name;
                return Task.CompletedTask;
            })(null!);
            return seen == marker.Name ? null : seen;
        }
        finally
        {
            (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = before;
        }
    }

    private sealed class SiteNavigation : NavigationManager
    {
        public SiteNavigation(string path) => Initialize("https://site.test/", "https://site.test" + path);
    }

    private static ClaimsPrincipal Administrator() => new(new ClaimsIdentity(
        [new Claim(ClaimTypes.Name, "ada"), new Claim(ClaimTypes.Role, Constants.Roles.AdminRoleName)], "Test"));

    private async Task<(EntryModel? Entry, string Culture)> RunCultureMiddlewareAsync(string path, ClaimsPrincipal user)
    {
        using var scope = _site.CreateScope();
        var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider, User = user };
        context.Request.Scheme = "http";
        context.Request.Host = new HostString("localhost");
        context.Request.Path = path;
        var culture = string.Empty;
        var middleware = new CultureMiddleware(_ =>
            {
                culture = CultureInfo.CurrentCulture.Name;
                return Task.CompletedTask;
            }, scope.ServiceProvider.GetRequiredService<IOptions<ZauberSettings>>(),
            NullLogger<CultureMiddleware>.Instance);

        var before = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        try
        {
            await middleware.InvokeAsync(context, scope.ServiceProvider.GetRequiredService<IContentService>());
        }
        finally
        {
            (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = before;
        }

        return (CultureMiddleware.GetEntryModel(context), culture);
    }

    private void ClearCache(string prefix) =>
        _site.Services.GetRequiredService<ZauberCMS.Core.Shared.Services.ICacheService>().ClearCachedItemsWithPrefix(prefix);

    private async Task<EntryModel> PreviewAsync(Guid id) =>
        await WithContentService(s => s.GetContentPreviewAsync(new GetContentPreviewParameters { ContentId = id }, Ct));

    private async Task<EntryModel> LiveAsync(string slug, string? url = null) =>
        await WithContentService(s => s.GetContentFromRequestAsync(new GetContentFromRequestParameters
        {
            Slug = slug, Url = url ?? "http://localhost/" + slug
        }, Ct));

    private Task<Guid> AddLanguageAsync(string isoCode) =>
        _site.QueryDatabaseAsync(async db =>
        {
            var language = new Language { LanguageIsoCode = isoCode, LanguageCultureName = isoCode };
            db.Languages.Add(language);
            await db.SaveChangesAsync(Ct);
            return language.Id;
        });

    private Task<int> UpdateRowAsync(Guid id, Action<ContentItem> change) =>
        _site.QueryDatabaseAsync(async db =>
        {
            var row = await db.Contents.SingleAsync(x => x.Id == id, Ct);
            change(row);
            return await db.SaveChangesAsync(Ct);
        });

    private static PropertyType BlockList(string alias) => new()
    {
        Alias = alias, Name = alias,
        ComponentAlias = BlockListNestedContentReferenceProvider.BlockListEditorAlias,
        Component = "ZauberCMS.Components.Editors.BlockListEditorProperty"
    };

    private static PropertyType TextBox(string alias) => new()
    {
        Alias = alias, Name = alias, ComponentAlias = "ZauberCMS.Textbox",
        Component = "ZauberCMS.Components.Editors.TextBox"
    };

    private async Task<ContentType> CreateTypeAsync(string alias, bool isElementType, params PropertyType[] properties)
    {
        var result = await WithContentService(s => s.SaveContentTypeAsync(new SaveContentTypeParameters
        {
            ContentType = new ContentType
            {
                Name = alias, Alias = alias, AllowAtRoot = !isElementType, IsElementType = isElementType,
                ContentProperties = [.. properties]
            }
        }));
        Assert.True(result.Success, TestSite.Describe(result.Messages));
        return result.Entity!;
    }

    private ContentItem NewPage(string name, string title, ContentItem[]? blocks = null, Guid? parentId = null)
    {
        var page = new ContentItem
        {
            Name = name, ContentTypeId = _pageType.Id, ContentTypeAlias = _pageType.Alias, ParentId = parentId,
            IsRootContent = parentId == null, Published = true
        };
        AddValues(page, _pageType, ("title", title), ("blocks", Ids(blocks ?? [])));
        return page;
    }

    private ContentItem NewBlock(string text, params ContentItem[] children)
    {
        var block = new ContentItem
        {
            Name = text, ContentTypeId = _blockType.Id, ContentTypeAlias = _blockType.Alias, IsNestedContent = true,
            Published = true
        };
        AddValues(block, _blockType, ("text", text), ("children", Ids(children)));
        return block;
    }

    private static void AddValues(ContentItem content, ContentType type, params (string Alias, string Value)[] values)
    {
        foreach (var (alias, value) in values)
        {
            content.PropertyData.Add(new ContentPropertyValue
            {
                ContentId = content.Id, Alias = alias, Value = value,
                ContentTypePropertyId = type.ContentProperties.Single(p => p.Alias == alias).Id
            });
        }
    }

    private static void SetValue(ContentItem content, string alias, string value)
    {
        content.PropertyData.Single(p => p.Alias == alias).Value = value;
        content.InvalidateContentValuesCache();
    }

    private static string Ids(params ContentItem[] items) => JsonSerializer.Serialize(items.Select(x => x.Id).ToList());

    private async Task<ContentItem> SavePageAsync(ContentItem page, List<ContentItem>? blocks = null)
    {
        var result = await SaveTreeAsync(page, blocks ?? []);
        Assert.True(result.Success, TestSite.Describe(result.Messages));
        return result.Entity!;
    }

    private Task<HandlerResult<ContentItem>> SaveTreeAsync(ContentItem root, List<ContentItem> blocks,
        bool draftOnly = false) =>
        WithContentService(s => s.SaveContentAsync(new SaveContentParameters
        {
            Content = root, Blocks = blocks, SaveUnpublishedOnly = draftOnly
        }, Ct));

    private async Task<ContentItem> LoadAsync(Guid id) =>
        await WithContentService(s => s.GetContentAsync(
            new GetContentParameters { Id = id, IncludeUnpublished = true, Cached = false }, Ct))
        ?? throw new InvalidOperationException("Content not found.");

    private async Task<T> WithContentService<T>(Func<IContentService, Task<T>> call)
    {
        using var scope = _site.CreateScope();
        return await call(scope.ServiceProvider.GetRequiredService<IContentService>());
    }
}
