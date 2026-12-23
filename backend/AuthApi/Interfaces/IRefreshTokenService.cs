namespace AuthApi.Interfaces
{
    public enum RotateStatus
    {
        /// <summary>Token válido: foi trocado por um novo.</summary>
        Ok,
        /// <summary>Inexistente, vencido, revogado ou usuário bloqueado.</summary>
        Invalid,
        /// <summary>Trocado há poucos segundos (duas abas renovando juntas): o cliente deve tentar de novo.</summary>
        Race,
        /// <summary>Token antigo reapresentado = provável roubo: a sessão inteira foi derrubada.</summary>
        Reuse,
    }

    public record RotateResult(RotateStatus Status, string? UserId = null, string? NewToken = null);

    public interface IRefreshTokenService
    {
        /// <summary>Cria um refresh token e devolve o valor original (só ele vai para o cookie).</summary>
        Task<string> IssueAsync(string userId, string? familyId = null, CancellationToken ct = default);

        /// <summary>Troca o refresh token por um novo (rotação), detectando reuso.</summary>
        Task<RotateResult> RotateAsync(string rawToken, CancellationToken ct = default);

        /// <summary>Logout: encerra a sessão (família) a que o token pertence.</summary>
        Task RevokeByTokenAsync(string rawToken, CancellationToken ct = default);

        /// <summary>Encerra todas as sessões do usuário (em todos os navegadores).</summary>
        Task RevokeAllForUserAsync(string userId, CancellationToken ct = default);
    }
}
