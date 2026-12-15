using Oficina.Domain.Vehicles;

namespace Oficina.Api.Contracts;

public record CreateVehicleRequest(Guid CustomerId, string Plate, string Brand, string Model, int Year);

public record UpdateVehicleRequest(string Brand, string Model, int Year);

public record VehicleResponse(Guid Id, Guid CustomerId, string CustomerName, string Plate, string Brand, string Model, int Year, DateTime CreatedAt)
{
    public static VehicleResponse From(Vehicle vehicle, string customerName) =>
        new(vehicle.Id, vehicle.CustomerId, customerName, vehicle.Plate, vehicle.Brand, vehicle.Model, vehicle.Year, vehicle.CreatedAt);
}

public record VehicleHistoryResponse(
    VehicleResponse Vehicle,
    int Visits,
    decimal TotalSpent,
    DateTime? LastVisit,
    IReadOnlyList<ServiceOrderResponse> Orders);
