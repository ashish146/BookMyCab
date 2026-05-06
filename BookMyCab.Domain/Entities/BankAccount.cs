using BookMyCab.Domain.Enums;

namespace BookMyCab.Domain.Entities;

public class BankAccount
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public BankAccountType AccountType { get; set; } = BankAccountType.Cash;
    public string? AccountNumber { get; set; }
    public string? BankName { get; set; }
    public string? IFSCCode { get; set; }
    public string? Description { get; set; }
    public decimal OpeningBalance { get; set; } = 0;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<AccountTransaction> Transactions { get; set; } = new List<AccountTransaction>();
}
