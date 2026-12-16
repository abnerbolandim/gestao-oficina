using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Oficina.Api.Contracts;
using Oficina.Domain.Parts;
using Oficina.Domain.Users;
using Oficina.Infrastructure.Persistence;

namespace Oficina.Api.Controllers;

[ApiController]
[Route("api/parts")]
public class PartsController(OficinaDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<PagedResult<PartResponse>> List([FromQuery] PageQuery query, [FromQuery] bool lowStock, CancellationToken ct)
    {
        var parts = db.Parts.AsNoTracking();

        if (lowStock)
            parts = parts.Where(p => p.Stock <= 3);

        if (Search.Clean(query.Search) is { } term)
        {
            var contains = Search.Contains(term);
            var startsWith = Search.StartsWith(term);
            parts = parts.Where(p => EF.Functions.ILike(p.Name, contains) || EF.Functions.ILike(p.Sku, startsWith));
        }

        var total = await parts.CountAsync(ct);
        var items = await parts
            .OrderBy(p => p.Name)
            .Skip(query.Skip)
            .Take(query.SafePageSize)
            .Select(p => PartResponse.From(p))
            .ToListAsync(ct);

        return new PagedResult<PartResponse>(items, query.SafePage, query.SafePageSize, total);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PartResponse>> Get(Guid id, CancellationToken ct)
    {
        var part = await db.Parts.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, ct);
        return part is null ? NotFound() : PartResponse.From(part);
    }

    [Authorize(Policy = Roles.Atendente)]
    [HttpPost]
    public async Task<ActionResult<PartResponse>> Create(CreatePartRequest request, CancellationToken ct)
    {
        var part = new Part(request.Name, request.Sku, request.Price, request.Stock);
        db.Parts.Add(part);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Get), new { id = part.Id }, PartResponse.From(part));
    }

    [Authorize(Policy = Roles.Atendente)]
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<PartResponse>> Update(Guid id, UpdatePartRequest request, CancellationToken ct)
    {
        var part = await db.Parts.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (part is null)
            return NotFound();

        part.Update(request.Name, request.Price);
        await db.SaveChangesAsync(ct);
        return PartResponse.From(part);
    }

    [Authorize(Policy = Roles.Atendente)]
    [HttpPost("{id:guid}/restock")]
    public async Task<ActionResult<PartResponse>> Restock(Guid id, RestockRequest request, CancellationToken ct)
    {
        var part = await db.Parts.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (part is null)
            return NotFound();

        part.Restock(request.Quantity);
        await db.SaveChangesAsync(ct);
        return PartResponse.From(part);
    }

    [Authorize(Policy = Roles.Atendente)]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var part = await db.Parts.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (part is null)
            return NotFound();

        db.Parts.Remove(part);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }
}
