namespace api.Managers.Projects.Dtos;

/// <summary>En fil i projektets mappe eller en undermappe (step 68): stien i dokumenterne og hvornår indholdet sidst blev ændret.</summary>
public class ProjectFileDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public DateTime ContentUpdatedAt { get; set; }
}
