namespace web.Services.AssistantApi.Dtos.People;

/// <summary>Relationstyperne, som api skriver dem.</summary>
public static class PersonRelationTypes
{
    public const string Spouse = "Spouse";
    public const string Partner = "Partner";
    public const string Child = "Child";
    public const string Parent = "Parent";
    public const string Sibling = "Sibling";
    public const string Grandchild = "Grandchild";
    public const string Grandparent = "Grandparent";
    public const string Friend = "Friend";
    public const string Colleague = "Colleague";
    public const string Other = "Other";

    public static readonly string[] All = [Spouse, Partner, Child, Parent, Sibling, Grandchild, Grandparent, Friend, Colleague, Other];
}
