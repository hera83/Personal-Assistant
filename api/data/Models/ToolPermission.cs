namespace api.Data.Models;

/// <summary>
/// En brugers valg for et værktøj, når det afviger fra standarden, eller (med UserId = null) en administrators valg om at slå
/// værktøjet fra for alle (Mode = Off). Værktøjerne selv er kode i tools/ og har ingen tabel.
/// </summary>
public class ToolPermission : EntityBase
{
    /// <summary>Brugeren, eller null for et valg, der gælder alle.</summary>
    public Guid? UserId { get; set; }

    /// <summary>ITool.Name, fx "calculator".</summary>
    public string ToolName { get; set; } = string.Empty;

    public ToolPermissionMode Mode { get; set; }
}
