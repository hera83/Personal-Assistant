namespace web.Services.AssistantApi.Dtos.Common;

/// <summary>De forventede udfald af et kald til api (web/.claude/CLAUDE.md).</summary>
public enum ApiOutcome
{
    Success,

    /// <summary>400: valideringsfejl. Fejlene står i Errors og vises i formularen.</summary>
    BadRequest,

    /// <summary>403: brugeren har ikke adgang.</summary>
    Forbidden,

    /// <summary>404: findes ikke.</summary>
    NotFound,

    /// <summary>409: findes allerede eller er i en tilstand, der ikke tillader handlingen.</summary>
    Conflict,

    /// <summary>502 eller 504 med ProblemDetails fra api: et system bag api (fx en AI-server) svarer ikke. Beskeden står i Message.</summary>
    Unavailable
}

/// <summary>Udfaldet af et kald uden svar-body.</summary>
public class ApiResult
{
    public ApiOutcome Outcome { get; init; }

    /// <summary>Feltnavn -> fejlbeskeder fra api's ProblemDetails (kun ved BadRequest). Tom nøgle = fejl for hele formularen.</summary>
    public Dictionary<string, string[]> Errors { get; init; } = [];

    /// <summary>Fejlbeskeden fra api (title/detail), når der er en.</summary>
    public string? Message { get; init; }

    public bool IsSuccess => Outcome == ApiOutcome.Success;
}

/// <summary>Udfaldet af et kald med svar-body. Value er sat, når Outcome er Success.</summary>
public class ApiResult<T> : ApiResult
{
    public T? Value { get; init; }
}
