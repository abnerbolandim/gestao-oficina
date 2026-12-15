using Oficina.Domain.ServiceOrders;

namespace Oficina.Domain.Appointments;

public class Appointment : Entity
{
    private Appointment() { }

    public Appointment(Guid vehicleId, DateOnly date, TimeOnly time, string reason, DateTime utcNow)
    {
        ShopHours.EnsureBookable(date, time, utcNow);
        VehicleId = vehicleId;
        StartsAt = ShopHours.ToUtc(date, time);
        Reason = Guard.Required(reason, "Motivo", 500);
        Status = AppointmentStatus.Scheduled;
    }

    public Guid VehicleId { get; private set; }
    public DateTime StartsAt { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public AppointmentStatus Status { get; private set; }
    public Guid? ServiceOrderId { get; private set; }

    public ServiceOrder OpenOrder()
    {
        EnsureScheduled();
        var order = new ServiceOrder(VehicleId, Reason);
        ServiceOrderId = order.Id;
        Status = AppointmentStatus.Arrived;
        return order;
    }

    public void Cancel()
    {
        EnsureScheduled();
        Status = AppointmentStatus.Cancelled;
    }

    private void EnsureScheduled()
    {
        if (Status == AppointmentStatus.Arrived)
            throw new DomainException("Este agendamento já virou ordem de serviço.");
        if (Status == AppointmentStatus.Cancelled)
            throw new DomainException("Este agendamento foi cancelado.");
    }
}
