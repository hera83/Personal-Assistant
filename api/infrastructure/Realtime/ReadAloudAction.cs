namespace api.Infrastructure.Realtime;

/// <summary>
/// Det, brugeren kan gøre ved en oplæsning: holde pause, fortsætte og stoppe (step 56) og springe resten af den del over, der læses nu
/// (step 61).
/// </summary>
public enum ReadAloudAction
{
    Pause,
    Resume,
    Stop,
    Skip
}
