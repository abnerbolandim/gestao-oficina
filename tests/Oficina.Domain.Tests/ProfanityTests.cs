using Oficina.Domain;
using Oficina.Domain.Customers;
using Oficina.Domain.Parts;
using Oficina.Domain.Vehicles;

namespace Oficina.Domain.Tests;

public class ProfanityTests
{
    [Theory]
    [InlineData("porra")]
    [InlineData("PÔRRA")]
    [InlineData("Seu Merda")]
    [InlineData("p0rr4")]
    [InlineData("porraaaaa")]
    [InlineData("p.o.r.r.a")]
    [InlineData("f d p")]
    [InlineData("FDP")]
    [InlineData("vsf mano")]
    [InlineData("pqp!")]
    [InlineData("tnc")]
    [InlineData("krl que carro")]
    [InlineData("idiotas")]
    [InlineData("Fuck")]
    public void Catches_swear_words_and_their_disguises(string text) =>
        Assert.True(Profanity.Contains(text));

    [Theory]
    [InlineData("José Pinto")]
    [InlineData("Paulo Rola Cunha")]
    [InlineData("Ana Cuiabá de Assis")]
    [InlineData("Curitiba")]
    [InlineData("Óleo 5W30 sintético")]
    [InlineData("Bucha da bandeja")]
    [InlineData("Cubo de roda")]
    [InlineData("Fiat Uno")]
    [InlineData("Troca do kit de embreagem")]
    [InlineData("Barulho ao frear em descida")]
    [InlineData("Peças A e B")]
    public void Leaves_real_names_and_car_words_alone(string text) =>
        Assert.False(Profanity.Contains(text));

    [Fact]
    public void A_customer_cannot_be_named_with_a_swear_word()
    {
        var error = Assert.Throws<DomainException>(() => new Customer("F.D.P", "529.982.247-25", "19998765432", null));

        Assert.Equal("Nome tem uma palavra que não pode ser usada aqui.", error.Message);
    }

    [Fact]
    public void The_email_is_checked_too() =>
        Assert.Throws<DomainException>(() => new Customer("Maria Souza", "529.982.247-25", "19998765432", "vsf@exemplo.com"));

    [Fact]
    public void Every_text_field_is_checked()
    {
        Assert.Throws<DomainException>(() => new Part("Merda de peça", "SKU-1", 10m, 1));
        Assert.Throws<DomainException>(() => new Vehicle(Guid.NewGuid(), "ABC1D23", "Fiat", "Porra", 2020));
    }
}
