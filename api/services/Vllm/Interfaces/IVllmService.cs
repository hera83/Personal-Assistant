using api.Infrastructure.AiAdapters;

namespace api.Services.Vllm.Interfaces;

/// <summary>vLLM som AI-adapter (aiservers.md regel 20). Alle metoder kommer fra IAiServerAdapter.</summary>
public interface IVllmService : IAiServerAdapter;
