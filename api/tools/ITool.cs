using System.Text.Json;
using api.Data.Models;
using Microsoft.Extensions.AI;

namespace api.Tools;

/// <summary>
/// Et værktøj, sprogmodellen kan kalde (tools.md). Funktionerne er AIFunction fra Microsoft.Extensions.AI, ligesom værktøjer
/// fra eksterne MCP-servere. Værktøjer står på niveau med controllere og kaldes kun af samtale-manageren via ToolRegistry.
/// </summary>
public interface ITool
{
    /// <summary>Navnet i tilladelserne og adgangsloggen, fx "calculator". Ændres aldrig, fordi tilladelserne er gemt under det.</summary>
    string Name { get; }

    /// <summary>Navnet, brugeren ser, fx "Lommeregner".</summary>
    string DisplayName { get; }

    /// <summary>Hvad værktøjet kan, på dansk, til siden Funktioner.</summary>
    string Description { get; }

    ToolEffect Effect { get; }

    /// <summary>
    /// Tilladelsen, når brugeren ikke har valgt (tools.md regel 8): Tillad automatisk for Read og Spørg altid for Change, medmindre værktøjet
    /// har en anden standard, fx Opret påmindelse, der kun opretter noget til brugeren selv.
    /// </summary>
    ToolPermissionMode DefaultMode => ToolPermissionRules.Default(Effect);

    /// <summary>Henter værktøjet indhold udefra (mail, websider, dokumenter, eksterne MCP-servere)? Så kræver værktøjer med Effect = Change bekræftelse resten af samtalen.</summary>
    bool ReturnsExternalContent { get; }

    /// <summary>
    /// Kræver værktøjet bekræftelse, når samtalen har fået indhold udefra og Effect = Change (reglen mod prompt injection)? Standarden er ja.
    /// Kun værktøjer, som en administrator selv har aktiveret enkeltvis (eksterne MCP-servere), er undtaget, og brugeren kan stadig vælge Spørg altid.
    /// </summary>
    bool ConfirmAfterExternalContent => true;

    /// <summary>Funktionerne, modellen kan kalde, med navn, beskrivelse og JSON-skema.</summary>
    IReadOnlyList<AIFunction> Functions { get; }

    /// <summary>Hvad et kald vil gøre, på dansk, til bekræftelseskortet. null giver værktøjets navn og argumenterne.</summary>
    string? DescribeCall(string function, JsonElement arguments);

    /// <summary>
    /// Som DescribeCall, men kan slå op, hvad kaldet gælder (fx mailens emne og modtagere, step 20), så brugeren kan se det på bekræftelseskortet.
    /// Samtale-manageren kalder denne. Standarden er DescribeCall.
    /// </summary>
    ValueTask<string?> DescribeCallAsync(string function, JsonElement arguments, ToolContext context, CancellationToken cancellationToken) =>
        ValueTask.FromResult(DescribeCall(function, arguments));

    /// <summary>
    /// Kræver hvert kald bekræftelse, uanset brugerens tilladelse (tools.md regel 8)? For værktøjer, der sender noget ud af appen eller sletter
    /// noget i et eksternt system, fx Send mail (step 20). Brugeren kan så kun vælge Spørg altid eller Slået fra.
    /// </summary>
    bool AlwaysConfirm => false;

    /// <summary>Kan brugeren bruge værktøjet? Fx mail-værktøjerne kun for postkassens ejer (step 20). Andre brugere får det ikke med til modellen.</summary>
    ValueTask<bool> IsAvailableAsync(Guid userId, CancellationToken cancellationToken) => ValueTask.FromResult(true);

    /// <summary>Hvor værktøjet kommer fra, fx navnet på en ekstern MCP-server. null for de indbyggede.</summary>
    string? Source => null;
}
