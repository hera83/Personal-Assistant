namespace web.Services.AssistantApi.Dtos.Settings;

/// <summary>Billedet fra GET Settings/GetAvatar (højst 2 MB, så det holdes i hukommelsen).</summary>
public class AvatarImageDto
{
    public byte[] Content { get; set; } = [];
    public string ContentType { get; set; } = string.Empty;
}
