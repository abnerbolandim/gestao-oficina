using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Oficina.Domain.Customers;

namespace Oficina.Infrastructure.Persistence.Configurations;

public class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("customers");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Name).HasMaxLength(120).IsRequired();
        builder.Property(c => c.Cpf).HasMaxLength(11).IsFixedLength().IsRequired();
        builder.Property(c => c.Phone).HasMaxLength(11).IsRequired();
        builder.Property(c => c.Email).HasMaxLength(160);
        builder.HasIndex(c => c.Cpf).IsUnique();
        builder.HasIndex(c => c.Name);
    }
}
