namespace api.Managers.Documents.Dtos;

/// <summary>Udfaldet af en handling i dokumenterne (managers.md regel 5). Controlleren oversætter til statuskoder.</summary>
public enum DocumentOutcome
{
    Success,

    /// <summary>Mappen, filen eller versionen findes ikke (eller tilhører en anden bruger).</summary>
    NotFound,

    /// <summary>Der findes allerede en mappe eller fil med navnet i mappen.</summary>
    NameExists,

    /// <summary>Navnet er tomt, for langt, har ugyldige tegn eller en anden endelse end .md (step 54).</summary>
    InvalidName,

    /// <summary>Filen kan ikke laves om til Markdown (step 54): typen kan ikke uploades, indholdet passer ikke til endelsen, eller filen er tom eller ødelagt.</summary>
    InvalidContent,

    /// <summary>Filen er større end 25 MB, eller teksten er for lang.</summary>
    TooLarge,

    /// <summary>Kun Markdown-filer (.md) kan rettes som tekst. Gælder filer, der endnu ikke er lavet om til Markdown (step 54).</summary>
    NotText,

    /// <summary>Rødderne Dokumenthotel, Møder og Projekter kan ikke omdøbes, flyttes eller slettes.</summary>
    RootLocked,

    /// <summary>En mappe kan ikke flyttes ind i sig selv eller en af sine undermapper, eller typen kan ikke skiftes ved omdøbning.</summary>
    InvalidMove,

    /// <summary>Filen er ændret, siden den blev hentet (fx af assistenten).</summary>
    VersionConflict,

    /// <summary>Teksten, der skulle erstattes, findes ikke i filen eller findes flere steder.</summary>
    TextNotFound,

    /// <summary>Versionen er en original i et andet format end filen (fx PDF'en fra før filen blev Markdown, step 54) og kan kun ses.</summary>
    OriginalFormat
}
