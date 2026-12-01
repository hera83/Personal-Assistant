using System.Text.Json;

namespace api.Managers.Conversations.Dtos;

/// <summary>Et kald, brugeren skal godkende eller afvise (tools.md regel 10).</summary>
public class ToolConfirmationDto
{
    public Guid MessageId { get; set; }
    public string CallId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>Hvad kaldet vil gøre, på dansk (ITool.DescribeCall), eller værktøjets navn.</summary>
    public string Description { get; set; } = string.Empty;

    public JsonElement Arguments { get; set; }
}
