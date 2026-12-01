using api.Data.Models;

namespace api.Managers.Projects.Dtos;

/// <summary>Et nyt eller rettet projekt: navn (bliver også mappens navn), beskrivelse, status og tags.</summary>
public class SaveProjectDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public ProjectStatus Status { get; set; } = ProjectStatus.Active;
    public List<string> Tags { get; set; } = [];
}
