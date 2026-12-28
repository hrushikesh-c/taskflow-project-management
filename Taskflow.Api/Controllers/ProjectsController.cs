using Microsoft.AspNetCore.Mvc;
using Taskflow.Api.DTOs.Common;
using Taskflow.Api.DTOs.Projects;
using Taskflow.Api.Models;
using Taskflow.Api.Services.Interfaces;

namespace Taskflow.Api.Controllers;

[ApiController]
[Route("api/v1/projects")]
public class ProjectsController : ControllerBase
{
    private readonly IProjectService _projectService;

    public ProjectsController(IProjectService projectService)
    {
        _projectService = projectService;
    }

    private static ProjectResponse MapToResponse(Project project)
    {
        return new ProjectResponse
        {
            Id = project.Id,
            Name = project.Name,
            Description = project.Description,
            Status = project.Status,
            CreatedAtUtc = project.CreatedAtUtc
        };
    }

    [HttpPost]
    [EndpointSummary("Create a project")]
    [ProducesResponseType<ProjectResponse>(StatusCodes.Status201Created, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult<ProjectResponse>> Create([FromBody] CreateProjectRequest request, CancellationToken cancellationToken)
    {
        var project = new Project
        {
            Name = request.Name,
            Description = request.Description,
            Status = request.Status
        };

        var createdProject = await _projectService.CreateAsync(project, cancellationToken);

        var response = MapToResponse(createdProject);

        return CreatedAtAction(
            nameof(GetById),
            new { id = response.Id },
            response);
    }

    [HttpGet]
    [EndpointSummary("List projects (search, filter, sort, page)")]
    [ProducesResponseType<PagedResponse<ProjectResponse>>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult<PagedResponse<ProjectResponse>>> GetAll([FromQuery] ProjectQueryParameters query, CancellationToken cancellationToken)
    {
        var pagedProjects = await _projectService.GetAllFromDatabaseAsync(query, cancellationToken);

        var pagedResponse = new PagedResponse<ProjectResponse>
        {
            Items = pagedProjects.Items.Select(MapToResponse).ToList(),
            PageNumber = pagedProjects.PageNumber,
            PageSize = pagedProjects.PageSize,
            TotalRecords = pagedProjects.TotalRecords,
            TotalPages = pagedProjects.TotalPages
        };

        return Ok(pagedResponse);
    }

    [HttpGet("{id:guid}")]
    [EndpointSummary("Get a project")]
    [ProducesResponseType<ProjectResponse>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<ProjectResponse>> GetById([FromRoute] Guid id, CancellationToken cancellationToken)
    {
        var project = await _projectService.GetByIdAsync(id, cancellationToken);

        if (project is null)
        {
            return Problem(detail: "Project not found.", statusCode: StatusCodes.Status404NotFound);
        }

        var response = MapToResponse(project);

        return Ok(response);
    }

    [HttpPut("{id:guid}")]
    [EndpointSummary("Update a project")]
    [ProducesResponseType<ProjectResponse>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<ProjectResponse>> Update([FromRoute] Guid id, [FromBody] UpdateProjectRequest request, CancellationToken cancellationToken)
    {
        var projectToUpdate = new Project
        {
            Name = request.Name,
            Description = request.Description,
            Status = request.Status!.Value
        };

        var updatedProject = await _projectService.UpdateAsync(id, projectToUpdate, cancellationToken);

        if (updatedProject is null)
        {
            return Problem(detail: "Project not found.", statusCode: StatusCodes.Status404NotFound);
        }

        var response = MapToResponse(updatedProject);

        return Ok(response);
    }

    [HttpDelete("{id:guid}")]
    [EndpointSummary("Delete a project and its tasks")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> Delete([FromRoute] Guid id, CancellationToken cancellationToken)
    {
        bool isDeleted = await _projectService.DeleteAsync(id, cancellationToken);

        if (!isDeleted)
        {
            return Problem(detail: "Project not found.", statusCode: StatusCodes.Status404NotFound);
        }

        return NoContent();
    }
}
