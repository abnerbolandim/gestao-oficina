using Oficina.Domain;
using Oficina.Domain.Vehicles;

namespace Oficina.Domain.Tests;

public class VehicleTests
{
    [Theory]
    [InlineData("abc-1234", "ABC1234")]
    [InlineData("ABC1D23", "ABC1D23")]
    [InlineData(" bra 2e19 ", "BRA2E19")]
    public void Accepts_old_and_mercosul_plates(string plate, string expected)
    {
        var vehicle = new Vehicle(Guid.NewGuid(), plate, "Fiat", "Uno", 2012);

        Assert.Equal(expected, vehicle.Plate);
    }

    [Theory]
    [InlineData("AB12345")]
    [InlineData("ABCD123")]
    [InlineData("ABC12D3")]
    [InlineData("")]
    public void Rejects_invalid_plates(string plate)
    {
        Assert.Throws<DomainException>(() => new Vehicle(Guid.NewGuid(), plate, "Fiat", "Uno", 2012));
    }

    [Fact]
    public void Accepts_next_year_model_but_not_the_year_after()
    {
        var next = DateTime.UtcNow.Year + 1;

        var vehicle = new Vehicle(Guid.NewGuid(), "ABC1234", "VW", "Polo", next);
        Assert.Equal(next, vehicle.Year);

        Assert.Throws<DomainException>(() => vehicle.Update("VW", "Polo", next + 1));
        Assert.Throws<DomainException>(() => vehicle.Update("VW", "Polo", Vehicle.FirstYear - 1));
    }
}
