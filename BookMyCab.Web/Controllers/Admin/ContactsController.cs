using BookMyCab.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookMyCab.Web.Controllers.Admin;

[Area("Admin")]
[Authorize(Roles = "Admin")]
[Route("Admin/[controller]/[action]")]
public class ContactsController(IUnitOfWork uow, IBackgroundTaskQueue emailQueue) : Controller
{
    [Route("~/Admin/Contacts")]
    public async Task<IActionResult> Index(string? status = null)
    {
        var query = uow.ContactInquiries.Query()
            .AsNoTracking()
            .OrderByDescending(c => c.SubmittedAt);

        var all = await query.ToListAsync();

        ViewBag.StatusFilter = status;
        ViewBag.TotalCount = all.Count;
        ViewBag.UnreadCount = all.Count(c => !c.IsRead);
        ViewBag.RepliedCount = all.Count(c => c.IsReplied);

        var filtered = status switch
        {
            "unread" => all.Where(c => !c.IsRead).ToList(),
            "replied" => all.Where(c => c.IsReplied).ToList(),
            "pending" => all.Where(c => !c.IsReplied).ToList(),
            _ => all
        };

        return View(filtered);
    }

    [HttpGet]
    public async Task<IActionResult> UnreadCount()
    {
        var count = await uow.ContactInquiries.Query().CountAsync(c => !c.IsRead);
        return Json(new { count });
    }

    [HttpPost]
    public async Task<IActionResult> MarkRead(int id)
    {
        var inquiry = await uow.ContactInquiries.FindAsync(c => c.Id == id);
        if (inquiry != null)
        {
            inquiry.IsRead = true;
            await uow.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Reply(int id, string reply)
    {
        if (string.IsNullOrWhiteSpace(reply))
        {
            TempData["Error"] = "Reply cannot be empty.";
            return RedirectToAction(nameof(Index));
        }

        var inquiry = await uow.ContactInquiries.FindAsync(c => c.Id == id);
        if (inquiry == null)
        {
            TempData["Error"] = "Inquiry not found.";
            return RedirectToAction(nameof(Index));
        }

        inquiry.IsRead = true;
        inquiry.IsReplied = true;
        inquiry.AdminReply = reply;
        inquiry.RepliedAt = DateTime.UtcNow;
        await uow.SaveChangesAsync();

        var toEmail = inquiry.Email;
        var name = inquiry.Name;
        var subject = inquiry.Subject;

        emailQueue.Enqueue(async (sp, ct) =>
        {
            var emailService = sp.GetRequiredService<IEmailService>();
            var html = $@"
                <div style='font-family:Arial,sans-serif;max-width:600px;margin:auto;border:1px solid #e5e7eb;border-radius:8px;overflow:hidden'>
                  <div style='background:#1a1f3c;padding:24px 32px'>
                    <h2 style='color:#ffd700;margin:0'>BookMyCab</h2>
                  </div>
                  <div style='padding:32px'>
                    <h3 style='color:#1a1f3c'>Response to your inquiry</h3>
                    <p style='color:#374151'>Hi <strong>{name}</strong>,</p>
                    <p style='color:#374151'>Thank you for contacting us. Here is our response to your inquiry about <strong>{subject}</strong>:</p>
                    <div style='background:#f9fafb;border-radius:6px;padding:20px;margin:20px 0;border-left:4px solid #ffd700'>
                      <p style='margin:0;color:#374151'>{reply}</p>
                    </div>
                    <p style='color:#374151'>If you have further questions, feel free to contact us at <a href='mailto:support@bookmycab.com' style='color:#1a1f3c'>support@bookmycab.com</a> or call <strong>1800-123-4567</strong>.</p>
                    <p style='color:#374151'>Regards,<br><strong>BookMyCab Support Team</strong></p>
                  </div>
                  <div style='background:#f3f4f6;padding:16px 32px;text-align:center'>
                    <p style='margin:0;color:#9ca3af;font-size:12px'>&copy; {DateTime.Now.Year} BookMyCab. All rights reserved.</p>
                  </div>
                </div>";
            await emailService.SendEmailAsync(toEmail, $"Re: {subject} â€” BookMyCab Support", html);
        });

        TempData["Success"] = $"Reply sent to {inquiry.Name}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var inquiry = await uow.ContactInquiries.FindAsync(c => c.Id == id);
        if (inquiry != null)
        {
            uow.ContactInquiries.Remove(inquiry);
            await uow.SaveChangesAsync();
            TempData["Success"] = "Inquiry deleted.";
        }
        return RedirectToAction(nameof(Index));
    }
}

