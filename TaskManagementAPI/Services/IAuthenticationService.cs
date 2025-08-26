using TaskManagementAPI.DTOs;

namespace TaskManagementAPI.Services
{
    public interface IAuthenticationService
    {
        Task<string> Register(RegisterRequest request);
        Task<string> Login(LoginRequest request);
    }
}
