using System.Linq.Expressions;
using api.Data.Models;
using api.Repositories.MeetingReports.Dtos;

namespace api.Repositories.MeetingReports.Mappers;

public static class MeetingReportMapper
{
    public static readonly Expression<Func<MeetingReport, MeetingReportDto>> ToDtoExpression = x => new MeetingReportDto
    {
        Id = x.Id,
        MeetingId = x.MeetingId,
        Status = x.Status,
        Summary = x.Summary,
        AssistantName = x.AssistantName,
        Model = x.Model,
        GeneratedAt = x.GeneratedAt,
        ReviewedAt = x.ReviewedAt,
        Error = x.Error,
        ReportFileId = x.ReportFileId,
        UpdatedAt = x.UpdatedAt,
        // Forslag under mødet, der ikke er bekræftet, hører ikke til referatet (step 17).
        Items = x.Items.Where(i => i.LiveStatus == null || i.LiveStatus == LiveSuggestionStatus.Confirmed)
            .OrderBy(i => i.Kind).ThenBy(i => i.Ordinal).Select(i => new MeetingReportItemDto
        {
            Id = i.Id,
            Kind = i.Kind,
            Text = i.Text,
            Origin = i.Origin,
            SourceMs = i.SourceMs,
            Ordinal = i.Ordinal,
            LiveStatus = i.LiveStatus
        }).ToList()
    };

    private static readonly Func<MeetingReport, MeetingReportDto> CompiledToDto = ToDtoExpression.Compile();

    public static MeetingReportDto ToDto(this MeetingReport entity) => CompiledToDto(entity);

    public static MeetingReportItemDto ToItemDto(this MeetingReportItem entity) => CompiledToItemDto(entity);

    public static MeetingReportItem ToEntity(this SaveMeetingReportItemDto dto, Guid reportId, int ordinal) => new()
    {
        MeetingReportId = reportId,
        Kind = dto.Kind,
        Text = dto.Text,
        Origin = dto.Origin,
        SourceMs = [.. dto.SourceMs],
        Ordinal = ordinal,
        LiveStatus = dto.LiveStatus
    };

    /// <summary>Et punkt med sin status som forslag under mødet (step 17).</summary>
    public static readonly Expression<Func<MeetingReportItem, MeetingReportItemDto>> ToItemDtoExpression = i => new MeetingReportItemDto
    {
        Id = i.Id,
        Kind = i.Kind,
        Text = i.Text,
        Origin = i.Origin,
        SourceMs = i.SourceMs,
        Ordinal = i.Ordinal,
        LiveStatus = i.LiveStatus
    };

    private static readonly Func<MeetingReportItem, MeetingReportItemDto> CompiledToItemDto = ToItemDtoExpression.Compile();
}
