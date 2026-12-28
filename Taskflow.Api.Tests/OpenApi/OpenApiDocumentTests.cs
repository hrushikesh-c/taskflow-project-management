using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Taskflow.Api.Tests.Infrastructure;

namespace Taskflow.Api.Tests.OpenApi;

public class OpenApiDocumentTests : IntegrationTestBase
{
    [TestCase("ProjectSortBy", new[] { "Name", "Status", "CreatedAtUtc" })]
    [TestCase("TaskItemSortBy", new[] { "Title", "DueDate" })]
    [TestCase("SortOrder", new[] { "Asc", "Desc" })]
    [TestCase("TaskItemStatus", new[] { "Pending", "InProgress", "Completed", "Cancelled" })]
    public async Task Document_ListsEnumNames(string schemaName, string[] expectedNames)
    {
        using JsonDocument document = await GetDocumentAsync();

        JsonElement schema = document.RootElement.GetProperty("components").GetProperty("schemas").GetProperty(schemaName);

        Assert.That(schema.TryGetProperty("enum", out JsonElement values), Is.True, $"Not described as a list of names: {schema}");
        // An optional parameter can add null to the list
        string?[] names = values.EnumerateArray()
            .Where(value => value.ValueKind != JsonValueKind.Null)
            .Select(value => value.GetString())
            .ToArray();
        Assert.That(names, Is.EqualTo(expectedNames));
    }

    [Test]
    public async Task Document_DescribesPageNumberAsAnInteger()
    {
        using JsonDocument document = await GetDocumentAsync();

        JsonElement pageNumber = document.RootElement
            .GetProperty("paths").GetProperty("/api/v1/projects").GetProperty("get").GetProperty("parameters")
            .EnumerateArray()
            .Single(parameter => parameter.GetProperty("name").GetString() == "PageNumber");

        // Raw text, because the type can also be a list, such as ["integer","string"]
        Assert.That(pageNumber.GetProperty("schema").GetProperty("type").GetRawText(), Is.EqualTo("\"integer\""));
    }

    // A new endpoint has to be added here, so its response codes can't be forgotten
    [Test]
    public async Task Document_ListsTheRealResponseCodes()
    {
        string[] expected =
        [
            "GET /api/v1/projects: 200, 400",
            "POST /api/v1/projects: 201, 400",
            "GET /api/v1/projects/{id}: 200, 404",
            "PUT /api/v1/projects/{id}: 200, 400, 404",
            "DELETE /api/v1/projects/{id}: 204, 404",
            "GET /api/v1/projects/{projectId}/tasks: 200, 400, 404",
            "POST /api/v1/projects/{projectId}/tasks: 201, 400, 404",
            "GET /api/v1/projects/{projectId}/tasks/{taskItemId}: 200, 404",
            "PUT /api/v1/projects/{projectId}/tasks/{taskItemId}: 200, 400, 404",
            "PUT /api/v1/projects/{projectId}/tasks/{taskItemId}/status: 200, 400, 404",
            "DELETE /api/v1/projects/{projectId}/tasks/{taskItemId}: 204, 404"
        ];

        using JsonDocument document = await GetDocumentAsync();

        string[] actual = GetEndpoints(document)
            .Select(endpoint => $"{endpoint.Name}: {string.Join(", ", GetResponseCodes(endpoint.Operation))}")
            .ToArray();
        Assert.That(actual, Is.EquivalentTo(expected));
    }

    [Test]
    public async Task Document_HasASummaryForEveryEndpoint()
    {
        using JsonDocument document = await GetDocumentAsync();

        string[] withoutSummary = GetEndpoints(document)
            .Where(endpoint => !endpoint.Operation.TryGetProperty("summary", out JsonElement summary)
                || string.IsNullOrWhiteSpace(summary.GetString()))
            .Select(endpoint => endpoint.Name)
            .ToArray();
        Assert.That(withoutSummary, Is.Empty);
    }

    // One item per method and path, named like "GET /api/v1/projects"
    private static IEnumerable<(string Name, JsonElement Operation)> GetEndpoints(JsonDocument document) =>
        from path in document.RootElement.GetProperty("paths").EnumerateObject()
        from operation in path.Value.EnumerateObject()
        select ($"{operation.Name.ToUpperInvariant()} {path.Name}", operation.Value);

    private static IEnumerable<string> GetResponseCodes(JsonElement operation) =>
        operation.GetProperty("responses").EnumerateObject().Select(response => response.Name).Order();

    // The document is served only in Development, and the other tests run as "Testing"
    private async Task<JsonDocument> GetDocumentAsync()
    {
        using WebApplicationFactory<Program> developmentApi =
            Factory.WithWebHostBuilder(builder => builder.UseEnvironment("Development"));
        using HttpClient client = developmentApi.CreateClient();

        return JsonDocument.Parse(await client.GetStringAsync("/openapi/v1.json"));
    }
}
