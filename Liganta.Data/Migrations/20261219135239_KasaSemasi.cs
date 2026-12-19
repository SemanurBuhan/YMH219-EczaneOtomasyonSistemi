using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Liganta.Data.Migrations
{
    public partial class KasaSemasi : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "kasa_oturumlari",
                schema: "satis",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    acilis_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    acan_kullanici_id = table.Column<Guid>(type: "uuid", nullable: false),
                    acilis_nakdi = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    otomatik_acildi = table.Column<bool>(type: "boolean", nullable: false),
                    kapanis_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    kapatan_kullanici_id = table.Column<Guid>(type: "uuid", nullable: true),
                    sayilan_nakit = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    pos_toplami = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    kapanis_aciklamasi = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_kasa_oturumlari", x => x.id);
                    table.CheckConstraint("ck_kasa_oturumlari_acilis_nakdi_negatif_degil", "acilis_nakdi >= 0");
                    table.CheckConstraint("ck_kasa_oturumlari_kapanis_acilistan_sonra", "kapanis_zamani IS NULL OR kapanis_zamani >= acilis_zamani");
                    table.CheckConstraint("ck_kasa_oturumlari_kapanis_butun", "(kapanis_zamani IS NULL) = (kapatan_kullanici_id IS NULL) AND (kapanis_zamani IS NULL) = (sayilan_nakit IS NULL)");
                    table.CheckConstraint("ck_kasa_oturumlari_pos_toplami_negatif_degil", "pos_toplami >= 0");
                    table.CheckConstraint("ck_kasa_oturumlari_sayilan_nakit_negatif_degil", "sayilan_nakit >= 0");
                    table.ForeignKey(
                        name: "fk_kasa_oturumlari_kullanicilar_acan_kullanici_id",
                        column: x => x.acan_kullanici_id,
                        principalSchema: "kimlik",
                        principalTable: "kullanicilar",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_kasa_oturumlari_kullanicilar_kapatan_kullanici_id",
                        column: x => x.kapatan_kullanici_id,
                        principalSchema: "kimlik",
                        principalTable: "kullanicilar",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "kasa_hareketleri",
                schema: "satis",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    kasa_oturumu_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tur = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    tutar = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    tarih = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    kullanici_id = table.Column<Guid>(type: "uuid", nullable: false),
                    aciklama = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    satis_id = table.Column<Guid>(type: "uuid", nullable: true),
                    cari_hesap_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_kasa_hareketleri", x => x.id);
                    table.CheckConstraint("ck_kasa_hareketleri_cari_yalniz_tahsilatta", "cari_hesap_id IS NULL OR tur IN ('NakitTahsilat', 'KartTahsilat')");
                    table.CheckConstraint("ck_kasa_hareketleri_satis_bagi", "(tur IN ('NakitSatis', 'KartSatis')) = (satis_id IS NOT NULL)");
                    table.CheckConstraint("ck_kasa_hareketleri_tutar_pozitif", "tutar > 0");
                    table.ForeignKey(
                        name: "fk_kasa_hareketleri_kasa_oturumlari_kasa_oturumu_id",
                        column: x => x.kasa_oturumu_id,
                        principalSchema: "satis",
                        principalTable: "kasa_oturumlari",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_kasa_hareketleri_kullanicilar_kullanici_id",
                        column: x => x.kullanici_id,
                        principalSchema: "kimlik",
                        principalTable: "kullanicilar",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_kasa_hareketleri_satislar_satis_id",
                        column: x => x.satis_id,
                        principalSchema: "satis",
                        principalTable: "satislar",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_kasa_hareketleri_cari_hesap_id",
                schema: "satis",
                table: "kasa_hareketleri",
                column: "cari_hesap_id");

            migrationBuilder.CreateIndex(
                name: "ix_kasa_hareketleri_kasa_oturumu_id_tarih",
                schema: "satis",
                table: "kasa_hareketleri",
                columns: new[] { "kasa_oturumu_id", "tarih" });

            migrationBuilder.CreateIndex(
                name: "ix_kasa_hareketleri_kullanici_id",
                schema: "satis",
                table: "kasa_hareketleri",
                column: "kullanici_id");

            migrationBuilder.CreateIndex(
                name: "ux_kasa_hareketleri_satis_id_tur",
                schema: "satis",
                table: "kasa_hareketleri",
                columns: new[] { "satis_id", "tur" },
                unique: true,
                filter: "satis_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_kasa_oturumlari_acan_kullanici_id",
                schema: "satis",
                table: "kasa_oturumlari",
                column: "acan_kullanici_id");

            migrationBuilder.CreateIndex(
                name: "ix_kasa_oturumlari_acilis_zamani",
                schema: "satis",
                table: "kasa_oturumlari",
                column: "acilis_zamani");

            migrationBuilder.CreateIndex(
                name: "ix_kasa_oturumlari_kapatan_kullanici_id",
                schema: "satis",
                table: "kasa_oturumlari",
                column: "kapatan_kullanici_id");

            migrationBuilder.CreateIndex(
                name: "ux_kasa_oturumlari_tek_acik_kasa",
                schema: "satis",
                table: "kasa_oturumlari",
                column: "kapanis_zamani",
                unique: true,
                filter: "kapanis_zamani IS NULL")
                .Annotation("Npgsql:NullsDistinct", false);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "kasa_hareketleri",
                schema: "satis");

            migrationBuilder.DropTable(
                name: "kasa_oturumlari",
                schema: "satis");
        }
    }
}
