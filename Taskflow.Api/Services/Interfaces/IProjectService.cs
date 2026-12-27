using Taskflow.Api.DTOs.Common;
using Taskflow.Api.DTOs.Projects;
using Taskflow.Api.Models;

namespace Taskflow.Api.Services.Interfaces;

public interface IProjectService
{
    public Task<PagedResponse<Project>> GetAllFromDatabaseAsync(ProjectQueryParameters query, CancellationToken cancellationToken);

    public Task<Project> CreateAsync(Project project, CancellationToken cancellationToken);

    public Task<Project?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    public Task<Project?> UpdateAsync(Guid id, Project updatedProject, CancellationToken cancellationToken);

    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken);
}
