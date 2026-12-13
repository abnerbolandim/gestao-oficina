namespace Oficina.Domain.Vehicles;

public class Vehicle : Entity
{
    public const int FirstYear = 1950;

    private Vehicle() { }

    public Vehicle(Guid customerId, string plate, string brand, string model, int year)
    {
        CustomerId = customerId;
        Plate = Vehicles.Plate.Normalize(plate);
        Update(brand, model, year);
    }

    public Guid CustomerId { get; private set; }
    public string Plate { get; private set; } = string.Empty;
    public string Brand { get; private set; } = string.Empty;
    public string Model { get; private set; } = string.Empty;
    public int Year { get; private set; }

    public void Update(string brand, string model, int year)
    {
        var latest = DateTime.UtcNow.Year + 1;
        if (year < FirstYear || year > latest)
            throw new DomainException($"Ano deve estar entre {FirstYear} e {latest}.");

        Brand = Guard.Required(brand, "Marca", 60);
        Model = Guard.Required(model, "Modelo", 60);
        Year = year;
    }
}
