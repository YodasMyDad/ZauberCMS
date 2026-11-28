using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace ZauberCMS.Core.Data;

/// <summary>A value longer than its column can hold (ZA-361).</summary>
/// <param name="EntityType">The entity the value belongs to.</param>
/// <param name="Property">The entity's property (also the field a form shows the message under, D230).</param>
/// <param name="Length">The value's length as it would be written (a JSON column: its JSON).</param>
/// <param name="MaxLength">The most the column takes.</param>
internal sealed record ColumnTooLong(Type EntityType, string Property, int Length, int MaxLength)
{
    /// <summary>The row (tracked entity) the value belongs to, when it was found in the change tracker.</summary>
    public object? Entity { get; init; }

    /// <summary>The row's name, when its entity has one (a page's, a media item's, a type's).</summary>
    public string? ItemName { get; init; }

    /// <summary>The field as a message names it: the entity and the property, as an export file names them.</summary>
    public string Field => $"{EntityType.Name}.{Property}";
}

/// <summary>
/// The model's column lengths, checked before a write (ZA-361). SQL Server and PostgreSQL refuse a value longer than
/// its column with a database error, and SQLite stores it, so a save is refused on all three, before anything is
/// written, with a message that names the field. A length is counted in UTF-16 code units, as SQL Server's
/// <c>nvarchar</c> counts it (PostgreSQL's <c>varchar</c> counts characters, so it never holds fewer); a JSON column
/// (<c>ToJsonConversion</c>) is measured as the JSON it writes. A column with an index of its own holds less than its
/// length where the index cannot take the whole value: on SQL Server at most 850 (an index key is at most 1,700
/// bytes), on PostgreSQL at most 2,688 bytes of UTF-8 (a B-tree entry is at most 2,704 bytes with its header; seen:
/// 1,000 Chinese characters are refused there). A length over 4,000 is no limit on SQL Server: EF makes such a column
/// <c>nvarchar(max)</c> there (<c>ContentVersion.Snapshot</c>, 5,000, is one).
/// </summary>
internal static class ColumnLengths
{
    /// <summary>SQL Server's limit for a nonclustered index key (1,700 bytes), in <c>nvarchar</c> code units.</summary>
    internal const int SqlServerIndexKeyLength = 850;

    /// <summary>
    /// PostgreSQL's B-tree entry limit (2,704 bytes) less the entry's header and the value's length word, in bytes of
    /// UTF-8: a value PostgreSQL could compress may be longer, but this one always fits.
    /// </summary>
    internal const int PostgreSqlIndexKeyBytes = 2688;

    /// <summary>The longest <c>nvarchar(n)</c>: EF makes a longer column <c>nvarchar(max)</c> on SQL Server.</summary>
    private const int SqlServerLongestNvarchar = 4000;

    private enum Provider
    {
        Other,
        SqlServer,
        PostgreSql
    }

    /// <summary>
    /// The first value the change tracker's pending changes would write that its column cannot hold: any column of a
    /// row being added, the changed columns of a row being modified (an older value left as it is is not written).
    /// </summary>
    public static ColumnTooLong? FindInChanges(DbContext dbContext)
    {
        var provider = ProviderOf(dbContext);
        foreach (var entry in dbContext.ChangeTracker.Entries())
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified))
            {
                continue;
            }

            foreach (var property in entry.Properties)
            {
                if ((entry.State == EntityState.Added || property.IsModified) &&
                    TooLong(entry.Metadata, property.Metadata, property.CurrentValue, provider) is { } tooLong)
                {
                    return tooLong with
                    {
                        Entity = entry.Entity,
                        ItemName = entry.Metadata.FindProperty("Name") is { ClrType: var type } name && type == typeof(string)
                            ? entry.Property(name.Name).CurrentValue as string
                            : null
                    };
                }
            }
        }

        return null;
    }

    /// <summary>
    /// The first value of <paramref name="entity"/>, not yet tracked, that its column cannot hold: an import checks a
    /// whole package this way before it writes any of it.
    /// </summary>
    public static ColumnTooLong? Find(DbContext dbContext, object entity)
    {
        var entityType = dbContext.Model.FindEntityType(entity.GetType());
        if (entityType == null)
        {
            return null;
        }

        var provider = ProviderOf(dbContext);
        foreach (var property in entityType.GetProperties())
        {
            if (property.PropertyInfo != null &&
                TooLong(entityType, property, property.PropertyInfo.GetValue(entity), provider) is { } tooLong)
            {
                return tooLong;
            }
        }

        return null;
    }

    private static Provider ProviderOf(DbContext dbContext) =>
        dbContext.Database.IsSqlServer() ? Provider.SqlServer
        : dbContext.Database.IsNpgsql() ? Provider.PostgreSql
        : Provider.Other;

    private static ColumnTooLong? TooLong(IReadOnlyEntityType entityType, IReadOnlyProperty property, object? value,
        Provider provider)
    {
        if (value == null || property.GetMaxLength() is not { } maxLength ||
            (property.GetValueConverter() is { } converter ? converter.ConvertToProvider(value) : value) is not string text)
        {
            return null;
        }

        if (provider == Provider.SqlServer && maxLength > SqlServerLongestNvarchar)
        {
            return null;
        }

        if (provider != Provider.Other && property.GetContainingIndexes().Any(index => index.Properties.Count == 1))
        {
            maxLength = Math.Min(maxLength, provider == Provider.SqlServer
                ? SqlServerIndexKeyLength
                : CodeUnitsThatFit(text, PostgreSqlIndexKeyBytes));
        }

        return text.Length > maxLength
            ? new ColumnTooLong(entityType.ClrType, property.Name, text.Length, maxLength)
            : null;
    }

    /// <summary>How much of <paramref name="text"/> (in UTF-16 code units, whole characters) fits in the bytes.</summary>
    private static int CodeUnitsThatFit(string text, int utf8Bytes)
    {
        if (Encoding.UTF8.GetByteCount(text) <= utf8Bytes)
        {
            return text.Length;
        }

        var bytes = 0;
        var units = 0;
        foreach (var rune in text.EnumerateRunes())
        {
            bytes += rune.Utf8SequenceLength;
            if (bytes > utf8Bytes)
            {
                break;
            }

            units += rune.Utf16SequenceLength;
        }

        return units;
    }
}
