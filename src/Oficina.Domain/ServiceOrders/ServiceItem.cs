namespace Oficina.Domain.ServiceOrders;

public class ServiceItem : Entity
{
    private ServiceItem() { }

    internal ServiceItem(Guid serviceOrderId, string description, decimal price)
    {
        ServiceOrderId = serviceOrderId;
        Description = Guard.Required(description, "Descrição", 200);
        Price = Guard.Money(price, "Valor");
    }

    public Guid ServiceOrderId { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public decimal Price { get; private set; }
}
