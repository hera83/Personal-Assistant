using api.Infrastructure.AiAdapters;
using api.Infrastructure.AiAdapters.Dtos;

namespace api.Managers.Conversations;

/// <summary>Serveren, stemmen og hastigheden til oplæsning (rollen Tale ud med brugerens stemme). Findes af <see cref="SpeechTargets"/>.</summary>
public sealed record SpeechTarget(IAiServerAdapter Adapter, AiServerConnection Connection, string Voice, double Rate);
