using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Liganta.Data.Migrations
{
    public partial class ParaSutunlariVeEksiKontrolu : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<decimal>(
                name: "satis_fiyati",
                schema: "katalog",
                table: "urunler",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(12,2)",
                oldPrecision: 12,
                oldScale: 2);

            migrationBuilder.AlterColumn<decimal>(
                name: "alis_fiyati",
                schema: "stok",
                table: "partiler",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(12,2)",
                oldPrecision: 12,
                oldScale: 2);

            migrationBuilder.AddCheckConstraint(
                name: "ck_urunler_kritik_stok_seviyesi_negatif_degil",
                schema: "katalog",
                table: "urunler",
                sql: "kritik_stok_seviyesi >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_urunler_satis_fiyati_negatif_degil",
                schema: "katalog",
                table: "urunler",
                sql: "satis_fiyati >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_partiler_alis_fiyati_negatif_degil",
                schema: "stok",
                table: "partiler",
                sql: "alis_fiyati >= 0");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_urunler_kritik_stok_seviyesi_negatif_degil",
                schema: "katalog",
                table: "urunler");

            migrationBuilder.DropCheckConstraint(
                name: "ck_urunler_satis_fiyati_negatif_degil",
                schema: "katalog",
                table: "urunler");

            migrationBuilder.DropCheckConstraint(
                name: "ck_partiler_alis_fiyati_negatif_degil",
                schema: "stok",
                table: "partiler");

            migrationBuilder.AlterColumn<decimal>(
                name: "satis_fiyati",
                schema: "katalog",
                table: "urunler",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2);

            migrationBuilder.AlterColumn<decimal>(
                name: "alis_fiyati",
                schema: "stok",
                table: "partiler",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2);
        }
    }
}
