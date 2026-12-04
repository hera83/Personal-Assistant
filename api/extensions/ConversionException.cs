namespace api.Extensions;

/// <summary>
/// En fil kan ikke laves til Markdown (step 53): den er ødelagt eller har adgangskode, har ingen tekst (en scannet PDF), er en slags fil, der ikke
/// kan læses (billeder og andre binære filer), eller er længere end det tilladte. Beskeden er på dansk og kan vises til brugeren som den er.
/// </summary>
public sealed class ConversionException(string message, Exception? innerException = null) : Exception(message, innerException);
