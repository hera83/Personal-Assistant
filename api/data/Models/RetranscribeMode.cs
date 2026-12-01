namespace api.Data.Models;

/// <summary>Indstillingen Transskribér igen: om et møde skrives ned igen med rollen Transskription, før referatet laves.</summary>
public enum RetranscribeMode
{
    Always,
    Ask,
    Never
}
