using Microsoft.AspNetCore.Mvc;
using web.Extensions;
using web.Services.AssistantApi.Dtos.Common;
using web.Services.AssistantApi.Dtos.People;
using web.Services.AssistantApi.Interfaces;
using web.ViewModels.People;

namespace web.Controllers;

/// <summary>
/// Personregistret (step 74): fanen Personregister på siden Hukommelse. Listen med brugeren selv øverst, Ny person, personens side med
/// oplysninger, tekniske noter (step 80) og relationer, rettelse og sletning. Alt ligger i api (step 73) og gælder den indloggede bruger. id er altid personens id, og
/// ændringer uden egen side går tilbage til personens side med beskeden som toast (Post/Redirect/Get).
/// </summary>
public class PeopleController(IAssistantApiService assistantApi) : Controller
{
    private const string MessageKey = "People.Message";
    private const string ErrorKey = "People.Error";

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View(Value(await assistantApi.GetPeopleAsync(cancellationToken)).ToIndexPeopleViewModel(TempData[MessageKey] as string, TempData[ErrorKey] as string));

    /// <summary>Ny person. ?selv=true er Opret dig selv: Det er mig er sat på forhånd.</summary>
    [HttpGet]
    public async Task<IActionResult> New(bool selv, CancellationToken cancellationToken) =>
        View(new NewPeopleViewModel { IsSelf = selv }.Refill(await HasSelfAsync(cancellationToken)));

    [HttpPost]
    public async Task<IActionResult> New(NewPeopleViewModel model, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            var result = await assistantApi.CreatePersonAsync(model.ToCreatePersonRequestDto(), cancellationToken);
            if (result.IsSuccess)
            {
                var person = Value(result);
                TempData[MessageKey] = person.IsSelf ? "Du er oprettet i personregistret." : $"{person.Name} er oprettet.";
                return RedirectToAction(nameof(Details), new { id = person.Id });
            }

            // Hvem er personen for dig? vises kun, når du selv er i registret. Ellers står fejl om relationen øverst i formularen.
            var hasSelf = await HasSelfAsync(cancellationToken);
            string[] relationFields = hasSelf ? [nameof(model.RelationToSelf), nameof(model.RelationToSelfLabel)] : [];
            AddErrors(result, [nameof(model.Name), nameof(model.Aliases), nameof(model.Gender), nameof(model.BirthDate), nameof(model.IsSelf),
                nameof(model.Facts), .. relationFields]);
            return View(model.Refill(hasSelf));
        }

        return View(model.Refill(await HasSelfAsync(cancellationToken)));
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        var result = await assistantApi.GetPersonAsync(id, cancellationToken);
        if (result.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        var people = Value(await assistantApi.GetPeopleAsync(cancellationToken));
        return View(Value(result).ToDetailsPeopleViewModel(people, TempData[MessageKey] as string, TempData[ErrorKey] as string));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var result = await assistantApi.GetPersonAsync(id, cancellationToken);
        return result.Outcome == ApiOutcome.NotFound ? NotFound() : View(Value(result).ToEditPeopleViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> Edit(Guid id, EditPeopleViewModel model, CancellationToken cancellationToken)
    {
        model.Id = id;
        if (!ModelState.IsValid)
        {
            return View(model.Refill());
        }

        var result = await assistantApi.UpdatePersonAsync(id, model.ToUpdatePersonRequestDto(), cancellationToken);
        if (result.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        if (!result.IsSuccess)
        {
            AddErrors(result, nameof(model.Name), nameof(model.Aliases), nameof(model.Gender), nameof(model.BirthDate), nameof(model.IsSelf));
            return View(model.Refill());
        }

        TempData[MessageKey] = "Personen er gemt.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await assistantApi.DeletePersonAsync(id, cancellationToken);
        if (result.Outcome == ApiOutcome.NotFound)
        {
            TempData[ErrorKey] = "Personen findes ikke længere.";
        }
        else
        {
            Value(result);
            TempData[MessageKey] = "Personen er slettet med oplysningerne og relationerne.";
        }

        return RedirectToAction(nameof(Index));
    }

    /// <summary>Tilføj oplysning på personens side. Fejl står som toast på siden.</summary>
    [HttpPost]
    public async Task<IActionResult> AddFact(Guid id, [Bind(Prefix = nameof(DetailsPeopleViewModel.NewFact))] AddFactPeopleViewModel model,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            TempData[ErrorKey] = FirstError();
            return BackToDetails(id);
        }

        return Done(id, await assistantApi.AddPersonFactAsync(id, model.ToPersonFactRequestDto(), cancellationToken), "Oplysningen er gemt.");
    }

    [HttpGet]
    public async Task<IActionResult> EditFact(Guid id, Guid factId, CancellationToken cancellationToken)
    {
        var result = await assistantApi.GetPersonAsync(id, cancellationToken);
        if (result.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        var person = Value(result);
        var fact = person.Facts.FirstOrDefault(x => x.Id == factId);
        return fact is null ? NotFound() : View(fact.ToEditFactPeopleViewModel(person));
    }

    [HttpPost]
    public async Task<IActionResult> EditFact(Guid id, EditFactPeopleViewModel model, CancellationToken cancellationToken)
    {
        model.Id = id;
        if (ModelState.IsValid &&
            await UpdateFactAsync(id, model.FactId, model.ToPersonFactRequestDto(), "Oplysningen er gemt.", "Oplysningen står allerede på personen.",
                cancellationToken) is { } done)
        {
            return done;
        }

        if (await PersonNameAsync(id, cancellationToken) is not { } name)
        {
            return NotFound();
        }

        model.PersonName = name;
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> DeleteFact(Guid id, Guid factId, CancellationToken cancellationToken) =>
        Done(id, await assistantApi.DeletePersonFactAsync(id, factId, cancellationToken), "Oplysningen er slettet.", "Oplysningen findes ikke længere.");

    /// <summary>
    /// Tilføj teknisk note på personens side (step 80): et tip til assistenten, fx et id i en tjeneste. Samme endpoint i api som oplysninger
    /// med slagsen Technical. Fejl står som toast på siden.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> AddTechnicalNote(Guid id,
        [Bind(Prefix = nameof(DetailsPeopleViewModel.NewTechnicalNote))] AddTechnicalNotePeopleViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            TempData[ErrorKey] = FirstError();
            return BackToDetails(id);
        }

        return Done(id, await assistantApi.AddPersonFactAsync(id, model.ToPersonFactRequestDto(), cancellationToken), "Den tekniske note er gemt.");
    }

    [HttpGet]
    public async Task<IActionResult> EditTechnicalNote(Guid id, Guid noteId, CancellationToken cancellationToken)
    {
        var result = await assistantApi.GetPersonAsync(id, cancellationToken);
        if (result.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        var person = Value(result);
        var note = person.TechnicalNotes.FirstOrDefault(x => x.Id == noteId);
        return note is null ? NotFound() : View(note.ToEditTechnicalNotePeopleViewModel(person));
    }

    [HttpPost]
    public async Task<IActionResult> EditTechnicalNote(Guid id, EditTechnicalNotePeopleViewModel model, CancellationToken cancellationToken)
    {
        model.Id = id;
        if (ModelState.IsValid &&
            await UpdateFactAsync(id, model.NoteId, model.ToPersonFactRequestDto(), "Den tekniske note er gemt.",
                "Den tekniske note står allerede på personen.", cancellationToken) is { } done)
        {
            return done;
        }

        if (await PersonNameAsync(id, cancellationToken) is not { } name)
        {
            return NotFound();
        }

        model.PersonName = name;
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> DeleteTechnicalNote(Guid id, Guid noteId, CancellationToken cancellationToken) =>
        Done(id, await assistantApi.DeletePersonFactAsync(id, noteId, cancellationToken), "Den tekniske note er slettet.",
            "Den tekniske note findes ikke længere.");

    /// <summary>Tilføj relation på personens side: den valgte person er Type for personen. Fejl står som toast på siden.</summary>
    [HttpPost]
    public async Task<IActionResult> AddRelation(Guid id, [Bind(Prefix = nameof(DetailsPeopleViewModel.NewRelation))] AddRelationPeopleViewModel model,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            TempData[ErrorKey] = FirstError();
            return BackToDetails(id);
        }

        var result = await assistantApi.AddPersonRelationAsync(id, model.ToAddPersonRelationRequestDto(), cancellationToken);
        return Done(id, result, result.IsSuccess ? $"Relationen er gemt: {result.Value?.Sentence}." : null, "Personen findes ikke længere.");
    }

    [HttpPost]
    public async Task<IActionResult> DeleteRelation(Guid id, Guid relationId, CancellationToken cancellationToken) =>
        Done(id, await assistantApi.DeletePersonRelationAsync(id, relationId, cancellationToken), "Relationen er slettet.", "Relationen findes ikke længere.");

    /// <summary>
    /// Gemmer en rettet oplysning eller teknisk note (api's UpdateFact gælder begge). Lykkes det, går den tilbage til personens side med
    /// beskeden, og 404 giver statussiden. Ellers står fejlen ved feltet Text, og null betyder, at formularen skal vises igen.
    /// </summary>
    private async Task<IActionResult?> UpdateFactAsync(Guid id, Guid factId, PersonFactRequestDto request, string saved, string duplicate,
        CancellationToken cancellationToken)
    {
        var result = await assistantApi.UpdatePersonFactAsync(id, factId, request, cancellationToken);
        if (result.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        if (result.IsSuccess)
        {
            TempData[MessageKey] = saved;
            return BackToDetails(id);
        }

        if (result.Outcome == ApiOutcome.Conflict)
        {
            ModelState.AddModelError(nameof(PersonFactRequestDto.Text), result.Message ?? duplicate);
        }
        else
        {
            AddErrors(result, nameof(PersonFactRequestDto.Text));
        }

        return null;
    }

    /// <summary>Personens navn til en formular, der vises igen, eller null, når personen ikke findes længere.</summary>
    private async Task<string?> PersonNameAsync(Guid id, CancellationToken cancellationToken)
    {
        var person = await assistantApi.GetPersonAsync(id, cancellationToken);
        return person.Outcome == ApiOutcome.NotFound ? null : Value(person).Name;
    }

    private async Task<bool> HasSelfAsync(CancellationToken cancellationToken) =>
        Value(await assistantApi.GetPeopleAsync(cancellationToken)).People.Any(x => x.IsSelf);

    private RedirectToActionResult BackToDetails(Guid id) => RedirectToAction(nameof(Details), new { id });

    /// <summary>
    /// En handling uden egen side: tilbage til personens side med beskeden. 400 og 409 fra api står som fejl på siden. 404 er en fejl på
    /// siden (notFound), eller "findes ikke", når personen selv mangler (notFound null).
    /// </summary>
    private IActionResult Done(Guid id, ApiResult result, string? message, string? notFound = null)
    {
        switch (result.Outcome)
        {
            case ApiOutcome.NotFound when notFound is null:
                return NotFound();
            case ApiOutcome.NotFound:
                TempData[ErrorKey] = notFound;
                break;
            case ApiOutcome.BadRequest or ApiOutcome.Conflict:
                TempData[ErrorKey] = result.Errors.Values.SelectMany(x => x).FirstOrDefault() ?? result.Message ?? "Det kan ikke lade sig gøre lige nu.";
                break;
            default:
                Value(result);
                if (message is not null)
                {
                    TempData[MessageKey] = message;
                }

                break;
        }

        return BackToDetails(id);
    }

    private string FirstError() =>
        ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage).FirstOrDefault() ?? "Udfyld feltet.";

    /// <summary>
    /// Valideringsfejl (400) vises ved felterne, og fejl ved felter, formularen ikke viser, øverst. 409 (dubletter, grænser og en relation
    /// til dig, før du findes i registret) står øverst i formularen. Andre fejl er uventede.
    /// </summary>
    private void AddErrors(ApiResult result, params string[] fields)
    {
        if (result.Outcome == ApiOutcome.Conflict)
        {
            ModelState.AddModelError(string.Empty, result.Message ?? "Det kan ikke lade sig gøre.");
            return;
        }

        if (result.Outcome != ApiOutcome.BadRequest)
        {
            Value(result);
        }

        ModelState.AddErrors(result.Errors, fields);
    }

    private static T Value<T>(ApiResult<T> result) =>
        result.IsSuccess && result.Value is not null ? result.Value : throw new InvalidOperationException($"Uventet svar fra api: {result.Outcome}. {result.Message}");

    private static void Value(ApiResult result)
    {
        if (!result.IsSuccess)
        {
            throw new InvalidOperationException($"Uventet svar fra api: {result.Outcome}. {result.Message}");
        }
    }
}
