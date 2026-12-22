using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Liganta.Data.Migrations
{
    /// <inheritdoc />
    public partial class SutDuyurulari : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "sut_duyurulari",
                schema: "kural",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    kaynak_no = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    tur = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    yayin_tarihi = table.Column<DateOnly>(type: "date", nullable: false),
                    baslik = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    ne_degisti = table.Column<string>(type: "character varying(600)", maxLength: 600, nullable: false),
                    kimi_etkiler = table.Column<string>(type: "character varying(600)", maxLength: 600, nullable: false),
                    yururluk_tarihi = table.Column<DateOnly>(type: "date", nullable: false),
                    asil_metin = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    kural_id = table.Column<Guid>(type: "uuid", nullable: false),
                    onceki_kural_id = table.Column<Guid>(type: "uuid", nullable: true),
                    durum = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    alinma_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    karar_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    karar_veren_kullanici_id = table.Column<Guid>(type: "uuid", nullable: true),
                    ret_nedeni = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_sut_duyurulari", x => x.id);
                    table.CheckConstraint("ck_sut_duyurulari_karar", "(durum = 'Bekliyor') = (karar_zamani IS NULL)");
                    table.CheckConstraint("ck_sut_duyurulari_yururluk", "yururluk_tarihi >= yayin_tarihi");
                    table.ForeignKey(
                        name: "fk_sut_duyurulari_kullanicilar_karar_veren_kullanici_id",
                        column: x => x.karar_veren_kullanici_id,
                        principalSchema: "kimlik",
                        principalTable: "kullanicilar",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_sut_duyurulari_sut_kurallari_kural_id",
                        column: x => x.kural_id,
                        principalSchema: "kural",
                        principalTable: "sut_kurallari",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_sut_duyurulari_sut_kurallari_onceki_kural_id",
                        column: x => x.onceki_kural_id,
                        principalSchema: "kural",
                        principalTable: "sut_kurallari",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_sut_duyurulari_durum",
                schema: "kural",
                table: "sut_duyurulari",
                column: "durum");

            migrationBuilder.CreateIndex(
                name: "ix_sut_duyurulari_karar_veren_kullanici_id",
                schema: "kural",
                table: "sut_duyurulari",
                column: "karar_veren_kullanici_id");

            migrationBuilder.CreateIndex(
                name: "ix_sut_duyurulari_kaynak_no",
                schema: "kural",
                table: "sut_duyurulari",
                column: "kaynak_no",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_sut_duyurulari_kural_id",
                schema: "kural",
                table: "sut_duyurulari",
                column: "kural_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_sut_duyurulari_onceki_kural_id",
                schema: "kural",
                table: "sut_duyurulari",
                column: "onceki_kural_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "sut_duyurulari",
                schema: "kural");
        }
    }
}
