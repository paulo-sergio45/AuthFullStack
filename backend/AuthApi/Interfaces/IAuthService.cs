using AuthApi.Models.Dtos;

namespace AuthApi.Interfaces
{
    public interface IAuthService
    {
        Task<UserDto> Register(RegisterDto model);
        Task<UserDto> GetUser(string userId);
        Task<IReadOnlyList<UserDto>> ListUsers();
        Task<string> ConfirmEmail(ConfirmEmailDto model);
        Task<string> SendEmailConfirmation(string userId);
    }
}
