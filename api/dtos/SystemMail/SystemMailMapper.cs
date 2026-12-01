using api.Managers.Mail.Dtos;

namespace api.Dtos.SystemMail;

public static class SystemMailMapper
{
    public static GetStatusSystemMailResponseDto ToGetStatusSystemMailResponseDto(bool available) => new() { Available = available };

    public static SystemMailDto ToSystemMailDto(this SendSystemMailRequestDto request) => new()
    {
        To = request.To,
        Subject = request.Subject,
        Body = request.Body
    };
}
