using Oficina.Domain.Appointments;

namespace Oficina.Api.Contracts;

public record CreateAppointmentRequest(Guid VehicleId, DateOnly Date, TimeOnly Time, string Reason);

public record AppointmentResponse(
    Guid Id,
    DateTime StartsAt,
    string Reason,
    AppointmentStatus Status,
    Guid? ServiceOrderId,
    Guid VehicleId,
    string Plate,
    string Brand,
    string Model,
    string CustomerName,
    string CustomerPhone);

public record SlotResponse(TimeOnly Time, int Booked, bool Available);
