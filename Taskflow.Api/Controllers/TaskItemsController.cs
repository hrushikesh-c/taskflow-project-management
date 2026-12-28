using Microsoft.AspNetCore.Mvc;
using Taskflow.Api.DTOs.Common;
using Taskflow.Api.DTOs.Tasks;
using Taskflow.Api.Models;
using Taskflow.Api.Services.Interfaces;

namespace Taskflow.Api.Controllers;

[ApiController]
[Route("api/v1/projects/{projectId:guid}/tasks")]
public class TaskItemsController : ControllerBase
{
    private readonly ITaskItemService _taskItemService;

    public TaskItemsController(ITaskItemService taskItemService)
    {
        _taskItemService = taskItemService;
    }

    private static TaskItemResponse MapToResponse(TaskItem taskItem)
    {
        return new TaskItemResponse
        {
            Id = taskItem.Id,
            Title = taskItem.Title,
            Description = taskItem.Description,
            Status = taskItem.Status,
            DueDate = taskItem.DueDate
        };
    }

    [HttpPost]
    [EndpointSummary("Create a task")]
    [ProducesResponseType<TaskItemResponse>(StatusCodes.Status201Created, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<TaskItemResponse>> Create([FromRoute] Guid projectId, [FromBody] CreateTaskItemRequest request, CancellationToken cancellationToken)
    {
        var taskItem = new TaskItem()
        {
            Title = request.Title,
            Description = request.Description,
            Status = request.Status,
            DueDate = request.DueDate
        };

        var createdTaskItem = await _taskItemService.CreateAsync(projectId, taskItem, cancellationToken);

        if (createdTaskItem is null)
        {
            return Problem(detail: "Project not found.", statusCode: StatusCodes.Status404NotFound);
        }

        var response = MapToResponse(createdTaskItem);

        return CreatedAtAction(
            nameof(GetById),
            new { projectId, taskItemId = response.Id },
            response);
    }

    [HttpGet]
    [EndpointSummary("List a project's tasks (search, filter, sort, page)")]
    [ProducesResponseType<PagedResponse<TaskItemResponse>>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<PagedResponse<TaskItemResponse>>> GetAll([FromRoute] Guid projectId, [FromQuery] TaskItemQueryParameters query, CancellationToken cancellationToken)
    {
        var pagedTaskItems = await _taskItemService.GetAllByProjectIdAsync(projectId, query, cancellationToken);

        if (pagedTaskItems is null)
        {
            return Problem(detail: "Project not found.", statusCode: StatusCodes.Status404NotFound);
        }

        var pagedResponse = new PagedResponse<TaskItemResponse>
        {
            Items = pagedTaskItems.Items.Select(MapToResponse).ToList(),
            PageNumber = pagedTaskItems.PageNumber,
            PageSize = pagedTaskItems.PageSize,
            TotalRecords = pagedTaskItems.TotalRecords,
            TotalPages = pagedTaskItems.TotalPages
        };

        return Ok(pagedResponse);
    }

    [HttpGet("{taskItemId:guid}")]
    [EndpointSummary("Get a task")]
    [ProducesResponseType<TaskItemResponse>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<TaskItemResponse>> GetById([FromRoute] Guid projectId, [FromRoute] Guid taskItemId, CancellationToken cancellationToken)
    {
        var taskItem = await _taskItemService.GetByIdAsync(projectId, taskItemId, cancellationToken);

        if (taskItem is null)
        {
            return Problem(detail: "Task not found.", statusCode: StatusCodes.Status404NotFound);
        }

        var response = MapToResponse(taskItem);

        return Ok(response);
    }

    [HttpPut("{taskItemId:guid}")]
    [EndpointSummary("Update a task's title, description and due date")]
    [ProducesResponseType<TaskItemResponse>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<TaskItemResponse>> Update([FromRoute] Guid projectId, [FromRoute] Guid taskItemId, [FromBody] UpdateTaskItemRequest request, CancellationToken cancellationToken)
    {
        var updatedTaskItem = new TaskItem()
        {
            Title = request.Title,
            Description = request.Description,
            DueDate = request.DueDate
        };

        var taskItem = await _taskItemService.UpdateAsync(projectId, taskItemId, updatedTaskItem, cancellationToken);

        if (taskItem is null)
        {
            return Problem(detail: "Task not found.", statusCode: StatusCodes.Status404NotFound);
        }

        var response = MapToResponse(taskItem);

        return Ok(response);
    }

    [HttpPut("{taskItemId:guid}/status")]
    [EndpointSummary("Change a task's status")]
    [ProducesResponseType<TaskItemResponse>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<TaskItemResponse>> ChangeStatus([FromRoute] Guid projectId, [FromRoute] Guid taskItemId, [FromBody] ChangeTaskItemStatusRequest request, CancellationToken cancellationToken)
    {
        var taskItem = await _taskItemService.ChangeStatusAsync(projectId, taskItemId, request.Status!.Value, cancellationToken);

        if (taskItem is null)
        {
            return Problem(detail: "Task not found.", statusCode: StatusCodes.Status404NotFound);
        }

        var response = MapToResponse(taskItem);

        return Ok(response);
    }

    [HttpDelete("{taskItemId:guid}")]
    [EndpointSummary("Delete a task")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> Delete([FromRoute] Guid projectId, [FromRoute] Guid taskItemId, CancellationToken cancellationToken)
    {
        bool isDeleted = await _taskItemService.DeleteAsync(projectId, taskItemId, cancellationToken);

        if (!isDeleted)
        {
            return Problem(detail: "Task not found.", statusCode: StatusCodes.Status404NotFound);
        }

        return NoContent();
    }
}
