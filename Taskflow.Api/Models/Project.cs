namespace Taskflow.Api.Models;

public class Project
{
    public const int NameMaxLength = 100;

    public const int DescriptionMaxLength = 1000;

    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public ProjectStatus Status { get; set; } = ProjectStatus.Planning;

    public DateTime CreatedAtUtc { get; set; }

    public ICollection<TaskItem> TaskItems { get; set; } = new List<TaskItem>();
}
