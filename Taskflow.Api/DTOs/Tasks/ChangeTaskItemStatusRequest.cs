using System.ComponentModel.DataAnnotations;
using Taskflow.Api.Models;

namespace Taskflow.Api.DTOs.Tasks;

public class ChangeTaskItemStatusRequest
{
    // Nullable, so a missing status is a 400 instead of becoming the first enum value
    [Required]
    public TaskItemStatus? Status { get; set; }
}
