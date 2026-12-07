using System.Numerics;
using System.Runtime.InteropServices;

namespace api.Extensions;

/// <summary>
/// Regning med embeddings (step 25): normalisering, vektorer som bytes (float32 i little endian), prikproduktet (cosinus for normaliserede
/// vektorer), de bedste kandidater over en grænse og Reciprocal Rank Fusion, der slår rangordningen fra FTS5 og fra vektorerne sammen.
/// Rene funktioner.
/// </summary>
public static class VectorMath
{
    /// <summary>Konstanten k i Reciprocal Rank Fusion (Cormack, Clarke og Büttcher 2009): hver liste giver 1 / (k + plads).</summary>
    public const int FusionK = 60;

    /// <summary>Vektoren med længden 1. En vektor uden længde (eller med NaN) bliver nuller, som aldrig ligner noget.</summary>
    public static float[] Normalize(IReadOnlyList<float> values)
    {
        var sum = 0d;
        foreach (var value in values)
        {
            sum += (double)value * value;
        }

        var result = new float[values.Count];
        if (!(sum > 0) || double.IsInfinity(sum))
        {
            return result;
        }

        var scale = 1 / Math.Sqrt(sum);
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = (float)(values[i] * scale);
        }

        return result;
    }

    /// <summary>Vektoren som bytes til databasen (float32 i little endian, som alle platformene, appen kører på).</summary>
    public static byte[] ToBytes(ReadOnlySpan<float> values)
    {
        if (!BitConverter.IsLittleEndian)
        {
            throw new PlatformNotSupportedException("Embeddings gemmes som float32 i little endian.");
        }

        return MemoryMarshal.AsBytes(values).ToArray();
    }

    public static float[] FromBytes(ReadOnlySpan<byte> bytes) => MemoryMarshal.Cast<byte, float>(bytes[..(bytes.Length / sizeof(float) * sizeof(float))]).ToArray();

    /// <summary>Prikproduktet, som for normaliserede vektorer er cosinus. 0, når længderne er forskellige (fx vektorer fra en anden model).</summary>
    public static float Dot(ReadOnlySpan<float> a, ReadOnlySpan<float> b)
    {
        if (a.Length != b.Length || a.Length == 0)
        {
            return 0;
        }

        var i = 0;
        var sum = 0f;
        if (Vector.IsHardwareAccelerated && a.Length >= Vector<float>.Count)
        {
            var width = Vector<float>.Count;
            var accumulator = Vector<float>.Zero;
            for (; i <= a.Length - width; i += width)
            {
                accumulator += new Vector<float>(a[i..]) * new Vector<float>(b[i..]);
            }

            sum = Vector.Dot(accumulator, Vector<float>.One);
        }

        for (; i < a.Length; i++)
        {
            sum += a[i] * b[i];
        }

        return sum;
    }

    /// <summary>Cosinus mellem forespørgslen (normaliseret) og en gemt vektor (bytes fra ToBytes).</summary>
    public static float Similarity(ReadOnlySpan<float> query, ReadOnlySpan<byte> stored) =>
        Dot(query, MemoryMarshal.Cast<byte, float>(stored[..(stored.Length / sizeof(float) * sizeof(float))]));

    /// <summary>De gemte vektorer, der ligner forespørgslen mindst minSimilarity, bedste først og højst take.</summary>
    public static List<(T Id, float Similarity)> Rank<T>(IEnumerable<(T Id, byte[] Vector)> candidates, float[] query, double minSimilarity, int take)
    {
        var ranked = new List<(T Id, float Similarity)>();
        if (take <= 0)
        {
            return ranked;
        }

        foreach (var (id, vector) in candidates)
        {
            var similarity = Similarity(query, vector);
            if (similarity >= minSimilarity)
            {
                ranked.Add((id, similarity));
            }
        }

        ranked.Sort((x, y) => y.Similarity.CompareTo(x.Similarity));
        if (ranked.Count > take)
        {
            ranked.RemoveRange(take, ranked.Count - take);
        }

        return ranked;
    }

    /// <summary>
    /// Som Rank, men en kandidat skal også ligne forespørgslen mindst minMargin mere end gennemsnittet af alle kandidaterne (step 77). Korte tekster
    /// ligner næsten alt med en lille model (embeddinggemma-2:440m: "Går i 2. klasse." 0,70-0,80 mod alle beskeder, også "Lav en indkøbsliste til
    /// tacos."), så en fast grænse alene tager støj med, mens et rigtigt fund ligger tydeligt over beskedens gennemsnit. Færre end minCandidates
    /// kandidater giver intet, fordi gennemsnittet så siger for lidt.
    /// </summary>
    public static List<(T Id, float Similarity)> RankAboveAverage<T>(IEnumerable<(T Id, byte[] Vector)> candidates, float[] query, double minSimilarity,
        double minMargin, int minCandidates, int take)
    {
        var all = candidates.Select(x => (x.Id, Similarity: Similarity(query, x.Vector))).ToList();
        if (take <= 0 || all.Count == 0 || all.Count < minCandidates)
        {
            return [];
        }

        var floor = Math.Max(minSimilarity, all.Average(x => (double)x.Similarity) + minMargin);
        return all.Where(x => x.Similarity >= floor)
            .OrderByDescending(x => x.Similarity)
            .Take(take)
            .ToList();
    }

    /// <summary>
    /// Reciprocal Rank Fusion: hver rangordning (bedste først) giver 1 / (k + plads) med pladsen fra 1, og et id i flere lister får summen.
    /// Højere er bedre.
    /// </summary>
    public static Dictionary<T, double> Fuse<T>(params IReadOnlyList<T>[] rankings) where T : notnull
    {
        var scores = new Dictionary<T, double>();
        foreach (var ranking in rankings)
        {
            for (var place = 0; place < ranking.Count; place++)
            {
                scores[ranking[place]] = scores.GetValueOrDefault(ranking[place]) + 1d / (FusionK + place + 1);
            }
        }

        return scores;
    }
}
