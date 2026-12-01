using System.ComponentModel;
using System.Text.Json;
using api.Managers.Memories;
using api.Managers.Memories.Interfaces;
using api.Tools.MemorySearching.Dtos;
using Microsoft.Extensions.AI;

namespace api.Tools.MemorySearching;

/// <summary>
/// Søg i hukommelse (step 13): det, brugeren har godkendt, at assistenten husker. Forslag bruges aldrig. Brugerens egne, godkendte data,
/// så ikke indhold udefra. Slået fra sammen med Læring og hukommelse.
/// </summary>
public class MemorySearchTool(IMemoryManager memory, TimeProvider timeProvider) : ITool
{
    private IReadOnlyList<AIFunction>? _functions;

    public const string Title = "Søg i hukommelse";
    public const string ToolName = "memory_search";

    public string Name => ToolName;
    public string DisplayName => Title;
    public string Description => "Søger i det, assistenten husker om dig, dine projekter og dine præferencer. Kun det, du har godkendt.";
    public ToolEffect Effect => ToolEffect.Read;
    public bool ReturnsExternalContent => false;

    public IReadOnlyList<AIFunction> Functions => _functions ??=
    [
        AIFunctionFactory.Create(SearchMemoryAsync, "search_memory",
            "Searches what you remember about the user: people, projects, preferences and other facts the user has approved. Use it when the user " +
            "asks what you know or remember about them, or when the answer depends on facts about the user that are not in the system message. " +
            "The sentences are addressed to the user, so 'du' means the user.")
    ];

    public string? DescribeCall(string function, JsonElement arguments) => null;

    private async Task<MemorySearchResultsDto> SearchMemoryAsync(
        [Description("What to look for, e.g. 'datter' or 'kundeportal'.")] string query,
        AIFunctionArguments arguments,
        [Description("How many memories to return (1-10).")] int maxResults = 5,
        CancellationToken cancellationToken = default)
    {
        var context = ToolContext.From(arguments);
        var result = await memory.SearchAsync(context.UserId, query ?? string.Empty, maxResults, cancellationToken);
        if (result.Disabled)
        {
            throw new ToolException("Læring og hukommelse er slået fra under Indstillinger → Privatliv og data, så du husker intet. Sig det til brugeren.");
        }

        return new MemorySearchResultsDto
        {
            Memories = result.Items.Select(x => new MemoryResultDto
            {
                Category = MemoryPrompts.CategoryName(x.Category),
                Text = x.Text,
                Updated = MemoryPrompts.DanishDate(x.UpdatedAt, timeProvider.LocalTimeZone)
            }).ToList(),
            Note = result.Items.Count == 0 ? "Du husker intet om brugeren endnu."
                : result.Newest ? "Intet passede til søgningen. Her er det nyeste, du husker."
                : null
        };
    }
}
