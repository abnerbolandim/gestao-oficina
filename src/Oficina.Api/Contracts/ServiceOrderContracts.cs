using Oficina.Domain.ServiceOrders;

namespace Oficina.Api.Contracts;

public record OpenServiceOrderRequest(Guid VehicleId, string Complaint);

public record AddServiceRequest(string Description, decimal Price);

public record AddPartRequest(Guid PartId, int Quantity);

public record ServiceOrderQuery(int Page = 1, int PageSize = 20, string? Search = null, ServiceOrderStatus? Status = null, Guid? VehicleId = null);

public record ServiceItemResponse(Guid Id, string Description, decimal Price);

public record PartItemResponse(Guid Id, Guid PartId, string PartName, int Quantity, decimal UnitPrice, decimal Subtotal);

public record ServiceOrderSummary(
    Guid Id,
    int Number,
    ServiceOrderStatus Status,
    string Plate,
    string CustomerName,
    decimal Total,
    DateTime CreatedAt);

public record ServiceOrderResponse(
    Guid Id,
    int Number,
    Guid VehicleId,
    string Complaint,
    ServiceOrderStatus Status,
    IReadOnlyList<ServiceItemResponse> Services,
    IReadOnlyList<PartItemResponse> Parts,
    decimal Total,
    DateTime CreatedAt,
    DateTime? StartedAt,
    DateTime? FinishedAt)
{
    public static ServiceOrderResponse From(ServiceOrder order) => new(
        order.Id,
        order.Number,
        order.VehicleId,
        order.Complaint,
        order.Status,
        [.. order.Services.Select(s => new ServiceItemResponse(s.Id, s.Description, s.Price))],
        [.. order.Parts.Select(p => new PartItemResponse(p.Id, p.PartId, p.PartName, p.Quantity, p.UnitPrice, p.Subtotal))],
        order.Total,
        order.CreatedAt,
        order.StartedAt,
        order.FinishedAt);
}

public record AuditEntryResponse(DateTime At, string UserName, string Description);
