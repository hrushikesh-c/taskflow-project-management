using System.ComponentModel.DataAnnotations;
using Taskflow.Api.DTOs.Common;
using Taskflow.Api.Models;

namespace Taskflow.Api.DTOs.Projects;

public class ProjectQueryParameters : PaginationParameters
{
    public ProjectStatus? Status { get; set; }

    public ProjectSortBy? SortBy { get; set; }

    public SortOrder SortOrder { get; set; } = SortOrder.Asc;

    [StringLength(100, ErrorMessage = "Search cannot exceed {1} characters.")]
    public string? Search { get; set; }
}
