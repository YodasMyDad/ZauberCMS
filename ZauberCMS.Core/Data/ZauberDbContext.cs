using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;

namespace ZauberCMS.Core.Data;

public class ZauberDbContext(DbContextOptions<ZauberDbContext> options, IConfiguration configuration)
    : ZauberDbContextBase(options, configuration), IZauberDbContext
{
    private readonly IConfiguration _configuration = configuration;

    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        var section = _configuration.GetSection("Zauber");
        var connectionString = section.GetValue<string>("ConnectionString");
        options.UseSqlServer(connectionString, builder =>
        {
            builder.MigrationsHistoryTable(tableName: "ZauberMigrations");
            builder.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery);
            // EF Core 11 defaults to compatibility level 160 (SQL Server 2022). 150 is what EF 10 generated, so a
            // database on SQL Server 2019, or still at 150, keeps running. Zauber:SqlServerCompatibilityLevel overrides
            // it (Roadmap D503).
            builder.UseCompatibilityLevel(section.GetValue("SqlServerCompatibilityLevel", 150));
        });
#if DEBUG
        options.EnableSensitiveDataLogging();
#endif
        options
            .ConfigureWarnings(warnings => warnings.Ignore(RelationalEventId.PendingModelChangesWarning));
        // Runs the IAfterEntityCommit hooks of a save inside a transaction when it commits (D62)
        options.AddInterceptors(AfterCommitHooks.Interceptor);
    }
}