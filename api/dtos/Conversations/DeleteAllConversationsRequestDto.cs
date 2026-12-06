namespace api.Dtos.Conversations;

public class DeleteAllConversationsRequestDto
{
    /// <summary>Kun samtaler uden for projekter (Slet alle på siden Samtaler, step 67). Standard false: al samtalehistorik (Privatliv og data).</summary>
    public bool OutsideProjects { get; set; }
}
