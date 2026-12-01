using api.Dtos.WebSearch;
using api.Infrastructure.Authentication;
using api.Infrastructure.Connections;
using api.Infrastructure.Logging;
using api.Managers.Connections.Interfaces;
using api.Repositories.WebSearchProviders.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace api.Controllers;

/// <summary>
/// Søgetjenesten til websøgning (Indstillinger → Websøgning i web, connections.md). Kun administratorer. Ændringer og tests står i
/// adgangsloggen (connections.md regel 8). Selve søgningen sker i værktøjet Søg på nettet.
/// </summary>
[ApiController]
[Route("[controller]/[action]")]
[Authorize(Policy = AuthorizationPolicies.AdminUser)]
public class WebSearchController(
    IWebSearchProviderRepository webSearchProviders,
    IConnectionsManager connectionsManager,
    ILogger<WebSearchController> logger) : ControllerBase
{
    private const string InvalidBaseUrlMessage = "Adressen skal være en http- eller https-adresse uden brugernavn, adgangskode og query, fx http://server:8888.";

    [HttpGet]
    public async Task<ActionResult<GetWebSearchResponseDto>> Get(CancellationToken cancellationToken) =>
        Ok((await webSearchProviders.GetAsync(cancellationToken)).ToGetWebSearchResponseDto());

    [HttpPut]
    public async Task<ActionResult<SaveWebSearchResponseDto>> Save(SaveWebSearchRequestDto request, CancellationToken cancellationToken)
    {
        if (!ConnectionAddress.TryNormalizeHttpUrl(request.BaseUrl, out var baseUrl))
        {
            ModelState.AddModelError(nameof(request.BaseUrl), InvalidBaseUrlMessage);
        }

        if (request.ApiKeyChange == "Replace" && string.IsNullOrWhiteSpace(request.NewApiKey))
        {
            ModelState.AddModelError(nameof(request.NewApiKey), "Skriv den nye nøgle, eller behold den gamle.");
        }

        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var provider = await webSearchProviders.SaveAsync(request.ToSaveWebSearchProviderDto(baseUrl), cancellationToken);
        logger.LogAudit("UpdateWebSearch", $"WebSearch:{provider.Id}", UserContext.Describe(User));
        return Ok(provider.ToSaveWebSearchResponseDto());
    }

    [HttpDelete]
    public async Task<IActionResult> Delete(CancellationToken cancellationToken)
    {
        if (!await webSearchProviders.DeleteAsync(cancellationToken))
        {
            return NotFound();
        }

        logger.LogAudit("DeleteWebSearch", "WebSearch:-", UserContext.Describe(User));
        return NoContent();
    }

    /// <summary>Test forbindelse: /config og en testsøgning. Svarer 200 med Ok og Message, også når søgetjenesten ikke svarer.</summary>
    [HttpPost]
    public async Task<ActionResult<TestWebSearchResponseDto>> Test(CancellationToken cancellationToken)
    {
        var result = await connectionsManager.TestWebSearchAsync(cancellationToken);
        if (result is null)
        {
            return NotFound();
        }

        logger.LogAudit("TestWebSearch", "WebSearch:-", UserContext.Describe(User));
        return Ok(result.ToTestWebSearchResponseDto());
    }
}
