namespace web.ViewModels.ModelRoles;

/// <summary>En rolle, Test modeller kører, i den rækkefølge den testes (som JSON til js/model-roles.js).</summary>
public class TestRoleViewModel
{
    public string Role { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string ModelName { get; set; } = string.Empty;
}
