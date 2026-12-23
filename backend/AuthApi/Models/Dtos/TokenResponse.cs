using System.Text.Json.Serialization;

namespace AuthApi.Models.Dtos
{
    /// <summary>Resposta de sucesso do endpoint de token (RFC 6749 §5.1).</summary>
    public record TokenResponse(
        [property: JsonPropertyName("access_token")] string AccessToken,
        [property: JsonPropertyName("token_type")] string TokenType,
        [property: JsonPropertyName("expires_in")] int ExpiresIn);

    /// <summary>Resposta de erro do endpoint de token (RFC 6749 §5.2).</summary>
    public record OAuthError(
        [property: JsonPropertyName("error")] string Error,
        [property: JsonPropertyName("error_description")] string ErrorDescription);
}
