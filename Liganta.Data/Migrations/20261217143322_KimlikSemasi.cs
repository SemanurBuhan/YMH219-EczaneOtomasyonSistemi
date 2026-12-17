using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Liganta.Data.Migrations
{
    public partial class KimlikSemasi : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "kimlik");

            migrationBuilder.CreateTable(
                name: "denetim_kayitlari",
                schema: "kimlik",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tarih = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    kullanici_id = table.Column<Guid>(type: "uuid", nullable: true),
                    kullanici_adi = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    islem = table.Column<int>(type: "integer", nullable: false),
                    aciklama = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_denetim_kayitlari", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "kullanicilar",
                schema: "kimlik",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    kullanici_adi = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ad_soyad = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    rol = table.Column<int>(type: "integer", nullable: false),
                    parola_ozeti = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    aktif = table.Column<bool>(type: "boolean", nullable: false),
                    olusturma_tarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    son_giris_tarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_kullanicilar", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_denetim_kayitlari_tarih",
                schema: "kimlik",
                table: "denetim_kayitlari",
                column: "tarih");

            migrationBuilder.CreateIndex(
                name: "ix_kullanicilar_kullanici_adi",
                schema: "kimlik",
                table: "kullanicilar",
                column: "kullanici_adi",
                unique: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "denetim_kayitlari",
                schema: "kimlik");

            migrationBuilder.DropTable(
                name: "kullanicilar",
                schema: "kimlik");
        }
    }
}
