namespace Oficina.Domain.ServiceOrders;

public static class OrderLog
{
    public const string Opened = "Abriu a OS";
    public const string OpenedFromBooking = "Abriu a OS quando o carro agendado chegou";
    public const string Started = "Começou o serviço";
    public const string Cancelled = "Cancelou a OS";

    public static string ServiceAdded(ServiceItem item) => $"Lançou o serviço \"{item.Description}\" ({Money(item.Price)})";

    public static string ServiceRemoved(ServiceItem item) => $"Tirou o serviço \"{item.Description}\"";

    public static string PartUsed(PartItem item) => $"Usou {item.Quantity}× {item.PartName}";

    public static string PartReturned(PartItem item) => $"Devolveu {item.Quantity}× {item.PartName} ao estoque";

    public static string Completed(ServiceOrder order) => $"Concluiu a OS ({Money(order.Total)})";

    private static string Money(decimal value) => BrazilianFormat.Money(value);
}
