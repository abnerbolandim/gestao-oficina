using Oficina.Domain;
using Oficina.Domain.Parts;
using Oficina.Domain.ServiceOrders;

namespace Oficina.Domain.Tests;

public class ServiceOrderTests
{
    private static ServiceOrder NewOrder() => new(Guid.NewGuid(), "Barulho no motor");

    private static Part Oil(int stock = 5) => new("Óleo 5W30 1L", "oleo-5w30", 42.90m, stock);

    [Fact]
    public void Starts_open_and_walks_to_done()
    {
        var order = NewOrder();
        Assert.Equal(ServiceOrderStatus.Open, order.Status);

        order.AddService("Troca de óleo", 80m);
        order.Start();
        Assert.Equal(ServiceOrderStatus.InProgress, order.Status);
        Assert.NotNull(order.StartedAt);

        order.Complete();
        Assert.Equal(ServiceOrderStatus.Done, order.Status);
        Assert.NotNull(order.FinishedAt);
    }

    [Fact]
    public void Cannot_skip_steps()
    {
        var order = NewOrder();
        order.AddService("Revisão", 150m);

        Assert.Throws<DomainException>(order.Complete);

        order.Start();
        Assert.Throws<DomainException>(order.Start);
    }

    [Fact]
    public void Cannot_complete_an_empty_order()
    {
        var order = NewOrder();
        order.Start();

        var error = Assert.Throws<DomainException>(order.Complete);

        Assert.Equal("Adicione pelo menos um serviço ou peça antes de concluir.", error.Message);
    }

    [Fact]
    public void Adds_up_services_and_parts()
    {
        var order = NewOrder();

        order.AddService("Revisão", 150m);
        order.AddPart(Oil(), 2);

        Assert.Equal(235.80m, order.Total);
    }

    [Fact]
    public void Keeps_the_part_price_from_when_it_was_used()
    {
        var oil = Oil();
        var order = NewOrder();
        order.AddPart(oil, 1);

        oil.Update(oil.Name, 99m);

        Assert.Equal(42.90m, order.Total);
    }

    [Fact]
    public void Takes_parts_from_stock_and_gives_them_back_when_removed()
    {
        var oil = Oil(stock: 5);
        var order = NewOrder();

        var item = order.AddPart(oil, 4);
        Assert.Equal(1, oil.Stock);

        order.RemovePart(item.Id, oil);
        Assert.Equal(5, oil.Stock);
        Assert.Empty(order.Parts);
    }

    [Fact]
    public void Refuses_more_parts_than_in_stock()
    {
        var oil = Oil(stock: 1);
        var order = NewOrder();

        var error = Assert.Throws<DomainException>(() => order.AddPart(oil, 2));

        Assert.Equal("Estoque insuficiente de Óleo 5W30 1L: restam 1.", error.Message);
        Assert.Equal(1, oil.Stock);
        Assert.Empty(order.Parts);
    }

    [Fact]
    public void Cancelling_returns_every_part_to_stock()
    {
        var oil = Oil(stock: 5);
        var filter = new Part("Filtro de óleo", "FILTRO-01", 35.50m, 2);
        var order = NewOrder();
        order.AddPart(oil, 3);
        order.AddPart(filter, 2);

        order.Cancel([oil, filter]);

        Assert.Equal(ServiceOrderStatus.Cancelled, order.Status);
        Assert.Equal(5, oil.Stock);
        Assert.Equal(2, filter.Stock);
    }

    [Fact]
    public void Done_or_cancelled_orders_are_locked()
    {
        var done = NewOrder();
        done.AddService("Revisão", 150m);
        done.Start();
        done.Complete();

        var cancelled = NewOrder();
        cancelled.Cancel([]);

        foreach (var order in new[] { done, cancelled })
        {
            Assert.Throws<DomainException>(() => order.AddService("Extra", 10m));
            Assert.Throws<DomainException>(() => order.AddPart(Oil(), 1));
            Assert.Throws<DomainException>(() => order.Cancel([]));
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Quantity_must_be_positive(int quantity)
    {
        Assert.Throws<DomainException>(() => NewOrder().AddPart(Oil(), quantity));
    }

    [Fact]
    public void Prices_cannot_be_negative()
    {
        Assert.Throws<DomainException>(() => NewOrder().AddService("Revisão", -1m));
        Assert.Throws<DomainException>(() => new Part("Óleo", "OLEO", -5m, 1));
    }
}
