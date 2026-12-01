using System.Runtime.ExceptionServices;
using Microsoft.Data.SqlClient;

namespace ZauberCMS.Core.Tests.Infrastructure;

/// <summary>
/// The test run's own databases: a SQL Server test database is made and removed without timing out (ZA-665), and a
/// test site that fails to start leaves none behind (ZA-714).
/// </summary>
public class TestContainersTests
{
    [Fact]
    public void ZA665_creating_and_dropping_a_sql_server_test_database_waits_longer_than_the_default_timeout()
    {
        using var connection = new SqlConnection("Server=localhost;Integrated Security=true;TrustServerCertificate=true");
        using var plain = connection.CreateCommand();
        using var admin = TestContainers.SqlServerAdminCommand(connection, "SELECT 1");

        Assert.Equal(30, plain.CommandTimeout); // ADO.NET's default, which CREATE DATABASE went over
        Assert.Equal((int)TestContainers.SqlServerAdminTimeout.TotalSeconds, admin.CommandTimeout);
        Assert.True(admin.CommandTimeout >= 120, "A test database's create and drop wait minutes, not seconds");
    }

    [Fact]
    public void ZA700_a_sql_server_test_site_s_commands_wait_as_long_as_the_create()
    {
        // The migrations run on the new database straight after its create, and timed out at 30 seconds under load
        var connectionString = TestContainers.SqlServerTestConnectionString(
            "Server=localhost;Integrated Security=true;TrustServerCertificate=true", "zauber_test_x");
        using var connection = new SqlConnection(connectionString);
        using var command = connection.CreateCommand();

        Assert.Equal("zauber_test_x", connection.Database);
        Assert.Equal((int)TestContainers.SqlServerAdminTimeout.TotalSeconds, command.CommandTimeout);
    }

    [Fact]
    public async Task ZA665_a_sql_server_test_database_is_created_and_dropped()
    {
        // Skipped unless ZAUBER_TEST_SQLSERVER names a server (Docs/Standards.md §9)
        var connectionString = await TestContainers.CreateSqlServerDatabaseAsync();
        var databaseName = new SqlConnectionStringBuilder(connectionString).InitialCatalog;
        try
        {
            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync(TestContext.Current.CancellationToken);
            await using var command = new SqlCommand("SELECT DB_NAME()", connection);
            Assert.Equal(databaseName, await command.ExecuteScalarAsync(TestContext.Current.CancellationToken));
        }
        finally
        {
            await TestContainers.DropSqlServerDatabaseAsync(connectionString);
        }

        var master = new SqlConnectionStringBuilder(connectionString) { InitialCatalog = "master" }.ConnectionString;
        await using var check = new SqlConnection(master);
        await check.OpenAsync(TestContext.Current.CancellationToken);
        await using var exists = new SqlCommand("SELECT DB_ID(@name)", check);
        exists.Parameters.AddWithValue("@name", databaseName);
        Assert.Equal(DBNull.Value, await exists.ExecuteScalarAsync(TestContext.Current.CancellationToken));
    }

    // ZA-714: a test site whose start failed after its database was made (eight SQL Server migrations timing out under
    // load, ZA-700) left those databases on the server: the test never got a site to dispose
    [Theory]
    [InlineData(TestSite.PostgreSqlProvider)]
    [InlineData(TestSite.SqlServerProvider)]
    public async Task ZA714_a_test_site_that_fails_to_start_drops_its_database(string provider)
    {
        string? created = null;
        var failure = await Record.ExceptionAsync(() => TestSite.CreateAsync(
            new Dictionary<string, string?> { ["Zauber:ConnectionString"] = "NotAConnectionKeyword=1" }, provider,
            createUser: true, databaseCreated: connectionString => created = connectionString));
        if (created == null)
        {
            // No database was made: the provider is not here (the skip) or the start failed before it
            ExceptionDispatchInfo.Throw(failure ?? new InvalidOperationException("The site started with a broken connection string"));
        }

        Assert.NotNull(failure);
        var exists = provider == TestSite.PostgreSqlProvider
            ? await TestContainers.PostgreSqlDatabaseExistsAsync(created)
            : await TestContainers.SqlServerDatabaseExistsAsync(created);
        Assert.False(exists, $"{provider}: the failed site's database is still there");
    }
}
