using Blazored.Modal;
using Blazored.Modal.Services;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using ZauberCMS.Components.Admin.Layout;
using ZauberCMS.Components.Editors.Dialogs;
using ZauberCMS.Components.Tests.Accessibility;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Components.Trees;
using ZauberCMS.Core.Plugins;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// The defects the integrated P2 review found (1 Dec 2026, ZA-717 to ZA-730) that a component render shows; the
/// browser ones are in the admin's E2E tests. Some set the assemblies discovery scans (a static list), so the class
/// runs on its own.
/// </summary>
[Collection(ScannedAssembliesCollection.Name)]
public class P2ReviewFixesTests
{
    [Fact]
    public void ZA719_the_navigation_item_editor_s_content_picker_is_a_picker_without_row_actions()
    {
        using var context = new AdminTestContext();
        var opened = new List<(Type Component, ModalParameters Parameters)>();
        var modal = Fake<IModalService>.Create((method, args) =>
        {
            if (method.Name == nameof(IModalService.Show) && args is [string, ModalParameters parameters, ModalOptions])
            {
                opened.Add((method.GetGenericArguments()[0], parameters));
                return Fake<IModalReference>.Create((_, _) => null);
            }

            throw new InvalidOperationException($"{method.Name} was not expected");
        });

        var editor = context.Render<CascadingValue<IModalService>>(p => p
            .Add(c => c.Value, modal)
            .AddChildContent<NavigationItemEditor>());
        editor.Find("button[aria-label=\"Choose content\"]").Click();

        // Every other picker opens its tree without the "…" and "+" (ContentPickerProperty, the Move and Copy
        // dialogs): a picker's row offered Publish, and its "+" left the page
        var (component, parameters) = Assert.Single(opened);
        Assert.Equal(typeof(ContentTree), component);
        Assert.Contains(parameters, p => p is { Key: nameof(ContentTree.DisableContextMenu), Value: true });
    }

    [Fact]
    public async Task ZA728_a_script_that_loads_after_the_group_s_buttons_are_gone_is_disposed()
    {
        var previous = AssemblyManager.Assemblies.ToArray();
        AssemblyManager.SetAssemblies([typeof(P2ReviewFixesTests).Assembly]);
        try
        {
            var import = new TaskCompletionSource<IJSObjectReference>();
            var disposed = new TaskCompletionSource();
            var calls = 0;
            var module = Fake<IJSObjectReference>.Create((method, _) =>
            {
                if (method.Name == nameof(IAsyncDisposable.DisposeAsync))
                {
                    disposed.TrySetResult();
                    return ValueTask.CompletedTask;
                }

                calls++;
                return Activator.CreateInstance(method.ReturnType);
            });
            await using var provider = AdminRenderer.CreateServices(services =>
            {
                AdminRenderer.AddActionsMenuServices(services);
                services.AddSingleton(Fake<IJSRuntime>.Create((method, args) => args?[0] as string == "import"
                    ? new ValueTask<IJSObjectReference>(import.Task)
                    : Activator.CreateInstance(method.ReturnType)));
            });
            var renderer = new InteractiveRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
            await renderer.RenderAsync<SectionNavGroupActions>(new Dictionary<string, object?>
            {
                [nameof(SectionNavGroupActions.GroupAlias)] = TreeEmptyStateTests.SiteCreateProduct.GroupAliasOfIt,
                [nameof(SectionNavGroupActions.Name)] = "Products"
            });

            // "…" places its menu below the button: the script is still loading when the page goes
            var more = renderer.Elements().Single(e => e["data-zauber-group-action"] == "more");
            var click = renderer.RaiseAsync(more, "onclick", new MouseEventArgs());
            await renderer.DisposeAsync();
            import.SetResult(module);
            await click;

            // The module that came after is disposed, and nothing is asked of it
            await disposed.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
            Assert.Equal(0, calls);
        }
        finally
        {
            AssemblyManager.SetAssemblies(previous);
        }
    }
}
