using System.Globalization;
using System.Text.Json;
using api.Managers.Mail.Dtos;

namespace api.Tools.MailReading;

/// <summary>Det, mail-værktøjerne deler (step 20): argumenter, dansk tid, lister i tekst og fejl til modellen (ren hjælper).</summary>
public static class MailToolTexts
{
    public const string NoMailbox = "Du har ingen postkasse. En administrator kan sætte assistentens postkasse op under Indstillinger → Postkasse.";

    private static readonly CultureInfo Danish = CultureInfo.GetCultureInfo("da-DK");

    /// <summary>Et tekstargument fra modellens kald, eller null.</summary>
    public static string? Text(JsonElement arguments, string name) =>
        arguments.ValueKind == JsonValueKind.Object && arguments.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()?.Trim()
            : null;

    public static bool Flag(JsonElement arguments, string name) =>
        arguments.ValueKind == JsonValueKind.Object && arguments.TryGetProperty(name, out var value) &&
        (value.ValueKind == JsonValueKind.True || value.ValueKind == JsonValueKind.String && bool.TryParse(value.GetString(), out var parsed) && parsed);

    /// <summary>Adresser adskilt af komma eller semikolon.</summary>
    public static List<string> Addresses(string? value) =>
        string.IsNullOrWhiteSpace(value) ? [] : [value];

    /// <summary>Stier adskilt af semikolon eller linjeskift (en sti kan indeholde komma).</summary>
    public static List<string> Paths(string? value) =>
        string.IsNullOrWhiteSpace(value) ? [] : value.Split([';', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();

    public static Guid? Id(string? value) => Guid.TryParse(value?.Trim(), out var id) ? id : null;

    /// <summary>Et tidspunkt i dansk tid til modellen, fx "2026-11-27 10:15".</summary>
    public static string Local(DateTime utc, TimeZoneInfo timeZone) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), timeZone).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

    public static string Weekday(DateTime utc, TimeZoneInfo timeZone) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), timeZone).ToString("dddd", Danish);

    /// <summary>"a, b og c".</summary>
    public static string Join(IReadOnlyList<string> values) =>
        values.Count <= 1 ? string.Join(string.Empty, values) : string.Join(", ", values.Take(values.Count - 1)) + " og " + values[^1];

    /// <summary>Et udfald, der ikke er Success, som fejl til modellen (tools.md regel 6).</summary>
    public static ToolException Fail<T>(MailResultDto<T> result) =>
        new(result.Outcome == MailOutcome.NoMailbox ? NoMailbox : result.Error ?? "Handlingen fejlede.");
}
