using System.ComponentModel;
using System.Globalization;
using System.Text.Json;
using api.Tools.Calculator.Dtos;
using Microsoft.Extensions.AI;

namespace api.Tools.Calculator;

/// <summary>Lommeregneren: præcis regning, fordi sprogmodeller er dårlige til det. Kører aldrig kode (ExpressionEvaluator).</summary>
public class CalculatorTool : ITool
{
    /// <summary>Navnet, brugeren ser. Systembeskeden bruger det i reglen for værktøjet (ConversationPromptBuilder).</summary>
    public const string Title = "Lommeregner";

    private static readonly CultureInfo Danish = CultureInfo.GetCultureInfo("da-DK");
    private IReadOnlyList<AIFunction>? _functions;

    public string Name => "calculator";
    public string DisplayName => Title;
    public string Description => "Regner præcist med de fire regnearter, parenteser, procent, potenser, rødder og afrunding.";
    public ToolEffect Effect => ToolEffect.Read;
    public bool ReturnsExternalContent => false;

    public IReadOnlyList<AIFunction> Functions => _functions ??=
    [
        AIFunctionFactory.Create(Calculate, "calculate",
            "Evaluates a math expression exactly. Use it for all arithmetic instead of calculating yourself. Supports + - * / ^, parentheses, " +
            "percent (17.5% means 0.175), sqrt(x), cbrt(x), root(x; n), abs(x), round(x; decimals), floor(x), ceil(x), pi and e. " +
            "Write numbers with '.' as decimal separator and without thousands separators, and separate function arguments with ';'.")
    ];

    public string? DescribeCall(string function, JsonElement arguments) =>
        arguments.ValueKind == JsonValueKind.Object && arguments.TryGetProperty("expression", out var expression) && expression.ValueKind == JsonValueKind.String
            ? $"Beregn {expression.GetString()}"
            : null;

    private static CalculationDto Calculate([Description("The expression, e.g. 17.5% * 2340 or round(sqrt(2); 3).")] string expression)
    {
        var result = ExpressionEvaluator.Evaluate(expression);
        var normalized = result / 1.000000000000000000000000000000000m;
        return new CalculationDto
        {
            Expression = expression,
            Result = normalized,
            Text = normalized.ToString("#,##0.############################", Danish)
        };
    }
}
