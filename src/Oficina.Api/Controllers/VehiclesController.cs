using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Oficina.Api.Contracts;
using Oficina.Domain.ServiceOrders;
using Oficina.Domain.Vehicles;
using Oficina.Domain.Users;
using Oficina.Infrastructure.Persistence;

namespace Oficina.Api.Controllers;

[ApiController]
[Route("api/vehicles")]
public class VehiclesController(OficinaDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<PagedResult<VehicleResponse>> List([FromQuery] PageQuery query, [FromQuery] Guid? customerId, CancellationToken ct)
    {
        var vehicles = WithOwner();

        if (customerId is not null)
            vehicles = vehicles.Where(r => r.Vehicle.CustomerId == customerId);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            var plate = new string(term.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();
            vehicles = vehicles.Where(r =>
                (plate.Length > 0 && r.Vehicle.Plate.StartsWith(plate)) ||
                EF.Functions.ILike(r.Vehicle.Model, $"%{term}%") ||
                EF.Functions.ILike(r.Vehicle.Brand, $"%{term}%") ||
                EF.Functions.ILike(r.CustomerName, $"%{term}%"));
        }

        var total = await vehicles.CountAsync(ct);
        var items = await vehicles
            .OrderBy(r => r.Vehicle.Plate)
            .Skip(query.Skip)
            .Take(query.SafePageSize)
            .Select(r => VehicleResponse.From(r.Vehicle, r.CustomerName))
            .ToListAsync(ct);

        return new PagedResult<VehicleResponse>(items, query.SafePage, query.SafePageSize, total);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<VehicleResponse>> Get(Guid id, CancellationToken ct)
    {
        var row = await WithOwner().FirstOrDefaultAsync(r => r.Vehicle.Id == id, ct);
        return row is null ? NotFound() : VehicleResponse.From(row.Vehicle, row.CustomerName);
    }

    [HttpGet("{id:guid}/history")]
    public async Task<ActionResult<VehicleHistoryResponse>> History(Guid id, CancellationToken ct)
    {
        var row = await WithOwner().FirstOrDefaultAsync(r => r.Vehicle.Id == id, ct);
        if (row is null)
            return NotFound();

        var orders = await db.ServiceOrders
            .AsNoTracking()
            .Include(o => o.Services)
            .Include(o => o.Parts)
            .AsSplitQuery()
            .Where(o => o.VehicleId == id)
            .OrderByDescending(o => o.Number)
            .ToListAsync(ct);

        var done = orders.Where(o => o.Status == ServiceOrderStatus.Done).ToList();
        return new VehicleHistoryResponse(
            VehicleResponse.From(row.Vehicle, row.CustomerName),
            done.Count,
            done.Sum(o => o.Total),
            done.Max(o => o.FinishedAt),
            [.. orders.Select(ServiceOrderResponse.From)]);
    }

    [Authorize(Policy = Roles.Atendente)]
    [HttpPost]
    public async Task<ActionResult<VehicleResponse>> Create(CreateVehicleRequest request, CancellationToken ct)
    {
        var customerName = await OwnerName(request.CustomerId, ct);
        if (customerName is null)
            return ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]>
            {
                ["customerId"] = ["Cliente não encontrado."]
            }));

        var vehicle = new Vehicle(request.CustomerId, request.Plate, request.Brand, request.Model, request.Year);
        db.Vehicles.Add(vehicle);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Get), new { id = vehicle.Id }, VehicleResponse.From(vehicle, customerName));
    }

    [Authorize(Policy = Roles.Atendente)]
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<VehicleResponse>> Update(Guid id, UpdateVehicleRequest request, CancellationToken ct)
    {
        var vehicle = await db.Vehicles.FirstOrDefaultAsync(v => v.Id == id, ct);
        if (vehicle is null)
            return NotFound();

        vehicle.Update(request.Brand, request.Model, request.Year);
        await db.SaveChangesAsync(ct);
        return VehicleResponse.From(vehicle, await OwnerName(vehicle.CustomerId, ct) ?? string.Empty);
    }

    [Authorize(Policy = Roles.Atendente)]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var vehicle = await db.Vehicles.FirstOrDefaultAsync(v => v.Id == id, ct);
        if (vehicle is null)
            return NotFound();

        db.Vehicles.Remove(vehicle);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    private IQueryable<VehicleWithOwner> WithOwner() =>
        from vehicle in db.Vehicles.AsNoTracking()
        join customer in db.Customers.AsNoTracking() on vehicle.CustomerId equals customer.Id
        select new VehicleWithOwner { Vehicle = vehicle, CustomerName = customer.Name };

    private Task<string?> OwnerName(Guid customerId, CancellationToken ct) =>
        db.Customers.Where(c => c.Id == customerId).Select(c => (string?)c.Name).FirstOrDefaultAsync(ct);

    private sealed class VehicleWithOwner
    {
        public required Vehicle Vehicle { get; init; }
        public required string CustomerName { get; init; }
    }
}
