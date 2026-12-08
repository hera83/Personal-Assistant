namespace web.ViewModels.People;

/// <summary>En oplysning eller en teknisk note (step 80) på personens side.</summary>
public class PersonFactViewModel
{
    public Guid Id { get; set; }
    public string Text { get; set; } = string.Empty;

    /// <summary>Skrevet af assistenten i en samtale (mærket Fra assistenten, og ved tekniske noter ellers Fra dig).</summary>
    public bool FromAssistant { get; set; }

    public string UpdatedText { get; set; } = string.Empty;
}
