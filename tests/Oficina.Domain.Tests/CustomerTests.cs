using Oficina.Domain;
using Oficina.Domain.Customers;

namespace Oficina.Domain.Tests;

public class CustomerTests
{
    [Theory]
    [InlineData("529.982.247-25")]
    [InlineData("52998224725")]
    [InlineData("111.444.777-35")]
    public void Accepts_valid_cpf_and_keeps_only_digits(string cpf)
    {
        var customer = new Customer("Maria Souza", cpf, "19998765432", null);

        Assert.Equal(11, customer.Cpf.Length);
        Assert.All(customer.Cpf, c => Assert.True(char.IsDigit(c)));
    }

    [Theory]
    [InlineData("123.456.789-00")]
    [InlineData("111.111.111-11")]
    [InlineData("5299822472")]
    [InlineData("")]
    public void Rejects_invalid_cpf(string cpf)
    {
        var error = Assert.Throws<DomainException>(() => new Customer("Maria", cpf, "19998765432", null));

        Assert.Equal("CPF inválido.", error.Message);
    }

    [Theory]
    [InlineData("(19) 99876-5432", "19998765432")]
    [InlineData("19 3333-4444", "1933334444")]
    public void Stores_phone_as_digits(string phone, string expected)
    {
        var customer = new Customer("Maria", "52998224725", phone, null);

        Assert.Equal(expected, customer.Phone);
    }

    [Theory]
    [InlineData("99876-5432")]
    [InlineData("119998765432")]
    public void Rejects_phone_without_area_code_or_too_long(string phone)
    {
        Assert.Throws<DomainException>(() => new Customer("Maria", "52998224725", phone, null));
    }

    [Fact]
    public void Lowercases_email_and_allows_it_to_be_empty()
    {
        var customer = new Customer("Maria", "52998224725", "19998765432", "  Maria@Email.COM ");
        Assert.Equal("maria@email.com", customer.Email);

        customer.Update("Maria", "19998765432", "   ");
        Assert.Null(customer.Email);
    }

    [Theory]
    [InlineData("maria@")]
    [InlineData("Maria <maria@email.com>")]
    public void Rejects_invalid_email(string email)
    {
        var error = Assert.Throws<DomainException>(() => new Customer("Maria", "52998224725", "19998765432", email));

        Assert.Equal("E-mail inválido.", error.Message);
    }

    [Fact]
    public void Requires_a_name()
    {
        var error = Assert.Throws<DomainException>(() => new Customer("   ", "52998224725", "19998765432", null));

        Assert.Equal("Nome é obrigatório.", error.Message);
    }
}
