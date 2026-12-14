using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EcoTrack.API.Migrations
{
    /// <inheritdoc />
    public partial class AddSecurityUserNormalizedEmailAndAlertConcurrency : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "SenhaHash",
                table: "Usuarios",
                type: "nvarchar(512)",
                maxLength: 512,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(255)",
                oldMaxLength: 255);

            migrationBuilder.AddColumn<string>(
                name: "EmailNormalizado",
                table: "Usuarios",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql(
                "UPDATE [Usuarios] SET [EmailNormalizado] = UPPER(LTRIM(RTRIM([Email]))) WHERE [EmailNormalizado] = N'';");

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "AlertasAmbientais",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_EmailNormalizado",
                table: "Usuarios",
                column: "EmailNormalizado",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Usuarios_EmailNormalizado",
                table: "Usuarios");

            migrationBuilder.DropColumn(
                name: "EmailNormalizado",
                table: "Usuarios");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "AlertasAmbientais");

            migrationBuilder.AlterColumn<string>(
                name: "SenhaHash",
                table: "Usuarios",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(512)",
                oldMaxLength: 512);
        }
    }
}
