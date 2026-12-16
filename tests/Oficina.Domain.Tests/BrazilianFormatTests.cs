using Oficina.Domain;

namespace Oficina.Domain.Tests;

public class BrazilianFormatTests
{
    [Theory]
    [InlineData("0", "R$ 0,00")]
    [InlineData("140", "R$ 140,00")]
    [InlineData("1234.5", "R$ 1.234,50")]
    [InlineData("1000000", "R$ 1.000.000,00")]
    public void Money_uses_the_brazilian_separators(string value, string expected) =>
        Assert.Equal(expected, BrazilianFormat.Money(decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture)));

    [Theory]
    [InlineData(500, "500")]
    [InlineData(1000, "1.000")]
    [InlineData(100000, "100.000")]
    public void Numbers_use_a_dot_for_thousands(int value, string expected) =>
        Assert.Equal(expected, BrazilianFormat.Number(value));
}
