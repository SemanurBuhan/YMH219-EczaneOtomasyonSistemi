using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Liganta.Data.Migrations
{
    public partial class KuralSemasi : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "kural");

            migrationBuilder.CreateTable(
                name: "sut_kurallari",
                schema: "kural",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    kod = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    riskli_grup = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    aciklama = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                    tip = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    kapsam_tipi = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    kapsam_degeri = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    kosul = table.Column<string>(type: "jsonb", nullable: false),
                    sonuc = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    gecerlilik_baslangic = table.Column<DateOnly>(type: "date", nullable: false),
                    gecerlilik_bitis = table.Column<DateOnly>(type: "date", nullable: true),
                    kaynak = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    onay_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    onaylayan_kullanici_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_sut_kurallari", x => x.id);
                    table.CheckConstraint("ck_sut_kurallari_gecerlilik_araligi", "gecerlilik_bitis IS NULL OR gecerlilik_bitis >= gecerlilik_baslangic");
                    table.ForeignKey(
                        name: "fk_sut_kurallari_kullanicilar_onaylayan_kullanici_id",
                        column: x => x.onaylayan_kullanici_id,
                        principalSchema: "kimlik",
                        principalTable: "kullanicilar",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "kesinti_kayitlari",
                schema: "kural",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    recete_id = table.Column<Guid>(type: "uuid", nullable: true),
                    tarih = table.Column<DateOnly>(type: "date", nullable: false),
                    tutar = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    sgk_gerekcesi = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    ilgili_sut_kurali_id = table.Column<Guid>(type: "uuid", nullable: true),
                    itiraz_durumu = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    kayit_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    kaydeden_kullanici_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_kesinti_kayitlari", x => x.id);
                    table.CheckConstraint("ck_kesinti_kayitlari_tutar_pozitif", "tutar > 0");
                    table.ForeignKey(
                        name: "fk_kesinti_kayitlari_kullanicilar_kaydeden_kullanici_id",
                        column: x => x.kaydeden_kullanici_id,
                        principalSchema: "kimlik",
                        principalTable: "kullanicilar",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_kesinti_kayitlari_sut_kurallari_ilgili_sut_kurali_id",
                        column: x => x.ilgili_sut_kurali_id,
                        principalSchema: "kural",
                        principalTable: "sut_kurallari",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_kesinti_kayitlari_ilgili_sut_kurali_id",
                schema: "kural",
                table: "kesinti_kayitlari",
                column: "ilgili_sut_kurali_id");

            migrationBuilder.CreateIndex(
                name: "ix_kesinti_kayitlari_kaydeden_kullanici_id",
                schema: "kural",
                table: "kesinti_kayitlari",
                column: "kaydeden_kullanici_id");

            migrationBuilder.CreateIndex(
                name: "ix_kesinti_kayitlari_tarih",
                schema: "kural",
                table: "kesinti_kayitlari",
                column: "tarih");

            migrationBuilder.CreateIndex(
                name: "ix_sut_kurallari_kapsam_tipi_kapsam_degeri",
                schema: "kural",
                table: "sut_kurallari",
                columns: new[] { "kapsam_tipi", "kapsam_degeri" });

            migrationBuilder.CreateIndex(
                name: "ix_sut_kurallari_kod_gecerlilik_baslangic",
                schema: "kural",
                table: "sut_kurallari",
                columns: new[] { "kod", "gecerlilik_baslangic" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_sut_kurallari_onaylayan_kullanici_id",
                schema: "kural",
                table: "sut_kurallari",
                column: "onaylayan_kullanici_id");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "kesinti_kayitlari",
                schema: "kural");

            migrationBuilder.DropTable(
                name: "sut_kurallari",
                schema: "kural");
        }
    }
}
