using System.Linq.Expressions;
using api.Data.Models;
using api.Repositories.Projects.Dtos;

namespace api.Repositories.Projects.Mappers;

public static class ProjectMapper
{
    public static readonly Expression<Func<Project, ProjectDto>> ToDtoExpression = x => new ProjectDto
    {
        Id = x.Id,
        Name = x.Name,
        Description = x.Description,
        Status = x.Status,
        Tags = x.Tags,
        FolderId = x.FolderId,
        BriefFileId = x.BriefFileId,
        CreatedAt = x.CreatedAt,
        UpdatedAt = x.UpdatedAt
    };

    public static readonly Expression<Func<ProjectNote, ProjectNoteDto>> ToNoteDtoExpression = x => new ProjectNoteDto
    {
        Id = x.Id,
        ProjectId = x.ProjectId,
        Text = x.Text,
        CreatedAt = x.CreatedAt,
        UpdatedAt = x.UpdatedAt
    };

    private static readonly Func<Project, ProjectDto> CompiledToDto = ToDtoExpression.Compile();
    private static readonly Func<ProjectNote, ProjectNoteDto> CompiledToNoteDto = ToNoteDtoExpression.Compile();

    public static ProjectDto ToDto(this Project entity) => CompiledToDto(entity);

    public static ProjectNoteDto ToDto(this ProjectNote entity) => CompiledToNoteDto(entity);

    public static Project ToEntity(this CreateProjectDto dto, Guid userId) => new()
    {
        UserId = userId,
        Name = dto.Name,
        Description = dto.Description,
        Status = dto.Status,
        Tags = [.. dto.Tags],
        FolderId = dto.FolderId
    };

    public static void ApplyTo(this UpdateProjectDto dto, Project entity)
    {
        entity.Name = dto.Name;
        entity.Description = dto.Description;
        entity.Status = dto.Status;
        entity.Tags = [.. dto.Tags];
        entity.FolderId = dto.FolderId;
    }
}
