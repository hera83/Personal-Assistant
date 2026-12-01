namespace api.Services.WebPush.Dtos.Push;

/// <summary>Udfaldet af et push. Expired: push-tjenesten svarede 404 eller 410, så abonnementet skal slettes (et forventet udfald).</summary>
public enum SendPushResult
{
    Sent,
    Expired
}
