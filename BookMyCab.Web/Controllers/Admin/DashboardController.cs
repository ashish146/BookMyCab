using BookMyCab.Application.Interfaces;
using BookMyCab.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookMyCab.Web.Controllers.Admin;

[Area("Admin")]
[Authorize(Roles = "Admin")]
[Route("Admin/[controller]/[action]")]
public class DashboardController(IAdminService adminService) : Controller
{
    [Route("~/Admin")]
    [Route("~/Admin/Dashboard")]
    [Route("~/Admin/Dashboard/Index")]
    public async Task<IActionResult> Index()
    {
        var kpis = await adminService.GetDashboardKpisAsync();
        var vm = new AdminDashboardViewModel();

        if (kpis is { } obj)
        {
            var type = obj.GetType();
            vm.TotalBookings = (int)(type.GetProperty("TotalBookings")?.GetValue(obj) ?? 0);
            vm.TodayBookings = (int)(type.GetProperty("TodayBookings")?.GetValue(obj) ?? 0);
            vm.ActiveDrivers = (int)(type.GetProperty("ActiveDrivers")?.GetValue(obj) ?? 0);
            vm.PendingApprovals = (int)(type.GetProperty("PendingApprovals")?.GetValue(obj) ?? 0);
            vm.TotalRevenue = (decimal)(type.GetProperty("TotalRevenue")?.GetValue(obj) ?? 0m);
            vm.TodayRevenue = (decimal)(type.GetProperty("TodayRevenue")?.GetValue(obj) ?? 0m);
            vm.BookingChartLabels = (IEnumerable<string>)(type.GetProperty("BookingChartLabels")?.GetValue(obj) ?? new List<string>());
            vm.BookingChartData = ((IEnumerable<int>)(type.GetProperty("BookingChartData")?.GetValue(obj) ?? new List<int>()));
        }

        return View(vm);
    }
}

