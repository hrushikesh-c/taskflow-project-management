using System.Net.Http.Json;
using Npgsql;
using Taskflow.Api.Tests.Infrastructure;

namespace Taskflow.Api.Tests.Errors;

public class ClientDisconnectTests : IntegrationTestBase
{
    [TestCase("GET")]
    [TestCase("POST")]
    public async Task Request_WhenClientDisconnects_StopsTheQuery(string method)
    {
        // A lock on the table blocks the API's query, so there is time to disconnect while it runs
        await using NpgsqlConnection connection = new(DatabaseFixture.ConnectionString);
        await connection.OpenAsync();
        await using NpgsqlTransaction transaction = await connection.BeginTransactionAsync();
        await using NpgsqlCommand lockTable = new("LOCK TABLE \"Projects\" IN ACCESS EXCLUSIVE MODE", connection, transaction);
        await lockTable.ExecuteNonQueryAsync();

        using CancellationTokenSource client = new();
        using HttpRequestMessage request = new(new HttpMethod(method), "/api/v1/projects");
        if (method == "POST")
        {
            request.Content = JsonContent.Create(new { name = "Abandoned" });
        }

        Task<HttpResponseMessage> pendingRequest = Client.SendAsync(request, client.Token);
        bool started = await WaitForBlockedQueriesAsync(connection, expected: 1);

        await client.CancelAsync();
        bool stopped = await WaitForBlockedQueriesAsync(connection, expected: 0);

        // Release the lock before asserting, so a failure can't leave the request blocked
        await transaction.RollbackAsync();
        Assert.CatchAsync<OperationCanceledException>(async () => await pendingRequest);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(started, Is.True, "Arrange: the query never reached the lock.");
            Assert.That(stopped, Is.True, "The query was still running after the client disconnected.");
        }
    }

    // Checks for up to 5 seconds, because starting and cancelling a query both take a moment
    private static async Task<bool> WaitForBlockedQueriesAsync(NpgsqlConnection connection, long expected)
    {
        await using NpgsqlCommand countBlocked = new("SELECT count(*) FROM pg_locks WHERE NOT granted", connection);

        for (int attempt = 0; attempt < 50; attempt++)
        {
            if ((long)(await countBlocked.ExecuteScalarAsync())! == expected)
                return true;

            await Task.Delay(100);
        }

        return false;
    }
}
