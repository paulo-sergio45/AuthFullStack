using System.Security.Claims;
using AuthApi.Entities;
using AuthApi.Interfaces;
using AuthApi.Models;
using AuthApi.Models.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;

namespace AuthApi.Controllers
{
    /// <summary>
    /// Emissão de tokens no formato OAuth 2 (grant "password", RFC 6749 §4.3).
    ///
    /// - access token (JWT, curto): vai no corpo da resposta; o front guarda só na memória.
    /// - refresh token (aleatório, longo): vai num cookie httpOnly que o JavaScript não lê
    ///   e que o navegador só envia para /token/*.
    /// </summary>
    [ApiController]
    [Route("token")]
    [Produces("application/json")]
    public class TokenController(
        UserManager<User> userManager,
        SignInManager<User> signInManager,
        ITokenService tokenService,
        IRefreshTokenService refreshTokens,
        IOptions<JwtSettings> jwtSettings) : ControllerBase
    {
        public const string RefreshCookieName = "refresh_token";
        private const string RefreshCookiePath = "/token";

        private readonly JwtSettings _jwt = jwtSettings.Value;

        /// <summary>Login: troca usuário e senha por um access token.</summary>
        /// <remarks>Corpo em application/x-www-form-urlencoded: grant_type=password, username (e-mail ou nome) e password.</remarks>
        [HttpPost]
        [AllowAnonymous]
        [EnableRateLimiting("login")]
        [Consumes("application/x-www-form-urlencoded")]
        [ProducesResponseType<TokenResponse>(StatusCodes.Status200OK)]
        [ProducesResponseType<OAuthError>(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Token(
            [FromForm(Name = "grant_type")] string? grantType,
            [FromForm(Name = "username")] string? username,
            [FromForm(Name = "password")] string? password,
            CancellationToken ct)
        {
            if (grantType is not null && grantType != "password")
                return OAuthBadRequest("unsupported_grant_type", "Use grant_type=password.");

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
                return OAuthBadRequest("invalid_request", "Informe usuário e senha.");

            var user = await userManager.FindByEmailAsync(username) ?? await userManager.FindByNameAsync(username);
            if (user is null)
                return OAuthBadRequest("invalid_grant", "E-mail ou senha incorretos.");

            // conta tentativas erradas e bloqueia temporariamente (configurado em IdentityOptions.Lockout)
            var result = await signInManager.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true);
            if (result.IsLockedOut)
                return OAuthBadRequest("invalid_grant", "Conta bloqueada temporariamente por excesso de tentativas.");
            if (!result.Succeeded)
                return OAuthBadRequest("invalid_grant", "E-mail ou senha incorretos.");

            SetRefreshCookie(await refreshTokens.IssueAsync(user.Id, ct: ct));
            return await AccessTokenResponse(user);
        }

        /// <summary>Gera um novo access token usando o refresh token do cookie (e troca o refresh token).</summary>
        [HttpPost("refresh")]
        [AllowAnonymous]
        [ProducesResponseType<TokenResponse>(StatusCodes.Status200OK)]
        [ProducesResponseType<OAuthError>(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType<OAuthError>(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Refresh(CancellationToken ct)
        {
            var raw = Request.Cookies[RefreshCookieName];
            var result = string.IsNullOrEmpty(raw)
                ? new RotateResult(RotateStatus.Invalid)
                : await refreshTokens.RotateAsync(raw, ct);

            switch (result.Status)
            {
                case RotateStatus.Ok:
                    var user = await userManager.FindByIdAsync(result.UserId!);
                    if (user is null)
                        break;
                    SetRefreshCookie(result.NewToken!);
                    return await AccessTokenResponse(user);

                case RotateStatus.Race:
                    // outra aba acabou de renovar; o navegador já tem o cookie novo, basta tentar de novo
                    return Conflict(new OAuthError("temporarily_unavailable", "Sessão renovada em outra aba, tente novamente."));
            }

            // invalid / reuse: apaga o cookie e pede login de novo
            ClearRefreshCookie();
            return Unauthorized(new OAuthError("invalid_grant", "Sessão expirada, faça login novamente."));
        }

        /// <summary>Encerra a sessão deste navegador.</summary>
        [HttpPost("logout")]
        [AllowAnonymous]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> Logout(CancellationToken ct)
        {
            var raw = Request.Cookies[RefreshCookieName];
            if (!string.IsNullOrEmpty(raw))
                await refreshTokens.RevokeByTokenAsync(raw, ct);
            ClearRefreshCookie();
            return NoContent();
        }

        /// <summary>Encerra as sessões em todos os navegadores (ex.: suspeita de acesso indevido).</summary>
        [HttpPost("logout-all")]
        [Authorize]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> LogoutAll(CancellationToken ct)
        {
            var userId = User.FindFirstValue(JwtRegisteredClaimNames.Sub);
            if (userId is not null)
                await refreshTokens.RevokeAllForUserAsync(userId, ct);
            ClearRefreshCookie();
            return NoContent();
        }

        private async Task<IActionResult> AccessTokenResponse(User user)
        {
            var roles = await userManager.GetRolesAsync(user);
            var (accessToken, expiresIn) = tokenService.GenerateAccessToken(user, roles);

            // RFC 6749 §5.1: respostas com token não podem ficar em cache
            Response.Headers.CacheControl = "no-store";
            Response.Headers.Pragma = "no-cache";
            return Ok(new TokenResponse(accessToken, "bearer", expiresIn));
        }

        private IActionResult OAuthBadRequest(string error, string description)
        {
            Response.Headers.CacheControl = "no-store";
            return BadRequest(new OAuthError(error, description));
        }

        private CookieOptions RefreshCookieOptions(DateTimeOffset? expires = null) => new()
        {
            HttpOnly = true,                 // o JavaScript do navegador não consegue ler
            Secure = _jwt.CookieSecure,
            SameSite = SameSiteMode.Strict,  // não é enviado por outros sites (proteção contra CSRF)
            Path = RefreshCookiePath,        // só vai para /token/refresh e /token/logout
            Expires = expires,
            IsEssential = true,
        };

        private void SetRefreshCookie(string rawToken) =>
            Response.Cookies.Append(RefreshCookieName, rawToken,
                RefreshCookieOptions(DateTimeOffset.UtcNow.AddDays(_jwt.RefreshTokenDays)));

        private void ClearRefreshCookie() =>
            Response.Cookies.Delete(RefreshCookieName, RefreshCookieOptions());
    }
}
