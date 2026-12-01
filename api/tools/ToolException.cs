namespace api.Tools;

/// <summary>En forventet fejl i et værktøj, fx et ugyldigt udtryk. Beskeden gives til modellen og må aldrig indeholde secrets (tools.md regel 6).</summary>
public class ToolException(string message) : Exception(message);
