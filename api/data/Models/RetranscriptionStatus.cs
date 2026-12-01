namespace api.Data.Models;

/// <summary>Transskribér igen (step 16): mødets lyd skrives ned igen med rollen Transskription.</summary>
public enum RetranscriptionStatus
{
    None,
    Queued,
    Running,
    Done,
    Failed
}
