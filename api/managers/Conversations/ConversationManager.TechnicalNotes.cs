using api.Data.Models;
using api.Managers.Conversations.Dtos;
using api.Managers.People;
using api.Repositories.People.Dtos;
using api.Tools.TechnicalNotes;

namespace api.Managers.Conversations;

/// <summary>
/// De automatiske tekniske noter. Når et svar er gemt, gemmer samtalen på den person, beskeden handler om:
/// <list type="bullet">
/// <item>de id'er, svaret har brugt i eksterne funktioner (TechnicalIdNotes, step 79),</item>
/// <item>de eksterne funktioner, der virkede, med navnene på deres argumenter, én note pr. MCP-server (TechnicalUsageNotes, step 85), så assistenten
/// næste gang ved, hvilke funktioner opgaven tog,</item>
/// <item>brugerens forklaring af, hvordan en opgave løses med en MCP-server (TechnicalExplanation, step 85), så brugeren ikke skal forklare det igen.
/// Ikke, når modellen selv har gemt en teknisk note i svaret.</item>
/// </list>
/// Personen er den ene person, beskeden nævner direkte (PersonMentions.Named), uden noget af brugerens eget ("mit blodsukker",
/// PersonMentions.MentionsOwnThing), eller kun brugeren selv. Siger beskeden kun "hun" eller "hendes", bruges den nyeste af brugerens op til
/// MaxPreviousTexts forrige beskeder, der nævner en person. Kun når Tekniske noter er tilgængelig og står til Tillad automatisk (ellers vil brugeren
/// godkende noterne), og ikke i møder. Skrives direkte med repositoriet med kilden Assistant, fordi managers ikke kalder hinanden (managers.md
/// regel 6). Værdierne og teksterne logges aldrig.
/// </summary>
public partial class ConversationManager
{
    /// <summary>Så mange af brugerens forrige beskeder ses der på, når beskeden kun siger "hun", "han" eller "hendes".</summary>
    private const int MaxPreviousTexts = 3;

    private async Task SaveTechnicalNotesAsync(Guid userId, string text, IReadOnlyList<string> previousUserTexts, List<AvailableTool> available,
        IReadOnlyList<ToolCallRecordDto> records)
    {
        if (available.FirstOrDefault(x => x.Tool.Name == TechnicalNotesTool.ToolName)?.Mode != ToolPermissionMode.Allow)
        {
            return;
        }

        var ids = TechnicalIdNotes.From(records);
        var usages = TechnicalUsageNotes.From(records);

        // Har modellen selv gemt en teknisk note i svaret, er forklaringen gemt med dens ord, og den skal ikke stå der to gange.
        var explanation = records.Any(x => x.Ok && x.Name == TechnicalNotesTool.SaveFunction)
            ? null
            : TechnicalExplanation.From(text, available.Select(x => (x.Function.Name, x.Tool.Source)).ToList());
        if (ids.Count == 0 && usages.Count == 0 && explanation is null)
        {
            return;
        }

        try
        {
            var register = await people.GetRegisterAsync(userId, CancellationToken.None);
            if (NotePerson(register, text, previousUserTexts) is not { } id)
            {
                logger.LogInformation("The answer has {Ids} ids, {Usages} servers and {Explanations} explanations for technical notes, but the message does not name exactly one person, so no note is saved",
                    ids.Count, usages.Count, explanation is null ? 0 : 1);
                return;
            }

            var technical = register.Facts.Where(x => x.Kind == PersonFactKind.Technical).ToList();
            var notes = technical.Where(x => x.PersonId == id).ToList();
            var others = technical.Where(x => x.PersonId != id).ToList();
            var (added, replaced) = (0, 0);

            foreach (var candidate in ids)
            {
                var (action, replaceId) = TechnicalIdNotes.Plan(candidate, notes, others);
                await ApplyAsync(action, replaceId, candidate.Text);
            }

            foreach (var candidate in usages)
            {
                var (action, replaceId, noteText) = TechnicalUsageNotes.Plan(candidate, notes);
                await ApplyAsync(action, replaceId, noteText);
            }

            if (explanation is not null)
            {
                var (action, replaceId) = TechnicalExplanation.Plan(explanation, notes);
                await ApplyAsync(action, replaceId, explanation.Text);
            }

            if (added + replaced > 0)
            {
                logger.LogInformation("Saved {Added} new and {Replaced} changed technical notes on a person ({Ids} ids, {Usages} servers, {Explanations} explanations)",
                    added, replaced, ids.Count, usages.Count, explanation is null ? 0 : 1);
            }

            async Task ApplyAsync(TechnicalIdNotes.Action action, Guid? replaceId, string noteText)
            {
                if (action == TechnicalIdNotes.Action.Replace &&
                    await people.UpdateFactAsync(userId, id, replaceId!.Value, noteText, CancellationToken.None) is { } updated)
                {
                    var index = notes.FindIndex(x => x.Id == updated.Id);
                    if (index >= 0)
                    {
                        notes[index] = updated;
                    }

                    replaced++;
                }
                else if (action == TechnicalIdNotes.Action.Add && notes.Count < PersonManager.MaxTechnicalNotesPerPerson &&
                         await people.AddFactAsync(userId, id, noteText, PersonFactSource.Assistant, PersonFactKind.Technical,
                             CancellationToken.None) is { } note)
                {
                    notes.Add(note);
                    added++;
                }
            }
        }
        catch (Exception ex)
        {
            // Noterne er en hjælp til næste gang. Svaret er gemt, så en fejl her må ikke gøre det fejlet.
            logger.LogWarning(ex, "Could not save the automatic technical notes");
        }
    }

    /// <summary>
    /// Personen, de automatiske tekniske noter gemmes på, eller null. previousTexts er brugerens forrige beskeder, nyeste først: siger beskeden kun
    /// "hun" eller "hendes", bruges den nyeste, der nævner en person direkte (»Hvad er min datters blodsukker?« → »Hvordan har det været?« → »Du skal
    /// bruge Dexcom til at hente hendes målinger.«).
    /// </summary>
    private static Guid? NotePerson(PersonRegisterDto register, string text, IReadOnlyList<string> previousTexts)
    {
        var named = PersonMentions.Named(register, text);
        foreach (var previous in previousTexts)
        {
            if (named.PersonIds.Count > 0 || named.AboutSelf)
            {
                break;
            }

            named = PersonMentions.Named(register, text, previous);
        }

        var ownThing = PersonMentions.MentionsOwnThing(register, text);
        return named switch
        {
            // "Send Sofie mit blodsukker": både Sofie og noget af brugerens eget, så vi ved ikke, hvis id'et er.
            { PersonIds.Count: 1, AboutSelf: false } when !ownThing => named.PersonIds[0],
            { PersonIds.Count: 0 } when named.AboutSelf || ownThing => register.People.FirstOrDefault(x => x.IsSelf)?.Id,
            _ => null
        };
    }
}
