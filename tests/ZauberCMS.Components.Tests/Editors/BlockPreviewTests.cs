using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Components.ContentComponents;
using ZauberCMS.Components.Editors.Components;
using ZauberCMS.Components.Tests.Accessibility;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Plugins;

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
