using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Liganta.Data.Migrations
{
    public partial class KronikIlaclar : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "kronik_bitis_esigi_gun",
                schema: "kimlik",
                table: "eczane",
                type: "integer",
                nullable: false,
                defaultValue: 15);

            migrationBuilder.CreateTable(
                name: "kronik_ilaclar",
                schema: "cari",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    hasta_id = table.Column<Guid>(type: "uuid", nullable: false),
                    urun_id = table.Column<Guid>(type: "uuid", nullable: true),
                    ilac_adi = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    son_alim_tarihi = table.Column<DateOnly>(type: "date", nullable: false),
                    kullanim_suresi_gun = table.Column<int>(type: "integer", nullable: false),
                    rapor_bitis_tarihi = table.Column<DateOnly>(type: "date", nullable: true),
                    aktif = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_kronik_ilaclar", x => x.id);
                    table.CheckConstraint("ck_kronik_ilaclar_kullanim_suresi", "kullanim_suresi_gun BETWEEN 1 AND 365");
                    table.ForeignKey(
                        name: "fk_kronik_ilaclar_hastalar_hasta_id",
                        column: x => x.hasta_id,
                        principalSchema: "cari",
                        principalTable: "hastalar",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_kronik_ilaclar_urunler_urun_id",
                        column: x => x.urun_id,
                        principalSchema: "katalog",
                        principalTable: "urunler",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_kronik_ilaclar_aktif_son_alim",
                schema: "cari",
                table: "kronik_ilaclar",
                column: "son_alim_tarihi",
                filter: "aktif");

            migrationBuilder.CreateIndex(
                name: "ix_kronik_ilaclar_hasta_id",
                schema: "cari",
                table: "kronik_ilaclar",
                column: "hasta_id");

            migrationBuilder.CreateIndex(
                name: "ix_kronik_ilaclar_urun_id",
                schema: "cari",
                table: "kronik_ilaclar",
                column: "urun_id");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "kronik_ilaclar",
                schema: "cari");

            migrationBuilder.DropColumn(
                name: "kronik_bitis_esigi_gun",
                schema: "kimlik",
                table: "eczane");
        }
    }
}
