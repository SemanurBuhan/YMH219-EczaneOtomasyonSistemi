using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Liganta.Data.Migrations
{
    public partial class SutKuralHatali : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "ret_nedeni",
                schema: "kural",
                table: "sut_duyurulari",
                newName: "hata_notu");

            migrationBuilder.Sql("UPDATE kural.sut_duyurulari SET durum = 'KuralHatali' WHERE durum = 'Reddedildi'");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE kural.sut_duyurulari SET durum = 'Reddedildi' WHERE durum = 'KuralHatali'");

            migrationBuilder.RenameColumn(
                name: "hata_notu",
                schema: "kural",
                table: "sut_duyurulari",
                newName: "ret_nedeni");
        }
    }
}
