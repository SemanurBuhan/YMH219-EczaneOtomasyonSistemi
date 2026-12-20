using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Liganta.Data.Migrations
{
    public partial class SmsKuyrugu : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "mesaj");

            migrationBuilder.AddColumn<string>(
                name: "kvkk_riza_sekli",
                schema: "cari",
                table: "hastalar",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "sms_kuyrugu",
                schema: "mesaj",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    hasta_id = table.Column<Guid>(type: "uuid", nullable: false),
                    telefon = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    sablon = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    metin = table.Column<string>(type: "character varying(480)", maxLength: 480, nullable: false),
                    durum = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    olusturma_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    gonderim_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    hata_nedeni = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    gonderen_kullanici_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_sms_kuyrugu", x => x.id);
                    table.CheckConstraint("ck_sms_kuyrugu_hata_nedeni", "durum <> 'Hata' OR hata_nedeni IS NOT NULL");
                    table.ForeignKey(
                        name: "fk_sms_kuyrugu_hastalar_hasta_id",
                        column: x => x.hasta_id,
                        principalSchema: "cari",
                        principalTable: "hastalar",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_sms_kuyrugu_kullanicilar_gonderen_kullanici_id",
                        column: x => x.gonderen_kullanici_id,
                        principalSchema: "kimlik",
                        principalTable: "kullanicilar",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_sms_kuyrugu_gonderen_kullanici_id",
                schema: "mesaj",
                table: "sms_kuyrugu",
                column: "gonderen_kullanici_id");

            migrationBuilder.CreateIndex(
                name: "ix_sms_kuyrugu_hasta_id",
                schema: "mesaj",
                table: "sms_kuyrugu",
                column: "hasta_id");

            migrationBuilder.CreateIndex(
                name: "ix_sms_kuyrugu_olusturma_zamani",
                schema: "mesaj",
                table: "sms_kuyrugu",
                column: "olusturma_zamani");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "sms_kuyrugu",
                schema: "mesaj");

            migrationBuilder.DropColumn(
                name: "kvkk_riza_sekli",
                schema: "cari",
                table: "hastalar");
        }
    }
}
