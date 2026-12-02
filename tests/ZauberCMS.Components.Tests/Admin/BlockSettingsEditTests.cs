using System.Runtime.CompilerServices;
using Blazored.Modal;
using Blazored.Modal.Services;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Components.Admin.ContentSection;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Editors.Models;
using ZauberCMS.Components.Shared;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Membership.Interfaces;
using ZauberCMS.Core.Membership.Models;
using ZauberCMS.Core.Plugins;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// A block's settings in its panel (UI redesign R4.10d; guide §8.6, §8.11; mock-ups blocklist/bl-20–bl-22; RV-36): a
/// block whose list gives its type a settings type has Content | Settings views in the panel's title row, each with
/// its element type's own tabs; Done keeps the block and its settings row in the scope and gives both back, Cancel rolls
/// both back; a type without settings has no views. The panels are opened as a block list opens them, and their opener
/// commits or rolls back as the list does. Discovery scans ZauberCMS's own assemblies (its editors and validators), so
/// these run apart from the tests that set other ones.
/// </summary>
[Collection(ZauberCMS.Components.Tests.Accessibility.ScannedAssembliesCollection.Name)]
public class BlockSettingsEditTests
{
    [Fact]
    public async Task Done_commits_both()
    {
        using var site = new SettingsPanels();
        var root = ContentEditScope.CreateRoot();
        var block = site.Block("The studio");
        var scope = root.BeginChild();
        var (opened, result) = await site.OpenAsync(block, scope, site.SettingsTypeId);

        // The views after the title: Content first and chosen; the settings type's own tab once Settings is chosen
        var views = site.Host.Find("[data-zauber-panel] .zauber-panel-titlebar [role='radiogroup']");
        Assert.Equal("Block view", views.GetAttribute("aria-label"));
        var buttons = views.QuerySelectorAll("[role='radio']");
        Assert.Equal(["Content", "Settings"], buttons.Select(b => b.QuerySelector(".rz-button-text")!.TextContent.Trim()));
        Assert.Equal("true", buttons[0].GetAttribute("aria-checked"));
        Assert.Contains("Content", site.TabNames());

        await site.ChooseViewAsync("Settings");
        site.Host.WaitForAssertion(() => Assert.Equal(["Layout"], site.TabNames()));
        await site.TypeAsync(site.AnchorId, "the-studio");

        // Done keeps both in the scope the opener commits, and gives both back: a new settings row of the settings type,
        // owned as its block is
        await site.Done().ClickAsync(new MouseEventArgs());
        await opened;
        var edit = Assert.IsType<BlockEditResult>(result.Value!.Data);
        Assert.Equal(block.Id, edit.Block.Id);
        var settings = Assert.IsType<Content>(edit.Settings);
        Assert.Equal(site.SettingsTypeId, settings.ContentTypeId);
        Assert.True(settings.IsNestedContent);
        Assert.Equal(block.RelatedContentId, settings.RelatedContentId);
        Assert.False(string.IsNullOrWhiteSpace(settings.Name));
        Assert.True(scope.IsClosed);
        Assert.NotNull(root.GetDraft(block.Id));
        Assert.Equal("the-studio", root.GetDraft(settings.Id)!.PropertyData.Single(p => p.ContentTypePropertyId == site.AnchorId).Value);
        Assert.Empty(root.ProblemsOf(block.Id));
    }

    [Fact]
    public async Task Cancel_rolls_back_settings()
    {
        using var site = new SettingsPanels();
        var root = ContentEditScope.CreateRoot();
        var block = site.Block("The studio");
        var stored = site.Settings(block, "as-stored");
        var scope = root.BeginChild();
        var (opened, result) = await site.OpenAsync(block, scope, site.SettingsTypeId, stored, settingsView: true);

        // Opened from the row's Settings: on the Settings view, the stored row's value in it
        var views = site.Host.Find("[data-zauber-panel] .zauber-panel-titlebar [role='radiogroup']");
        Assert.Equal("true", views.QuerySelectorAll("[role='radio']")[1].GetAttribute("aria-checked"));
        await site.TypeAsync(site.AnchorId, "changed");

        // Cancel asks first (it has changes), then nothing done in the panel is kept: the stored row is as it was
        await site.Cancel().ClickAsync(new MouseEventArgs());
        await opened;
        Assert.Equal(1, site.Prompt.Asked);
        Assert.False(result.Value!.Confirmed);
        Assert.True(scope.IsClosed);
        Assert.Null(root.GetDraft(stored.Id));
        Assert.Null(root.GetDraft(block.Id));
        Assert.Equal("as-stored", stored.PropertyData.Single(p => p.ContentTypePropertyId == site.AnchorId).Value);
    }

    [Fact]
    public async Task No_view_without_settings_type()
    {
        using var site = new SettingsPanels();
        var root = ContentEditScope.CreateRoot();
        var block = site.Block("How visits work");
        // A settings row the block had before its list gave its type none (RV-292)
        var stale = site.Settings(block, "stale");
        var scope = root.BeginChild();
        var (opened, result) = await site.OpenAsync(block, scope, settingsTypeId: null, stale);

        // No views (bl-22): the title row's slot is empty, one Content tab
        Assert.Empty(site.Host.FindAll("[data-zauber-panel] .zauber-panel-titlebar"));
        Assert.Empty(site.Host.FindAll("[data-zauber-panel] [role='radiogroup']"));
        Assert.Equal(["Content"], site.TabNames());

        // Done gives the block back with no settings row: the row it had is no longer its
        await site.Done().ClickAsync(new MouseEventArgs());
        await opened;
        var edit = Assert.IsType<BlockEditResult>(result.Value!.Data);
        Assert.Null(edit.Settings);
        Assert.Null(root.GetDraft(stale.Id));
    }

    [Fact]
    public async Task Settings_problems_show_the_settings_view_and_go_with_the_block()
    {
        using var site = new SettingsPanels();
        var root = ContentEditScope.CreateRoot();
        var level1 = site.Block("Before you visit");
        var level2 = site.Block("The studio");
        var scope1 = root.BeginChild();
        var first = await site.OpenAsync(level1, scope1, settingsTypeId: null);
        var scope2 = scope1.BeginChild();
        var (second, _) = await site.OpenAsync(level2, scope2, site.SettingsTypeId);

        // Done checks the block (its Title changed), then its settings: the Anchor is required, so the panel stays open on
        // its Settings view, the field marked
        await site.TypeAsync(site.TitleId, "The studio, upstairs");
        await site.Done().ClickAsync(new MouseEventArgs());
        site.Host.WaitForAssertion(() => Assert.Equal("true",
            site.Host.FindAll("[data-zauber-panel]")[^1].QuerySelectorAll(".zauber-panel-titlebar [role='radio']")[1].GetAttribute("aria-checked")));
        Assert.Equal(2, site.Host.FindAll("[data-zauber-panel]").Count);
        Assert.False(scope2.IsClosed);
        var anchor = site.Host.FindAll($"[data-zauber-panel] [data-zauber-property='{site.AnchorId}'] input")[^1];
        Assert.Equal("true", anchor.GetAttribute("aria-invalid"));

        // Back keeps the block and its settings with the problem, under the block: its row says so (R4.12)
        await site.Host.Find("button[aria-label='Back to the level above, keeping changes']").ClickAsync(new MouseEventArgs());
        await second;
        Assert.True(scope2.IsClosed);
        Assert.NotNull(scope1.GetDraft(level2.Id));
        var problem = Assert.Single(scope1.ProblemsOf(level2.Id));
        Assert.Equal(site.AnchorId, problem.PropertyId);
        Assert.Equal("Anchor is required", problem.Message);
        Assert.False(first.Opened.IsCompleted);
    }

    [Fact]
    public async Task ZA1364_Shared_composition_between_block_and_settings_keeps_problems_and_view_targeting_separate()
    {
        using var site = new SettingsPanels(shareComposition: true);
        var root = ContentEditScope.CreateRoot();
        var level1 = site.Block("Before you visit");
        var level2 = site.Block("The studio");
        var scope1 = root.BeginChild();
        var first = await site.OpenAsync(level1, scope1, settingsTypeId: null);
        var scope2 = scope1.BeginChild();
        var (second, _) = await site.OpenAsync(level2, scope2, site.SettingsTypeId);

        // Content's shared property is filled ("Studio shared"), Settings' shared property is left empty (required).
        await site.TypeInViewAsync(inSettings: false, site.SharedId, "Studio shared");
        await site.Host.Find("button[aria-label='Back to the level above, keeping changes']").ClickAsync(new MouseEventArgs());
        await second;

        // Reopen level 2: Settings' problem MUST be attached to Settings' input, NEVER Content's (ZA-1364).
        var reopenScope = scope1.BeginChild();
        var (_, _) = await site.OpenAsync(scope1.GetDraft(level2.Id)!, reopenScope, site.SettingsTypeId,
            settings: scope1.Drafts.FirstOrDefault(d => d.ContentTypeId == site.SettingsTypeId));
        var contentShared = site.InputInView(inSettings: false, site.SharedId);
        var settingsShared = site.InputInView(inSettings: true, site.SharedId);
        Assert.NotEqual("true", contentShared.GetAttribute("aria-invalid"));
        Assert.Equal("true", settingsShared.GetAttribute("aria-invalid"));

        // Opening with a Content target for the shared property MUST stay on Content (not switch to Settings).
        var targetScope = root.BeginChild();
        targetScope.Target = new BlockTarget(level2.Id, site.SharedId, InSettings: false);
        await site.OpenAsync(level2, targetScope, site.SettingsTypeId);
        var radios = site.Host.FindAll("[data-zauber-panel]")[^1].QuerySelectorAll(".zauber-panel-titlebar [role='radio']");
        Assert.Equal("true", radios[0].GetAttribute("aria-checked"));

        // Opening with a Settings target for the shared property MUST switch to Settings.
        var settingsTargetScope = root.BeginChild();
        settingsTargetScope.Target = new BlockTarget(level2.Id, site.SharedId, InSettings: true);
        await site.OpenAsync(level2, settingsTargetScope, site.SettingsTypeId);
        var settingsRadios = site.Host.FindAll("[data-zauber-panel]")[^1].QuerySelectorAll(".zauber-panel-titlebar [role='radio']");
        Assert.Equal("true", settingsRadios[1].GetAttribute("aria-checked"));

        // Recorded problem on scope1 carries InSettings = true
        var problem = Assert.Single(scope1.ProblemsOf(level2.Id));
        Assert.True(problem.InSettings);
        Assert.Equal(site.SharedId, problem.PropertyId);
        Assert.False(first.Opened.IsCompleted);
    }

    [Fact]
    public async Task ZA1365_Content_error_summary_is_hidden_when_switching_to_Settings_view()
    {
        using var site = new SettingsPanels(shareComposition: true);
        var root = ContentEditScope.CreateRoot();
        var block = site.Block("The studio");
        var scope = root.BeginChild();
        var (opened, _) = await site.OpenAsync(block, scope, site.SettingsTypeId);

        // Fill Settings' required Shared field so Settings has zero errors; leave Content's Shared empty and press Done.
        await site.ChooseViewAsync("Settings");
        await site.TypeInViewAsync(inSettings: true, site.SharedId, "settings-ok");
        await site.ChooseViewAsync("Content");
        await site.Done().ClickAsync(new MouseEventArgs());

        // Refused Done on Content shows Content's FormErrorSummary.
        site.Host.WaitForAssertion(() =>
        {
            var visibleSummaries = site.Host.FindAll("[data-zauber-panel] .zauber-form-errors")
                .Where(e => e.Closest("[hidden]") == null).ToList();
            Assert.Single(visibleSummaries);
        });

        // Switching to Settings MUST hide Content's summary so Settings shows no stale Content banner (ZA-1365).
        await site.ChooseViewAsync("Settings");
        var visibleInSettings = site.Host.FindAll("[data-zauber-panel] .zauber-form-errors")
            .Where(e => e.Closest("[hidden]") == null).ToList();
        Assert.Empty(visibleInSettings);

        // Switching back to Content shows Content's summary again.
        await site.ChooseViewAsync("Content");
        var visibleBackInContent = site.Host.FindAll("[data-zauber-panel] .zauber-form-errors")
            .Where(e => e.Closest("[hidden]") == null).ToList();
        Assert.Single(visibleBackInContent);
        Assert.False(opened.IsCompleted);
    }

    /// <summary>
    /// Block panels on the side-panel shell, each a <see cref="ContentEditor"/> in block mode as the list opens it: an
    /// element type with a Title on its Content tab, and a settings type with an Anchor on its Layout tab.
    /// </summary>
    private sealed class SettingsPanels : IDisposable
    {
        private readonly ContentType _type;
        private readonly ContentType _settingsType;
        private readonly System.Reflection.Assembly?[] _scanned = AssemblyManager.Assemblies.ToArray();

        public SettingsPanels(bool shareComposition = false)
        {
            AssemblyManager.SetAssemblies([typeof(TextProperty).Assembly, typeof(Content).Assembly]);
            _type = Type("Image gallery", "imageGallery", "Content", TitleId, "Title", "title", isElement: true);
            // Its Anchor is required: a settings problem (R4.10d, R4.12)
            _settingsType = Type("Section settings", "sectionSettings", "Layout", AnchorId, "Anchor", "anchor", isElement: true,
                required: !shareComposition);

            if (shareComposition)
            {
                // Shared composition property (same PropertyType.Id on both block type and settings type, ZA-1364)
                var contentTab = _type.Tabs[0];
                _type.ContentProperties.Add(new PropertyType
                {
                    Id = SharedId, Name = "Shared", Alias = "shared", TabId = contentTab.Id, TabAlias = contentTab.Alias,
                    IsRequired = true, Component = typeof(TextProperty).FullName, ComponentAlias = new TextProperty().Alias
                });
                var settingsTab = _settingsType.Tabs[0];
                _settingsType.ContentProperties.Add(new PropertyType
                {
                    Id = SharedId, Name = "Shared", Alias = "shared", TabId = settingsTab.Id, TabAlias = settingsTab.Alias,
                    IsRequired = true, Component = typeof(TextProperty).FullName, ComponentAlias = new TextProperty().Alias
                });
            }

            AdminRenderer.AddActionsMenuServices(Context.Services);
            Context.Services.AddSingleton<IModalService, ModalService>();
            Context.Services.AddSingleton(Fake<IContentService>.Create((method, args) => method.Name switch
            {
                nameof(IContentService.GetContentTypeAsync) => Task.FromResult<ContentType?>(
                    args?[0] is GetContentTypeParameters { Id: var id } && id == _settingsType.Id ? _settingsType : _type),
                _ => ContentEditorFailureTests.EditorSite.DefaultResult(method.ReturnType)
            }));
            Context.Services.AddSingleton(Fake<IMembershipService>.Create((method, _) =>
                ContentEditorFailureTests.EditorSite.DefaultResult(method.ReturnType)));
            Context.Services.AddSingleton(new UserManager<User>(Fake<IUserStore<User>>.Create((_, _) => null), null!, null!,
                null!, null!, null!, null!, null!, null!));
            Context.Services.AddSingleton<IUnsavedChangesPrompt>(Prompt);
            Host = Context.Render<CascadingBlazoredModal>();
        }

        // "Discard unsaved changes?" answered Discard
        public UnsavedChangesTests.FakePrompt Prompt { get; } = new(true, false);

        public AdminTestContext Context { get; } = new();
        public IRenderedComponent<CascadingBlazoredModal> Host { get; }
        public Guid TitleId { get; } = Guid.NewGuid();
        public Guid AnchorId { get; } = Guid.NewGuid();
        public Guid SharedId { get; } = Guid.NewGuid();
        public Guid SettingsTypeId => _settingsType.Id;

        public Content Block(string title)
        {
            var block = new Content
            {
                Name = title, ContentTypeId = _type.Id, ContentTypeAlias = _type.Alias, IsNestedContent = true,
                Published = true, RelatedContentId = Guid.NewGuid()
            };
            block.PropertyData.Add(new ContentPropertyValue
            {
                ContentId = block.Id, ContentTypePropertyId = TitleId, Alias = "title", Value = title
            });
            return block;
        }

        /// <summary>A stored settings row of <paramref name="block"/>, its Anchor set.</summary>
        public Content Settings(Content block, string anchor)
        {
            var settings = new Content
            {
                Name = "Section settings", ContentTypeId = _settingsType.Id, ContentTypeAlias = _settingsType.Alias,
                IsNestedContent = true, Published = true, RelatedContentId = block.RelatedContentId
            };
            settings.PropertyData.Add(new ContentPropertyValue
            {
                ContentId = settings.Id, ContentTypePropertyId = AnchorId, Alias = "anchor", Value = anchor
            });
            return settings;
        }

        /// <summary>
        /// Opens <paramref name="block"/> in a block panel with <paramref name="scope"/>, as the list does (its settings
        /// type and row, on the Settings view when asked); the task ends once the panel has closed and its scope was
        /// committed or rolled back, as the list does it, and the box then holds the panel's result.
        /// </summary>
        public async Task<(Task Opened, StrongBox<ModalResult?> Result)> OpenAsync(Content block, ContentEditScope scope,
            Guid? settingsTypeId, Content? settings = null, bool settingsView = false)
        {
            var modal = Context.Services.GetRequiredService<IModalService>();
            var parameters = new Dictionary<string, object>
            {
                [nameof(ContentEditor.IsBlockList)] = true,
                [nameof(ContentEditor.EditScope)] = scope,
                [nameof(ContentEditor.Content)] = block
            };
            if (settingsTypeId is { } typeId)
            {
                parameters[nameof(ContentEditor.SettingsContentTypeId)] = typeId;
            }

            if (settings != null)
            {
                parameters[nameof(ContentEditor.Settings)] = settings;
            }

            if (settingsView)
            {
                parameters[nameof(ContentEditor.ShowSettingsView)] = true;
            }

            var reference = await Host.InvokeAsync(() => modal.OpenSidePanel<ContentEditor>(block.Name!, null, null, parameters));
            Host.WaitForAssertion(() => Assert.NotEmpty(Host.FindAll($"[data-zauber-panel] [data-zauber-property='{TitleId}']")));
            if (settingsTypeId != null)
            {
                Host.WaitForAssertion(() => Assert.NotEmpty(Host.FindAll("[data-zauber-panel] .zauber-panel-titlebar")));
            }

            var box = new StrongBox<ModalResult?>();
            return (Opener(reference, scope, box), box);
        }

        private static async Task Opener(IModalReference reference, ContentEditScope scope, StrongBox<ModalResult?> box)
        {
            var result = await reference.Result;
            box.Value = result;
            if (result.Confirmed)
            {
                scope.Commit();
            }
            else
            {
                scope.Rollback();
            }
        }

        /// <summary>The names of the tabs the top panel shows.</summary>
        public List<string> TabNames() => Host.FindAll("[data-zauber-panel] .zauber-block-tabs [role='tab']")
            .Select(t => t.TextContent.Trim()).ToList();

        /// <summary>Chooses a view in the top panel's Content | Settings switch.</summary>
        public Task ChooseViewAsync(string view) => Host
            .FindAll("[data-zauber-panel] .zauber-panel-titlebar [role='radio']")
            .Single(b => b.QuerySelector(".rz-button-text")!.TextContent.Trim() == view).ClickAsync(new MouseEventArgs());

        /// <summary>Types <paramref name="value"/> in the top panel's field of <paramref name="propertyId"/>.</summary>
        public Task TypeAsync(Guid propertyId, string value) =>
            Host.FindAll($"[data-zauber-panel] [data-zauber-property='{propertyId}'] input")[^1].ChangeAsync(new ChangeEventArgs { Value = value });

        /// <summary>The input for <paramref name="propertyId"/> in the top panel's Content (index 0) or Settings (index 1) view.</summary>
        public AngleSharp.Dom.IElement InputInView(bool inSettings, Guid propertyId)
        {
            var top = Host.FindAll("[data-zauber-panel]")[^1];
            var view = top.QuerySelectorAll(".zauber-ws-panels > div")[inSettings ? 1 : 0];
            return view.QuerySelector($"[data-zauber-property='{propertyId}'] input")!;
        }

        public Task TypeInViewAsync(bool inSettings, Guid propertyId, string value) =>
            InputInView(inSettings, propertyId).ChangeAsync(new ChangeEventArgs { Value = value });

        /// <summary>The top panel's Done.</summary>
        public AngleSharp.Dom.IElement Done() => FooterButton("Done");

        /// <summary>The top panel's Cancel.</summary>
        public AngleSharp.Dom.IElement Cancel() => FooterButton("Cancel");

        private AngleSharp.Dom.IElement FooterButton(string text) =>
            Host.FindAll("[data-zauber-panel] .zauber-footer-actions button").Last(b => b.TextContent.Trim().StartsWith(text, StringComparison.Ordinal));

        private static ContentType Type(string name, string alias, string tabName, Guid propertyId, string propertyName,
            string propertyAlias, bool isElement, bool required = false)
        {
            var type = new ContentType { Name = name, Alias = alias, IsElementType = isElement };
            var tab = new Tab { Name = tabName, SortOrder = 1 };
            type.Tabs.Insert(0, tab);
            type.ContentProperties.Add(new PropertyType
            {
                Id = propertyId, Name = propertyName, Alias = propertyAlias, TabId = tab.Id, TabAlias = tab.Alias,
                IsRequired = required, Component = typeof(TextProperty).FullName, ComponentAlias = new TextProperty().Alias
            });
            return type;
        }

        public void Dispose()
        {
            Context.Dispose();
            AssemblyManager.SetAssemblies(_scanned);
        }
    }
}
