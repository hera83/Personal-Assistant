namespace api.Infrastructure.Connections;

/// <summary>
/// En gemt secret kan ikke krypteres eller dekrypteres, fordi Connections:EncryptionKey mangler, er ugyldig eller er skiftet
/// (connections.md regel 5). Beskeden nævner nøglens navn, aldrig værdier. Giver 500 i GlobalExceptionHandler.
/// </summary>
public class ConnectionSecretException(string message) : Exception(message);
