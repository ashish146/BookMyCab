using BookMyCab.Domain.Entities;
using BookMyCab.Domain.Enums;

namespace BookMyCab.Application.Interfaces;

public interface IAuthService
{
    Task<User?> ValidateCredentialsAsync(string email, string password);
    Task<(bool Success, string Message, User? User)> RegisterCustomerAsync(string fullName, string email, string password, string phone);
    Task<bool> ChangePasswordAsync(int userId, string currentPassword, string newPassword);
    Task<bool> EmailExistsAsync(string email);
    string HashPassword(string password);
    bool VerifyPassword(string password, string hash);
    Task<(bool Success, string Token)> GeneratePasswordResetTokenAsync(string email);
    Task<(bool Success, string Message)> ResetPasswordAsync(string token, string newPassword);
}
