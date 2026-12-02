using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Radzen;
using Radzen.Blazor;
using ZauberCMS.Components.Shared;

namespace ZauberCMS.Components.Tests.Shared;

/// <summary>
/// ZA-972: a focus call or a module's dispose that is under way while a component goes away (the dialog closed, the
/// circuit ending) fails with <see cref="TaskCanceledException"/> or <see cref="ObjectDisposedException"/>, which the
/// confirm, the load region and the form's summary did not catch (the footer's Ctrl S script did,
/// <c>AdminFooterActions.razor</c>): they reached the renderer as unhandled. Each ends quietly now. bUnit's renderer
/// throws from the render, or the click, that met an unhandled exception. (A focus in OnAfterRenderAsync was already
/// safe: Blazor ignores a canceled lifecycle task, and an <see cref="ObjectDisposedException"/> is an
/// <see cref="InvalidOperationException"/>, which those catches had; the disposes were not.)
/// </summary>
public class TeardownJsTests
{
    [Theory]
    [InlineData(typeof(TaskCanceledException))]
    [InlineData(typeof(ObjectDisposedException))]
    public async Task ZA972_the_confirm_s_first_focus_and_its_script_s_dispose_end_quietly(Type thrown)
    {
        using var context = new AdminTestContext();
        // The renderer's element references take the site's IJSRuntime: the focus calls come here too
        var js = new TeardownJs(Thrown(thrown)) { FocusFails = true };
        context.Services.AddSingleton<IJSRuntime>(js);
        var host = context.Render<RadzenDialog>();
        var dialogs = context.Services.GetRequiredService<DialogService>();

        // Its first focus (on Cancel) fails as the dialog goes: it is drawn, and answers
        var first = await OpenAsync(host, dialogs);
        host.WaitForElement(".rz-dialog.zauber-dlg");
        Assert.Equal(0, js.Imported);
        await host.InvokeAsync(() => dialogs.Close(false));
        Assert.False(await first);
        host.WaitForAssertion(() => Assert.Empty(host.FindAll(".rz-dialog")));

        // Its script loads once the focus has moved; the script's dispose fails as the circuit goes
        js.FocusFails = false;
        var second = await OpenAsync(host, dialogs);
        host.WaitForAssertion(() => Assert.Equal(1, js.Imported));
        await ((IAsyncDisposable)host.FindComponent<AdminConfirm>().Instance).DisposeAsync();
        await host.InvokeAsync(() => dialogs.Close(false));
        Assert.False(await second);
    }

    private static async Task<Task<bool>> OpenAsync(IRenderedComponent<RadzenDialog> host, DialogService dialogs)
    {
        Task<bool> answer = null!;
        await host.InvokeAsync(() => { answer = dialogs.ConfirmAsync(new AdminConfirmOptions
        {
            Title = "Delete 'Materials'?",
            ConfirmText = "Delete",
            Danger = true
        }); });
        return answer;
    }

    [Theory]
    [InlineData(typeof(TaskCanceledException))]
    [InlineData(typeof(ObjectDisposedException))]
    public void ZA972_the_load_region_s_focus_after_Retry_ends_quietly(Type thrown)
    {
        using var context = new AdminTestContext();
        var js = new TeardownJs(Thrown(thrown)) { FocusFails = true };
        context.Services.AddSingleton<IJSRuntime>(js);
        var failed = true;
        var loads = 0;
        var region = context.Render<AdminLoadRegion>(p => p
            .Add(r => r.Name, "Recent activity")
            .Add(r => r.Failed, failed)
            .Add(r => r.OnRetry, () => { loads++; failed = false; })
            .AddChildContent("<p class=\"rows\">Rows</p>"));

        // Retry moves the focus to the region, and that call fails as the circuit goes
        region.Find(".zauber-load-error button").Click();
        Assert.Equal(1, loads);
        Assert.Equal(1, js.FocusFailed);
    }

    [Theory]
    [InlineData(typeof(TaskCanceledException))]
    [InlineData(typeof(ObjectDisposedException))]
    public async Task ZA972_the_form_summary_s_script_s_dispose_ends_quietly(Type thrown)
    {
        using var context = new AdminTestContext();
        var js = new TeardownJs(Thrown(thrown));
        context.Services.AddSingleton<IJSRuntime>(js);
        var validation = new FormValidation();
        var summary = context.Render<FormErrorSummary>(p => p.Add(s => s.Validation, validation));

        // A refused save: the summary loads its script to move the focus to the first problem
        await summary.InvokeAsync(() =>
        {
            validation.AddError("The page could not be saved");
            validation.FocusFirstError();
        });
        summary.WaitForAssertion(() => Assert.Equal(1, js.Imported));

        await ((IAsyncDisposable)summary.Instance).DisposeAsync();
    }

    private static Exception Thrown(Type type) => (Exception)Activator.CreateInstance(type,
        type == typeof(ObjectDisposedException) ? ["JSObjectReference"] : [])!;

    /// <summary>A browser that is going: an element's focus fails (while <see cref="FocusFails"/>) and every module it
    /// gives fails its dispose, with <paramref name="thrown"/>.</summary>
    private sealed class TeardownJs(Exception thrown) : IJSRuntime
    {
        public bool FocusFails { get; set; }

        public int Imported { get; private set; }

        public int FocusFailed { get; private set; }

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
            InvokeAsync<TValue>(identifier, CancellationToken.None, args);

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
        {
            if (identifier == "import")
            {
                Imported++;
                return ValueTask.FromResult((TValue)(object)new Module(thrown));
            }

            // ElementReference.FocusAsync's call
            if (FocusFails && identifier == "Blazor._internal.domWrapper.focus")
            {
                FocusFailed++;
                return ValueTask.FromException<TValue>(thrown);
            }

            return ValueTask.FromResult(default(TValue)!);
        }

        private sealed class Module(Exception thrown) : IJSObjectReference
        {
            public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
                ValueTask.FromResult(default(TValue)!);

            public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) =>
                ValueTask.FromResult(default(TValue)!);

            public ValueTask DisposeAsync() => ValueTask.FromException(thrown);
        }
    }
}
