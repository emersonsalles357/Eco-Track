using EcoTrack.API.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EcoTrack.API.Data.Configurations;

public class DepositoResiduoConfiguration : IEntityTypeConfiguration<DepositoResiduo>
{
    public void Configure(EntityTypeBuilder<DepositoResiduo> builder)
    {
        builder.ToTable("DepositosResiduo", t =>
        {
            t.HasCheckConstraint("CK_DepositosResiduo_QuantidadeKg_Positiva", "[QuantidadeKg] > 0");
        });

        builder.HasKey(d => d.Id);

        builder.Property(d => d.QuantidadeKg)
            .HasPrecision(12, 2)
            .IsRequired();

        builder.Property(d => d.DataHoraDepositoUtc)
            .HasDefaultValueSql("GETUTCDATE()")
            .IsRequired();

        builder.Property(d => d.Observacoes)
            .HasMaxLength(500);

        builder.HasOne(d => d.PontoColeta)
            .WithMany(p => p.Depositos)
            .HasForeignKey(d => d.PontoColetaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(d => d.TipoResiduo)
            .WithMany(tr => tr.Depositos)
            .HasForeignKey(d => d.TipoResiduoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(d => new { d.PontoColetaId, d.TipoResiduoId, d.DataHoraDepositoUtc })
            .HasDatabaseName("IX_DepositosResiduo_Ponto_Tipo_Data");

        builder.HasIndex(d => d.DataHoraDepositoUtc)
            .HasDatabaseName("IX_DepositosResiduo_DataHoraDepositoUtc");
    }
}
