namespace api.Infrastructure.AiAdapters;

/// <summary>Det, en bestemt server kan (aiservers.md regel 21).</summary>
public static class AiServerCapabilitiesExtensions
{
    /// <summary>
    /// Servertypens kapabiliteter begrænset til dem, Test forbindelse fandt på serveren. null betyder, at serveren ikke er tjekket,
    /// eller at den kan alt, typen kan.
    /// </summary>
    public static AiServerCapabilities CapabilitiesFor(this IAiServerAdapter adapter, AiServerCapabilities? detected) =>
        detected is { } found ? adapter.Capabilities & found : adapter.Capabilities;
}
