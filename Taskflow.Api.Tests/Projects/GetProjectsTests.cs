using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Taskflow.Api.DTOs.Common;
using Taskflow.Api.DTOs.Projects;
using Taskflow.Api.Models;
using Taskflow.Api.Tests.Infrastructure;

namespace Taskflow.Api.Tests.Projects;

public class GetProjectsTests : IntegrationTestBase
{
    [Test]
    public async Task GetAll_WhenNoProjects_ReturnsEmptyPage()
    {
        HttpResponseMessage response = await Client.GetAsync("/api/v1/projects");
        Assert.That(response.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.OK));

        PagedResponse<ProjectResponse> page = await response.ReadDataAsync<PagedResponse<ProjectResponse>>();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(page.Items, Is.Empty);
            Assert.That(page.TotalRecords, Is.EqualTo(0));
            // Not a default value, so this fails if the body has a different shape
            Assert.That(page.PageNumber, Is.EqualTo(1));
        }
    }

    [Test]
    public async Task GetAll_FilteredByStatus_ReturnsOnlyMatching()
    {
        await Client.CreateProjectAsync("Active one", ProjectStatus.Active);
        ProjectResponse completed = await Client.CreateProjectAsync("Done one", ProjectStatus.Completed);

        HttpResponseMessage response = await Client.GetAsync("/api/v1/projects?status=completed");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        PagedResponse<ProjectResponse> page = await response.ReadDataAsync<PagedResponse<ProjectResponse>>();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(page.TotalRecords, Is.EqualTo(1));
            Assert.That(page.Items.Single().Id, Is.EqualTo(completed.Id));
        }
    }

    [TestCase("search=website", new[] { "Website redesign", "Mobile app" })]
    [TestCase("search=MOBILE", new[] { "Mobile app" })]
    [TestCase("search=%20website%20", new[] { "Website redesign", "Mobile app" })]
    [TestCase("search=zzz", new string[0])]
    [TestCase("search=website&status=Active", new[] { "Website redesign" })]
    // Characters with a special meaning in LIKE must match only themselves: %, _ and \
    [TestCase("search=%25", new[] { "100% done" })]
    [TestCase("search=_", new[] { "snake_case" })]
    [TestCase("search=%5C", new[] { "back\\slash" })]
    // A blank search is no filter
    [TestCase("search=", new[] { "Website redesign", "Mobile app", "100% done", "snake_case", "back\\slash" })]
    [TestCase("search=%20%20", new[] { "Website redesign", "Mobile app", "100% done", "snake_case", "back\\slash" })]
    public async Task GetAll_WithSearch_ReturnsOnlyMatches(string query, string[] expectedNames)
    {
        await Client.CreateProjectAsync("Website redesign", ProjectStatus.Active);
        await Client.CreateProjectAsync("Mobile app", description: "Works with the website");
        await Client.CreateProjectAsync("100% done", ProjectStatus.Active);
        await Client.CreateProjectAsync("snake_case");
        await Client.CreateProjectAsync("back\\slash");

        HttpResponseMessage response = await Client.GetAsync($"/api/v1/projects?{query}");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        PagedResponse<ProjectResponse> page = await response.ReadDataAsync<PagedResponse<ProjectResponse>>();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(page.Items.Select(project => project.Name), Is.EquivalentTo(expectedNames));
            Assert.That(page.TotalRecords, Is.EqualTo(expectedNames.Length));
        }
    }

    [Test]
    public async Task GetAll_WithSearchOverTheLimit_ReturnsBadRequest()
    {
        string search = new string('x', 101);

        HttpResponseMessage response = await Client.GetAsync($"/api/v1/projects?search={search}");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [TestCase("status=Foo", "Status")]
    [TestCase("sortBy=banana", "SortBy")]
    [TestCase("sortOrder=banana", "SortOrder")]
    // .NET's enum parsing accepts all of these, but the API accepts only a single name
    [TestCase("status=1", "Status")]
    [TestCase("status=Planning,Active", "Status")]
    [TestCase("sortBy=1", "SortBy")]
    [TestCase("sortOrder=1", "SortOrder")]
    public async Task GetAll_WithInvalidEnumValue_ReturnsBadRequest(string query, string expectedKey)
    {
        HttpResponseMessage response = await Client.GetAsync($"/api/v1/projects?{query}");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        ValidationProblemDetails? problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.That(problem!.Errors.Keys, Is.EqualTo(new[] { expectedKey }));
    }

    [TestCase("sortBy=name", new[] { "A", "B", "C" })]
    [TestCase("sortBy=name&sortOrder=desc", new[] { "C", "B", "A" })]
    [TestCase("sortBy=NAME&sortOrder=DESC", new[] { "C", "B", "A" })]
    [TestCase("", new[] { "B", "C", "A" })]
    [TestCase("sortOrder=desc", new[] { "A", "C", "B" })]
    public async Task GetAll_WithSorting_ReturnsProjectsInOrder(string query, string[] expectedNames)
    {
        // Neither ascending nor descending, so the default ID order can't pass a name test by accident
        await Client.CreateProjectAsync("B");
        await Client.CreateProjectAsync("C");
        await Client.CreateProjectAsync("A");

        HttpResponseMessage response = await Client.GetAsync($"/api/v1/projects?{query}");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        PagedResponse<ProjectResponse> page = await response.ReadDataAsync<PagedResponse<ProjectResponse>>();
        Assert.That(page.Items.Select(project => project.Name), Is.EqualTo(expectedNames));
    }

    [Test]
    public async Task GetAll_WithHugePageNumber_ReturnsBadRequest()
    {
        HttpResponseMessage response = await Client.GetAsync("/api/v1/projects?pageNumber=2147483647&pageSize=100");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        ValidationProblemDetails? problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.That(problem!.Errors.Keys, Is.EqualTo(new[] { "PageNumber" }));
    }

    [Test]
    public async Task GetAll_WithLargestAllowedPage_ReturnsEmptyPage()
    {
        HttpResponseMessage response = await Client.GetAsync("/api/v1/projects?pageNumber=1000000&pageSize=100");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        PagedResponse<ProjectResponse> page = await response.ReadDataAsync<PagedResponse<ProjectResponse>>();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(page.Items, Is.Empty);
            Assert.That(page.PageNumber, Is.EqualTo(1_000_000));
        }
    }
}
