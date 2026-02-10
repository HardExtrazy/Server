using School.API.Models.DTOs;

namespace School.API.Services
{
    public interface IAuthService
    {
        Task<LoginResponseDto> LoginAsync(LoginRequestDto loginRequest);
        Task<RegisterResponseDto> RegisterAsync(RegisterRequestDto registerRequest);
        Task<bool> ValidateUserAsync(string login, string password);
        Task<bool> IsLoginExistsAsync(string login);
        Task<bool> IsEmailExistsAsync(string email);
    }
}