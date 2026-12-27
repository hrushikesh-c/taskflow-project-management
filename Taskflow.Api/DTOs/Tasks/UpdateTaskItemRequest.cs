using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Taskflow.Api.Models;

namespace Taskflow.Api.DTOs.Tasks;

// The status has its own endpoint. Unknown properties are rejected, so a client that still sends
// a status here gets a 400 instead of a 200 that changed nothing.
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public class UpdateTaskItemRequest
{
    [Required]
    [StringLength(TaskItem.TitleMaxLength, MinimumLength = 3)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [StringLength(TaskItem.DescriptionMaxLength, MinimumLength = 5)]
    public string Description { get; set; } = string.Empty;

    public DateOnly? DueDate { get; set; }
}
