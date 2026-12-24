using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Liganta.Data.Migrations
{
    public partial class KarekodListeleri : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "bozuk_karekodlar",
                schema: "its",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    urun_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sorun = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    durum = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    depo_adi = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    not = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    kayit_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    son_durum_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    kullanici_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bozuk_karekodlar", x => x.id);
                    table.ForeignKey(
                        name: "fk_bozuk_karekodlar_kullanicilar_kullanici_id",
                        column: x => x.kullanici_id,
                        principalSchema: "kimlik",
                        principalTable: "kullanicilar",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_bozuk_karekodlar_urunler_urun_id",
                        column: x => x.urun_id,
                        principalSchema: "katalog",
                        principalTable: "urunler",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "deaktivasyonlar",
                schema: "its",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    karekod_kutu_id = table.Column<Guid>(type: "uuid", nullable: false),
                    neden = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    aciklama = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    zaman = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    kullanici_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_deaktivasyonlar", x => x.id);
                    table.ForeignKey(
                        name: "fk_deaktivasyonlar_karekod_kutulari_karekod_kutu_id",
                        column: x => x.karekod_kutu_id,
                        principalSchema: "stok",
                        principalTable: "karekod_kutulari",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_deaktivasyonlar_kullanicilar_kullanici_id",
                        column: x => x.kullanici_id,
                        principalSchema: "kimlik",
                        principalTable: "kullanicilar",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_bozuk_karekodlar_kullanici_id",
                schema: "its",
                table: "bozuk_karekodlar",
                column: "kullanici_id");

            migrationBuilder.CreateIndex(
                name: "ix_bozuk_karekodlar_urun_id",
                schema: "its",
                table: "bozuk_karekodlar",
                column: "urun_id");

            migrationBuilder.CreateIndex(
                name: "ix_deaktivasyonlar_karekod_kutu_id",
                schema: "its",
                table: "deaktivasyonlar",
                column: "karekod_kutu_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_deaktivasyonlar_kullanici_id",
                schema: "its",
                table: "deaktivasyonlar",
                column: "kullanici_id");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "bozuk_karekodlar",
                schema: "its");

            migrationBuilder.DropTable(
                name: "deaktivasyonlar",
                schema: "its");
        }
    }
}
