namespace api.Data.Models;

/// <summary>Hvor en fil (eller en version af den) kommer fra. Upload, Mail, Web og Meeting regnes som indhold udefra (tools.md regel 11).</summary>
public enum DocumentSource
{
    /// <summary>Skrevet af brugeren i editoren.</summary>
    User,

    /// <summary>Lavet eller rettet af assistenten med et værktøj.</summary>
    Assistant,

    /// <summary>Uploadet af brugeren, også som vedhæftning i samtalen.</summary>
    Upload,

    /// <summary>Gemt fra en mail.</summary>
    Mail,

    /// <summary>Gemt fra nettet.</summary>
    Web,

    /// <summary>Optaget eller transskriberet i et møde (step 15). Det, deltagerne siger, er indhold udefra.</summary>
    Meeting
}
