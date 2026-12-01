using api.Infrastructure.Authentication;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace api.Infrastructure.OpenApi;

/// <summary>
/// Tilføjer x-user-id og x-user-role til Authorize i Swagger UI, så endpoints med bruger-kontekst kan afprøves
/// med en nøgle, der må handle på vegne af brugere. Skal registreres efter ApiKeySecuritySchemeTransformer.
/// </summary>
public class UserContextSecuritySchemeTransformer : IOpenApiDocumentTransformer
{
    public const string UserIdSchemeId = "UserId";
    public const string UserRoleSchemeId = "UserRole";

    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes[UserIdSchemeId] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.ApiKey,
            In = ParameterLocation.Header,
            Name = ApiKeyAuthenticationOptions.UserIdHeaderName,
            Description = "The user's id (GUID). Only read from keys with CanActOnBehalfOfUsers. Leave empty for calls without a user."
        };
        document.Components.SecuritySchemes[UserRoleSchemeId] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.ApiKey,
            In = ParameterLocation.Header,
            Name = ApiKeyAuthenticationOptions.UserRoleHeaderName,
            Description = "The user's role: Admin or User. Only read together with x-user-id."
        };

        // Samme krav som nøglen, så Swagger UI sender alle tre headere, når de er udfyldt.
        document.Security ??= [];
        var requirement = document.Security.FirstOrDefault() ?? new OpenApiSecurityRequirement();
        requirement[new OpenApiSecuritySchemeReference(UserIdSchemeId, document)] = [];
        requirement[new OpenApiSecuritySchemeReference(UserRoleSchemeId, document)] = [];
        if (!document.Security.Contains(requirement))
        {
            document.Security.Add(requirement);
        }

        return Task.CompletedTask;
    }
}
