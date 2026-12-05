namespace api.Infrastructure.Realtime;

/// <summary>
/// Oplæsningen lige nu (step 56): hvilket dokument, hvor langt den er nået, og om den holder pause. Part er den del, der læses nu (step 61),
/// eller null. Efter Spring over er Skipped den del, der blev sprunget over, og Finished er sand, når der ikke var mere efter den.
/// </summary>
public sealed record ReadAloudStatus(
    Guid ReadId, string Path, string Name, int Index, int Sentences, bool Paused, ReadAloudPart? Part = null, ReadAloudPart? Skipped = null,
    bool Finished = false);
