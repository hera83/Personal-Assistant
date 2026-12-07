using api.Data.Models;

namespace api.Managers.People.Dtos;

/// <summary>En relation set fra én person: hvem den anden er, og hvad den anden er for personen.</summary>
public class PersonRelationViewDto
{
    public Guid Id { get; set; }
    public Guid OtherPersonId { get; set; }
    public string OtherPersonName { get; set; } = string.Empty;

    /// <summary>Hvad den anden er for personen (den modsatte af den gemte, når relationen er gemt fra den anden side).</summary>
    public PersonRelationType Type { get; set; }

    /// <summary>Betegnelsen for Other.</summary>
    public string? Label { get; set; }

    /// <summary>Ordet efter den andens køn, fx "datter" eller "far". Tomt for Other set fra den anden side, hvor kun sætningen passer.</summary>
    public string Word { get; set; } = string.Empty;

    /// <summary>Hele relationen som en sætning, fx "Heine er Mollys far".</summary>
    public string Sentence { get; set; } = string.Empty;
}
