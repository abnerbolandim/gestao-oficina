using System.Text.RegularExpressions;

namespace Oficina.Domain.Parts;

public partial class Part : Entity
{
    public const int MaxStock = 100_000;

    private Part() { }

    public Part(string name, string sku, decimal price, int stock)
    {
        Sku = Guard.Required(sku, "Código", 30).ToUpperInvariant();
        if (!SkuFormat().IsMatch(Sku))
            throw new DomainException("Código aceita só letras, números, hífen e ponto.");
        Update(name, price);
        if (stock < 0)
            throw new DomainException("Estoque não pode ser negativo.");
        if (stock > MaxStock)
            throw new DomainException(TooMuchStock);
        Stock = stock;
    }

    public string Name { get; private set; } = string.Empty;
    public string Sku { get; private set; } = string.Empty;
    public decimal Price { get; private set; }
    public int Stock { get; private set; }
    public uint Version { get; private set; }

    public void Update(string name, decimal price)
    {
        Name = Guard.Required(name, "Nome", 120);
        Price = Guard.Money(price, "Preço");
    }

    public void Restock(int quantity)
    {
        Guard.Quantity(quantity);
        if (Stock + quantity > MaxStock)
            throw new DomainException(TooMuchStock);
        Stock += quantity;
    }

    public void Take(int quantity)
    {
        Guard.Quantity(quantity);
        if (quantity > Stock)
            throw new DomainException($"Estoque insuficiente de {Name}: restam {Stock}.");
        Stock -= quantity;
    }

    public void Return(int quantity) => Stock += Guard.Quantity(quantity);

    private const string TooMuchStock = "O estoque pode ter no máximo 100.000 unidades.";

    [GeneratedRegex("^[A-Z0-9][A-Z0-9._-]*$")]
    private static partial Regex SkuFormat();
}
