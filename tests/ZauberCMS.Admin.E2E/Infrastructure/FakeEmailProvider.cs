using System.Collections.Concurrent;
using ZauberCMS.Core.Plugins.Interfaces;

namespace ZauberCMS.Admin.E2E.Infrastructure;

/// <summary>
/// The test site's email provider (<c>Zauber:Plugins:EmailProvider</c>): nothing is sent, each message is kept in
/// <see cref="Sent"/>. Public because extension types are found by reflection; the provider is made per scope, so the
/// list is static.
/// </summary>
public sealed class FakeEmailProvider : IEmailProvider
{
    public static ConcurrentQueue<SentEmail> Sent { get; } = new();

    public Task SendEmailWithTemplateAsync(string toEmail, string subject, List<string> paragraphs)
    {
        Sent.Enqueue(new SentEmail(toEmail, subject, string.Join("\n", paragraphs)));
        return Task.CompletedTask;
    }

    public Task SendEmailAsync(string toEmail, string subject, string message)
    {
        Sent.Enqueue(new SentEmail(toEmail, subject, message));
        return Task.CompletedTask;
    }
}

public sealed record SentEmail(string To, string Subject, string Body);
