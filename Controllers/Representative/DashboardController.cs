using bareeq.DTOs.Representative;
using bareeq.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace bareeq.Controllers.Representative
{
    [ApiController]
    [Route("api/representative/dashboard")]
    [Authorize(Roles = "Representative")]
    public class DashboardController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public DashboardController(ApplicationDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Extracts the user ID from the JWT claims to identify the currently authenticated representative.
        /// This ensures operations are securely scoped only to the authenticated user.
        /// </summary>
        /// <returns>The authenticated user ID if present and valid; otherwise, null.</returns>
        private int? GetUserIdFromClaims()
        {
            var userIdClaim = User.FindFirst("userId")?.Value;
            if (int.TryParse(userIdClaim, out int userId))
            {
                return userId;
            }
            return null;
        }

        /// <summary>
        /// Retrieves the dashboard key performance indicators (KPIs) for the authenticated representative.
        /// This includes today's sales, operations count, total units in the assigned van, and a 7-day sales trend.
        /// The method securely filters all data based on the van assigned to the authenticated user.
        /// </summary>
        /// <returns>A summary object containing the dashboard metrics.</returns>
        [HttpGet]
        public async Task<IActionResult> GetDashboard()
        {
            var userId = GetUserIdFromClaims();
            if (userId == null)
            {
                return Unauthorized(new { message = "Invalid representative identity." });
            }

            var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
            if (user == null)
            {
                return NotFound(new { message = "Representative user not found." });
            }

            var assignedVehicle = await _context.Vehicles.AsNoTracking()
                .FirstOrDefaultAsync(v => v.RepresentativeUserId == userId);

            if (assignedVehicle == null)
            {
                return NotFound(new { message = "No assigned vehicle mapping found for representative." });
            }

            var today = DateTime.Today;
            var tomorrow = today.AddDays(1);

            var todaySales = await _context.Invoices.AsNoTracking()
                .Where(i => i.VehicleId == assignedVehicle.VehicleId && i.RepId == userId.Value && i.InvoiceDate >= today && i.InvoiceDate < tomorrow)
                .SumAsync(i => i.TotalAmount ?? 0m);

            var todayOperationsCount = await _context.Invoices.AsNoTracking()
                .Where(i => i.VehicleId == assignedVehicle.VehicleId && i.RepId == userId.Value && i.InvoiceDate >= today && i.InvoiceDate < tomorrow)
                .CountAsync();

            var totalUnitsInVan = await _context.VehicleStocks.AsNoTracking()
                .Where(vs => vs.VehicleId == assignedVehicle.VehicleId)
                .SumAsync(vs => vs.CurrentQuantity ?? 0);

            var last7DaysSales = new List<DailySalesDto>();
            var startDate = today.AddDays(-6);

            var groupedSales = await _context.Invoices.AsNoTracking()
                .Where(i => i.VehicleId == assignedVehicle.VehicleId && i.RepId == userId.Value && i.InvoiceDate >= startDate && i.InvoiceDate < tomorrow && i.InvoiceDate.HasValue)
                .GroupBy(i => i.InvoiceDate!.Value.Date)
                .Select(g => new { Date = g.Key, Total = g.Sum(i => i.TotalAmount ?? 0m) })
                .ToDictionaryAsync(g => g.Date, g => g.Total);

            for (int i = 0; i <= 6; i++)
            {
                var currentDate = startDate.AddDays(i);
                last7DaysSales.Add(new DailySalesDto
                {
                    Date = currentDate.ToString("yyyy-MM-dd"),
                    Amount = groupedSales.ContainsKey(currentDate) ? groupedSales[currentDate] : 0m
                });
            }

            var response = new RepresentativeDashboardDto
            {
                RepresentativeName = user.FullName,
                VehicleCode = assignedVehicle.VehicleName,
                LicensePlate = assignedVehicle.PlateNumber,
                TodaySales = todaySales,
                TotalUnitsInVan = totalUnitsInVan,
                TodayOperationsCount = todayOperationsCount,
                Last7DaysSales = last7DaysSales
            };

            return Ok(response);
        }
    }
}
