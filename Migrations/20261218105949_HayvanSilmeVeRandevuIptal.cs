using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Vet_Clinic.Migrations
{
    /// <inheritdoc />
    public partial class HayvanSilmeVeRandevuIptal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Randevular_EvcilHayvanlar_EvcilHayvanId",
                table: "Randevular");

            migrationBuilder.AlterColumn<int>(
                name: "EvcilHayvanId",
                table: "Randevular",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AddColumn<string>(
                name: "SilinenHayvanAdi",
                table: "Randevular",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Randevular_EvcilHayvanlar_EvcilHayvanId",
                table: "Randevular",
                column: "EvcilHayvanId",
                principalTable: "EvcilHayvanlar",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Randevular_EvcilHayvanlar_EvcilHayvanId",
                table: "Randevular");

            migrationBuilder.DropColumn(
                name: "SilinenHayvanAdi",
                table: "Randevular");

            migrationBuilder.AlterColumn<int>(
                name: "EvcilHayvanId",
                table: "Randevular",
                type: "integer",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Randevular_EvcilHayvanlar_EvcilHayvanId",
                table: "Randevular",
                column: "EvcilHayvanId",
                principalTable: "EvcilHayvanlar",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
