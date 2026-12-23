using System.Security.Claims;
using AuthApi.Interfaces;
using AuthApi.Models.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.JsonWebTokens;

namespace AuthApi.Controllers.v1
{
    /// <summary>Contas de usuário. O login fica em <see cref="TokenController"/> (/token).</summary>
    [ApiController]
    [Route("v1/[controller]")]
    [Produces("application/json")]
    public class AuthController(IAuthService authService) : ControllerBase
    {
        private string CurrentUserId =>
            User.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? throw new UnauthorizedAccessException();

        /// <summary>Dados do usuário logado.</summary>
        [HttpGet("me")]
        [Authorize]
        public async Task<ActionResult<UserDto>> Me() =>
            Ok(await authService.GetUser(CurrentUserId));

        /// <summary>Lista os usuários (somente Admin).</summary>
        [HttpGet("users")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<IReadOnlyList<UserDto>>> Users() =>
            Ok(await authService.ListUsers());

        /// <summary>Cria um usuário (somente Admin).</summary>
        [HttpPost("register")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<UserDto>> Register([FromBody] RegisterDto model) =>
            Ok(await authService.Register(model));

        /// <summary>Confirma o e-mail com o link recebido.</summary>
        [HttpGet("confirm-email")]
        [AllowAnonymous]
        [EnableRateLimiting("login")]
        public async Task<IActionResult> ConfirmEmail([FromQuery] ConfirmEmailDto model) =>
            Ok(new { message = await authService.ConfirmEmail(model) });

        /// <summary>Reenvia o e-mail de confirmação para o usuário logado.</summary>
        [HttpPost("send-confirmation-email")]
        [Authorize]
        [EnableRateLimiting("login")]
        public async Task<IActionResult> SendEmailConfirmation() =>
            Ok(new { message = await authService.SendEmailConfirmation(CurrentUserId) });
    }
}
