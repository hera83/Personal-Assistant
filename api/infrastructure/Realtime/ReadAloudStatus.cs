namespace api.Infrastructure.Realtime;

/// <summary>Oplæsningen lige nu (step 56): hvilket dokument, hvor langt den er nået, og om den holder pause.</summary>
public sealed record ReadAloudStatus(Guid ReadId, string Path, string Name, int Index, int Sentences, bool Paused);
