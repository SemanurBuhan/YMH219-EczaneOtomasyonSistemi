using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Liganta.Data.Migrations
{
    public partial class DenetimKullaniciIndeksi : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "ix_denetim_kayitlari_kullanici_id",
                schema: "kimlik",
                table: "denetim_kayitlari",
                column: "kullanici_id");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_denetim_kayitlari_kullanici_id",
                schema: "kimlik",
                table: "denetim_kayitlari");
        }
    }
}
