using Taskflow.Api.DTOs.Common;
using Taskflow.Api.DTOs.Tasks;
using Taskflow.Api.Models;

namespace Taskflow.Api.Services.Interfaces;

public interface ITaskItemService
{
    public Task<TaskItem?> CreateAsync(Guid projectId, TaskItem taskItem, CancellationToken cancellationToken);

    public Task<TaskItem?> GetByIdAsync(Guid projectId, Guid taskItemId, CancellationToken cancellationToken);

    public Task<PagedResponse<TaskItem>?> GetAllByProjectIdAsync(Guid projectId, TaskItemQueryParameters query, CancellationToken cancellationToken);

    public Task<TaskItem?> UpdateAsync(Guid projectId, Guid taskItemId, TaskItem updatedTaskItem, CancellationToken cancellationToken);

    public Task<TaskItem?> ChangeStatusAsync(Guid projectId, Guid taskItemId, TaskItemStatus status, CancellationToken cancellationToken);

    public Task<bool> DeleteAsync(Guid projectId, Guid taskItemId, CancellationToken cancellationToken);
}
