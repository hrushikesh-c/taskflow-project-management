using Microsoft.EntityFrameworkCore;
using Npgsql;
using Taskflow.Api.Data;
using Taskflow.Api.Models;
using Taskflow.Api.Tests.Infrastructure;

namespace Taskflow.Api.Tests.Database;

// These tests save through the DbContext because the API would reject the values first.
public class DatabaseLimitsTests : IntegrationTestBase
{
    [TestCase(101, 10)]
    [TestCase(10, 1001)]
    public async Task Project_WithTextOverTheLimit_IsRejected(int nameLength, int descriptionLength)
    {
        Project project = CreateProject(nameLength, descriptionLength);

        await AssertRejectedAsync(project, PostgresErrorCodes.StringDataRightTruncation);
    }

    [TestCase(101, 10)]
    [TestCase(10, 1001)]
    public async Task TaskItem_WithTextOverTheLimit_IsRejected(int titleLength, int descriptionLength)
    {
        TaskItem taskItem = CreateTaskItem(titleLength, descriptionLength);

        await AssertRejectedAsync(taskItem, PostgresErrorCodes.StringDataRightTruncation);
    }

    [Test]
    public async Task Project_WithUnknownStatus_IsRejected()
    {
        Project project = CreateProject();
        project.Status = (ProjectStatus)999;

        await AssertRejectedAsync(project, PostgresErrorCodes.CheckViolation);
    }

    [Test]
    public async Task TaskItem_WithUnknownStatus_IsRejected()
    {
        TaskItem taskItem = CreateTaskItem();
        taskItem.Status = (TaskItemStatus)999;

        await AssertRejectedAsync(taskItem, PostgresErrorCodes.CheckViolation);
    }

    [Test]
    public async Task TextAtTheLimit_IsSaved()
    {
        TaskItem taskItem = CreateTaskItem(titleLength: 100, descriptionLength: 1000);
        taskItem.Project = CreateProject(nameLength: 100, descriptionLength: 1000);

        await using TaskflowDbContext context = DatabaseFixture.CreateDbContext();
        context.Add(taskItem);

        Assert.That(await context.SaveChangesAsync(), Is.EqualTo(2));
    }

    // Checks the error code too, so a save that fails for another reason doesn't pass.
    private static async Task AssertRejectedAsync(object entity, string expectedSqlState)
    {
        await using TaskflowDbContext context = DatabaseFixture.CreateDbContext();
        context.Add(entity);

        DbUpdateException? exception = Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
        Assert.That((exception?.InnerException as PostgresException)?.SqlState, Is.EqualTo(expectedSqlState));
    }

    private static Project CreateProject(int nameLength = 10, int descriptionLength = 10) => new()
    {
        Name = new string('x', nameLength),
        Description = new string('x', descriptionLength),
        CreatedAtUtc = DateTime.UtcNow
    };

    private static TaskItem CreateTaskItem(int titleLength = 10, int descriptionLength = 10) => new()
    {
        Title = new string('x', titleLength),
        Description = new string('x', descriptionLength),
        Project = CreateProject()
    };
}
