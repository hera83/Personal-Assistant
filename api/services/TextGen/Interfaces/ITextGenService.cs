using api.Infrastructure.AiAdapters;

namespace api.Services.TextGen.Interfaces;

/// <summary>TextGen (tidligere text-generation-webui) som AI-adapter (aiservers.md regel 20). Alle metoder kommer fra IAiServerAdapter.</summary>
public interface ITextGenService : IAiServerAdapter;
