using Oficina.Domain.Appointments;
using Oficina.Domain.Customers;
using Oficina.Domain.Parts;
using Oficina.Domain.ServiceOrders;
using Oficina.Domain.Vehicles;

namespace Oficina.Infrastructure.Live;

public static class LiveAreas
{
    public const string Customers = "customers";
    public const string Vehicles = "vehicles";
    public const string Orders = "orders";
    public const string Parts = "parts";
    public const string Appointments = "appointments";

    public static readonly IReadOnlySet<string> All = new HashSet<string> { Customers, Vehicles, Orders, Parts, Appointments };

    public static string? For(object entity) => entity switch
    {
        Customer => Customers,
        Vehicle => Vehicles,
        ServiceOrder or ServiceItem or PartItem => Orders,
        Part => Parts,
        Appointment => Appointments,
        _ => null
    };
}
