using BookMyCab.Application.Interfaces;
using BookMyCab.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookMyCab.Web.Controllers;

[Authorize(Roles = "Customer,Admin")]
public class RentalController(IUnitOfWork uow) : Controller
{
    public async Task<IActionResult> Index()
    {
        var packages = await uow.RentalPackages.Query()
            .Where(r => r.IsActive)
            .Include(r => r.CabType)
            .ToListAsync();
        return View(packages);
    }

    public async Task<IActionResult> Book(int id)
    {
        var pkg = await uow.RentalPackages.Query()
            .AsNoTracking()
            .Include(r => r.CabType)
            .FirstOrDefaultAsync(r => r.Id == id && r.IsActive);

        if (pkg == null) return NotFound();
        return RedirectToAction("Create", "Booking", new
        {
            type = BookingType.Rental,
            rentalPackageId = id,
            cabTypeId = pkg.CabTypeId
        });
    }
}
