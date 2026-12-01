using System.Net;
using System.Text.Json;
using api.Managers.McpServers.Dtos;
using api.Managers.McpServers.Interfaces;
using api.Repositories.McpServers.Dtos;
using api.Services.Mcp;
using Microsoft.Extensions.AI;

namespace api.Tools.Mcp;

/// <summary>
/// Et værktøj på en ekstern MCP-server som en AIFunction: navnet fra McpFunctionNames, serverens beskrivelse og JSON-skema, og et kald via
/// IMcpServerManager. Forventede fejl (serveren svarer ikke, værktøjet er slået fra, værktøjet melder en fejl) gives til modellen som
/// ToolException uden serverens adresse (tools.md regel 6).
/// </summary>
public sealed class McpFunction(EnabledMcpToolDto tool, string name, IMcpServerManager manager) : AIFunction
{
    /// <summary>Så meget af værktøjets egen fejlbesked gives til modellen.</summary>
    private const int MaxErrorChars = 2000;

    private readonly JsonElement _schema = ParseSchema(tool.InputSchemaJson);

    public override string Name => name;

    public override string Description => $"[MCP server: {tool.ServerName}] {tool.Description}".Trim();

    public override JsonElement JsonSchema => _schema;

    protected override async ValueTask<object?> InvokeCoreAsync(AIFunctionArguments arguments, CancellationToken cancellationToken)
    {
        McpToolCallResultDto result;
        try
        {
            result = await manager.CallToolAsync(tool.ToolId, arguments.ToDictionary(x => x.Key, x => x.Value), cancellationToken);
        }
        catch (McpException ex)
        {
            // Beskeden kan indeholde serverens adresse i det lokale net. Modellen får kun serverens navn og statuskoden.
            throw new ToolException(ex.StatusCode == HttpStatusCode.GatewayTimeout
                ? $"MCP-serveren {tool.ServerName} svarede ikke i tide. Prøv igen om lidt, eller svar uden værktøjet og sig det."
                : $"MCP-serveren {tool.ServerName} svarede ikke som forventet ({(int)ex.StatusCode}). Prøv igen om lidt, eller svar uden værktøjet og sig det.");
        }

        if (result.Outcome == McpToolCallOutcome.NotAvailable)
        {
            throw new ToolException("Værktøjet er slået fra eller findes ikke længere på MCP-serveren.");
        }

        if (result.IsError)
        {
            var message = string.IsNullOrWhiteSpace(result.Text) ? "Værktøjet meldte en fejl uden besked." : result.Text.Trim();
            throw new ToolException(message.Length > MaxErrorChars ? message[..MaxErrorChars] + " …" : message);
        }

        return string.IsNullOrWhiteSpace(result.Text) ? "(Værktøjet svarede uden tekst.)" : result.Text;
    }

    /// <summary>Skemaet fra serveren, eller et tomt objekt-skema, hvis det ikke kan læses.</summary>
    private static JsonElement ParseSchema(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind == JsonValueKind.Object)
            {
                return document.RootElement.Clone();
            }
        }
        catch (JsonException)
        {
            // Falder tilbage til det tomme skema nedenfor.
        }

        using var empty = JsonDocument.Parse("{\"type\":\"object\",\"properties\":{}}");
        return empty.RootElement.Clone();
    }
}
