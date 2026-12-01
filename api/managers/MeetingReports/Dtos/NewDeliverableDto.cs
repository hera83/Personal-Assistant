using api.Data.Models;

namespace api.Managers.MeetingReports.Dtos;

/// <summary>En bestilt leverance: et møde eller en samtale og en mappe (id fra siden eller sti fra værktøjet). Uden mappe: mødets mappe eller Dokumenthotel.</summary>
public class NewDeliverableDto
{
    public DeliverableKind Kind { get; set; }
    public Guid? MeetingId { get; set; }
    public Guid? ConversationId { get; set; }
    public Guid? FolderId { get; set; }
    public string? FolderPath { get; set; }
    public string? Instructions { get; set; }
}
