using BookMyCab.Application.Interfaces;
using BookMyCab.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text;

namespace BookMyCab.Web.Controllers.Admin;

[Area("Admin")]
[Authorize(Roles = "Admin")]
[Route("Admin/[controller]/[action]")]
public class ReportsController(IAdminService adminService) : Controller
{
    [Route("~/Admin/Reports/Revenue")]
    [HttpGet]
    public async Task<IActionResult> Revenue(DateTime? from = null, DateTime? to = null)
    {
        var vm = new ReportFilterViewModel
        {
            From = from ?? DateTime.Today.AddDays(-30),
            To = to ?? DateTime.Today
        };
        vm.Results = await adminService.GetRevenueReportAsync(vm.From, vm.To);
        return View(vm);
    }

    [Route("~/Admin/Reports/DriverPerformance")]
    [HttpGet]
    public async Task<IActionResult> DriverPerformance(DateTime? from = null, DateTime? to = null)
    {
        var vm = new ReportFilterViewModel
        {
            From = from ?? DateTime.Today.AddDays(-30),
            To = to ?? DateTime.Today
        };
        vm.Results = await adminService.GetDriverPerformanceReportAsync(vm.From, vm.To);
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> ExportDriverPerformanceCsv(DateTime from, DateTime to)
    {
        var data = await adminService.GetDriverPerformanceReportAsync(from, to);
        var csv = new StringBuilder();
        csv.AppendLine("Driver,Email,Rating,Trips (Period),Total Earnings,Status");
        foreach (var row in data)
        {
            var t = row.GetType();
            csv.AppendLine(string.Join(",",
                $"\"{t.GetProperty("DriverName")?.GetValue(row) ?? ""}\"",
                t.GetProperty("Email")?.GetValue(row) ?? "",
                t.GetProperty("Rating")?.GetValue(row) ?? "",
                t.GetProperty("TotalTrips")?.GetValue(row) ?? "",
                t.GetProperty("TotalEarnings")?.GetValue(row) ?? "",
                t.GetProperty("OnlineStatus")?.GetValue(row) ?? ""));
        }
        return File(Encoding.UTF8.GetBytes(csv.ToString()), "text/csv",
            $"DriverPerformance_{from:yyyyMMdd}_{to:yyyyMMdd}.csv");
    }

    [HttpGet]
    public async Task<IActionResult> ExportRevenueCsv(DateTime from, DateTime to)
    {
        var data = await adminService.GetRevenueReportAsync(from, to);
        var csv = new StringBuilder();
        csv.AppendLine("Date,Booking No,Customer,Cab Type,Amount,Payment Method");
        foreach (var row in data)
        {
            var t = row.GetType();
            csv.AppendLine(string.Join(",",
                t.GetProperty("Date")?.GetValue(row) ?? "",
                t.GetProperty("BookingNo")?.GetValue(row) ?? "",
                $"\"{t.GetProperty("Customer")?.GetValue(row) ?? ""}\"",
                t.GetProperty("CabType")?.GetValue(row) ?? "",
                t.GetProperty("Amount")?.GetValue(row) ?? "",
                t.GetProperty("Method")?.GetValue(row) ?? ""));
        }
        return File(Encoding.UTF8.GetBytes(csv.ToString()), "text/csv",
            $"Revenue_{from:yyyyMMdd}_{to:yyyyMMdd}.csv");
    }

    [Route("~/Admin/Reports/BookingMap")]
    [HttpGet]
    public async Task<IActionResult> BookingMap()
    {
        var data = await adminService.GetBookingMapDataAsync();
        return View(data);
    }

    [Route("~/Admin/Reports/CouponAnalytics")]
    [HttpGet]
    public async Task<IActionResult> CouponAnalytics()
    {
        var data = await adminService.GetCouponAnalyticsAsync();
        return View(data);
    }

    [Route("~/Admin/Reports/CustomerRetention")]
    [HttpGet]
    public async Task<IActionResult> CustomerRetention(DateTime? from = null, DateTime? to = null)
    {
        var f = from ?? DateTime.Today.AddDays(-30);
        var t = to ?? DateTime.Today;
        var data = await adminService.GetCustomerRetentionAsync(f, t);
        ViewBag.From = f;
        ViewBag.To = t;
        return View(data);
    }
}

