using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Radzen;
using Radzen.Blazor;
using ZauberCMS.Components.Shared;

namespace ZauberCMS.Components.Tests.Shared;

/// <summary>
/// ZA-782: Radzen's context menu closes its menus through JavaScript when it is disposed, as it is when an admin circuit
/// ends with its browser gone; the call threw <see cref="JSDisconnectedException"/>, logged as an "Unhandled exception
/// in circuit" error for every ended admin circuit (and failing the E2E tests that check the site's log). The layout's
/// <see cref="AdminContextMenu"/> ends quietly.
/// </summary>
public class AdminContextMenuTests
{
    [Fact]
    public async Task ZA782_the_layout_s_context_menu_ends_with_a_closed_browser_without_an_error()
    {
        using var context = new AdminTestContext();
        var menu = context.Render<AdminContextMenu>();
        await OpenAMenuAsync(context, menu);
        // The browser is gone: every JavaScript call fails as a closed circuit's does
        context.JSInterop.SetupVoid(_ => true).SetException(new JSDisconnectedException("The circuit has disconnected."));

        await ((IAsyncDisposable)menu.Instance).DisposeAsync();
    }

    // What the layout's menu is for: Radzen's own throws there (if Radzen stops doing it, this fails and
    // AdminContextMenu can go)
    [Fact]
    public async Task Radzen_s_context_menu_throws_when_disposed_with_a_closed_browser()
    {
        using var context = new AdminTestContext();
        var menu = context.Render<RadzenContextMenu>();
        await OpenAMenuAsync(context, menu);
        context.JSInterop.SetupVoid(_ => true).SetException(new JSDisconnectedException("The circuit has disconnected."));

        await Assert.ThrowsAsync<JSDisconnectedException>(async () => await ((IAsyncDisposable)menu.Instance).DisposeAsync());
    }

    // A tree row's "…" was open when the browser went (an E2E test that ends with its menu open)
    private static Task OpenAMenuAsync<TMenu>(BunitContext context, IRenderedComponent<TMenu> menu) where TMenu : IComponent =>
        menu.InvokeAsync(() => context.Services.GetRequiredService<ContextMenuService>().Open(new MouseEventArgs(),
            [new ContextMenuItem { Text = "Refresh", Value = 1 }], _ => { }));
}
