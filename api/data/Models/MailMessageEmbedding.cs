namespace api.Data.Models;

/// <summary>Embeddingen af en mails emne, afsender og starten af teksten (step 25). Ejes af repositories/MailMessages/ og slettes med mailen.</summary>
public class MailMessageEmbedding : EmbeddingVector
{
    public Guid MailMessageId { get; set; }
    public MailMessage? MailMessage { get; set; }
}
