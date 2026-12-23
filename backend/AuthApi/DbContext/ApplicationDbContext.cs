using AuthApi.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace AuthApi.DbContext
{
    public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext<User>(options)
    {
        public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<RefreshToken>(entity =>
            {
                entity.ToTable("RefreshTokens");
                entity.HasKey(t => t.Id);
                entity.Property(t => t.TokenHash).HasMaxLength(64).IsRequired();
                entity.HasIndex(t => t.TokenHash).IsUnique();
                entity.Property(t => t.FamilyId).HasMaxLength(32).IsRequired();
                entity.HasIndex(t => t.FamilyId);
                entity.HasIndex(t => t.UserId);
                entity.Property(t => t.RevokedReason).HasMaxLength(20);
                entity.HasOne(t => t.User)
                      .WithMany()
                      .HasForeignKey(t => t.UserId)
                      .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}
