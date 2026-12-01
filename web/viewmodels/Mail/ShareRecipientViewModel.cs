namespace web.ViewModels.Mail;

/// <summary>En deltager med e-mail, der kan vælges som modtager.</summary>
public class ShareRecipientViewModel
{
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool Selected { get; set; } = true;
}
