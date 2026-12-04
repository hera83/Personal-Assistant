namespace api.Extensions;

/// <summary>
/// Et stykke tekst med samme formatering (<see cref="MarkdownReader.Inline"/>). Url er sat for et link, et program kan åbne (http, https og mailto),
/// og Text er så linkets tekst (eller adressen, når teksten er tom). Andre links er almindelig tekst med adressen i parentes.
/// </summary>
public sealed record MarkdownSpan(string Text, bool Bold = false, bool Italic = false, bool Code = false, string? Url = null);
