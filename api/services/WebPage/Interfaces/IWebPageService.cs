using api.Services.WebPage.Dtos.Pages;

namespace api.Services.WebPage.Interfaces;

/// <summary>Henter offentlige websider som læsbar tekst til værktøjet Læs webside (Documents/WebPage.md).</summary>
public interface IWebPageService
{
    Task<WebPageDto> FetchAsync(string url, CancellationToken cancellationToken = default);
}
