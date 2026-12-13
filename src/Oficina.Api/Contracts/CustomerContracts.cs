using Oficina.Domain.Customers;

namespace Oficina.Api.Contracts;

public record CreateCustomerRequest(string Name, string Cpf, string Phone, string? Email);

public record UpdateCustomerRequest(string Name, string Phone, string? Email);

public record CustomerResponse(Guid Id, string Name, string Cpf, string Phone, string? Email, DateTime CreatedAt)
{
    public static CustomerResponse From(Customer customer) =>
        new(customer.Id, customer.Name, customer.Cpf, customer.Phone, customer.Email, customer.CreatedAt);
}
