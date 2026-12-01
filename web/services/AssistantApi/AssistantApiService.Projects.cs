using web.Services.AssistantApi.Dtos.Common;
using web.Services.AssistantApi.Dtos.Projects;

namespace web.Services.AssistantApi;

/// <summary>Projekterne (api's ProjectsController, step 18): listen, projektet, oprettelse, rettelse, sletning, noter, tilknytning, opgaver og Overblik.</summary>
public partial class AssistantApiService
{
    public Task<ApiResult<List<ProjectDto>>> GetProjectsAsync(CancellationToken cancellationToken = default) =>
        SendAsync<List<ProjectDto>>(HttpMethod.Get, "Projects/GetAll", null, cancellationToken);

    public Task<ApiResult<ProjectDetailsDto>> GetProjectAsync(Guid id, CancellationToken cancellationToken = default) =>
        SendAsync<ProjectDetailsDto>(HttpMethod.Get, $"Projects/GetById/{id}", null, cancellationToken);

    public Task<ApiResult<ProjectDto>> CreateProjectAsync(SaveProjectRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<ProjectDto>(HttpMethod.Post, "Projects/Create", request, cancellationToken);

    public Task<ApiResult<ProjectDto>> UpdateProjectAsync(Guid id, SaveProjectRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<ProjectDto>(HttpMethod.Put, $"Projects/Update/{id}", request, cancellationToken);

    public async Task<ApiResult> DeleteProjectAsync(Guid id, CancellationToken cancellationToken = default) =>
        await SendAsync<object>(HttpMethod.Delete, $"Projects/Delete/{id}", null, cancellationToken);

    public Task<ApiResult<ProjectNoteDto>> AddProjectNoteAsync(Guid id, ProjectNoteRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<ProjectNoteDto>(HttpMethod.Post, $"Projects/AddNote/{id}", request, cancellationToken);

    public Task<ApiResult<ProjectNoteDto>> UpdateProjectNoteAsync(Guid noteId, ProjectNoteRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<ProjectNoteDto>(HttpMethod.Put, $"Projects/UpdateNote/{noteId}", request, cancellationToken);

    public async Task<ApiResult> DeleteProjectNoteAsync(Guid noteId, CancellationToken cancellationToken = default) =>
        await SendAsync<object>(HttpMethod.Delete, $"Projects/DeleteNote/{noteId}", null, cancellationToken);

    public async Task<ApiResult> LinkToProjectAsync(LinkProjectRequestDto request, CancellationToken cancellationToken = default) =>
        await SendAsync<object>(HttpMethod.Post, "Projects/Link", request, cancellationToken);

    public Task<ApiResult<ProjectTaskDto>> AddProjectTaskAsync(Guid id, AddProjectTaskRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<ProjectTaskDto>(HttpMethod.Post, $"Projects/AddTask/{id}", request, cancellationToken);

    public Task<ApiResult<OverviewDto>> GetOverviewAsync(CancellationToken cancellationToken = default) =>
        SendAsync<OverviewDto>(HttpMethod.Get, "Projects/GetOverview", null, cancellationToken);
}
