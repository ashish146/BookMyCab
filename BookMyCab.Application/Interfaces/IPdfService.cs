using BookMyCab.Domain.Entities;

namespace BookMyCab.Application.Interfaces;

public interface IPdfService
{
    byte[] GenerateInvoice(Booking booking);
}
