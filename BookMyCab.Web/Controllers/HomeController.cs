using System.Diagnostics;
using BookMyCab.Application.Interfaces;
using BookMyCab.Domain.Entities;
using BookMyCab.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace BookMyCab.Web.Controllers;

public class HomeController(IUnitOfWork uow, IBackgroundTaskQueue emailQueue) : Controller
{
    public async Task<IActionResult> Index()
    {
        var cabTypes = await uow.CabTypes.FindAllAsync(c => c.IsActive);
        var tourPackages = await uow.TourPackages.FindAllAsync(t => t.IsActive);
        ViewBag.TourPackages = tourPackages.OrderBy(t => t.SortOrder).ThenBy(t => t.Name).ToList();
        return View(cabTypes);
    }

    public IActionResult About() => View();
    public IActionResult Faq() => View();
    public IActionResult TermsAndConditions() => View();

    public async Task<IActionResult> Tours()
    {
        var packages = await uow.TourPackages.FindAllAsync(t => t.IsActive);
        return View(packages.OrderBy(t => t.SortOrder).ThenBy(t => t.Name));
    }

    public async Task<IActionResult> TourDetail(int id)
    {
        var pkg = await uow.TourPackages.GetByIdAsync(id);
        if (pkg == null || !pkg.IsActive) return NotFound();
        return View(pkg);
    }

    public async Task<IActionResult> Services()
    {
        var services = await uow.ServiceOfferings.FindAllAsync(s => s.IsActive);
        return View(services.OrderBy(s => s.SortOrder).ThenBy(s => s.Name));
    }

    [HttpGet]
    public IActionResult Contact() => View(new ContactViewModel());

    [HttpPost]
    public async Task<IActionResult> Contact(ContactViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var inquiry = new ContactInquiry
        {
            Name = model.Name,
            Email = model.Email,
            Phone = model.Phone,
            Subject = model.Subject,
            Message = model.Message,
            SubmittedAt = DateTime.UtcNow
        };
        await uow.ContactInquiries.AddAsync(inquiry);
        await uow.SaveChangesAsync();

        var name = model.Name;
        var email = model.Email;
        var phone = model.Phone;
        var subject = model.Subject;
        var message = model.Message;

        emailQueue.Enqueue(async (sp, ct) =>
        {
            var emailService = sp.GetRequiredService<IEmailService>();
            var userHtml = $@"
                <div style='font-family:Arial,sans-serif;max-width:600px;margin:auto;border:1px solid #e5e7eb;border-radius:8px;overflow:hidden'>
                  <div style='background:#1a1f3c;padding:24px 32px'>
                    <h2 style='color:#ffd700;margin:0'>BookMyCab</h2>
                  </div>
                  <div style='padding:32px'>
                    <h3 style='color:#1a1f3c'>We received your message!</h3>
                    <p style='color:#374151'>Hi <strong>{name}</strong>,</p>
                    <p style='color:#374151'>Thank you for contacting us. We've received your inquiry about <strong>{subject}</strong> and our team will respond within 24 hours.</p>
                    <div style='background:#f9fafb;border-radius:6px;padding:16px;margin:20px 0'>
                      <p style='margin:0;color:#6b7280;font-size:14px'><strong>Your message:</strong></p>
                      <p style='margin:8px 0 0;color:#374151'>{message}</p>
                    </div>
                    <p style='color:#374151'>Regards,<br><strong>BookMyCab Support Team</strong></p>
                  </div>
                  <div style='background:#f3f4f6;padding:16px 32px;text-align:center'>
                    <p style='margin:0;color:#9ca3af;font-size:12px'>&copy; {DateTime.Now.Year} BookMyCab. All rights reserved.</p>
                  </div>
                </div>";
            await emailService.SendEmailAsync(email, $"We received your message — {subject}", userHtml);

            var adminHtml = $@"
                <div style='font-family:Arial,sans-serif;max-width:600px;margin:auto'>
                  <h3 style='color:#1a1f3c'>New Contact Inquiry</h3>
                  <table style='width:100%;border-collapse:collapse'>
                    <tr><td style='padding:8px;font-weight:bold;color:#374151'>Name</td><td style='padding:8px;color:#374151'>{name}</td></tr>
                    <tr style='background:#f9fafb'><td style='padding:8px;font-weight:bold;color:#374151'>Email</td><td style='padding:8px;color:#374151'>{email}</td></tr>
                    <tr><td style='padding:8px;font-weight:bold;color:#374151'>Phone</td><td style='padding:8px;color:#374151'>{phone ?? "—"}</td></tr>
                    <tr style='background:#f9fafb'><td style='padding:8px;font-weight:bold;color:#374151'>Subject</td><td style='padding:8px;color:#374151'>{subject}</td></tr>
                    <tr><td style='padding:8px;font-weight:bold;color:#374151;vertical-align:top'>Message</td><td style='padding:8px;color:#374151'>{message}</td></tr>
                  </table>
                </div>";
            await emailService.SendEmailAsync("support@bookmycab.com", $"[Contact] {subject} — {name}", adminHtml);
        });

        TempData["Success"] = "Thank you! Your message has been received. We'll get back to you within 24 hours.";
        return RedirectToAction(nameof(Contact));
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });

    [Route("/404")]
    public IActionResult NotFound404() => View("NotFound");
}
