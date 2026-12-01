using System.Security.Cryptography;
using System.Text;

namespace api.Tools.Mcp;

/// <summary>
/// Navnene, modellen kalder MCP-værktøjerne med: serverens navn og værktøjets navn, fx "home_assistant_HassTurnOn". Kun a-z, A-Z, 0-9, _
/// og - og højst 64 tegn, som de OpenAI-kompatible servere kræver. Ren hjælper.
/// </summary>
public static class McpFunctionNames
{
    public const int MaxLength = 64;
    private const int MaxPrefixLength = 24;

    public static string Create(string serverName, string toolName)
    {
        var prefix = Clean(serverName.ToLowerInvariant());
        if (prefix.Length == 0)
        {
            prefix = "mcp";
        }

        prefix = prefix.Length > MaxPrefixLength ? prefix[..MaxPrefixLength].TrimEnd('_') : prefix;
        var tool = Clean(toolName);
        var name = tool.Length == 0 ? prefix : $"{prefix}_{tool}";
        if (name.Length <= MaxLength)
        {
            return name;
        }

        // For langt: afkort og tilføj et kort hash af det fulde navn, så to lange navne ikke bliver ens.
        var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(toolName)))[..6];
        return $"{name[..(MaxLength - hash.Length - 1)].TrimEnd('_')}_{hash}";
    }

    /// <summary>Tegn uden for a-z, A-Z, 0-9, _ og - bliver til _, og _ i starten og slutningen fjernes.</summary>
    private static string Clean(string value)
    {
        var builder = new StringBuilder(value.Length);
        foreach (var ch in value.Trim())
        {
            builder.Append(char.IsAsciiLetterOrDigit(ch) || ch is '_' or '-' ? ch : '_');
        }

        var cleaned = builder.ToString();
        while (cleaned.Contains("__", StringComparison.Ordinal))
        {
            cleaned = cleaned.Replace("__", "_", StringComparison.Ordinal);
        }

        return cleaned.Trim('_');
    }
}
