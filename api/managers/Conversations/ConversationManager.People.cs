using api.Data.Models;
using api.Managers.People;
using api.Repositories.Conversations.Dtos;
using api.Repositories.People.Dtos;
using api.Repositories.UserSettings.Dtos;
using api.Tools.PeopleFinding;
using api.Tools.PeopleReading;
using api.Tools.PersonCreating;
using api.Tools.PersonFactAdding;

namespace api.Managers.Conversations;

/// <summary>
/// Personregistret i samtalen (step 75). Med Læring og hukommelse står én linje om brugeren (navn og alder, når en person har Det er mig) i
/// konteksten før brugerens besked, og kun de personer, beskeden handler om (PersonMentions, højst 6), med relationen til brugeren, alderen,
/// kaldenavnene, relationerne til andre og oplysningerne (de oplysninger, der passer til beskeden, først) inden for ca. 8 % af kontekstvinduet.
/// Brugerens egne oplysninger kommer kun med, når beskeden handler om brugeren. Resten findes med Find person og Vis person. Registret er
/// brugerens egne data og ikke indhold udefra, og det giver ingen kilder i chatten. Hentes direkte fra repositoriet, fordi managers ikke kalder
/// hinanden (managers.md regel 6).
/// </summary>
public partial class ConversationManager
{
    /// <summary>Personværktøjerne, der er slået fra uden Læring og hukommelse.</summary>
    private static readonly string[] PeopleToolNames =
        [PeopleFindingTool.ToolName, PeopleReadingTool.ToolName, PersonFactAddingTool.ToolName, PersonCreatingTool.ToolName];

    private async Task<string> PeopleContextAsync(Guid userId, string? text, string? previousUserText, UserSettingDto settings, int contextLength,
        bool canLookUp, CancellationToken cancellationToken)
    {
        if (!settings.LearningAndMemory)
        {
            return string.Empty;
        }

        var register = await people.GetRegisterAsync(userId, cancellationToken);
        if (register.People.Count == 0)
        {
            return string.Empty;
        }

        var mentions = PersonMentions.Find(register, text, previousUserText);
        var self = register.People.FirstOrDefault(x => x.IsSelf);
        if (self is null && mentions.PersonIds.Count == 0)
        {
            return string.Empty;
        }

        var today = PersonTexts.Today(timeProvider.GetUtcNow().UtcDateTime, timeProvider.LocalTimeZone);
        var byId = register.People.ToDictionary(x => x.Id);
        var toSelf = PersonMentions.RelationsToSelf(register)
            .GroupBy(x => x.OtherPersonId)
            .ToDictionary(x => x.Key, x => x.First().Word);
        var facts = register.Facts.ToLookup(x => x.PersonId);

        ConversationPromptBuilder.PeopleContextPerson Person(PersonDto person) => new(
            person.Name,
            toSelf.GetValueOrDefault(person.Id) is { Length: > 0 } word ? word : null,
            PersonTexts.Age(person.BirthDate, today),
            person.Aliases,
            // Relationerne til andre end brugeren som sætninger ("Emma er Sofies veninde"), set fra den anden, så personen står først.
            register.Relations
                .Where(x => (x.PersonId == person.Id || x.RelatedPersonId == person.Id) && (self is null ||
                            (x.PersonId != self.Id && x.RelatedPersonId != self.Id)))
                .Select(x => PersonTexts.View(x, x.PersonId == person.Id ? x.RelatedPersonId : x.PersonId, byId).Sentence)
                .ToList(),
            // De oplysninger, der passer til beskeden, først, ellers den rækkefølge, de er skrevet i.
            facts[person.Id]
                .OrderByDescending(x => mentions.Words.Any(w => PersonMentions.ContentWords(x.Text).Any(f => PersonMentions.SameWord(w, f))))
                .Select(x => x.Text)
                .ToList());

        var mentioned = mentions.PersonIds.Where(byId.ContainsKey).Select(x => Person(byId[x])).ToList();
        return ConversationPromptBuilder.BuildPeopleContext(self is null ? null : Person(self), mentions.AboutSelf, mentioned,
            ConversationPromptBuilder.PeopleBudgetChars(contextLength), canLookUp);
    }

    /// <summary>Brugerens forrige besked før beskeden userMessageId (til "hun" og "han" i PersonMentions), eller null.</summary>
    private static string? PreviousUserText(IReadOnlyList<ConversationMessageDto> history, Guid userMessageId)
    {
        var index = history.ToList().FindIndex(x => x.Id == userMessageId);
        for (var i = (index < 0 ? history.Count : index) - 1; i >= 0; i--)
        {
            if (history[i].Role == ConversationRoles.User && !string.IsNullOrWhiteSpace(history[i].Content))
            {
                return history[i].Content;
            }
        }

        return null;
    }
}
