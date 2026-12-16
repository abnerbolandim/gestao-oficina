using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Oficina.Api.Auth;
using Oficina.Api.Contracts;
using Oficina.Api.Events;
using Oficina.Domain.ServiceOrders;
using Oficina.Domain.Users;
using Oficina.Infrastructure.Messaging;
using Oficina.Infrastructure.Persistence;

namespace Oficina.Api.Controllers;

[ApiController]
[Route("api/service-orders")]
public class ServiceOrdersController(OficinaDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<PagedResult<ServiceOrderSummary>> List([FromQuery] ServiceOrderQuery query, CancellationToken ct)
    {
        var page = Math.Clamp(query.Page, 1, PageQuery.MaxPage);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var rows =
            from order in db.ServiceOrders.AsNoTracking()
            join vehicle in db.Vehicles on order.VehicleId equals vehicle.Id
            join customer in db.Customers on vehicle.CustomerId equals customer.Id
            select new { order, vehicle, customer };

        if (query.Status is not null)
            rows = rows.Where(r => r.order.Status == query.Status);

        if (query.VehicleId is not null)
            rows = rows.Where(r => r.order.VehicleId == query.VehicleId);

        if (Search.Clean(query.Search) is { } term)
        {
            var contains = Search.Contains(term);
            var plate = new string(term.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();
            var number = int.TryParse(term.TrimStart('#'), out var n) ? n : -1;
            rows = rows.Where(r =>
                r.order.Number == number ||
                (plate.Length > 0 && r.vehicle.Plate.StartsWith(plate)) ||
                EF.Functions.ILike(r.customer.Name, contains));
        }

        var total = await rows.CountAsync(ct);
        var items = await rows
            .OrderByDescending(r => r.order.Number)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new ServiceOrderSummary(
                r.order.Id,
                r.order.Number,
                r.order.Status,
                r.vehicle.Plate,
                r.customer.Name,
                r.order.Services.Sum(s => s.Price) + r.order.Parts.Sum(p => p.Quantity * p.UnitPrice),
                r.order.CreatedAt))
            .ToListAsync(ct);

        return new PagedResult<ServiceOrderSummary>(items, page, pageSize, total);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ServiceOrderResponse>> Get(Guid id, CancellationToken ct)
    {
        var order = await Load(id, ct);
        return order is null ? NotFound() : ServiceOrderResponse.From(order);
    }

    [Authorize(Policy = Roles.Atendente)]
    [HttpPost]
    public async Task<ActionResult<ServiceOrderResponse>> Open(OpenServiceOrderRequest request, CancellationToken ct)
    {
        if (!await db.Vehicles.AnyAsync(v => v.Id == request.VehicleId, ct))
            return ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]>
            {
                ["vehicleId"] = ["Veículo não encontrado."]
            }));

        var order = new ServiceOrder(request.VehicleId, request.Complaint);
        db.ServiceOrders.Add(order);
        db.AuditEntries.Add(User.Audit(order.Id, OrderLog.Opened));
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Get), new { id = order.Id }, ServiceOrderResponse.From(order));
    }

    [Authorize(Policy = Roles.Mecanico)]
    [HttpPost("{id:guid}/services")]
    public Task<ActionResult<ServiceOrderResponse>> AddService(Guid id, AddServiceRequest request, CancellationToken ct) =>
        Change(id, order =>
        {
            var item = order.AddService(request.Description, request.Price);
            db.Add(item);
            return Task.FromResult(OrderLog.ServiceAdded(item));
        }, ct);

    [Authorize(Policy = Roles.Mecanico)]
    [HttpDelete("{id:guid}/services/{itemId:guid}")]
    public Task<ActionResult<ServiceOrderResponse>> RemoveService(Guid id, Guid itemId, CancellationToken ct) =>
        Change(id, order =>
        {
            var item = order.Services.FirstOrDefault(s => s.Id == itemId);
            order.RemoveService(itemId);
            return Task.FromResult(OrderLog.ServiceRemoved(item!));
        }, ct);

    [Authorize(Policy = Roles.Mecanico)]
    [HttpPost("{id:guid}/parts")]
    public Task<ActionResult<ServiceOrderResponse>> AddPart(Guid id, AddPartRequest request, CancellationToken ct) =>
        Change(id, async order =>
        {
            var part = await db.Parts.FirstOrDefaultAsync(p => p.Id == request.PartId, ct)
                ?? throw new Domain.DomainException("Peça não encontrada.");
            var item = order.AddPart(part, request.Quantity);
            db.Add(item);
            return OrderLog.PartUsed(item);
        }, ct);

    [Authorize(Policy = Roles.Mecanico)]
    [HttpDelete("{id:guid}/parts/{itemId:guid}")]
    public Task<ActionResult<ServiceOrderResponse>> RemovePart(Guid id, Guid itemId, CancellationToken ct) =>
        Change(id, async order =>
        {
            var item = order.Parts.FirstOrDefault(p => p.Id == itemId)
                ?? throw new Domain.DomainException("Peça não encontrada nesta ordem.");
            var part = await db.Parts.FirstAsync(p => p.Id == item.PartId, ct);
            order.RemovePart(itemId, part);
            return OrderLog.PartReturned(item);
        }, ct);

    [Authorize(Policy = Roles.Mecanico)]
    [HttpPost("{id:guid}/start")]
    public Task<ActionResult<ServiceOrderResponse>> Start(Guid id, CancellationToken ct) =>
        Change(id, order =>
        {
            order.Start();
            return Task.FromResult(OrderLog.Started);
        }, ct);

    [Authorize(Policy = Roles.Mecanico)]
    [HttpPost("{id:guid}/complete")]
    public Task<ActionResult<ServiceOrderResponse>> Complete(Guid id, CancellationToken ct) =>
        Change(id, async order =>
        {
            order.Complete();

            var owner = await (
                from vehicle in db.Vehicles
                join customer in db.Customers on vehicle.CustomerId equals customer.Id
                where vehicle.Id == order.VehicleId
                select new { vehicle, customer }).FirstAsync(ct);

            var completed = ServiceOrderCompleted.From(order, owner.vehicle, owner.customer);
            db.OutboxMessages.Add(OutboxMessage.Create(ServiceOrderCompleted.Type, completed, completed.CompletedAt));
            return OrderLog.Completed(order);
        }, ct);

    [Authorize(Policy = Roles.Atendente)]
    [HttpPost("{id:guid}/cancel")]
    public Task<ActionResult<ServiceOrderResponse>> Cancel(Guid id, CancellationToken ct) =>
        Change(id, async order =>
        {
            var partIds = order.Parts.Select(p => p.PartId).Distinct().ToList();
            var parts = await db.Parts.Where(p => partIds.Contains(p.Id)).ToListAsync(ct);
            order.Cancel(parts);
            return OrderLog.Cancelled;
        }, ct);

    [HttpGet("{id:guid}/activity")]
    public async Task<ActionResult<List<AuditEntryResponse>>> Activity(Guid id, CancellationToken ct)
    {
        if (!await db.ServiceOrders.AnyAsync(o => o.Id == id, ct))
            return NotFound();

        return await db.AuditEntries
            .AsNoTracking()
            .Where(e => e.SubjectId == id)
            .OrderBy(e => e.At)
            .ThenBy(e => e.Id)
            .Select(e => new AuditEntryResponse(e.At, e.UserName, e.Description))
            .ToListAsync(ct);
    }

    private async Task<ActionResult<ServiceOrderResponse>> Change(Guid id, Func<ServiceOrder, Task<string>> change, CancellationToken ct)
    {
        var order = await Load(id, ct);
        if (order is null)
            return NotFound();

        var description = await change(order);
        db.AuditEntries.Add(User.Audit(order.Id, description));
        db.Entry(order).Property(o => o.Status).IsModified = true;
        await db.SaveChangesAsync(ct);
        return ServiceOrderResponse.From(order);
    }

    private Task<ServiceOrder?> Load(Guid id, CancellationToken ct) =>
        db.ServiceOrders
            .Include(o => o.Services)
            .Include(o => o.Parts)
            .AsSplitQuery()
            .FirstOrDefaultAsync(o => o.Id == id, ct);
}
