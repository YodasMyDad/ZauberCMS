using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Radzen;
using Radzen.Blazor;
using ZauberCMS.Components.Shared;
using ZauberCMS.Components.Tests.Accessibility;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Media.Validation;
using ZauberCMS.Core.Plugins;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Shared.Services;
using MediaItem = ZauberCMS.Core.Media.Models.Media;

namespace ZauberCMS.Components.Tests.Shared;

/// <summary>
/// The one toast helper (UI redesign R3.2, guide §6.7; mock-ups screens-05-12 s12-a, s12-e, s12-f): AdminToast's
/// success, info, warning and error, shown by AdminToastHost as a title, at most one sentence and Close; success and
/// info close after six seconds and hold while the toasts are hovered or focused (Umbraco's uui-toast-notification-
/// container, RV-32), a warning and an error stay until closed. A plain NotificationService message shows the same way.
/// One test sets the assemblies discovery scans (a static list), so these run on their own.
/// </summary>
[Collection(ScannedAssembliesCollection.Name)]
public class ToastHelperTests
{
    private static readonly TimeSpan JustUnder = AdminToast.AutoCloseAfter - TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan JustOver = TimeSpan.FromMilliseconds(200);

    [Fact]
    public void Success_closes_after_6s_and_holds_while_hovered()
    {
        using var site = new ToastSite();
        site.Toasts.ToastSuccess("'Home' saved");
        var toast = site.Single();
        Assert.Contains("ok", toast.ClassList);

        // Not yet: then the pointer comes over the toasts, and nothing closes however long it stays
        site.Time.Advance(JustUnder);
        site.Host.Find(".zauber-toasts").TriggerEvent("onmouseenter", new MouseEventArgs());
        site.Time.Advance(TimeSpan.FromMinutes(5));
        Assert.Single(site.Shown());

        // It leaves: the six seconds start again (uui's Timer.restart), then it closes, and Radzen's list is empty
        site.Host.Find(".zauber-toasts").TriggerEvent("onmouseleave", new MouseEventArgs());
        site.Time.Advance(JustUnder);
        Assert.Single(site.Shown());
        site.Time.Advance(JustOver);
        site.Host.WaitForAssertion(() => Assert.Empty(site.Shown()));
        Assert.Empty(site.Notifications.Messages);
    }

    [Fact]
    public void Error_stays_until_closed()
    {
        using var site = new ToastSite();
        var closed = 0;
        site.Notifications.Notify(new NotificationMessage
        {
            Severity = NotificationSeverity.Error, Summary = "Action failed",
            Detail = "The action could not be completed. The error has been logged.",
            // A caller's own duration does not apply: the kind decides (RV-120)
            Duration = 4000, Close = _ => closed++
        });

        site.Time.Advance(TimeSpan.FromHours(1));
        var toast = site.Single();
        Assert.Contains("err", toast.ClassList);

        // Close is its one button; it goes, its Close callback runs once, and Radzen's list is empty
        var close = Assert.Single(toast.QuerySelectorAll("button"));
        Assert.Equal("Close", close.GetAttribute("aria-label"));
        close.Click();
        site.Host.WaitForAssertion(() => Assert.Empty(site.Shown()));
        Assert.Empty(site.Notifications.Messages);
        Assert.Equal(1, closed);
    }

    [Theory]
    [InlineData(NotificationSeverity.Success, true)]
    [InlineData(NotificationSeverity.Info, true)]
    [InlineData(NotificationSeverity.Warning, false)]
    [InlineData(NotificationSeverity.Error, false)]
    public void Success_and_info_close_by_themselves_and_a_warning_or_error_stays(NotificationSeverity kind, bool closes)
    {
        using var site = new ToastSite();
        site.Toasts.Toast(kind, "Title");
        site.Single();

        site.Time.Advance(AdminToast.AutoCloseAfter + JustOver);

        site.Host.WaitForAssertion(() => Assert.Equal(closes ? 0 : 1, site.Shown().Count));
        Assert.Equal(closes, AdminToast.ClosesByItself(kind));
    }

    [Fact]
    public void Focus_inside_the_toasts_holds_them_as_hover_does()
    {
        using var site = new ToastSite();
        site.Toasts.ToastInfo("There are no actions for this item.");
        site.Single();

        site.Host.Find(".zauber-toasts").TriggerEvent("onfocusin", new FocusEventArgs());
        site.Time.Advance(TimeSpan.FromMinutes(1));
        Assert.Single(site.Shown());

        // The focus leaves (and the pointer was never there): six seconds more
        site.Host.Find(".zauber-toasts").TriggerEvent("onfocusout", new FocusEventArgs());
        site.Time.Advance(JustUnder);
        Assert.Single(site.Shown());
        site.Time.Advance(JustOver);
        site.Host.WaitForAssertion(() => Assert.Empty(site.Shown()));
    }

    // ZA-969: the same toast again (a second save) takes the open one's place; when the focus was on the one taken away,
    // its Close button goes with the focus and the browser says no focusout, so the hold let go of nothing and no
    // success or info toast closed by itself again
    [Fact]
    public void ZA969_a_focused_toast_taken_away_by_the_same_toast_again_lets_go_of_the_hold()
    {
        using var site = new ToastSite();
        // A warning stays until closed, so the stack never empties (an empty stack lets go of everything)
        site.Toasts.ToastWarning("'Home' was changed elsewhere");
        site.Toasts.ToastSuccess("'Home' saved");
        site.Host.WaitForAssertion(() => Assert.Equal(2, site.Shown().Count));
        site.Shown()[1].QuerySelector("button")!.TriggerEvent("onfocusin", new FocusEventArgs());
        site.Time.Advance(TimeSpan.FromMinutes(1));
        Assert.Equal(2, site.Shown().Count);

        site.Toasts.ToastSuccess("'Home' saved");
        site.Host.WaitForAssertion(() => Assert.Equal(2, site.Shown().Count));
        site.Time.Advance(JustUnder);
        Assert.Equal(2, site.Shown().Count);
        site.Time.Advance(JustOver);
        site.Host.WaitForAssertion(() => Assert.Single(site.Shown()));
        Assert.Contains("warn", site.Shown()[0].ClassList);
    }

    // ZA-969: one taken away elsewhere that did not have the focus leaves the hold of the one that has it
    [Fact]
    public void ZA969_a_toast_taken_away_elsewhere_without_the_focus_keeps_the_hold()
    {
        using var site = new ToastSite();
        site.Toasts.ToastInfo("There are no actions for this item.");
        site.Toasts.ToastSuccess("'Home' saved");
        site.Host.WaitForAssertion(() => Assert.Equal(2, site.Shown().Count));
        site.Shown()[1].QuerySelector("button")!.TriggerEvent("onfocusin", new FocusEventArgs());

        site.Toasts.ToastInfo("There are no actions for this item.");
        site.Time.Advance(TimeSpan.FromMinutes(1));
        Assert.Equal(2, site.Shown().Count);

        site.Host.Find(".zauber-toasts").TriggerEvent("onfocusout", new FocusEventArgs());
        site.Time.Advance(AdminToast.AutoCloseAfter + JustOver);
        site.Host.WaitForAssertion(() => Assert.Empty(site.Shown()));
    }

    [Fact]
    public void A_toast_that_comes_while_the_toasts_are_held_waits_too()
    {
        using var site = new ToastSite();
        site.Toasts.ToastWarning("'Home' was changed elsewhere");
        site.Single();
        site.Host.Find(".zauber-toasts").TriggerEvent("onmouseenter", new MouseEventArgs());

        site.Toasts.ToastSuccess("'About' saved");
        site.Host.WaitForAssertion(() => Assert.Equal(2, site.Shown().Count));
        site.Time.Advance(TimeSpan.FromMinutes(1));
        Assert.Equal(2, site.Shown().Count);

        // Closing one by hand takes the focus with its button: the hold that was the pointer's stays until it leaves
        site.Shown()[0].QuerySelector("button")!.Click();
        site.Host.WaitForAssertion(() => Assert.Single(site.Shown()));
        site.Time.Advance(TimeSpan.FromMinutes(1));
        Assert.Single(site.Shown());
        site.Host.Find(".zauber-toasts").TriggerEvent("onmouseleave", new MouseEventArgs());
        site.Time.Advance(AdminToast.AutoCloseAfter + JustOver);
        site.Host.WaitForAssertion(() => Assert.Empty(site.Shown()));
    }

    [Fact]
    public void The_newest_is_nearest_the_corner()
    {
        using var site = new ToastSite();
        site.Toasts.ToastError("First");
        site.Toasts.ToastWarning("Second");
        site.Toasts.ToastSuccess("Third");

        // A column at the bottom right: the last in it is the lowest, nearest the corner (s12-a)
        site.Host.WaitForAssertion(() => Assert.Equal(["First", "Second", "Third"],
            site.Shown().Select(t => t.QuerySelector(".zauber-toast-title")!.TextContent.Trim())));
        Assert.Equal(["err", "warn", "ok"], site.Shown().Select(t => t.ClassList[^1]));
    }

    [Fact]
    public void A_toast_is_its_icon_a_title_at_most_one_sentence_and_Close()
    {
        using var site = new ToastSite();
        site.Toasts.ToastError("Not saved", "There was an error");

        var toast = site.Single();
        Assert.Equal("Notifications", site.Host.Find("section.zauber-toasts").GetAttribute("aria-label"));
        Assert.Equal(["zauber-toast", "rz-notification-item", "err"], toast.ClassList);
        Assert.Equal("error", toast.QuerySelector(".zauber-toast-icon")!.TextContent.Trim());
        Assert.Equal("Not saved", toast.QuerySelector(".zauber-toast-title")!.TextContent.Trim());
        // The sentence after the title (a block of its own, as s12-f draws it)
        Assert.Equal("Not savedThere was an error", toast.QuerySelector(".zauber-toast-text")!.TextContent.Trim());
        // Close only (no Undo, no other action), named and tooltipped
        var close = Assert.Single(toast.QuerySelectorAll("button"));
        Assert.Equal("Close", close.GetAttribute("title"));

        // No toast, no region: a screen reader's list of landmarks has no empty one
        close.Click();
        site.Host.WaitForAssertion(() => Assert.Empty(site.Host.FindAll("section.zauber-toasts")));
    }

    [Fact]
    public void An_error_is_announced_assertively_and_the_others_politely()
    {
        using var site = new ToastSite();
        site.Toasts.ToastSuccess("'Home' saved");
        site.Toasts.ToastError("Not saved", "There was an error");
        site.Host.WaitForAssertion(() => Assert.Equal(2, site.Shown().Count));

        var polite = site.Host.Find("[role=status][aria-live=polite]");
        var assertive = site.Host.Find("[role=alert][aria-live=assertive]");
        Assert.Equal(["'Home' saved"], polite.QuerySelectorAll("p").Select(p => p.TextContent));
        Assert.Equal(["Not saved. There was an error"], assertive.QuerySelectorAll("p").Select(p => p.TextContent));
    }

    [Fact]
    public void A_message_taken_off_Radzen_s_list_elsewhere_goes_without_its_close_callback()
    {
        using var site = new ToastSite();
        var closed = 0;
        var message = new NotificationMessage { Severity = NotificationSeverity.Warning, Summary = "A plugin's", Close = _ => closed++ };
        site.Notifications.Notify(message);
        site.Single();

        site.Host.InvokeAsync(() => site.Notifications.Messages.Remove(message));

        site.Host.WaitForAssertion(() => Assert.Empty(site.Shown()));
        Assert.Equal(0, closed);
    }

    [Fact]
    public void A_message_with_only_a_detail_shows_it_as_the_title()
    {
        using var site = new ToastSite();
        site.Notifications.Notify(NotificationSeverity.Info, string.Empty, "A plugin's detail");

        var toast = site.Single();
        Assert.Equal("A plugin's detail", toast.QuerySelector(".zauber-toast-title")!.TextContent.Trim());
    }

    [Fact]
    public void A_message_with_nothing_to_say_still_says_its_kind()
    {
        using var site = new ToastSite();
        site.Notifications.Notify(NotificationSeverity.Error, string.Empty, string.Empty);

        var toast = site.Single();
        Assert.Equal("Error", toast.QuerySelector(".zauber-toast-title")!.TextContent.Trim());
    }

    // Radzen adds no message equal to one it lists: the same toast again was dropped, unsaid, while the first was open
    [Fact]
    public void The_same_toast_again_takes_the_open_one_s_place_and_is_said_again()
    {
        using var site = new ToastSite();
        site.Toasts.ToastError("Action failed", "The action could not be completed. The error has been logged.");
        site.Single();
        var said = site.Host.Find("[role=alert] p");

        site.Toasts.ToastError("Action failed", "The action could not be completed. The error has been logged.");

        site.Host.WaitForAssertion(() => Assert.NotSame(said, site.Host.Find("[role=alert] p")));
        Assert.Single(site.Shown());
        Assert.Single(site.Notifications.Messages);

        // A success again gets its six seconds again
        site.Toasts.ToastSuccess("'Home' saved");
        site.Time.Advance(TimeSpan.FromSeconds(5));
        site.Toasts.ToastSuccess("'Home' saved");
        site.Time.Advance(TimeSpan.FromSeconds(5));
        Assert.Equal(2, site.Shown().Count);
        site.Time.Advance(TimeSpan.FromSeconds(1) + JustOver);
        site.Host.WaitForAssertion(() => Assert.Single(site.Shown()));
    }

    [Fact]
    public void Result_messages_are_titled_with_their_type_and_shown_as_written()
    {
        var notifications = new NotificationService();

        notifications.ToastMessages([
            new ResultMessage("Content can't be moved below itself", ResultMessageType.Error),
            new ResultMessage("The file was kept", ResultMessageType.Warning),
            new ResultMessage(" ", ResultMessageType.Error)
        ], Text);

        // A message with no text still says its kind, as before
        Assert.Equal([(NotificationSeverity.Error, "Error", "Content can't be moved below itself"),
                (NotificationSeverity.Warning, "Warning", "The file was kept"), (NotificationSeverity.Error, "Error", "")],
            notifications.Messages.Select(m => (m.Severity, m.Summary, m.Detail)));
        // What a Radzen host would do with them too
        Assert.All(notifications.Messages, m => Assert.Null(m.Duration));
    }

    [Fact]
    public void Not_saved_is_shown_only_for_reasons_the_form_does_not_show()
    {
        var notifications = new NotificationService();
        var form = new FormValidation();
        form.Show("Url");
        form.AddFieldError("Url", "The domain is used by another page");

        // Every reason is on the form (its fields and summary): no toast (guide §6.7, c12-b)
        Assert.False(notifications.ToastNotSaved(form, [], Text));
        Assert.False(notifications.ToastNotSaved(form, [new ResultMessage("Saved the draft", ResultMessageType.Success)], Text));
        Assert.Empty(notifications.Messages);

        // A reason no field shows (the server's): "Not saved" and the reasons, one a line (s12-f)
        Assert.True(notifications.ToastNotSaved(form, [
            new ResultMessage("There was an error", ResultMessageType.Error),
            new ResultMessage("Someone changed this page", ResultMessageType.Error),
            new ResultMessage("There was an error", ResultMessageType.Error)
        ], Text));
        var shown = Assert.Single(notifications.Messages);
        Assert.Equal(NotificationSeverity.Error, shown.Severity);
        Assert.Equal("Not saved", shown.Summary);
        Assert.Equal("There was an error" + Environment.NewLine + "Someone changed this page", shown.Detail);
    }

    [Fact]
    public void A_save_that_failed_without_a_reason_still_says_not_saved()
    {
        var notifications = new NotificationService();

        // Nothing on the form and no reason from the service: the failure would be told nowhere
        Assert.True(notifications.ToastNotSaved(new FormValidation(), [], Text));

        var shown = Assert.Single(notifications.Messages);
        Assert.Equal((NotificationSeverity.Error, "Not saved", ""), (shown.Severity, shown.Summary, shown.Detail));
    }

    [Fact]
    public void A_result_shows_its_success_title_or_why_it_failed()
    {
        var notifications = new NotificationService();

        notifications.ToastResult(new HandlerResult<string> { Success = true }, "'Home' moved", Text);
        var failed = new HandlerResult<string>();
        failed.Messages.Add(new ResultMessage("Content can't be moved below itself", ResultMessageType.Error));
        notifications.ToastResult(failed, "'Home' moved", Text);
        notifications.ToastResult(new HandlerResult<string>(), "'Home' moved", Text);
        // An info message of a failure says why it failed: an error, which stays
        var refused = new HandlerResult<string>();
        refused.Messages.Add(new ResultMessage("The page is locked", ResultMessageType.Info));
        notifications.ToastResult(refused, "'Home' moved", Text);

        Assert.Equal([(NotificationSeverity.Success, "'Home' moved", ""),
                (NotificationSeverity.Error, "Error", "Content can't be moved below itself"),
                (NotificationSeverity.Error, "Action failed", ""), (NotificationSeverity.Error, "Error", "The page is locked")],
            notifications.Messages.Select(m => (m.Severity, m.Summary, m.Detail)));
        Assert.Equal(AdminToast.AutoCloseAfter.TotalMilliseconds, notifications.Messages[0].Duration);
    }

    [Fact]
    public async Task A_form_s_validation_refusal_shows_on_the_form_only()
    {
        // Discovery finds Core's media validator (a name is required)
        var previous = AssemblyManager.Assemblies.ToArray();
        AssemblyManager.SetAssemblies([typeof(ValidateMedia).Assembly]);
        try
        {
            await using var provider = AdminRenderer.CreateServices(services =>
            {
                AdminRenderer.AddActionsMenuServices(services);
                services.AddSingleton<ValidateService<MediaItem>>();
            });
            var validate = provider.GetRequiredService<ValidateService<MediaItem>>();
            var notifications = provider.GetRequiredService<NotificationService>();
            var validation = new FormValidation();

            // The form's fields and summary say it; no toast (guide §6.7)
            Assert.False(await validate.CanSave(new MediaItem { Name = "" }, validation, notify: false));
            Assert.True(validation.HasErrors);
            Assert.Empty(notifications.Messages);

            // The two-argument call (the user page's roles save): with D273's "Not saved"
            Assert.False(await validate.CanSave(new MediaItem { Name = "" }, validation));
            Assert.Equal("Not saved", Assert.Single(notifications.Messages).Summary);
        }
        finally
        {
            AssemblyManager.SetAssemblies(previous);
        }
    }

    // SectionLayout hosts RadzenComponents' parts itself, all but RadzenNotification, whose messages AdminToastHost shows:
    // a Radzen update that adds a part to RadzenComponents fails here, so the layout takes it too
    [Fact]
    public void The_layout_hosts_every_part_of_RadzenComponents_but_its_notifications()
    {
        using var context = new AdminTestContext();
        context.Render<RadzenComponents>().MarkupMatches(context.Render<Parts>().Markup);

        var layout = File.ReadAllText(Path.Combine(RepositoryRoot(), "ZauberCMS.Components", "Admin", "Layout",
            "SectionLayout.razor"));
        Assert.DoesNotContain("<RadzenComponents", layout, StringComparison.Ordinal);
        Assert.DoesNotContain("<RadzenNotification", layout, StringComparison.Ordinal);
        // The context menu is Radzen's, as AdminContextMenu (ZA-782)
        foreach (var part in new[] { "<RadzenDialog />", "<AdminContextMenu />", "<RadzenTooltip />", "<RadzenChartTooltip />", "<AdminToastHost />" })
        {
            Assert.Contains(part, layout, StringComparison.Ordinal);
        }
    }

    private static IStringLocalizer<ZauberText> Text { get; } = CreateText();

    private static IStringLocalizer<ZauberText> CreateText()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        AdminRenderer.AddImportedServices(services);
        return services.BuildServiceProvider().GetRequiredService<IStringLocalizer<ZauberText>>();
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "ZauberCMS.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("ZauberCMS.sln not found above the test output.");
    }

    // RadzenComponents as written in Radzen 13.4: its parts, in its order
    private sealed class Parts : ComponentBase
    {
        protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder)
        {
            builder.OpenComponent<RadzenDialog>(0);
            builder.CloseComponent();
            builder.OpenComponent<RadzenNotification>(1);
            builder.CloseComponent();
            builder.OpenComponent<RadzenContextMenu>(2);
            builder.CloseComponent();
            builder.OpenComponent<RadzenTooltip>(3);
            builder.CloseComponent();
            builder.OpenComponent<RadzenChartTooltip>(4);
            builder.CloseComponent();
        }
    }

    /// <summary>The host rendered with a clock the test moves (<see cref="ManualTime"/>).</summary>
    private sealed class ToastSite : IDisposable
    {
        private readonly AdminTestContext _context = new();

        public ToastSite()
        {
            _context.Services.AddLogging();
            _context.Services.AddSingleton<TimeProvider>(Time);
            Host = _context.Render<AdminToastHost>();
            Notifications = _context.Services.GetRequiredService<NotificationService>();
        }

        public ManualTime Time { get; } = new();
        public IRenderedComponent<AdminToastHost> Host { get; }
        public NotificationService Notifications { get; }

        // The helper is called from the page's code, on the circuit's thread
        public HelperOnCircuit Toasts => new(this);

        public IReadOnlyList<IElement> Shown() => Host.FindAll(".zauber-toasts > .zauber-toast");

        public IElement Single()
        {
            Host.WaitForAssertion(() => Assert.Single(Shown()));
            return Shown()[0];
        }

        public void Dispose() => _context.Dispose();

        public readonly struct HelperOnCircuit(ToastSite site)
        {
            public void ToastSuccess(string title, string? text = null) => Run(n => n.ToastSuccess(title, text));
            public void ToastInfo(string title, string? text = null) => Run(n => n.ToastInfo(title, text));
            public void ToastWarning(string title, string? text = null) => Run(n => n.ToastWarning(title, text));
            public void ToastError(string title, string? text = null) => Run(n => n.ToastError(title, text));
            public void Toast(NotificationSeverity kind, string title) => Run(n => n.Toast(kind, title));

            private void Run(Action<NotificationService> show)
            {
                var notifications = site.Notifications;
                site.Host.InvokeAsync(() => show(notifications)).GetAwaiter().GetResult();
            }
        }
    }

    /// <summary>
    /// A clock that moves only when told: <see cref="Advance"/> runs each timer that falls due on the way, in order, on
    /// the test's thread (the toasts' six seconds).
    /// </summary>
    internal sealed class ManualTime : TimeProvider
    {
        private readonly List<Timer> _timers = [];
        private DateTimeOffset _now = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => _now;

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            var timer = new Timer(this, callback, state);
            _timers.Add(timer);
            timer.Change(dueTime, period);
            return timer;
        }

        public void Advance(TimeSpan by)
        {
            var until = _now + by;
            while (_timers.Where(t => t.Due <= until).OrderBy(t => t.Due).FirstOrDefault() is { } next)
            {
                _now = next.Due!.Value;
                next.Due = null;
                next.Fire();
            }

            _now = until;
        }

        internal sealed class Timer(ManualTime time, TimerCallback callback, object? state) : ITimer
        {
            public DateTimeOffset? Due { get; set; }

            public void Fire() => callback(state);

            public bool Change(TimeSpan dueTime, TimeSpan period)
            {
                Due = dueTime == Timeout.InfiniteTimeSpan ? null : time._now + dueTime;
                return true;
            }

            public void Dispose()
            {
                Due = null;
                time._timers.Remove(this);
            }

            public ValueTask DisposeAsync()
            {
                Dispose();
                return ValueTask.CompletedTask;
            }
        }
    }
}
