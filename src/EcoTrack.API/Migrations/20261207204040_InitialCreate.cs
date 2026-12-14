using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EcoTrack.API.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PontosColeta",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nome = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Endereco = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    CapacidadeMaximaKg = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    QuantidadeArmazenadaKg = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false, defaultValue: 0m),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    DataCadastroUtc = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PontosColeta", x => x.Id);
                    table.CheckConstraint("CK_PontosColeta_CapacidadeMaximaKg_Positiva", "[CapacidadeMaximaKg] > 0");
                    table.CheckConstraint("CK_PontosColeta_QuantidadeArmazenada_LimiteCapacidade", "[QuantidadeArmazenadaKg] <= [CapacidadeMaximaKg]");
                    table.CheckConstraint("CK_PontosColeta_QuantidadeArmazenadaKg_NaoNegativa", "[QuantidadeArmazenadaKg] >= 0");
                });

            migrationBuilder.CreateTable(
                name: "TiposResiduo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nome = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Categoria = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Reciclavel = table.Column<bool>(type: "bit", nullable: false),
                    Perigoso = table.Column<bool>(type: "bit", nullable: false),
                    OrientacaoDescarte = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TiposResiduo", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Usuarios",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nome = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    SenhaHash = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    PerfilAcesso = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Ativo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Usuarios", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AlertasAmbientais",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PontoColetaId = table.Column<int>(type: "int", nullable: false),
                    TipoAlerta = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Mensagem = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    NivelSeveridade = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    DataCriacaoUtc = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    DataResolucaoUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AlertasAmbientais", x => x.Id);
                    table.CheckConstraint("CK_AlertasAmbientais_DataResolucao_Coerente", "[DataResolucaoUtc] IS NULL OR [DataResolucaoUtc] >= [DataCriacaoUtc]");
                    table.ForeignKey(
                        name: "FK_AlertasAmbientais_PontosColeta_PontoColetaId",
                        column: x => x.PontoColetaId,
                        principalTable: "PontosColeta",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ColetasResiduo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PontoColetaId = table.Column<int>(type: "int", nullable: false),
                    TipoResiduoId = table.Column<int>(type: "int", nullable: false),
                    QuantidadeColetadaKg = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    DataHoraColetaUtc = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    DestinacaoFinal = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ResponsavelColeta = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Observacoes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ColetasResiduo", x => x.Id);
                    table.CheckConstraint("CK_ColetasResiduo_QuantidadeColetadaKg_Positiva", "[QuantidadeColetadaKg] > 0");
                    table.ForeignKey(
                        name: "FK_ColetasResiduo_PontosColeta_PontoColetaId",
                        column: x => x.PontoColetaId,
                        principalTable: "PontosColeta",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ColetasResiduo_TiposResiduo_TipoResiduoId",
                        column: x => x.TipoResiduoId,
                        principalTable: "TiposResiduo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DepositosResiduo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PontoColetaId = table.Column<int>(type: "int", nullable: false),
                    TipoResiduoId = table.Column<int>(type: "int", nullable: false),
                    QuantidadeKg = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    DataHoraDepositoUtc = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    Observacoes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DepositosResiduo", x => x.Id);
                    table.CheckConstraint("CK_DepositosResiduo_QuantidadeKg_Positiva", "[QuantidadeKg] > 0");
                    table.ForeignKey(
                        name: "FK_DepositosResiduo_PontosColeta_PontoColetaId",
                        column: x => x.PontoColetaId,
                        principalTable: "PontosColeta",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DepositosResiduo_TiposResiduo_TipoResiduoId",
                        column: x => x.TipoResiduoId,
                        principalTable: "TiposResiduo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AlertasAmbientais_PontoColetaId",
                table: "AlertasAmbientais",
                column: "PontoColetaId");

            migrationBuilder.CreateIndex(
                name: "IX_AlertasAmbientais_Status_Severidade_Data",
                table: "AlertasAmbientais",
                columns: new[] { "Status", "NivelSeveridade", "DataCriacaoUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ColetasResiduo_DataHoraColetaUtc",
                table: "ColetasResiduo",
                column: "DataHoraColetaUtc");

            migrationBuilder.CreateIndex(
                name: "IX_ColetasResiduo_Ponto_Tipo_Data",
                table: "ColetasResiduo",
                columns: new[] { "PontoColetaId", "TipoResiduoId", "DataHoraColetaUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ColetasResiduo_TipoResiduoId",
                table: "ColetasResiduo",
                column: "TipoResiduoId");

            migrationBuilder.CreateIndex(
                name: "IX_DepositosResiduo_DataHoraDepositoUtc",
                table: "DepositosResiduo",
                column: "DataHoraDepositoUtc");

            migrationBuilder.CreateIndex(
                name: "IX_DepositosResiduo_Ponto_Tipo_Data",
                table: "DepositosResiduo",
                columns: new[] { "PontoColetaId", "TipoResiduoId", "DataHoraDepositoUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_DepositosResiduo_TipoResiduoId",
                table: "DepositosResiduo",
                column: "TipoResiduoId");

            migrationBuilder.CreateIndex(
                name: "IX_PontosColeta_DataCadastroUtc",
                table: "PontosColeta",
                column: "DataCadastroUtc");

            migrationBuilder.CreateIndex(
                name: "IX_PontosColeta_Nome",
                table: "PontosColeta",
                column: "Nome",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PontosColeta_Status",
                table: "PontosColeta",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_TiposResiduo_Categoria",
                table: "TiposResiduo",
                column: "Categoria");

            migrationBuilder.CreateIndex(
                name: "IX_TiposResiduo_Nome",
                table: "TiposResiduo",
                column: "Nome",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TiposResiduo_Reciclavel_Perigoso",
                table: "TiposResiduo",
                columns: new[] { "Reciclavel", "Perigoso" });

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_Email",
                table: "Usuarios",
                column: "Email",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AlertasAmbientais");

            migrationBuilder.DropTable(
                name: "ColetasResiduo");

            migrationBuilder.DropTable(
                name: "DepositosResiduo");

            migrationBuilder.DropTable(
                name: "Usuarios");

            migrationBuilder.DropTable(
                name: "PontosColeta");

            migrationBuilder.DropTable(
                name: "TiposResiduo");
        }
    }
}
