using AuthApi.Entities;

namespace AuthApi.Interfaces
{
    public interface ITokenService
    {
        /// <summary>Gera o access token (JWT) e devolve também a validade em segundos.</summary>
        (string AccessToken, int ExpiresIn) GenerateAccessToken(User user, IList<string> roles);
    }
}
