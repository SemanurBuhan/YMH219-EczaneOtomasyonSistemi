using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Liganta.Data.Migrations
{
    public partial class UrunVeStok : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "stok");

            migrationBuilder.EnsureSchema(
                name: "katalog");

            migrationBuilder.CreateTable(
                name: "urunler",
                schema: "katalog",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    ad = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    barkod = table.Column<string>(type: "character varying(14)", maxLength: 14, nullable: false),
                    satis_fiyati = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    kdv_orani = table.Column<int>(type: "integer", nullable: false),
                    kritik_stok_seviyesi = table.Column<int>(type: "integer", nullable: false),
                    aktif = table.Column<bool>(type: "boolean", nullable: false),
                    tur = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    etken_madde = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    atc_kodu = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: true),
                    recete_turu = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    receteli = table.Column<bool>(type: "boolean", nullable: true),
                    kategori = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    marka = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_urunler", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "partiler",
                schema: "stok",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    urun_id = table.Column<Guid>(type: "uuid", nullable: false),
                    parti_no = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    son_kullanma_tarihi = table.Column<DateOnly>(type: "date", nullable: false),
                    miktar = table.Column<int>(type: "integer", nullable: false),
                    alis_fiyati = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    giris_tarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_partiler", x => x.id);
                    table.CheckConstraint("ck_partiler_miktar_negatif_degil", "miktar >= 0");
                    table.ForeignKey(
                        name: "fk_partiler_urunler_urun_id",
                        column: x => x.urun_id,
                        principalSchema: "katalog",
                        principalTable: "urunler",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "hareketler",
                schema: "stok",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    urun_id = table.Column<Guid>(type: "uuid", nullable: false),
                    stok_partisi_id = table.Column<Guid>(type: "uuid", nullable: true),
                    tur = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    miktar = table.Column<int>(type: "integer", nullable: false),
                    tarih = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    aciklama = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_hareketler", x => x.id);
                    table.ForeignKey(
                        name: "fk_hareketler_stok_partileri_stok_partisi_id",
                        column: x => x.stok_partisi_id,
                        principalSchema: "stok",
                        principalTable: "partiler",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_hareketler_urunler_urun_id",
                        column: x => x.urun_id,
                        principalSchema: "katalog",
                        principalTable: "urunler",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "karekod_kutulari",
                schema: "stok",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    gtin = table.Column<string>(type: "character varying(14)", maxLength: 14, nullable: false),
                    seri_no = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    parti_no = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    son_kullanma_tarihi = table.Column<DateOnly>(type: "date", nullable: false),
                    stok_partisi_id = table.Column<Guid>(type: "uuid", nullable: false),
                    durum = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    son_durum_tarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_karekod_kutulari", x => x.id);
                    table.ForeignKey(
                        name: "fk_karekod_kutulari_stok_partileri_stok_partisi_id",
                        column: x => x.stok_partisi_id,
                        principalSchema: "stok",
                        principalTable: "partiler",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_hareketler_stok_partisi_id",
                schema: "stok",
                table: "hareketler",
                column: "stok_partisi_id");

            migrationBuilder.CreateIndex(
                name: "ix_hareketler_urun_id_tarih",
                schema: "stok",
                table: "hareketler",
                columns: new[] { "urun_id", "tarih" });

            migrationBuilder.CreateIndex(
                name: "ix_karekod_kutulari_gtin_seri_no",
                schema: "stok",
                table: "karekod_kutulari",
                columns: new[] { "gtin", "seri_no" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_karekod_kutulari_stok_partisi_id",
                schema: "stok",
                table: "karekod_kutulari",
                column: "stok_partisi_id");

            migrationBuilder.CreateIndex(
                name: "ix_partiler_son_kullanma_tarihi",
                schema: "stok",
                table: "partiler",
                column: "son_kullanma_tarihi");

            migrationBuilder.CreateIndex(
                name: "ix_partiler_urun_id_parti_no_son_kullanma_tarihi",
                schema: "stok",
                table: "partiler",
                columns: new[] { "urun_id", "parti_no", "son_kullanma_tarihi" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_urunler_ad",
                schema: "katalog",
                table: "urunler",
                column: "ad");

            migrationBuilder.CreateIndex(
                name: "ix_urunler_barkod",
                schema: "katalog",
                table: "urunler",
                column: "barkod",
                unique: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "hareketler",
                schema: "stok");

            migrationBuilder.DropTable(
                name: "karekod_kutulari",
                schema: "stok");

            migrationBuilder.DropTable(
                name: "partiler",
                schema: "stok");

            migrationBuilder.DropTable(
                name: "urunler",
                schema: "katalog");
        }
    }
}
