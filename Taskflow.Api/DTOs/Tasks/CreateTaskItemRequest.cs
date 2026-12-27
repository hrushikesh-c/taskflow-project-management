using System.ComponentModel.DataAnnotations;
using Taskflow.Api.Models;

namespace Taskflow.Api.DTOs.Tasks;

public class CreateTaskItemRequest
{
    [Required]
    [StringLength(TaskItem.TitleMaxLength, MinimumLength = 3)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [StringLength(TaskItem.DescriptionMaxLength, MinimumLength = 5)]
    public string Description { get; set; } = string.Empty;

    public TaskItemStatus Status { get; set; } = TaskItemStatus.Pending;

    public DateOnly? DueDate { get; set; }
}
