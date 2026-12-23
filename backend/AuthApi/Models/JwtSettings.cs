using System.ComponentModel.DataAnnotations;

namespace AuthApi.Models
{
    public class JwtSettings
    {
        /// <summary>Chave HMAC-SHA256. Precisa ter pelo menos 32 caracteres (256 bits).</summary>
        [Required, MinLength(32, ErrorMessage = "Jwt:Key precisa ter pelo menos 32 caracteres.")]
        public string Key { get; set; } = string.Empty;

        [Required]
        public string Issuer { get; set; } = string.Empty;

        [Required]
        public string Audience { get; set; } = string.Empty;

        /// <summary>Validade do access token (JWT). Curto, porque não dá para revogar.</summary>
        [Range(1, 1440)]
        public int AccessTokenMinutes { get; set; } = 15;

        /// <summary>Validade do refresh token (cookie httpOnly).</summary>
        [Range(1, 365)]
        public int RefreshTokenDays { get; set; } = 30;

        /// <summary>Janela em que um refresh token recém-trocado ainda é tolerado (duas abas renovando juntas).</summary>
        [Range(0, 300)]
        public int RefreshReuseGraceSeconds { get; set; } = 30;

        /// <summary>Cookie só por HTTPS. Desligue apenas em desenvolvimento local via HTTP.</summary>
        public bool CookieSecure { get; set; } = true;
    }
}
