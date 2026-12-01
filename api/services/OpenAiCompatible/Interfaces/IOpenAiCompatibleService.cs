using api.Infrastructure.AiAdapters;

namespace api.Services.OpenAiCompatible.Interfaces;

/// <summary>Det OpenAI-kompatible API (/v1) som AI-adapter (aiservers.md). Alle metoder kommer fra IAiServerAdapter.</summary>
public interface IOpenAiCompatibleService : IAiServerAdapter;
