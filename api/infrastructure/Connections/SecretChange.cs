namespace api.Infrastructure.Connections;

/// <summary>Hvad der skal ske med en gemt secret ved en rettelse (connections.md regel 3).</summary>
public enum SecretChange
{
    Keep,
    Replace,
    Clear
}
