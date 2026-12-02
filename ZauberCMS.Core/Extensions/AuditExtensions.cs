using ZauberCMS.Core.Audit.Interfaces;
using ZauberCMS.Core.Audit.Parameters;
using ZauberCMS.Core.Data;
using ZauberCMS.Core.Membership.Models;

namespace ZauberCMS.Core.Extensions;

public static class AuditExtensions
{
    /// <summary>
    /// Writes the audit row "&lt;user&gt; &lt;action&gt; &lt;name&gt;" in a save of its own; none for nobody. For a change
    /// written by <c>SaveChangesAndLog</c>, stage the row on the change's context instead, so a change a save hook
    /// refuses, or one that fails, leaves no row (AGENTS.md rule 5).
    /// </summary>
    public static async Task AddAudit<T>(this User? user, T entity, string? name, AuditAction action, IAuditService auditService, CancellationToken cancellationToken = default) where T : class
    {
        if (user != null)
        {
            await auditService.SaveAuditAsync(new SaveAuditParameters
            {
                Audit = new Audit.Models.Audit
                {
                    Description = Describe(user, entity, name, action)
                }
            }, cancellationToken);
        }
    }

    /// <summary>
    /// Stages the audit row of a change by <paramref name="user"/> (the text <see cref="AddAudit{T}"/> writes) on the
    /// change's own context, so the one <c>SaveChangesAndLog</c> that writes the change writes the row, or neither is
    /// written (AGENTS.md rule 5; ZA-801). None for nobody.
    /// </summary>
    internal static void StageAudit<T>(this User? user, T entity, string? name, AuditAction action,
        IZauberDbContext dbContext) where T : class
    {
        if (user != null)
        {
            dbContext.Audits.Add(new Audit.Models.Audit { Description = Describe(user, entity, name, action) });
        }
    }

    private static string Describe<T>(User user, T entity, string? name, AuditAction action) where T : class =>
        $"{user.Name} {ActionWording(action)} {name ?? entity.GetType().Name}";

    private static string ActionWording(AuditAction action)
    {
        return action switch
        {
            AuditAction.Create => "Created",
            AuditAction.Delete => "Deleted",
            AuditAction.Update => "Updated",
            AuditAction.Move => "Moved",
            AuditAction.RecycleBin => "Recycle Binned",
            AuditAction.Misc => "Misc action on",
            AuditAction.Copy => "Copied",
            AuditAction.Restore => "Restored",
            AuditAction.Unpublish => "Unpublished",
            _ => string.Empty
        };
    }

    public enum AuditAction
    {
        Create,
        Delete,
        Update,
        Move,
        RecycleBin,
        Misc,
        Copy,
        Restore,
        Unpublish
    }
}
