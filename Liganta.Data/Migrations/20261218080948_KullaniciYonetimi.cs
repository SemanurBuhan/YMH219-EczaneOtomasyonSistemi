using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Liganta.Data.Migrations
{
    public partial class KullaniciYonetimi : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "hatali_giris_sayisi",
                schema: "kimlik",
                table: "kullanicilar",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "kilit_bitis_zamani",
                schema: "kimlik",
                table: "kullanicilar",
                type: "timestamp without time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "eczane",
                schema: "kimlik",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    ad = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    il = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ilce = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    olusturma_tarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_eczane", x => x.id);
                });
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "eczane",
                schema: "kimlik");

            migrationBuilder.DropColumn(
                name: "hatali_giris_sayisi",
                schema: "kimlik",
                table: "kullanicilar");

            migrationBuilder.DropColumn(
                name: "kilit_bitis_zamani",
                schema: "kimlik",
                table: "kullanicilar");
        }
    }
}
