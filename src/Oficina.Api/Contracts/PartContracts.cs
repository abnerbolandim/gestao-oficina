using Oficina.Domain.Parts;

namespace Oficina.Api.Contracts;

public record CreatePartRequest(string Name, string Sku, decimal Price, int Stock);

public record UpdatePartRequest(string Name, decimal Price);

public record RestockRequest(int Quantity);

public record PartResponse(Guid Id, string Name, string Sku, decimal Price, int Stock)
{
    public static PartResponse From(Part part) => new(part.Id, part.Name, part.Sku, part.Price, part.Stock);
}
