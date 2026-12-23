using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace AuthApi.Helpers
{
    /// <summary>
    /// Declara no OpenAPI o esquema OAuth 2 (fluxo "password", tokenUrl = /token).
    /// Assim o Scalar mostra um formulário de login e preenche o token sozinho.
    /// </summary>
    internal sealed class OAuth2SecuritySchemeTransformer : IOpenApiDocumentTransformer
    {
        public const string SchemeName = "OAuth2";

        public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
        {
            document.Components ??= new OpenApiComponents();
            document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
            document.Components.SecuritySchemes[SchemeName] = new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.OAuth2,
                Description = "Login com e-mail e senha (OAuth 2 password grant).",
                Flows = new OpenApiOAuthFlows
                {
                    Password = new OpenApiOAuthFlow
                    {
                        TokenUrl = new Uri("/token", UriKind.Relative),
                        Scopes = new Dictionary<string, string>(),
                    },
                },
            };
            return Task.CompletedTask;
        }
    }

    /// <summary>Marca como protegidas (cadeado no Scalar) só as rotas com [Authorize].</summary>
    internal sealed class AuthorizeOperationTransformer : IOpenApiOperationTransformer
    {
        public Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
        {
            var metadata = context.Description.ActionDescriptor.EndpointMetadata;
            var requiresAuth = metadata.OfType<IAuthorizeData>().Any() && !metadata.OfType<IAllowAnonymous>().Any();
            if (!requiresAuth)
                return Task.CompletedTask;

            operation.Security ??= [];
            operation.Security.Add(new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference(OAuth2SecuritySchemeTransformer.SchemeName, context.Document)] = [],
            });
            return Task.CompletedTask;
        }
    }
}
