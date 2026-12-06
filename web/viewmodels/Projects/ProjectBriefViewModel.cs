namespace web.ViewModels.Projects;

/// <summary>Projektbeskrivelsen på fanen Filer (step 66): projektets hukommelse, som assistenten læser og skriver i.</summary>
public class ProjectBriefViewModel
{
    public Guid FileId { get; set; }

    /// <summary>Filens navn, normalt Projektbeskrivelse.md. Brugeren kan omdøbe den.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Den fulde sti under Dokumenter.</summary>
    public string Path { get; set; } = string.Empty;

    /// <summary>Fx "Markdown · 1,2 kB · 6. dec. 2026 10.15", når filen ligger direkte i projektets mappe, ellers tom.</summary>
    public string MetaText { get; set; } = string.Empty;
}
