namespace api.Managers.ReadAloud.Dtos;

/// <summary>Dokumentets data i oplæsningsprofilen (step 60): hele dokumentet, også når oplæsningen startede ved en overskrift.</summary>
public class ReadAloudProfileDocument
{
    public string Name { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;

    /// <summary>Ord, som stemmen siger dem.</summary>
    public int Words { get; set; }

    public int Sentences { get; set; }

    /// <summary>Skønnet over, hvor lang tid hele dokumentet tager at læse op med brugerens talehastighed.</summary>
    public int EstimatedMinutes { get; set; }

    /// <summary>Delene i rækkefølge, højst ReadAloudProfileTemplate.MaxParts.</summary>
    public List<ReadAloudProfilePart> Parts { get; set; } = [];
}
