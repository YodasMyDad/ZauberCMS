using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using SkiaSharp;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Editors.Models;
using ZauberCMS.Components.Seo.Models;
using ZauberCMS.Core;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Data.Interfaces;
using ZauberCMS.Core.Data.Parameters;
using ZauberCMS.Core.Installer.Interfaces;
using ZauberCMS.Core.Installer.Parameters;
using ZauberCMS.Core.Languages.Interfaces;
using ZauberCMS.Core.Languages.Models;
using ZauberCMS.Core.Languages.Parameters;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Media.Models;
using ZauberCMS.Core.Media.Parameters;
using ZauberCMS.Core.Membership.Interfaces;
using ZauberCMS.Core.Membership.Models;
using ZauberCMS.Core.Membership.Parameters;
using ZauberCMS.Core.Seo.Interfaces;
using ZauberCMS.Core.Seo.Models;
using ZauberCMS.Core.Seo.Parameters;
using ZauberCMS.Core.Shared.Models;
using ContentItem = ZauberCMS.Core.Content.Models.Content;
using MediaItem = ZauberCMS.Core.Media.Models.Media;

namespace ZauberCMS.Admin.E2E.Infrastructure;

/// <summary>
/// The fixed sample site every admin test runs on (Docs/ui-ux/UI-UX-GUIDE.md §14.1). It is installed and filled
/// through the real services, as the installer and an editor would, never with SQL: the site is installed with
/// <see cref="IInstallService.InstallAsync"/>, then everything else is saved as the administrator. Names, values and
/// the order things are made in are fixed, so every run draws the same screens; only the ids and dates differ.
/// </summary>
public sealed class SampleSite
{
    public const string SiteName = "Zauber Sample";
    public const string AdminName = "Ada Admin";
    public const string AdminEmail = "ada@example.test";
    public const string Password = "Sample-Passw0rd";

    public Guid HomeId { get; private set; }
    public Guid AboutId { get; private set; }
    public Guid ServicesId { get; private set; }
    public Guid FeaturesId { get; private set; }
    public Guid MembersAreaId { get; private set; }
    public Guid LegalId { get; private set; }
    public Guid ContentPageTypeId { get; private set; }
    public Guid ImagesFolderId { get; private set; }
    public Guid HeroImageId { get; private set; }
    public Guid AdminRoleId { get; private set; }
    public Guid EditorRoleId { get; private set; }
    public Guid MemberRoleId { get; private set; }
    public Guid EditorUserId { get; private set; }

    /// <summary>
    /// The pages <see cref="CreatePagesAsync"/> makes that stay in the site (not blocks, not the two in the recycle bin):
    /// Home; About us with 2; Services with 6; News with 18 articles; Features; Contact; Upcoming event; Pricing;
    /// Members area with 2; Legal with 3.
    /// </summary>
    public const int Pages = 41;

    private readonly IServiceProvider _services;
    private ClaimsPrincipal _admin = new();

    private SampleSite(IServiceProvider services) => _services = services;

    public static async Task<SampleSite> CreateAsync(IServiceProvider services, CancellationToken ct)
    {
        var site = new SampleSite(services);
        await site.InstallAsync(ct);
        var types = await site.CreateTypesAsync(ct);
        site._types = types;
        await site.CreatePagesAsync(types, ct);
        await site.CreateMediaAsync(ct);
        await site.CreateLanguagesAsync(ct);
        await site.CreateUsersAsync(ct);
        await site.CreateSeoAsync(ct);
        return site;
    }

    // ---- Install: what the installer's set-up form does (admin, roles, settings, flag, language) ----

    private async Task InstallAsync(CancellationToken ct)
    {
        using var scope = _services.CreateScope();
        var result = await scope.ServiceProvider.GetRequiredService<IInstallService>().InstallAsync(new InstallParameters
        {
            AdminName = AdminName,
            AdminEmail = AdminEmail,
            AdminPassword = Password,
            SiteName = SiteName,
            Language = "en-US",
            AllowRegistration = false
        }, ct);
        if (!result.Success || result.Administrator == null)
        {
            throw new InvalidOperationException("Install failed: " + string.Join("; ", result.Errors));
        }

        _admin = await scope.ServiceProvider.GetRequiredService<SignInManager<User>>()
            .CreateUserPrincipalAsync(result.Administrator);
    }

    /// <summary>Runs <paramref name="action"/> in a scope of its own, as the administrator (so the audit log has a name).</summary>
    private async Task<T> AsAdminAsync<T>(Func<IServiceProvider, Task<T>> action)
    {
        using var scope = _services.CreateScope();
        using (scope.ServiceProvider.GetRequiredService<ICurrentUserAccessor>().RunAs(_admin))
        {
            return await action(scope.ServiceProvider);
        }
    }

    /// <summary>
    /// A test's own page of the Content page type under <paramref name="parentId"/>: published, or a draft that was
    /// never published. A test that changes pages makes its own, under a node the snapshot screens leave closed (Legal),
    /// and deletes them when it is done (<see cref="DeletePageAsync"/>), so no other test sees them.
    /// </summary>
    public Task<ContentItem> CreatePageAsync(string name, Guid parentId, bool published = true)
    {
        // Every value the type asks for, so the editor saves it as it is
        var page = Page(_types!.ContentPage, name, parentId, ("heading", name), ("intro", $"About {name.ToLowerInvariant()}."),
            ("body", $"<p>{name}: test text.</p>"), ("showInNavigation", "True"), ("metaTitle", name));
        page.Published = published;
        return SavePageAsync(page, [], CancellationToken.None);
    }

    private Types? _types;

    /// <summary>Deletes a test's own page and everything under it for good.</summary>
    public Task DeletePageAsync(Guid id) =>
        AsAdminAsync(async sp =>
        {
            await sp.GetRequiredService<IContentService>().DeleteContentAsync(
                new DeleteContentParameters { ContentId = id, MoveToRecycleBin = false });
            return true;
        });

    /// <summary>A page as it is stored now, with its draft (<c>UnpublishedContent</c>), read past the cache.</summary>
    public Task<ContentItem?> GetPageAsync(Guid id) =>
        AsAdminAsync(sp => sp.GetRequiredService<IContentService>().GetContentAsync(new GetContentParameters
            { Id = id, IncludeUnpublished = true, IncludeUnpublishedContent = true, Cached = false }));

    /// <summary>Runs <paramref name="action"/> in a scope of its own as the administrator: a test reading the site.</summary>
    public Task<T> AsAdministratorAsync<T>(Func<IServiceProvider, Task<T>> action) => AsAdminAsync(action);

    /// <summary>
    /// Lets a test's own content type have pages under Legal, whose type takes the sample's Content pages only: a save
    /// refuses a page whose type its parent doesn't allow (ZA-915). Deleting the type takes it off every type's allowed
    /// children (RB.6), so the test's clean-up undoes this. Tests that use it change pages, so they run in
    /// <c>TreeDataChangesCollection</c>, one at a time.
    /// </summary>
    public Task AllowUnderLegalAsync(Guid contentTypeId) =>
        AsAdminAsync(async sp =>
        {
            var content = sp.GetRequiredService<IContentService>();
            var legal = await GetPageAsync(LegalId) ?? throw new InvalidOperationException("Legal is gone.");
            var legalType = await content.GetContentTypeAsync(new GetContentTypeParameters { Id = legal.ContentTypeId })
                            ?? throw new InvalidOperationException("Legal's type is gone.");
            if (legalType.AllowsChildContentType(contentTypeId))
            {
                return true;
            }

            legalType.AllowedChildContentTypes.Add(contentTypeId);
            var saved = await content.SaveContentTypeAsync(new SaveContentTypeParameters { ContentType = legalType });
            return saved.Success
                ? true
                : throw new InvalidOperationException(
                    $"Legal's type: {string.Join("; ", saved.Messages.Select(m => m.Message))}");
        });

    private static T Ok<T>(HandlerResult<T> result, string what) =>
        result.Success && result.Entity != null
            ? result.Entity
            : throw new InvalidOperationException($"{what}: {string.Join("; ", result.Messages.Select(m => m.Message))}");

    // ---- Content, element and composition types ----

    private sealed record Types(
        ContentType Home, ContentType ContentPage, ContentType Landing, ContentType ArticleList, ContentType Article,
        ContentType TextBlock, ContentType SectionBlock, ContentType FeatureBlock, ContentType Seo, ContentType BlockHeading);

    private async Task<Types> CreateTypesAsync(CancellationToken ct)
    {
        // Compositions: SEO fields on pages, and a heading that a block gets from a composition
        var seoTab = new Tab { Name = "SEO", SortOrder = 50, IsCompositionTab = true };
        var seo = await SaveTypeAsync(new ContentType
        {
            Name = "SEO", Alias = "seo", Icon = "travel_explore", IsComposition = true,
            ContentProperties =
            [
                Property("Meta title", "metaTitle", seoTab, 1, new TextProperty(), fromComposition: true),
                Property("Meta description", "metaDescription", seoTab, 2, new TextAreaProperty(), fromComposition: true)
            ],
            Tabs = WithSystemTab(seoTab)
        }, ct);

        var headingTab = new Tab { Name = "Heading", SortOrder = 1, IsCompositionTab = true };
        var blockHeading = await SaveTypeAsync(new ContentType
        {
            Name = "Block heading", Alias = "blockHeading", Icon = "title", IsComposition = true,
            ContentProperties = [Property("Heading", "heading", headingTab, 1, new TextProperty(), fromComposition: true)],
            Tabs = WithSystemTab(headingTab)
        }, ct);
        _compositions[seo.Id] = seo;
        _compositions[blockHeading.Id] = blockHeading;

        // Element types (blocks). A section holds sections and text blocks, so blocks nest as deep as needed.
        var textTab = new Tab { Name = "Content", SortOrder = 1 };
        var textBlock = await SaveTypeAsync(new ContentType
        {
            Name = "Text block", Alias = "textBlock", Icon = "notes", IsElementType = true,
            ContentProperties = [Property("Text", "text", textTab, 1, new TextAreaProperty())],
            Tabs = WithSystemTab(textTab)
        }, ct);

        var sectionTab = new Tab { Name = "Content", SortOrder = 1 };
        var sectionBlock = new ContentType
        {
            Name = "Section block", Alias = "sectionBlock", Icon = "view_agenda", IsElementType = true,
            Tabs = WithSystemTab(sectionTab)
        };
        sectionBlock.ContentProperties =
        [
            Property("Title", "title", sectionTab, 1, new TextProperty()),
            BlockList("Blocks", "blocks", sectionTab, 2, sectionBlock.Id, textBlock.Id)
        ];
        sectionBlock = await SaveTypeAsync(sectionBlock, ct);

        var featureTab = new Tab { Name = "Content", SortOrder = 2 };
        var featureBlock = await SaveTypeAsync(new ContentType
        {
            Name = "Feature block", Alias = "featureBlock", Icon = "star", IsElementType = true,
            CompositionIds = [blockHeading.Id],
            ContentProperties = [Property("Summary", "summary", featureTab, 1, new TextAreaProperty())],
            Tabs = WithSystemTab(featureTab)
        }, ct);

        // Page types
        var articleTab = new Tab { Name = "Content", SortOrder = 1 };
        var article = await SaveTypeAsync(new ContentType
        {
            Name = "Article", Alias = "article", Icon = "article", CompositionIds = [seo.Id],
            ContentProperties =
            [
                Property("Heading", "heading", articleTab, 1, new TextProperty(), required: true),
                Property("Summary", "summary", articleTab, 2, new TextAreaProperty()),
                Property("Body", "body", articleTab, 3, new ZauberCMSEditorProperty())
            ],
            Tabs = WithSystemTab(articleTab)
        }, ct);

        var listTab = new Tab { Name = "Content", SortOrder = 1 };
        var articleList = await SaveTypeAsync(new ContentType
        {
            Name = "Article list", Alias = "articleList", Icon = "newspaper", AllowedChildContentTypes = [article.Id],
            ContentProperties = [Property("Heading", "heading", listTab, 1, new TextProperty())],
            Tabs = WithSystemTab(listTab)
        }, ct);

        var pageTab = new Tab { Name = "Content", SortOrder = 1 };
        var settingsTab = new Tab { Name = "Settings", SortOrder = 2 };
        var contentPage = new ContentType
        {
            Name = "Content page", Alias = "contentPage", Icon = "description", CompositionIds = [seo.Id],
            Tabs = WithSystemTab(pageTab, settingsTab)
        };
        contentPage.AllowedChildContentTypes = [contentPage.Id];
        contentPage.ContentProperties =
        [
            Property("Heading", "heading", pageTab, 1, new TextProperty(), required: true),
            Property("Intro", "intro", pageTab, 2, new TextAreaProperty()),
            Property("Body", "body", pageTab, 3, new ZauberCMSEditorProperty()),
            Property("Show in navigation", "showInNavigation", settingsTab, 1, new SwitchProperty()),
            Property("Sort weight", "sortWeight", settingsTab, 2, new NumericProperty())
        ];
        contentPage = await SaveTypeAsync(contentPage, ct);

        var landingTab = new Tab { Name = "Content", SortOrder = 1 };
        var landing = await SaveTypeAsync(new ContentType
        {
            Name = "Landing page", Alias = "landingPage", Icon = "web", CompositionIds = [seo.Id],
            ContentProperties =
            [
                Property("Heading", "heading", landingTab, 1, new TextProperty(), required: true),
                BlockList("Blocks", "blocks", landingTab, 2, featureBlock.Id, textBlock.Id)
            ],
            Tabs = WithSystemTab(landingTab)
        }, ct);

        var homeTab = new Tab { Name = "Content", SortOrder = 1 };
        var home = await SaveTypeAsync(new ContentType
        {
            Name = "Home page", Alias = "homePage", Icon = "home", AllowAtRoot = true, CompositionIds = [seo.Id],
            AllowedChildContentTypes = [contentPage.Id, landing.Id, articleList.Id],
            ContentProperties =
            [
                Property("Heading", "heading", homeTab, 1, new TextProperty(), required: true),
                Property("Intro", "intro", homeTab, 2, new TextAreaProperty()),
                BlockList("Blocks", "blocks", homeTab, 3, sectionBlock.Id, textBlock.Id, featureBlock.Id)
            ],
            Tabs = WithSystemTab(homeTab)
        }, ct);

        ContentPageTypeId = contentPage.Id;
        return new Types(home, contentPage, landing, articleList, article, textBlock, sectionBlock, featureBlock, seo,
            blockHeading);
    }

    private Task<ContentType> SaveTypeAsync(ContentType type, CancellationToken ct) =>
        AsAdminAsync(async sp => Ok(await sp.GetRequiredService<IContentService>()
            .SaveContentTypeAsync(new SaveContentTypeParameters { ContentType = type }, ct), $"Type {type.Name}"));

    private static PropertyType Property(string name, string alias, Tab tab, int sortOrder, IContentProperty editor,
        bool required = false, bool fromComposition = false) => new()
    {
        Name = name,
        Alias = alias,
        Component = editor.GetType().FullName,
        ComponentAlias = editor.Alias,
        TabId = tab.Id,
        TabAlias = tab.Alias,
        SortOrder = sortOrder,
        IsRequired = required,
        IsFromComposition = fromComposition
    };

    private static PropertyType BlockList(string name, string alias, Tab tab, int sortOrder, params Guid[] allowed)
    {
        var property = Property(name, alias, tab, sortOrder, new BlockListEditorProperty());
        property.Settings = JsonSerializer.Serialize(new BlockListEditorSettingsModel { AllowedElementTypeIds = allowed });
        return property;
    }

    // Every type keeps the built-in System tab next to its own (as the admin's type editor makes them)
    private static List<Tab> WithSystemTab(params Tab[] own)
    {
        var tabs = new ContentType().Tabs;
        tabs.InsertRange(0, own);
        return tabs;
    }

    // ---- Pages: about 40, with nested blocks, drafts, a protected branch and two in the recycle bin ----

    private async Task CreatePagesAsync(Types t, CancellationToken ct)
    {
        // Home: blocks three levels deep (section > section > text), and a feature block
        var level3 = Block(t.TextBlock, "Level three text", ("text", "The innermost block: a text block in a section in a section."));
        var level2 = Block(t.SectionBlock, "Our approach", ("title", "Our approach"), ("blocks", Ids(level3)));
        var welcomeText = Block(t.TextBlock, "Welcome text", ("text", "Short intro text shown under the heading."));
        var level1 = Block(t.SectionBlock, "Welcome", ("title", "Welcome"), ("blocks", Ids(level2, welcomeText)));
        var homeFeature = Block(t.FeatureBlock, "Fast pages", ("heading", "Fast pages"),
            ("summary", "A feature block whose heading comes from the Block heading composition."));
        var home = await SavePageAsync(Page(t.Home, "Home", null,
                ("heading", "Welcome to Zauber Sample"), ("intro", "A sample site for the admin's end-to-end tests."),
                ("metaTitle", "Zauber Sample"), ("blocks", Ids(level1, homeFeature))),
            [level1, level2, level3, welcomeText, homeFeature], ct);
        HomeId = home.Id;

        var about = await ContentPageAsync(t, "About us", home.Id, ct);
        AboutId = about.Id;
        await ContentPageAsync(t, "Our team", about.Id, ct);
        await ContentPageAsync(t, "History", about.Id, ct);

        var services = await ContentPageAsync(t, "Services", home.Id, ct);
        ServicesId = services.Id;
        foreach (var name in new[] { "Consulting", "Design", "Development", "Hosting", "Support", "Training" })
        {
            await ContentPageAsync(t, name, services.Id, ct);
        }

        var news = await SavePageAsync(Page(t.ArticleList, "News", home.Id, ("heading", "News")), [], ct);
        string[] articles =
        [
            "Spring release notes", "Meet the new editor", "Accessibility review", "Media library tips",
            "Faster publishing", "Working with blocks", "Languages and dictionary", "Redirects explained",
            "Sitemaps made simple", "Roles and sections", "A day in support", "Case study: Harbour Bank",
            "Case study: Northwind", "Security update", "Performance report", "Designing for dark mode",
            "Keyboard shortcuts", "Year in review"
        ];
        foreach (var name in articles)
        {
            await SavePageAsync(Page(t.Article, name, news.Id, ("heading", name),
                ("summary", $"A short summary of \"{name}\"."), ("body", $"<p>The full text of \"{name}\".</p>")), [], ct);
        }

        // A landing page whose blocks have a property from a composition (Block heading > heading)
        var featureA = Block(t.FeatureBlock, "Easy editing", ("heading", "Easy editing"), ("summary", "Edit pages in place."));
        var featureB = Block(t.FeatureBlock, "Safe publishing", ("heading", "Safe publishing"), ("summary", "Drafts until you publish."));
        var featureC = Block(t.FeatureBlock, "Clear structure", ("heading", "Clear structure"), ("summary", "Types, tabs and compositions."));
        var featuresText = Block(t.TextBlock, "Closing text", ("text", "Text after the features."));
        var features = await SavePageAsync(Page(t.Landing, "Features", home.Id, ("heading", "Features"),
            ("blocks", Ids(featureA, featureB, featureC, featuresText))), [featureA, featureB, featureC, featuresText], ct);
        FeaturesId = features.Id;

        await ContentPageAsync(t, "Contact", home.Id, ct);

        // A draft that was never published
        var draft = Page(t.ContentPage, "Upcoming event", home.Id, ("heading", "Upcoming event"), ("intro", "Not published yet."));
        draft.Published = false;
        await SavePageAsync(draft, [], ct);

        // A published page with unpublished changes (saved, not published)
        var pricing = await ContentPageAsync(t, "Pricing", home.Id, ct);
        var pricingDraft = await AsAdminAsync(async sp => await sp.GetRequiredService<IContentService>().GetContentAsync(
                               new GetContentParameters { Id = pricing.Id, IncludeUnpublished = true, Cached = false }, ct))
                           ?? throw new InvalidOperationException("Pricing not found");
        pricingDraft.PropertyData.Single(p => p.Alias == "heading").Value = "Pricing (new prices, not published)";
        pricingDraft.InvalidateContentValuesCache();
        await SavePageAsync(pricingDraft, [], ct, draftOnly: true);

        // A protected branch: only members may see it
        var members = await ContentPageAsync(t, "Members area", home.Id, ct);
        MembersAreaId = members.Id;
        await ContentPageAsync(t, "Member resources", members.Id, ct);
        await ContentPageAsync(t, "Member events", members.Id, ct);

        var legal = await ContentPageAsync(t, "Legal", home.Id, ct);
        LegalId = legal.Id;
        foreach (var name in new[] { "Privacy policy", "Terms of use", "Cookie policy" })
        {
            await ContentPageAsync(t, name, legal.Id, ct);
        }

        // Two pages in the recycle bin
        var oldCampaign = await ContentPageAsync(t, "Old campaign", home.Id, ct);
        var retired = await ContentPageAsync(t, "Retired offer", services.Id, ct);
        foreach (var binned in new[] { oldCampaign, retired })
        {
            await AsAdminAsync(async sp => Ok(await sp.GetRequiredService<IContentService>().DeleteContentAsync(
                new DeleteContentParameters { ContentId = binned.Id, MoveToRecycleBin = true }, ct), $"Bin {binned.Name}"));
        }
    }

    private Task<ContentItem> ContentPageAsync(Types t, string name, Guid parentId, CancellationToken ct) =>
        SavePageAsync(Page(t.ContentPage, name, parentId, ("heading", name), ("intro", $"About {name.ToLowerInvariant()}."),
            ("body", $"<p>{name}: sample text.</p>"), ("showInNavigation", "True"), ("metaTitle", name)), [], ct);

    private ContentItem Page(ContentType type, string name, Guid? parentId, params (string Alias, string Value)[] values)
    {
        var page = new ContentItem
        {
            Name = name, ContentTypeId = type.Id, ContentTypeAlias = type.Alias, ParentId = parentId,
            IsRootContent = parentId == null, Published = true
        };
        SetValues(page, type, values);
        return page;
    }

    private ContentItem Block(ContentType type, string name, params (string Alias, string Value)[] values)
    {
        var block = new ContentItem
        {
            Name = name, ContentTypeId = type.Id, ContentTypeAlias = type.Alias, IsNestedContent = true, Published = true
        };
        SetValues(block, type, values);
        return block;
    }

    // A value is matched to its property by id: the type's own, or one its compositions give it
    private readonly Dictionary<Guid, ContentType> _compositions = [];

    private void SetValues(ContentItem content, ContentType type, (string Alias, string Value)[] values)
    {
        foreach (var (alias, value) in values)
        {
            var property = type.ContentProperties.Concat(type.CompositionIds.SelectMany(id => _compositions[id].ContentProperties))
                .Single(p => p.Alias == alias);
            content.PropertyData.Add(new ContentPropertyValue
            {
                ContentId = content.Id, Alias = alias, ContentTypePropertyId = property.Id, Value = value
            });
        }
    }

    private static string Ids(params ContentItem[] items) => JsonSerializer.Serialize(items.Select(x => x.Id).ToList());

    private Task<ContentItem> SavePageAsync(ContentItem page, List<ContentItem> blocks, CancellationToken ct,
        bool draftOnly = false) =>
        AsAdminAsync(async sp => Ok(await sp.GetRequiredService<IContentService>().SaveContentAsync(
            new SaveContentParameters { Content = page, Blocks = blocks, SaveUnpublishedOnly = draftOnly }, ct), $"Page {page.Name}"));

    // ---- Media: folders with images and files, one image in the recycle bin ----

    private async Task CreateMediaAsync(CancellationToken ct)
    {
        var images = await FolderAsync("Images", null, ct);
        ImagesFolderId = images.Id;
        var team = await FolderAsync("Team", images.Id, ct);
        var documents = await FolderAsync("Documents", null, ct);

        var hero = await UploadAsync(SampleFiles.Image("hero-banner.png", 1600, 900, new SKColor(0x1F, 0x3A, 0x8A), new SKColor(0x0E, 0x9F, 0x8E)), images.Id, ct);
        HeroImageId = hero.Id;
        await UploadAsync(SampleFiles.Image("office.jpg", 1200, 800, new SKColor(0x7C, 0x2D, 0x12), new SKColor(0xF5, 0x9E, 0x0B)), images.Id, ct);
        await UploadAsync(SampleFiles.Image("logo.png", 512, 512, new SKColor(0x4C, 0x1D, 0x95), new SKColor(0xDB, 0x27, 0x77)), images.Id, ct);
        await UploadAsync(SampleFiles.Image("product-shot.png", 800, 800, new SKColor(0x06, 0x5F, 0x46), new SKColor(0x84, 0xCC, 0x16)), images.Id, ct);
        await UploadAsync(SampleFiles.Image("alex.jpg", 600, 600, new SKColor(0x1E, 0x29, 0x3B), new SKColor(0x64, 0x74, 0x8B)), team.Id, ct);
        await UploadAsync(SampleFiles.Image("sam.jpg", 600, 600, new SKColor(0x83, 0x18, 0x43), new SKColor(0xF4, 0x72, 0xB6)), team.Id, ct);
        await UploadAsync(SampleFiles.Pdf("price-list.pdf", "Price list"), documents.Id, ct);
        await UploadAsync(SampleFiles.Pdf("brochure.pdf", "Brochure"), documents.Id, ct);
        await UploadAsync(SampleFiles.Text("read-me.txt", "Read me: the sample site's documents folder."), documents.Id, ct);

        var oldBanner = await UploadAsync(SampleFiles.Image("old-banner.png", 1200, 400, new SKColor(0x37, 0x41, 0x51), new SKColor(0x9C, 0xA3, 0xAF)), images.Id, ct);
        await AsAdminAsync(async sp => Ok(await sp.GetRequiredService<IMediaService>().DeleteMediaAsync(
            new DeleteMediaParameters { MediaId = oldBanner.Id, MoveToRecycleBin = true }, ct), "Bin old banner"));
    }

    private Task<MediaItem> FolderAsync(string name, Guid? parentId, CancellationToken ct) =>
        AsAdminAsync(async sp => Ok(await sp.GetRequiredService<IMediaService>().SaveMediaAsync(new SaveMediaParameters
        {
            MediaToSave = new MediaItem { Name = name, MediaType = MediaType.Folder, ParentId = parentId },
            ParentFolderId = parentId
        }, ct), $"Folder {name}"));

    private Task<MediaItem> UploadAsync(IBrowserFile file, Guid folderId, CancellationToken ct) =>
        AsAdminAsync(async sp => Ok(await sp.GetRequiredService<IMediaService>().SaveMediaAsync(new SaveMediaParameters
        {
            FileToSave = file,
            ParentFolderId = folderId
        }, ct), $"Upload {file.Name}"));

    // ---- Two languages and dictionary items ----

    private async Task CreateLanguagesAsync(CancellationToken ct)
    {
        await AsAdminAsync(async sp => Ok(await sp.GetRequiredService<ILanguageService>().SaveLanguageAsync(
            new SaveLanguageParameters { CultureInfo = new CultureInfo("de-DE") }, ct), "Language de-DE"));
        var languages = await AsAdminAsync(async sp => (await sp.GetRequiredService<ILanguageService>()
            .QueryLanguageAsync(new QueryLanguageParameters { AmountPerPage = 10 }, ct)).Items.ToList());
        var english = languages.Single(l => l.LanguageIsoCode == "en-US");
        var german = languages.Single(l => l.LanguageIsoCode == "de-DE");

        (string Key, string English, string German)[] entries =
        [
            ("Footer.Copyright", "All rights reserved", "Alle Rechte vorbehalten"),
            ("Form.Required", "This field is required", "Dieses Feld ist erforderlich"),
            ("Form.Submit", "Send", "Senden"),
            ("Navigation.Home", "Home", "Startseite"),
            ("Navigation.Skip", "Skip to content", "Zum Inhalt springen")
        ];
        foreach (var (key, en, de) in entries)
        {
            var item = new LanguageDictionary { Key = key };
            item.Texts.Add(new LanguageText { LanguageDictionaryId = item.Id, LanguageId = english.Id, Value = en });
            item.Texts.Add(new LanguageText { LanguageDictionaryId = item.Id, LanguageId = german.Id, Value = de });
            await AsAdminAsync(async sp => Ok(await sp.GetRequiredService<ILanguageService>().SaveLanguageDictionaryAsync(
                new SaveLanguageDictionaryParameters { LanguageDictionary = item }, ct), $"Dictionary {key}"));
        }
    }

    // ---- Users in three roles: the administrator (installer), two editors and a member ----

    private async Task CreateUsersAsync(CancellationToken ct)
    {
        var editor = await UserAsync("Erin Editor", "erin@example.test", Constants.Roles.EditorRoleName, ct);
        EditorUserId = editor.Id;
        await UserAsync("Eddie Editor", "eddie@example.test", Constants.Roles.EditorRoleName, ct);
        await UserAsync("Max Member", "max@example.test", Constants.Roles.StandardRoleName, ct);

        using var scope = _services.CreateScope();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<Role>>();
        AdminRoleId = (await roles.FindByNameAsync(Constants.Roles.AdminRoleName))!.Id;
        EditorRoleId = (await roles.FindByNameAsync(Constants.Roles.EditorRoleName))!.Id;
        MemberRoleId = (await roles.FindByNameAsync(Constants.Roles.StandardRoleName))!.Id;

        // The members area is for members only (and every page below it)
        await AsAdminAsync(async sp => Ok(await sp.GetRequiredService<IContentService>().SetContentRolesAsync(
            new SetContentRolesParameters { ContentId = MembersAreaId, RoleIds = [MemberRoleId] }, ct), "Protect members area"));
    }

    /// <summary>
    /// A user of its own for a test that changes the account it signs in with (its name, address, password or admin
    /// language), so no other test's user changes under it: <paramref name="role"/>, the sample password, confirmed.
    /// </summary>
    public Task<User> CreateUserAsync(string name, string email, string role, CancellationToken ct) =>
        UserAsync(name, email, role, ct);

    private Task<User> UserAsync(string name, string email, string role, CancellationToken ct) =>
        AsAdminAsync(async sp => Ok(await sp.GetRequiredService<IMembershipService>().SaveUserAsync(new SaveUserParameters
        {
            User = new User { UserName = name, Email = email, EmailConfirmed = true },
            Password = Password,
            Roles = [role]
        }, ct), $"User {name}"));

    // ---- Redirects and a sitemap ----

    private async Task CreateSeoAsync(CancellationToken ct)
    {
        (string Name, string From, string To, bool Permanent)[] redirects =
        [
            ("Old about page", "/old-about", "/about-us", true),
            ("Retired offer", "/services/retired-offer", "/services", true),
            ("Blog moved", "/blog", "/news", false)
        ];
        foreach (var (name, from, to, permanent) in redirects)
        {
            await AsAdminAsync(async sp => Ok(await sp.GetRequiredService<ISeoService>().SaveRedirectAsync(
                new SaveRedirectParameters
                {
                    Redirect = new SeoRedirect { Name = name, FromUrl = from, ToUrl = to, IsPermanent = permanent }
                }, ct), $"Redirect {name}"));
        }

        var sitemaps = new List<SeoSitemap>
        {
            new() { Name = "Main sitemap", FileName = "main-sitemap", RootContentId = HomeId, ContentTypeIds = [ContentPageTypeId] }
        };
        await AsAdminAsync(async sp => Ok(await sp.GetRequiredService<IDataService>().SaveGlobalDataAsync(
            new SaveGlobalDataParameters { Alias = SeoConstants.SeoSitemapName, Data = JsonSerializer.Serialize(sitemaps) }, ct),
            "Sitemap"));
    }
}
