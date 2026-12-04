namespace api.Extensions;

/// <summary>
/// Resultatet af en konvertering til Markdown (step 53). <see cref="Warnings"/> er danske beskeder om det, der ikke kom med ("3 billeder blev ikke med").
/// <see cref="Truncated"/> er sat, når teksten var længere end maxChars og er afkortet. <see cref="MarkdownConverter.Convert"/> afviser en for lang
/// fil med en <see cref="ConversionException"/> i stedet for at give en afkortet tekst.
/// </summary>
public sealed class MarkdownConversionResult
{
    public string Markdown { get; init; } = string.Empty;

    public IReadOnlyList<string> Warnings { get; init; } = [];

    public bool Truncated { get; init; }
}
