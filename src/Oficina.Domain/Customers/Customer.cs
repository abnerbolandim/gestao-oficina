using System.Net.Mail;

namespace Oficina.Domain.Customers;

public class Customer : Entity
{
    private Customer() { }

    public Customer(string name, string cpf, string phone, string? email)
    {
        Cpf = Customers.Cpf.Normalize(cpf);
        Update(name, phone, email);
    }

    public string Name { get; private set; } = string.Empty;
    public string Cpf { get; private set; } = string.Empty;
    public string Phone { get; private set; } = string.Empty;
    public string? Email { get; private set; }

    public void Update(string name, string phone, string? email)
    {
        Name = Guard.Required(name, "Nome", 120);
        Phone = NormalizePhone(phone);
        Email = NormalizeEmail(email);
    }

    private static string NormalizePhone(string? phone)
    {
        var digits = Guard.Digits(phone);
        if (digits.Length is not (10 or 11))
            throw new DomainException("Telefone deve ter DDD e 8 ou 9 dígitos.");
        return digits;
    }

    private static string? NormalizeEmail(string? email)
    {
        var text = email?.Trim();
        if (string.IsNullOrEmpty(text))
            return null;
        if (text.Length > 160 || !MailAddress.TryCreate(text, out var address) || address.Address != text)
            throw new DomainException("E-mail inválido.");
        Guard.Printable(text, "E-mail");
        Guard.Polite(text, "E-mail");
        return text.ToLowerInvariant();
    }
}
