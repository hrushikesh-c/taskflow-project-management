using System.ComponentModel.DataAnnotations;
using Taskflow.Api.DTOs.Common;
using Taskflow.Api.Models;

namespace Taskflow.Api.DTOs.Tasks;

public class TaskItemQueryParameters : PaginationParameters
{
    public TaskItemStatus? Status { get; set; }

    [StringLength(100, ErrorMessage = "Search cannot exceed {1} characters.")]
    public string? Search { get; set; }
}
