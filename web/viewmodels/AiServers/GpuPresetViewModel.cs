namespace web.ViewModels.AiServers;

/// <summary>Et almindeligt grafikkort som forslag i formularen.</summary>
public class GpuPresetViewModel
{
    public string Name { get; set; } = string.Empty;
    public int VramGb { get; set; }
}
