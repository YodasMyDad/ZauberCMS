using System.Text.Json;
using Blazored.Modal;
using Blazored.Modal.Services;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Components.ContentComponents;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Editors.Components;
using ZauberCMS.Components.Editors.Models;
using ZauberCMS.Components.Tests.Accessibility;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Content.Services;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Plugins;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.Tests.Editors;

/// <summary>
/// A block's preview and its view on the site get the block's settings (UI redesign R4.10e): <c>BlockPreview</c> and
/// <c>RenderBlock</c> give a component that implements <see cref="IContentBlockSettings"/> the settings row as its
/// <c>Settings</c> parameter, and give none to one that does not (a component is refused a parameter it does not
/// declare). The preview shows the editor's unsaved settings, and renders again when they change.
/// </summary>
[Collection(ScannedAssembliesCollection.Name)]
public class BlockPreviewTests
{
    [Fact]
    public void Preview_shows_unsaved_settings()
    {
        WithTestAssembly(() =>
        {
            using var context = NewContext();
            var block = Block(SettingsPreview.Alias, "title", "Welcome");
            var settings = Block("heroSettings", "background", "dark");

            var preview = context.Render<BlockPreview>(p => p
                .Add(x => x.Content, block)
                .Add(x => x.ContentType, new ContentType { Alias = SettingsPreview.Alias })
                .Add(x => x.Settings, settings));

            preview.WaitForAssertion(() =>
                Assert.Equal("Welcome on dark", preview.Find(".block-preview").TextContent.Trim()));

            // The editor hands in a new copy of the settings when they are edited: the preview renders again
            var edited = Block("heroSettings", "background", "light");
            preview.Render(p => p.Add(x => x.Settings, edited));

            preview.WaitForAssertion(() =>
                Assert.Equal("Welcome on light", preview.Find(".block-preview").TextContent.Trim()));
        });
    }

    [Fact]
    public void A_preview_that_does_not_take_settings_is_given_none()
    {
        WithTestAssembly(() =>
        {
            using var context = NewContext();

            var preview = context.Render<BlockPreview>(p => p
                .Add(x => x.Content, Block(PlainPreview.Alias, "title", "Plain"))
                .Add(x => x.ContentType, new ContentType { Alias = PlainPreview.Alias })
                .Add(x => x.Settings, Block("heroSettings", "background", "dark")));

            preview.WaitForAssertion(() =>
                Assert.Equal("Plain", preview.Find(".block-preview").TextContent.Trim()));
        });
    }

    [Fact]
    public void Blank_stylesheets_render_inline_and_valid_stylesheets_update_shadow_root()
    {
        WithTestAssembly(() =>
        {
            using var context = NewContext();
            var block = Block(PlainPreview.Alias, "title", "Styled block");
            var type = new ContentType { Alias = PlainPreview.Alias };

            // Blank/whitespace stylesheet entries fall back to inline rendering without calling JS
            var inline = context.Render<BlockPreview>(p => p
                .Add(x => x.Content, block)
                .Add(x => x.ContentType, type)
                .Add(x => x.Stylesheets, ["", "   "]));

            inline.WaitForAssertion(() =>
                Assert.Equal("Styled block", inline.Find(".block-preview").TextContent.Trim()));
            Assert.DoesNotContain(context.JSInterop.Invocations, inv => inv.Identifier == "zauberSetBlockPreview");

            // Real stylesheets are trimmed, blank entries skipped, and passed to zauberSetBlockPreview
            var styled = context.Render<BlockPreview>(p => p
                .Add(x => x.Content, block)
                .Add(x => x.ContentType, type)
                .Add(x => x.Stylesheets, [" /css/site.css ", ""]));

            styled.WaitForAssertion(() =>
            {
                var call = Assert.Single(context.JSInterop.Invocations, inv => inv.Identifier == "zauberSetBlockPreview");
                var paths = Assert.IsType<List<string>>(call.Arguments[1]);
                Assert.Equal(["/css/site.css"], paths);
                Assert.Equal("Styled block", Assert.IsType<string>(call.Arguments[2]).Trim());
            });

            // Updating Stylesheets on an existing preview syncs the shadow root without needing a new block
            styled.Render(p => p.Add(x => x.Stylesheets, ["/css/site.css", "/css/blocks.css"]));
            styled.WaitForAssertion(() =>
            {
                var calls = context.JSInterop.Invocations.Where(inv => inv.Identifier == "zauberSetBlockPreview").ToList();
                Assert.Equal(2, calls.Count);
                var paths = Assert.IsType<List<string>>(calls[1].Arguments[1]);
                Assert.Equal(["/css/site.css", "/css/blocks.css"], paths);
            });
        });
    }

    [Fact]
    public void The_site_s_view_gets_the_settings_only_when_it_takes_them()
    {
        WithTestAssembly(() =>
        {
            using var context = NewContext();

            var withSettings = context.Render<RenderBlock<ITestBlockView>>(p => p
                .Add(x => x.Content, Block(SettingsView.Alias, "title", "Welcome"))
                .Add(x => x.Settings, Block("heroSettings", "background", "dark")));
            var without = context.Render<RenderBlock<ITestBlockView>>(p => p
                .Add(x => x.Content, Block(PlainView.Alias, "title", "Plain"))
                .Add(x => x.Settings, Block("heroSettings", "background", "dark")));

            Assert.Equal("Welcome on dark", withSettings.Find("p").TextContent);
            Assert.Equal("Plain", without.Find("p").TextContent);
        });
    }

    [Fact]
    public void Pasted_block_with_settings_passes_settings_to_preview_before_save()
    {
        WithTestAssembly(() =>
        {
            using var context = NewContext();
            var heroType = new ContentType { Id = Guid.NewGuid(), Name = "Hero", Alias = SettingsPreview.Alias, IsElementType = true };
            var settingsType = new ContentType { Id = Guid.NewGuid(), Name = "Hero settings", Alias = "heroSettings", IsElementType = true };

            var pastedBlock = Block(SettingsPreview.Alias, "title", "Pasted hero");
            pastedBlock.ContentTypeId = heroType.Id;
            pastedBlock.Name = "Pasted hero";
            var pastedSettings = Block("heroSettings", "background", "dark");
            pastedSettings.ContentTypeId = settingsType.Id;

            var entry = new BlockClipboardEntry
            {
                BlockId = Guid.NewGuid(),
                ContentTypeId = heroType.Id,
                Label = "Pasted hero",
                Blocks = [new BlockClipboardBlock { Id = Guid.NewGuid(), ContentTypeId = heroType.Id }]
            };

            context.Services.AddScoped<IBlockLabelService, BlockLabelService>();
            context.Services.AddSingleton(Fake<ZauberCMS.Core.Shared.Services.ICacheService>.Create((_, args) =>
                ((Delegate)args![1]!).DynamicInvoke()));
            context.Services.AddSingleton(Fake<IContentService>.Create((method, _) => method.Name switch
            {
                nameof(IContentService.QueryContentTypesAsync) => Task.FromResult(new PaginatedList<ContentType>
                {
                    Items = [heroType, settingsType]
                }),
                nameof(IContentService.QueryContentAsync) => Task.FromResult(new PaginatedList<Content> { Items = [] }),
                _ => throw new InvalidOperationException($"{method.Name} was not expected")
            }));
            context.Services.AddSingleton(Fake<IBlockClipboardStore>.Create((method, _) => method.Name switch
            {
                nameof(IBlockClipboardStore.GetEntriesAsync) => Task.FromResult<IReadOnlyList<BlockClipboardEntry>>([entry]),
                _ => null
            }));
            context.Services.AddSingleton(Fake<IBlockClipboardService>.Create((method, _) => method.Name switch
            {
                nameof(IBlockClipboardService.PasteBlockAsync) => Task.FromResult(new HandlerResult<PastedBlock>
                {
                    Success = true,
                    Entity = new PastedBlock(pastedBlock, pastedSettings, [pastedBlock, pastedSettings])
                }),
                _ => throw new InvalidOperationException($"{method.Name} was not expected")
            }));

            var modalRef = Fake<IModalReference>.Create((method, _) => method.Name switch
            {
                "get_Result" => Task.FromResult(ModalResult.Ok(entry)),
                _ => null
            });
            var modalService = Fake<IModalService>.Create((method, _) => method.Name switch
            {
                nameof(IModalService.Show) => modalRef,
                _ => null
            });

            var scope = ContentEditScope.CreateRoot();
            var value = "[]";
            var settingsJson = JsonSerializer.Serialize(new BlockListEditorSettingsModel
            {
                Blocks = [new BlockListBlockType { ElementTypeId = heroType.Id, SettingsElementTypeId = settingsType.Id }]
            });

            var list = context.Render<CascadingValue<ContentEditScope>>(p => p
                .Add(x => x.Value, scope)
                .AddChildContent<CascadingValue<IModalService>>(m => m
                    .Add(x => x.Value, modalService)
                    .AddChildContent<BlockListEditorProperty>(e => e
                        .Add(x => x.Value, value)
                        .Add(x => x.Settings, settingsJson)
                        .Add(x => x.ValueChanged, v => value = v))));

            list.WaitForAssertion(() => Assert.Single(list.FindAll("button"), b => b.QuerySelector(".rz-button-text")?.TextContent.Trim() == "Paste"));
            list.FindAll("button").Single(b => b.QuerySelector(".rz-button-text")?.TextContent.Trim() == "Paste").Click();
            list.WaitForAssertion(() => Assert.Single(list.FindAll(".block-list-item")));

            // Expand the newly pasted block before saving: its preview must immediately receive the pasted settings
            list.Find(".block-list-item-toggle").Click();
            list.WaitForAssertion(() =>
                Assert.Equal("Pasted hero on dark", list.Find(".block-preview").TextContent.Trim()));
        });
    }

    [Fact]
    public async Task Disposing_preview_cancels_pending_skeleton_delay_immediately()
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        SlowPreview.Gate = gate;
        try
        {
            var previous = AssemblyManager.Assemblies.ToArray();
            AssemblyManager.SetAssemblies([typeof(BlockPreviewTests).Assembly, typeof(BlockPreview).Assembly]);
            try
            {
                using var context = NewContext();
                var preview = context.Render<BlockPreview>(p => p
                    .Add(x => x.Content, Block(SlowPreview.Alias, "title", "Slow"))
                    .Add(x => x.ContentType, new ContentType { Alias = SlowPreview.Alias }));

                var showLater = typeof(BlockPreview).GetMethod("ShowSkeletonLaterAsync",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
                var skeletonTask = (Task)showLater.Invoke(preview.Instance, null)!;

                // Disposing the preview cancels the 300ms skeleton delay cleanly instead of leaving it dangling
                preview.Instance.Dispose();
                var completed = await Task.WhenAny(skeletonTask, Task.Delay(150, Xunit.TestContext.Current.CancellationToken));
                Assert.Same(skeletonTask, completed);
                await skeletonTask;
            }
            finally
            {
                AssemblyManager.SetAssemblies(previous);
            }
        }
        finally
        {
            gate.TrySetResult();
            SlowPreview.Gate = null;
        }
    }

    /// <summary>A slow preview whose render waits on a test gate.</summary>
    public sealed class SlowPreview : ComponentBase, IContentBlockPreview
    {
        public const string Alias = "testSlowHero";
        internal static TaskCompletionSource? Gate;

        public string ContentTypeAlias => Alias;
        [Parameter] public Content? Content { get; set; }
        [Parameter] public ContentType? ContentType { get; set; }

        protected override async Task OnInitializedAsync()
        {
            if (Gate != null)
            {
                await Gate.Task;
            }
        }

        protected override void BuildRenderTree(RenderTreeBuilder builder) =>
            builder.AddContent(0, Content?.GetValue<string>("title"));
    }

    private static AdminTestContext NewContext()
    {
        var context = new AdminTestContext();
        context.Services.AddSingleton<ExtensionManager>();
        return context;
    }

    private static Content Block(string alias, string property, string value)
    {
        var block = new Content { Name = alias, ContentTypeAlias = alias, IsNestedContent = true, Published = true };
        block.PropertyData.Add(new ContentPropertyValue { ContentId = block.Id, Alias = property, Value = value });
        return block;
    }

    // The test's previews and views are found the way a site's are: discovery over the scanned assemblies
    private static void WithTestAssembly(Action test)
    {
        var previous = AssemblyManager.Assemblies.ToArray();
        AssemblyManager.SetAssemblies([typeof(BlockPreviewTests).Assembly, typeof(BlockPreview).Assembly]);
        try
        {
            test();
        }
        finally
        {
            AssemblyManager.SetAssemblies(previous);
        }
    }

    /// <summary>A site's preview that shows its block's settings.</summary>
    public sealed class SettingsPreview : ComponentBase, IContentBlockPreview, IContentBlockSettings
    {
        public const string Alias = "testSettingsHero";

        public string ContentTypeAlias => Alias;
        [Parameter] public Content? Content { get; set; }
        [Parameter] public ContentType? ContentType { get; set; }
        [Parameter] public Content? Settings { get; set; }

        protected override void BuildRenderTree(RenderTreeBuilder builder) =>
            builder.AddContent(0, $"{Content?.GetValue<string>("title")} on {Settings?.GetValue<string>("background")}");
    }

    /// <summary>A preview made before block settings: it declares no Settings.</summary>
    public sealed class PlainPreview : ComponentBase, IContentBlockPreview
    {
        public const string Alias = "testPlainHero";

        public string ContentTypeAlias => Alias;
        [Parameter] public Content? Content { get; set; }
        [Parameter] public ContentType? ContentType { get; set; }

        protected override void BuildRenderTree(RenderTreeBuilder builder) =>
            builder.AddContent(0, Content?.GetValue<string>("title"));
    }

    /// <summary>
    /// The test's own kind of block view: <c>RenderBlock</c> keeps the views of each kind for the process, so the test
    /// does not share <see cref="IContentBlockView"/>'s.
    /// </summary>
    public interface ITestBlockView : IContentBlock;

    /// <summary>A site's block view that shows its block's settings.</summary>
    public sealed class SettingsView : ComponentBase, ITestBlockView, IContentBlockSettings
    {
        public const string Alias = "testSettingsView";

        public string ContentTypeAlias => Alias;
        [Parameter] public Content? Content { get; set; }
        [Parameter] public Content? Settings { get; set; }

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenElement(0, "p");
            builder.AddContent(1, $"{Content?.GetValue<string>("title")} on {Settings?.GetValue<string>("background")}");
            builder.CloseElement();
        }
    }

    /// <summary>A block view made before block settings.</summary>
    public sealed class PlainView : ComponentBase, ITestBlockView
    {
        public const string Alias = "testPlainView";

        public string ContentTypeAlias => Alias;
        [Parameter] public Content? Content { get; set; }

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenElement(0, "p");
            builder.AddContent(1, Content?.GetValue<string>("title"));
            builder.CloseElement();
        }
    }
}
