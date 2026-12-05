namespace api.Managers.ReadAloud.Dtos;

/// <summary>Slags del i et dokument, der læses op (step 59).</summary>
public enum ReadAloudPartKind
{
    /// <summary>Et almindeligt afsnit fra en overskrift til den næste (eller teksten før den første overskrift).</summary>
    Section,

    /// <summary>Indholdsfortegnelsen: under en overskrift som "Indholdsfortegnelse", eller mindst tre linjer i træk, der ligner en.</summary>
    TableOfContents,

    /// <summary>En tabel.</summary>
    Table,

    /// <summary>Kildelisten og noterne: afsnit som "Kilder", "Litteratur" og "Noter", og fodnoter ([^1]: …).</summary>
    References,

    /// <summary>Et bilag: et afsnit, hvis overskrift begynder med "Bilag" eller "Appendiks".</summary>
    Appendix
}
