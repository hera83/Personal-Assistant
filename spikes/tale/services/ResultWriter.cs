using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace tale.Services;

/// <summary>Skriver hver måling som CSV (én række pr. prøve) og JSON (opsummering og noter) i results/.</summary>
public sealed class ResultWriter(DataPaths paths)
{
    public Run Start(string name) => new(paths.Results, name);

    public sealed class Run(string folder, string name)
    {
        private readonly List<Dictionary<string, object?>> _rows = [];
        private readonly JsonObject _summary = new() { ["measurement"] = name, ["startedUtc"] = DateTime.UtcNow };

        public string Stamp { get; } = DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);

        public void Row(Dictionary<string, object?> row) => _rows.Add(row);

        public void Note(string key, JsonNode? value) => _summary[key] = value?.DeepClone();

        public void Note(string key, object? value) => _summary[key] = value is null ? null : JsonSerializer.SerializeToNode(value);

        public JsonObject Save()
        {
            _summary["finishedUtc"] = DateTime.UtcNow;
            _summary["rows"] = _rows.Count;
            var basePath = Path.Combine(folder, $"{name}-{Stamp}");
            if (_rows.Count > 0)
            {
                var columns = _rows.SelectMany(r => r.Keys).Distinct().ToList();
                var csv = new StringBuilder();
                csv.AppendLine(string.Join(';', columns));
                foreach (var row in _rows)
                {
                    csv.AppendLine(string.Join(';', columns.Select(c => Format(row.GetValueOrDefault(c)))));
                }

                File.WriteAllText(basePath + ".csv", csv.ToString(), new UTF8Encoding(true));
            }

            File.WriteAllText(basePath + ".json", _summary.ToJsonString(new JsonSerializerOptions { WriteIndented = true, NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowNamedFloatingPointLiterals, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
            _summary["files"] = Path.GetFileName(basePath) + ".csv/.json";
            return _summary;
        }

        private static string Format(object? value) => value switch
        {
            null => string.Empty,
            double d when !double.IsFinite(d) => string.Empty,
            double d => d.ToString("0.###", CultureInfo.InvariantCulture),
            float f => f.ToString("0.###", CultureInfo.InvariantCulture),
            string s => "\"" + s.Replace("\"", "\"\"").Replace("\r", " ").Replace("\n", " ") + "\"",
            _ => Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty
        };
    }
}
