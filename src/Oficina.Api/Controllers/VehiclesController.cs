using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Oficina.Api.Contracts;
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
        var vehicles = db.Vehicles.AsNoTracking();

        if (customerId is not null)
            vehicles = vehicles.Where(v => v.CustomerId == customerId);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            var plate = new string(term.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();
            vehicles = vehicles.Where(v =>
                (plate.Length > 0 && v.Plate.StartsWith(plate)) ||
                EF.Functions.ILike(v.Model, $"%{term}%") ||
                EF.Functions.ILike(v.Brand, $"%{term}%"));
        }

        var total = await vehicles.CountAsync(ct);
        var items = await vehicles
            .OrderBy(v => v.Plate)
            .Skip(query.Skip)
            .Take(query.SafePageSize)
            .Select(v => VehicleResponse.From(v))
            .ToListAsync(ct);

        return new PagedResult<VehicleResponse>(items, query.SafePage, query.SafePageSize, total);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<VehicleResponse>> Get(Guid id, CancellationToken ct)
    {
        var vehicle = await db.Vehicles.AsNoTracking().FirstOrDefaultAsync(v => v.Id == id, ct);
        return vehicle is null ? NotFound() : VehicleResponse.From(vehicle);
    }

    [Authorize(Policy = Roles.Atendente)]
    [HttpPost]
    public async Task<ActionResult<VehicleResponse>> Create(CreateVehicleRequest request, CancellationToken ct)
    {
        if (!await db.Customers.AnyAsync(c => c.Id == request.CustomerId, ct))
            return ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]>
            {
                ["customerId"] = ["Cliente não encontrado."]
            }));

        var vehicle = new Vehicle(request.CustomerId, request.Plate, request.Brand, request.Model, request.Year);
        db.Vehicles.Add(vehicle);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Get), new { id = vehicle.Id }, VehicleResponse.From(vehicle));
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
        return VehicleResponse.From(vehicle);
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
}
