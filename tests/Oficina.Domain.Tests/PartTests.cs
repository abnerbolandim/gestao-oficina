using Oficina.Domain;
using Oficina.Domain.Parts;

namespace Oficina.Domain.Tests;

public class PartTests
{
    [Theory]
    [InlineData("FO-100")]
    [InlineData("oleo-5w30-1l")]
    [InlineData("LAMP.H4")]
    public void Accepts_codes_made_of_letters_numbers_hyphens_and_dots(string sku) =>
        Assert.Equal(sku.ToUpperInvariant(), new Part("Peça", sku, 10m, 1).Sku);

    [Theory]
    [InlineData(@"\parts")]
    [InlineData("../etc/passwd")]
    [InlineData("FO 100")]
    [InlineData("-FO100")]
    [InlineData("<b>")]
    public void Refuses_codes_with_other_characters(string sku)
    {
        var error = Assert.Throws<DomainException>(() => new Part("Peça", sku, 10m, 1));

        Assert.Equal("Código aceita só letras, números, hífen e ponto.", error.Message);
    }
}
