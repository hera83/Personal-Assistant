namespace api.Tools.CalendarEventDeleting.Dtos;

public class DeletedCalendarEventDto
{
    public string Title { get; set; } = string.Empty;

    /// <summary>event (hele aftalen er slettet) eller occurrence (kun forekomsten på CancelledDate er aflyst).</summary>
    public string Deleted { get; set; } = string.Empty;

    public string? CancelledDate { get; set; }
}
