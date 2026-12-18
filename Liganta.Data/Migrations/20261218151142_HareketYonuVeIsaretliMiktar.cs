using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Liganta.Data.Migrations
{
    public partial class HareketYonuVeIsaretliMiktar : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE stok.hareketler SET tur = CASE WHEN tur = 'SayimFarki' AND miktar < 0 THEN 'SayimEksigi' WHEN tur = 'SayimFarki' THEN 'SayimFazlasi' WHEN tur = 'Giris' THEN 'MalKabul' WHEN tur = 'Iade' THEN 'IadeAlma' WHEN tur IN ('Fire', 'MiadImha') THEN 'Imha' ELSE tur END, miktar = abs(miktar);");

            migrationBuilder.AddCheckConstraint(
                name: "ck_hareketler_miktar_pozitif",
                schema: "stok",
                table: "hareketler",
                sql: "miktar > 0");

            migrationBuilder.AddColumn<int>(
                name: "isaretli_miktar",
                schema: "stok",
                table: "hareketler",
                type: "integer",
                nullable: false,
                computedColumnSql: "CASE WHEN tur IN ('MalKabul', 'IadeAlma', 'SayimFazlasi', 'TakasGirisi') THEN miktar ELSE -miktar END",
                stored: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "isaretli_miktar",
                schema: "stok",
                table: "hareketler");

            migrationBuilder.DropCheckConstraint(
                name: "ck_hareketler_miktar_pozitif",
                schema: "stok",
                table: "hareketler");

            migrationBuilder.Sql("UPDATE stok.hareketler SET miktar = CASE WHEN tur IN ('MalKabul', 'IadeAlma', 'SayimFazlasi', 'TakasGirisi') THEN miktar ELSE -miktar END, tur = CASE WHEN tur = 'MalKabul' THEN 'Giris' WHEN tur = 'IadeAlma' THEN 'Iade' WHEN tur IN ('SayimFazlasi', 'SayimEksigi') THEN 'SayimFarki' WHEN tur = 'Imha' THEN 'Fire' ELSE tur END;");
        }
    }
}
