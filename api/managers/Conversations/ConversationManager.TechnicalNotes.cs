using api.Data.Models;
using api.Managers.Conversations.Dtos;
using api.Managers.People;
using api.Tools.TechnicalNotes;

namespace api.Managers.Conversations;

/// <summary>
/// De automatiske tekniske noter (step 79): har et svar brugt et id i en ekstern funktion (TechnicalIdNotes), og nævner beskeden præcis én person
/// direkte (PersonMentions.Named) uden noget af brugerens eget ("mit blodsukker", PersonMentions.MentionsOwnThing), eller kun brugeren selv, gemmer samtalen id'et som en teknisk note på personen, så assistenten kan bruge det direkte
/// næste gang. Kun når Tekniske noter er tilgængelig og står til Tillad automatisk (ellers vil brugeren godkende noterne). En note om det samme
/// argument i den samme server rettes, når værdien er ny, og står værdien allerede i en teknisk note (også hos en anden person), gemmes intet.
/// Skrives direkte med repositoriet med kilden Assistant, fordi managers ikke kalder hinanden (managers.md regel 6). Værdierne logges aldrig.
/// </summary>
public partial class ConversationManager
{
    private async Task SaveTechnicalIdNotesAsync(Guid userId, string text, string? previousUserText, List<AvailableTool> available,
        IReadOnlyList<ToolCallRecordDto> records)
    {
        if (records.Count == 0 ||
            available.FirstOrDefault(x => x.Tool.Name == TechnicalNotesTool.ToolName)?.Mode != ToolPermissionMode.Allow)
        {
            return;
        }

        var candidates = TechnicalIdNotes.From(records);
        if (candidates.Count == 0)
        {
            return;
        }

        try
        {
            var register = await people.GetRegisterAsync(userId, CancellationToken.None);
            var named = PersonMentions.Named(register, text, previousUserText);
            var ownThing = PersonMentions.MentionsOwnThing(register, text);
            var personId = named switch
            {
                // "Send Sofie mit blodsukker": både Sofie og noget af brugerens eget, så vi ved ikke, hvis id'et er.
                { PersonIds.Count: 1, AboutSelf: false } when !ownThing => named.PersonIds[0],
                { PersonIds.Count: 0 } when named.AboutSelf || ownThing => register.People.FirstOrDefault(x => x.IsSelf)?.Id,
                _ => null
            };
            if (personId is not { } id)
            {
                logger.LogInformation("The answer used {Count} ids in external functions, but the message does not name exactly one person, so no note is saved",
                    candidates.Count);
                return;
            }

            var technical = register.Facts.Where(x => x.Kind == PersonFactKind.Technical).ToList();
            var notes = technical.Where(x => x.PersonId == id).ToList();
            var others = technical.Where(x => x.PersonId != id).ToList();
            var (added, replaced) = (0, 0);
            foreach (var candidate in candidates)
            {
                var (action, replaceId) = TechnicalIdNotes.Plan(candidate, notes, others);
                if (action == TechnicalIdNotes.Action.Replace &&
                    await people.UpdateFactAsync(userId, id, replaceId!.Value, candidate.Text, CancellationToken.None) is { } updated)
                {
                    notes[notes.FindIndex(x => x.Id == updated.Id)] = updated;
                    replaced++;
                }
                else if (action == TechnicalIdNotes.Action.Add && notes.Count < PersonManager.MaxTechnicalNotesPerPerson &&
                         await people.AddFactAsync(userId, id, candidate.Text, PersonFactSource.Assistant, PersonFactKind.Technical,
                             CancellationToken.None) is { } note)
                {
                    notes.Add(note);
                    added++;
                }
            }

            if (added + replaced > 0)
            {
                logger.LogInformation("Saved {Added} new and {Replaced} changed technical notes with ids from external functions on a person",
                    added, replaced);
            }
        }
        catch (Exception ex)
        {
            // Noterne er en hjælp til næste gang. Svaret er gemt, så en fejl her må ikke gøre det fejlet.
            logger.LogWarning(ex, "Could not save the technical notes with ids from external functions");
        }
    }
}
