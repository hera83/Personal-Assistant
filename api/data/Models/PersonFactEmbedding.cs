namespace api.Data.Models;

/// <summary>
/// En oplysnings embedding i personregistret (step 76). Ejes af repositories/People/, slettes med oplysningen (og dermed med personen) og
/// beregnes igen, når teksten rettes. Teksten er kun oplysningen, så en person, der omdøbes, ikke skal beregnes igen.
/// </summary>
public class PersonFactEmbedding : EmbeddingVector
{
    public Guid PersonFactId { get; set; }
    public PersonFact? PersonFact { get; set; }
}
