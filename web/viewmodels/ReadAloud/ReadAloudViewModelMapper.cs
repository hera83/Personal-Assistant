using web.Services.AssistantApi.Dtos.ReadAloud;

namespace web.ViewModels.ReadAloud;

public static class ReadAloudViewModelMapper
{
    public static IndexReadAloudViewModel ToIndexReadAloudViewModel(this List<SpeechAbbreviationDto> own, List<BuiltInSpeechAbbreviationDto> builtIn,
        PreviewReadAloudViewModel? preview, string? message, string? error) => new()
    {
        Preview = preview ?? new PreviewReadAloudViewModel(),
        Own = own.Select(x => new SpeechAbbreviationItemViewModel { Id = x.Id, Abbreviation = x.Abbreviation, Expansion = x.Expansion, MatchCase = x.MatchCase })
            .ToList(),
        BuiltIn = builtIn.Select(x => new BuiltInAbbreviationViewModel { Abbreviations = string.Join(", ", x.Abbreviations), Expansion = x.Expansion }).ToList(),
        Message = message,
        Error = error
    };

    public static List<PreviewSentenceViewModel> ToPreviewSentenceViewModels(this ReadAloudPreviewDto preview) =>
        preview.Sentences.Select(x => new PreviewSentenceViewModel { Text = x.Text, Spoken = x.Spoken, IsHeading = x.IsHeading }).ToList();

    public static ReadAloudTextRequestDto ToReadAloudTextRequestDto(this PreviewReadAloudViewModel model) => new() { Text = model.Text };

    public static ReadAloudTextRequestDto ToReadAloudTextRequestDto(this SpeakReadAloudViewModel model) => new() { Text = model.Text };

    public static EditReadAloudViewModel ToEditReadAloudViewModel(this SpeechAbbreviationDto abbreviation) => new()
    {
        Id = abbreviation.Id,
        Abbreviation = abbreviation.Abbreviation,
        Expansion = abbreviation.Expansion
    };

    public static SaveSpeechAbbreviationRequestDto ToSaveSpeechAbbreviationRequestDto(this SpeechAbbreviationFormViewModel model) => new()
    {
        Abbreviation = model.Abbreviation.Trim(),
        Expansion = model.Expansion.Trim()
    };
}
