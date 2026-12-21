using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Liganta.Data.Migrations
{
    public partial class ReceteSemasi : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "recete");

            migrationBuilder.CreateTable(
                name: "giden_mesajlar",
                schema: "mesaj",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tur = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ilgili_kayit_id = table.Column<Guid>(type: "uuid", nullable: false),
                    icerik = table.Column<string>(type: "jsonb", nullable: false),
                    durum = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    olusturma_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    deneme_sayisi = table.Column<int>(type: "integer", nullable: false),
                    son_deneme_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    siradaki_deneme_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    son_hata = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    gonderim_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    sonuc = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_giden_mesajlar", x => x.id);
                    table.CheckConstraint("ck_giden_mesajlar_deneme_sayisi_negatif_degil", "deneme_sayisi >= 0");
                    table.CheckConstraint("ck_giden_mesajlar_sonuclanan_zamanli", "durum = 'Bekliyor' OR gonderim_zamani IS NOT NULL");
                });

            migrationBuilder.CreateTable(
                name: "raporlar",
                schema: "recete",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    hasta_id = table.Column<Guid>(type: "uuid", nullable: false),
                    rapor_no = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    tani_kodu = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    tani_adi = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    baslangic = table.Column<DateOnly>(type: "date", nullable: false),
                    bitis = table.Column<DateOnly>(type: "date", nullable: false),
                    doz = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_raporlar", x => x.id);
                    table.CheckConstraint("ck_raporlar_tarih_sirasi", "bitis >= baslangic");
                    table.ForeignKey(
                        name: "fk_raporlar_hastalar_hasta_id",
                        column: x => x.hasta_id,
                        principalSchema: "cari",
                        principalTable: "hastalar",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "receteler",
                schema: "recete",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    e_recete_no = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    hasta_id = table.Column<Guid>(type: "uuid", nullable: false),
                    doktor_adi = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    doktor_bransi = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    tarih = table.Column<DateOnly>(type: "date", nullable: false),
                    recete_turu = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    kurum = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    katilim_statusu = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    elle_girildi = table.Column<bool>(type: "boolean", nullable: false),
                    durum = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    provizyon_no = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    ret_nedeni = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    satis_id = table.Column<Guid>(type: "uuid", nullable: true),
                    recete_katilim_payi = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    kayit_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    kaydeden_kullanici_id = table.Column<Guid>(type: "uuid", nullable: false),
                    son_islem_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_receteler", x => x.id);
                    table.CheckConstraint("ck_receteler_karsilanan_provizyonlu", "durum <> 'Karsilandi' OR provizyon_no IS NOT NULL");
                    table.CheckConstraint("ck_receteler_recete_katilim_payi_negatif_degil", "recete_katilim_payi >= 0");
                    table.CheckConstraint("ck_receteler_reddedilen_nedenli", "durum <> 'Reddedildi' OR ret_nedeni IS NOT NULL");
                    table.ForeignKey(
                        name: "fk_receteler_hastalar_hasta_id",
                        column: x => x.hasta_id,
                        principalSchema: "cari",
                        principalTable: "hastalar",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_receteler_kullanicilar_kaydeden_kullanici_id",
                        column: x => x.kaydeden_kullanici_id,
                        principalSchema: "kimlik",
                        principalTable: "kullanicilar",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_receteler_satislar_satis_id",
                        column: x => x.satis_id,
                        principalSchema: "satis",
                        principalTable: "satislar",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "recete_kalemleri",
                schema: "recete",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    recete_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sira_no = table.Column<int>(type: "integer", nullable: false),
                    ilac_adi = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    etken_madde = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    atc_kodu = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    doz = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    kutu_adedi = table.Column<int>(type: "integer", nullable: false),
                    kullanim_suresi_gun = table.Column<int>(type: "integer", nullable: false),
                    rapor_id = table.Column<Guid>(type: "uuid", nullable: true),
                    katilim_payi = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_recete_kalemleri", x => x.id);
                    table.CheckConstraint("ck_recete_kalemleri_katilim_payi_negatif_degil", "katilim_payi >= 0");
                    table.CheckConstraint("ck_recete_kalemleri_kullanim_suresi_aralikta", "kullanim_suresi_gun BETWEEN 1 AND 365");
                    table.CheckConstraint("ck_recete_kalemleri_kutu_adedi_aralikta", "kutu_adedi BETWEEN 1 AND 99");
                    table.ForeignKey(
                        name: "fk_recete_kalemleri_raporlar_rapor_id",
                        column: x => x.rapor_id,
                        principalSchema: "recete",
                        principalTable: "raporlar",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_recete_kalemleri_receteler_recete_id",
                        column: x => x.recete_id,
                        principalSchema: "recete",
                        principalTable: "receteler",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "eslenen_kutular",
                schema: "recete",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    recete_kalemi_id = table.Column<Guid>(type: "uuid", nullable: false),
                    urun_id = table.Column<Guid>(type: "uuid", nullable: false),
                    karekod_kutu_id = table.Column<Guid>(type: "uuid", nullable: false),
                    urun_adi = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ham_karekod = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    birim_fiyat = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    esleme_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_eslenen_kutular", x => x.id);
                    table.CheckConstraint("ck_eslenen_kutular_birim_fiyat_negatif_degil", "birim_fiyat >= 0");
                    table.ForeignKey(
                        name: "fk_eslenen_kutular_karekod_kutulari_karekod_kutu_id",
                        column: x => x.karekod_kutu_id,
                        principalSchema: "stok",
                        principalTable: "karekod_kutulari",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_eslenen_kutular_recete_kalemleri_recete_kalemi_id",
                        column: x => x.recete_kalemi_id,
                        principalSchema: "recete",
                        principalTable: "recete_kalemleri",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_eslenen_kutular_urunler_urun_id",
                        column: x => x.urun_id,
                        principalSchema: "katalog",
                        principalTable: "urunler",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_kesinti_kayitlari_recete_id",
                schema: "kural",
                table: "kesinti_kayitlari",
                column: "recete_id");

            migrationBuilder.CreateIndex(
                name: "ix_eslenen_kutular_karekod_kutu_id",
                schema: "recete",
                table: "eslenen_kutular",
                column: "karekod_kutu_id");

            migrationBuilder.CreateIndex(
                name: "ix_eslenen_kutular_recete_kalemi_id",
                schema: "recete",
                table: "eslenen_kutular",
                column: "recete_kalemi_id");

            migrationBuilder.CreateIndex(
                name: "ix_eslenen_kutular_urun_id",
                schema: "recete",
                table: "eslenen_kutular",
                column: "urun_id");

            migrationBuilder.CreateIndex(
                name: "ix_giden_mesajlar_bekleyen_sirasi",
                schema: "mesaj",
                table: "giden_mesajlar",
                columns: new[] { "olusturma_zamani", "id" },
                filter: "durum = 'Bekliyor'");

            migrationBuilder.CreateIndex(
                name: "ix_giden_mesajlar_ilgili_kayit_id",
                schema: "mesaj",
                table: "giden_mesajlar",
                column: "ilgili_kayit_id");

            migrationBuilder.CreateIndex(
                name: "ix_raporlar_hasta_id_rapor_no",
                schema: "recete",
                table: "raporlar",
                columns: new[] { "hasta_id", "rapor_no" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_recete_kalemleri_rapor_id",
                schema: "recete",
                table: "recete_kalemleri",
                column: "rapor_id");

            migrationBuilder.CreateIndex(
                name: "ix_recete_kalemleri_recete_id_sira_no",
                schema: "recete",
                table: "recete_kalemleri",
                columns: new[] { "recete_id", "sira_no" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_receteler_durum",
                schema: "recete",
                table: "receteler",
                column: "durum");

            migrationBuilder.CreateIndex(
                name: "ix_receteler_e_recete_no",
                schema: "recete",
                table: "receteler",
                column: "e_recete_no",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_receteler_hasta_id_tarih",
                schema: "recete",
                table: "receteler",
                columns: new[] { "hasta_id", "tarih" });

            migrationBuilder.CreateIndex(
                name: "ix_receteler_kaydeden_kullanici_id",
                schema: "recete",
                table: "receteler",
                column: "kaydeden_kullanici_id");

            migrationBuilder.CreateIndex(
                name: "ix_receteler_satis_id",
                schema: "recete",
                table: "receteler",
                column: "satis_id");

            migrationBuilder.AddForeignKey(
                name: "fk_kesinti_kayitlari_receteler_recete_id",
                schema: "kural",
                table: "kesinti_kayitlari",
                column: "recete_id",
                principalSchema: "recete",
                principalTable: "receteler",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_kesinti_kayitlari_receteler_recete_id",
                schema: "kural",
                table: "kesinti_kayitlari");

            migrationBuilder.DropTable(
                name: "eslenen_kutular",
                schema: "recete");

            migrationBuilder.DropTable(
                name: "giden_mesajlar",
                schema: "mesaj");

            migrationBuilder.DropTable(
                name: "recete_kalemleri",
                schema: "recete");

            migrationBuilder.DropTable(
                name: "raporlar",
                schema: "recete");

            migrationBuilder.DropTable(
                name: "receteler",
                schema: "recete");

            migrationBuilder.DropIndex(
                name: "ix_kesinti_kayitlari_recete_id",
                schema: "kural",
                table: "kesinti_kayitlari");
        }
    }
}
