using Oficina.Domain.Parts;
using Oficina.Domain.ServiceOrders;

namespace Oficina.Domain.Tests;

public class LimitTests
{
    private static Part Oil(int stock) => new("Óleo 5W30 1L", "oleo-5w30", 42.90m, stock);

    [Fact]
    public void A_huge_restock_is_refused_instead_of_overflowing()
    {
        var part = Oil(stock: 10);

        var error = Assert.Throws<DomainException>(() => part.Restock(int.MaxValue));

        Assert.Equal("Quantidade pode ser no máximo 10.000.", error.Message);
        Assert.Equal(10, part.Stock);
    }

    [Fact]
    public void Stock_cannot_go_past_the_ceiling()
    {
        var part = Oil(stock: Part.MaxStock - 5);

        Assert.Throws<DomainException>(() => part.Restock(6));
        Assert.Throws<DomainException>(() => Oil(stock: Part.MaxStock + 1));
        part.Restock(5);
        Assert.Equal(Part.MaxStock, part.Stock);
    }

    [Fact]
    public void An_order_takes_fifty_services_at_most()
    {
        var order = new ServiceOrder(Guid.NewGuid(), "Revisão completa");
        for (var i = 0; i < ServiceOrder.MaxItems; i++)
            order.AddService($"Serviço {i}", 10m);

        var error = Assert.Throws<DomainException>(() => order.AddService("Mais um", 10m));

        Assert.Equal("Uma OS pode ter no máximo 50 serviços.", error.Message);
    }

    [Fact]
    public void An_order_takes_fifty_parts_at_most()
    {
        var order = new ServiceOrder(Guid.NewGuid(), "Revisão completa");
        var part = Oil(stock: 1_000);
        for (var i = 0; i < ServiceOrder.MaxItems; i++)
            order.AddPart(part, 1);

        Assert.Throws<DomainException>(() => order.AddPart(part, 1));
        Assert.Equal(1_000 - ServiceOrder.MaxItems, part.Stock);
    }
}
