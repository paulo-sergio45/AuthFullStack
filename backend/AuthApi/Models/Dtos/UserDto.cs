namespace AuthApi.Models.Dtos
{
    public record UserDto(
        string Id,
        string Email,
        string Username,
        bool EmailConfirmed,
        IList<string> Roles);
}
