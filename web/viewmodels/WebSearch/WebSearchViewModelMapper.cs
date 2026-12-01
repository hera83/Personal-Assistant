using Microsoft.AspNetCore.Mvc.Rendering;
using web.Extensions;
using web.Services.AssistantApi.Dtos.WebSearch;

namespace web.ViewModels.WebSearch;

public static class WebSearchViewModelMapper
{
    private static readonly (string Value, string Text)[] KnownLanguages = [("da", "Dansk"), ("en", "Engelsk"), ("all", "Alle sprog")];

    private static readonly (string Value, string Text)[] SafeSearchLevels = [("Off", "Fra"), ("Moderate", "Moderat"), ("Strict", "Streng")];

    public static IndexWebSearchViewModel ToIndexWebSearchViewModel(this WebSearchDto dto, string? message, string? error)
    {
        var provider = dto.Provider;
        var model = provider is null
            ? new IndexWebSearchViewModel { HasProvider = false }
            : new IndexWebSearchViewModel
            {
                HasProvider = true,
                ProviderType = provider.ProviderType,
                BaseUrl = provider.BaseUrl,
                HasApiKey = provider.HasApiKey,
                Language = provider.Language,
                SafeSearch = provider.SafeSearch,
                RequestTimeoutSeconds = provider.RequestTimeoutSeconds,
                IsActive = provider.IsActive,
                Status = provider.ToProviderStatusViewModel()
            };
        model.Message = message;
        model.Error = error;
        return model.WithOptions(dto);
    }

    /// <summary>Listerne til felterne. Fyldes igen, når en POST fejler (controllers.md regel 33).</summary>
    public static IndexWebSearchViewModel WithOptions(this IndexWebSearchViewModel model, WebSearchDto dto)
    {
        model.ProviderTypes = dto.ProviderTypes.Select(x => new SelectListItem(x.DisplayName, x.Type, x.Type == model.ProviderType)).ToList();
        model.Languages = KnownLanguages.Select(x => new SelectListItem(x.Text, x.Value, x.Value == model.Language)).ToList();
        if (KnownLanguages.All(x => x.Value != model.Language))
        {
            model.Languages.Add(new SelectListItem(model.Language, model.Language, true));
        }

        model.SafeSearchOptions = SafeSearchLevels.Select(x => new SelectListItem(x.Text, x.Value, x.Value == model.SafeSearch)).ToList();
        if (dto.Provider is { } provider)
        {
            model.HasProvider = true;
            model.HasApiKey = provider.HasApiKey;
            model.Status = provider.ToProviderStatusViewModel();
        }

        return model;
    }

    public static SaveWebSearchRequestDto ToSaveWebSearchRequestDto(this IndexWebSearchViewModel model) => new()
    {
        ProviderType = model.ProviderType,
        BaseUrl = model.BaseUrl.Trim(),
        ApiKeyChange = model.ClearApiKey ? "Clear" : string.IsNullOrWhiteSpace(model.NewApiKey) ? "Keep" : "Replace",
        NewApiKey = model.ClearApiKey || string.IsNullOrWhiteSpace(model.NewApiKey) ? null : model.NewApiKey.Trim(),
        Language = model.Language,
        SafeSearch = model.SafeSearch,
        RequestTimeoutSeconds = model.RequestTimeoutSeconds,
        IsActive = model.IsActive
    };

    private static ProviderStatusViewModel ToProviderStatusViewModel(this WebSearchProviderDto provider) => new()
    {
        Label = !provider.IsActive ? "Slået fra" : provider.LastStatus switch
        {
            "Ok" => "Svarer",
            "Error" => "Fejl",
            _ => "Ikke tjekket"
        },
        BadgeClass = !provider.IsActive ? string.Empty : provider.LastStatus switch
        {
            "Ok" => "badge-success",
            "Error" => "badge-danger",
            _ => string.Empty
        },
        Message = provider.LastStatusMessage,
        CheckedText = provider.LastCheckedAt?.ToLocalDisplay(),
        Version = provider.Version
    };
}
