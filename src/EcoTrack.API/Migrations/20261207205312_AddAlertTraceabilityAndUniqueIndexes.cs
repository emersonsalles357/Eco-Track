using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EcoTrack.API.Migrations
{
    /// <inheritdoc />
    public partial class AddAlertTraceabilityAndUniqueIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AlertasAmbientais_PontoColetaId",
                table: "AlertasAmbientais");

            migrationBuilder.AddColumn<int>(
                name: "DepositoResiduoId",
                table: "AlertasAmbientais",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "UX_AlertasAmbientais_DepositoResiduoId",
                table: "AlertasAmbientais",
                column: "DepositoResiduoId",
                unique: true,
                filter: "[DepositoResiduoId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_AlertasAmbientais_Ponto_Capacidade_Ativo",
                table: "AlertasAmbientais",
                column: "PontoColetaId",
                unique: true,
                filter: "[Status] <> N'Resolvido' AND [TipoAlerta] IN (N'CapacidadeAlta', N'CapacidadeCritica')");

            migrationBuilder.AddForeignKey(
                name: "FK_AlertasAmbientais_DepositosResiduo_DepositoResiduoId",
                table: "AlertasAmbientais",
                column: "DepositoResiduoId",
                principalTable: "DepositosResiduo",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AlertasAmbientais_DepositosResiduo_DepositoResiduoId",
                table: "AlertasAmbientais");

            migrationBuilder.DropIndex(
                name: "UX_AlertasAmbientais_DepositoResiduoId",
                table: "AlertasAmbientais");

            migrationBuilder.DropIndex(
                name: "UX_AlertasAmbientais_Ponto_Capacidade_Ativo",
                table: "AlertasAmbientais");

            migrationBuilder.DropColumn(
                name: "DepositoResiduoId",
                table: "AlertasAmbientais");

            migrationBuilder.CreateIndex(
                name: "IX_AlertasAmbientais_PontoColetaId",
                table: "AlertasAmbientais",
                column: "PontoColetaId");
        }
    }
}
