namespace api.Managers.Documents.Dtos;

/// <summary>Udfaldet af en handling i dokumenterne (managers.md regel 5). Controlleren oversætter til statuskoder.</summary>
public enum DocumentOutcome
{
    Success,

    /// <summary>Mappen, filen eller versionen findes ikke (eller tilhører en anden bruger).</summary>
    NotFound,

    /// <summary>Der findes allerede en mappe eller fil med navnet i mappen.</summary>
    NameExists,

    /// <summary>Navnet er tomt, for langt, har ugyldige tegn eller en endelse, der ikke er tilladt.</summary>
    InvalidName,

    /// <summary>Filens indhold passer ikke til endelsen (fx ikke gyldig UTF-8 eller ikke en PDF).</summary>
    InvalidContent,

    /// <summary>Filen er større end 25 MB, eller teksten er for lang.</summary>
    TooLarge,

    /// <summary>Kun tekstfiler (Markdown, TXT og CSV) kan oprettes og rettes som tekst.</summary>
    NotText,

    /// <summary>Rødderne Dokumenthotel, Møder og Projekter kan ikke omdøbes, flyttes eller slettes.</summary>
    RootLocked,

    /// <summary>En mappe kan ikke flyttes ind i sig selv eller en af sine undermapper, eller typen kan ikke skiftes ved omdøbning.</summary>
    InvalidMove,

    /// <summary>Filen er ændret, siden den blev hentet (fx af assistenten).</summary>
    VersionConflict,

    /// <summary>Teksten, der skulle erstattes, findes ikke i filen eller findes flere steder.</summary>
    TextNotFound
}
