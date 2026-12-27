using Microsoft.EntityFrameworkCore;
using Taskflow.Api.Data;
using Taskflow.Api.DTOs.Common;
using Taskflow.Api.DTOs.Tasks;
using Taskflow.Api.Extensions;
using Taskflow.Api.Models;
using Taskflow.Api.Services.Interfaces;

namespace Taskflow.Api.Services;

public class TaskItemService : ITaskItemService
{
    private readonly TaskflowDbContext _context;

    public TaskItemService(TaskflowDbContext context)
    {
        _context = context;
    }

    public async Task<TaskItem?> CreateAsync(Guid projectId, TaskItem taskItem, CancellationToken cancellationToken)
    {
        bool projectExist = await _context.Projects.AnyAsync(p => p.Id == projectId, cancellationToken);

        if (!projectExist)
            return null;

        taskItem.ProjectId = projectId;

        _context.TaskItems.Add(taskItem);

        await _context.SaveChangesAsync(cancellationToken);

        return taskItem;
    }

    public async Task<PagedResponse<TaskItem>?> GetAllByProjectIdAsync(Guid projectId, TaskItemQueryParameters query, CancellationToken cancellationToken)
    {
        bool projectExists = await _context.Projects.AnyAsync(p => p.Id == projectId, cancellationToken);

        if (!projectExists)
            return null;

        IQueryable<TaskItem> taskItems = _context.TaskItems
            .AsNoTracking()
            .Where(i => i.ProjectId == projectId);

        if (query.Status is TaskItemStatus status)
        {
            taskItems = taskItems.Where(i => i.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            string pattern = LikePattern.Contains(query.Search);

            taskItems = taskItems.Where(i => EF.Functions.ILike(i.Title, pattern, LikePattern.EscapeCharacter));
        }

        bool descending = query.SortOrder == SortOrder.Desc;

        // Ties are broken by ID, so a task can't appear on two pages or on none
        taskItems = query.SortBy switch
        {
            TaskItemSortBy.Title => descending
                ? taskItems.OrderByDescending(i => i.Title).ThenBy(i => i.Id)
                : taskItems.OrderBy(i => i.Title).ThenBy(i => i.Id),
            // Tasks without a due date come last both ways; PostgreSQL would put them first when descending
            TaskItemSortBy.DueDate => descending
                ? taskItems.OrderBy(i => i.DueDate == null).ThenByDescending(i => i.DueDate).ThenBy(i => i.Id)
                : taskItems.OrderBy(i => i.DueDate == null).ThenBy(i => i.DueDate).ThenBy(i => i.Id),
            _ => descending
                ? taskItems.OrderByDescending(i => i.Id)
                : taskItems.OrderBy(i => i.Id)
        };

        return await taskItems.ToPagedResponseAsync(query, cancellationToken);
    }

    public async Task<TaskItem?> GetByIdAsync(Guid projectId, Guid taskItemId, CancellationToken cancellationToken)
    {
        return await _context.TaskItems
            .AsNoTracking()
            .FirstOrDefaultAsync(i =>
                i.Id == taskItemId &&
                i.ProjectId == projectId, cancellationToken);
    }

    public async Task<TaskItem?> UpdateAsync(Guid projectId, Guid taskItemId, TaskItem updatedTaskItem, CancellationToken cancellationToken)
    {
        var existingTaskItem = await _context.TaskItems
            .FirstOrDefaultAsync(i =>
                i.Id == taskItemId &&
                i.ProjectId == projectId, cancellationToken);

        if (existingTaskItem is null)
            return null;

        existingTaskItem.Title = updatedTaskItem.Title;
        existingTaskItem.Description = updatedTaskItem.Description;
        existingTaskItem.Status = updatedTaskItem.Status;
        existingTaskItem.DueDate = updatedTaskItem.DueDate;

        await _context.SaveChangesAsync(cancellationToken);

        return existingTaskItem;
    }

    public async Task<TaskItem?> ChangeStatusAsync(Guid projectId, Guid taskItemId, TaskItemStatus status, CancellationToken cancellationToken)
    {
        var taskItem = await _context.TaskItems
            .FirstOrDefaultAsync(i =>
                i.Id == taskItemId &&
                i.ProjectId == projectId, cancellationToken);

        if (taskItem is null)
            return null;

        taskItem.Status = status;

        await _context.SaveChangesAsync(cancellationToken);

        return taskItem;
    }

    public async Task<bool> DeleteAsync(Guid projectId, Guid taskItemId, CancellationToken cancellationToken)
    {
        var taskItem = await _context.TaskItems
            .FirstOrDefaultAsync(i =>
                i.Id == taskItemId &&
                i.ProjectId == projectId, cancellationToken);

        if (taskItem is null)
            return false;

        _context.TaskItems.Remove(taskItem);

        await _context.SaveChangesAsync(cancellationToken);

        return true;
    }
}
