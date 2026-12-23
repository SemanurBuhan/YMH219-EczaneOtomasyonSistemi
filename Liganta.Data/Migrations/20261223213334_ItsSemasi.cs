using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Liganta.Data.Migrations
{
    public partial class ItsSemasi : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "its");

            migrationBuilder.CreateTable(
                name: "bildirimler",
                schema: "its",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    karekod_kutu_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tur = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    durum = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    gtin = table.Column<string>(type: "character varying(14)", maxLength: 14, nullable: false),
                    seri_no = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    parti_no = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    son_kullanma_tarihi = table.Column<DateOnly>(type: "date", nullable: false),
                    olusturma_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    son_deneme_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    deneme_sayisi = table.Column<int>(type: "integer", nullable: false),
                    son_hata = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bildirimler", x => x.id);
                    table.ForeignKey(
                        name: "fk_bildirimler_karekod_kutulari_karekod_kutu_id",
                        column: x => x.karekod_kutu_id,
                        principalSchema: "stok",
                        principalTable: "karekod_kutulari",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "karsilastirmalar",
                schema: "its",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    zaman = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    kutu_sayisi = table.Column<int>(type: "integer", nullable: false),
                    fark_sayisi = table.Column<int>(type: "integer", nullable: false),
                    otomatik = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_karsilastirmalar", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "simulator_kutulari",
                schema: "its",
                columns: table => new
                {
                    gtin = table.Column<string>(type: "character varying(14)", maxLength: 14, nullable: false),
                    seri_no = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    parti_no = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    son_kullanma_tarihi = table.Column<DateOnly>(type: "date", nullable: false),
                    durum = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_simulator_kutulari", x => new { x.gtin, x.seri_no });
                });

            migrationBuilder.CreateIndex(
                name: "ix_bildirimler_durum_olusturma_zamani",
                schema: "its",
                table: "bildirimler",
                columns: new[] { "durum", "olusturma_zamani" });

            migrationBuilder.CreateIndex(
                name: "ix_bildirimler_karekod_kutu_id",
                schema: "its",
                table: "bildirimler",
                column: "karekod_kutu_id");

            migrationBuilder.CreateIndex(
                name: "ix_karsilastirmalar_zaman",
                schema: "its",
                table: "karsilastirmalar",
                column: "zaman");

            migrationBuilder.Sql("""
                INSERT INTO its.simulator_kutulari (gtin, seri_no, parti_no, son_kullanma_tarihi, durum)
                SELECT gtin, seri_no, parti_no, son_kullanma_tarihi, CASE durum WHEN 'Satildi' THEN 'Satildi' WHEN 'ImhaEdildi' THEN 'Deaktif' ELSE 'Eczanede' END
                FROM stok.karekod_kutulari WHERE durum <> 'IadeEdildi';
                """);
        }
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "bildirimler",
                schema: "its");

            migrationBuilder.DropTable(
                name: "karsilastirmalar",
                schema: "its");

            migrationBuilder.DropTable(
                name: "simulator_kutulari",
                schema: "its");
        }
    }
}
