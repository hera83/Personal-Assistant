using System.Linq.Expressions;
using System.Security.Cryptography;
using System.Text;
using api.Data.Models;
using api.Repositories.PushDevices.Dtos;

namespace api.Repositories.PushDevices.Mappers;

public static class PushDeviceMapper
{
    /// <summary>Kolonnerne til listen. EndpointHash regnes bagefter (ToDto), fordi SQLite ikke kan regne SHA-256.</summary>
    public static readonly Expression<Func<PushDevice, PushDevice>> ListColumnsExpression = x => new PushDevice
    {
        Id = x.Id,
        Name = x.Name,
        Endpoint = x.Endpoint,
        CreatedAt = x.CreatedAt,
        LastSuccessAt = x.LastSuccessAt,
        LastFailureAt = x.LastFailureAt,
        FailureCount = x.FailureCount
    };

    public static readonly Expression<Func<PushDevice, PushTargetDto>> ToTargetDtoExpression = x => new PushTargetDto
    {
        Id = x.Id,
        UserId = x.UserId,
        Endpoint = x.Endpoint,
        P256dh = x.P256dh,
        Auth = x.Auth,
        FailureCount = x.FailureCount
    };

    public static PushDeviceDto ToDto(this PushDevice entity) => new()
    {
        Id = entity.Id,
        Name = entity.Name,
        EndpointHash = EndpointHash(entity.Endpoint),
        CreatedAt = entity.CreatedAt,
        LastSuccessAt = entity.LastSuccessAt,
        LastFailureAt = entity.LastFailureAt,
        FailureCount = entity.FailureCount
    };

    /// <summary>SHA-256 af adressen som base64url uden udfyldning, ligesom browseren regner den (js/notification-settings.js).</summary>
    public static string EndpointHash(string endpoint) =>
        Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(endpoint))).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    public static PushDevice ToEntity(this RegisterPushDeviceDto dto, Guid userId) => new()
    {
        UserId = userId,
        Endpoint = dto.Endpoint,
        P256dh = dto.P256dh,
        Auth = dto.Auth,
        Name = dto.Name
    };
}
