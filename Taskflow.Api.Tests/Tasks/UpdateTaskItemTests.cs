using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Taskflow.Api.DTOs.Projects;
using Taskflow.Api.DTOs.Tasks;
using Taskflow.Api.Models;
using Taskflow.Api.Tests.Infrastructure;

namespace Taskflow.Api.Tests.Tasks;

public class UpdateTaskItemTests : IntegrationTestBase
{
    [Test]
    public async Task Update_WithoutStatus_KeepsTheStatus()
    {
        ProjectResponse project = await Client.CreateProjectAsync();
        // Not Pending, the default, so the test fails if the update resets the status
        TaskItemResponse task = await Client.CreateTaskItemAsync(project.Id, status: TaskItemStatus.InProgress);
        string url = $"/api/v1/projects/{project.Id}/tasks/{task.Id}";

        HttpResponseMessage response = await Client.PutRawJsonAsync(url, """{"title":"Renamed","description":"A renamed task."}""");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        TaskItemResponse saved = await GetTaskItemAsync(url);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(saved.Title, Is.EqualTo("Renamed"));
            Assert.That(saved.Status, Is.EqualTo(TaskItemStatus.InProgress));
        }
    }

    [Test]
    public async Task Update_WithStatus_ReturnsBadRequest()
    {
        ProjectResponse project = await Client.CreateProjectAsync();
        TaskItemResponse task = await Client.CreateTaskItemAsync(project.Id);
        string url = $"/api/v1/projects/{project.Id}/tasks/{task.Id}";

        HttpResponseMessage response = await Client.PutRawJsonAsync(
            url,
            """{"title":"Renamed","description":"A renamed task.","status":"Completed"}""");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        ValidationProblemDetails? problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        TaskItemResponse saved = await GetTaskItemAsync(url);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(problem!.Errors.Keys, Is.EqualTo(new[] { "$.status" }));
            Assert.That(saved.Title, Is.EqualTo(task.Title));
            Assert.That(saved.Status, Is.EqualTo(task.Status));
        }
    }

    [Test]
    public async Task Update_WithPlainDueDate_StoresTheSameDay()
    {
        ProjectResponse project = await Client.CreateProjectAsync();
        TaskItemResponse task = await Client.CreateTaskItemAsync(project.Id);
        string url = $"/api/v1/projects/{project.Id}/tasks/{task.Id}";

        HttpResponseMessage response = await Client.PutRawJsonAsync(
            url,
            """{"title":"Task","description":"A test task.","dueDate":"2026-12-15"}""");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        string body = await Client.GetStringAsync(url);
        Assert.That(body, Does.Contain("\"dueDate\":\"2026-12-15\""));
    }

    private async Task<TaskItemResponse> GetTaskItemAsync(string url)
    {
        HttpResponseMessage response = await Client.GetAsync(url);

        return await response.ReadDataAsync<TaskItemResponse>();
    }
}
