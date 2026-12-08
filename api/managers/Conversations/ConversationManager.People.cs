using api.Data.Models;
using api.Infrastructure.AiAdapters.Dtos;
using api.Managers.People;
using api.Repositories.Conversations.Dtos;
using api.Repositories.People.Dtos;
using api.Repositories.UserSettings.Dtos;
using api.Tools.PeopleFinding;
using api.Tools.PeopleReading;
using api.Tools.PersonCreating;
using api.Tools.PersonFactAdding;
using api.Tools.TechnicalNotes;

namespace api.Managers.Conversations;

/// <summary>
/// Personregistret i samtalen (step 75). Med Læring og hukommelse står én linje om brugeren (navn og alder, når en person har Det er mig) i
/// konteksten før brugerens besked, og kun de personer, beskeden handler om (PersonMentions, højst 6), med relationen til brugeren, alderen,
/// kaldenavnene, relationerne til andre og oplysningerne (de oplysninger, der passer til beskeden, først) inden for ca. 8 % af kontekstvinduet.
/// Med beskedens embedding (step 76) findes personerne også ud fra oplysninger, der betyder det samme som beskeden uden de samme ord, og de
/// oplysninger står først.
/// Assistentens tekniske noter (step 78) står efter oplysningerne for de samme personer.
/// Brugerens egne oplysninger kommer kun med, når beskeden handler om brugeren. Resten findes med Find person og Vis person. Registret er
/// brugerens egne data og ikke indhold udefra, og det giver ingen kilder i chatten. Hentes direkte fra repositoriet, fordi managers ikke kalder
/// hinanden (managers.md regel 6).
/// </summary>
public partial class ConversationManager
{
    /// <summary>Personværktøjerne, der er slået fra uden Læring og hukommelse.</summary>
    private static readonly string[] PeopleToolNames =
        [PeopleFindingTool.ToolName, PeopleReadingTool.ToolName, PersonFactAddingTool.ToolName, PersonCreatingTool.ToolName, TechnicalNotesTool.ToolName];

    /// <summary>Højst så mange oplysninger, der ligner beskeden, bruges til at finde personerne (step 76).</summary>
    private const int MaxSimilarFacts = 8;

    private async Task<string> PeopleContextAsync(Guid userId, string? text, string? previousUserText, AiQueryVectorDto? vector,
        UserSettingDto settings, int contextLength, bool canLookUp, CancellationToken cancellationToken)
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

        // Oplysninger, der betyder det samme som beskeden (step 76). Uden vektor (tale, møder, ingen rolle Embeddings) kun ordene.
        var similar = vector is null || register.Facts.Count == 0
            ? []
            : (await people.GetSimilarFactsAsync(userId, vector, MaxSimilarFacts, cancellationToken)).Select(x => x.FactId).ToList();
        var mentions = PersonMentions.Find(register, text, previousUserText, similar);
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
        var facts = register.Facts.Where(x => x.Kind == PersonFactKind.Fact).ToLookup(x => x.PersonId);
        var notes = register.Facts.Where(x => x.Kind == PersonFactKind.Technical).ToLookup(x => x.PersonId);
        var similarRank = mentions.SimilarFactIds.Select((id, index) => (id, index)).ToDictionary(x => x.id, x => x.index);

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
            // De oplysninger, der passer til beskeden, først: dem, der ligner beskeden (bedst først), så dem med beskedens ord, ellers den
            // rækkefølge, de er skrevet i.
            facts[person.Id]
                .OrderBy(x => similarRank.TryGetValue(x.Id, out var rank) ? rank
                    : mentions.Words.Any(w => PersonMentions.ContentWords(x.Text).Any(f => PersonMentions.SameWord(w, f))) ? int.MaxValue - 1
                    : int.MaxValue)
                .Select(x => x.Text)
                .ToList(),
            // Step 78: assistentens tekniske noter i den samme rækkefølge.
            notes[person.Id]
                .OrderBy(x => similarRank.TryGetValue(x.Id, out var rank) ? rank
                    : mentions.Words.Any(w => PersonMentions.ContentWords(x.Text).Any(f => PersonMentions.SameWord(w, f))) ? int.MaxValue - 1
                    : int.MaxValue)
                .Select(x => x.Text)
                .ToList());

        var mentioned = mentions.PersonIds.Where(byId.ContainsKey).Select(x => Person(byId[x])).ToList();
        return ConversationPromptBuilder.BuildPeopleContext(self is null ? null : Person(self), mentions.AboutSelf, mentioned,
            ConversationPromptBuilder.PeopleBudgetChars(contextLength), canLookUp);
    }

    /// <summary>
    /// Beder beskeden om at gemme en oplysning eller en teknisk note på en person (step 79, PersonWriteTask)? IsRequest er sand, når den gør, også når
    /// funktionen ikke er tilgængelig, så beskeden aldrig bliver en dokumentopgave. Task er opgaven, når en af funktionerne er tilgængelig. Kun med
    /// Læring og hukommelse. Personen skal være nævnt direkte (PersonMentions.Named: navn, kaldenavn, relationsord, brugeren selv eller "hun" og "han"
    /// efter en besked om personen) eller med et relationsord, registret ikke har endnu, medmindre beskeden nævner personregistret.
    /// </summary>
    private async Task<(WriteTask? Task, bool IsRequest)> PersonWriteTaskAsync(Guid userId, string text, string? previousUserText,
        UserSettingDto settings, List<AvailableTool> available, CancellationToken cancellationToken)
    {
        var sources = available.Select(x => x.Tool.Source).ToList();
        if (!settings.LearningAndMemory || PersonWriteTask.Detect(text, mentionsPerson: true, sources) == PersonWriteKind.None)
        {
            return (null, false);
        }

        var register = await people.GetRegisterAsync(userId, cancellationToken);
        var named = PersonMentions.Named(register, text, previousUserText);
        var mentionsPerson = named.PersonIds.Count > 0 || named.AboutSelf || PersonMentions.HasRelationWord(text);
        var kind = PersonWriteTask.Detect(text, mentionsPerson, sources);
        if (kind == PersonWriteKind.None)
        {
            return (null, false);
        }

        var task = PersonWriteTask.For(text, mentionsPerson, available.Select(x => x.Function.Name).ToList(), sources);
        logger.LogInformation("The message asks to save on a person ({Kind}), so it is not a document task: {Outcome}", kind,
            task is null ? "the person functions are not available" : $"the model gets the nudge for {task.Function}");
        return (task, true);
    }

    /// <summary>Brugerens forrige besked før beskeden userMessageId (til "hun" og "han" i PersonMentions), eller null.</summary>
    private static string? PreviousUserText(IReadOnlyList<ConversationMessageDto> history, Guid userMessageId) =>
        PreviousUserTexts(history, userMessageId, 1).FirstOrDefault();

    /// <summary>Brugerens højst max forrige beskeder før beskeden userMessageId, nyeste først (step 85).</summary>
    private static List<string> PreviousUserTexts(IReadOnlyList<ConversationMessageDto> history, Guid userMessageId, int max)
    {
        var texts = new List<string>();
        var index = history.ToList().FindIndex(x => x.Id == userMessageId);
        for (var i = (index < 0 ? history.Count : index) - 1; i >= 0 && texts.Count < max; i--)
        {
            if (history[i].Role == ConversationRoles.User && !string.IsNullOrWhiteSpace(history[i].Content))
            {
                texts.Add(history[i].Content);
            }
        }

        return texts;
    }
}
