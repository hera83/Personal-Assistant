using api.Infrastructure.AiAdapters;

namespace api.Services.LlamaCpp.Interfaces;

/// <summary>llama.cpp's llama-server som AI-adapter (aiservers.md regel 20). Alle metoder kommer fra IAiServerAdapter.</summary>
public interface ILlamaCppService : IAiServerAdapter;
