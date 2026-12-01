using api.Data.Models;
using api.Managers.MeetingReports.Dtos;
using api.Repositories.Deliverables.Dtos;

namespace api.Managers.MeetingReports.Interfaces;

/// <summary>
/// Mødereferaterne og leverancerne (step 16): referatet laves med rollen Dokumentproduktion, når mødet er stoppet, evt. efter Transskribér
/// igen med rollen Transskription. Brugeren retter, godkender, krydser opgaver af og eksporterer. Leverancer (projektplan og
/// POC-specifikation) laves ud fra et møde eller en samtale og gemmes i dokumenterne. Det tunge arbejde sker i baggrundsjobbet.
/// </summary>
public interface IMeetingReportManager
{
    /// <summary>Referatet med opgaverne. Er mødet stoppet uden referat, oprettes det efter brugerens valg af Transskribér igen. null: intet møde.</summary>
    Task<MeetingReportViewDto?> GetAsync(Guid userId, Guid meetingId, CancellationToken cancellationToken = default);

    /// <summary>Resuméet og hovedpunkterne. Et referat uden indhold (intet at lave referat af, eller fejlet) bliver skrevet af brugeren.</summary>
    Task<MeetingReportResultDto> UpdateSummaryAsync(Guid userId, Guid meetingId, string summary, IReadOnlyList<string> keyPoints,
        CancellationToken cancellationToken = default);

    /// <summary>Beslutningerne eller de åbne spørgsmål i listens rækkefølge. Besluttet og foreslået følger punkterne.</summary>
    Task<MeetingReportResultDto> UpdateItemsAsync(Guid userId, Guid meetingId, MeetingReportItemKind kind, IReadOnlyList<EditReportItemDto> items,
        CancellationToken cancellationToken = default);

    /// <summary>Referatet er gennemset (ikke længere et udkast).</summary>
    Task<MeetingReportResultDto> ApproveAsync(Guid userId, Guid meetingId, CancellationToken cancellationToken = default);

    /// <summary>Lav referatet igen (også efter en fejl). Opgaver, brugeren selv har tilføjet, bliver.</summary>
    Task<MeetingReportResultDto> RegenerateAsync(Guid userId, Guid meetingId, CancellationToken cancellationToken = default);

    /// <summary>Skriv mødets lyd ned igen med rollen Transskription. Referatet laves ikke igen af sig selv.</summary>
    Task<MeetingReportResultDto> RetranscribeAsync(Guid userId, Guid meetingId, CancellationToken cancellationToken = default);

    /// <summary>Svaret på Transskribér igen: Spørg. Ja transskriberer først, nej laver referatet med det samme.</summary>
    Task<MeetingReportResultDto> DecideAsync(Guid userId, Guid meetingId, bool retranscribe, CancellationToken cancellationToken = default);

    Task<TaskResultDto> AddTaskAsync(Guid userId, Guid meetingId, EditTaskDto dto, CancellationToken cancellationToken = default);

    Task<TaskResultDto> UpdateTaskAsync(Guid userId, Guid taskId, EditTaskDto dto, CancellationToken cancellationToken = default);

    Task<TaskResultDto> SetTaskDoneAsync(Guid userId, Guid taskId, bool done, CancellationToken cancellationToken = default);

    Task<bool> DeleteTaskAsync(Guid userId, Guid taskId, CancellationToken cancellationToken = default);

    /// <summary>Referatet som Markdown, eller null, når der ikke er et færdigt referat.</summary>
    Task<MeetingReportExportDto?> ExportAsync(Guid userId, Guid meetingId, CancellationToken cancellationToken = default);

    /// <summary>Referatet som Word (step 25), samme indhold som ExportAsync. null, når mødet eller et færdigt referat ikke findes.</summary>
    Task<MeetingReportDocxDto?> ExportDocxAsync(Guid userId, Guid meetingId, CancellationToken cancellationToken = default);

    /// <summary>Bestiller en leverance. Den laves i baggrunden og gemmes i mappen (mapper i stien, der mangler, oprettes).</summary>
    Task<DeliverableResultDto> CreateDeliverableAsync(Guid userId, NewDeliverableDto dto, CancellationToken cancellationToken = default);

    Task<List<DeliverableDto>> GetDeliverablesAsync(Guid userId, Guid? meetingId, CancellationToken cancellationToken = default);

    Task<DeliverableDto?> GetDeliverableAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    /// <summary>En fejlet leverance i kø igen.</summary>
    Task<DeliverableResultDto> RetryDeliverableAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    /// <summary>Mødets forslag under mødet (beslutninger og opgaver) med status (step 17). null, når mødet ikke findes.</summary>
    Task<List<LiveSuggestionDto>?> GetSuggestionsAsync(Guid userId, Guid meetingId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Bekræfter (evt. med brugerens rettelse) eller afviser et forslag under mødet. NotLive, når mødet er stoppet, og ellers NotFound,
    /// Invalid eller Success med forslaget bagefter.
    /// </summary>
    Task<LiveSuggestionResultDto> UpdateSuggestionAsync(Guid userId, Guid id, LiveSuggestionStatus status, EditSuggestionDto? edit,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Baggrundsjobbet (step 17): forslagene for det næste møde, der optager og er klar (brugerens interval er gået, og der er sagt noget nyt).
    /// null, når intet møde er klar. Annulleres det, gemmes intet, og mødet tages igen ved næste gennemløb.
    /// </summary>
    Task<LiveSuggestionBatchDto?> ProcessLiveAsync(CancellationToken cancellationToken = default);

    /// <summary>Ved opstart: arbejde, der var i gang, da api stoppede, kommer i kø igen.</summary>
    Task<int> RecoverInterruptedAsync(CancellationToken cancellationToken = default);

    /// <summary>Baggrundsjobbet: referater til stoppede møder og Referat.md for referater, der er ændret. Bruger ingen model.</summary>
    Task<int> PrepareAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Baggrundsjobbet: det næste stykke arbejde med en model (Transskribér igen før referater før leverancer). false, når der intet er.
    /// Annulleres det (en tale-samtale eller et møde begynder), kommer arbejdet i kø igen.
    /// </summary>
    Task<bool> ProcessNextAsync(CancellationToken cancellationToken = default);
}
