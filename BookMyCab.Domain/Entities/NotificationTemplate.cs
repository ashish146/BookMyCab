using BookMyCab.Domain.Enums;

namespace BookMyCab.Domain.Entities;

public class NotificationTemplate
{
    public int Id { get; set; }
    public NotificationTemplateType TemplateType { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
