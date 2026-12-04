namespace api.Extensions;

/// <summary>En linje i et afsnit (<see cref="MarkdownBlock.Lines"/>). HardBreak: linjen sluttede med to mellemrum eller \, så der skal et linjeskift efter den.</summary>
public sealed record MarkdownLine(string Text, bool HardBreak);
