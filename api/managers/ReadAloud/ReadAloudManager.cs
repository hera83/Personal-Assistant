using api.Extensions;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.AiAdapters.Dtos;
using api.Managers.Conversations;
using api.Managers.Documents;
using api.Managers.ReadAloud.Dtos;
using api.Managers.ReadAloud.Interfaces;
using api.Repositories.AiServerModels.Interfaces;
using api.Repositories.DocumentFiles.Interfaces;
using api.Repositories.DocumentFolders;
using api.Repositories.DocumentFolders.Interfaces;
using api.Repositories.ModelRoles.Interfaces;
using api.Repositories.ReadAloudProfiles.Dtos;
using api.Repositories.ReadAloudProfiles.Interfaces;
using api.Repositories.SpeechAbbreviations.Interfaces;
using api.Repositories.UserSettings.Interfaces;

namespace api.Managers.ReadAloud;

/// <summary>
/// Oplæsning af dokumenter (step 56). Dokumentet findes ud fra stien som i filværktøjerne, eller fra step 62 ud fra navnet, også når det er
/// skrevet lidt forkert (DocumentLookup, kaldt med managerens egne repositories), og deles i sætninger af ReadAloudText. Sætningerne
/// laves til tale én ad gangen med rollen Tale ud og brugerens stemme og hastighed (den fælles hjælper SpeechTargets), så en ændring af stemmen
/// slår igennem i næste sætning. Dokumentets tekst går aldrig til modellen. Step 60: før oplæsningen spørges brugeren, om dele skal springes over
/// (kun det, dokumentet har), og svaret og dokumentets data gemmes i oplæsningsprofilen efter skabelonen ReadAloudProfileData.
/// </summary>
public class ReadAloudManager(
    IDocumentFolderRepository folders,
    IDocumentFileRepository files,
    IModelRoleRepository modelRoles,
    AiAdapterFactory adapters,
    IUserSettingRepository userSettings,
    IAiServerModelRepository aiServerModels,
    ISpeechAbbreviationRepository speechAbbreviations,
    IReadAloudProfileRepository profiles,
    TimeProvider timeProvider) : IReadAloudManager
{
    /// <summary>Den længste tekst, Prøv oplæsningen tager (tegn).</summary>
    public const int MaxPreviewLength = 2000;

    /// <summary>Ord i minuttet med normal talehastighed. Bruges kun til skønnet over, hvor lang tid oplæsningen tager.</summary>
    public const int WordsPerMinute = 150;

    public async Task<ReadAloudPreparationDto> PrepareAsync(Guid userId, ReadAloudRequestDto request, CancellationToken cancellationToken = default)
    {
        var path = request.Path;
        var names = DocumentPath.Split(path);
        var folder = names.Count < 2 ? null : await folders.ResolvePathAsync(userId, DocumentPath.Combine(names.Take(names.Count - 1)), cancellationToken);
        var file = folder is null
            ? null
            : (await files.GetInFolderAsync(userId, folder.Id, cancellationToken)).FirstOrDefault(x => string.Equals(x.Name, names[^1], StringComparison.OrdinalIgnoreCase));
        string? matchedFrom = null;
        string filePath;
        if (file is not null)
        {
            filePath = DocumentPath.Combine((await folders.GetPathsAsync(userId, [folder!.Id], cancellationToken)).GetValueOrDefault(folder.Id, string.Empty), file.Name);
        }
        else
        {
            // Step 62: stien eller bare navnet, som brugeren sagde det. Et navn, der sikkert ligner, læses op, ellers spørges brugeren. Step 69: i et
            // projekt findes navnet først blandt projektets filer.
            var resolution = DocumentLookup.Resolve(await DocumentLookup.LoadAsync(userId, folders, files, cancellationToken), path, allowSimilar: true,
                request.PreferFolderIds);
            file = resolution.File is { } match ? await files.GetByIdAsync(userId, match.FileId, cancellationToken) : null;
            if (file is null)
            {
                return resolution.Suggestions.Count == 0
                    ? ReadAloudPreparationDto.Fail(ReadAloudOutcome.NotFound,
                        $"Der er intet dokument, der hedder eller ligner \"{path}\". Find det med find_document, eller se alle dokumenter med list_folder uden sti.")
                    : new ReadAloudPreparationDto
                    {
                        Outcome = ReadAloudOutcome.NeedsChoice,
                        Error = $"Der er intet dokument, der hedder \"{path}\".",
                        Question = DocumentLookup.Question(resolution.Suggestions),
                        Suggestions = [.. resolution.Suggestions.Select(x => x.Path)]
                    };
            }

            filePath = resolution.File!.Path;
            matchedFrom = resolution.IsGuess ? path : null;
        }

        if (!DocumentFileHelper.IsMarkdown(DocumentFileHelper.ExtensionOf(file.Name)))
        {
            return ReadAloudPreparationDto.Fail(ReadAloudOutcome.NotMarkdown, $"{filePath} er ikke et dokument, der kan læses op. Kun Markdown-dokumenter (.md) kan læses op.");
        }

        var target = await SpeechTargets.ResolveAsync(userId, modelRoles, adapters, userSettings, aiServerModels, cancellationToken);
        if (target is null)
        {
            return ReadAloudPreparationDto.Fail(ReadAloudOutcome.NoSpeechOut,
                "Dokumentet kan ikke læses op, fordi rollen Tale ud ikke er sat, eller dens server er slået fra. En administrator kan sætte den under Indstillinger.");
        }

        var text = await files.ReadTextAsync(userId, file.Id, DocumentFileHelper.MaxMarkdownChars, cancellationToken);
        // Brugerens egne forkortelser går før de indbyggede (step 58).
        var vocabulary = await SpeechVocabulary.ForUserAsync(userId, speechAbbreviations, cancellationToken);
        var whole = text is null ? new ReadAloudContentDto() : ReadAloudText.Read(text.Text, vocabulary);
        if (text is null || whole.Sentences.Count == 0)
        {
            return ReadAloudPreparationDto.Fail(ReadAloudOutcome.Empty, $"Der er ingen tekst at læse op i {filePath}.");
        }

        var content = whole;
        string? startHeading = null;
        if (!string.IsNullOrWhiteSpace(request.FromHeading))
        {
            var start = ReadAloudText.IndexOfHeading(whole.Sentences, request.FromHeading);
            if (start < 0)
            {
                var headings = ReadAloudText.Headings(whole.Sentences);
                return ReadAloudPreparationDto.Fail(ReadAloudOutcome.HeadingNotFound, headings.Count == 0
                    ? $"{filePath} har ingen overskrifter. Læs dokumentet op fra begyndelsen uden fromHeading."
                    : $"Ingen overskrift i {filePath} passer til \"{request.FromHeading.Trim()}\". Overskrifterne er: {string.Join("; ", headings.Take(30))}.");
            }

            startHeading = whole.Sentences[start].Text;
            content = ReadAloudText.From(whole, start);
        }

        // Oplæsningsprofilen (step 60): dokumentets data opdateres hver gang, og brugerens valg bruges eller spørges om.
        var profile = await profiles.GetAsync(userId, file.Id, cancellationToken);
        var data = ReadAloudProfileTemplate.Parse(profile?.Data) ?? new ReadAloudProfileData();
        data.Template = ReadAloudProfileData.CurrentTemplate;
        data.Document = ReadAloudProfileTemplate.Describe(file.Name, filePath, whole, Minutes(ReadAloudProfileTemplate.Words(whole.Sentences), target.Rate));
        var hash = ReadAloudProfileTemplate.Hash(text.Text);
        var now = timeProvider.GetUtcNow().UtcDateTime;

        // Der spørges kun om det, der kommer i oplæsningen, og ikke om den del, den starter i: den har brugeren selv valgt.
        bool Askable(ReadAloudPartDto part) => ReadAloudSkipping.Kinds.Contains(part.Kind) && !(startHeading is not null && part.FirstSentence == 0);
        var askable = content.Parts.Where(Askable).ToList();
        var present = ReadAloudSkipping.Present(askable);

        if (request.Skip is not null)
        {
            // Svaret gælder alt, dokumentet har: det, der ikke er nævnt, læses op. Det, der er nævnt, men ikke findes, huskes også.
            foreach (var kind in present)
            {
                ReadAloudSkipping.Set(data.Choices, kind, request.Skip.Contains(kind) ? ReadAloudChoice.Skip : ReadAloudChoice.Read);
            }

            foreach (var kind in request.Skip.Where(ReadAloudSkipping.Kinds.Contains))
            {
                ReadAloudSkipping.Set(data.Choices, kind, ReadAloudChoice.Skip);
            }

            data.Choices.AnsweredAt = now;
        }
        else if (present.Count > 0 && !request.RecentlyAsked.Contains(file.Id) &&
                 (request.AskAgain || present.Any(x => ReadAloudSkipping.Get(data.Choices, x) is null)))
        {
            await SaveProfileAsync(userId, file.Id, hash, data, cancellationToken);
            return new ReadAloudPreparationDto
            {
                Outcome = ReadAloudOutcome.NeedsAnswer,
                FileId = file.Id,
                Path = filePath,
                Name = file.Name,
                StartHeading = startHeading,
                Parts = content.Parts,
                Question = ReadAloudSkipping.Question(askable, data.Choices),
                MatchedFrom = matchedFrom
            };
        }

        // Uden svar læses det op, brugeren ikke har svaret på (også når brugeren lige er spurgt og modellen kalder igen uden svar).
        var skip = present.Where(x => ReadAloudSkipping.Get(data.Choices, x) == ReadAloudChoice.Skip).ToHashSet();
        if (skip.Count > 0)
        {
            content = ReadAloudText.Skip(content, part => skip.Contains(part.Kind) && Askable(part), vocabulary);
        }

        data.LastReadAt = now;
        await SaveProfileAsync(userId, file.Id, hash, data, cancellationToken);

        // Skønnet regnes på det, stemmen siger: "1.250 kr." er fem ord.
        return new ReadAloudPreparationDto
        {
            Outcome = ReadAloudOutcome.Success,
            FileId = file.Id,
            Path = filePath,
            Name = file.Name,
            StartHeading = startHeading,
            Sentences = content.Sentences,
            Parts = content.Parts,
            EstimatedMinutes = Minutes(ReadAloudProfileTemplate.Words(content.Sentences), target.Rate),
            Skipping = [.. present.Where(skip.Contains).Select(x => ReadAloudSkipping.Definite(x, askable))],
            AnsweredBefore = request.Skip is null && present.Any(x => ReadAloudSkipping.Get(data.Choices, x) is not null),
            MatchedFrom = matchedFrom
        };
    }

    public async Task<List<ReadAloudSentenceDto>> PreviewAsync(Guid userId, string text, CancellationToken cancellationToken = default)
    {
        var vocabulary = await SpeechVocabulary.ForUserAsync(userId, speechAbbreviations, cancellationToken);
        return ReadAloudText.Sentences(text, vocabulary);
    }

    public async Task<ReadAloudSampleDto> SpeakAsync(Guid userId, string text, CancellationToken cancellationToken = default)
    {
        var target = await SpeechTargets.ResolveAsync(userId, modelRoles, adapters, userSettings, aiServerModels, cancellationToken);
        if (target is null)
        {
            return new ReadAloudSampleDto { Outcome = ReadAloudOutcome.NoSpeechOut };
        }

        var sentences = await PreviewAsync(userId, text, cancellationToken);
        if (sentences.Count == 0)
        {
            return new ReadAloudSampleDto { Outcome = ReadAloudOutcome.Empty };
        }

        // Sætning for sætning med samme pauser som oplæsningen af et dokument, så det lyder, som det vil lyde.
        using var pcm = new MemoryStream();
        var sampleRate = 0;
        foreach (var sentence in sentences)
        {
            var spoken = string.IsNullOrWhiteSpace(sentence.Spoken) ? sentence.Text : sentence.Spoken;
            var audio = await target.Adapter.SynthesizeAsync(target.Connection,
                new AiSpeechRequestDto { Model = target.Voice, Text = spoken, Speed = target.Rate }, cancellationToken);
            if (audio.Pcm16.Length == 0 || audio.SampleRate <= 0)
            {
                continue;
            }

            if (sampleRate == 0)
            {
                sampleRate = audio.SampleRate;
            }

            var samples = audio.SampleRate == sampleRate ? audio.Pcm16 : PcmAudioHelper.Resample(audio.Pcm16, audio.SampleRate, sampleRate);
            pcm.Write(samples);
            pcm.Write(new byte[(long)sampleRate * sentence.PauseAfterMs / 1000 * 2]);
        }

        return pcm.Length == 0
            ? new ReadAloudSampleDto { Outcome = ReadAloudOutcome.Empty }
            : new ReadAloudSampleDto { Outcome = ReadAloudOutcome.Success, SampleRate = sampleRate, Pcm16 = pcm.ToArray() };
    }

    /// <summary>Skøn i hele minutter (mindst 1) med brugerens talehastighed.</summary>
    private static int Minutes(int words, double rate) => Math.Max(1, (int)Math.Ceiling(words / (WordsPerMinute * rate)));

    private Task SaveProfileAsync(Guid userId, Guid fileId, string hash, ReadAloudProfileData data, CancellationToken cancellationToken) =>
        profiles.SaveAsync(userId, fileId, new SaveReadAloudProfileDto { ContentHash = hash, Data = ReadAloudProfileTemplate.Serialize(data) }, cancellationToken);

    public async Task<ReadAloudAudioDto?> SynthesizeAsync(Guid userId, string text, CancellationToken cancellationToken = default)
    {
        var target = await SpeechTargets.ResolveAsync(userId, modelRoles, adapters, userSettings, aiServerModels, cancellationToken);
        if (target is null)
        {
            return null;
        }

        var audio = await target.Adapter.SynthesizeAsync(target.Connection,
            new AiSpeechRequestDto { Model = target.Voice, Text = text, Speed = target.Rate }, cancellationToken);
        return new ReadAloudAudioDto { SampleRate = audio.SampleRate, Pcm16 = audio.Pcm16 };
    }
}
