using EcoTrack.API.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EcoTrack.API.Data.Configurations;

public class PontoColetaConfiguration : IEntityTypeConfiguration<PontoColeta>
{
    public void Configure(EntityTypeBuilder<PontoColeta> builder)
    {
        builder.ToTable("PontosColeta", t =>
        {
            t.HasCheckConstraint("CK_PontosColeta_CapacidadeMaximaKg_Positiva", "[CapacidadeMaximaKg] > 0");
            t.HasCheckConstraint("CK_PontosColeta_QuantidadeArmazenadaKg_NaoNegativa", "[QuantidadeArmazenadaKg] >= 0");
            t.HasCheckConstraint("CK_PontosColeta_QuantidadeArmazenada_LimiteCapacidade", "[QuantidadeArmazenadaKg] <= [CapacidadeMaximaKg]");
        });

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Nome)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(p => p.Endereco)
            .IsRequired()
            .HasMaxLength(300);

        builder.Property(p => p.CapacidadeMaximaKg)
            .HasPrecision(12, 2)
            .IsRequired();

        builder.Property(p => p.QuantidadeArmazenadaKg)
            .HasPrecision(12, 2)
            .HasDefaultValue(0m)
            .IsRequired();

        builder.Property(p => p.Status)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(p => p.DataCadastroUtc)
            .HasDefaultValueSql("GETUTCDATE()")
            .IsRequired();

        builder.Property(p => p.RowVersion)
            .IsRowVersion();

        builder.HasIndex(p => p.Nome)
            .IsUnique()
            .HasDatabaseName("IX_PontosColeta_Nome");

        builder.HasIndex(p => p.Status)
            .HasDatabaseName("IX_PontosColeta_Status");

        builder.HasIndex(p => p.DataCadastroUtc)
            .HasDatabaseName("IX_PontosColeta_DataCadastroUtc");
    }
}
