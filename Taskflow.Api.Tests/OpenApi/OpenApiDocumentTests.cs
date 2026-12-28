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

    // The document is served only in Development, and the other tests run as "Testing"
    private async Task<JsonDocument> GetDocumentAsync()
    {
        using WebApplicationFactory<Program> developmentApi =
            Factory.WithWebHostBuilder(builder => builder.UseEnvironment("Development"));
        using HttpClient client = developmentApi.CreateClient();

        return JsonDocument.Parse(await client.GetStringAsync("/openapi/v1.json"));
    }
}
