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
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Membership.Interfaces;
using ZauberCMS.Core.Membership.Models;
using ZauberCMS.Core.Plugins;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// The block panels' commit rule (UI redesign R4.12; guide §8.6; mock-up blocklist/bl-28): Back (as a peek, a crumb and
/// Close all's Keep) commits the level with its errors marked, the problems kept in the scope with its values, so they
/// commit and roll back with it; Done checks its own block and stays open while it is invalid, and a child's problems
/// never stop it: their marks go up with it. The panels here are opened as a block list opens them, and their opener
/// commits or rolls back as the list does. Discovery scans ZauberCMS's own assemblies (its editors and validators), so
/// these run apart from the tests that set other ones.
/// </summary>
[Collection(ZauberCMS.Components.Tests.Accessibility.ScannedAssembliesCollection.Name)]
public class ContentEditorBlockBackTests
{
    [Fact]
    public async Task Back_with_errors_commits_and_marks_block_invalid()
    {
        using var site = new BlockPanels();
        var root = ContentEditScope.CreateRoot();
        var level1 = site.Block("Before you visit", "Before you visit");
        var level2 = site.Block("Getting here", "Getting here");
        var scope1 = root.BeginChild();
        var first = await site.OpenAsync(level1, scope1);
        var scope2 = scope1.BeginChild();
        var second = await site.OpenAsync(level2, scope2);
        await site.TypeTitleAsync(string.Empty);

        // Level 2's Back says it keeps the changes, and so it does: with its Title emptied, it closes all the same
        var back = site.Host.Find("button[aria-label='Back to the level above, keeping changes']");
        await back.ClickAsync(new MouseEventArgs());
        await second;

        // Its values and its problem are in level 1's scope now; level 1 stays open
        site.Host.WaitForAssertion(() => Assert.Single(site.Host.FindAll("[data-zauber-panel]")));
        Assert.True(scope2.IsClosed);
        Assert.NotNull(scope1.GetDraft(level2.Id));
        var problem = Assert.Single(scope1.ProblemsOf(level2.Id));
        Assert.Equal(site.TitleId, problem.PropertyId);
        Assert.Equal("Title is required", problem.Message);

        // Rolled back, the mark goes with the values
        var other = root.BeginChild();
        other.SetProblems(level2.Id, [new BlockProblem(site.TitleId, "Title is required")]);
        other.Rollback();
        Assert.Empty(root.ProblemsOf(level2.Id));
        Assert.False(first.IsCompleted);
    }

    [Fact]
    public async Task Done_with_invalid_child_commits_and_keeps_mark()
    {
        using var site = new BlockPanels();
        var root = ContentEditScope.CreateRoot();
        var level1 = site.Block("Before you visit", title: null);
        var level2 = site.Block("Getting here", "Getting here");
        var scope1 = root.BeginChild();
        var first = await site.OpenAsync(level1, scope1);
        var scope2 = scope1.BeginChild();
        var second = await site.OpenAsync(level2, scope2);
        await site.TypeTitleAsync(string.Empty);
        await site.Host.Find("button[aria-label='Back to the level above, keeping changes']").ClickAsync(new MouseEventArgs());
        await second;
        site.Host.WaitForAssertion(() => Assert.Single(site.Host.FindAll("[data-zauber-panel]")));

        // Done checks level 1's own fields: its Title is empty, so it stays open, the field marked
        await site.Done().ClickAsync(new MouseEventArgs());
        site.Host.WaitForAssertion(() => Assert.Single(site.Host.FindAll("[data-zauber-invalid='true']")));
        Assert.Single(site.Host.FindAll("[data-zauber-panel]"));
        Assert.False(scope1.IsClosed);

        // Filled, Done commits it: its child's problem does not stop it, and goes up with it, marked
        await site.Host.Find("[data-zauber-panel] input").ChangeAsync(new ChangeEventArgs { Value = "Before you visit" });
        await site.Done().ClickAsync(new MouseEventArgs());
        await first;
        Assert.True(scope1.IsClosed);
        Assert.NotNull(root.GetDraft(level1.Id));
        Assert.NotNull(root.GetDraft(level2.Id));
        Assert.Empty(root.ProblemsOf(level1.Id));
        Assert.Single(root.ProblemsOf(level2.Id));
        Assert.Equal([level2.Id], root.Problems.Keys);
    }

    [Fact]
    public async Task ZA1362_Done_on_level_2_immediately_followed_by_Done_on_level_1_commits_level_2_draft()
    {
        using var site = new BlockPanels();
        var root = ContentEditScope.CreateRoot();
        var level1 = site.Block("Before you visit", "Before you visit");
        var level2 = site.Block("Getting here", "Getting here");
        var scope1 = root.BeginChild();
        var first = await site.OpenAsync(level1, scope1);
        var scope2 = scope1.BeginChild();
        var second = await site.OpenAsync(level2, scope2);
        await site.TypeTitleAsync("Updated child");

        var panels = site.Host.FindAll("[data-zauber-panel]");
        var done1Button = panels[0].QuerySelectorAll(".zauber-footer-actions button")
            .Last(b => b.TextContent.Trim().StartsWith("Done", StringComparison.Ordinal));
        var done2Button = panels[1].QuerySelectorAll(".zauber-footer-actions button")
            .Last(b => b.TextContent.Trim().StartsWith("Done", StringComparison.Ordinal));

        // Click Done on level 2: before the close animation finishes, level 1 must not become interactive (non-inert)
        // while level 2's scope is still uncommitted (ZA-1362).
        var done2 = done2Button.ClickAsync(new MouseEventArgs());
        site.Host.WaitForAssertion(() =>
        {
            var level1Frame = site.Host.FindAll(".zauber-panel-frame")[0];
            Assert.False(level1Frame.HasAttribute("inert"), "Level 1 should have moved back to depth 0");
        });

        // Level 1 is now interactive (not inert): level 2's draft MUST already have committed into level 1's scope,
        // even while level 2's slide-out animation is still in progress.
        Assert.True(scope2.IsClosed, "Level 2 scope was still uncommitted after level 1 became interactive (ZA-1362 race)");
        Assert.NotNull(scope1.GetDraft(level2.Id));

        // Immediately clicking Done on level 1 while level 2's close animation is still running commits both into root.
        var done1 = done1Button.ClickAsync(new MouseEventArgs());
        await Task.WhenAll(done2, done1, second, first).WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken);

        Assert.True(scope1.IsClosed);
        var savedChild = root.GetDraft(level2.Id);
        Assert.NotNull(savedChild);
        Assert.Equal("Updated child", savedChild.PropertyData.Single(p => p.ContentTypePropertyId == site.TitleId).Value);
    }

    [Fact]
    public async Task ZA1363_Reopened_block_with_nested_list_count_problem_refuses_Done_until_fixed()
    {
        using var site = new BlockPanels();
        var root = ContentEditScope.CreateRoot();
        var child1 = site.Block("Child 1", "Child 1");
        var container = site.ContainerBlock("Container", [child1]);

        // Container already carries an under-min count problem in scope (e.g. after deleting a child and pressing Back,
        // or after a refused page save).
        root.SetProblems(container.Id, [new BlockProblem(site.ChildrenId, "This list needs at least 2 blocks. Add 1 more.")], []);

        var scope = root.BeginChild();
        var opened = await site.OpenContainerAsync(container, scope);

        // Press Done without adding a block: panel MUST stay open and keep the error under the list (ZA-1363).
        await site.Done().ClickAsync(new MouseEventArgs());
        Assert.False(scope.IsClosed, "Reopened block with a list count problem must not close on Done without fixing the list");
        Assert.False(opened.IsCompleted);
        Assert.Single(site.Host.FindAll("[data-zauber-panel]"));
        Assert.Contains("This list needs at least 2 blocks. Add 1 more.", site.Host.Markup, StringComparison.Ordinal);
        Assert.Single(root.ProblemsOf(container.Id));

        // Unchanged legacy block with NO prior problem in scope stays warn-only on Done (RV-464).
        var legacy = site.ContainerBlock("Legacy", [child1]);
        var legacyScope = root.BeginChild();
        var legacyOpened = await site.OpenContainerAsync(legacy, legacyScope);
        await site.Done().ClickAsync(new MouseEventArgs());
        await legacyOpened.WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken);
        Assert.True(legacyScope.IsClosed);
        Assert.Empty(root.ProblemsOf(legacy.Id));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task ZA1366_Blank_page_name_falls_back_to_Page_crumb_in_block_panel(string? pageName)
    {
        using var site = new BlockPanels();
        var root = ContentEditScope.CreateRoot();
        root.ItemName = () => pageName;
        var level1 = site.Block("Hero", "Hero");
        var scope1 = root.BeginChild();
        await site.OpenAsync(level1, scope1);

        var crumb = site.Host.Find("[data-zauber-panel] button.zauber-panel-crumb");
        Assert.Equal("Page", crumb.TextContent.Trim());
        Assert.Contains("Level 1", site.Host.Find("[data-zauber-panel] .zauber-panel-level").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ZA1370_Read_only_block_panel_Back_button_does_not_say_keeping_changes()
    {
        using var site = new BlockPanels();
        var root = ContentEditScope.CreateRoot();
        root.ItemName = () => "Binned page";
        var level1 = site.Block("Before you visit", "Before you visit");
        var level2 = site.Block("Getting here", "Getting here");
        var scope1 = root.BeginChild();
        await site.OpenAsync(level1, scope1, readOnly: true);
        var scope2 = scope1.BeginChild();
        await site.OpenAsync(level2, scope2, readOnly: true);

        var topPanel = site.Host.FindAll("[data-zauber-panel]")[^1];
        var back = topPanel.QuerySelector(".zauber-panel-title button[aria-label^='Back to']");
        Assert.NotNull(back);
        Assert.Equal("Back to Before you visit", back.GetAttribute("aria-label"));
        Assert.DoesNotContain("keeping changes", back.GetAttribute("aria-label")!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ZA1368_Page_error_summary_prunes_block_links_live_when_block_is_fixed_or_deleted()
    {
        using var site = new BlockPanels(renderHost: false);
        var blockA = site.Block("Alpha", "");
        var blockB = site.Block("Beta", "");
        var page = site.PageWithBlocks("Home", blockA, blockB);
        var host = site.RenderPage(page, blockA, blockB);

        // Save refused because both unopened blocks have empty required Title (server check returns both field errors)
        await host.Find(".zauber-ws > .zauber-footer-actions button[data-zauber-save]").ClickAsync(new MouseEventArgs());
        host.WaitForAssertion(() =>
        {
            var links = host.FindAll(".zauber-form-errors a");
            Assert.Equal(2, links.Count);
        });

        // Fix blockA through its panel (Edit -> fill Title -> Done): its summary link MUST vanish live without saving again (ZA-1368)
        var editing = host.Find("button[aria-label='Edit Alpha']").ClickAsync(new MouseEventArgs());
        host.WaitForAssertion(() => Assert.NotEmpty(host.FindAll($"[data-zauber-panel] [data-zauber-property='{site.TitleId}']")));
        await host.FindAll("[data-zauber-panel] [data-zauber-property] input")[^1].ChangeAsync(new ChangeEventArgs { Value = "Alpha fixed" });
        await host.FindAll("[data-zauber-panel] .zauber-footer-actions button")
            .Last(b => b.TextContent.Trim().StartsWith("Done", StringComparison.Ordinal))
            .ClickAsync(new MouseEventArgs());
        await editing.WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken);
        host.WaitForAssertion(() => Assert.Empty(host.FindAll("[data-zauber-panel]")));

        host.WaitForAssertion(() =>
        {
            var links = host.FindAll(".zauber-form-errors a");
            Assert.Single(links);
            Assert.Contains("Beta", links[0].TextContent, StringComparison.Ordinal);
        });

        // Deleting blockB clears its problems in RootScope (ForgetProblemsOf): summary must vanish completely without saving again
        var list = host.FindComponent<BlockListEditorProperty>();
        await host.InvokeAsync(() => list.Instance.Scope!.SetProblems(blockB.Id, [], []));
        host.WaitForAssertion(() => Assert.Empty(host.FindAll(".zauber-form-errors")));
    }

    [Fact]
    public async Task ZA1367_Close_all_dialog_focuses_Stay_and_loads_AdminConfirm_focus_hold()
    {
        using var site = new BlockPanels();
        var dialogsHost = site.Context.Render<Radzen.Blazor.RadzenDialog>();
        var root = ContentEditScope.CreateRoot();
        var level1 = site.Block("Before you visit", "Before you visit");
        var scope1 = root.BeginChild();
        await site.OpenAsync(level1, scope1);
        await site.TypeTitleAsync("Edited");

        var closing = site.Host.Find("[data-zauber-panel] .bm-close").ClickAsync(new MouseEventArgs());
        var dialog = dialogsHost.WaitForElement(".rz-dialog.zauber-dlg");
        var stay = dialog.QuerySelectorAll(".zauber-dlg-btns .rz-button")[0];

        // Focus starts on Stay via FocusAsync and AdminConfirm.razor.js holds focus inside the dialog (ZA-1367)
        Assert.Contains(site.Context.JSInterop.Invocations, inv =>
            inv.Identifier == "import" &&
            inv.Arguments.Any(a => a is string s && s.EndsWith("AdminConfirm.razor.js", StringComparison.Ordinal)));
        var focus = site.Context.JSInterop.VerifyFocusAsyncInvoke();
        Assert.Equal(stay.GetAttribute("blazor:elementReference"), ((ElementReference)focus.Arguments[0]!).Id);

        await stay.ClickAsync(new MouseEventArgs());
        await closing.WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken);
        Assert.False(scope1.IsClosed);
    }

    /// <summary>
    /// Block panels on the side-panel shell, each a <see cref="ContentEditor"/> in block mode as the list opens it, with
    /// an element type whose Title is required.
    /// </summary>
    private sealed class BlockPanels : IDisposable
    {
        private readonly ContentType _type;
        private readonly ContentType _containerType;
        private readonly ContentType _pageType;
        private readonly List<Content> _stored = [];

        private readonly System.Reflection.Assembly?[] _scanned = AssemblyManager.Assemblies.ToArray();

        public BlockPanels(bool renderHost = true)
        {
            AssemblyManager.SetAssemblies([typeof(TextProperty).Assembly, typeof(Content).Assembly]);
            _type = new ContentType { Name = "FAQ section", Alias = "faqSection", IsElementType = true };
            var tab = new Tab { Name = "Content", SortOrder = 1 };
            _type.Tabs.Insert(0, tab);
            _type.ContentProperties.Add(new PropertyType
            {
                Id = TitleId, Name = "Title", Alias = "title", IsRequired = true, TabId = tab.Id, TabAlias = tab.Alias,
                Component = typeof(TextProperty).FullName, ComponentAlias = new TextProperty().Alias
            });

            _containerType = new ContentType { Name = "Services", Alias = "services", IsElementType = true };
            var containerTab = new Tab { Name = "Content", SortOrder = 1 };
            _containerType.Tabs.Insert(0, containerTab);
            _containerType.ContentProperties.Add(new PropertyType
            {
                Id = ChildrenId, Name = "Children", Alias = "children", TabId = containerTab.Id, TabAlias = containerTab.Alias,
                Component = typeof(BlockListEditorProperty).FullName,
                ComponentAlias = ZauberCMS.Core.Content.Services.BlockListNestedContentReferenceProvider.BlockListEditorAlias,
                Settings = System.Text.Json.JsonSerializer.Serialize(new { MinBlocks = 2 })
            });

            _pageType = new ContentType { Name = "Page", Alias = "page", IsElementType = false };
            var pageTab = new Tab { Name = "Content", SortOrder = 1 };
            _pageType.Tabs.Insert(0, pageTab);
            _pageType.ContentProperties.Add(new PropertyType
            {
                Id = PageBlocksId, Name = "Blocks", Alias = "blocks", TabId = pageTab.Id, TabAlias = pageTab.Alias,
                Component = typeof(BlockListEditorProperty).FullName,
                ComponentAlias = ZauberCMS.Core.Content.Services.BlockListNestedContentReferenceProvider.BlockListEditorAlias,
                Settings = System.Text.Json.JsonSerializer.Serialize(new { Blocks = new[] { new { ElementTypeId = _type.Id } } })
            });

            AdminRenderer.AddActionsMenuServices(Context.Services);
            Context.Services.AddSingleton<IModalService, ModalService>();
            Context.Services.AddSingleton(Fake<ZauberCMS.Core.Sections.Interfaces.IBackOfficeAccessService>.Create((_, _) =>
                Task.FromResult(true)));
            Context.Services.AddSingleton(Fake<ZauberCMS.Core.Seo.Interfaces.ISeoService>.Create((method, _) =>
                ContentEditorFailureTests.EditorSite.DefaultResult(method.ReturnType)));
            Context.Services.AddSingleton(Fake<IContentVersioningService>.Create((method, _) =>
                ContentEditorFailureTests.EditorSite.DefaultResult(method.ReturnType)));
            Context.Services.AddSingleton<IBlockLabelService, ZauberCMS.Core.Content.Services.BlockLabelService>();
            Context.Services.AddSingleton(Fake<ZauberCMS.Core.Shared.Services.ICacheService>.Create((_, args) =>
                ((Delegate)args![1]!).DynamicInvoke()));
            Context.Services.AddSingleton(Fake<IContentService>.Create((method, args) => method.Name switch
            {
                nameof(IContentService.GetContentTypeAsync) => Task.FromResult<ContentType?>(
                    args?[0] is ZauberCMS.Core.Content.Parameters.GetContentTypeParameters { Id: var id }
                        ? id == _containerType.Id ? _containerType
                        : id == _pageType.Id ? _pageType
                        : _type
                        : _type),
                nameof(IContentService.QueryContentTypesAsync) => Task.FromResult(
                    new PaginatedList<ContentType> { Items = [_type, _containerType, _pageType] }),
                nameof(IContentService.GetContentAsync) => Task.FromResult<Content?>(
                    args?[0] is ZauberCMS.Core.Content.Parameters.GetContentParameters { Id: var id }
                        ? _stored.FirstOrDefault(c => c.Id == id)
                        : null),
                nameof(IContentService.QueryContentAsync) => Task.FromResult(new PaginatedList<Content>
                {
                    Items = args?[0] is ZauberCMS.Core.Content.Parameters.QueryContentParameters p && p.Ids.Count > 0
                        ? _stored.Where(c => p.Ids.Contains(c.Id)).ToList()
                        : []
                }),
                nameof(IContentService.SaveContentAsync) => HandleSave(args?[0] as ZauberCMS.Core.Content.Parameters.SaveContentParameters),
                _ => ContentEditorFailureTests.EditorSite.DefaultResult(method.ReturnType)
            }));
            Context.Services.AddSingleton(Fake<IMembershipService>.Create((method, _) =>
                ContentEditorFailureTests.EditorSite.DefaultResult(method.ReturnType)));
            Context.Services.AddSingleton(new UserManager<User>(Fake<IUserStore<User>>.Create((_, _) => null), null!, null!,
                null!, null!, null!, null!, null!, null!));
            Host = renderHost ? Context.Render<CascadingBlazoredModal>() : null!;
        }

        public AdminTestContext Context { get; } = new();
        public IRenderedComponent<CascadingBlazoredModal> Host { get; }
        public Guid TitleId { get; } = Guid.NewGuid();
        public Guid ChildrenId { get; } = Guid.NewGuid();
        public Guid PageBlocksId { get; } = Guid.NewGuid();

        public Content PageWithBlocks(string name, params Content[] blocks)
        {
            var page = new Content
            {
                Name = name, ContentTypeId = _pageType.Id, ContentTypeAlias = _pageType.Alias,
                IsRootContent = true, Published = true
            };
            page.PropertyData.Add(new ContentPropertyValue
            {
                ContentId = page.Id, ContentTypePropertyId = PageBlocksId, Alias = "blocks",
                Value = System.Text.Json.JsonSerializer.Serialize(blocks.Select(b => b.Id))
            });
            return page;
        }

        public IRenderedComponent<CascadingBlazoredModal> RenderPage(Content page, params Content[] blocks)
        {
            _stored.Clear();
            _stored.Add(page);
            _stored.AddRange(blocks);
            var rendered = Context.Render<CascadingBlazoredModal>(p => p
                .AddChildContent<ContentEditor>(e => e.Add(x => x.ContentId, page.Id)));
            rendered.WaitForAssertion(() => Assert.Equal(blocks.Length, rendered.FindAll(".block-list-item").Count));
            return rendered;
        }

        private Task<HandlerResult<Content>> HandleSave(ZauberCMS.Core.Content.Parameters.SaveContentParameters? parameters)
        {
            var result = new HandlerResult<Content> { Success = true, Entity = parameters?.Content };
            if (parameters?.Content == null) return Task.FromResult(result);
            var drafts = (parameters.Blocks ?? []).ToDictionary(b => b.Id);
            foreach (var stored in _stored.Where(c => c.IsNestedContent))
            {
                var current = drafts.GetValueOrDefault(stored.Id) ?? stored;
                var title = current.PropertyData.FirstOrDefault(p => p.ContentTypePropertyId == TitleId)?.Value;
                if (string.IsNullOrWhiteSpace(title))
                {
                    result.Success = false;
                    result.AddMessage("Title is required", ResultMessageType.Error,
                        ZauberCMS.Core.Shared.Validation.ValidationFields.BlockPropertyValue(current.Id, TitleId));
                }
            }

            return Task.FromResult(result);
        }

        public Content ContainerBlock(string name, params Content[] children)
        {
            var block = new Content
            {
                Name = name, ContentTypeId = _containerType.Id, ContentTypeAlias = _containerType.Alias,
                IsNestedContent = true, Published = true
            };
            block.PropertyData.Add(new ContentPropertyValue
            {
                ContentId = block.Id, ContentTypePropertyId = ChildrenId, Alias = "children",
                Value = System.Text.Json.JsonSerializer.Serialize(children.Select(c => c.Id))
            });
            return block;
        }

        public async Task<Task> OpenContainerAsync(Content block, ContentEditScope scope)
        {
            var modal = Context.Services.GetRequiredService<IModalService>();
            var reference = await Host.InvokeAsync(() => modal.OpenSidePanel<ContentEditor>(block.Name!, null, null,
                new Dictionary<string, object>
                {
                    [nameof(ContentEditor.IsBlockList)] = true,
                    [nameof(ContentEditor.EditScope)] = scope,
                    [nameof(ContentEditor.Content)] = block
                }));
            Host.WaitForAssertion(() => Assert.True(Host.FindAll($"[data-zauber-panel] [data-zauber-property='{ChildrenId}']").Count > 0, Host.Markup));
            return Opener(reference, scope);
        }

        public Content Block(string name, string? title)
        {
            var block = new Content
            {
                Name = name, ContentTypeId = _type.Id, ContentTypeAlias = _type.Alias, IsNestedContent = true, Published = true
            };
            block.PropertyData.Add(new ContentPropertyValue
            {
                ContentId = block.Id, ContentTypePropertyId = TitleId, Alias = "title", Value = title ?? string.Empty
            });
            return block;
        }

        /// <summary>
        /// Opens <paramref name="block"/> in a block panel with <paramref name="scope"/>, as the list does; the task ends
        /// once the panel has closed and its scope was committed (Done, Back) or rolled back, as the list does it.
        /// </summary>
        public async Task<Task> OpenAsync(Content block, ContentEditScope scope, bool readOnly = false)
        {
            var modal = Context.Services.GetRequiredService<IModalService>();
            var parameters = new Dictionary<string, object>
            {
                [nameof(ContentEditor.IsBlockList)] = true,
                [nameof(ContentEditor.EditScope)] = scope,
                [nameof(ContentEditor.Content)] = block
            };
            if (readOnly)
            {
                parameters[nameof(ContentEditor.ReadOnly)] = true;
            }

            var reference = await Host.InvokeAsync(() => modal.OpenSidePanel<ContentEditor>(block.Name!, null, null, parameters));
            Host.WaitForAssertion(() => Assert.True(Host.FindAll($"[data-zauber-panel] [data-zauber-property='{TitleId}']").Count > 0, Host.Markup));
            return Opener(reference, scope);
        }

        private static async Task Opener(IModalReference reference, ContentEditScope scope)
        {
            var result = await reference.Result;
            if (result.Confirmed)
            {
                scope.Commit();
            }
            else
            {
                scope.Rollback();
            }
        }

        /// <summary>Types <paramref name="title"/> in the top panel's Title.</summary>
        public Task TypeTitleAsync(string title) =>
            Host.FindAll("[data-zauber-panel] [data-zauber-property] input")[^1].ChangeAsync(new ChangeEventArgs { Value = title });

        /// <summary>The top panel's Done.</summary>
        public AngleSharp.Dom.IElement Done() =>
            Host.FindAll("[data-zauber-panel] .zauber-footer-actions button").Last(b => b.TextContent.Trim().StartsWith("Done", StringComparison.Ordinal));

        public void Dispose()
        {
            Context.Dispose();
            AssemblyManager.SetAssemblies(_scanned);
        }
    }
}
