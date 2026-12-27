using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Taskflow.Api.DTOs.Projects;
using Taskflow.Api.DTOs.Tasks;
using Taskflow.Api.Models;
using Taskflow.Api.Tests.Infrastructure;

namespace Taskflow.Api.Tests.Tasks;

public class ChangeTaskItemStatusTests : IntegrationTestBase
{
    [Test]
    public async Task ChangeStatus_WithValidStatus_SavesOnlyTheStatus()
    {
        ProjectResponse project = await Client.CreateProjectAsync();
        TaskItemResponse task = await Client.CreateTaskItemAsync(project.Id, "Write tests", dueDate: new DateOnly(2027, 1, 15));
        string url = $"/api/v1/projects/{project.Id}/tasks/{task.Id}";

        HttpResponseMessage response = await Client.PutRawJsonAsync($"{url}/status", """{"status":"InProgress"}""");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        TaskItemResponse returned = await response.ReadDataAsync<TaskItemResponse>();
        TaskItemResponse saved = await GetTaskItemAsync(url);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(returned.Status, Is.EqualTo(TaskItemStatus.InProgress));
            Assert.That(saved.Status, Is.EqualTo(TaskItemStatus.InProgress));
            Assert.That(saved.Title, Is.EqualTo(task.Title));
            Assert.That(saved.Description, Is.EqualTo(task.Description));
            Assert.That(saved.DueDate, Is.EqualTo(task.DueDate));
        }
    }

    [TestCase("{}")]
    [TestCase("""{"status":"Nope"}""")]
    public async Task ChangeStatus_WithInvalidStatus_ReturnsBadRequest(string json)
    {
        ProjectResponse project = await Client.CreateProjectAsync();
        TaskItemResponse task = await Client.CreateTaskItemAsync(project.Id);

        HttpResponseMessage response = await Client.PutRawJsonAsync($"/api/v1/projects/{project.Id}/tasks/{task.Id}/status", json);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task ChangeStatus_ForTaskInAnotherProject_ReturnsNotFound()
    {
        ProjectResponse project = await Client.CreateProjectAsync("Owner");
        ProjectResponse otherProject = await Client.CreateProjectAsync("Other");
        TaskItemResponse task = await Client.CreateTaskItemAsync(project.Id);

        HttpResponseMessage response = await Client.PutRawJsonAsync(
            $"/api/v1/projects/{otherProject.Id}/tasks/{task.Id}/status",
            """{"status":"Completed"}""");

        // The detail proves that the endpoint answered, because an unknown URL also returns 404
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        ProblemDetails? problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        TaskItemResponse saved = await GetTaskItemAsync($"/api/v1/projects/{project.Id}/tasks/{task.Id}");
        using (Assert.EnterMultipleScope())
        {
            Assert.That(problem!.Detail, Is.EqualTo("Task not found."));
            Assert.That(saved.Status, Is.EqualTo(task.Status));
        }
    }

    private async Task<TaskItemResponse> GetTaskItemAsync(string url)
    {
        HttpResponseMessage response = await Client.GetAsync(url);

        return await response.ReadDataAsync<TaskItemResponse>();
    }
}
