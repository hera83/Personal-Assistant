using System.Globalization;

namespace api.Tools.Calculator;

/// <summary>
/// Beregner et regneudtryk sikkert: de fire regnearter, parenteser, procent, potenser, rødder og afrunding. Ingen variabler og
/// ingen kodeudførelse. Regner med decimal, så 0,1 + 0,2 giver 0,3, og bruger kun double til rødder og potenser med decimaler.
/// Ren hjælper. Ugyldige udtryk giver ToolException med en besked, modellen kan bruge til at prøve igen.
/// </summary>
public static class ExpressionEvaluator
{
    public const int MaxLength = 500;
    private const int MaxDepth = 50;

    public static decimal Evaluate(string expression)
    {
        if (string.IsNullOrWhiteSpace(expression))
        {
            throw new ToolException("Udtrykket er tomt.");
        }

        if (expression.Length > MaxLength)
        {
            throw new ToolException($"Udtrykket må højst være {MaxLength} tegn.");
        }

        var parser = new Parser(expression);
        try
        {
            return parser.Parse();
        }
        catch (OverflowException)
        {
            throw new ToolException("Resultatet er for stort.");
        }
        catch (DivideByZeroException)
        {
            throw new ToolException("Division med nul.");
        }
    }

    private sealed class Parser(string text)
    {
        private int _position;
        private int _depth;

        public decimal Parse()
        {
            var value = Expression();
            SkipSpaces();
            if (_position < text.Length)
            {
                throw Error($"uventet tegn '{text[_position]}'");
            }

            return value;
        }

        // expression := term (('+' | '-') term)*
        private decimal Expression()
        {
            var value = Term();
            while (true)
            {
                if (Accept('+'))
                {
                    value += Term();
                }
                else if (Accept('-') || Accept('−'))
                {
                    value -= Term();
                }
                else
                {
                    return value;
                }
            }
        }

        // term := unary (('*' | '×' | '·' | '/' | '÷' | ':') unary)*
        private decimal Term()
        {
            var value = Unary();
            while (true)
            {
                SkipSpaces();
                if (Peek("**"))
                {
                    return value;
                }

                if (Accept('*') || Accept('×') || Accept('·'))
                {
                    value *= Unary();
                }
                else if (Accept('/') || Accept('÷') || Accept(':'))
                {
                    var divisor = Unary();
                    if (divisor == 0)
                    {
                        throw new DivideByZeroException();
                    }

                    value /= divisor;
                }
                else
                {
                    return value;
                }
            }
        }

        // unary := ('-' | '+') unary | power   (så -2^2 giver -4)
        private decimal Unary()
        {
            if (Accept('-') || Accept('−'))
            {
                return -Unary();
            }

            return Accept('+') ? Unary() : Power();
        }

        // power := postfix (('^' | '**') unary)?   (højreassociativ: 2^3^2 = 2^9)
        private decimal Power()
        {
            var value = Postfix();
            SkipSpaces();
            if (Accept("**") || Accept('^'))
            {
                return Pow(value, Unary());
            }

            return value;
        }

        // postfix := primary '%'*
        private decimal Postfix()
        {
            var value = Primary();
            while (Accept('%'))
            {
                value /= 100;
            }

            return value;
        }

        // primary := number | '(' expression ')' | function '(' arguments ')' | constant
        private decimal Primary()
        {
            SkipSpaces();
            if (_position >= text.Length)
            {
                throw Error("udtrykket slutter for tidligt");
            }

            if (++_depth > MaxDepth)
            {
                throw Error("for mange parenteser inden i hinanden");
            }

            try
            {
                var c = text[_position];
                if (char.IsDigit(c) || ((c == '.' || c == ',') && _position + 1 < text.Length && char.IsDigit(text[_position + 1])))
                {
                    return Number();
                }

                if (Accept('('))
                {
                    var value = Expression();
                    Expect(')');
                    return value;
                }

                if (char.IsLetter(c))
                {
                    var name = Name();
                    return name switch
                    {
                        "pi" or "π" => (decimal)Math.PI,
                        "e" => (decimal)Math.E,
                        _ => Function(name)
                    };
                }

                throw Error($"uventet tegn '{c}'");
            }
            finally
            {
                _depth--;
            }
        }

        private decimal Function(string name)
        {
            Expect('(');
            var arguments = new List<decimal> { Expression() };
            while (AcceptArgumentSeparator())
            {
                arguments.Add(Expression());
            }

            Expect(')');
            return (name, arguments.Count) switch
            {
                ("sqrt", 1) => Root(arguments[0], 2),
                ("cbrt", 1) => Root(arguments[0], 3),
                ("root", 2) => Root(arguments[0], arguments[1]),
                ("abs", 1) => Math.Abs(arguments[0]),
                ("round", 1) => Math.Round(arguments[0], MidpointRounding.AwayFromZero),
                ("round", 2) => Math.Round(arguments[0], Decimals(arguments[1]), MidpointRounding.AwayFromZero),
                ("floor", 1) => Math.Floor(arguments[0]),
                ("ceil", 1) => Math.Ceiling(arguments[0]),
                ("sqrt" or "cbrt" or "root" or "abs" or "round" or "floor" or "ceil", _) => throw Error($"forkert antal argumenter til {name}"),
                _ => throw Error($"ukendt funktion '{name}'. Brug sqrt, cbrt, root, abs, round, floor eller ceil")
            };
        }

        /// <summary>Et tal med punktum eller komma som decimaltegn. Tusindtalsseparatorer er kun tilladt i grupper af tre cifre.</summary>
        private decimal Number()
        {
            var start = _position;
            while (_position < text.Length && (char.IsDigit(text[_position]) ||
                   ((text[_position] == '.' || text[_position] == ',') && _position + 1 < text.Length && char.IsDigit(text[_position + 1]))))
            {
                _position++;
            }

            var raw = text[start.._position];
            var lastDot = raw.LastIndexOf('.');
            var lastComma = raw.LastIndexOf(',');
            var dots = raw.Count(x => x == '.');
            var commas = raw.Count(x => x == ',');
            string normalized;
            if (dots == 0 && commas == 0)
            {
                normalized = raw;
            }
            else if (dots > 0 && commas > 0)
            {
                // Begge tegn: det sidste er decimaltegnet og må kun stå én gang, det andet er tusindtalsseparator.
                var (decimalSeparator, groupSeparator) = lastComma > lastDot ? (',', '.') : ('.', ',');
                if (raw.Count(x => x == decimalSeparator) > 1)
                {
                    throw Error($"ugyldigt tal '{raw}'");
                }

                var integerPart = raw[..raw.LastIndexOf(decimalSeparator)];
                normalized = Ungroup(integerPart, groupSeparator, raw) + "." + raw[(raw.LastIndexOf(decimalSeparator) + 1)..];
            }
            else
            {
                var separator = dots > 0 ? '.' : ',';
                normalized = raw.Count(x => x == separator) == 1
                    ? raw.Replace(separator, '.')            // ét tegn: decimaltegn
                    : Ungroup(raw, separator, raw);          // flere: tusindtalsseparatorer
            }

            return decimal.Parse(normalized, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);
        }

        private string Ungroup(string value, char separator, string raw)
        {
            var groups = value.Split(separator);
            if (groups[0].Length is < 1 or > 3 || groups.Skip(1).Any(x => x.Length != 3))
            {
                throw Error($"ugyldigt tal '{raw}'. Skriv tal uden tusindtalsseparatorer, fx 2340");
            }

            return string.Concat(groups);
        }

        private string Name()
        {
            var start = _position;
            while (_position < text.Length && char.IsLetter(text[_position]))
            {
                _position++;
            }

            return text[start.._position].ToLowerInvariant();
        }

        /// <summary>Argumenter adskilles med ';' eller med ',' fulgt af mellemrum, fordi komma også er decimaltegn.</summary>
        private bool AcceptArgumentSeparator()
        {
            SkipSpaces();
            if (Accept(';'))
            {
                return true;
            }

            if (_position < text.Length && text[_position] == ',')
            {
                _position++;
                return true;
            }

            return false;
        }

        private static decimal Pow(decimal value, decimal exponent)
        {
            if (exponent == Math.Truncate(exponent) && Math.Abs(exponent) <= 1000)
            {
                var n = (int)Math.Abs(exponent);
                var result = 1m;
                var factor = value;
                while (n > 0)
                {
                    if ((n & 1) == 1)
                    {
                        result *= factor;
                    }

                    n >>= 1;
                    if (n > 0)
                    {
                        factor *= factor;
                    }
                }

                if (exponent < 0)
                {
                    if (result == 0)
                    {
                        throw new DivideByZeroException();
                    }

                    result = 1 / result;
                }

                return result;
            }

            if (value < 0)
            {
                throw new ToolException("Et negativt tal kan ikke opløftes i en potens med decimaler.");
            }

            return FromDouble(Math.Pow((double)value, (double)exponent));
        }

        private static decimal Root(decimal value, decimal degree)
        {
            if (degree == 0)
            {
                throw new ToolException("Roden af grad 0 findes ikke.");
            }

            var oddInteger = degree == Math.Truncate(degree) && Math.Abs(degree) % 2 == 1;
            if (value < 0 && !oddInteger)
            {
                throw new ToolException("Kan ikke tage en lige rod af et negativt tal.");
            }

            var root = Math.Pow(Math.Abs((double)value), 1 / (double)degree);
            return FromDouble(value < 0 ? -root : root);
        }

        /// <summary>double giver ca. 15 betydende cifre. Resten er støj fra omregningen og afrundes væk.</summary>
        private static decimal FromDouble(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || Math.Abs(value) > (double)decimal.MaxValue)
            {
                throw new OverflowException();
            }

            return decimal.Parse(value.ToString("G15", CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture);
        }

        private int Decimals(decimal value)
        {
            if (value != Math.Truncate(value) || value is < 0 or > 20)
            {
                throw Error("antallet af decimaler i round skal være et helt tal fra 0 til 20");
            }

            return (int)value;
        }

        private void SkipSpaces()
        {
            while (_position < text.Length && char.IsWhiteSpace(text[_position]))
            {
                _position++;
            }
        }

        private bool Peek(string token) => string.CompareOrdinal(text, _position, token, 0, token.Length) == 0;

        private bool Accept(char c)
        {
            SkipSpaces();
            if (_position < text.Length && text[_position] == c)
            {
                _position++;
                return true;
            }

            return false;
        }

        private bool Accept(string token)
        {
            SkipSpaces();
            if (Peek(token))
            {
                _position += token.Length;
                return true;
            }

            return false;
        }

        private void Expect(char c)
        {
            if (!Accept(c))
            {
                throw Error(_position < text.Length ? $"forventede '{c}' men fandt '{text[_position]}'" : $"mangler '{c}'");
            }
        }

        private ToolException Error(string message) => new($"Ugyldigt udtryk: {message} (position {_position + 1}).");
    }
}
