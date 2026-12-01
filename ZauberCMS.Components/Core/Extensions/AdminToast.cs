using Microsoft.Extensions.Localization;
using Radzen;
using ZauberCMS.Components.Shared;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Core.Extensions;

/// <summary>
/// The one toast helper of the admin (UI guide §6.7, R3.2; mock-ups <c>s12-a</c>, <c>s12-e</c>, <c>s12-f</c>): success,
/// info, warning and error, each a title that says what happened and to what ("'Home' saved") and at most one
/// sentence, with Close as its only action. <c>AdminToastHost</c> shows them bottom right (bottom centre at 768px and
/// below), the newest nearest the corner; success and info close after six seconds and hold while the toasts are
/// hovered or focused, a warning and an error stay until closed (<see cref="ClosesByItself"/>). The toasts go through
/// Radzen's <see cref="NotificationService"/>, so a plugin that calls <c>NotificationService.Notify</c> itself gets the
/// same toast, by the same rule.
/// <para>
/// A save refused for problems the form shows (its fields' messages and its summary) shows no toast: the form says it.
/// <see cref="ToastNotSaved"/> is for the reasons the form does not show.
/// </para>
/// </summary>
public static class AdminToast
{
    /// <summary>How long a success or info toast stays while nobody hovers or focuses the toasts (Umbraco's six seconds).</summary>
    public static readonly TimeSpan AutoCloseAfter = TimeSpan.FromSeconds(6);

    /// <summary>A success toast: what was done, to what ("'Home' saved").</summary>
    public static void ToastSuccess(this NotificationService toasts, string title, string? text = null) =>
        toasts.Toast(NotificationSeverity.Success, title, text);

    /// <summary>An info toast ("There are no actions for this item.").</summary>
    public static void ToastInfo(this NotificationService toasts, string title, string? text = null) =>
        toasts.Toast(NotificationSeverity.Info, title, text);

    /// <summary>A warning toast; it stays until closed.</summary>
    public static void ToastWarning(this NotificationService toasts, string title, string? text = null) =>
        toasts.Toast(NotificationSeverity.Warning, title, text);

    /// <summary>An error toast ("Action failed"); it stays until closed.</summary>
    public static void ToastError(this NotificationService toasts, string title, string? text = null) =>
        toasts.Toast(NotificationSeverity.Error, title, text);

    /// <summary>
    /// A toast of <paramref name="kind"/>: <paramref name="title"/> says what happened, <paramref name="text"/> (at
    /// most one sentence, or nothing) why or what next.
    /// </summary>
    public static void Toast(this NotificationService toasts, NotificationSeverity kind, string title, string? text = null)
    {
        ArgumentNullException.ThrowIfNull(toasts);
        var message = new NotificationMessage
        {
            Severity = kind,
            Summary = title,
            Detail = text ?? string.Empty,
            // What a Radzen host would do with it too; AdminToastHost decides by the kind (ClosesByItself)
            Duration = ClosesByItself(kind) ? AutoCloseAfter.TotalMilliseconds : null
        };

        // Radzen adds no message equal to one it lists. The same toast again (a second save, the same refusal) takes
        // the open one's place, so it is said again and, a success, gets its six seconds again
        foreach (var shown in toasts.Messages.Where(m => m.Equals(message)).ToList())
        {
            toasts.Messages.Remove(shown);
        }

        toasts.Notify(message);
    }

    /// <summary>
    /// One toast per message of a service's result, its title the message's type in the admin's language
    /// (<c>general_success</c>, <c>general_info</c>, <c>general_warning</c>, <c>general_error</c>) and its text the
    /// message as the service wrote it (<c>workspace/c10-e</c>); a message with no text, its type alone.
    /// </summary>
    /// <param name="text">ZauberCMS's text: a component's <c>L</c>, <c>IStringLocalizer&lt;ZauberText&gt;</c>.</param>
    public static void ToastMessages(this NotificationService toasts, IEnumerable<ResultMessage> messages, IStringLocalizer text)
    {
        ArgumentNullException.ThrowIfNull(messages);
        ArgumentNullException.ThrowIfNull(text);
        foreach (var message in messages)
        {
            var kind = KindOf(message.MessageType);
            toasts.Toast(kind, TitleOf(kind, text), string.IsNullOrWhiteSpace(message.Message) ? null : message.Message);
        }
    }

    /// <summary>
    /// The "Not saved" error toast of a save that failed for a reason the form does not show (<c>s12-f</c>): the
    /// reasons, one a line. <paramref name="reasons"/> are what <c>FormValidation.Add(messages)</c> gave back (the
    /// messages no field of the form shows); a success message among them is left out. With no reason left it shows
    /// nothing while <paramref name="validation"/> holds a message, because the form's fields and summary already say
    /// why (UI guide §6.7: no toast for a validation refusal); with nothing on the form either (a save that failed
    /// without saying why) it shows "Not saved" alone, so the failure is still told. True when it showed the toast.
    /// </summary>
    /// <param name="validation">The form's messages, shown under its fields and in its summary.</param>
    /// <param name="text">ZauberCMS's text: a component's <c>L</c>, <c>IStringLocalizer&lt;ZauberText&gt;</c>.</param>
    public static bool ToastNotSaved(this NotificationService toasts, FormValidation validation,
        IEnumerable<ResultMessage>? reasons, IStringLocalizer text)
    {
        ArgumentNullException.ThrowIfNull(validation);
        ArgumentNullException.ThrowIfNull(text);
        var lines = (reasons ?? [])
            .Where(m => m.MessageType != ResultMessageType.Success && !string.IsNullOrWhiteSpace(m.Message))
            .Select(m => m.Message)
            .Distinct(StringComparer.Ordinal)
            .ToList();
        if (lines.Count == 0 && validation.HasErrors)
        {
            return false;
        }

        toasts.ToastError(text["shared_saveRefused"], lines.Count == 0 ? null : string.Join(Environment.NewLine, lines));
        return true;
    }

    /// <summary>
    /// The toast of a result: <paramref name="successTitle"/> when it succeeded ("'Home' moved"), else its messages
    /// as <see cref="ToastMessages"/> shows them, an info one as an error (it says why it failed); a failure with no
    /// message says <c>general_actionFailed</c>.
    /// </summary>
    /// <param name="text">ZauberCMS's text: a component's <c>L</c>, <c>IStringLocalizer&lt;ZauberText&gt;</c>.</param>
    public static void ToastResult<T>(this NotificationService toasts, HandlerResult<T> result, string successTitle, IStringLocalizer text)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(text);
        if (result.Success)
        {
            toasts.ToastSuccess(successTitle);
            // A warning beside the success (a file it could not remove) still says so
            toasts.ToastMessages(result.Messages.Where(m => m.MessageType is ResultMessageType.Warning && !string.IsNullOrWhiteSpace(m.Message)), text);
            return;
        }

        var failures = result.Messages
            .Where(m => m.MessageType != ResultMessageType.Success && !string.IsNullOrWhiteSpace(m.Message))
            .Select(m => m.MessageType == ResultMessageType.Info ? new ResultMessage(m.Message, ResultMessageType.Error) : m)
            .ToList();
        if (failures.Count > 0)
        {
            toasts.ToastMessages(failures, text);
        }
        else
        {
            toasts.ToastError(text["general_actionFailed"]);
        }
    }

    /// <summary>
    /// Whether a toast of <paramref name="kind"/> closes by itself: success and info after <see cref="AutoCloseAfter"/>,
    /// held while the toasts are hovered or focused; a warning and an error stay until closed (Umbraco's <c>peek</c>
    /// and <c>stay</c>).
    /// </summary>
    public static bool ClosesByItself(NotificationSeverity kind) => kind is NotificationSeverity.Success or NotificationSeverity.Info;

    private static NotificationSeverity KindOf(ResultMessageType type) => type switch
    {
        ResultMessageType.Success => NotificationSeverity.Success,
        ResultMessageType.Info => NotificationSeverity.Info,
        ResultMessageType.Warning => NotificationSeverity.Warning,
        _ => NotificationSeverity.Error
    };

    // The keys are literals so the text guard test sees them
    private static string TitleOf(NotificationSeverity kind, IStringLocalizer text) => kind switch
    {
        NotificationSeverity.Success => text["general_success"],
        NotificationSeverity.Info => text["general_info"],
        NotificationSeverity.Warning => text["general_warning"],
        _ => text["general_error"]
    };
}
