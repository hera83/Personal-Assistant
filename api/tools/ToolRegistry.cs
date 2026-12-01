using System.Globalization;
using Microsoft.Extensions.AI;

namespace api.Tools;

/// <summary>
/// Alle værktøjer og deres funktioner (tools.md): de indbyggede og dem fra kilderne (fx eksterne MCP-servere). Scoped, fordi værktøjerne kan
/// bruge scoped afhængigheder. Kilderne hentes første gang, registret bruges i et scope, og genbruges resten af scopet (fx ét svar).
/// </summary>
public class ToolRegistry(IEnumerable<ITool> tools, IEnumerable<IToolSource> sources, ILogger<ToolRegistry> logger)
{
    private static readonly StringComparer Danish = StringComparer.Create(CultureInfo.GetCultureInfo("da-DK"), false);

    private Loaded? _loaded;

    private sealed record Loaded(IReadOnlyList<ITool> Tools, Dictionary<string, (ITool Tool, AIFunction Function)> Functions);

    /// <summary>De indbyggede værktøjer sorteret efter navnet, brugeren ser, og derefter værktøjerne fra kilderne sorteret efter kilde og navn.</summary>
    public async Task<IReadOnlyList<ITool>> GetAllAsync(CancellationToken cancellationToken = default) =>
        (await LoadAsync(cancellationToken)).Tools;

    public async Task<ITool?> FindToolAsync(string name, CancellationToken cancellationToken = default) =>
        (await LoadAsync(cancellationToken)).Tools.FirstOrDefault(x => x.Name == name);

    /// <summary>Værktøjet og funktionen, modellen kalder, eller null for et navn, der ikke findes.</summary>
    public async Task<(ITool Tool, AIFunction Function)?> FindFunctionAsync(string functionName, CancellationToken cancellationToken = default) =>
        (await LoadAsync(cancellationToken)).Functions.TryGetValue(functionName, out var found) ? found : null;

    private async Task<Loaded> LoadAsync(CancellationToken cancellationToken)
    {
        if (_loaded is not null)
        {
            return _loaded;
        }

        var builtIn = tools.OrderBy(x => x.DisplayName, Danish).ToList();
        var functions = new Dictionary<string, (ITool Tool, AIFunction Function)>(StringComparer.Ordinal);
        foreach (var tool in builtIn)
        {
            foreach (var function in tool.Functions)
            {
                if (!functions.TryAdd(function.Name, (tool, function)))
                {
                    throw new InvalidOperationException($"Funktionen {function.Name} findes i to værktøjer. Navnene skal være unikke.");
                }
            }
        }

        var external = new List<ITool>();
        foreach (var source in sources)
        {
            external.AddRange(await source.GetToolsAsync(cancellationToken));
        }

        var all = builtIn.ToList();
        foreach (var tool in external.OrderBy(x => x.Source ?? string.Empty, Danish).ThenBy(x => x.DisplayName, Danish))
        {
            // Data udefra må ikke stoppe appen: et værktøj med et navn, der allerede bruges, springes over.
            if (all.Any(x => x.Name == tool.Name) || tool.Functions.Any(x => functions.ContainsKey(x.Name)))
            {
                logger.LogWarning("Tool {Tool} from {Source} was skipped: its name or a function name is already used", tool.Name, tool.Source);
                continue;
            }

            all.Add(tool);
            foreach (var function in tool.Functions)
            {
                functions[function.Name] = (tool, function);
            }
        }

        return _loaded = new Loaded(all, functions);
    }
}
