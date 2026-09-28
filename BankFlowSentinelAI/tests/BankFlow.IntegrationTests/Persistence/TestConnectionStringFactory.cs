using Microsoft.Data.SqlClient;

namespace BankFlow.IntegrationTests.Persistence;

internal static class TestConnectionStringFactory
{
    public static string CreateUnique()
    {
        var baseConnection = Environment.GetEnvironmentVariable("BANKFLOW_TEST_SERVER")
            ?? @"Server=localhost\SQLEXPRESS;Trusted_Connection=True;TrustServerCertificate=True;";

        var builder = new SqlConnectionStringBuilder(baseConnection)
        {
            InitialCatalog = $"BankFlowSentinel_Test_{Guid.NewGuid():N}"
        };

        return builder.ConnectionString;
    }
}