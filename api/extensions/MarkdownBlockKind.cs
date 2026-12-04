namespace api.Extensions;

/// <summary>Slags blok i et Markdown-dokument, som <see cref="MarkdownReader"/> læser det (step 55).</summary>
public enum MarkdownBlockKind
{
    Heading,
    Paragraph,
    CodeBlock,
    Rule,
    Table,
    ListItem,
    Quote
}
