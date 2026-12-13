using Oficina.Domain.Customers;
using Oficina.Domain.ServiceOrders;
using Oficina.Domain.Vehicles;

namespace Oficina.Api.Events;

public record ServiceOrderCompleted(
    Guid OrderId,
    int Number,
    DateTime CompletedAt,
    ServiceOrderCompleted.CustomerInfo Customer,
    ServiceOrderCompleted.VehicleInfo Vehicle,
    IReadOnlyList<ServiceOrderCompleted.ServiceLine> Services,
    IReadOnlyList<ServiceOrderCompleted.PartLine> Parts,
    decimal Total)
{
    public const string Type = "service-order.completed";

    public record CustomerInfo(string Name, string? Email, string Phone);

    public record VehicleInfo(string Plate, string Brand, string Model, int Year);

    public record ServiceLine(string Description, decimal Price);

    public record PartLine(string Name, int Quantity, decimal UnitPrice, decimal Subtotal);

    public static ServiceOrderCompleted From(ServiceOrder order, Vehicle vehicle, Customer customer) => new(
        order.Id,
        order.Number,
        order.FinishedAt ?? throw new InvalidOperationException("Order is not finished."),
        new CustomerInfo(customer.Name, customer.Email, customer.Phone),
        new VehicleInfo(vehicle.Plate, vehicle.Brand, vehicle.Model, vehicle.Year),
        [.. order.Services.Select(s => new ServiceLine(s.Description, s.Price))],
        [.. order.Parts.Select(p => new PartLine(p.PartName, p.Quantity, p.UnitPrice, p.Subtotal))],
        order.Total);
}
