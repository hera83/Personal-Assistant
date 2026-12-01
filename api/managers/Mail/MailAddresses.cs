using MimeKit;

namespace api.Managers.Mail;

/// <summary>
/// Mailadresser fra brugeren, modellen og formularer (ren hjælper): flere adresser i ét felt adskilt af komma, semikolon eller linjeskift, med
/// eller uden navn ("Navn &lt;adresse&gt;"). En adresse skal have præcis ét @, et domæne med punktum og ingen mellemrum.
/// </summary>
public static class MailAddresses
{
    public const int MaxRecipients = 50;
    public const int MaxLength = 254;

    /// <summary>Adresserne som "Navn &lt;adresse&gt;" eller "adresse" uden dubletter, eller en fejl, der nævner den ugyldige adresse.</summary>
    public static (List<string> Addresses, string? Error) Parse(IEnumerable<string?> values)
    {
        var result = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var value in values.Where(x => !string.IsNullOrWhiteSpace(x)))
        {
            var text = value!.Replace(';', ',').Replace('\n', ',').Replace('\r', ',');
            // En gruppe uden adresser ("Alle:;") giver ingen modtagere og er en fejl i feltet.
            if (!InternetAddressList.TryParse(text, out var list) || !list.Mailboxes.Any())
            {
                return ([], $"»{value!.Trim()}« er ikke en gyldig mailadresse.");
            }

            foreach (var address in list.Mailboxes)
            {
                if (!IsValid(address.Address))
                {
                    return ([], $"»{address.Address}« er ikke en gyldig mailadresse.");
                }

                if (seen.Add(address.Address))
                {
                    result.Add(Format(address.Name, address.Address));
                }
            }
        }

        return result.Count > MaxRecipients ? ([], $"Højst {MaxRecipients} modtagere.") : (result, null);
    }

    public static bool IsValid(string? address)
    {
        if (string.IsNullOrWhiteSpace(address) || address.Length > MaxLength || address.Any(char.IsWhiteSpace) || address.Any(char.IsControl))
        {
            return false;
        }

        var at = address.IndexOf('@');
        if (at <= 0 || at != address.LastIndexOf('@') || at == address.Length - 1)
        {
            return false;
        }

        var domain = address[(at + 1)..];
        return domain.Contains('.') && !domain.StartsWith('.') && !domain.EndsWith('.') && !domain.Contains("..", StringComparison.Ordinal);
    }

    /// <summary>Kun adressen fra "Navn &lt;adresse&gt;".</summary>
    public static string AddressOf(string value) =>
        MailboxAddress.TryParse(value, out var address) ? address.Address : value.Trim();

    public static string Format(string? name, string address) =>
        string.IsNullOrWhiteSpace(name) ? address : $"{name.Trim()} <{address}>";

    /// <summary>Afsenderen til visning: navnet, ellers adressen.</summary>
    public static string Display(string name, string address) => string.IsNullOrWhiteSpace(name) ? address : name;
}
