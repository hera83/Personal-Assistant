namespace web.ViewModels.People;

/// <summary>En oplysning på personens side.</summary>
public class PersonFactViewModel
{
    public Guid Id { get; set; }
    public string Text { get; set; } = string.Empty;

    /// <summary>Skrevet af assistenten i en samtale (mærket Fra assistenten).</summary>
    public bool FromAssistant { get; set; }

    public string UpdatedText { get; set; } = string.Empty;
}
