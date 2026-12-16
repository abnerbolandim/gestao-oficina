using System.Linq.Expressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Oficina.Api.Auth;
using Oficina.Api.Contracts;
using Oficina.Domain.Appointments;
using Oficina.Domain.ServiceOrders;
using Oficina.Domain.Users;
using Oficina.Infrastructure.Persistence;

namespace Oficina.Api.Controllers;

[ApiController]
[Route("api/appointments")]
public class AppointmentsController(OficinaDbContext db, TimeProvider clock) : ControllerBase
{
    private const long BookingLock = 7240914;
    private const int MaxDays = 31;

    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    [HttpGet]
    public async Task<IReadOnlyList<AppointmentResponse>> List([FromQuery] DateOnly? from, [FromQuery] int days = 7, CancellationToken ct = default)
    {
        var start = from ?? ShopHours.Today(Now);
        ShopHours.EnsureInRange(start);
        var startUtc = ShopHours.ToUtc(start, TimeOnly.MinValue);
        var endUtc = ShopHours.ToUtc(start.AddDays(Math.Clamp(days, 1, MaxDays)), TimeOnly.MinValue);

        return await Rows()
            .Where(r => r.StartsAt >= startUtc && r.StartsAt < endUtc)
            .OrderBy(r => r.StartsAt)
            .ThenBy(r => r.Plate)
            .Select(ToResponse)
            .ToListAsync(ct);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<AppointmentResponse>> Get(Guid id, CancellationToken ct)
    {
        var appointment = await Rows().Where(r => r.Id == id).Select(ToResponse).FirstOrDefaultAsync(ct);
        return appointment is null ? NotFound() : appointment;
    }

    [HttpGet("slots")]
    public async Task<IReadOnlyList<SlotResponse>> Slots([FromQuery] DateOnly date, CancellationToken ct)
    {
        ShopHours.EnsureInRange(date);
        var dayStart = ShopHours.ToUtc(date, TimeOnly.MinValue);
        var dayEnd = ShopHours.ToUtc(date.AddDays(1), TimeOnly.MinValue);
        var booked = await db.Appointments
            .Where(a => a.Status != AppointmentStatus.Cancelled && a.StartsAt >= dayStart && a.StartsAt < dayEnd)
            .GroupBy(a => a.StartsAt)
            .Select(g => new { StartsAt = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.StartsAt, g => g.Count, ct);

        var now = Now;
        var reachable = ShopHours.WithinReach(date, now);
        return [.. ShopHours.Slots(date.DayOfWeek).Select(time =>
        {
            var startsAt = ShopHours.ToUtc(date, time);
            var count = booked.GetValueOrDefault(startsAt);
            return new SlotResponse(time, count, reachable && startsAt > now && count < ShopHours.CarsPerSlot);
        })];
    }

    [Authorize(Policy = Roles.Atendente)]
    [HttpPost]
    public async Task<ActionResult<AppointmentResponse>> Create(CreateAppointmentRequest request, CancellationToken ct)
    {
        if (!await db.Vehicles.AnyAsync(v => v.Id == request.VehicleId, ct))
            return ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]>
            {
                ["vehicleId"] = ["Veículo não encontrado."]
            }));

        var appointment = new Appointment(request.VehicleId, request.Date, request.Time, request.Reason, Now);

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({BookingLock})", ct);

        var taken = await db.Appointments.CountAsync(a =>
            a.StartsAt == appointment.StartsAt && a.Status != AppointmentStatus.Cancelled, ct);
        if (taken >= ShopHours.CarsPerSlot)
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "Esse horário já está lotado. Escolha outro.");

        db.Appointments.Add(appointment);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        var created = await Rows().Where(r => r.Id == appointment.Id).Select(ToResponse).FirstAsync(ct);
        return CreatedAtAction(nameof(Get), new { id = appointment.Id }, created);
    }

    [Authorize(Policy = Roles.Atendente)]
    [HttpPost("{id:guid}/cancel")]
    public async Task<ActionResult<AppointmentResponse>> Cancel(Guid id, CancellationToken ct)
    {
        var appointment = await db.Appointments.FirstOrDefaultAsync(a => a.Id == id, ct);
        if (appointment is null)
            return NotFound();

        appointment.Cancel();
        await db.SaveChangesAsync(ct);
        return await Rows().Where(r => r.Id == id).Select(ToResponse).FirstAsync(ct);
    }

    [Authorize(Policy = Roles.Atendente)]
    [HttpPost("{id:guid}/open-order")]
    public async Task<ActionResult<ServiceOrderResponse>> OpenOrder(Guid id, CancellationToken ct)
    {
        var appointment = await db.Appointments.FirstOrDefaultAsync(a => a.Id == id, ct);
        if (appointment is null)
            return NotFound();

        var order = appointment.OpenOrder();
        db.ServiceOrders.Add(order);
        db.AuditEntries.Add(User.Audit(order.Id, OrderLog.OpenedFromBooking));
        await db.SaveChangesAsync(ct);
        return Created($"/api/service-orders/{order.Id}", ServiceOrderResponse.From(order));
    }

    private static readonly Expression<Func<AppointmentRow, AppointmentResponse>> ToResponse = r => new AppointmentResponse(
        r.Id, r.StartsAt, r.Reason, r.Status, r.ServiceOrderId, r.VehicleId, r.Plate, r.Brand, r.Model, r.CustomerName, r.CustomerPhone);

    private IQueryable<AppointmentRow> Rows() =>
        from appointment in db.Appointments.AsNoTracking()
        join vehicle in db.Vehicles on appointment.VehicleId equals vehicle.Id
        join customer in db.Customers on vehicle.CustomerId equals customer.Id
        select new AppointmentRow
        {
            Id = appointment.Id,
            StartsAt = appointment.StartsAt,
            Reason = appointment.Reason,
            Status = appointment.Status,
            ServiceOrderId = appointment.ServiceOrderId,
            VehicleId = vehicle.Id,
            Plate = vehicle.Plate,
            Brand = vehicle.Brand,
            Model = vehicle.Model,
            CustomerName = customer.Name,
            CustomerPhone = customer.Phone
        };

    private sealed class AppointmentRow
    {
        public required Guid Id { get; init; }
        public required DateTime StartsAt { get; init; }
        public required string Reason { get; init; }
        public required AppointmentStatus Status { get; init; }
        public required Guid? ServiceOrderId { get; init; }
        public required Guid VehicleId { get; init; }
        public required string Plate { get; init; }
        public required string Brand { get; init; }
        public required string Model { get; init; }
        public required string CustomerName { get; init; }
        public required string CustomerPhone { get; init; }
    }
}
