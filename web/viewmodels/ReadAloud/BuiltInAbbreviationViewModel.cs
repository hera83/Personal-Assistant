namespace web.ViewModels.ReadAloud;

/// <summary>En række i Indbyggede forkortelser: stavemåderne og det, der siges.</summary>
public class BuiltInAbbreviationViewModel
{
    /// <summary>Stavemåderne adskilt af komma, fx "f.eks., fx".</summary>
    public string Abbreviations { get; set; } = string.Empty;

    public string Expansion { get; set; } = string.Empty;
}
