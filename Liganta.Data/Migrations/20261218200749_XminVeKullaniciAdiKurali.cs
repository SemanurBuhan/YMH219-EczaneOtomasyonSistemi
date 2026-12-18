using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Liganta.Data.Migrations
{
    public partial class XminVeKullaniciAdiKurali : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<uint>(
                name: "xmin",
                schema: "katalog",
                table: "urunler",
                type: "xid",
                rowVersion: true,
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.AddColumn<uint>(
                name: "xmin",
                schema: "stok",
                table: "partiler",
                type: "xid",
                rowVersion: true,
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.AddColumn<uint>(
                name: "xmin",
                schema: "kimlik",
                table: "kullanicilar",
                type: "xid",
                rowVersion: true,
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.AddCheckConstraint(
                name: "ck_kullanicilar_kullanici_adi_kucuk_harf",
                schema: "kimlik",
                table: "kullanicilar",
                sql: "kullanici_adi ~ '^[a-z0-9]+(\\.[a-z0-9]+)*$'");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_kullanicilar_kullanici_adi_kucuk_harf",
                schema: "kimlik",
                table: "kullanicilar");

            migrationBuilder.DropColumn(
                name: "xmin",
                schema: "katalog",
                table: "urunler");

            migrationBuilder.DropColumn(
                name: "xmin",
                schema: "stok",
                table: "partiler");

            migrationBuilder.DropColumn(
                name: "xmin",
                schema: "kimlik",
                table: "kullanicilar");
        }
    }
}
