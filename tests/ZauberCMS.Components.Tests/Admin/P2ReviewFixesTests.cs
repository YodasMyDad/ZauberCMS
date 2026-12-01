using Blazored.Modal;
using Blazored.Modal.Services;
using Bunit;
using Microsoft.AspNetCore.Components;
using ZauberCMS.Components.Editors.Dialogs;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Components.Trees;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// The defects the integrated P2 review found (1 Dec 2026, ZA-717 to ZA-730) that a component render shows; the
/// browser ones are in the admin's E2E tests.
/// </summary>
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
}
