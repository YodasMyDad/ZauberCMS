using Microsoft.Data.SqlClient;

namespace ZauberCMS.Core.Tests.Infrastructure;

/// <summary>The test run's own databases: a SQL Server test database is made and removed without timing out (ZA-665).</summary>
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
}
