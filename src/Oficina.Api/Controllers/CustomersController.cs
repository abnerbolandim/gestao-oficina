using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Oficina.Api.Contracts;
using Oficina.Domain.Customers;
using Oficina.Domain.Users;
using Oficina.Infrastructure.Persistence;

namespace Oficina.Api.Controllers;

[ApiController]
[Route("api/customers")]
public class CustomersController(OficinaDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<PagedResult<CustomerResponse>> List([FromQuery] PageQuery query, CancellationToken ct)
    {
        var customers = db.Customers.AsNoTracking();

        if (Search.Clean(query.Search) is { } term)
        {
            var contains = Search.Contains(term);
            var digits = new string(term.Where(char.IsDigit).ToArray());
            customers = customers.Where(c =>
                EF.Functions.ILike(c.Name, contains) ||
                (digits.Length > 0 && c.Cpf.StartsWith(digits)));
        }

        var total = await customers.CountAsync(ct);
        var items = await customers
            .OrderBy(c => c.Name)
            .Skip(query.Skip)
            .Take(query.SafePageSize)
            .Select(c => CustomerResponse.From(c))
            .ToListAsync(ct);

        return new PagedResult<CustomerResponse>(items, query.SafePage, query.SafePageSize, total);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CustomerResponse>> Get(Guid id, CancellationToken ct)
    {
        var customer = await db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct);
        return customer is null ? NotFound() : CustomerResponse.From(customer);
    }

    [Authorize(Policy = Roles.Atendente)]
    [HttpPost]
    public async Task<ActionResult<CustomerResponse>> Create(CreateCustomerRequest request, CancellationToken ct)
    {
        var customer = new Customer(request.Name, request.Cpf, request.Phone, request.Email);
        db.Customers.Add(customer);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Get), new { id = customer.Id }, CustomerResponse.From(customer));
    }

    [Authorize(Policy = Roles.Atendente)]
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<CustomerResponse>> Update(Guid id, UpdateCustomerRequest request, CancellationToken ct)
    {
        var customer = await db.Customers.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (customer is null)
            return NotFound();

        customer.Update(request.Name, request.Phone, request.Email);
        await db.SaveChangesAsync(ct);
        return CustomerResponse.From(customer);
    }

    [Authorize(Policy = Roles.Atendente)]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var customer = await db.Customers.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (customer is null)
            return NotFound();

        db.Customers.Remove(customer);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }
}
