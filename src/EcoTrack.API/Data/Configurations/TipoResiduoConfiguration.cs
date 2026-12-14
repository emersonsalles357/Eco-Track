using EcoTrack.API.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EcoTrack.API.Data.Configurations;

public class TipoResiduoConfiguration : IEntityTypeConfiguration<TipoResiduo>
{
    public void Configure(EntityTypeBuilder<TipoResiduo> builder)
    {
        builder.ToTable("TiposResiduo");

        builder.HasKey(t => t.Id);

        builder.Property(t => t.Nome)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(t => t.Categoria)
            .IsRequired()
            .HasMaxLength(80);

        builder.Property(t => t.Reciclavel)
            .IsRequired();

        builder.Property(t => t.Perigoso)
            .IsRequired();

        builder.Property(t => t.OrientacaoDescarte)
            .IsRequired()
            .HasMaxLength(500);

        builder.HasIndex(t => t.Nome)
            .IsUnique()
            .HasDatabaseName("IX_TiposResiduo_Nome");

        builder.HasIndex(t => t.Categoria)
            .HasDatabaseName("IX_TiposResiduo_Categoria");

        builder.HasIndex(t => new { t.Reciclavel, t.Perigoso })
            .HasDatabaseName("IX_TiposResiduo_Reciclavel_Perigoso");
    }
}
