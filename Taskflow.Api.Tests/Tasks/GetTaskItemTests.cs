using System.Net;
using Taskflow.Api.DTOs.Common;
using Taskflow.Api.DTOs.Projects;
using Taskflow.Api.DTOs.Tasks;
using Taskflow.Api.Models;
using Taskflow.Api.Tests.Infrastructure;

namespace Taskflow.Api.Tests.Tasks;

public class GetTaskItemTests : IntegrationTestBase
{
    [Test]
    public async Task GetAll_SecondPage_ReturnsRemainingTasksInOrder()
    {
        ProjectResponse project = await Client.CreateProjectAsync();
        await Client.CreateTaskItemAsync(project.Id, "First");
        await Client.CreateTaskItemAsync(project.Id, "Second");
        TaskItemResponse third = await Client.CreateTaskItemAsync(project.Id, "Third");

        HttpResponseMessage response = await Client.GetAsync($"/api/v1/projects/{project.Id}/tasks?pageNumber=2&pageSize=2");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        PagedResponse<TaskItemResponse> page = await response.ReadDataAsync<PagedResponse<TaskItemResponse>>();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(page.Items.Select(task => task.Id), Is.EqualTo(new[] { third.Id }));
            Assert.That(page.TotalRecords, Is.EqualTo(3));
            Assert.That(page.TotalPages, Is.EqualTo(2));
        }
    }

    [Test]
    public async Task GetAll_ReturnsOnlyTasksOfThatProject()
    {
        ProjectResponse project = await Client.CreateProjectAsync("Requested");
        ProjectResponse otherProject = await Client.CreateProjectAsync("Other");
        TaskItemResponse task = await Client.CreateTaskItemAsync(project.Id);
        await Client.CreateTaskItemAsync(otherProject.Id);

        HttpResponseMessage response = await Client.GetAsync($"/api/v1/projects/{project.Id}/tasks");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        PagedResponse<TaskItemResponse> page = await response.ReadDataAsync<PagedResponse<TaskItemResponse>>();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(page.Items.Select(item => item.Id), Is.EqualTo(new[] { task.Id }));
            Assert.That(page.TotalRecords, Is.EqualTo(1));
        }
    }

    [TestCase("search=HOME", new[] { "Design home page", "Write home page text" })]
    [TestCase("search=%25", new[] { "100% test coverage" })]
    [TestCase("search=zzz", new string[0])]
    [TestCase("status=Pending", new[] { "Write home page text", "100% test coverage" })]
    [TestCase("search=home&status=Pending", new[] { "Write home page text" })]
    [TestCase("search=", new[] { "Design home page", "Write home page text", "100% test coverage" })]
    public async Task GetAll_WithFilters_ReturnsOnlyMatches(string query, string[] expectedTitles)
    {
        ProjectResponse project = await Client.CreateProjectAsync("Requested");
        await Client.CreateTaskItemAsync(project.Id, "Design home page", TaskItemStatus.InProgress);
        await Client.CreateTaskItemAsync(project.Id, "Write home page text");
        await Client.CreateTaskItemAsync(project.Id, "100% test coverage");

        // Matches most of the filters, but must never appear because it belongs to another project
        ProjectResponse otherProject = await Client.CreateProjectAsync("Other");
        await Client.CreateTaskItemAsync(otherProject.Id, "Home page");

        HttpResponseMessage response = await Client.GetAsync($"/api/v1/projects/{project.Id}/tasks?{query}");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        PagedResponse<TaskItemResponse> page = await response.ReadDataAsync<PagedResponse<TaskItemResponse>>();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(page.Items.Select(task => task.Title), Is.EquivalentTo(expectedTitles));
            Assert.That(page.TotalRecords, Is.EqualTo(expectedTitles.Length));
        }
    }

    [TestCase("", new[] { "Task B", "Task C", "Task A", "Task D" })]
    [TestCase("sortOrder=desc", new[] { "Task D", "Task A", "Task C", "Task B" })]
    [TestCase("sortBy=title", new[] { "Task A", "Task B", "Task C", "Task D" })]
    [TestCase("sortBy=title&sortOrder=desc", new[] { "Task D", "Task C", "Task B", "Task A" })]
    // C has no due date, so it comes last both ways. B and D share one, so the older task comes first.
    [TestCase("sortBy=dueDate", new[] { "Task A", "Task B", "Task D", "Task C" })]
    [TestCase("sortBy=dueDate&sortOrder=desc", new[] { "Task B", "Task D", "Task A", "Task C" })]
    public async Task GetAll_WithSorting_ReturnsTasksInOrder(string query, string[] expectedTitles)
    {
        ProjectResponse project = await Client.CreateProjectAsync();
        await Client.CreateTaskItemAsync(project.Id, "Task B", dueDate: new DateOnly(2027, 2, 1));
        await Client.CreateTaskItemAsync(project.Id, "Task C");
        await Client.CreateTaskItemAsync(project.Id, "Task A", dueDate: new DateOnly(2027, 1, 1));
        await Client.CreateTaskItemAsync(project.Id, "Task D", dueDate: new DateOnly(2027, 2, 1));

        HttpResponseMessage response = await Client.GetAsync($"/api/v1/projects/{project.Id}/tasks?{query}");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        PagedResponse<TaskItemResponse> page = await response.ReadDataAsync<PagedResponse<TaskItemResponse>>();
        Assert.That(page.Items.Select(task => task.Title), Is.EqualTo(expectedTitles));
    }

    [TestCase("status=Foo")]
    [TestCase("status=1")]
    [TestCase("sortBy=status")]
    [TestCase("sortOrder=banana")]
    public async Task GetAll_WithUnknownValue_ReturnsBadRequest(string query)
    {
        ProjectResponse project = await Client.CreateProjectAsync();

        HttpResponseMessage response = await Client.GetAsync($"/api/v1/projects/{project.Id}/tasks?{query}");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task GetAll_WithSearchOverTheLimit_ReturnsBadRequest()
    {
        ProjectResponse project = await Client.CreateProjectAsync();
        string search = new string('x', 101);

        HttpResponseMessage response = await Client.GetAsync($"/api/v1/projects/{project.Id}/tasks?search={search}");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }
}
