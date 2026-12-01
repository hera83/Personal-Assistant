using api.Infrastructure.AiAdapters;

namespace api.Services.LiteLlm.Interfaces;

/// <summary>LiteLLM (proxy) som AI-adapter (aiservers.md regel 20). Alle metoder kommer fra IAiServerAdapter.</summary>
public interface ILiteLlmService : IAiServerAdapter;
