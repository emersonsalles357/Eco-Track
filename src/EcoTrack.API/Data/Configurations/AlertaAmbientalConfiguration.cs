using EcoTrack.API.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EcoTrack.API.Data.Configurations;

public class AlertaAmbientalConfiguration : IEntityTypeConfiguration<AlertaAmbiental>
{
    public void Configure(EntityTypeBuilder<AlertaAmbiental> builder)
    {
        builder.ToTable("AlertasAmbientais", t =>
        {
            t.HasCheckConstraint(
                "CK_AlertasAmbientais_DataResolucao_Coerente",
                "[DataResolucaoUtc] IS NULL OR [DataResolucaoUtc] >= [DataCriacaoUtc]");
        });

        builder.HasKey(a => a.Id);

        builder.Property(a => a.TipoAlerta)
            .IsRequired()
            .HasMaxLength(80);

        builder.Property(a => a.Mensagem)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(a => a.NivelSeveridade)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(a => a.Status)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(a => a.DataCriacaoUtc)
            .HasDefaultValueSql("GETUTCDATE()")
            .IsRequired();

        builder.Property(a => a.RowVersion)
            .IsRowVersion();

        builder.HasOne(a => a.PontoColeta)
            .WithMany(p => p.Alertas)
            .HasForeignKey(a => a.PontoColetaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.DepositoResiduo)
            .WithMany()
            .HasForeignKey(a => a.DepositoResiduoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(a => new { a.Status, a.NivelSeveridade, a.DataCriacaoUtc })
            .HasDatabaseName("IX_AlertasAmbientais_Status_Severidade_Data");

        builder.HasIndex(a => a.PontoColetaId)
            .HasDatabaseName("IX_AlertasAmbientais_PontoColetaId");

        builder.HasIndex(a => a.PontoColetaId)
            .IsUnique()
            .HasDatabaseName("UX_AlertasAmbientais_Ponto_Capacidade_Ativo")
            .HasFilter("[Status] <> N'Resolvido' AND [TipoAlerta] IN (N'CapacidadeAlta', N'CapacidadeCritica')");

        builder.HasIndex(a => a.DepositoResiduoId)
            .IsUnique()
            .HasDatabaseName("UX_AlertasAmbientais_DepositoResiduoId")
            .HasFilter("[DepositoResiduoId] IS NOT NULL");
    }
}
