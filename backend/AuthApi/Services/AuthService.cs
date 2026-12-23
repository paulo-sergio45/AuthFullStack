using AuthApi.Entities;
using AuthApi.Exceptions;
using AuthApi.Interfaces;
using AuthApi.Models;
using AuthApi.Models.Dtos;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AuthApi.Services
{
    public class AuthService(
        UserManager<User> userManager,
        IEmailService emailService,
        IOptions<AppSettings> appSettings,
        ILogger<AuthService> logger) : IAuthService
    {
        private static readonly string[] AllowedRoles = ["Admin", "User"];

        private readonly AppSettings _appSettings = appSettings.Value;

        public async Task<UserDto> Register(RegisterDto model)
        {
            var role = string.IsNullOrWhiteSpace(model.Role) ? "User" : model.Role;
            if (!AllowedRoles.Contains(role))
                throw new BadRequestException($"Perfil inválido. Use: {string.Join(", ", AllowedRoles)}.");

            var user = new User { UserName = model.Name, Email = model.Email, PhoneNumber = model.PhoneNumber };
            var result = await userManager.CreateAsync(user, model.Password);
            if (!result.Succeeded)
                throw new BadRequestException(string.Join(" ", result.Errors.Select(e => e.Description)));

            await userManager.AddToRoleAsync(user, role);

            // o usuário já existe; se o e-mail falhar, dá para reenviar depois
            try
            {
                await SendEmailConfirmation(user);
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Usuário {UserId} criado, mas o e-mail de confirmação não foi enviado.", user.Id);
            }

            return await ToDto(user);
        }

        public async Task<UserDto> GetUser(string userId)
        {
            var user = await userManager.FindByIdAsync(userId)
                ?? throw new NotFoundException("Usuário não encontrado.");
            return await ToDto(user);
        }

        public async Task<IReadOnlyList<UserDto>> ListUsers()
        {
            var users = await userManager.Users.OrderBy(u => u.Email).ToListAsync();
            var result = new List<UserDto>(users.Count);
            foreach (var user in users)
                result.Add(await ToDto(user));
            return result;
        }

        public async Task<string> ConfirmEmail(ConfirmEmailDto model)
        {
            var user = await userManager.FindByIdAsync(model.Id)
                ?? throw new NotFoundException("Usuário não encontrado.");

            var result = await userManager.ConfirmEmailAsync(user, model.Token);
            if (!result.Succeeded)
                throw new BadRequestException("Falha na confirmação do e-mail. O link pode ter expirado.");

            try
            {
                await emailService.SendEmailAsync(new EmailModel
                {
                    ToAddress = [user.Email!],
                    Subject = "Boas-vindas",
                    Template = "BoasVindas",
                    TemplateModel = new BoasVindasModel(user.UserName!),
                });
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "E-mail de boas-vindas não enviado para {UserId}.", user.Id);
            }

            return "E-mail confirmado com sucesso.";
        }

        public async Task<string> SendEmailConfirmation(string userId)
        {
            var user = await userManager.FindByIdAsync(userId)
                ?? throw new NotFoundException("Usuário não encontrado.");
            if (user.EmailConfirmed)
                throw new BadRequestException("E-mail já confirmado.");

            await SendEmailConfirmation(user);
            return "Link de confirmação enviado.";
        }

        private async Task SendEmailConfirmation(User user)
        {
            var token = await userManager.GenerateEmailConfirmationTokenAsync(user);
            var link = $"{_appSettings.FrontendUrl.TrimEnd('/')}/confirm-email" +
                       $"?userId={Uri.EscapeDataString(user.Id)}&token={Uri.EscapeDataString(token)}";

            await emailService.SendEmailAsync(new EmailModel
            {
                ToAddress = [user.Email!],
                Subject = "Confirmação de e-mail",
                Template = "ConfirmEmail",
                TemplateModel = new ConfirmEmailModel(user.UserName!, link),
            });
        }

        private async Task<UserDto> ToDto(User user) => new(
            user.Id,
            user.Email ?? string.Empty,
            user.UserName ?? string.Empty,
            user.EmailConfirmed,
            await userManager.GetRolesAsync(user));
    }
}
