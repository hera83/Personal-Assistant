namespace web.ViewModels.ReadAloud;

/// <summary>Svaret til js/read-aloud-settings.js, når Lyt ikke kan afspille teksten.</summary>
public class ReadAloudErrorViewModel
{
    public string Message { get; set; } = string.Empty;
}
