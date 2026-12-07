namespace api.Managers.People.Dtos;

/// <summary>De personer i registret, en besked handler om (PersonMentions, step 75).</summary>
public class PersonMentionsDto
{
    /// <summary>Personerne i den rækkefølge, beskeden nævner dem, højst PersonMentions.MaxPeople. Aldrig brugeren selv (se AboutSelf).</summary>
    public List<Guid> PersonIds { get; set; } = [];

    /// <summary>Handler beskeden om brugeren selv ("om mig", "hvem er jeg", brugerens eget navn)?</summary>
    public bool AboutSelf { get; set; }

    /// <summary>Personerne kommer fra brugerens forrige besked, fordi beskeden kun sagde "hun", "han", "de" eller begyndte med "og".</summary>
    public bool FollowUp { get; set; }

    /// <summary>Beskedens indholdsord (små bogstaver), så de oplysninger, der passer til beskeden, kan komme først.</summary>
    public List<string> Words { get; set; } = [];

    /// <summary>
    /// De oplysninger om personerne (og brugeren selv, når beskeden handler om brugeren), hvis embedding ligner beskeden, bedst først (step 76),
    /// så de kan komme først. Tom uden en vektor.
    /// </summary>
    public List<Guid> SimilarFactIds { get; set; } = [];
}
