using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace web.Extensions;

public static class ModelStateExtensions
{
    /// <summary>
    /// Lægger valideringsfejl fra api ind i ModelState, så de vises i formularen (controllers.md regel 24).
    /// Feltnavnene fra api (camelCase eller PascalCase) matches mod ViewModel'ens felter uden forskel på store og små bogstaver.
    /// </summary>
    public static void AddErrors(this ModelStateDictionary modelState, IReadOnlyDictionary<string, string[]> errors, IEnumerable<string>? knownFields = null)
    {
        var fields = knownFields?.ToList() ?? [];
        foreach (var (field, messages) in errors)
        {
            var key = fields.FirstOrDefault(x => string.Equals(x, field, StringComparison.OrdinalIgnoreCase)) ?? string.Empty;
            foreach (var message in messages)
            {
                modelState.AddModelError(key, message);
            }
        }
    }
}
