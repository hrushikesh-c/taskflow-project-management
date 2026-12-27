using System.ComponentModel.DataAnnotations;
using Taskflow.Api.Models;

namespace Taskflow.Api.DTOs.Projects;

public class CreateProjectRequest
{
    [Required(ErrorMessage = "Project name is required.")]
    [StringLength(Project.NameMaxLength, ErrorMessage = "Project name cannot exceed {1} characters.")]
    public string Name { get; set; } = string.Empty;

    [StringLength(Project.DescriptionMaxLength, ErrorMessage = "Project description cannot exceed {1} characters.")]
    public string Description { get; set; } = string.Empty;

    public ProjectStatus Status { get; set; } = ProjectStatus.Planning;
}
