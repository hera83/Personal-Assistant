namespace api.Infrastructure.Realtime;

/// <summary>
/// En del af et dokument, der læses op (step 59): et afsnit, indholdsfortegnelsen, en tabel, kilderne eller et bilag. FirstSentence og
/// LastSentence er pladserne i oplæsningens sætninger (begge med), Count er antal rækker, linjer eller sætninger, og Parent er den del, den
/// ligger i (fx afsnittet med tabellen), eller null.
/// </summary>
public sealed record ReadAloudPart(string Kind, string Title, int FirstSentence, int LastSentence, int Count, int? Parent)
{
    public const string Section = "section";
    public const string TableOfContents = "toc";
    public const string Table = "table";
    public const string References = "references";
    public const string Appendix = "appendix";
}
