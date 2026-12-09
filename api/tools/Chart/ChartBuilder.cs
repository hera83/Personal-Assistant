using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using api.Extensions;
using api.Tools.Chart.Dtos;

namespace api.Tools.Chart;

/// <summary>
/// Laver et diagram ud fra det, modellen giver (step 95): tjekker, rydder op og gør tallene klar, så chatten kan vise dem. Serierne er enten punkter,
/// modellen selv skriver som <c>[x, y]</c>, eller en liste fra et tidligere kald af en funktion (<c>from</c>, <c>x</c> og <c>y</c>), så modellen
/// ikke skal skrive hundredvis af tal af (den ser kun et afkortet resultat, step 83). x er et tidspunkt, et tal eller en tekst, og y er et tal.
/// Tidspunkter med Z eller en forskydning regnes om til dansk tid (<see cref="TimeInput"/>, step 92), og en tid uden zone er dansk tid. Alle fejl er
/// <see cref="ToolException"/> med en dansk besked, der siger, hvad modellen skal rette. Ren hjælper uden afhængigheder ud over tidszonen.
/// </summary>
public static class ChartBuilder
{
    /// <summary>Visningens type i <see cref="ChartDto.Type"/>.</summary>
    public const string DisplayType = "chart";

    public const string Line = "line";
    public const string Scatter = "scatter";
    public const string Bar = "bar";

    public const string XTime = "time";
    public const string XNumber = "number";
    public const string XText = "text";

    /// <summary>Så mange serier kan være i ét diagram.</summary>
    public const int MaxSeries = 6;

    /// <summary>Så mange punkter en serie har i diagrammet. Flere gøres kortere, og det højeste og laveste punkt bliver stående.</summary>
    public const int MaxPointsPerSeries = 600;

    /// <summary>Så mange punkter en serie højst kan have, før den gøres kortere. Modellen skriver aldrig så mange, men en liste fra et kald kan.</summary>
    public const int MaxInputPoints = 50_000;

    /// <summary>Så mange søjler et søjlediagram har.</summary>
    public const int MaxBars = 60;

    /// <summary>Så mange forskellige tekster x-aksen har i linje og punkter.</summary>
    public const int MaxCategories = 200;

    private const int MaxTitleChars = 100;
    private const int MaxLabelChars = 60;

    private static readonly Regex DateOnlyText = new(@"^\d{4}-\d{2}-\d{2}$", RegexOptions.Compiled);

    /// <summary>Det færdige diagram, tallene om hver serie og antallet af rækker fra et kald, der blev sprunget over.</summary>
    public sealed record Built(ChartDto Chart, IReadOnlyList<SeriesStats> Stats, int SkippedPoints);

    /// <summary>Tallene om én serie, regnet over alle dens punkter (også dem, der blev fjernet, da den blev gjort kortere).</summary>
    public sealed record SeriesStats(string Name, int Points, double Min, double Max, double Average, string From, string To);

    private enum XType
    {
        Number,
        Time,
        Text
    }

    private readonly record struct Px(XType Type, double Number, DateTimeOffset Time, string Raw);

    private sealed record Entry(string? Name, JsonElement? Points, string? From, string? X, string? Y);

    private sealed record RawPoint(JsonElement X, JsonElement Y, string Where);

    private sealed record RawSeries(string Name, List<RawPoint> Points);

    /// <summary>
    /// Laver diagrammet. <paramref name="series"/> er en liste af <c>{name, points: [[x, y], …]}</c> eller <c>{name, from, x, y}</c>, og
    /// <paramref name="earlierResult"/> giver hele resultatet af en funktion, der er kaldt i svaret (eller null).
    /// </summary>
    public static Built Build(string? title, string? type, JsonElement series, string? xLabel, string? yLabel, string? unit, TimeZoneInfo zone,
        Func<string, string?>? earlierResult)
    {
        var kind = ParseKind(type);
        var entries = Entries(series, 0);
        if (entries.Count == 0)
        {
            throw new ToolException("Giv mindst én serie i series: {\"name\": \"…\", \"points\": [[x, y], …]}.");
        }

        if (entries.Count > MaxSeries)
        {
            throw new ToolException($"Højst {MaxSeries} serier i ét diagram. Du gav {entries.Count}.");
        }

        var cleanTitle = Clean(title, MaxTitleChars) ?? "Diagram";
        var skipped = 0;
        var raw = new List<RawSeries>();
        for (var i = 0; i < entries.Count; i++)
        {
            var name = UniqueName(Clean(entries[i].Name, MaxLabelChars) ?? (entries.Count == 1 ? cleanTitle : $"Serie {i + 1}"), raw);
            raw.Add(entries[i].From is { Length: > 0 } function
                ? FromEarlierResult(name, function, entries[i].X, entries[i].Y, earlierResult, ref skipped)
                : new RawSeries(name, InlinePoints(name, entries[i].Points)));
        }

        // x: det samme på alle punkter. En tekst gør alle x til tekst, et tidspunkt og et tal sammen er en fejl.
        var parsed = raw.Select(s => s.Points.Select(p => ParseX(p.X, zone, p.Where)).ToList()).ToList();
        var all = parsed.SelectMany(x => x).ToList();
        var xType = all.Any(x => x.Type == XType.Text) ? XType.Text
            : all.Any(x => x.Type == XType.Time) && all.Any(x => x.Type == XType.Number)
                ? throw new ToolException("x-værdierne er en blanding af tidspunkter og tal. Brug det samme på alle punkter i alle serier.")
            : all.Any(x => x.Type == XType.Time) ? XType.Time : XType.Number;

        var categories = new List<string>();
        var categoryIndex = new Dictionary<string, int>(StringComparer.Ordinal);
        var built = new List<(string Name, List<(double X, double Y)> Points)>();
        for (var s = 0; s < raw.Count; s++)
        {
            var points = new List<(double X, double Y)>(raw[s].Points.Count);
            for (var p = 0; p < raw[s].Points.Count; p++)
            {
                var y = Number(raw[s].Points[p].Y) ?? throw new ToolException($"{raw[s].Points[p].Where} har ikke en y-værdi som tal.");
                var x = parsed[s][p];
                double xValue;
                if (xType == XType.Text)
                {
                    if (!categoryIndex.TryGetValue(x.Raw, out var index))
                    {
                        index = categories.Count;
                        categories.Add(x.Raw);
                        categoryIndex[x.Raw] = index;
                    }

                    xValue = index;
                }
                else
                {
                    xValue = xType == XType.Time ? x.Time.ToUnixTimeMilliseconds() : x.Number;
                }

                points.Add((xValue, y));
            }

            if (points.Count == 0)
            {
                throw new ToolException($"Serien {raw[s].Name} har ingen punkter.");
            }

            built.Add((raw[s].Name, xType == XType.Text ? points : points.OrderBy(x => x.X).ToList()));
        }

        var limit = kind == Bar ? MaxBars : MaxCategories;
        if (xType == XType.Text && categories.Count > limit)
        {
            throw new ToolException($"x-aksen har {categories.Count} forskellige tekster, og højst {limit} kan vises. Gruppér tallene, eller vælg færre.");
        }

        if (kind == Bar && xType != XType.Text && built.SelectMany(x => x.Points).Select(x => x.X).Distinct().Count() > MaxBars)
        {
            throw new ToolException($"Søjlediagrammet har for mange søjler (højst {MaxBars}). Brug en linje eller punkter, eller gruppér tallene.");
        }

        var dateOnly = xType == XType.Time && built.SelectMany(x => x.Points)
            .All(x => TimeZoneInfo.ConvertTime(DateTimeOffset.FromUnixTimeMilliseconds((long)x.X), zone).TimeOfDay == TimeSpan.Zero);

        var total = built.Sum(x => x.Points.Count);
        var stats = built.Select(x => Describe(x.Name, x.Points, xType, categories, zone, dateOnly)).ToList();
        var downsampled = false;
        var series2 = new List<ChartSeriesDto>();
        foreach (var (name, points) in built)
        {
            var shown = kind != Bar && points.Count > MaxPointsPerSeries ? Decimate(points, MaxPointsPerSeries) : points;
            downsampled |= shown.Count < points.Count;
            series2.Add(new ChartSeriesDto { Name = name, Points = shown.Select(x => new[] { x.X, Math.Round(x.Y, 6) }).ToList() });
        }

        var chart = new ChartDto
        {
            Title = cleanTitle,
            Kind = kind,
            XKind = xType switch { XType.Time => XTime, XType.Text => XText, _ => XNumber },
            XDateOnly = dateOnly,
            XLabel = Clean(xLabel, MaxLabelChars),
            YLabel = Clean(yLabel, MaxLabelChars),
            Unit = Clean(unit, 20),
            TimeZone = xType == XType.Time ? IanaId(zone) : null,
            Categories = xType == XType.Text ? categories : [],
            Series = series2,
            TotalPoints = total,
            Downsampled = downsampled
        };
        return new Built(chart, stats, skipped);
    }

    /// <summary>
    /// Gør en lang serie kortere til højst <paramref name="max"/> punkter: det første og sidste punkt og det laveste og højeste i hver del,
    /// i rækkefølge, så toppe og bunde bliver stående. Punkterne skal være sorteret efter x.
    /// </summary>
    public static List<(double X, double Y)> Decimate(IReadOnlyList<(double X, double Y)> points, int max)
    {
        if (points.Count <= max || max < 4)
        {
            return points.ToList();
        }

        var buckets = Math.Max(1, (max - 2) / 2);
        var result = new List<(double X, double Y)>(max) { points[0] };
        var size = (points.Count - 2) / (double)buckets;
        for (var bucket = 0; bucket < buckets; bucket++)
        {
            var start = 1 + (int)(bucket * size);
            var end = bucket == buckets - 1 ? points.Count - 1 : 1 + (int)((bucket + 1) * size);
            if (start >= end)
            {
                continue;
            }

            var low = start;
            var high = start;
            for (var i = start + 1; i < end; i++)
            {
                if (points[i].Y < points[low].Y)
                {
                    low = i;
                }

                if (points[i].Y > points[high].Y)
                {
                    high = i;
                }
            }

            if (low == high)
            {
                result.Add(points[low]);
            }
            else
            {
                result.Add(points[Math.Min(low, high)]);
                result.Add(points[Math.Max(low, high)]);
            }
        }

        result.Add(points[^1]);
        return result;
    }

    private static string ParseKind(string? type)
    {
        var text = (type ?? string.Empty).Trim().ToLowerInvariant();
        if (text.Length == 0)
        {
            return Line;
        }

        if (text.Contains("søjle") || text.Contains("sojle") || text.Contains("bar") || text.Contains("column"))
        {
            return Bar;
        }

        if (text.Contains("punkt") || text.Contains("dot") || text.Contains("scatter") || text.Contains("prik") || text.Contains("point"))
        {
            return Scatter;
        }

        if (text.Contains("lin") || text.Contains("kurve") || text.Contains("curve"))
        {
            return Line;
        }

        throw new ToolException("type skal være line (linje), scatter (punkter) eller bar (søjler).");
    }

    /// <summary>Serierne i series, som de er skrevet: en liste af serier, én serie, et objekt med navn → punkter eller en liste af par.</summary>
    private static List<Entry> Entries(JsonElement series, int depth)
    {
        switch (series.ValueKind)
        {
            case JsonValueKind.String when depth == 0:
            {
                // En lille model skriver nogle gange listen som tekst.
                try
                {
                    using var inner = JsonDocument.Parse(series.GetString() ?? string.Empty);
                    return Entries(inner.RootElement.Clone(), depth + 1);
                }
                catch (JsonException)
                {
                    throw new ToolException("series skal være en liste af serier: [{\"name\": \"…\", \"points\": [[x, y], …]}].");
                }
            }

            case JsonValueKind.Array:
            {
                var items = series.EnumerateArray().ToList();
                if (items.Count == 0)
                {
                    return [];
                }

                // En liste af par (eller bare tal) er én serie uden navn.
                if (items[0].ValueKind is JsonValueKind.Array or JsonValueKind.Number)
                {
                    return [new Entry(null, series.Clone(), null, null, null)];
                }

                return items.Select(x => x.ValueKind == JsonValueKind.Object
                        ? EntryFrom(x)
                        : throw new ToolException("Hver serie i series skal være et objekt: {\"name\": \"…\", \"points\": [[x, y], …]}."))
                    .ToList();
            }

            case JsonValueKind.Object:
            {
                if (Has(series, "points", "data", "values", "from", "source"))
                {
                    return [EntryFrom(series)];
                }

                // {"Molly": [[x, y], …], "Peter": […]}: navnet er nøglen.
                var named = series.EnumerateObject().Where(x => x.Value.ValueKind == JsonValueKind.Array)
                    .Select(x => new Entry(x.Name, x.Value.Clone(), null, null, null)).ToList();
                return named;
            }

            default:
                throw new ToolException("series skal være en liste af serier: [{\"name\": \"…\", \"points\": [[x, y], …]}].");
        }
    }

    private static Entry EntryFrom(JsonElement item)
    {
        var points = First(item, "points", "data", "values");
        return new Entry(Text(First(item, "name", "label", "title")), points?.ValueKind == JsonValueKind.Array ? points.Value.Clone() : null,
            Text(First(item, "from", "source")), Text(First(item, "x", "xField")), Text(First(item, "y", "yField")));
    }

    private static bool Has(JsonElement item, params string[] names) => First(item, names) is not null;

    private static JsonElement? First(JsonElement item, params string[] names)
    {
        foreach (var name in names)
        {
            if (ChartRows.Field(item, name) is { ValueKind: not (JsonValueKind.Null or JsonValueKind.Undefined) } value)
            {
                return value;
            }
        }

        return null;
    }

    private static string? Text(JsonElement? value) => value is { ValueKind: JsonValueKind.String } v ? v.GetString() : null;

    /// <summary>Punkterne, modellen selv har skrevet: par <c>[x, y]</c>, objekter med x og y eller bare tal (så er x nummeret).</summary>
    private static List<RawPoint> InlinePoints(string seriesName, JsonElement? points)
    {
        if (points is not { ValueKind: JsonValueKind.Array } array)
        {
            throw new ToolException($"Serien {seriesName} mangler points: [[x, y], …], eller from, x og y til tal fra et tidligere kald.");
        }

        var items = array.EnumerateArray().ToList();
        if (items.Count > MaxInputPoints)
        {
            throw new ToolException($"Serien {seriesName} har {items.Count} punkter, og højst {MaxInputPoints} kan bruges.");
        }

        var result = new List<RawPoint>(items.Count);
        for (var i = 0; i < items.Count; i++)
        {
            var where = $"Punkt {i + 1} i serien {seriesName}";
            var item = items[i];
            switch (item.ValueKind)
            {
                case JsonValueKind.Array when item.GetArrayLength() >= 2:
                    result.Add(new RawPoint(item[0], item[1], where));
                    break;
                case JsonValueKind.Object:
                    var x = First(item, "x", "time", "timestamp", "date", "label", "category", "name", "t");
                    var y = First(item, "y", "value", "v");
                    result.Add(x is not null && y is not null
                        ? new RawPoint(x.Value, y.Value, where)
                        : throw new ToolException($"{where} skal have x og y."));
                    break;
                case JsonValueKind.Number:
                    result.Add(new RawPoint(JsonSerializer.SerializeToElement(i + 1), item, where));
                    break;
                default:
                    throw new ToolException($"{where} er ikke et par [x, y].");
            }
        }

        return result;
    }

    /// <summary>
    /// Punkterne fra det seneste kald af funktionen i svaret. Rækker uden en x-værdi eller uden et tal på y springes over og tælles med i
    /// <paramref name="skipped"/> (en måling kan mangle).
    /// </summary>
    private static RawSeries FromEarlierResult(string name, string function, string? xField, string? yField, Func<string, string?>? earlierResult,
        ref int skipped)
    {
        var result = earlierResult?.Invoke(function.Trim());
        if (string.IsNullOrWhiteSpace(result))
        {
            throw new ToolException(
                $"Funktionen {function} er ikke kaldt i dette svar, eller kaldet fejlede, så der er ingen tal at tage. Kald den først, eller skriv punkterne selv i points.");
        }

        var rows = ChartRows.Find(result);
        if (rows.Count == 0)
        {
            throw new ToolException($"Resultatet af {function} har ingen liste med rækker. Skriv punkterne selv i points.");
        }

        // Step 97: skrev modellen ikke x og y (en lille model glemmer dem), så er tiden feltet med et tidspunkt, og værdien det tal, der hedder noget
        // som value. Kan felterne ikke findes, siger fejlen, hvad der står i rækkerne.
        var guess = GuessFields(rows);
        var guessed = string.IsNullOrWhiteSpace(xField) || string.IsNullOrWhiteSpace(yField);
        xField = string.IsNullOrWhiteSpace(xField) ? guess.X : xField;
        yField = string.IsNullOrWhiteSpace(yField) ? guess.Y : yField;
        if (string.IsNullOrWhiteSpace(xField) || string.IsNullOrWhiteSpace(yField))
        {
            throw new ToolException($"Skriv x og y: navnet på feltet med x-værdien og feltet med y-værdien i resultatet af {function}. " +
                                    $"Felterne er: {string.Join(", ", ChartRows.FieldNames(rows))}.");
        }

        var points = RowPoints(function, rows, xField, yField, ref skipped);
        if (points.Count == 0 && !guessed && guess.X is not null && guess.Y is not null &&
            (!string.Equals(guess.X, xField, StringComparison.OrdinalIgnoreCase) || !string.Equals(guess.Y, yField, StringComparison.OrdinalIgnoreCase)))
        {
            // Felterne, modellen skrev, findes ikke i rækkerne: de, der passer, bruges i stedet.
            skipped = 0;
            xField = guess.X;
            yField = guess.Y;
            points = RowPoints(function, rows, xField, yField, ref skipped);
        }

        if (points.Count == 0)
        {
            var fieldNames = string.Join(", ", ChartRows.FieldNames(rows));
            throw new ToolException($"Ingen række i resultatet af {function} har både »{xField}« og »{yField}« som tal. Felterne er: {fieldNames}.");
        }

        if (points.Count > MaxInputPoints)
        {
            throw new ToolException($"Resultatet af {function} har {points.Count} rækker, og højst {MaxInputPoints} kan bruges. Hent en kortere periode.");
        }

        return new RawSeries(name, points);
    }

    private static List<RawPoint> RowPoints(string function, List<JsonElement> rows, string xField, string yField, ref int skipped)
    {
        var points = new List<RawPoint>(rows.Count);
        for (var i = 0; i < rows.Count; i++)
        {
            var x = ChartRows.Field(rows[i], xField);
            var y = ChartRows.Field(rows[i], yField);
            if (x is null or { ValueKind: JsonValueKind.Null or JsonValueKind.Undefined or JsonValueKind.Object or JsonValueKind.Array } ||
                y is null || Number(y.Value) is null)
            {
                skipped++;
                continue;
            }

            points.Add(new RawPoint(x.Value, y.Value, $"Række {i + 1} i {function}"));
        }

        return points;
    }

    // Navne på felter med tiden og med værdien, i den rækkefølge de foretrækkes (sidste del af stien, uden forskel på store og små bogstaver).
    private static readonly string[] TimeFieldNames =
        ["readingtime", "time", "timestamp", "datetime", "date", "dato", "tid", "at", "systemtime", "displaytime", "createdat", "t"];

    private static readonly string[] ValueFieldNames =
        ["value", "mmol", "mmoll", "glucose", "mgdl", "reading", "amount", "total", "average", "avg", "mean", "count", "y", "v"];

    /// <summary>
    /// Feltet med tiden og feltet med værdien i rækkerne (step 97), eller null, hvor de ikke kan findes entydigt. Tiden er et felt med tekst, der er et
    /// tidspunkt. Værdien er det tal, der hedder noget som value, eller det eneste tal, der er (ud over tiden).
    /// </summary>
    private static (string? X, string? Y) GuessFields(IReadOnlyList<JsonElement> rows)
    {
        if (rows.Count == 0)
        {
            return (null, null);
        }

        var names = ChartRows.FieldNames(rows);
        var sample = rows.Take(5).ToList();
        string Last(string name) => name[(name.LastIndexOf('.') + 1)..].ToLowerInvariant();

        var times = names.Where(name => sample.Any(row => ChartRows.Field(row, name) is { ValueKind: JsonValueKind.String } v &&
                                                           !string.IsNullOrWhiteSpace(v.GetString()) && !v.GetString()!.All(char.IsAsciiDigit) &&
                                                           TimeInput.TryParse(v.GetString(), out _))).ToList();
        var x = times.OrderBy(name => TimeFieldNames.ToList().IndexOf(Last(name)) is var index and >= 0 ? index : int.MaxValue).FirstOrDefault();

        var numbers = names.Where(name => name != x && sample.Any(row => ChartRows.Field(row, name) is { ValueKind: JsonValueKind.Number })).ToList();
        var y = numbers.Select(name => (Name: name, Rank: ValueFieldNames.ToList().IndexOf(Last(name)))).Where(item => item.Rank >= 0)
                    .OrderBy(item => item.Rank).Select(item => item.Name).FirstOrDefault() ??
                (numbers.Count == 1 ? numbers[0] : null);
        return (x, y);
    }

    private static Px ParseX(JsonElement x, TimeZoneInfo zone, string where)
    {
        switch (x.ValueKind)
        {
            case JsonValueKind.Number:
            {
                var number = x.GetDouble();
                return IsUnixLike(number, out var unix)
                    ? new Px(XType.Time, 0, unix, number.ToString("0", CultureInfo.InvariantCulture))
                    : new Px(XType.Number, number, default, number.ToString("G", CultureInfo.InvariantCulture));
            }

            case JsonValueKind.String:
            {
                var text = (x.GetString() ?? string.Empty).Trim();
                if (text.Length == 0)
                {
                    throw new ToolException($"{where} har en tom x-værdi.");
                }

                if (TimeInput.TryParse(text, out var time))
                {
                    return new Px(XType.Time, 0, time.Resolve(zone, out _, out _), text);
                }

                if (DateOnlyText.IsMatch(text) && DateTime.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                {
                    return new Px(XType.Time, 0, new DateTimeOffset(date, zone.GetUtcOffset(date)), text);
                }

                return TryDouble(text, out var number)
                    ? new Px(XType.Number, number, default, text)
                    : new Px(XType.Text, 0, default, text);
            }

            default:
                throw new ToolException($"{where} har ikke en x-værdi, der er et tidspunkt, et tal eller en tekst.");
        }
    }

    /// <summary>Et helt tal, der ligner et Unix-tidsstempel i sekunder eller millisekunder mellem år 2000 og 2100 (som TimeInput, step 92).</summary>
    private static bool IsUnixLike(double number, out DateTimeOffset time)
    {
        time = default;
        if (number != Math.Floor(number))
        {
            return false;
        }

        const double fromSeconds = 946_684_800;
        const double toSeconds = 4_102_444_800;
        if (number >= fromSeconds && number <= toSeconds)
        {
            time = DateTimeOffset.FromUnixTimeSeconds((long)number);
            return true;
        }

        if (number >= fromSeconds * 1000 && number <= toSeconds * 1000)
        {
            time = DateTimeOffset.FromUnixTimeMilliseconds((long)number);
            return true;
        }

        return false;
    }

    /// <summary>Et tal fra et JSON-tal eller en tekst som "5,6" eller "5.6", ellers null.</summary>
    private static double? Number(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.Number when double.IsFinite(value.GetDouble()) => value.GetDouble(),
        JsonValueKind.String when TryDouble(value.GetString() ?? string.Empty, out var number) => number,
        _ => null
    };

    private static bool TryDouble(string text, out double number)
    {
        var compact = text.Trim().Replace(" ", string.Empty);
        compact = compact.Contains(',') && compact.Contains('.') ? compact.Replace(".", string.Empty).Replace(',', '.') : compact.Replace(',', '.');
        return double.TryParse(compact, NumberStyles.Float, CultureInfo.InvariantCulture, out number) && double.IsFinite(number);
    }

    private static SeriesStats Describe(string name, List<(double X, double Y)> points, XType xType, List<string> categories, TimeZoneInfo zone, bool dateOnly)
    {
        string Label(double x) => xType switch
        {
            XType.Time => TimeZoneInfo.ConvertTime(DateTimeOffset.FromUnixTimeMilliseconds((long)x), zone)
                .ToString(dateOnly ? "yyyy-MM-dd" : "yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture),
            XType.Text => categories[(int)x],
            _ => x.ToString("G", CultureInfo.InvariantCulture)
        };

        return new SeriesStats(name, points.Count, Math.Round(points.Min(x => x.Y), 6), Math.Round(points.Max(x => x.Y), 6),
            Math.Round(points.Average(x => x.Y), 2), Label(points[0].X), Label(points[^1].X));
    }

    private static string UniqueName(string name, List<RawSeries> existing)
    {
        var candidate = name;
        for (var n = 2; existing.Any(x => string.Equals(x.Name, candidate, StringComparison.OrdinalIgnoreCase)); n++)
        {
            candidate = $"{name} ({n})";
        }

        return candidate;
    }

    private static string? Clean(string? text, int maxChars)
    {
        var value = string.Join(' ', (text ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return value.Length == 0 ? null : value.Length <= maxChars ? value : value[..maxChars].TrimEnd();
    }

    /// <summary>Tidszonens IANA-navn (Europe/Copenhagen), som en browser kan bruge. null, hvis det ikke kan findes.</summary>
    private static string? IanaId(TimeZoneInfo zone)
    {
        if (zone.HasIanaId)
        {
            return zone.Id;
        }

        return TimeZoneInfo.TryConvertWindowsIdToIanaId(zone.Id, out var iana) ? iana : null;
    }
}
