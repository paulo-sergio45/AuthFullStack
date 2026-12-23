using System.Security.Cryptography;
using System.Text;
using AuthApi.DbContext;
using AuthApi.Entities;
using AuthApi.Interfaces;
using AuthApi.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AuthApi.Services
{
    public class RefreshTokenService(
        ApplicationDbContext db,
        UserManager<User> userManager,
        IOptions<JwtSettings> jwtSettings,
        TimeProvider clock) : IRefreshTokenService
    {
        private readonly JwtSettings _jwt = jwtSettings.Value;

        private static string Hash(string rawToken) =>
            Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)));

        private DateTime Now => clock.GetUtcNow().UtcDateTime;

        public async Task<string> IssueAsync(string userId, string? familyId = null, CancellationToken ct = default)
        {
            var now = Now;

            // limpeza: remove tokens vencidos deste usuário
            await db.RefreshTokens
                .Where(t => t.UserId == userId && t.ExpiresAt < now)
                .ExecuteDeleteAsync(ct);

            var raw = Base64UrlEncode(RandomNumberGenerator.GetBytes(48));
            db.RefreshTokens.Add(new RefreshToken
            {
                UserId = userId,
                TokenHash = Hash(raw),
                FamilyId = familyId ?? Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(16)),
                CreatedAt = now,
                ExpiresAt = now.AddDays(_jwt.RefreshTokenDays),
            });
            await db.SaveChangesAsync(ct);
            return raw;
        }

        public async Task<RotateResult> RotateAsync(string rawToken, CancellationToken ct = default)
        {
            var now = Now;
            var hash = Hash(rawToken);
            var row = await db.RefreshTokens.AsNoTracking().FirstOrDefaultAsync(t => t.TokenHash == hash, ct);
            if (row is null)
                return new RotateResult(RotateStatus.Invalid);

            if (row.RevokedAt is not null)
            {
                if (row.RevokedReason == "rotated")
                {
                    if (now - row.RevokedAt.Value <= TimeSpan.FromSeconds(_jwt.RefreshReuseGraceSeconds))
                        return new RotateResult(RotateStatus.Race);

                    await RevokeFamilyAsync(row.FamilyId, "reuse", ct);
                    return new RotateResult(RotateStatus.Reuse);
                }
                return new RotateResult(RotateStatus.Invalid);
            }

            if (row.ExpiresAt < now)
                return new RotateResult(RotateStatus.Invalid);

            var user = await userManager.FindByIdAsync(row.UserId);
            if (user is null || await userManager.IsLockedOutAsync(user))
                return new RotateResult(RotateStatus.Invalid);

            // UPDATE condicional: se duas requisições chegarem juntas, só uma consegue revogar
            var revoked = await db.RefreshTokens
                .Where(t => t.Id == row.Id && t.RevokedAt == null)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(t => t.RevokedAt, now)
                    .SetProperty(t => t.RevokedReason, "rotated"), ct);
            if (revoked != 1)
                return new RotateResult(RotateStatus.Race);

            var newToken = await IssueAsync(row.UserId, row.FamilyId, ct);
            return new RotateResult(RotateStatus.Ok, row.UserId, newToken);
        }

        public async Task RevokeByTokenAsync(string rawToken, CancellationToken ct = default)
        {
            var hash = Hash(rawToken);
            var familyId = await db.RefreshTokens
                .Where(t => t.TokenHash == hash)
                .Select(t => t.FamilyId)
                .FirstOrDefaultAsync(ct);
            if (familyId is not null)
                await RevokeFamilyAsync(familyId, "logout", ct);
        }

        public async Task RevokeAllForUserAsync(string userId, CancellationToken ct = default)
        {
            var now = Now;
            await db.RefreshTokens
                .Where(t => t.UserId == userId && t.RevokedAt == null)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(t => t.RevokedAt, now)
                    .SetProperty(t => t.RevokedReason, "logout_all"), ct);
        }

        private async Task RevokeFamilyAsync(string familyId, string reason, CancellationToken ct)
        {
            var now = Now;
            await db.RefreshTokens
                .Where(t => t.FamilyId == familyId && t.RevokedAt == null)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(t => t.RevokedAt, now)
                    .SetProperty(t => t.RevokedReason, reason), ct);
        }

        private static string Base64UrlEncode(byte[] bytes) =>
            Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }
}
