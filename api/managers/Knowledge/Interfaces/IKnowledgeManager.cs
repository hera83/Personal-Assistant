namespace api.Managers.Knowledge.Interfaces;

/// <summary>Deler dokumenterne op i afsnit og lægger dem i søgeindekset (Documents/Knowledge.md). Bruges af baggrundsjobbet.</summary>
public interface IKnowledgeManager
{
    /// <summary>Behandler op til <c>KnowledgeManager.BatchSize</c> filer, der venter, og returnerer antallet.</summary>
    Task<int> IndexPendingAsync(CancellationToken cancellationToken = default);
}
