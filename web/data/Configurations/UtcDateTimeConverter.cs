using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace web.Data.Configurations;

/// <summary>
/// SQLite gemmer tidspunkter uden tidszone, så EF læser dem som DateTimeKind.Unspecified. Alle tidspunkter er UTC (dbcontext.md regel 2),
/// så de læses som UTC. Så skrives de også med "Z" i JSON.
/// </summary>
public class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    value => value,
    value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
