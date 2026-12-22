using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaudeFacil.Domain.Entities;

namespace SaudeFacil.Infrastructure.Mappings;

public class PedidoFarmaciaMapping : IEntityTypeConfiguration<PedidoFarmacia>
{
    public void Configure(EntityTypeBuilder<PedidoFarmacia> builder)
    {
        builder.ToTable("PedidoFarmacia");
        builder.HasKey(p => new { p.PedidoId, p.FarmaciaId });
        builder.Property(p => p.Status).IsRequired().HasColumnType("varchar(20)");
        builder.HasOne(p => p.Farmacia).WithMany().HasForeignKey(p => p.FarmaciaId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
