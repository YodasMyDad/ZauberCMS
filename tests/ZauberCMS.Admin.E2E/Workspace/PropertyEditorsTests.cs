using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using SkiaSharp;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Editors.Models;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Media.Models;
using ZauberCMS.Core.Media.Parameters;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Tags.Interfaces;
using ZauberCMS.Core.Tags.Parameters;
using ContentItem = ZauberCMS.Core.Content.Models.Content;
using MediaItem = ZauberCMS.Core.Media.Models.Media;

namespace ZauberCMS.Admin.E2E.Workspace;

/// <summary>
/// The redesigned property editors (R3.17 E01-E06, R3.19; guide §7.6) on a page, end to end: each one changed the way
/// an editor changes it (typed, clicked, picked from its panel, a swatch chosen), the page saved from the footer, the
/// value stored as the editor writes it, and shown again when the page is opened again. The sample site has no type
/// with these editors: the test makes its own type, page (under Legal), images and tags, and removes them when it is
/// done. It adds a page, so it runs with the tests that do (TreeDataChangesCollection).
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class PropertyEditorsTests
{
    private readonly AdminSite site;

    public PropertyEditorsTests(AdminSite site) => this.site = site;

    [Fact]
    public async Task Every_editor_saves_and_reloads_its_value()
    {
        var made = new Made();
        var done = false;
        IBrowserContext? context = null;
        try
        {
            await MakeAsync(made);
            context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await OpenAsync(page, made);

            // ---- Text, numbers, switches, stars ----

            // The text box: typed, its counter follows; committed when it loses the focus
            var title = Group(page, "Title text").Locator("input");
            await title.FillAsync("Spring opening");
            await Assertions.Expect(Group(page, "Title text").Locator(".zauber-field-meta [aria-hidden=true]")).ToHaveTextAsync("14 / 60");
            await title.PressAsync("Tab");

            var summary = Group(page, "Summary").Locator("textarea");
            await summary.FillAsync("Doors open at nine.");
            await Assertions.Expect(Group(page, "Summary").Locator(".zauber-field-meta [aria-hidden=true]")).ToHaveTextAsync("19 / 200");
            await summary.PressAsync("Tab");

            var quantity = Group(page, "Quantity").GetByRole(AriaRole.Spinbutton, new() { Name = "Quantity" });
            await quantity.FillAsync("42");
            await quantity.PressAsync("Tab");

            var featured = Group(page, "Featured").GetByRole(AriaRole.Switch, new() { Name = "Featured" });
            await Group(page, "Featured").Locator(".rz-switch").ClickAsync();
            await Assertions.Expect(featured).ToHaveAttributeAsync("aria-checked", "true");

            var fourStars = Group(page, "Score").GetByRole(AriaRole.Radio, new() { Name = "Rate 4", Exact = true });
            await fourStars.ClickAsync();
            await Assertions.Expect(fourStars).ToHaveAttributeAsync("aria-checked", "true");

            // ---- Choices: chips, a check list, radios, tags ----

            // The drop-down of several: chosen in its list, each one a chip
            var colours = Group(page, "Colours");
            var colourList = await OpenListAsync(page, colours);
            await colourList.GetByRole(AriaRole.Option, new() { Name = "Green" }).ClickAsync();
            await colourList.GetByRole(AriaRole.Option, new() { Name = "Blue" }).ClickAsync();
            await page.Keyboard.PressAsync("Escape");
            await Assertions.Expect(colours.Locator(".rz-chip-text")).ToHaveTextAsync(["Green", "Blue"]);

            var rooms = Group(page, "Rooms");
            await rooms.GetByRole(AriaRole.Option, new() { Name = "Kitchen" }).ClickAsync();
            await rooms.GetByRole(AriaRole.Option, new() { Name = "Study" }).ClickAsync();
            await Assertions.Expect(rooms.GetByRole(AriaRole.Option, new() { Name = "Study" })).ToHaveAttributeAsync("aria-selected", "true");

            var large = Group(page, "Size").GetByRole(AriaRole.Radio, new() { Name = "Large" });
            await large.ClickAsync();
            await Assertions.Expect(large).ToHaveAttributeAsync("aria-checked", "true");

            var topics = Group(page, "Topics");
            var tagList = await OpenListAsync(page, topics);
            await tagList.GetByRole(AriaRole.Option, new() { Name = $"Beta {made.Tag}" }).ClickAsync();
            await tagList.GetByRole(AriaRole.Option, new() { Name = $"Alpha {made.Tag}" }).ClickAsync();
            await page.Keyboard.PressAsync("Escape");
            await Assertions.Expect(topics.Locator(".rz-chip-text")).ToHaveTextAsync([$"Beta {made.Tag}", $"Alpha {made.Tag}"]);

            // ---- A date, a colour, a theme swatch ----

            // Typed in the admin language's short date (en-US)
            var date = Group(page, "Event date").GetByRole(AriaRole.Textbox, new() { Name = "Event date" });
            await date.FillAsync("3/14/2027");
            await date.PressAsync("Tab");
            await Assertions.Expect(date).ToHaveValueAsync("3/14/2027");

            // The colour picker: one of its colours, then OK; the value is drawn beside the swatch
            var accent = Group(page, "Accent colour");
            await accent.GetByRole(AriaRole.Button, new() { Name = "Accent colour" }).ClickAsync();
            var colourPopup = page.Locator(".rz-colorpicker-popup:visible");
            await colourPopup.Locator("[aria-label=\"0433ff\"]").ClickAsync();
            await colourPopup.GetByRole(AriaRole.Button, new() { Name = "OK" }).ClickAsync();
            await Assertions.Expect(colourPopup).ToHaveCountAsync(0);
            await Assertions.Expect(accent.Locator(".zauber-colour-hex")).ToHaveTextAsync(AccentHex);

            var teal = Group(page, "Theme colour").GetByRole(AriaRole.Button, new() { Name = "#0E9F8E" });
            await teal.ClickAsync();
            await Assertions.Expect(teal).ToHaveAttributeAsync("aria-pressed", "true");

            // ---- Pickers: content from its panel, media from its tree, the cropper's image and focal point ----

            // Two pages ticked in the panel's tree, then Choose: cards in the order chosen
            var related = Group(page, "Related pages");
            await related.GetByRole(AriaRole.Button, new() { Name = "Add content" }).ClickAsync();
            var panel = page.Locator("[data-zauber-panel]");
            await Assertions.Expect(panel.Locator(".zauber-panel-subtitle")).ToHaveTextAsync("For Related pages · up to 5");
            await SidebarTree.ExpandAsync(page, PanelRow(page, site.Data.HomeId));
            await PanelRow(page, site.Data.FeaturesId).Locator(".zauber-tree-name").ClickAsync();
            await PanelRow(page, site.Data.AboutId).Locator(".zauber-tree-name").ClickAsync();
            await Assertions.Expect(panel.Locator(".zauber-picker-count")).ToHaveTextAsync("2 of 5 chosen");
            await Assertions.Expect(panel.Locator(".zauber-tree-chosen")).ToHaveCountAsync(2);
            // The same page clicked again is unchosen, and chosen again after that (the tree keeps no selection of
            // its own in a picker of several)
            await PanelRow(page, site.Data.AboutId).Locator(".zauber-tree-name").ClickAsync();
            await Assertions.Expect(panel.Locator(".zauber-picker-count")).ToHaveTextAsync("1 of 5 chosen");
            await Assertions.Expect(PanelRow(page, site.Data.AboutId).Locator(".zauber-tree-chosen")).ToHaveCountAsync(0);
            await PanelRow(page, site.Data.AboutId).Locator(".zauber-tree-name").ClickAsync();
            await Assertions.Expect(panel.Locator(".zauber-picker-count")).ToHaveTextAsync("2 of 5 chosen");
            await panel.Locator(".zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Choose" }).ClickAsync();
            await Assertions.Expect(panel).ToHaveCountAsync(0);
            await Assertions.Expect(related.Locator(".zauber-picked-name")).ToHaveTextAsync(["Features", "About us"]);

            // The media panel's grid: the folder opened, the image chosen, then Choose; the second image first, so the
            // order is the one chosen
            var gallery = Group(page, "Gallery");
            foreach (var imageId in new[] { made.ImageB!.Id, made.ImageA!.Id })
            {
                await gallery.GetByRole(AriaRole.Button, new() { Name = "Add media" }).ClickAsync();
                await PickMediaAsync(page, made, imageId);
            }

            await Assertions.Expect(gallery.Locator(".zauber-picked-name")).ToHaveTextAsync([made.ImageB.Name!, made.ImageA.Name!]);

            // The cropper: Change image picks the other image, then its focal point is typed
            var photo = Group(page, "Photo");
            await photo.GetByRole(AriaRole.Button, new() { Name = "Change image" }).ClickAsync();
            await PickMediaAsync(page, made, made.ImageB.Id);
            await Assertions.Expect(photo.Locator(".zauber-cropper-name")).ToHaveTextAsync(made.ImageB.Name!);
            var focalLeft = photo.GetByRole(AriaRole.Spinbutton, new() { Name = "Focal point from the left (%)" });
            await focalLeft.FillAsync("25");
            await focalLeft.PressAsync("Tab");
            var focalTop = photo.GetByRole(AriaRole.Spinbutton, new() { Name = "Focal point from the top (%)" });
            await focalTop.FillAsync("75");
            await focalTop.PressAsync("Tab");
            await Assertions.Expect(photo.GetByRole(AriaRole.Button, new() { Name = "Centre the focal point" })).ToBeVisibleAsync();

            // ---- Saved from the footer: every value stored as its editor writes it ----

            await page.Locator(".zauber-footer-actions").Last.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
            await Assertions.Expect(page.Locator(".zauber-toasts > .zauber-toast.ok .zauber-toast-title"))
                .ToHaveTextAsync($"'Editors {made.Tag}' saved");

            var values = await StoredValuesAsync(made.PageId!.Value);
            Assert.Equal("Spring opening", values["titleText"]);
            Assert.Equal("Doors open at nine.", values["summary"]);
            Assert.Equal("42", values["quantity"]);
            Assert.Equal("True", values["featured"]);
            Assert.Equal("4", values["score"]);
            Assert.Equal(["green", "blue"], JsonSerializer.Deserialize<List<string>>(values["colours"]));
            Assert.Equal(["kitchen", "study"], JsonSerializer.Deserialize<List<string>>(values["rooms"])!.Order());
            Assert.Equal("large", values["size"]);
            Assert.Equal([made.TagIds[1], made.TagIds[0]], JsonSerializer.Deserialize<List<Guid>>(values["topics"]));
            Assert.Equal("2027-03-14T00:00:00", values["eventDate"]);
            Assert.Equal(AccentColour, values["accentColour"]);
            Assert.Equal("#0E9F8E", values["themeColour"]);
            Assert.Equal([site.Data.FeaturesId, site.Data.AboutId], values["relatedPages"].ToPickerIds());
            Assert.Equal([made.ImageB.Id, made.ImageA.Id], values["gallery"].ToPickerIds());
            var cropped = ImageCropperValue.Parse(values["photo"]);
            Assert.Equal(made.ImageB.Id, cropped.MediaId);
            Assert.Equal(0.25m, cropped.FocalPoint?.Left);
            Assert.Equal(0.75m, cropped.FocalPoint?.Top);

            // ---- Opened again: each editor shows its value ----

            await OpenAsync(page, made);
            await Assertions.Expect(Group(page, "Title text").Locator("input")).ToHaveValueAsync("Spring opening");
            await Assertions.Expect(Group(page, "Title text").Locator(".zauber-field-meta [aria-hidden=true]")).ToHaveTextAsync("14 / 60");
            await Assertions.Expect(Group(page, "Summary").Locator("textarea")).ToHaveValueAsync("Doors open at nine.");
            await Assertions.Expect(Group(page, "Quantity").GetByRole(AriaRole.Spinbutton, new() { Name = "Quantity" })).ToHaveValueAsync("42");
            await Assertions.Expect(Group(page, "Featured").GetByRole(AriaRole.Switch, new() { Name = "Featured" })).ToHaveAttributeAsync("aria-checked", "true");
            await Assertions.Expect(Group(page, "Score").GetByRole(AriaRole.Radio, new() { Name = "Rate 4", Exact = true })).ToHaveAttributeAsync("aria-checked", "true");
            await Assertions.Expect(Group(page, "Score").GetByRole(AriaRole.Radio, new() { Name = "Rate 5", Exact = true })).ToHaveAttributeAsync("aria-checked", "false");
            await Assertions.Expect(Group(page, "Colours").Locator(".rz-chip-text")).ToHaveTextAsync(["Green", "Blue"]);
            foreach (var (room, ticked) in new[] { ("Kitchen", "true"), ("Hall", "false"), ("Study", "true") })
            {
                await Assertions.Expect(Group(page, "Rooms").GetByRole(AriaRole.Option, new() { Name = room })).ToHaveAttributeAsync("aria-selected", ticked);
            }

            await Assertions.Expect(Group(page, "Size").GetByRole(AriaRole.Radio, new() { Name = "Large" })).ToHaveAttributeAsync("aria-checked", "true");
            await Assertions.Expect(Group(page, "Topics").Locator(".rz-chip-text")).ToHaveTextAsync([$"Beta {made.Tag}", $"Alpha {made.Tag}"]);
            await Assertions.Expect(Group(page, "Event date").GetByRole(AriaRole.Textbox, new() { Name = "Event date" })).ToHaveValueAsync("3/14/2027");
            await Assertions.Expect(Group(page, "Accent colour").Locator(".zauber-colour-hex")).ToHaveTextAsync(AccentHex);
            foreach (var colour in ThemeColours)
            {
                await Assertions.Expect(Group(page, "Theme colour").GetByRole(AriaRole.Button, new() { Name = colour }))
                    .ToHaveAttributeAsync("aria-pressed", colour == "#0E9F8E" ? "true" : "false");
            }

            await Assertions.Expect(Group(page, "Related pages").Locator(".zauber-picked-name")).ToHaveTextAsync(["Features", "About us"]);
            await Assertions.Expect(Group(page, "Gallery").Locator(".zauber-picked-name")).ToHaveTextAsync([made.ImageB.Name!, made.ImageA.Name!]);
            await Assertions.Expect(Group(page, "Photo").Locator(".zauber-cropper-name")).ToHaveTextAsync(made.ImageB.Name!);
            await Assertions.Expect(Group(page, "Photo").GetByRole(AriaRole.Spinbutton, new() { Name = "Focal point from the left (%)" })).ToHaveValueAsync("25");
            await Assertions.Expect(Group(page, "Photo").GetByRole(AriaRole.Spinbutton, new() { Name = "Focal point from the top (%)" })).ToHaveValueAsync("75");
            await AdminPage.AssertNoErrorAsync(page);

            // Deleted while the page is open, so its editor leaves it on a live circuit (ZA-782)
            await DeletePageWhileOpenAsync(page, made);
            done = true;
        }
        finally
        {
            // Said only when the test got through: a failure of its own is not hidden by this one
            var left = await RemoveAsync(made);
            if (context != null)
            {
                await context.DisposeAsync();
            }

            Assert.True(!done || left.Count == 0, "The test's data was not all removed: " + string.Join("; ", left));
        }
    }

    // The value Radzen's colour picker gives the colour chosen from its list
    private const string AccentColour = "rgb(4, 51, 255)";

    // How the editor shows it beside its swatch (RV-33)
    private const string AccentHex = "#0433FF";

    private static readonly List<string> ThemeColours = ["#1F3A8A", "#0E9F8E", "#DB2777"];

    private static async Task OpenAsync(IPage page, Made made)
    {
        await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{made.PageId}");
        await page.Locator("input.zauber-name-field").WaitForAsync();
        await AdminPage.WaitForLoadedAsync(page);
    }

    // The editor's controls: one group named by the property (DynamicContentProperty); an editor's own group of the
    // same name (the theme colours') is inside it
    private static ILocator Group(IPage page, string property) =>
        page.Locator($"[role=group][aria-label=\"{property}\"]").First;

    // A drop-down's list, opened: Radzen moves it out of the editor while it is open
    private static async Task<ILocator> OpenListAsync(IPage page, ILocator group)
    {
        var box = group.GetByRole(AriaRole.Combobox);
        await box.ClickAsync();
        var list = page.Locator($"[id=\"{await box.GetAttributeAsync("aria-controls")}\"]");
        await list.WaitForAsync();
        return list;
    }

    // A node's row in the side panel's tree, by the id its template marks its name with
    private static ILocator PanelRow(IPage page, Guid itemId) =>
        page.Locator("[data-zauber-panel] .rz-treenode-content")
            .Filter(new LocatorFilterOptions { Has = page.Locator($"[data-zauber-tree-item=\"{itemId:D}\"]") });

    // In the media panel (the picker's Add media, the cropper's Change image; R6.6's grid): the test's folder opened by
    // its card, the image's card chosen, then Choose; the panel closes
    private static async Task PickMediaAsync(IPage page, Made made, Guid imageId)
    {
        var panel = page.Locator("[data-zauber-panel]");
        await Assertions.Expect(panel).ToHaveCountAsync(1);
        await panel.Locator($"[data-zauber-media-item=\"{made.FolderId!.Value:D}\"]").ClickAsync();
        await panel.Locator($"[data-zauber-media-item=\"{imageId:D}\"]").ClickAsync();
        await Assertions.Expect(panel.Locator($"[data-zauber-media-item=\"{imageId:D}\"]")).ToHaveAttributeAsync("aria-pressed", "true");
        await panel.Locator(".zauber-footer-actions").Last.GetByRole(AriaRole.Button, new() { Name = "Choose" }).ClickAsync();
        await Assertions.Expect(panel).ToHaveCountAsync(0);
    }

    // The page's values as saved: its draft's when it has one
    private async Task<Dictionary<string, string>> StoredValuesAsync(Guid pageId)
    {
        var stored = await site.Data.GetPageAsync(pageId) ?? throw new InvalidOperationException("The page is gone.");
        var saved = stored.UnpublishedContent?.JsonContent ?? stored;
        return saved.PropertyData.ToDictionary(p => p.Alias, p => p.Value);
    }

    private async Task DeletePageWhileOpenAsync(IPage page, Made made)
    {
        var pageId = made.PageId!.Value;
        await site.Data.DeletePageAsync(pageId);
        made.PageId = null;
        await AdminPage.WaitForUrlAsync(page, url => !url.Contains(pageId.ToString(), StringComparison.OrdinalIgnoreCase));
    }

    // ---- The test's own data: a type with one property of each editor, a page of it under Legal, two images in a
    //      folder of their own and two tags ----

    private sealed class Made
    {
        public string Tag { get; } = Guid.NewGuid().ToString("N")[..8];
        public Guid? FolderId { get; set; }
        public MediaItem? ImageA { get; set; }
        public MediaItem? ImageB { get; set; }
        public List<Guid> TagIds { get; } = [];
        public Guid? TypeId { get; set; }
        public Guid? PageId { get; set; }
    }

    private static readonly List<DataListItem> ColourItems =
        [new() { Name = "Red", Value = "red" }, new() { Name = "Green", Value = "green" }, new() { Name = "Blue", Value = "blue" }];

    private static readonly List<DataListItem> RoomItems =
        [new() { Name = "Kitchen", Value = "kitchen" }, new() { Name = "Hall", Value = "hall" }, new() { Name = "Study", Value = "study" }];

    private static readonly List<DataListItem> SizeItems =
        [new() { Name = "Small", Value = "small" }, new() { Name = "Medium", Value = "medium" }, new() { Name = "Large", Value = "large" }];

    private async Task MakeAsync(Made made)
    {
        var ct = TestContext.Current.CancellationToken;
        var folder = await site.Data.AsAdministratorAsync(async sp => Ok(await sp.GetRequiredService<IMediaService>()
            .SaveMediaAsync(new SaveMediaParameters
            {
                MediaToSave = new MediaItem { Name = $"Editors {made.Tag}", MediaType = MediaType.Folder }
            }, ct), "Folder"));
        made.FolderId = folder.Id;
        made.ImageA = await ImageAsync($"editors-a-{made.Tag}.png", new SKColor(0x1F, 0x3A, 0x8A), folder.Id, ct);
        made.ImageB = await ImageAsync($"editors-b-{made.Tag}.png", new SKColor(0xDB, 0x27, 0x77), folder.Id, ct);

        foreach (var name in new[] { $"Alpha {made.Tag}", $"Beta {made.Tag}" })
        {
            var tag = await site.Data.AsAdministratorAsync(async sp => Ok(await sp.GetRequiredService<ITagService>()
                .SaveTagAsync(new SaveTagParameters { TagName = name }, ct), "Tag"));
            made.TagIds.Add(tag.Id);
        }

        var tab = new Tab { Name = "Content", SortOrder = 1 };
        var tabs = new ContentType().Tabs;
        tabs.Insert(0, tab);
        List<PropertyType> properties =
        [
            Property("Title text", "titleText", tab, new TextProperty(), new TextContentSettingsModel { MaxLength = 60 }),
            Property("Summary", "summary", tab, new TextAreaProperty(), new TextContentSettingsModel { MaxLength = 200 }),
            Property("Quantity", "quantity", tab, new NumericProperty(), new NumericPropertySettingsModel()),
            Property("Featured", "featured", tab, new SwitchProperty(), null),
            Property("Score", "score", tab, new RatingProperty(), new RatingPropertySettingsModel { AmountOfStars = 5 }),
            Property("Colours", "colours", tab, new DropdownListProperty(), new ListPropertySettingsModel { Items = ColourItems }),
            Property("Rooms", "rooms", tab, new CheckboxListProperty(), new ListPropertySettingsModel { Items = RoomItems }),
            Property("Size", "size", tab, new RadioButtonListProperty(), new ListPropertySettingsModel { Items = SizeItems }),
            Property("Topics", "topics", tab, new TagsProperty(), new TagPropertySettingsModel()),
            Property("Event date", "eventDate", tab, new DatePickerProperty(), new DatePickerPropertySettingsModel()),
            Property("Accent colour", "accentColour", tab, new ColourPickerProperty(), null),
            Property("Theme colour", "themeColour", tab, new ColourThemePickerProperty(), new ColourThemePickerSettings { HexColours = ThemeColours }),
            Property("Related pages", "relatedPages", tab, new ContentPickerProperty(), new ContentPickerSettings { MaxAllowed = 5 }),
            Property("Gallery", "gallery", tab, new MediaPickerProperty(), new MediaPickerSettings { MaxAllowed = 5 }),
            Property("Photo", "photo", tab, new ImageCropperProperty(), new ImageCropperSettings())
        ];
        for (var i = 0; i < properties.Count; i++)
        {
            properties[i].SortOrder = i + 1;
        }

        var type = await site.Data.AsAdministratorAsync(async sp => Ok(await sp.GetRequiredService<IContentService>()
            .SaveContentTypeAsync(new SaveContentTypeParameters
            {
                ContentType = new ContentType
                {
                    Name = $"Editors {made.Tag}", Alias = $"editors{made.Tag}", Icon = "tune",
                    ContentProperties = properties, Tabs = tabs
                }
            }, ct), "Type"));
        made.TypeId = type.Id;
        await site.Data.AllowUnderLegalAsync(type.Id);

        // Never published, with the cropper's image: the one editor that needs a value to start from
        var content = new ContentItem
        {
            Name = $"Editors {made.Tag}", ContentTypeId = type.Id, ContentTypeAlias = type.Alias,
            ParentId = site.Data.LegalId, Published = false
        };
        content.PropertyData.Add(new ContentPropertyValue
        {
            ContentId = content.Id, Alias = "photo", ContentTypePropertyId = properties.Single(p => p.Alias == "photo").Id,
            Value = new ImageCropperValue { MediaId = made.ImageA.Id, Src = made.ImageA.Url }.ToJson()
        });
        var saved = await site.Data.AsAdministratorAsync(async sp => Ok(await sp.GetRequiredService<IContentService>()
            .SaveContentAsync(new SaveContentParameters { Content = content, Blocks = [] }, ct), "Page"));
        made.PageId = saved.Id;
    }

    private Task<MediaItem> ImageAsync(string name, SKColor colour, Guid folderId, CancellationToken ct) =>
        site.Data.AsAdministratorAsync(async sp => Ok(await sp.GetRequiredService<IMediaService>()
            .SaveMediaAsync(new SaveMediaParameters
            {
                FileToSave = SampleFiles.Image(name, 800, 600, colour, new SKColor(0xF5, 0x9E, 0x0B)),
                ParentFolderId = folderId
            }, ct), $"Image {name}"));

    // Removes what was made, the page first (its type cannot go while it has one); what could not go is returned
    private Task<List<string>> RemoveAsync(Made made) =>
        site.Data.AsAdministratorAsync(async sp =>
        {
            var left = new List<string>();
            var content = sp.GetRequiredService<IContentService>();
            if (made.PageId is { } pageId && !(await content.DeleteContentAsync(
                    new DeleteContentParameters { ContentId = pageId, MoveToRecycleBin = false })).Success)
            {
                left.Add("the page");
            }

            if (made.TypeId is { } typeId && !(await content.DeleteContentTypeAsync(
                    new DeleteContentTypeParameters { ContentTypeId = typeId })).Success)
            {
                left.Add("the content type");
            }

            var tags = sp.GetRequiredService<ITagService>();
            foreach (var tagId in made.TagIds)
            {
                if (!(await tags.DeleteTagAsync(new DeleteTagParameters { Id = tagId })).Success)
                {
                    left.Add("a tag");
                }
            }

            // The images with their files, then their folder (a folder goes only when it is empty)
            var media = sp.GetRequiredService<IMediaService>();
            foreach (var mediaId in new[] { made.ImageA?.Id, made.ImageB?.Id, made.FolderId }.OfType<Guid>())
            {
                if (!(await media.DeleteMediaAsync(new DeleteMediaParameters { MediaId = mediaId, MoveToRecycleBin = false })).Success)
                {
                    left.Add($"the media item {mediaId}");
                }
            }

            return left;
        });

    private static PropertyType Property(string name, string alias, Tab tab, IContentProperty editor, object? settings) => new()
    {
        Name = name,
        Alias = alias,
        Component = editor.GetType().FullName,
        ComponentAlias = editor.Alias,
        TabId = tab.Id,
        TabAlias = tab.Alias,
        Settings = settings == null ? string.Empty : JsonSerializer.Serialize(settings)
    };

    private static T Ok<T>(ZauberCMS.Core.Shared.Models.HandlerResult<T> result, string what) =>
        result.Success && result.Entity != null
            ? result.Entity
            : throw new InvalidOperationException($"{what}: {string.Join("; ", result.Messages.Select(m => m.Message))}");
}
