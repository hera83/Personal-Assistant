namespace api.Data.Models;

/// <summary>Om filens indhold er delt op i afsnit og søgbart (managers/Knowledge/).</summary>
public enum DocumentIndexState
{
    /// <summary>Ny, rettet eller gendannet: venter på baggrundsjobbet.</summary>
    Pending,

    /// <summary>Afsnittene er i søgeindekset.</summary>
    Indexed,

    /// <summary>Filen har ingen tekst, der kan læses, fx en scannet PDF (step 25: PDF og DOCX læses ellers).</summary>
    NotSupported,

    /// <summary>Opdelingen fejlede. Prøves igen, når filen rettes.</summary>
    Failed
}
