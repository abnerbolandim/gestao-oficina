using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Oficina.Api.Contracts;
using Oficina.Domain.ServiceOrders;
using Oficina.Infrastructure.Persistence;

namespace Oficina.Api.Controllers;

[ApiController]
[Route("api/dashboard")]
public class DashboardController(OficinaDbContext db) : ControllerBase
{
    public const int WeekCount = 8;
    public const int LowStockLimit = 3;
    private const int ListSize = 5;

    private static readonly TimeZoneInfo ShopTime = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

    [HttpGet]
    public async Task<DashboardResponse> Get(CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, ShopTime));
        var monthStart = new DateOnly(today.Year, today.Month, 1);
        var lastMonthStart = monthStart.AddMonths(-1);
        var weekStart = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
        var firstWeek = weekStart.AddDays(-7 * (WeekCount - 1));
        var fromUtc = ToUtc(firstWeek < lastMonthStart ? firstWeek : lastMonthStart);

        var done = await db.ServiceOrders.AsNoTracking()
            .Where(o => o.Status == ServiceOrderStatus.Done && o.FinishedAt >= fromUtc)
            .Select(o => new
            {
                FinishedAt = o.FinishedAt!.Value,
                Total = o.Services.Sum(s => s.Price) + o.Parts.Sum(p => p.Quantity * p.UnitPrice)
            })
            .ToListAsync(ct);

        var finished = done.Select(o => (Day: LocalDay(o.FinishedAt), o.Total)).ToList();
        var thisMonth = finished.Where(o => o.Day >= monthStart).ToList();
        var lastMonth = finished.Where(o => o.Day >= lastMonthStart && o.Day < monthStart).ToList();

        var weeks = Enumerable.Range(0, WeekCount)
            .Select(i => firstWeek.AddDays(7 * i))
            .Select(start =>
            {
                var inWeek = finished.Where(o => o.Day >= start && o.Day < start.AddDays(7)).ToList();
                return new WeeklyRevenue(start, inWeek.Sum(o => o.Total), inWeek.Count);
            })
            .ToList();

        var counts = await db.ServiceOrders.AsNoTracking()
            .Where(o => o.Status == ServiceOrderStatus.Open || o.Status == ServiceOrderStatus.InProgress)
            .GroupBy(o => o.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        var lowStock = await db.Parts.AsNoTracking()
            .Where(p => p.Stock <= LowStockLimit)
            .OrderBy(p => p.Stock).ThenBy(p => p.Name)
            .Take(ListSize)
            .Select(p => PartResponse.From(p))
            .ToListAsync(ct);

        var waiting = await (
                from order in db.ServiceOrders.AsNoTracking()
                where order.Status == ServiceOrderStatus.Open || order.Status == ServiceOrderStatus.InProgress
                join vehicle in db.Vehicles on order.VehicleId equals vehicle.Id
                join customer in db.Customers on vehicle.CustomerId equals customer.Id
                orderby order.CreatedAt
                select new ServiceOrderSummary(
                    order.Id,
                    order.Number,
                    order.Status,
                    vehicle.Plate,
                    customer.Name,
                    order.Services.Sum(s => s.Price) + order.Parts.Sum(p => p.Quantity * p.UnitPrice),
                    order.CreatedAt))
            .Take(ListSize)
            .ToListAsync(ct);

        var revenue = thisMonth.Sum(o => o.Total);
        return new DashboardResponse(
            revenue,
            lastMonth.Sum(o => o.Total),
            thisMonth.Count,
            thisMonth.Count == 0 ? 0 : Math.Round(revenue / thisMonth.Count, 2),
            counts.FirstOrDefault(c => c.Status == ServiceOrderStatus.Open)?.Count ?? 0,
            counts.FirstOrDefault(c => c.Status == ServiceOrderStatus.InProgress)?.Count ?? 0,
            weeks,
            lowStock,
            waiting);
    }

    private static DateTime ToUtc(DateOnly day) =>
        TimeZoneInfo.ConvertTimeToUtc(day.ToDateTime(TimeOnly.MinValue), ShopTime);

    private static DateOnly LocalDay(DateTime utc) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), ShopTime));
}
