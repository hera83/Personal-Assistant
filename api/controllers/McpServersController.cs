using api.Dtos.McpServers;
using api.Infrastructure.Authentication;
using api.Infrastructure.Connections;
using api.Infrastructure.Logging;
using api.Managers.Connections.Interfaces;
using api.Repositories.McpServers.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace api.Controllers;

/// <summary>
/// Eksterne MCP-servere (Indstillinger → MCP-servere i web, connections.md): tilmelding, Test forbindelse, som også henter værktøjslisten,
/// og administratorens valg for værktøjerne. Kun administratorer. Ændringer og tests står i adgangsloggen (connections.md regel 8).
/// </summary>
[ApiController]
[Route("[controller]/[action]")]
[Authorize(Policy = AuthorizationPolicies.AdminUser)]
public class McpServersController(
    IMcpServerRepository mcpServers,
    IConnectionsManager connectionsManager,
    ILogger<McpServersController> logger) : ControllerBase
{
    private const string InvalidBaseUrlMessage =
        "Adressen skal være en http- eller https-adresse uden brugernavn, adgangskode og query, fx http://homeassistant:8123/api/mcp.";

    private const string NameTakenMessage = "Der findes allerede en MCP-server med det navn.";

    [HttpGet]
    public async Task<ActionResult<List<GetAllMcpServersResponseDto>>> GetAll(CancellationToken cancellationToken) =>
        Ok((await mcpServers.GetAllAsync(cancellationToken)).Select(x => x.ToItemDto<GetAllMcpServersResponseDto>()).ToList());

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<GetByIdMcpServersResponseDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var server = await mcpServers.GetByIdAsync(id, cancellationToken);
        return server is null ? NotFound() : Ok(server.ToItemDto<GetByIdMcpServersResponseDto>());
    }

    [HttpPost]
    public async Task<ActionResult<CreateMcpServersResponseDto>> Create(CreateMcpServersRequestDto request, CancellationToken cancellationToken)
    {
        if (!ConnectionAddress.TryNormalizeHttpUrl(request.BaseUrl, out var baseUrl))
        {
            ModelState.AddModelError(nameof(request.BaseUrl), InvalidBaseUrlMessage);
        }

        if (await mcpServers.NameExistsAsync(request.Name, null, cancellationToken))
        {
            ModelState.AddModelError(nameof(request.Name), NameTakenMessage);
        }

        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var server = await mcpServers.CreateAsync(request.ToCreateMcpServerDto(baseUrl), cancellationToken);
        logger.LogAudit("CreateMcpServer", $"McpServer:{server.Id}", UserContext.Describe(User));
        return CreatedAtAction(nameof(GetById), new { id = server.Id }, server.ToItemDto<CreateMcpServersResponseDto>());
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<UpdateMcpServersResponseDto>> Update(Guid id, UpdateMcpServersRequestDto request, CancellationToken cancellationToken)
    {
        if (!ConnectionAddress.TryNormalizeHttpUrl(request.BaseUrl, out var baseUrl))
        {
            ModelState.AddModelError(nameof(request.BaseUrl), InvalidBaseUrlMessage);
        }

        if (request.ApiKeyChange == "Replace" && string.IsNullOrWhiteSpace(request.NewApiKey))
        {
            ModelState.AddModelError(nameof(request.NewApiKey), "Skriv det nye token, eller behold det gamle.");
        }

        if (await mcpServers.NameExistsAsync(request.Name, id, cancellationToken))
        {
            ModelState.AddModelError(nameof(request.Name), NameTakenMessage);
        }

        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var server = await mcpServers.UpdateAsync(id, request.ToUpdateMcpServerDto(baseUrl), cancellationToken);
        if (server is null)
        {
            return NotFound();
        }

        logger.LogAudit("UpdateMcpServer", $"McpServer:{id}", UserContext.Describe(User));
        return Ok(server.ToItemDto<UpdateMcpServersResponseDto>());
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        if (!await mcpServers.DeleteAsync(id, cancellationToken))
        {
            return NotFound();
        }

        logger.LogAudit("DeleteMcpServer", $"McpServer:{id}", UserContext.Describe(User));
        return NoContent();
    }

    /// <summary>Test forbindelse: henter og gemmer værktøjslisten. Svarer 200 med Ok og Message, også når serveren ikke svarer.</summary>
    [HttpPost("{id:guid}")]
    public async Task<ActionResult<TestMcpServersResponseDto>> Test(Guid id, CancellationToken cancellationToken)
    {
        var result = await connectionsManager.TestMcpServerAsync(id, cancellationToken);
        if (result is null)
        {
            return NotFound();
        }

        logger.LogAudit("TestMcpServer", $"McpServer:{id}", UserContext.Describe(User));
        return Ok(result.ToTestMcpServersResponseDto());
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<GetToolsMcpServersResponseDto>> GetTools(Guid id, CancellationToken cancellationToken)
    {
        var tools = await mcpServers.GetToolsAsync(id, cancellationToken);
        return tools is null ? NotFound() : Ok(new GetToolsMcpServersResponseDto { Tools = tools.ToMcpToolItemDtos() });
    }

    /// <summary>Gemmer, hvilke værktøjer der er aktiveret og kun læser. 400 for et værktøj, der ikke hører til serveren.</summary>
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<UpdateToolsMcpServersResponseDto>> UpdateTools(Guid id, UpdateToolsMcpServersRequestDto request,
        CancellationToken cancellationToken)
    {
        var current = await mcpServers.GetToolsAsync(id, cancellationToken);
        if (current is null)
        {
            return NotFound();
        }

        var known = current.Select(x => x.Id).ToHashSet();
        if (request.Tools.Any(x => !known.Contains(x.Id)))
        {
            ModelState.AddModelError(nameof(request.Tools), "Et af værktøjerne findes ikke på serveren. Hent siden igen.");
            return ValidationProblem(ModelState);
        }

        var tools = await mcpServers.UpdateToolsAsync(id, request.ToUpdateMcpToolDtos(), cancellationToken);
        if (tools is null)
        {
            return NotFound();
        }

        logger.LogAudit("UpdateMcpTools", $"McpServer:{id}", UserContext.Describe(User));
        return Ok(new UpdateToolsMcpServersResponseDto { Tools = tools.ToMcpToolItemDtos() });
    }
}
