namespace api.Managers.ReadAloud.Dtos;

/// <summary>En del af dokumentet i oplæsningsprofilen (step 60): slags, titel og antal (rækker, linjer, poster eller sætninger).</summary>
public class ReadAloudProfilePart
{
    public ReadAloudPartKind Kind { get; set; }
    public string Title { get; set; } = string.Empty;
    public int Count { get; set; }
}
