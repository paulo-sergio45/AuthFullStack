using AuthApi.DbContext;
using AuthApi.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AuthApi.Helpers.Seed
{
    public static class AdminSeeder
    {
        private static readonly string[] Roles = ["Admin", "User"];

        /// <summary>Aplica as migrations e cria os perfis; em desenvolvimento cria também um admin.</summary>
        public static async Task SeedAsync(WebApplication app)
        {
            using var scope = app.Services.CreateScope();
            var services = scope.ServiceProvider;

            await services.GetRequiredService<ApplicationDbContext>().Database.MigrateAsync();

            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
            foreach (var name in Roles)
                if (!await roleManager.RoleExistsAsync(name))
                    await roleManager.CreateAsync(new IdentityRole(name));

            var adminEmail = app.Configuration["Seed:AdminEmail"];
            var adminPassword = app.Configuration["Seed:AdminPassword"];
            if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword))
                return;

            var userManager = services.GetRequiredService<UserManager<User>>();
            if (await userManager.FindByEmailAsync(adminEmail) is not null)
                return;

            var admin = new User { UserName = adminEmail, Email = adminEmail, EmailConfirmed = true };
            var result = await userManager.CreateAsync(admin, adminPassword);
            if (result.Succeeded)
                await userManager.AddToRoleAsync(admin, "Admin");
            else
                app.Logger.LogWarning("Admin inicial não criado: {Erros}", string.Join(" ", result.Errors.Select(e => e.Description)));
        }
    }
}
