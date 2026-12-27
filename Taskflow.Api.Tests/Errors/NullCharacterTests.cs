using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Taskflow.Api.DTOs.Projects;
using Taskflow.Api.Tests.Infrastructure;

namespace Taskflow.Api.Tests.Errors;

// PostgreSQL can't store the null character, so the API must reject it before it reaches the database.
// The bodies are raw strings, so \u0000 is sent as a JSON escape and not as a real null character.
public class NullCharacterTests : IntegrationTestBase
{
    [TestCase("""{"name":"a\u0000b"}""", "Name")]
    [TestCase("""{"name":"Valid name","description":"a\u0000b"}""", "Description")]
    public async Task CreateProject_WithNullCharacter_ReturnsBadRequest(string json, string expectedKey)
    {
        HttpResponseMessage response = await Client.PostRawJsonAsync("/api/v1/projects", json);

        await AssertRejectedAsync(response, expectedKey);
    }

    [Test]
    public async Task UpdateProject_WithNullCharacter_ReturnsBadRequest()
    {
        ProjectResponse project = await Client.CreateProjectAsync();

        HttpResponseMessage response = await Client.PutRawJsonAsync(
            $"/api/v1/projects/{project.Id}",
            """{"name":"a\u0000b","description":"Valid","status":"Active"}""");

        await AssertRejectedAsync(response, "Name");
    }

    [Test]
    public async Task CreateTaskItem_WithNullCharacter_ReturnsBadRequest()
    {
        ProjectResponse project = await Client.CreateProjectAsync();

        HttpResponseMessage response = await Client.PostRawJsonAsync(
            $"/api/v1/projects/{project.Id}/tasks",
            """{"title":"a\u0000bc","description":"Valid description"}""");

        await AssertRejectedAsync(response, "Title");
    }

    [Test]
    public async Task SearchProjects_WithNullCharacter_ReturnsBadRequest()
    {
        HttpResponseMessage response = await Client.GetAsync("/api/v1/projects?search=a%00b");

        await AssertRejectedAsync(response, "Search");
    }

    private static async Task AssertRejectedAsync(HttpResponseMessage response, string expectedKey)
    {
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));

        ValidationProblemDetails? problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(problem!.Errors.Keys, Is.EqualTo(new[] { expectedKey }));
            Assert.That(problem.Errors[expectedKey], Is.EqualTo(new[] { $"{expectedKey} cannot contain null characters." }));
        }
    }
}
