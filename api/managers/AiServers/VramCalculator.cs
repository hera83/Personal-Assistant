using api.Infrastructure.AiAdapters.Dtos;
using api.Managers.AiServers.Dtos;

namespace api.Managers.AiServers;

/// <summary>
/// Ren hjælper til kontekstvindue og VRAM (aiservers.md, Kontekstvindue og VRAM). Ingen I/O.
/// En models VRAM ved et kontekstvindue = grundforbrug + KV-cache. KV-cachen beregnes ud fra modellens lag
/// (KV-hoveder × (key + value) × tokens × bytes pr. værdi), hvor sliding window-lag højst gemmer vinduet,
/// og ganges med antallet af samtidige forespørgsler. Grundforbruget måles helst (kalibrering), ellers bruges filstørrelsen.
/// </summary>
public static class VramCalculator
{
    public static readonly string[] KvCacheTypes = ["f16", "q8_0", "q4_0"];

    /// <summary>Det mindste kontekstvindue, beregningen foreslår.</summary>
    public const int MinContextLength = 2048;

    /// <summary>Bytes pr. gemt værdi. q8_0 og q4_0 er ggml-blokke med 32 værdier på 34 og 18 bytes.</summary>
    public static double BytesPerValue(string kvCacheType) => kvCacheType switch
    {
        "q8_0" => 34d / 32,
        "q4_0" => 18d / 32,
        _ => 2d
    };

    public static long KvCacheBytes(AiKvLayoutDto layout, int contextLength, VramSettingsDto settings)
    {
        var perValue = BytesPerValue(settings.KvCacheType);
        var parallel = Math.Max(1, settings.ParallelRequests);
        double total = 0;
        foreach (var group in layout.Groups)
        {
            var tokens = group.Window is > 0 ? Math.Min(contextLength, group.Window.Value) : contextLength;
            total += (double)group.Layers * group.KvHeads * (group.KeyLength + group.ValueLength) * tokens * perValue;
        }

        return (long)Math.Round(total * parallel) + layout.StateBytes * parallel;
    }

    /// <summary>KV-cachen ved kontekstvinduet, ud fra metadata eller det, der er skrevet ind. null, hvis den er ukendt.</summary>
    public static long? KvBytes(ModelVramInputDto model, int contextLength, VramSettingsDto settings) =>
        model.KvLayout is not null
            ? KvCacheBytes(model.KvLayout, contextLength, settings)
            : model.ManualKvBytesPerToken is > 0
                ? model.ManualKvBytesPerToken.Value * contextLength * Math.Max(1, settings.ParallelRequests)
                : null;

    /// <summary>
    /// Modellens VRAM ved kontekstvinduet. Med en måling er grundforbruget det målte minus KV-cachen ved det målte kontekstvindue,
    /// så beregningen kalibreres mod serveren. Uden måling bruges det, der er skrevet ind, og ellers filstørrelsen.
    /// </summary>
    public static ModelVramEstimateDto Estimate(ModelVramInputDto model, int contextLength, VramSettingsDto settings)
    {
        var kv = KvBytes(model, contextLength, settings);
        if (model is { MeasuredVramBytes: > 0, MeasuredContextLength: > 0 })
        {
            var measuredKv = KvBytes(model, model.MeasuredContextLength.Value, settings);
            return new ModelVramEstimateDto
            {
                Source = VramSource.Measured,
                BaseBytes = Math.Max(0, model.MeasuredVramBytes.Value - (measuredKv ?? 0)),
                KvBytes = measuredKv is null ? null : kv
            };
        }

        if (model.ManualVramBytes is > 0)
        {
            return new ModelVramEstimateDto { Source = VramSource.Manual, BaseBytes = model.ManualVramBytes, KvBytes = kv };
        }

        return model.SizeBytes is > 0
            ? new ModelVramEstimateDto { Source = VramSource.Estimated, BaseBytes = model.SizeBytes, KvBytes = kv }
            : new ModelVramEstimateDto { Source = VramSource.Unknown, KvBytes = kv };
    }

    /// <summary>VRAM, der er til rådighed: GPU'ernes VRAM minus det reserverede minus sikkerhedsmargenen.</summary>
    public static long UsableBytes(long totalVramBytes, long reservedVramBytes, int safetyMarginPercent) =>
        (long)Math.Floor(Math.Max(0, totalVramBytes - reservedVramBytes) * (1 - Math.Clamp(safetyMarginPercent, 0, 100) / 100d));

    /// <summary>
    /// Det største kontekstvindue, modellen kan få, når de andre modeller på serveren bruger otherBytes. Rundet ned til hele 1024.
    /// Højst modellens eget maksimum. 0, hvis selv det mindste kontekstvindue ikke passer, og null, hvis det ikke kan beregnes.
    /// </summary>
    public static int? MaxContextLength(ModelVramInputDto model, long usableBytes, long otherBytes, int? modelMaxContext, VramSettingsDto settings)
    {
        var free = usableBytes - otherBytes;
        var upper = modelMaxContext is > 0 ? modelMaxContext.Value : 1 << 20;
        long? Total(int context) => Estimate(model, context, settings).TotalBytes;

        var smallest = Math.Min(MinContextLength, upper);
        if (Total(smallest) is not { } atSmallest)
        {
            return null;
        }

        if (atSmallest > free)
        {
            return 0;
        }

        // Uden kendt KV-forbrug vokser modellen ikke med konteksten i beregningen.
        if (KvBytes(model, upper, settings) is null || Total(upper) <= free)
        {
            return upper;
        }

        // Forbruget vokser med konteksten, så der kan søges binært.
        int low = smallest, high = upper;
        while (low < high)
        {
            var middle = low + (high - low + 1) / 2;
            if (Total(middle) <= free)
            {
                low = middle;
            }
            else
            {
                high = middle - 1;
            }
        }

        return low >= 1024 ? low / 1024 * 1024 : low;
    }
}
