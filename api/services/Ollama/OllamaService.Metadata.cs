using System.Text.Json;
using api.Infrastructure.AiAdapters.Dtos;

namespace api.Services.Ollama;

public partial class OllamaService
{
    /// <summary>
    /// KV-cachens opbygning ud fra model_info i /api/show (GGUF-metadata). Nøglerne har arkitekturen som præfiks, fx "gemma4.block_count".
    /// Håndterer KV-hoveder pr. lag, sliding window (med mønster pr. lag), lag, der deler KV (shared_kv_layers),
    /// rekurrente lag (recurrent_layers eller full_attention_interval) og konvolutionslag uden KV (0 KV-hoveder).
    /// null, hvis metadata mangler.
    /// </summary>
    private static AiKvLayoutDto? KvLayoutFrom(Dictionary<string, JsonElement>? info)
    {
        if (info is null || !info.TryGetValue("general.architecture", out var archValue) || archValue.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        var arch = archValue.GetString()!;
        string Key(string name) => $"{arch}.{name}";
        var blocks = Int(info, Key("block_count")) ?? 0;
        if (blocks <= 0)
        {
            return null;
        }

        // Modeller uden kausal attention (embeddings) gemmer ingen KV-cache mellem forespørgsler.
        if (Bool(info, Key("attention.causal")) == false)
        {
            return new AiKvLayoutDto();
        }

        var heads = Int(info, Key("attention.head_count")) ?? 0;
        var embedding = Int(info, Key("embedding_length")) ?? 0;
        var kvHeads = IntArray(info, Key("attention.head_count_kv"), blocks)
                      ?? Enumerable.Repeat(Int(info, Key("attention.head_count_kv")) ?? heads, blocks).ToArray();
        var keyLength = Int(info, Key("attention.key_length")) ?? (heads > 0 ? embedding / heads : 0);
        var valueLength = Int(info, Key("attention.value_length")) ?? keyLength;
        var keyLengthSwa = Int(info, Key("attention.key_length_swa")) ?? keyLength;
        var valueLengthSwa = Int(info, Key("attention.value_length_swa")) ?? valueLength;
        if (keyLength <= 0 || valueLength <= 0)
        {
            return null;
        }

        var window = Int(info, Key("attention.sliding_window")) is > 0 and var w ? w : (int?)null;
        var slidingPattern = BoolArray(info, Key("attention.sliding_window_pattern"), blocks);
        var sharedKvLayers = Int(info, Key("attention.shared_kv_layers")) ?? 0;

        // Rekurrente lag (fx Qwen 3.5): enten et mønster pr. lag eller "hvert n'te lag er fuld attention".
        var recurrent = BoolArray(info, Key("attention.recurrent_layers"), blocks);
        if (recurrent is null && Int(info, Key("full_attention_interval")) is > 0 and var interval && info.ContainsKey(Key("ssm.state_size")))
        {
            recurrent = Enumerable.Range(0, blocks).Select(i => (i + 1) % interval != 0).ToArray();
        }

        var groups = new Dictionary<(int Heads, int Key, int Value, int? Window), int>();
        var recurrentLayers = 0;
        var convLayers = 0;
        for (var layer = 0; layer < blocks; layer++)
        {
            if (recurrent?[layer] == true)
            {
                recurrentLayers++;
                continue;
            }

            if (kvHeads[layer] == 0)
            {
                convLayers++;
                continue;
            }

            // De sidste shared_kv_layers lag genbruger KV fra tidligere lag og har ingen egen cache.
            if (layer >= blocks - sharedKvLayers)
            {
                continue;
            }

            var sliding = window is not null && (slidingPattern?[layer] ?? true);
            var key = (kvHeads[layer], sliding ? keyLengthSwa : keyLength, sliding ? valueLengthSwa : valueLength, sliding ? window : null);
            groups[key] = groups.GetValueOrDefault(key) + 1;
        }

        return new AiKvLayoutDto
        {
            Groups = groups
                .Select(x => new AiKvLayerGroupDto { Layers = x.Value, KvHeads = x.Key.Heads, KeyLength = x.Key.Key, ValueLength = x.Key.Value, Window = x.Key.Window })
                .OrderBy(x => x.Window ?? int.MaxValue)
                .ToList(),
            StateBytes = recurrentLayers * SsmStateBytes(info, Key) + convLayers * ConvStateBytes(info, Key, embedding)
        };
    }

    /// <summary>SSM-tilstanden i et rekurrent lag (f32): selve tilstanden og konvolutionens buffer.</summary>
    private static long SsmStateBytes(Dictionary<string, JsonElement> info, Func<string, string> key)
    {
        var inner = Int(info, key("ssm.inner_size")) ?? 0;
        var state = Int(info, key("ssm.state_size")) ?? 0;
        var conv = Int(info, key("ssm.conv_kernel")) ?? 0;
        var groups = Int(info, key("ssm.group_count")) ?? 0;
        return 4L * inner * state + 4L * Math.Max(0, conv - 1) * (inner + 2L * groups * state);
    }

    /// <summary>Konvolutionslag uden KV (fx LFM's shortconv) gemmer l_cache × embedding værdier (f32).</summary>
    private static long ConvStateBytes(Dictionary<string, JsonElement> info, Func<string, string> key, int embedding) =>
        4L * (Int(info, key("shortconv.l_cache")) ?? 0) * embedding;

    private static int? Int(Dictionary<string, JsonElement> info, string key) =>
        info.TryGetValue(key, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var number) ? number : null;

    private static bool? Bool(Dictionary<string, JsonElement> info, string key) =>
        info.TryGetValue(key, out var value) && value.ValueKind is JsonValueKind.True or JsonValueKind.False ? value.GetBoolean() : null;

    private static int[]? IntArray(Dictionary<string, JsonElement> info, string key, int length) =>
        info.TryGetValue(key, out var value) && value.ValueKind == JsonValueKind.Array && value.GetArrayLength() == length
            ? value.EnumerateArray().Select(x => x.TryGetInt32(out var n) ? n : 0).ToArray()
            : null;

    private static bool[]? BoolArray(Dictionary<string, JsonElement> info, string key, int length) =>
        info.TryGetValue(key, out var value) && value.ValueKind == JsonValueKind.Array && value.GetArrayLength() == length
            ? value.EnumerateArray().Select(x => x.ValueKind == JsonValueKind.True).ToArray()
            : null;
}
