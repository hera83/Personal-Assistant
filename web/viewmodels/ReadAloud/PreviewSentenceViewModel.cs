namespace web.ViewModels.ReadAloud;

/// <summary>Én sætning: som den står, og som den læses op.</summary>
public class PreviewSentenceViewModel
{
    public string Text { get; set; } = string.Empty;
    public string Spoken { get; set; } = string.Empty;
    public bool IsHeading { get; set; }

    /// <summary>Teksten læses op anderledes, end den står (en forkortelse, et tal eller et tegn).</summary>
    public bool Changed => !string.Equals(Text, Spoken, StringComparison.Ordinal);
}
