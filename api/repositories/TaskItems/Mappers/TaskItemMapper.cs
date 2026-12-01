using System.Linq.Expressions;
using api.Data.Models;
using api.Repositories.TaskItems.Dtos;

namespace api.Repositories.TaskItems.Mappers;

public static class TaskItemMapper
{
    public static readonly Expression<Func<TaskItem, TaskItemDto>> ToDtoExpression = x => new TaskItemDto
    {
        Id = x.Id,
        MeetingId = x.MeetingId,
        ProjectId = x.ProjectId,
        MeetingReportId = x.MeetingReportId,
        Title = x.Title,
        Assignee = x.Assignee,
        DueDate = x.DueDate,
        IsDone = x.IsDone,
        DoneAt = x.DoneAt,
        Origin = x.Origin,
        SourceMs = x.SourceMs,
        Ordinal = x.Ordinal,
        CreatedAt = x.CreatedAt,
        LiveStatus = x.LiveStatus
    };

    private static readonly Func<TaskItem, TaskItemDto> CompiledToDto = ToDtoExpression.Compile();

    public static TaskItemDto ToDto(this TaskItem entity) => CompiledToDto(entity);

    public static TaskItem ToEntity(this CreateTaskItemDto dto, Guid userId, int ordinal) => new()
    {
        UserId = userId,
        MeetingId = dto.MeetingId,
        ProjectId = dto.ProjectId,
        MeetingReportId = dto.MeetingReportId,
        Title = dto.Title,
        Assignee = dto.Assignee,
        DueDate = dto.DueDate,
        Origin = dto.Origin,
        SourceMs = [.. dto.SourceMs],
        Ordinal = ordinal,
        LiveStatus = dto.LiveStatus
    };

    public static void ApplyTo(this UpdateTaskItemDto dto, TaskItem entity)
    {
        entity.Title = dto.Title;
        entity.Assignee = dto.Assignee;
        entity.DueDate = dto.DueDate;
        entity.Origin = dto.Origin;
    }
}
