namespace AuthApi.Entities
{
    /// <summary>
    /// Sessão de login. Guardamos só o hash SHA-256 do token, nunca o valor original
    /// (quem ler o banco não consegue usar os tokens).
    /// </summary>
    public class RefreshToken
    {
        public long Id { get; set; }

        public required string UserId { get; set; }
        public User? User { get; set; }

        public required string TokenHash { get; set; }

        /// <summary>Todos os tokens gerados a partir do mesmo login compartilham a família.</summary>
        public required string FamilyId { get; set; }

        public DateTime CreatedAt { get; set; }
        public DateTime ExpiresAt { get; set; }

        public DateTime? RevokedAt { get; set; }

        /// <summary>rotated | logout | logout_all | reuse</summary>
        public string? RevokedReason { get; set; }
    }
}
