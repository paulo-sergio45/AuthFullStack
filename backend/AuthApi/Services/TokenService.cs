using System.Security.Claims;
using System.Text;
using AuthApi.Entities;
using AuthApi.Interfaces;
using AuthApi.Models;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace AuthApi.Services
{
    public class TokenService(IOptions<JwtSettings> jwtSettings) : ITokenService
    {
        private readonly JwtSettings _jwt = jwtSettings.Value;
        private readonly JsonWebTokenHandler _handler = new();

        public (string AccessToken, int ExpiresIn) GenerateAccessToken(User user, IList<string> roles)
        {
            // Nomes curtos (padrão JWT/OIDC): o front lê o payload direto.
            var claims = new List<Claim>
            {
                new(JwtRegisteredClaimNames.Sub, user.Id),
                new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
                new(JwtRegisteredClaimNames.Name, user.UserName ?? string.Empty),
                new(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
            };
            claims.AddRange(roles.Select(role => new Claim("role", role)));

            var expiresIn = _jwt.AccessTokenMinutes * 60;
            var descriptor = new SecurityTokenDescriptor
            {
                Issuer = _jwt.Issuer,
                Audience = _jwt.Audience,
                Subject = new ClaimsIdentity(claims),
                Expires = DateTime.UtcNow.AddSeconds(expiresIn),
                SigningCredentials = new SigningCredentials(
                    new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.Key)),
                    SecurityAlgorithms.HmacSha256),
            };

            return (_handler.CreateToken(descriptor), expiresIn);
        }
    }
}
