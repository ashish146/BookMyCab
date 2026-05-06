using BookMyCab.Application.Interfaces;
using BookMyCab.Domain.Entities;
using BookMyCab.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace BookMyCab.Application.Services;

public class AuthService(IUnitOfWork uow) : IAuthService
{
    public async Task<User?> ValidateCredentialsAsync(string email, string password)
    {
        var user = await uow.Users.Query()
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email == email && u.IsActive);

        if (user == null) return null;
        return VerifyPassword(password, user.PasswordHash) ? user : null;
    }

    public async Task<(bool Success, string Message, User? User)> RegisterCustomerAsync(
        string fullName, string email, string password, string phone)
    {
        if (await EmailExistsAsync(email))
            return (false, "An account with this email already exists.", null);

        var user = new User
        {
            FullName = fullName,
            Email = email.ToLower().Trim(),
            PasswordHash = HashPassword(password),
            Phone = phone,
            Role = UserRole.Customer
        };

        await uow.Users.AddAsync(user);
        await uow.SaveChangesAsync();
        return (true, "Registration successful.", user);
    }

    public async Task<bool> ChangePasswordAsync(int userId, string currentPassword, string newPassword)
    {
        var user = await uow.Users.GetByIdAsync(userId);
        if (user == null || !VerifyPassword(currentPassword, user.PasswordHash))
            return false;

        user.PasswordHash = HashPassword(newPassword);
        user.UpdatedAt = DateTime.UtcNow;
        uow.Users.Update(user);
        await uow.SaveChangesAsync();
        return true;
    }

    public async Task<bool> EmailExistsAsync(string email) =>
        await uow.Users.Query().AnyAsync(u => u.Email == email.ToLower().Trim());

    public string HashPassword(string password) =>
        BCrypt.Net.BCrypt.HashPassword(password, BCrypt.Net.BCrypt.GenerateSalt(12));

    public bool VerifyPassword(string password, string hash) =>
        BCrypt.Net.BCrypt.Verify(password, hash);

    public async Task<(bool Success, string Token)> GeneratePasswordResetTokenAsync(string email)
    {
        var user = await uow.Users.Query().FirstOrDefaultAsync(u => u.Email == email.ToLower().Trim() && u.IsActive);
        if (user == null) return (false, string.Empty);

        var token = Convert.ToBase64String(Guid.NewGuid().ToByteArray()).Replace("+", "-").Replace("/", "_").TrimEnd('=');
        user.PasswordResetToken = token;
        user.PasswordResetTokenExpiry = DateTime.UtcNow.AddHours(1);
        user.UpdatedAt = DateTime.UtcNow;
        uow.Users.Update(user);
        await uow.SaveChangesAsync();
        return (true, token);
    }

    public async Task<(bool Success, string Message)> ResetPasswordAsync(string token, string newPassword)
    {
        var user = await uow.Users.Query()
            .FirstOrDefaultAsync(u => u.PasswordResetToken == token
                && u.PasswordResetTokenExpiry > DateTime.UtcNow);

        if (user == null) return (false, "This reset link is invalid or has expired.");

        user.PasswordHash = HashPassword(newPassword);
        user.PasswordResetToken = null;
        user.PasswordResetTokenExpiry = null;
        user.UpdatedAt = DateTime.UtcNow;
        uow.Users.Update(user);
        await uow.SaveChangesAsync();
        return (true, "Password reset successfully. You can now log in.");
    }
}
