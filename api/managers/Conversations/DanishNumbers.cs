namespace api.Managers.Conversations;

/// <summary>
/// Tal som danske ord til oplæsning (step 57, ren hjælper): grundtal ("tusind to hundrede og halvtreds"), årstal ("nitten hundrede og
/// femogfirs"), ordenstal ("femte"), decimaltal ("tre komma fem"), klokkeslæt og cifre enkeltvis. Stemmen får ordene i stedet for
/// cifrene, så tal læses ens med alle stemmer (Piper læser ellers lange tal og tal med punktum ciffer for ciffer).
/// </summary>
public static class DanishNumbers
{
    /// <summary>Det største tal, der læses som et tal. Større tal læses ciffer for ciffer.</summary>
    public const long MaxCardinal = 999_999_999_999;

    private static readonly string[] Ones =
    [
        "nul", "en", "to", "tre", "fire", "fem", "seks", "syv", "otte", "ni", "ti", "elleve", "tolv", "tretten", "fjorten", "femten",
        "seksten", "sytten", "atten", "nitten"
    ];

    private static readonly string[] Tens = ["", "", "tyve", "tredive", "fyrre", "halvtreds", "tres", "halvfjerds", "firs", "halvfems"];

    private static readonly string[] OrdinalOnes =
    [
        "", "første", "anden", "tredje", "fjerde", "femte", "sjette", "syvende", "ottende", "niende", "tiende", "ellevte", "tolvte",
        "trettende", "fjortende", "femtende", "sekstende", "syttende", "attende", "nittende"
    ];

    private static readonly string[] OrdinalTens =
    [
        "", "", "tyvende", "tredivte", "fyrretyvende", "halvtredsindstyvende", "tresindstyvende", "halvfjerdsindstyvende", "firsindstyvende",
        "halvfemsindstyvende"
    ];

    private static readonly string[] Months =
    [
        "", "januar", "februar", "marts", "april", "maj", "juni", "juli", "august", "september", "oktober", "november", "december"
    ];

    /// <summary>Et heltal som ord: 21 er "enogtyve", 125 "hundrede og femogtyve", 1250 "tusind to hundrede og halvtreds".</summary>
    public static string Cardinal(long number)
    {
        if (number < 0)
        {
            return "minus " + Cardinal(-number);
        }

        if (number > MaxCardinal)
        {
            return Digits(number.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        if (number < 20)
        {
            return Ones[number];
        }

        if (number < 100)
        {
            var ones = number % 10;
            return ones == 0 ? Tens[number / 10] : Ones[ones] + "og" + Tens[number / 10];
        }

        if (number < 1000)
        {
            var hundreds = number / 100;
            var head = hundreds == 1 ? "hundrede" : Ones[hundreds] + " hundrede";
            var rest = number % 100;
            return rest == 0 ? head : head + " og " + Cardinal(rest);
        }

        return Group(number, 1_000_000_000, "en milliard", "milliarder", neuter: false)
            ?? Group(number, 1_000_000, "en million", "millioner", neuter: false)
            ?? Group(number, 1000, "tusind", "tusind", neuter: true)!;
    }

    /// <summary>Et årstal: 1100-1999 i hundreder ("nitten hundrede og femogfirs"), ellers som et tal ("to tusind og seksogtyve").</summary>
    public static string Year(int year)
    {
        if (year is < 1100 or > 1999)
        {
            return Cardinal(year);
        }

        var head = Cardinal(year / 100) + " hundrede";
        var rest = year % 100;
        return rest == 0 ? head : head + " og " + Cardinal(rest);
    }

    /// <summary>Et ordenstal (1-99): "første", "femte", "fireogtyvende", "enogtredivte". null for andre tal.</summary>
    public static string? Ordinal(int number) => number switch
    {
        < 1 or > 99 => null,
        < 20 => OrdinalOnes[number],
        _ when number % 10 == 0 => OrdinalTens[number / 10],
        _ => Ones[number % 10] + "og" + OrdinalTens[number / 10]
    };

    /// <summary>Månedens navn (1-12), eller null.</summary>
    public static string? Month(int month) => month is >= 1 and <= 12 ? Months[month] : null;

    /// <summary>
    /// Et decimaltal: heltallet, "komma" og decimalerne. Decimalerne læses som et tal, når de er en eller to cifre uden et nul først
    /// ("tre komma fjorten"), ellers ciffer for ciffer ("nul komma nul fem").
    /// </summary>
    public static string Decimal(string integerPart, string decimals)
    {
        var whole = long.TryParse(integerPart, out var value) ? Cardinal(value) : Digits(integerPart);
        var fraction = decimals.Length <= 2 && decimals[0] != '0' && long.TryParse(decimals, out var small) ? Cardinal(small) : Digits(decimals);
        return whole + " komma " + fraction;
    }

    /// <summary>Et klokkeslæt uden "klokken": 14.30 er "fjorten tredive", 9.05 "ni nul fem", 8.00 "otte" og 1.00 "et".</summary>
    public static string Time(int hours, int minutes)
    {
        var hour = hours == 1 ? "et" : Cardinal(hours);
        return minutes switch
        {
            0 => hour,
            < 10 => hour + " nul " + Cardinal(minutes),
            _ => hour + " " + Cardinal(minutes)
        };
    }

    /// <summary>Cifrene hver for sig: "007" er "nul nul syv".</summary>
    public static string Digits(string digits) =>
        string.Join(' ', digits.Where(char.IsAsciiDigit).Select(x => Ones[x - '0']));

    /// <summary>Cifrene to og to, som et dansk telefonnummer: "12345678" er "tolv fireogtredive seksoghalvtreds otteoghalvfjerds".</summary>
    public static string Pairs(string digits)
    {
        var parts = new List<string>();
        for (var i = 0; i < digits.Length; i += 2)
        {
            var pair = digits.Substring(i, Math.Min(2, digits.Length - i));
            parts.Add(pair[0] == '0' ? Digits(pair) : Cardinal(long.Parse(pair, System.Globalization.CultureInfo.InvariantCulture)));
        }

        return string.Join(' ', parts);
    }

    /// <summary>
    /// Tusinder, millioner eller milliarder: hovedet og resten. Resten får "og", når den er under hundrede ("to tusind og seksogtyve"), og
    /// "et", når den er mellem hundrede og to hundrede ("tusind et hundrede og halvtreds"). Tusind er intetkøn: "hundrede og et tusind".
    /// </summary>
    private static string? Group(long number, long unit, string one, string many, bool neuter)
    {
        if (number < unit)
        {
            return null;
        }

        var count = number / unit;
        var countWords = Cardinal(count);
        var head = count == 1 ? one : (neuter ? Neuter(countWords) : countWords) + " " + many;
        var rest = number % unit;
        return rest switch
        {
            0 => head,
            < 100 => head + " og " + Cardinal(rest),
            < 200 => head + " et " + Cardinal(rest),
            _ => head + " " + Cardinal(rest)
        };
    }

    /// <summary>"Et" i stedet for "en" sidst: "hundrede og en" bliver "hundrede og et" foran tusind.</summary>
    private static string Neuter(string words) => words == "en" ? "et" : words.EndsWith(" en", StringComparison.Ordinal) ? words[..^2] + "et" : words;
}
