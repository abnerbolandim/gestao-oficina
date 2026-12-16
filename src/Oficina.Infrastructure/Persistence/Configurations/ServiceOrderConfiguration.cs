using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Oficina.Domain.Parts;
using Oficina.Domain.ServiceOrders;
using Oficina.Domain.Vehicles;

namespace Oficina.Infrastructure.Persistence.Configurations;

public class ServiceOrderConfiguration : IEntityTypeConfiguration<ServiceOrder>
{
    public void Configure(EntityTypeBuilder<ServiceOrder> builder)
    {
        builder.ToTable("service_orders");
        builder.HasKey(o => o.Id);
        builder.Property(o => o.Number).UseIdentityAlwaysColumn();
        builder.HasIndex(o => o.Number).IsUnique();
        builder.Property(o => o.Complaint).HasMaxLength(500).IsRequired();
        builder.Property(o => o.Status).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(o => o.Status);
        builder.Ignore(o => o.Total);
        builder.Property(o => o.Version).IsRowVersion();

        builder.HasOne<Vehicle>()
            .WithMany()
            .HasForeignKey(o => o.VehicleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(o => o.Services)
            .WithOne()
            .HasForeignKey(i => i.ServiceOrderId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(o => o.Parts)
            .WithOne()
            .HasForeignKey(i => i.ServiceOrderId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class ServiceItemConfiguration : IEntityTypeConfiguration<ServiceItem>
{
    public void Configure(EntityTypeBuilder<ServiceItem> builder)
    {
        builder.ToTable("service_items");
        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).ValueGeneratedNever();
        builder.Property(i => i.Description).HasMaxLength(200).IsRequired();
        builder.Property(i => i.Price).HasPrecision(10, 2);
    }
}

public class PartItemConfiguration : IEntityTypeConfiguration<PartItem>
{
    public void Configure(EntityTypeBuilder<PartItem> builder)
    {
        builder.ToTable("part_items");
        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).ValueGeneratedNever();
        builder.Property(i => i.PartName).HasMaxLength(120).IsRequired();
        builder.Property(i => i.UnitPrice).HasPrecision(10, 2);
        builder.Ignore(i => i.Subtotal);

        builder.HasOne<Part>()
            .WithMany()
            .HasForeignKey(i => i.PartId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
