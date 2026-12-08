using Microsoft.AspNetCore.Mvc.Rendering;

namespace web.ViewModels.People;

/// <summary>Én person med oplysningerne, de tekniske noter (step 80) og relationerne og formularerne Tilføj oplysning, Tilføj teknisk note og Tilføj relation.</summary>
public class DetailsPeopleViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsSelf { get; set; }
    public bool LearningAndMemory { get; set; }

    /// <summary>"Dig", "Din datter" eller null.</summary>
    public string? RelationText { get; set; }

    /// <summary>Alder, fødselsdato, køn og kaldenavne som korte tekster, fx "11 år" og "Født 14. marts 2015".</summary>
    public List<string> Chips { get; set; } = [];

    /// <summary>Navnet i ejefald til Tilføj relation: "… er Sofies …".</summary>
    public string NameGenitive { get; set; } = string.Empty;

    public List<PersonFactViewModel> Facts { get; set; } = [];

    /// <summary>Assistentens tekniske noter (step 80), vist for sig under oplysningerne.</summary>
    public List<PersonFactViewModel> TechnicalNotes { get; set; } = [];

    public List<PersonRelationViewModel> Relations { get; set; } = [];
    public AddFactPeopleViewModel NewFact { get; set; } = new();
    public AddTechnicalNotePeopleViewModel NewTechnicalNote { get; set; } = new();
    public AddRelationPeopleViewModel NewRelation { get; set; } = new();

    /// <summary>De personer, der kan knyttes til personen: alle andre uden en relation til personen.</summary>
    public List<SelectListItem> OtherPeople { get; set; } = [];

    public List<SelectListItem> RelationTypeOptions { get; set; } = [];
    public string? Message { get; set; }
    public string? Error { get; set; }
}
