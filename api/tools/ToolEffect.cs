namespace api.Tools;

/// <summary>Hvad et værktøj gør. Afgør standardtilladelsen og reglen mod prompt injection (tools.md regel 8-11).</summary>
public enum ToolEffect
{
    /// <summary>Læser kun. Standard: Tillad automatisk.</summary>
    Read,

    /// <summary>Ændrer, sletter eller sender noget. Standard: Spørg altid.</summary>
    Change
}
