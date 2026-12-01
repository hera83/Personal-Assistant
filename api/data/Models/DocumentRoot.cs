namespace api.Data.Models;

/// <summary>De tre rødder i en brugers dokumenter. Navnene, brugeren ser, står i <see cref="DocumentRoots"/>.</summary>
public enum DocumentRoot
{
    /// <summary>Dokumenthotel: det personlige arkiv.</summary>
    Hotel,

    /// <summary>Møder: én mappe pr. møde.</summary>
    Meetings,

    /// <summary>Projekter: én mappe pr. projekt.</summary>
    Projects
}
