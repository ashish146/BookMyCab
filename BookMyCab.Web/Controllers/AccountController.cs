using System.Security.Claims;
using BookMyCab.Application.Interfaces;
using BookMyCab.Domain.Enums;
using BookMyCab.Web.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookMyCab.Web.Controllers;

public class AccountController(IAuthService authService, IUnitOfWork uow, IWebHostEnvironment env, IBackgroundTaskQueue emailQueue) : Controller
{
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");
        ViewBag.ReturnUrl = returnUrl;
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = await authService.ValidateCredentialsAsync(model.Email, model.Password);
        if (user == null)
        {
            ModelState.AddModelError("", "Invalid email or password.");
            return View(model);
        }

        var claims = BuildClaims(user.Id, user.FullName, user.Email, user.Role, user.ProfilePhotoPath);
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal,
            new AuthenticationProperties { IsPersistent = model.RememberMe, ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7) });

        TempData["Success"] = $"Welcome back, {user.FullName}!";

        if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            return Redirect(model.ReturnUrl);

        return PanelRedirect(DefaultPanel(user.Role));
    }

    [HttpPost, Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> SwitchPanel(string panel)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var user = await uow.Users.GetByIdAsync(userId);
        if (user == null) return NotFound();

        var allowedPanels = ActivePanels(user.Role);
        if (!allowedPanels.Contains(panel)) return Forbid();

        var claims = BuildClaims(user.Id, user.FullName, user.Email, user.Role, user.ProfilePhotoPath, panel);
        var result = await HttpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)),
            result.Properties);

        return PanelRedirect(panel);
    }

    private static List<Claim> BuildClaims(int userId, string fullName, string email, UserRole role, string? photo, string? activePanel = null)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new(ClaimTypes.Name, fullName),
            new(ClaimTypes.Email, email)
        };

        // Emit one ClaimTypes.Role claim per individual flag so [Authorize(Roles="X")] works.
        foreach (UserRole flag in Enum.GetValues<UserRole>())
            if (role.HasFlag(flag))
                claims.Add(new(ClaimTypes.Role, flag.ToString()));

        activePanel ??= DefaultPanel(role);
        claims.Add(new("ActivePanel", activePanel));

        if (!string.IsNullOrEmpty(photo))
            claims.Add(new("ProfilePhotoPath", photo));

        return claims;
    }

    private static string DefaultPanel(UserRole role)
    {
        bool hasAdmin    = role.HasFlag(UserRole.Admin);
        bool hasDriver   = role.HasFlag(UserRole.Driver);
        bool hasCustomer = role.HasFlag(UserRole.Customer);

        if (hasAdmin && !hasDriver && !hasCustomer) return "Admin";   // Admin-only
        if (hasAdmin) return "Customer";                              // Admin + other roles
        if (hasDriver) return "Driver";                               // Driver (±Customer, no Admin)
        return "Customer";
    }

    private static List<string> ActivePanels(UserRole role)
    {
        var list = new List<string>();
        if (role.HasFlag(UserRole.Admin))    list.Add("Admin");
        if (role.HasFlag(UserRole.Driver))   list.Add("Driver");
        if (role.HasFlag(UserRole.Customer)) list.Add("Customer");
        return list;
    }

    private IActionResult PanelRedirect(string panel) => panel switch
    {
        "Admin"  => RedirectToAction("Index", "Dashboard", new { area = "Admin" }),
        "Driver" => RedirectToAction("Dashboard", "Driver", new { area = "Driver" }),
        _        => RedirectToAction("Dashboard", "Customer", new { area = "Customer" })
    };

    [HttpGet]
    public IActionResult Register() => User.Identity?.IsAuthenticated == true
        ? RedirectToAction("Index", "Home")
        : View(new RegisterViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var (success, message, user) = await authService.RegisterCustomerAsync(
            model.FullName, model.Email, model.Password, model.Phone);

        if (!success)
        {
            ModelState.AddModelError("", message);
            return View(model);
        }

        TempData["Success"] = "Registration successful! Please log in.";
        return RedirectToAction(nameof(Login));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData["Info"] = "You have been logged out.";
        return RedirectToAction("Index", "Home");
    }

    [Authorize]
    public async Task<IActionResult> Profile()
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var user = await uow.Users.Query()
            .Include(u => u.Bookings)
            .Include(u => u.ReviewsGiven)
            .Include(u => u.Driver)
            .FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null) return NotFound();

        var completed = user.Bookings.Where(b => b.Status == BookingStatus.Completed).ToList();

        double? avgRating;
        int reviewCount;
        if (user.Driver != null)
        {
            var received = await uow.Reviews.Query()
                .Where(r => r.DriverId == user.Driver.Id)
                .Select(r => r.Rating)
                .ToListAsync();
            reviewCount = received.Count;
            avgRating   = reviewCount > 0 ? received.Average() : null;
        }
        else
        {
            reviewCount = user.ReviewsGiven.Count;
            avgRating   = reviewCount > 0 ? user.ReviewsGiven.Average(r => r.Rating) : null;
        }

        return View(new ProfileViewModel
        {
            Id               = user.Id,
            FullName         = user.FullName,
            Email            = user.Email,
            Phone            = user.Phone,
            ProfilePhotoPath = user.ProfilePhotoPath,
            TotalRides       = user.Bookings.Count,
            CompletedRides   = completed.Count,
            MemberSince      = user.CreatedAt,
            LastUpdated      = user.UpdatedAt,
            AverageRating    = avgRating,
            ReviewCount      = reviewCount,
            TotalSpend       = completed.Sum(b => b.FinalFare ?? 0),
            TotalDistanceKm  = completed.Sum(b => b.ActualDistanceKm ?? b.EstimatedDistanceKm ?? 0)
        });
    }

    [HttpPost, Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(ProfileViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var user = await uow.Users.GetByIdAsync(userId);
        if (user == null) return NotFound();

        if (model.PhotoFile != null && model.PhotoFile.Length > 0)
        {
            var ext = Path.GetExtension(model.PhotoFile.FileName).ToLowerInvariant();
            if (ext is not (".jpg" or ".jpeg" or ".png" or ".gif"))
            {
                ModelState.AddModelError("PhotoFile", "Only JPG, PNG, GIF files allowed.");
                return View(model);
            }
            var uploadsDir = Path.Combine(env.WebRootPath, "uploads", "profiles");
            Directory.CreateDirectory(uploadsDir);
            var fileName = $"{userId}_{DateTime.UtcNow.Ticks}{ext}";
            var filePath = Path.Combine(uploadsDir, fileName);
            using var stream = System.IO.File.Create(filePath);
            await model.PhotoFile.CopyToAsync(stream);
            user.ProfilePhotoPath = $"/uploads/profiles/{fileName}";
        }

        user.FullName = model.FullName;
        user.Phone = model.Phone;
        user.UpdatedAt = DateTime.UtcNow;
        uow.Users.Update(user);
        await uow.SaveChangesAsync();

        var activePanel = User.FindFirstValue("ActivePanel");
        var updatedClaims = BuildClaims(user.Id, user.FullName, user.Email, user.Role, user.ProfilePhotoPath, activePanel);
        var result = await HttpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(new ClaimsIdentity(updatedClaims, CookieAuthenticationDefaults.AuthenticationScheme)),
            result.Properties);

        TempData["Success"] = "Profile updated successfully.";
        return RedirectToAction(nameof(Profile));
    }

    [Authorize]
    public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

    [HttpPost, Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var success = await authService.ChangePasswordAsync(userId, model.CurrentPassword, model.NewPassword);

        if (!success)
        {
            ModelState.AddModelError("CurrentPassword", "Current password is incorrect.");
            return View(model);
        }

        TempData["Success"] = "Password changed successfully. Please log in again.";
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public async Task<IActionResult> CheckEmailAvailable(string email)
    {
        var exists = await authService.EmailExistsAsync(email);
        return Json(!exists);
    }

    [HttpGet]
    public IActionResult ForgotPassword() =>
        User.Identity?.IsAuthenticated == true ? RedirectToAction("Index", "Home") : View(new ForgotPasswordViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var (success, token) = await authService.GeneratePasswordResetTokenAsync(model.Email);

        if (!success)
        {
            // Don't reveal whether the email exists — show same message either way
            ViewBag.Sent = true;
            return View(model);
        }

        var resetLink = Url.Action("ResetPassword", "Account", new { token }, Request.Scheme)!;
        var recipientEmail = model.Email;

        emailQueue.Enqueue(async (sp, ct) =>
        {
            var emailService = sp.GetRequiredService<IEmailService>();
            var html = $@"
                <div style='font-family:Arial,sans-serif;max-width:600px;margin:auto;border:1px solid #e5e7eb;border-radius:8px;overflow:hidden'>
                  <div style='background:#1a1f3c;padding:24px 32px'>
                    <h2 style='color:#ffd700;margin:0'>BookMyCab</h2>
                  </div>
                  <div style='padding:32px'>
                    <h3 style='color:#1a1f3c'>Reset Your Password</h3>
                    <p style='color:#374151'>We received a request to reset the password for your account.</p>
                    <p style='color:#374151'>Click the button below to reset your password. This link expires in 1 hour.</p>
                    <div style='text-align:center;margin:32px 0'>
                      <a href='{resetLink}' style='background:#1a1f3c;color:#ffd700;padding:14px 32px;border-radius:6px;text-decoration:none;font-weight:bold;font-size:15px'>Reset Password</a>
                    </div>
                    <p style='color:#6b7280;font-size:13px'>If you did not request a password reset, you can safely ignore this email.</p>
                  </div>
                  <div style='background:#f3f4f6;padding:16px 32px;text-align:center'>
                    <p style='margin:0;color:#9ca3af;font-size:12px'>&copy; {DateTime.Now.Year} BookMyCab. All rights reserved.</p>
                  </div>
                </div>";
            await emailService.SendEmailAsync(recipientEmail, "Reset your BookMyCab password", html);
        });

        ViewBag.Sent = true;
        return View(model);
    }

    [HttpGet]
    public IActionResult ResetPassword(string token)
    {
        if (string.IsNullOrWhiteSpace(token)) return RedirectToAction(nameof(Login));
        return View(new ResetPasswordViewModel { Token = token });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var (success, message) = await authService.ResetPasswordAsync(model.Token, model.NewPassword);
        if (!success)
        {
            ModelState.AddModelError("", message);
            return View(model);
        }

        TempData["Success"] = message;
        return RedirectToAction(nameof(Login));
    }
}
