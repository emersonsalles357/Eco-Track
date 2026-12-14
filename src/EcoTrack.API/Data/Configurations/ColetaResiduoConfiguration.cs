using EcoTrack.API.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EcoTrack.API.Data.Configurations;

public class ColetaResiduoConfiguration : IEntityTypeConfiguration<ColetaResiduo>
{
    public void Configure(EntityTypeBuilder<ColetaResiduo> builder)
    {
        builder.ToTable("ColetasResiduo", t =>
        {
            t.HasCheckConstraint("CK_ColetasResiduo_QuantidadeColetadaKg_Positiva", "[QuantidadeColetadaKg] > 0");
        });

        builder.HasKey(c => c.Id);

        builder.Property(c => c.QuantidadeColetadaKg)
            .HasPrecision(12, 2)
            .IsRequired();

        builder.Property(c => c.DataHoraColetaUtc)
            .HasDefaultValueSql("GETUTCDATE()")
            .IsRequired();

        builder.Property(c => c.DestinacaoFinal)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(c => c.ResponsavelColeta)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(c => c.Observacoes)
            .HasMaxLength(500);

        builder.HasOne(c => c.PontoColeta)
            .WithMany(p => p.Coletas)
            .HasForeignKey(c => c.PontoColetaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.TipoResiduo)
            .WithMany(tr => tr.Coletas)
            .HasForeignKey(c => c.TipoResiduoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(c => new { c.PontoColetaId, c.TipoResiduoId, c.DataHoraColetaUtc })
            .HasDatabaseName("IX_ColetasResiduo_Ponto_Tipo_Data");

        builder.HasIndex(c => c.DataHoraColetaUtc)
            .HasDatabaseName("IX_ColetasResiduo_DataHoraColetaUtc");
    }
}
