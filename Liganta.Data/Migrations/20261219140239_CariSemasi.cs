using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Liganta.Data.Migrations
{
    public partial class CariSemasi : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "cari");

            migrationBuilder.CreateTable(
                name: "hastalar",
                schema: "cari",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    ad_soyad = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    tc_kimlik_no = table.Column<string>(type: "character(11)", fixedLength: true, maxLength: 11, nullable: true),
                    telefon = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    dogum_tarihi = table.Column<DateOnly>(type: "date", nullable: true),
                    kayit_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    kvkk_riza_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    sms_izni = table.Column<bool>(type: "boolean", nullable: false),
                    aktif = table.Column<bool>(type: "boolean", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_hastalar", x => x.id);
                    table.CheckConstraint("ck_hastalar_sms_izni_kosullari", "NOT sms_izni OR (telefon IS NOT NULL AND kvkk_riza_zamani IS NOT NULL)");
                    table.CheckConstraint("ck_hastalar_tc_kimlik_no_bicimi", "tc_kimlik_no ~ '^[1-9][0-9]{10}$'");
                    table.CheckConstraint("ck_hastalar_telefon_bicimi", "telefon ~ '^[2-9][0-9]{9}$'");
                });

            migrationBuilder.CreateTable(
                name: "hesaplar",
                schema: "cari",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tur = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    hasta_id = table.Column<Guid>(type: "uuid", nullable: true),
                    kurum_adi = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    bakiye = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    kredi_limiti = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    acilis_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    aktif = table.Column<bool>(type: "boolean", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_hesaplar", x => x.id);
                    table.CheckConstraint("ck_hesaplar_bakiye_negatif_degil", "bakiye >= 0");
                    table.CheckConstraint("ck_hesaplar_hasta_hesabi", "(tur = 'Hasta') = (hasta_id IS NOT NULL) AND (tur <> 'Hasta' OR kredi_limiti IS NOT NULL)");
                    table.CheckConstraint("ck_hesaplar_kredi_limiti_negatif_degil", "kredi_limiti >= 0");
                    table.CheckConstraint("ck_hesaplar_kurum_adi", "(tur = 'Kurum') = (kurum_adi IS NOT NULL)");
                    table.ForeignKey(
                        name: "fk_hesaplar_hastalar_hasta_id",
                        column: x => x.hasta_id,
                        principalSchema: "cari",
                        principalTable: "hastalar",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "hareketler",
                schema: "cari",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    cari_hesap_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tur = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    tutar = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    tarih = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    kullanici_id = table.Column<Guid>(type: "uuid", nullable: false),
                    aciklama = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    satis_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_hareketler", x => x.id);
                    table.CheckConstraint("ck_hareketler_satis_bagi", "(tur IN ('VeresiyeSatis', 'KurumSatisi', 'SatisIadesi')) = (satis_id IS NOT NULL)");
                    table.CheckConstraint("ck_hareketler_tutar_pozitif", "tutar > 0");
                    table.ForeignKey(
                        name: "fk_hareketler_cari_hesaplar_cari_hesap_id",
                        column: x => x.cari_hesap_id,
                        principalSchema: "cari",
                        principalTable: "hesaplar",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_hareketler_kullanicilar_kullanici_id",
                        column: x => x.kullanici_id,
                        principalSchema: "kimlik",
                        principalTable: "kullanicilar",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_hareketler_satislar_satis_id",
                        column: x => x.satis_id,
                        principalSchema: "satis",
                        principalTable: "satislar",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_hareketler_cari_hesap_id_tarih",
                schema: "cari",
                table: "hareketler",
                columns: new[] { "cari_hesap_id", "tarih" });

            migrationBuilder.CreateIndex(
                name: "ix_hareketler_kullanici_id",
                schema: "cari",
                table: "hareketler",
                column: "kullanici_id");

            migrationBuilder.CreateIndex(
                name: "ix_hareketler_satis_id",
                schema: "cari",
                table: "hareketler",
                column: "satis_id");

            migrationBuilder.CreateIndex(
                name: "ux_hareketler_satis_id_tur",
                schema: "cari",
                table: "hareketler",
                columns: new[] { "satis_id", "tur" },
                unique: true,
                filter: "tur IN ('VeresiyeSatis', 'KurumSatisi')");

            migrationBuilder.CreateIndex(
                name: "ix_hastalar_tc_kimlik_no",
                schema: "cari",
                table: "hastalar",
                column: "tc_kimlik_no",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_hastalar_telefon",
                schema: "cari",
                table: "hastalar",
                column: "telefon");

            migrationBuilder.CreateIndex(
                name: "ix_hesaplar_borclu_bakiye",
                schema: "cari",
                table: "hesaplar",
                column: "bakiye",
                filter: "bakiye > 0");

            migrationBuilder.CreateIndex(
                name: "ix_hesaplar_hasta_id",
                schema: "cari",
                table: "hesaplar",
                column: "hasta_id",
                unique: true);

            migrationBuilder.Sql("CREATE INDEX ix_hastalar_ad_soyad_trgm ON cari.hastalar USING gin (katalog.turkce_katla(ad_soyad) gin_trgm_ops);");

            migrationBuilder.AddForeignKey(
                name: "fk_kasa_hareketleri_hesaplar_cari_hesap_id",
                schema: "satis",
                table: "kasa_hareketleri",
                column: "cari_hesap_id",
                principalSchema: "cari",
                principalTable: "hesaplar",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_satislar_hastalar_hasta_id",
                schema: "satis",
                table: "satislar",
                column: "hasta_id",
                principalSchema: "cari",
                principalTable: "hastalar",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP INDEX cari.ix_hastalar_ad_soyad_trgm;");

            migrationBuilder.DropForeignKey(
                name: "fk_kasa_hareketleri_hesaplar_cari_hesap_id",
                schema: "satis",
                table: "kasa_hareketleri");

            migrationBuilder.DropForeignKey(
                name: "fk_satislar_hastalar_hasta_id",
                schema: "satis",
                table: "satislar");

            migrationBuilder.DropTable(
                name: "hareketler",
                schema: "cari");

            migrationBuilder.DropTable(
                name: "hesaplar",
                schema: "cari");

            migrationBuilder.DropTable(
                name: "hastalar",
                schema: "cari");
        }
    }
}
