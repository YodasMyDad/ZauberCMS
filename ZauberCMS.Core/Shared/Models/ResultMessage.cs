namespace ZauberCMS.Core.Shared.Models;

public class ResultMessage
{
    public ResultMessage()
    {

    }

    public ResultMessage(string message, ResultMessageType messageType)
    {
        Message = message;
        MessageType = messageType;
    }

    /// <summary>A message that belongs to a field of what was saved (<see cref="Field"/>).</summary>
    public ResultMessage(string message, ResultMessageType messageType, string? field)
        : this(message, messageType)
    {
        Field = field;
    }

    public string Message { get; set; } = string.Empty;
    public ResultMessageType MessageType { get; set; }

    /// <summary>
    /// The key of the field this message is about, or null when it is about the whole change: a property name of what
    /// was saved (<c>Url</c>, <c>Alias</c>) or a <c>ValidationFields</c> key. The admin shows such a message under
    /// that field when the form shows it, otherwise as before (Docs/AdminUI.md "Validation next to the field", Roadmap D230).
    /// </summary>
    public string? Field { get; set; }
}
