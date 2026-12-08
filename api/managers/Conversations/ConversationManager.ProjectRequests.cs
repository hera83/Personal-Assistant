using System.Text.Json;
using api.Infrastructure.AiAdapters.Dtos;
using api.Managers.Projects;
using api.Repositories.Conversations.Dtos;
using api.Tools.ProjectCreating;
using api.Tools.ProjectOpening;

namespace api.Managers.Conversations;

/// <summary>
/// Projekter i assistenten (step 68): "Hej, jeg ønsker at arbejde på projektet Vagtplanlægning". Beder beskeden om at arbejde på et projekt
/// (ProjectRequest), og findes navnet sikkert blandt brugerens projekter (ProjectNames), kalder samtalen selv open_project, før modellen svarer, så
/// samtalen gemmes under projektet, siden viser det, og modellen har projektbeskrivelsen i samme svar. Kaldet går gennem de samme tilladelser og den
/// samme bekræftelse som modellens egne kald. Ligner flere projekter, eller findes intet, er svaret et fast spørgsmål uden et kald til modellen, og
/// brugerens svar på det åbner eller opretter projektet på samme måde. gemma4:e4b-it-qat kalder ikke funktioner pålideligt (step 19, 38 og 65).
/// </summary>
public partial class ConversationManager
{
    /// <summary>Det, en besked om et projekt giver: et kald, samtalen selv laver før modellen, eller et fast svar uden modellen.</summary>
    private sealed record ProjectRequestPlan(AiToolCallDto? Call, string? Reply)
    {
        public static readonly ProjectRequestPlan None = new(null, null);

        public bool IsRequest => Call is not null || Reply is not null;
    }

    private async Task<ProjectRequestPlan> ProjectRequestPlanAsync(Guid userId, string text, string? previousAssistantText,
        IReadOnlyList<AvailableTool> available, CancellationToken cancellationToken)
    {
        var canOpen = available.Any(x => x.Function.Name == ProjectOpeningTool.FunctionName);
        var canCreate = available.Any(x => x.Function.Name == ProjectCreatingTool.FunctionName);
        if (!canOpen)
        {
            return ProjectRequestPlan.None;
        }

        // Svaret på "Skal jeg oprette det?": et ja opretter projektet (Opret projekt spørger som standard på et kort).
        if (canCreate && ProjectRequest.CreateQuestionName(previousAssistantText) is { } createName && SpeechConfirmation.Parse(text) == true)
        {
            logger.LogInformation("The user answered yes to creating a project, so create_project is called");
            return new ProjectRequestPlan(Call(ProjectCreatingTool.FunctionName, new { name = createName }), null);
        }

        // Svaret på "Mente du projektet »A« eller »B«?": det valgte projekt åbnes.
        var suggested = ProjectRequest.SuggestedNames(previousAssistantText);
        if (suggested.Count > 0 && ProjectRequest.Choice(text, suggested) is { } chosen)
        {
            logger.LogInformation("The user chose one of the suggested projects, so open_project is called");
            return new ProjectRequestPlan(Call(ProjectOpeningTool.FunctionName, new { project = chosen }), null);
        }

        // Navnet efter ordet projekt ("arbejde på projektet Vagtplanlægning"), ellers foran det ("arbejde videre på vagt planlægning projektet",
        // step 71). Navnet foran bruges kun, når det ligner et af brugerens projekter, fordi teksten foran "projektet" oftere er noget andet.
        var name = ProjectRequest.Name(text);
        var nameBefore = false;
        if (name is null && ProjectRequest.NameBefore(text) is { } before)
        {
            name = before;
            nameBefore = true;
        }

        if (name is null)
        {
            return ProjectRequestPlan.None;
        }

        var all = await projects.GetAllAsync(userId, cancellationToken);
        var found = ProjectNames.Resolve(all, name);
        if (found.Project is { } match)
        {
            logger.LogInformation("The message asks to work on a project, and the name is {Kind}, so open_project is called", match.Kind);
            return new ProjectRequestPlan(Call(ProjectOpeningTool.FunctionName, new { project = match.Project.Name }), null);
        }

        if (nameBefore && found.Suggestions.Count == 0)
        {
            return ProjectRequestPlan.None;
        }

        if (found.Suggestions.Count > 0)
        {
            logger.LogInformation("The message asks to work on a project, and {Count} projects are similar, so the user is asked", found.Suggestions.Count);
            return new ProjectRequestPlan(null, ProjectNames.Question(found.Suggestions));
        }

        var shortName = ProjectRequest.ShortName(name);
        logger.LogInformation("The message asks to work on a project that does not exist, so the user is asked");
        return new ProjectRequestPlan(null, canCreate
            ? ProjectRequest.CreateQuestion(shortName)
            : all.Count == 0
                ? $"Du har intet projekt, der hedder »{shortName}«, og du har ingen projekter endnu."
                : $"Du har intet projekt, der hedder »{shortName}«. Dine projekter er {string.Join(", ", all.Take(10).Select(x => x.Name))}.");
    }

    /// <summary>
    /// Den sidste udvej i en skriveopgave (WriteTask: projektbeskrivelsen og noten i step 71, oplysningen og den tekniske note på en person i step 79):
    /// modellen skriver argumenterne som JSON, og det bliver et kald af opgavens funktion, som svaret kører med de samme tilladelser og den samme
    /// bekræftelse, eller null.
    /// </summary>
    private Task<AiToolCallDto?> WriteTaskCallAsync(AnswerRun run, WriteTask task, string roundText, List<AiToolDefinitionDto> definitions,
        CancellationToken cancellationToken) =>
        DraftCallAsync(run, roundText, definitions, task.Instruction, task.Schema, task.MaxTokens, task.Function, task.Parse, cancellationToken);

    private static AiToolCallDto Call(string function, object arguments) => new()
    {
        Id = $"project_call_{Guid.NewGuid():N}",
        Name = function,
        Arguments = JsonSerializer.SerializeToElement(arguments)
    };
}
