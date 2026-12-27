using Microsoft.EntityFrameworkCore;
using Taskflow.Api.Data;
using Taskflow.Api.DTOs.Common;
using Taskflow.Api.DTOs.Projects;
using Taskflow.Api.Extensions;
using Taskflow.Api.Models;
using Taskflow.Api.Services.Interfaces;

namespace Taskflow.Api.Services;

public class ProjectService : IProjectService
{
    private readonly TaskflowDbContext _context;

    public ProjectService(TaskflowDbContext context)
    {
        _context = context;
    }

    public async Task<Project> CreateAsync(Project project, CancellationToken cancellationToken)
    {
        project.CreatedAtUtc = DateTime.UtcNow;

        _context.Projects.Add(project);

        await _context.SaveChangesAsync(cancellationToken);

        return project;
    }

    public async Task<PagedResponse<Project>> GetAllFromDatabaseAsync(ProjectQueryParameters query, CancellationToken cancellationToken)
    {
        IQueryable<Project> projects = _context.Projects.AsNoTracking();

        if (query.Status is ProjectStatus status)
        {
            projects = projects.Where(project => project.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            string pattern = LikePattern.Contains(query.Search);

            projects = projects.Where(p =>
                EF.Functions.ILike(p.Name, pattern, LikePattern.EscapeCharacter) ||
                EF.Functions.ILike(p.Description, pattern, LikePattern.EscapeCharacter));
        }

        bool descending = query.SortOrder == SortOrder.Desc;

        // Ties are broken by ID, so a project can't appear on two pages or on none
        projects = query.SortBy switch
        {
            ProjectSortBy.Name => descending
                ? projects.OrderByDescending(p => p.Name).ThenBy(p => p.Id)
                : projects.OrderBy(p => p.Name).ThenBy(p => p.Id),
            ProjectSortBy.Status => descending
                ? projects.OrderByDescending(p => p.Status).ThenBy(p => p.Id)
                : projects.OrderBy(p => p.Status).ThenBy(p => p.Id),
            ProjectSortBy.CreatedAtUtc => descending
                ? projects.OrderByDescending(p => p.CreatedAtUtc).ThenBy(p => p.Id)
                : projects.OrderBy(p => p.CreatedAtUtc).ThenBy(p => p.Id),
            _ => descending
                ? projects.OrderByDescending(p => p.Id)
                : projects.OrderBy(p => p.Id)
        };

        return await projects.ToPagedResponseAsync(query, cancellationToken);
    }

    public async Task<Project?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _context.Projects
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

    public async Task<Project?> UpdateAsync(Guid id, Project updatedProject, CancellationToken cancellationToken)
    {
        var existingProject = await _context.Projects.FindAsync([id], cancellationToken);

        if (existingProject is null)
            return null;

        existingProject.Name = updatedProject.Name;
        existingProject.Description = updatedProject.Description;
        existingProject.Status = updatedProject.Status;

        await _context.SaveChangesAsync(cancellationToken);

        return existingProject;
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var project = await _context.Projects.FindAsync([id], cancellationToken);

        if (project is null)
            return false;

        _context.Projects.Remove(project);

        await _context.SaveChangesAsync(cancellationToken);

        return true;
    }
}
