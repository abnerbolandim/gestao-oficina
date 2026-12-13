using Oficina.Domain.Parts;

namespace Oficina.Domain.ServiceOrders;

public class PartItem : Entity
{
    private PartItem() { }

    internal PartItem(Guid serviceOrderId, Part part, int quantity)
    {
        ServiceOrderId = serviceOrderId;
        PartId = part.Id;
        PartName = part.Name;
        Quantity = quantity;
        UnitPrice = part.Price;
    }

    public Guid ServiceOrderId { get; private set; }
    public Guid PartId { get; private set; }
    public string PartName { get; private set; } = string.Empty;
    public int Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal Subtotal => Quantity * UnitPrice;
}
