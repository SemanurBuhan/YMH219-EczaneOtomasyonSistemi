using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Liganta.Data.Migrations
{
    public partial class SatisSemasi : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "satis");

            migrationBuilder.CreateTable(
                name: "satislar",
                schema: "satis",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    satis_no = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    tarih = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    kullanici_id = table.Column<Guid>(type: "uuid", nullable: false),
                    hasta_id = table.Column<Guid>(type: "uuid", nullable: true),
                    recete_id = table.Column<Guid>(type: "uuid", nullable: true),
                    toplam = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    cevrimdisi_olusturuldu = table.Column<bool>(type: "boolean", nullable: false),
                    durum = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    kapanis_tarihi = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    son_islem_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_satislar", x => x.id);
                    table.CheckConstraint("ck_satislar_kapanis_durumu", "(durum = 'Acik') = (kapanis_tarihi IS NULL)");
                    table.CheckConstraint("ck_satislar_toplam_negatif_degil", "toplam >= 0");
                    table.ForeignKey(
                        name: "fk_satislar_kullanicilar_kullanici_id",
                        column: x => x.kullanici_id,
                        principalSchema: "kimlik",
                        principalTable: "kullanicilar",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "odemeler",
                schema: "satis",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    satis_id = table.Column<Guid>(type: "uuid", nullable: false),
                    odeme_tipi = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    tutar = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    tarih = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    pos_onay_kodu = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_odemeler", x => x.id);
                    table.CheckConstraint("ck_odemeler_kart_onay_kodu", "odeme_tipi <> 'Kart' OR pos_onay_kodu IS NOT NULL");
                    table.CheckConstraint("ck_odemeler_tutar_pozitif", "tutar > 0");
                    table.ForeignKey(
                        name: "fk_odemeler_satislar_satis_id",
                        column: x => x.satis_id,
                        principalSchema: "satis",
                        principalTable: "satislar",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "satis_kalemleri",
                schema: "satis",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    satis_id = table.Column<Guid>(type: "uuid", nullable: false),
                    urun_id = table.Column<Guid>(type: "uuid", nullable: false),
                    urun_adi = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    karekod_kutu_id = table.Column<Guid>(type: "uuid", nullable: true),
                    miktar = table.Column<int>(type: "integer", nullable: false),
                    birim_fiyat = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    kdv_orani = table.Column<int>(type: "integer", nullable: false),
                    katilim_payi = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    kutu_ayrildi = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_satis_kalemleri", x => x.id);
                    table.CheckConstraint("ck_satis_kalemleri_ayrilan_kutu_karekodlu", "NOT kutu_ayrildi OR karekod_kutu_id IS NOT NULL");
                    table.CheckConstraint("ck_satis_kalemleri_birim_fiyat_negatif_degil", "birim_fiyat >= 0");
                    table.CheckConstraint("ck_satis_kalemleri_karekodlu_miktar_bir", "karekod_kutu_id IS NULL OR miktar = 1");
                    table.CheckConstraint("ck_satis_kalemleri_katilim_payi_negatif_degil", "katilim_payi >= 0");
                    table.CheckConstraint("ck_satis_kalemleri_kdv_orani_aralikta", "kdv_orani BETWEEN 0 AND 100");
                    table.CheckConstraint("ck_satis_kalemleri_miktar_pozitif", "miktar > 0");
                    table.ForeignKey(
                        name: "fk_satis_kalemleri_karekod_kutulari_karekod_kutu_id",
                        column: x => x.karekod_kutu_id,
                        principalSchema: "stok",
                        principalTable: "karekod_kutulari",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_satis_kalemleri_satislar_satis_id",
                        column: x => x.satis_id,
                        principalSchema: "satis",
                        principalTable: "satislar",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_satis_kalemleri_urunler_urun_id",
                        column: x => x.urun_id,
                        principalSchema: "katalog",
                        principalTable: "urunler",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_odemeler_odeme_tipi_tarih",
                schema: "satis",
                table: "odemeler",
                columns: new[] { "odeme_tipi", "tarih" });

            migrationBuilder.CreateIndex(
                name: "ix_odemeler_satis_id",
                schema: "satis",
                table: "odemeler",
                column: "satis_id");

            migrationBuilder.CreateIndex(
                name: "ix_satis_kalemleri_karekod_kutu_id",
                schema: "satis",
                table: "satis_kalemleri",
                column: "karekod_kutu_id");

            migrationBuilder.CreateIndex(
                name: "ix_satis_kalemleri_satis_id",
                schema: "satis",
                table: "satis_kalemleri",
                column: "satis_id");

            migrationBuilder.CreateIndex(
                name: "ix_satis_kalemleri_urun_id",
                schema: "satis",
                table: "satis_kalemleri",
                column: "urun_id");

            migrationBuilder.CreateIndex(
                name: "ux_satis_kalemleri_kutuyu_tutan_kalem",
                schema: "satis",
                table: "satis_kalemleri",
                column: "karekod_kutu_id",
                unique: true,
                filter: "kutu_ayrildi");

            migrationBuilder.CreateIndex(
                name: "ix_satislar_acik_kullanici_id_son_islem_zamani",
                schema: "satis",
                table: "satislar",
                columns: new[] { "kullanici_id", "son_islem_zamani" },
                filter: "durum = 'Acik'");

            migrationBuilder.CreateIndex(
                name: "ix_satislar_hasta_id",
                schema: "satis",
                table: "satislar",
                column: "hasta_id");

            migrationBuilder.CreateIndex(
                name: "ix_satislar_kullanici_id_tarih",
                schema: "satis",
                table: "satislar",
                columns: new[] { "kullanici_id", "tarih" });

            migrationBuilder.CreateIndex(
                name: "ix_satislar_recete_id",
                schema: "satis",
                table: "satislar",
                column: "recete_id");

            migrationBuilder.CreateIndex(
                name: "ix_satislar_satis_no",
                schema: "satis",
                table: "satislar",
                column: "satis_no",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_satislar_tarih",
                schema: "satis",
                table: "satislar",
                column: "tarih");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "odemeler",
                schema: "satis");

            migrationBuilder.DropTable(
                name: "satis_kalemleri",
                schema: "satis");

            migrationBuilder.DropTable(
                name: "satislar",
                schema: "satis");
        }
    }
}
