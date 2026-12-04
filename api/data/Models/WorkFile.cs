namespace api.Data.Models;

/// <summary>
/// En fil i assistentens arbejdsmappe (step 52, files.md): kladder og mellemresultater, assistenten selv skriver og læser, fx en lang rapport,
/// der skrives i flere dele, før den lægges i dokumenterne. Brugeren ser dem ikke. Filen ligger i app_files/Workspace/, og rækken er dens
/// metadata. Navnet er fladt (ingen mapper) og unikt pr. bruger uden forskel på store og små bogstaver. UpdatedAt er, hvornår filen sidst
/// blev rettet, og oprydningen sletter filer, der ikke er rettet i en tid. Bruger-ejet.
/// </summary>
public class WorkFile : EntityBase
{
    public Guid UserId { get; set; }

    /// <summary>Navnet, assistenten gav filen, fx "Rapport-del-1.md".</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Stien i forhold til app_files/, fx Workspace/3f2a….md.</summary>
    public string RelativePath { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    /// <summary>Størrelsen i bytes (UTF-8).</summary>
    public long SizeBytes { get; set; }
}
