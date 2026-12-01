using System.Linq.Expressions;
using System.Security.Cryptography;
using System.Text;
using api.Data.Models;
using api.Repositories.McpServers.Dtos;

namespace api.Repositories.McpServers.Mappers;

public static class McpServerMapper
{
    /// <summary>Så lang må en beskrivelse fra serveren højst være. Resten skæres fra.</summary>
    public const int MaxDescriptionChars = 4000;

    /// <summary>Så langt må et skema højst være. Et længere skema gemmes som et tomt objekt-skema.</summary>
    public const int MaxSchemaChars = 20000;

    public const string EmptySchema = "{\"type\":\"object\"}";

    public static readonly Expression<Func<McpServer, McpServerDto>> ToDtoExpression = x => new McpServerDto
    {
        Id = x.Id,
        Name = x.Name,
        BaseUrl = x.BaseUrl,
        HasApiKey = x.EncryptedApiKey != null,
        RequestTimeoutSeconds = x.RequestTimeoutSeconds,
        IsActive = x.IsActive,
        LastStatus = x.LastStatus,
        LastStatusMessage = x.LastStatusMessage,
        LastCheckedAt = x.LastCheckedAt,
        ServerName = x.ServerName,
        Version = x.Version,
        ToolCount = x.Tools.Count(t => t.IsAvailable),
        EnabledToolCount = x.Tools.Count(t => t.IsAvailable && t.IsEnabled),
        CreatedAt = x.CreatedAt,
        UpdatedAt = x.UpdatedAt
    };

    public static readonly Expression<Func<McpServerTool, McpServerToolDto>> ToToolDtoExpression = x => new McpServerToolDto
    {
        Id = x.Id,
        McpServerId = x.McpServerId,
        Name = x.Name,
        Title = x.Title,
        Description = x.Description,
        InputSchemaJson = x.InputSchemaJson,
        ReadOnlyHint = x.ReadOnlyHint,
        IsEnabled = x.IsEnabled,
        IsReadOnly = x.IsReadOnly,
        IsAvailable = x.IsAvailable,
        ChangedByServer = x.ChangedByServer,
        UpdatedAt = x.UpdatedAt
    };

    public static readonly Expression<Func<McpServerTool, EnabledMcpToolDto>> ToEnabledToolDtoExpression = x => new EnabledMcpToolDto
    {
        ToolId = x.Id,
        McpServerId = x.McpServerId,
        ServerName = x.McpServer!.Name,
        Name = x.Name,
        Title = x.Title,
        Description = x.Description,
        InputSchemaJson = x.InputSchemaJson,
        IsReadOnly = x.IsReadOnly
    };

    private static readonly Func<McpServer, McpServerDto> CompiledToDto = ToDtoExpression.Compile();

    public static McpServerDto ToDto(this McpServer entity) => CompiledToDto(entity);

    public static McpServer ToEntity(this CreateMcpServerDto dto) => new()
    {
        // Tokenet sættes af repositoriet, som krypterer det.
        Name = dto.Name.Trim(),
        BaseUrl = dto.BaseUrl,
        RequestTimeoutSeconds = dto.RequestTimeoutSeconds,
        IsActive = dto.IsActive
    };

    /// <summary>Alt undtagen tokenet. Skifter adressen, glemmes den seneste status.</summary>
    public static void ApplyTo(this UpdateMcpServerDto dto, McpServer entity)
    {
        if (!string.Equals(entity.BaseUrl, dto.BaseUrl, StringComparison.Ordinal))
        {
            entity.LastStatus = ConnectionStatus.Unknown;
            entity.LastStatusMessage = null;
            entity.LastCheckedAt = null;
            entity.ServerName = null;
            entity.Version = null;
        }

        entity.Name = dto.Name.Trim();
        entity.BaseUrl = dto.BaseUrl;
        entity.RequestTimeoutSeconds = dto.RequestTimeoutSeconds;
        entity.IsActive = dto.IsActive;
    }

    /// <summary>Et nyt værktøj fra serverens liste. Det er ikke aktiveret, før administratoren aktiverer det.</summary>
    public static McpServerTool ToToolEntity(this McpToolDefinitionDto dto, Guid serverId)
    {
        var tool = new McpServerTool { McpServerId = serverId, Name = dto.Name };
        dto.ApplyTo(tool);
        return tool;
    }

    /// <summary>Beskrivelsen, skemaet og serverens markering fra listen, afkortet til kolonnernes længde.</summary>
    public static void ApplyTo(this McpToolDefinitionDto dto, McpServerTool tool)
    {
        tool.Title = string.IsNullOrWhiteSpace(dto.Title) ? null : dto.Title.Trim()[..Math.Min(200, dto.Title.Trim().Length)];
        tool.Description = dto.Description.Length > MaxDescriptionChars ? dto.Description[..MaxDescriptionChars] : dto.Description;
        tool.InputSchemaJson = dto.InputSchemaJson.Length > MaxSchemaChars ? EmptySchema : dto.InputSchemaJson;
        tool.ReadOnlyHint = dto.ReadOnlyHint;
        tool.DefinitionHash = dto.DefinitionHash();
    }

    /// <summary>SHA-256 af titlen, beskrivelsen og skemaet: det, sprogmodellen og brugerne ser af værktøjet.</summary>
    public static string DefinitionHash(this McpToolDefinitionDto dto) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes($"{dto.Title}\n{dto.Description}\n{dto.InputSchemaJson}")));
}
