using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using api.Infrastructure.AiAdapters.Dtos;

namespace api.Managers.Conversations;

/// <summary>
/// Et kald af en af de tilbudte funktioner, som modellen skrev som tekst i stedet for at kalde den (step 65). I målingen svarede gemma4:e4b-it-qat
/// <c>read_document_aloud(path="…", skip=[])</c> efter et skub, og efter skubbene blev svaret tomt. Er hele teksten ét kald, køres det som et rigtigt
/// kald med de samme tilladelser og den samme bekræftelse. Formerne er Python (<c>navn(path="…", skip=[])</c>, også med <c>print(…)</c> eller
/// <c>default_api.</c> foran), et JSON-objekt som argument (<c>navn({"path": "…"})</c>) og JSON med navnet og argumenterne
/// (<c>{"name": "navn", "arguments": {…}}</c>), alle også i en kodeblok. Alt andet, også et kald inde i et svar, er ikke et kald.
/// </summary>
public static partial class TextToolCall
{
    /// <summary>En længere tekst er et svar og ikke et kald.</summary>
    public const int MaxChars = 50_000;

    private const int MaxDepth = 32;

    private static readonly string[] ArgumentKeys = ["arguments", "parameters", "args"];
    private static readonly HashSet<string> JsonCallKeys = ["name", "arguments", "parameters", "args", "type", "id"];

    /// <summary>Kaldet, når hele teksten er ét kald af en af funktionerne, ellers null. Navnet er funktionens navn, som det står i listen.</summary>
    public static AiToolCallDto? TryParse(string text, IReadOnlyCollection<string> functions)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Length > MaxChars || functions.Count == 0)
        {
            return null;
        }

        var body = Unwrap(text.Trim());
        var parsed = body.StartsWith('{') ? ParseJsonCall(body) : ParseCallExpression(body);
        if (parsed is null)
        {
            return null;
        }

        var name = functions.FirstOrDefault(x => string.Equals(x, parsed.Value.Name, StringComparison.OrdinalIgnoreCase));
        if (name is null)
        {
            return null;
        }

        using var document = JsonDocument.Parse(parsed.Value.Arguments.ToJsonString());
        return new AiToolCallDto
        {
            Id = $"text_call_{Guid.NewGuid():N}",
            Name = name,
            Arguments = document.RootElement.Clone()
        };
    }

    /// <summary>
    /// En fil skrevet som tekst (step 65): første linje er stien til et Markdown-dokument i en af rødderne (fx »Dokumenthotel/Rapporter/Varmepumper.md«,
    /// også i ** eller ` og med kolon), og resten er indholdet, også i en kodeblok. I målingen svarede gemma4:e4b-it-qat sådan på »Gem en kort rapport om
    /// fordelene ved varmepumper i dokument hotellet« i stedet for at kalde funktionen, også efter skubbene. Kaldet er function (create_file) med path
    /// og content, ellers null. Samtalen bruger det kun, når brugeren har bedt om at gemme noget.
    /// </summary>
    public static AiToolCallDto? TryParseFile(string text, string function)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Length > MaxChars)
        {
            return null;
        }

        var file = FileWrittenAsText().Match(text.Trim());
        if (!file.Success)
        {
            return null;
        }

        var rest = file.Groups["rest"].Value.Trim();
        var block = CodeFence().Match(rest) is { Success: true } whole ? whole : FirstCodeBlock().Match(rest);
        var content = block.Success ? block.Groups["body"].Value.Trim() : rest;

        // Et dokument har mindst to linjer. Én linje efter stien er en sætning (»Skal jeg gemme den?«) og ikke indholdet.
        if (content.Split('\n').Count(x => x.Trim().Length > 0) < 2)
        {
            return null;
        }

        using var document = JsonDocument.Parse(new JsonObject { ["path"] = file.Groups["path"].Value.Trim(), ["content"] = content }.ToJsonString());
        return new AiToolCallDto
        {
            Id = $"text_call_{Guid.NewGuid():N}",
            Name = function,
            Arguments = document.RootElement.Clone()
        };
    }

    private static string Unwrap(string text)
    {
        var body = text;
        var fence = CodeFence().Match(body);
        if (fence.Success)
        {
            body = fence.Groups["body"].Value.Trim();
        }

        // Gemmas tool_code: print(default_api.navn(…)).
        var print = PrintCall().Match(body);
        if (print.Success)
        {
            body = print.Groups["body"].Value.Trim();
        }

        body = body.TrimEnd(';').TrimEnd();
        var prefix = ApiPrefix().Match(body);
        return prefix.Success ? body[prefix.Length..] : body;
    }

    private static (string Name, JsonObject Arguments)? ParseCallExpression(string body)
    {
        var head = CallHead().Match(body);
        if (!head.Success)
        {
            return null;
        }

        var reader = new Reader(body, head.Length);
        var arguments = reader.ReadArguments();
        return arguments is not null && reader.AtEnd() ? (head.Groups["name"].Value, arguments) : null;
    }

    private static (string Name, JsonObject Arguments)? ParseJsonCall(string body)
    {
        JsonObject call;
        try
        {
            if (JsonNode.Parse(body) is not JsonObject parsed)
            {
                return null;
            }

            call = parsed;
            if (call.Any(x => !JsonCallKeys.Contains(x.Key)) || call["name"] is not JsonValue nameValue || !nameValue.TryGetValue<string>(out var name))
            {
                return null;
            }

            var key = ArgumentKeys.FirstOrDefault(call.ContainsKey);
            var arguments = key is null ? new JsonObject() : call[key] switch
            {
                JsonObject value => JsonNode.Parse(value.ToJsonString()) as JsonObject,
                JsonValue value when value.TryGetValue<string>(out var json) => JsonNode.Parse(json) as JsonObject,
                null => new JsonObject(),
                _ => null
            };

            return arguments is null ? null : (name, arguments);
        }
        catch (Exception exception) when (exception is JsonException or ArgumentException or InvalidOperationException or FormatException)
        {
            return null;
        }
    }

    [GeneratedRegex(@"^```[A-Za-z_]*[ \t]*\r?\n(?<body>[\s\S]*?)\r?\n?```$")]
    private static partial Regex CodeFence();

    [GeneratedRegex(@"^```[A-Za-z_]*[ \t]*\r?\n(?<body>[\s\S]*?)\r?\n```")]
    private static partial Regex FirstCodeBlock();

    // Stien alene på første linje: en af rødderne (også »Dokumenthotellet« og »Dokument hotel«, som create_file retter) og et navn, der ender på .md.
    [GeneratedRegex(@"^(?:\*\*|`)?(?<path>(?:Dokument\s?hotel(?:let)?|Møder|Projekter)/[^\r\n*`]*?[^\r\n*`/]\.md)(?:\*\*|`)?[ \t]*:?[ \t]*\r?\n(?<rest>[\s\S]+)$",
        RegexOptions.IgnoreCase)]
    private static partial Regex FileWrittenAsText();

    [GeneratedRegex(@"^print\s*\((?<body>[\s\S]*)\)$")]
    private static partial Regex PrintCall();

    [GeneratedRegex(@"^(?:default_api|functions|tools)\.")]
    private static partial Regex ApiPrefix();

    [GeneratedRegex(@"^(?<name>[A-Za-z_][A-Za-z0-9_\-]*)\s*\(")]
    private static partial Regex CallHead();

    [GeneratedRegex(@"\G-?\d+(?:\.\d+)?(?:[eE][+-]?\d+)?")]
    private static partial Regex NumberAt();

    [GeneratedRegex(@"\G[A-Za-z_][A-Za-z0-9_]*")]
    private static partial Regex IdentifierAt();

    /// <summary>Læser argumenterne i et kald som Python-nøgleord (<c>navn="…"</c>, også <c>navn: "…"</c>) eller ét JSON-objekt.</summary>
    private sealed class Reader(string text, int position)
    {
        private int _position = position;

        private char Peek => _position < text.Length ? text[_position] : '\0';

        public bool AtEnd()
        {
            SkipWhitespace();
            return _position == text.Length;
        }

        public JsonObject? ReadArguments()
        {
            SkipWhitespace();
            if (Peek == '{')
            {
                if (ReadValue(0, out var value) is false || value is not JsonObject json)
                {
                    return null;
                }

                SkipWhitespace();
                if (Peek == ',')
                {
                    _position++;
                    SkipWhitespace();
                }

                return Consume(')') ? json : null;
            }

            var arguments = new JsonObject();
            while (true)
            {
                SkipWhitespace();
                if (Consume(')'))
                {
                    return arguments;
                }

                var key = ReadKey();
                SkipWhitespace();
                if (key is null || !(Consume('=') || Consume(':')))
                {
                    return null;
                }

                if (!ReadValue(0, out var value))
                {
                    return null;
                }

                arguments[key] = value;
                SkipWhitespace();
                if (Consume(','))
                {
                    continue;
                }

                return Consume(')') ? arguments : null;
            }
        }

        private bool ReadValue(int depth, out JsonNode? value)
        {
            value = null;
            SkipWhitespace();
            if (depth > MaxDepth)
            {
                return false;
            }

            switch (Peek)
            {
                case '"' or '\'':
                    var text1 = ReadString();
                    value = text1 is null ? null : JsonValue.Create(text1);
                    return text1 is not null;
                case '[':
                    return ReadArray(depth, out value);
                case '{':
                    return ReadObject(depth, out value);
            }

            var number = NumberAt().Match(text, _position);
            if (number.Success)
            {
                _position += number.Length;
                value = JsonNode.Parse(number.Value);
                return true;
            }

            var word = IdentifierAt().Match(text, _position);
            if (!word.Success)
            {
                return false;
            }

            _position += word.Length;
            switch (word.Value)
            {
                case "true" or "True":
                    value = JsonValue.Create(true);
                    return true;
                case "false" or "False":
                    value = JsonValue.Create(false);
                    return true;
                case "null" or "None":
                    return true;
                default:
                    return false;
            }
        }

        private bool ReadArray(int depth, out JsonNode? value)
        {
            value = null;
            _position++;
            var array = new JsonArray();
            while (true)
            {
                SkipWhitespace();
                if (Consume(']'))
                {
                    value = array;
                    return true;
                }

                if (!ReadValue(depth + 1, out var item))
                {
                    return false;
                }

                array.Add(item);
                SkipWhitespace();
                if (!Consume(',') && Peek != ']')
                {
                    return false;
                }
            }
        }

        private bool ReadObject(int depth, out JsonNode? value)
        {
            value = null;
            _position++;
            var json = new JsonObject();
            while (true)
            {
                SkipWhitespace();
                if (Consume('}'))
                {
                    value = json;
                    return true;
                }

                var key = ReadKey();
                SkipWhitespace();
                if (key is null || !(Consume(':') || Consume('=')) || !ReadValue(depth + 1, out var item))
                {
                    return false;
                }

                json[key] = item;
                SkipWhitespace();
                if (!Consume(',') && Peek != '}')
                {
                    return false;
                }
            }
        }

        private string? ReadKey()
        {
            if (Peek is '"' or '\'')
            {
                return ReadString();
            }

            var word = IdentifierAt().Match(text, _position);
            if (!word.Success)
            {
                return null;
            }

            _position += word.Length;
            return word.Value;
        }

        // En tekst i '…', "…" eller med tre anførselstegn. Linjeskift i teksten tæller med, fordi modeller skriver dem i indholdet af en fil.
        private string? ReadString()
        {
            var quote = Peek;
            var triple = _position + 2 < text.Length && text[_position + 1] == quote && text[_position + 2] == quote;
            _position += triple ? 3 : 1;
            var result = new StringBuilder();
            while (_position < text.Length)
            {
                var c = text[_position];
                if (c == '\\' && _position + 1 < text.Length)
                {
                    AppendEscape(result);
                    continue;
                }

                if (c == quote)
                {
                    if (!triple)
                    {
                        _position++;
                        return result.ToString();
                    }

                    if (_position + 2 < text.Length && text[_position + 1] == quote && text[_position + 2] == quote)
                    {
                        _position += 3;
                        return result.ToString();
                    }
                }

                result.Append(c);
                _position++;
            }

            return null;
        }

        private void AppendEscape(StringBuilder result)
        {
            var next = text[_position + 1];
            _position += 2;
            switch (next)
            {
                case 'n': result.Append('\n'); break;
                case 't': result.Append('\t'); break;
                case 'r': result.Append('\r'); break;
                case 'b': result.Append('\b'); break;
                case 'f': result.Append('\f'); break;
                case '\n': break;
                case '"' or '\'' or '\\' or '/': result.Append(next); break;
                case 'u' when _position + 4 <= text.Length &&
                              ushort.TryParse(text.AsSpan(_position, 4), System.Globalization.NumberStyles.HexNumber, null, out var code):
                    result.Append((char)code);
                    _position += 4;
                    break;
                default:
                    result.Append('\\').Append(next);
                    break;
            }
        }

        private bool Consume(char c)
        {
            if (Peek != c)
            {
                return false;
            }

            _position++;
            return true;
        }

        private void SkipWhitespace()
        {
            while (_position < text.Length && char.IsWhiteSpace(text[_position]))
            {
                _position++;
            }
        }
    }
}
