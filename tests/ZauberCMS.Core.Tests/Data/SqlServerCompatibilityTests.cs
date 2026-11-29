using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using ZauberCMS.Core.Data;
using ZauberCMS.Core.Settings;

namespace ZauberCMS.Core.Tests.Data;

/// <summary>
/// Roadmap D503: EF Core 11 generates SQL Server 2022 syntax (<c>LEAST</c>/<c>GREATEST</c>) at its default
/// compatibility level of 160. The SQL Server context stays on 150 unless configuration says otherwise, which is
/// what EF Core 10 generated, so a database on SQL Server 2019 or still at 150 keeps running.
/// </summary>
public class SqlServerCompatibilityTests
{
    [Fact]
    public void D503_the_default_level_does_not_emit_least()
    {
        using var context = Context(level: null);
        var sql = context.Contents.Select(c => Math.Min(c.SortOrder, 5)).ToQueryString();
        Assert.DoesNotContain("LEAST", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void D503_a_configured_level_of_160_emits_least()
    {
        using var context = Context(160);
        var sql = context.Contents.Select(c => Math.Min(c.SortOrder, 5)).ToQueryString();
        Assert.Contains("LEAST", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(150)]
    [InlineData(160)]
    public void D503_a_sql_server_level_in_range_is_accepted(int level) =>
        Assert.Null(ZauberSettingsValidator.SqlServerCompatibilityLevelFailure(level));

    [Theory]
    [InlineData(0)]
    [InlineData(171)]
    public void D503_a_sql_server_level_out_of_range_names_the_setting(int level)
    {
        var failure = ZauberSettingsValidator.SqlServerCompatibilityLevelFailure(level);
        Assert.NotNull(failure);
        Assert.StartsWith("Zauber:SqlServerCompatibilityLevel is", failure, StringComparison.Ordinal);
    }

    private static ZauberDbContext Context(int? level)
    {
        var values = new Dictionary<string, string?>
        {
            ["Zauber:ConnectionString"] = "Server=(localdb)\\MSSQLLocalDB;Database=zauber-compat;Trusted_Connection=True"
        };
        if (level is { } set)
        {
            values["Zauber:SqlServerCompatibilityLevel"] = set.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        var configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        return new ZauberDbContext(new DbContextOptionsBuilder<ZauberDbContext>().Options, configuration);
    }
}
