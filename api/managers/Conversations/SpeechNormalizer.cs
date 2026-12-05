using System.Globalization;
using System.Text.RegularExpressions;

namespace api.Managers.Conversations;

/// <summary>
/// Gør en sætning klar til stemmen (step 57, ren hjælper): det, et menneske ville sige i stedet for det, der står. Forkortelser skrives ud
/// ("mvh" bliver "med venlig hilsen"), tal bliver til ord ("2026" bliver "to tusind og seksogtyve"), og tegn, der kun er til at se på,
/// bliver til pauser eller ord: parenteser bliver til komma, "2020 - 2026" bliver "2020 til 2026", "§ 5" bliver "paragraf 5". Beløb, procent,
/// enheder, datoer, klokkeslæt og telefonnumre læses, som man siger dem. Teksten skal allerede være talt tekst uden Markdown
/// (<see cref="SpeechText.FromMarkdown"/>). Rækkefølgen betyder noget: datoer og intervaller først, så tal i sammenhæng, så forkortelser og
/// tegn og til sidst de tal, der er tilbage.
/// </summary>
public static partial class SpeechNormalizer
{
    /// <summary>Sætningen, som stemmen skal sige den. Tom, når der ikke er noget at sige.</summary>
    public static string Normalize(string text, SpeechAbbreviationMatcher? abbreviations = null)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var spoken = text.Trim();
        var stop = SentenceStop(spoken);
        spoken = Leaders().Replace(spoken, ", ");
        spoken = NumericDates(spoken);
        spoken = Ranges(spoken);
        spoken = NamedDates(spoken);
        spoken = Phones(spoken);
        spoken = NegativeSign().Replace(spoken, "minus ");
        spoken = Money(spoken);
        spoken = Percent(spoken);
        spoken = Units(spoken);
        spoken = Times(spoken);
        spoken = References(spoken);
        spoken = (abbreviations ?? SpeechAbbreviationMatcher.BuiltIn).Expand(spoken);
        spoken = Symbols(spoken);
        spoken = Numbers(spoken);
        spoken = Cleanup(spoken);
        if (spoken.Length > 0 && stop is not null && !".!?:".Contains(spoken[^1]))
        {
            spoken += stop;
        }

        return spoken;
    }

    // ---------- Datoer ----------

    private static readonly string[] MonthNames =
        ["januar", "februar", "marts", "april", "maj", "juni", "juli", "august", "september", "oktober", "november", "december"];

    /// <summary>Datoer kun med tal ("2026-12-05", "05.12.2026", "5/12-2026"). Før intervallerne, fordi de har bindestreger.</summary>
    private static string NumericDates(string text)
    {
        text = DayPrefix().Replace(text, m => Word(m, "den "));
        text = IsoDate().Replace(text, m => Date(m.Groups[3].Value, m.Groups[2].Value, m.Groups[1].Value) ?? m.Value);
        text = DottedDate().Replace(text, m => Date(m.Groups[1].Value, m.Groups[2].Value, m.Groups[3].Value) ?? m.Value);
        return SlashDate().Replace(text, m => SlashDateOrFraction(text, m));
    }

    /// <summary>Datoer med månedens navn ("5. december") og "den 5." Efter intervallerne, så "5.-7. december" bliver "femte til syvende december".</summary>
    private static string NamedDates(string text)
    {
        text = DayMonthName().Replace(text, m =>
        {
            var month = MonthOf(m.Groups[2].Value);
            var date = Date(m.Groups[1].Value, month.ToString(CultureInfo.InvariantCulture), m.Groups[3].Success ? m.Groups[3].Value : null);
            return date is null ? m.Value : date + Stop(m, text);
        });
        text = DenDayMonth().Replace(text, m => Date(m.Groups[1].Value, m.Groups[2].Value, null) is { } date ? Word(m, "den ") + date : m.Value);
        text = DenDay().Replace(text, m => DanishNumbers.Ordinal(Int(m.Groups[1].Value)) is { } day && Int(m.Groups[1].Value) <= 31 ? Word(m, "den ") + day : m.Value);
        return text;
    }

    /// <summary>"femte december to tusind og seksogtyve", eller null, når dagen eller måneden ikke findes.</summary>
    private static string? Date(string day, string month, string? year)
    {
        var d = Int(day);
        var m = Int(month);
        if (d is < 1 or > 31 || m is < 1 or > 12)
        {
            return null;
        }

        var words = DanishNumbers.Ordinal(d) + " " + MonthNames[m - 1];
        if (!string.IsNullOrEmpty(year))
        {
            words += " " + (year.Length == 4 ? DanishNumbers.Year(Int(year)) : year[0] == '0' ? DanishNumbers.Digits(year) : DanishNumbers.Cardinal(Int(year)));
        }

        return words;
    }

    /// <summary>
    /// "5/12" er en dato. Undtagen 1/2, 1/3, 2/3, 1/4 og 3/4 uden år og uden "den" foran, som er brøker ("en halv"), og 24/7. Ellers
    /// læses tallene for sig.
    /// </summary>
    private static string SlashDateOrFraction(string text, Match m)
    {
        var a = Int(m.Groups[1].Value);
        var b = Int(m.Groups[2].Value);
        var year = m.Groups[3].Success ? m.Groups[3].Value : m.Groups[4].Success ? m.Groups[4].Value : null;
        if (year is null && !text[..m.Index].EndsWith("den ", StringComparison.OrdinalIgnoreCase))
        {
            var fraction = (a, b) switch
            {
                (1, 2) => "en halv",
                (1, 3) => "en tredjedel",
                (2, 3) => "to tredjedele",
                (1, 4) => "en kvart",
                (3, 4) => "tre kvart",
                (24, 7) => "fireogtyve syv",
                _ => null
            };
            if (fraction is not null)
            {
                return fraction;
            }
        }

        return Date(m.Groups[1].Value, m.Groups[2].Value, year) ?? m.Value;
    }

    private static int MonthOf(string name)
    {
        var lower = name.ToLowerInvariant();
        return lower switch
        {
            "mrt" => 3,
            _ => Array.FindIndex(MonthNames, x => x.StartsWith(lower, StringComparison.Ordinal)) + 1
        };
    }

    // ---------- Intervaller, telefonnumre og fortegn ----------

    private static string Ranges(string text) =>
        NumberRange().Replace(text, text.Contains('=') ? "$1$2 minus " : "$1$2 til ");

    private static string Phones(string text)
    {
        text = PlusPhone().Replace(text, m => "plus " + DanishNumbers.Cardinal(Int(m.Groups[1].Value)) + " " + DanishNumbers.Pairs(m.Groups[2].Value));
        text = PhoneInContext().Replace(text, m => DanishNumbers.Pairs(m.Groups[1].Value + m.Groups[2].Value));
        return EightDigits().Replace(text, m => DanishNumbers.Pairs(m.Value));
    }

    // ---------- Beløb ----------

    private static string Money(string text)
    {
        text = MoneyAfter().Replace(text, m => Amount(m.Groups["n"].Value, m.Groups["x"].Value, m.Groups["c"].Value) + Stop(m, text));
        text = MoneyBefore().Replace(text, m => Amount(m.Groups["n"].Value, m.Groups["x"].Value, m.Groups["c"].Value));
        return WholeKroner().Replace(text, m => Amount(m.Groups["n"].Value, string.Empty, "kr"));
    }

    /// <summary>Et beløb som ord: "tusind to hundrede og halvtreds kroner", "tolv kroner og halvtreds øre", "to komma fem millioner kroner".</summary>
    private static string Amount(string number, string multiplier, string currency)
    {
        var (singular, plural, minor) = Currency(currency);
        var (whole, decimals) = SplitNumber(number);
        var multiplierWords = multiplier.TrimEnd('.').ToLowerInvariant() switch
        {
            "mio" => (One: "million", Many: "millioner"),
            "mia" => (One: "milliard", Many: "milliarder"),
            "t" => (One: "tusind", Many: "tusind"),
            _ => default
        };

        if (multiplierWords != default)
        {
            var isOne = whole == "1" && decimals.Length == 0;
            var count = decimals.Length > 0 ? DanishNumbers.Decimal(whole, decimals) : Words(whole, asYear: false);
            var head = !isOne ? count + " " + multiplierWords.Many : multiplierWords.One == "tusind" ? "tusind" : "en " + multiplierWords.One;
            return head + " " + plural;
        }

        var cents = decimals.Length switch
        {
            0 => 0,
            1 => Int(decimals) * 10,
            _ => Int(decimals[..2])
        };
        var words = Words(whole, asYear: false) + " " + (whole == "1" && cents == 0 ? singular : plural);
        return cents == 0 ? words : words + " og " + DanishNumbers.Cardinal(cents) + " " + minor;
    }

    private static (string Singular, string Plural, string Minor) Currency(string currency) =>
        currency.TrimEnd('.').ToLowerInvariant() switch
        {
            "€" or "eur" or "euro" => ("euro", "euro", "cent"),
            "$" or "usd" or "dollar" => ("dollar", "dollar", "cent"),
            "£" or "gbp" or "pund" => ("pund", "pund", "pence"),
            _ => ("krone", "kroner", "øre")
        };

    // ---------- Procent og enheder ----------

    private static string Percent(string text) => PercentSign().Replace(text, m =>
    {
        var sign = m.Groups["s"].Value.ToLowerInvariant();
        var word = sign is "‰" or "promille" ? "promille" : "procent";
        var point = m.Groups["p"].Success ? "point" : string.Empty;
        return Number(m.Groups["n"].Value) + " " + word + point + Stop(m, text);
    });

    /// <summary>Enhederne efter et tal: stavemåder, ental, flertal og om ordet er intetkøn ("et kilo").</summary>
    private static readonly (string[] Forms, string One, string Many, bool Neuter)[] UnitTable =
    [
        (["km/t", "km/h", "km/time"], "kilometer i timen", "kilometer i timen", false),
        (["m/s"], "meter i sekundet", "meter i sekundet", false),
        (["km²", "km2"], "kvadratkilometer", "kvadratkilometer", false),
        (["m²", "m2", "kvm.", "kvm"], "kvadratmeter", "kvadratmeter", false),
        (["cm²", "cm2"], "kvadratcentimeter", "kvadratcentimeter", false),
        (["m³", "m3"], "kubikmeter", "kubikmeter", false),
        (["km"], "kilometer", "kilometer", false),
        (["cm"], "centimeter", "centimeter", false),
        (["mm"], "millimeter", "millimeter", false),
        (["m"], "meter", "meter", false),
        (["kg"], "kilo", "kilo", true),
        (["mg"], "milligram", "milligram", true),
        (["g"], "gram", "gram", true),
        (["dl"], "deciliter", "deciliter", false),
        (["cl"], "centiliter", "centiliter", false),
        (["ml"], "milliliter", "milliliter", false),
        (["l"], "liter", "liter", false),
        (["TB"], "terabyte", "terabyte", false),
        (["GB"], "gigabyte", "gigabyte", false),
        (["MB"], "megabyte", "megabyte", false),
        (["kB", "KB"], "kilobyte", "kilobyte", false),
        (["GHz"], "gigahertz", "gigahertz", false),
        (["MHz"], "megahertz", "megahertz", false),
        (["kWh"], "kilowatttime", "kilowatttimer", false),
        (["MW"], "megawatt", "megawatt", false),
        (["kW"], "kilowatt", "kilowatt", false),
        (["W"], "watt", "watt", false),
        (["V"], "volt", "volt", false),
        (["kcal"], "kalorie", "kalorier", false),
        (["°C", "° C", "°"], "grad", "grader", false),
        (["t.", "h"], "time", "timer", false),
        (["min.", "min"], "minut", "minutter", true),
        (["sek.", "sek"], "sekund", "sekunder", true),
        (["mdr.", "mdr", "md.", "mnd.", "mnd"], "måned", "måneder", false),
        (["stk.", "stk"], "styk", "styk", true),
        (["pers.", "pers"], "person", "personer", false),
        (["mio.", "mio"], "million", "millioner", false),
        (["mia.", "mia"], "milliard", "milliarder", false)
    ];

    private static readonly Dictionary<string, (string One, string Many, bool Neuter)> UnitsByForm =
        UnitTable.SelectMany(x => x.Forms.Select(f => (Form: f, Unit: (x.One, x.Many, x.Neuter)))).ToDictionary(x => x.Form, x => x.Unit, StringComparer.Ordinal);

    private static readonly Regex UnitAfterNumber = new(
        @"(?<![\d.,])(?<n>" + NumberPattern + @")\s?(?<u>" +
        string.Join('|', UnitsByForm.Keys.OrderByDescending(x => x.Length).Select(x =>
            Regex.Escape(x) + (x.EndsWith('.') ? @"(?!\p{L})" : @"(?![\p{L}\p{N}²³/])"))) + ")",
        RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

    private static string Units(string text) => UnitAfterNumber.Replace(text, m =>
    {
        var unit = UnitsByForm[m.Groups["u"].Value];
        var number = m.Groups["n"].Value;
        var isOne = number == "1";
        var count = isOne ? unit.Neuter ? "et" : "en" : Number(number);
        return count + " " + (isOne ? unit.One : unit.Many) + Stop(m, text);
    });

    // ---------- Klokkeslæt og henvisninger ----------

    private static string Times(string text)
    {
        text = ClockTime().Replace(text, m => Word(m, "klokken ") + Time(m.Groups[1].Value, m.Groups[2].Success ? m.Groups[2].Value : "00"));
        return BareTime().Replace(text, m =>
        {
            // Uden "kl." er det kun et klokkeslæt med kolon, to cifre i timen eller hele og halve timer og kvarterer. Ellers er det fx et
            // afsnitsnummer (3.12), som læses med "punktum".
            var minutes = m.Groups[2].Value;
            var timeLike = m.Value.Contains(':') || m.Groups[1].Value.Length == 2 || minutes is "00" or "15" or "30" or "45";
            return timeLike ? Time(m.Groups[1].Value, minutes) : m.Value;
        });
    }

    /// <summary>Ordet med stort begyndelsesbogstav, når det, det erstatter, havde det ("Kl. 9" i starten af en sætning bliver "Klokken ni").</summary>
    private static string Word(Match match, string word) =>
        match.Value.Length > 0 && char.IsUpper(match.Value[0]) ? char.ToUpperInvariant(word[0]) + word[1..] : word;

    private static string Time(string hours, string minutes)
    {
        var h = Int(hours);
        var m = Int(minutes);
        return h <= 24 && m <= 59 ? DanishNumbers.Time(h, m) : DanishNumbers.Cardinal(h) + " " + DanishNumbers.Cardinal(m);
    }

    private static string References(string text)
    {
        text = PagesBeforeNumber().Replace(text, m => Word(m, "siderne "));
        text = PageBeforeNumber().Replace(text, m => Word(m, "side "));
        text = FloorSide().Replace(text, m => m.Groups[1].Value.ToLowerInvariant() switch
        {
            "th" => "til højre",
            "tv" => "til venstre",
            _ => "midtfor"
        } + Stop(m, text));
        return ClassAfterOrdinal().Replace(text, "klasse");
    }

    // ---------- Tegn ----------

    private static string Symbols(string text)
    {
        text = AndOr().Replace(text, m => char.IsUpper(m.Value[0]) ? "Og eller" : "og eller");
        text = WordSlashWord().Replace(text, "$1 eller $2");
        text = text.Replace("/", " ").Replace("\\", " ");
        text = OneAndAHalf().Replace(text, "halvanden");
        text = text.Replace("½", " en halv").Replace("¼", " en kvart").Replace("¾", " tre kvart");
        text = Brackets().Replace(text, ", ");
        text = text.Replace("&", " og ");
        text = Paragraphs().Replace(text, "paragrafferne ");
        text = Paragraph().Replace(text, "paragraf ");
        text = PlusBetweenNumbers().Replace(text, " plus ");
        text = PlusBeforeNumber().Replace(text, "${1}plus ");
        text = TimesBetweenNumbers().Replace(text, " gange ");
        text = text.Replace("÷", " divideret med ");
        text = EqualsSign().Replace(text, " er lig med ");
        text = Approximately().Replace(text, "cirka ");
        text = text.Replace("≈", " cirka ");
        text = NumberSign().Replace(text, "nummer ");
        text = text.Replace("#", " ");
        text = text.Replace("°", " grader ");
        text = text.Replace("²", " i anden").Replace("³", " i tredje");
        text = text.Replace("@", " snabel-a ");
        text = DomainDot().Replace(text, " punktum ");
        text = Arrow().Replace(text, " til ");
        text = text.Replace("≤", " mindre end eller lig med ").Replace("≥", " større end eller lig med ");
        text = LessThan().Replace(text, " mindre end ");
        text = GreaterThan().Replace(text, " større end ");
        text = Dash().Replace(text, ", ");
        text = LetterHyphenNumber().Replace(text, " ");
        text = Quotes().Replace(text, string.Empty);
        text = Apostrophe().Replace(text, string.Empty);
        text = text.Replace(';', ',').Replace('|', ',').Replace('•', ',').Replace('·', ',');
        text = text.Replace("*", string.Empty).Replace('_', ' ');
        return text;
    }

    // ---------- Tal ----------

    private static readonly string[] Decades =
        ["", "", "tyverne", "trediverne", "fyrrerne", "halvtredserne", "tresserne", "halvfjerdserne", "firserne", "halvfemserne"];

    private static string Numbers(string text)
    {
        text = Decade().Replace(text, m =>
        {
            var tens = m.Groups[2].Value[0] - '0';
            return tens >= 2 ? Spaced(text, m, Decades[tens]) : m.Groups[1].Value == "20" && tens == 0 ? Spaced(text, m, "totusinderne") : m.Value;
        });
        text = Ordinal().Replace(text, m =>
        {
            var value = Int(m.Groups[1].Value);
            return Spaced(text, m, DanishNumbers.Ordinal(value) ?? DanishNumbers.Cardinal(value));
        });
        text = DottedNumber().Replace(text, m => Spaced(text, m, Number(m.Value)));
        text = PlainNumber().Replace(text, m => Spaced(text, m, Words(m.Value, asYear: true)));
        return text;
    }

    /// <summary>Et tal med tusindtalsseparator, decimalkomma eller punktummer som ord. Afsnitsnumre (1.2.3) læses med "punktum".</summary>
    private static string Number(string number)
    {
        if (ThousandsNumber().IsMatch(number) || DecimalNumber().IsMatch(number))
        {
            var (whole, decimals) = SplitNumber(number);
            return decimals.Length > 0 ? DanishNumbers.Decimal(whole, decimals) : Words(whole, asYear: false);
        }

        if (number.Contains(','))
        {
            // En opremsning uden mellemrum: "1,2,3".
            return string.Join(", ", number.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(Number));
        }

        return number.Contains('.')
            ? string.Join(" punktum ", number.Split('.', StringSplitOptions.RemoveEmptyEntries).Select(x => Words(x, asYear: false)))
            : Words(number, asYear: false);
    }

    /// <summary>Heltallet og decimalerne. Punktum er tusindtalsseparator, og komma er decimaltegn. "12.50" (to cifre efter punktum) er decimaler.</summary>
    private static (string Whole, string Decimals) SplitNumber(string number)
    {
        if (number.Contains(','))
        {
            var comma = number.IndexOf(',');
            return (number[..comma].Replace(".", string.Empty), number[(comma + 1)..]);
        }

        if (!ThousandsNumber().IsMatch(number) && number.Contains('.'))
        {
            var dot = number.IndexOf('.');
            return (number[..dot], number[(dot + 1)..]);
        }

        return (number.Replace(".", string.Empty), string.Empty);
    }

    /// <summary>Et heltal som ord. Et nul først eller mere end 12 cifre: ciffer for ciffer. Fire cifre fra 1100 til 1999 er et årstal, når <paramref name="asYear"/> er sat.</summary>
    private static string Words(string digits, bool asYear)
    {
        if (digits.Length == 0)
        {
            return string.Empty;
        }

        if (digits.Length > 1 && digits[0] == '0' || digits.Length > 12)
        {
            return DanishNumbers.Digits(digits);
        }

        var value = long.Parse(digits, CultureInfo.InvariantCulture);
        return asYear && digits.Length == 4 && value is >= 1100 and <= 1999 ? DanishNumbers.Year((int)value) : DanishNumbers.Cardinal(value);
    }

    /// <summary>Ordene med mellemrum til et bogstav lige før eller efter ("A4" bliver "A fire").</summary>
    private static string Spaced(string text, Match m, string words)
    {
        var before = m.Index > 0 && char.IsLetter(text[m.Index - 1]) ? " " : string.Empty;
        var end = m.Index + m.Length;
        var after = end < text.Length && char.IsLetter(text[end]) ? " " : string.Empty;
        return before + words + after;
    }

    // ---------- Oprydning ----------

    private static string Cleanup(string text)
    {
        text = Whitespace().Replace(text, " ");
        text = SpaceBeforePunctuation().Replace(text, "$1");
        text = RepeatedCommas().Replace(text, ",");
        text = CommaAfterStop().Replace(text, "$1");
        text = CommaBeforeStop().Replace(text, "$1");
        text = CommaWithoutSpace().Replace(text, ", ");
        return text.Trim().Trim(',').Trim();
    }

    /// <summary>Det tegn, der slutter sætningen ("." "!" eller "?"), så det kan sættes på igen, hvis det er forsvundet med en forkortelse.</summary>
    private static string? SentenceStop(string text)
    {
        var end = text.TrimEnd().TrimEnd('"', '\'', ')', ']', '»', '”');
        if (end.EndsWith("...", StringComparison.Ordinal) || end.EndsWith('…'))
        {
            return ".";
        }

        return end.Length > 0 && ".!?".Contains(end[^1]) ? end[^1].ToString() : null;
    }

    /// <summary>"." når det fundne slutter med et punktum, og en ny sætning begynder lige efter (et stort bogstav).</summary>
    private static string Stop(Match m, string text)
    {
        if (!m.Value.EndsWith('.'))
        {
            return string.Empty;
        }

        var rest = text.AsSpan(m.Index + m.Length);
        var trimmed = rest.TrimStart();
        return trimmed.Length < rest.Length && trimmed.Length > 0 && char.IsUpper(trimmed[0]) ? "." : string.Empty;
    }

    private static int Int(string digits) =>
        int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var value) ? value : -1;

    // Et tal med tusindtalsseparator ("1.250.000,50"), med decimalkomma ("3,5") eller et heltal. Til beløb også "12.50".
    private const string NumberPattern = @"\d{1,3}(?:\.\d{3})+(?:,\d+)?|\d+(?:,\d+)?";
    private const string AmountPattern = @"\d{1,3}(?:\.\d{3})+(?:,\d{1,2})?|\d+(?:,\d{1,2}|\.\d{2}(?!\d))?";

    [GeneratedRegex(@"\s*(?:\.{3,}|…+|(?:\.\s){2,}\.)\s*")]
    private static partial Regex Leaders();

    [GeneratedRegex(@"(?<![\p{L}])[dD]\.\s*(?=\d)")]
    private static partial Regex DayPrefix();

    [GeneratedRegex(@"(?<![\d.\-/])(\d{4})-(\d{1,2})-(\d{1,2})(?![\d\-/])")]
    private static partial Regex IsoDate();

    [GeneratedRegex(@"(?<![\d.,])(\d{1,2})\.(\d{1,2})\.(\d{4}|\d{2})(?!\d|\.\d)")]
    private static partial Regex DottedDate();

    [GeneratedRegex(@"(?<![\d/.,])(\d{1,2})/(\d{1,2})(?:[-/](\d{4}|\d{2})|\s(\d{4}))?(?![\d/])")]
    private static partial Regex SlashDate();

    [GeneratedRegex(@"(?<![\d.,])(\d{1,2})\.?\s*(januar|februar|marts|april|maj|juni|juli|august|september|oktober|november|december|jan|febr|feb|mar|mrt|apr|jun|jul|aug|sept|sep|okt|nov|dec)\.?(?:\s+(\d{4}))?(?![\p{L}\d])", RegexOptions.IgnoreCase)]
    private static partial Regex DayMonthName();

    [GeneratedRegex(@"(?<![\p{L}])den\s+(\d{1,2})\.(\d{1,2})(?![\d.])", RegexOptions.IgnoreCase)]
    private static partial Regex DenDayMonth();

    [GeneratedRegex(@"(?<![\p{L}])den\s+(\d{1,2})\.(?!\d)", RegexOptions.IgnoreCase)]
    private static partial Regex DenDay();

    [GeneratedRegex(@"(\d)(\.?)\s*[-–—−]\s*(?=\d)")]
    private static partial Regex NumberRange();

    [GeneratedRegex(@"\+(\d{2})\s?(\d{8})(?!\d)")]
    private static partial Regex PlusPhone();

    [GeneratedRegex(@"(?<=(?:tlf|tel|telefon|mobil)\.?(?:nummer|nr\.?)?:?\s*)(\d{4})\s(\d{4})(?!\d)", RegexOptions.IgnoreCase)]
    private static partial Regex PhoneInContext();

    [GeneratedRegex(@"(?<![\d.,+])\d{8}(?![\d]|[.,]\d)")]
    private static partial Regex EightDigits();

    [GeneratedRegex(@"(?<![\p{L}\p{N}.,])[-−](?=\d)")]
    private static partial Regex NegativeSign();

    [GeneratedRegex(@"(?<![\d.,])(?<n>" + AmountPattern + @")(?:,-)?\s?(?:(?<x>mio|mia|t)\.?\s?)?(?<c>kr\.?|kroner|krone|DKK|€|EUR|euro|\$|USD|dollar|£|GBP|pund)(?![\p{L}])", RegexOptions.IgnoreCase)]
    private static partial Regex MoneyAfter();

    [GeneratedRegex(@"(?<![\p{L}])(?<c>kr\.?|DKK|€|EUR|\$|USD|£|GBP)\s?(?<n>" + AmountPattern + @")(?:,-)?(?:\s?(?<x>mio|mia)\.?(?!\p{L}))?", RegexOptions.IgnoreCase)]
    private static partial Regex MoneyBefore();

    [GeneratedRegex(@"(?<![\d.,])(?<n>\d{1,3}(?:\.\d{3})+|\d+),-")]
    private static partial Regex WholeKroner();

    [GeneratedRegex(@"(?<![\d.,])(?<n>" + NumberPattern + @")\s?(?<s>%|‰|pct\.|pct|procent|promille)(?<p>-?point)?(?![\p{L}])", RegexOptions.IgnoreCase)]
    private static partial Regex PercentSign();

    [GeneratedRegex(@"(?<![\p{L}])(?:kl|klokken)\.?\s*(\d{1,2})(?:[.:](\d{2}))?(?!\d|[.:,]\d)", RegexOptions.IgnoreCase)]
    private static partial Regex ClockTime();

    [GeneratedRegex(@"(?<![\d.,:])([01]?\d|2[0-3])[.:]([0-5]\d)(?!\d|[.,:]\d)")]
    private static partial Regex BareTime();

    [GeneratedRegex(@"(?<![\p{L}])[sS]s\.\s?(?=\d)")]
    private static partial Regex PagesBeforeNumber();

    [GeneratedRegex(@"(?<![\p{L}])[sS]\.\s?(?=\d)")]
    private static partial Regex PageBeforeNumber();

    // "3. sal th." og "st. tv."
    [GeneratedRegex(@"(?<=(?:sal|st\.?|stuen)\s)(th|tv|mf)\.?(?!\p{L})", RegexOptions.IgnoreCase)]
    private static partial Regex FloorSide();

    // "1990'erne", "90'erne" og "2000'erne". Apostroffen er fjernet af Symbols, men ’ og ´ kan stå endnu.
    [GeneratedRegex(@"(?<![\d.,])(\d{2})?(\d0)['’´-]?erne(?!\p{L})")]
    private static partial Regex Decade();

    [GeneratedRegex(@"(?<=\d\.\s?)kl\.(?!\p{L})")]
    private static partial Regex ClassAfterOrdinal();

    [GeneratedRegex(@"\b[oO]g/eller\b")]
    private static partial Regex AndOr();

    [GeneratedRegex(@"(?<![\p{L}\p{N}/.])(\p{L}{1,15})/(\p{L}{1,15})(?![\p{L}\p{N}/.])")]
    private static partial Regex WordSlashWord();

    [GeneratedRegex(@"(?<!\d)1½")]
    private static partial Regex OneAndAHalf();

    [GeneratedRegex(@"\s*[()\[\]{}]\s*")]
    private static partial Regex Brackets();

    [GeneratedRegex(@"§§\s*")]
    private static partial Regex Paragraphs();

    [GeneratedRegex(@"§\s*")]
    private static partial Regex Paragraph();

    [GeneratedRegex(@"(?<=\d)\s*\+\s*(?=\d)")]
    private static partial Regex PlusBetweenNumbers();

    [GeneratedRegex(@"(^|[\s,(])\+(?=\d)")]
    private static partial Regex PlusBeforeNumber();

    [GeneratedRegex(@"(?<=\d)\s*[x×*]\s*(?=\d)")]
    private static partial Regex TimesBetweenNumbers();

    [GeneratedRegex(@"\s*=\s*")]
    private static partial Regex EqualsSign();

    [GeneratedRegex(@"~\s*")]
    private static partial Regex Approximately();

    [GeneratedRegex(@"#\s*(?=\d)")]
    private static partial Regex NumberSign();

    [GeneratedRegex(@"(?<=\p{L})\.(?=(?:dk|com|org|net|eu|io|se|no|de|nu|info)(?![\p{L}\p{N}]))")]
    private static partial Regex DomainDot();

    [GeneratedRegex(@"\s*(?:→|->|=>)\s*")]
    private static partial Regex Arrow();

    [GeneratedRegex(@"(?<=\d)\s*<\s*(?=\d)")]
    private static partial Regex LessThan();

    [GeneratedRegex(@"(?<=\d)\s*>\s*(?=\d)")]
    private static partial Regex GreaterThan();

    // En tankestreg med mellemrum om, eller en lang tankestreg mellem ord, er en pause.
    [GeneratedRegex(@"\s+[-–—]+\s+|(?<=\p{L})[–—]+(?=\p{L})|^[-–—]+\s+|\s+[-–—]+$")]
    private static partial Regex Dash();

    [GeneratedRegex(@"(?<=\p{L})-(?=\d)")]
    private static partial Regex LetterHyphenNumber();

    [GeneratedRegex(@"[""“”„«»]")]
    private static partial Regex Quotes();

    [GeneratedRegex(@"(?<!\p{L})'|'(?!\p{L})")]
    private static partial Regex Apostrophe();

    [GeneratedRegex(@"(?<![\d.,])(\d{1,2})\.(?=\s+\p{Ll})")]
    private static partial Regex Ordinal();

    [GeneratedRegex(@"(?<![\d.,])\d+(?:[.,]\d+)+(?!\d)")]
    private static partial Regex DottedNumber();

    [GeneratedRegex(@"\d+")]
    private static partial Regex PlainNumber();

    [GeneratedRegex(@"^\d{1,3}(?:\.\d{3})+(?:,\d+)?$")]
    private static partial Regex ThousandsNumber();

    [GeneratedRegex(@"^\d+,\d+$")]
    private static partial Regex DecimalNumber();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    [GeneratedRegex(@"\s+([,.!?:;])")]
    private static partial Regex SpaceBeforePunctuation();

    [GeneratedRegex(@",(?:\s*,)+")]
    private static partial Regex RepeatedCommas();

    [GeneratedRegex(@"([.!?:]),")]
    private static partial Regex CommaAfterStop();

    [GeneratedRegex(@",([.!?:])")]
    private static partial Regex CommaBeforeStop();

    [GeneratedRegex(@",(?=[^\s\d])")]
    private static partial Regex CommaWithoutSpace();
}
