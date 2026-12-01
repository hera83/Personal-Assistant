namespace api.Managers.Notifications.Dtos;

/// <summary>Send test: hvor mange enheder brugeren har, og hvordan det gik.</summary>
public class SendTestResultDto
{
    public int Devices { get; set; }
    public int Sent { get; set; }

    /// <summary>Abonnementer, push-tjenesten siger er udløbet. De er slettet.</summary>
    public int Expired { get; set; }

    public int Failed { get; set; }

    /// <summary>Fejlene fra push-tjenesterne. Kun værtens navn, aldrig adressen.</summary>
    public List<string> Errors { get; set; } = [];
}
