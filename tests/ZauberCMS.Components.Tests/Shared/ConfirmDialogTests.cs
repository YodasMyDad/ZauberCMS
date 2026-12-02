using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Radzen;
using Radzen.Blazor;
using ZauberCMS.Components.Shared;

namespace ZauberCMS.Components.Tests.Shared;

/// <summary>
/// Our confirm (Roadmap R3.9; UI-UX guide §6.6, §9; mock-ups <c>screens-05-12/s12-a</c>, <c>s12-d</c>), opened with
/// <c>DialogService.ConfirmAsync</c>: what Radzen's own <c>Confirm</c> can't do, a red verb for what can't be undone and
/// the first focus on Cancel. Escape, which Radzen's dialog script handles, is checked in the browser
/// (E2E <c>ConfirmTests</c>).
/// </summary>
public class ConfirmDialogTests
{
    [Fact]
    public async Task Focus_starts_on_cancel_and_ok_can_be_danger()
    {
        using var context = new AdminTestContext();
        var host = context.Render<RadzenDialog>();
        var dialogs = context.Services.GetRequiredService<DialogService>();

        // What can't be undone: a red verb, the danger lead
        Task<bool> emptied = null!;
        await host.InvokeAsync(() => { emptied = dialogs.ConfirmAsync(new AdminConfirmOptions
        {
            Title = "Empty recycle bin?",
            Text = "Permanently delete the 3 items in the recycle bin, and everything below them? This action cannot be undone.",
            ConfirmText = "Empty recycle bin",
            Danger = true,
            Icon = "delete_forever"
        }); });
        var dialog = host.WaitForElement(".rz-dialog.zauber-dlg");
        // Radzen's confirm class keeps its 768px rule from pinning it to the top (s12-d); named by its title
        Assert.Contains("rz-dialog-confirm", dialog.ClassList);
        Assert.Equal("Empty recycle bin?", dialog.GetAttribute("aria-label"));
        Assert.Equal("true", dialog.GetAttribute("aria-modal"));
        Assert.Equal("Empty recycle bin?", dialog.QuerySelector("h2")!.TextContent.Trim());
        Assert.Empty(dialog.QuerySelectorAll(".rz-dialog-titlebar-close"));
        var lead = dialog.QuerySelector(".zauber-dlg-lead")!;
        Assert.DoesNotContain("is-info", lead.ClassList);
        Assert.DoesNotContain("is-warning", lead.ClassList);
        Assert.Contains("is-inset", dialog.QuerySelector(".zauber-dlg-body")!.ClassList);

        // Cancel first, the secondary role; the verb last, filled red
        var buttons = Buttons(dialog);
        Assert.Equal(["Cancel", "Empty recycle bin"], buttons.Select(b => b.TextContent.Trim()));
        Assert.Contains("rz-base", buttons[0].ClassList);
        Assert.Contains("rz-variant-outlined", buttons[0].ClassList);
        Assert.Contains("rz-danger", buttons[1].ClassList);
        Assert.Contains("rz-variant-filled", buttons[1].ClassList);

        // The focus starts on Cancel (RV-32): what can't be undone is never one Enter away
        var focus = context.JSInterop.VerifyFocusAsyncInvoke();
        Assert.Equal(buttons[0].GetAttribute("blazor:elementReference"), ((ElementReference)focus.Arguments[0]!).Id);

        // Cancel answers no
        await buttons[0].ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());
        Assert.False(await emptied);
        host.WaitForAssertion(() => Assert.Empty(host.FindAll(".rz-dialog")));

        // What can be undone: the verb in the primary role, the information lead; the verb answers yes
        Task<bool> moved = null!;
        await host.InvokeAsync(() => { moved = dialogs.ConfirmAsync(new AdminConfirmOptions
        {
            Title = "Move 'Lime plaster, explained' to the recycle bin?",
            Text = "You can restore it from the recycle bin.",
            ConfirmText = "Move to recycle bin",
            Icon = "delete"
        }); });
        dialog = host.WaitForElement(".rz-dialog.zauber-dlg");
        Assert.Contains("is-info", dialog.QuerySelector(".zauber-dlg-lead")!.ClassList);
        buttons = Buttons(dialog);
        Assert.Contains("rz-primary", buttons[1].ClassList);
        Assert.DoesNotContain("rz-danger", buttons[1].ClassList);
        await buttons[1].ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());
        Assert.True(await moved);
    }

    // ZA-970: a confirm that stays open for what it starts (R3.13, c19-b) says its progress politely; a status inside an
    // aria-busy region may have its updates held until the region is no longer busy, so only the bar is busy
    [Fact]
    public async Task ZA970_while_it_runs_only_the_progress_bar_is_busy_not_the_status_round_it()
    {
        using var context = new AdminTestContext();
        var host = context.Render<RadzenDialog>();
        var dialogs = context.Services.GetRequiredService<DialogService>();
        var finish = new TaskCompletionSource<AdminConfirmResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        IProgress<AdminConfirmProgress>? progress = null;

        Task<bool> published = null!;
        await host.InvokeAsync(() => { published = dialogs.ConfirmAsync(new AdminConfirmOptions
        {
            Title = "Publish 'Journal' and the pages below it?",
            ConfirmText = "Publish",
            RunningTitle = "Publishing 'Journal'…",
            BusyText = "Publishing…",
            ProgressLabel = "Pages published",
            RunAsync = report =>
            {
                progress = report;
                return finish.Task;
            }
        }); });
        var verb = host.WaitForElement(".rz-dialog.zauber-dlg [data-zauber-confirm-stays]");
        // The click's handler runs until the work ends
        var clicked = verb.ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());
        host.WaitForAssertion(() => Assert.NotNull(progress));
        progress!.Report(new AdminConfirmProgress(1, 4, "Published 'Lime plaster'", "1 of 4"));

        host.WaitForAssertion(() => Assert.Contains("Lime plaster", host.Find(".zauber-dlg-progress-text[role=status]").TextContent));
        var status = host.Find(".zauber-dlg-progress-text[role=status]");
        for (var element = status; element != null; element = element.ParentElement)
        {
            Assert.Null(element.GetAttribute("aria-busy"));
        }

        Assert.Equal("true", host.Find(".zauber-dlg-progress [role=progressbar]").GetAttribute("aria-busy"));

        finish.SetResult(new AdminConfirmResult { Title = "'Journal' and 3 pages published" });
        await clicked;
        host.WaitForAssertion(() => Assert.Empty(host.FindAll("[role=progressbar]")));
        await host.InvokeAsync(() => dialogs.Close(true));
        Assert.True(await published);
    }

    // ZA-1219: a short alert (AdminConfirmOptions.Alert, RV-341) with Danger or RunAsync set too drew no Cancel and
    // focused nothing (its one button was remembered for the focus only as the plain primary verb); with RunAsync it
    // ran what it was given as a confirm that stays open
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public async Task ZA1219_an_alert_s_one_button_is_the_primary_verb_and_has_the_focus_whatever_else_is_set(bool danger, bool runs)
    {
        using var context = new AdminTestContext();
        var host = context.Render<RadzenDialog>();
        var dialogs = context.Services.GetRequiredService<DialogService>();
        var ran = false;

        Task<bool> told = null!;
        await host.InvokeAsync(() => { told = dialogs.ConfirmAsync(new AdminConfirmOptions
        {
            Title = "Welsh (United Kingdom) can't be deleted",
            Text = "Pages use it. Choose another language in Culture and hostnames first.",
            ConfirmText = "Close",
            Alert = true,
            Danger = danger,
            RunAsync = runs ? _ => { ran = true; return Task.FromResult(new AdminConfirmResult { Title = "Ran" }); } : null,
            Icon = "info"
        }); });
        var dialog = host.WaitForElement(".rz-dialog.zauber-dlg");

        // A confirm's size and place, its one button the primary verb, never red, never one that runs
        Assert.Contains("rz-dialog-confirm", dialog.ClassList);
        var only = Assert.Single(Buttons(dialog));
        Assert.Equal("Close", only.TextContent.Trim());
        Assert.Contains("rz-primary", only.ClassList);
        Assert.DoesNotContain("rz-danger", only.ClassList);
        Assert.False(only.HasAttribute("data-zauber-confirm-stays"));
        Assert.Contains("is-info", dialog.QuerySelector(".zauber-dlg-lead")!.ClassList);

        // It has the focus, and closes with true
        var focus = context.JSInterop.VerifyFocusAsyncInvoke();
        Assert.Equal(only.GetAttribute("blazor:elementReference"), ((ElementReference)focus.Arguments[0]!).Id);
        await only.ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());
        Assert.True(await told);
        Assert.False(ran);
    }

    private static IReadOnlyList<IElement> Buttons(IElement dialog) => dialog.QuerySelectorAll(".zauber-dlg-btns button").ToList();
}
