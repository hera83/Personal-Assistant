namespace web.ViewModels.Notifications;

/// <summary>En type notifikation og om den giver push (fanen Notifikationer under Indstillinger).</summary>
public class PushKindViewModel
{
    public string Kind { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Hint { get; set; } = string.Empty;
    public bool Push { get; set; } = true;
}
