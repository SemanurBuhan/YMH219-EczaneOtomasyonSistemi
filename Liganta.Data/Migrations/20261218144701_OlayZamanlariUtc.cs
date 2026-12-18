using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Liganta.Data.Migrations
{
    public partial class OlayZamanlariUtc : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER TABLE stok.partiler ALTER COLUMN giris_tarihi TYPE timestamp with time zone USING giris_tarihi AT TIME ZONE 'Europe/Istanbul';");
            migrationBuilder.Sql("ALTER TABLE stok.hareketler ALTER COLUMN tarih TYPE timestamp with time zone USING tarih AT TIME ZONE 'Europe/Istanbul';");
            migrationBuilder.Sql("ALTER TABLE stok.karekod_kutulari ALTER COLUMN son_durum_tarihi TYPE timestamp with time zone USING son_durum_tarihi AT TIME ZONE 'Europe/Istanbul';");
            migrationBuilder.Sql("ALTER TABLE kimlik.kullanicilar ALTER COLUMN olusturma_tarihi TYPE timestamp with time zone USING olusturma_tarihi AT TIME ZONE 'Europe/Istanbul';");
            migrationBuilder.Sql("ALTER TABLE kimlik.kullanicilar ALTER COLUMN son_giris_tarihi TYPE timestamp with time zone USING son_giris_tarihi AT TIME ZONE 'Europe/Istanbul';");
            migrationBuilder.Sql("ALTER TABLE kimlik.kullanicilar ALTER COLUMN kilit_bitis_zamani TYPE timestamp with time zone USING kilit_bitis_zamani AT TIME ZONE 'Europe/Istanbul';");
            migrationBuilder.Sql("ALTER TABLE kimlik.eczane ALTER COLUMN olusturma_tarihi TYPE timestamp with time zone USING olusturma_tarihi AT TIME ZONE 'Europe/Istanbul';");
            migrationBuilder.Sql("ALTER TABLE kimlik.denetim_kayitlari ALTER COLUMN tarih TYPE timestamp with time zone USING tarih AT TIME ZONE 'Europe/Istanbul';");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER TABLE stok.partiler ALTER COLUMN giris_tarihi TYPE timestamp without time zone USING giris_tarihi AT TIME ZONE 'Europe/Istanbul';");
            migrationBuilder.Sql("ALTER TABLE stok.hareketler ALTER COLUMN tarih TYPE timestamp without time zone USING tarih AT TIME ZONE 'Europe/Istanbul';");
            migrationBuilder.Sql("ALTER TABLE stok.karekod_kutulari ALTER COLUMN son_durum_tarihi TYPE timestamp without time zone USING son_durum_tarihi AT TIME ZONE 'Europe/Istanbul';");
            migrationBuilder.Sql("ALTER TABLE kimlik.kullanicilar ALTER COLUMN olusturma_tarihi TYPE timestamp without time zone USING olusturma_tarihi AT TIME ZONE 'Europe/Istanbul';");
            migrationBuilder.Sql("ALTER TABLE kimlik.kullanicilar ALTER COLUMN son_giris_tarihi TYPE timestamp without time zone USING son_giris_tarihi AT TIME ZONE 'Europe/Istanbul';");
            migrationBuilder.Sql("ALTER TABLE kimlik.kullanicilar ALTER COLUMN kilit_bitis_zamani TYPE timestamp without time zone USING kilit_bitis_zamani AT TIME ZONE 'Europe/Istanbul';");
            migrationBuilder.Sql("ALTER TABLE kimlik.eczane ALTER COLUMN olusturma_tarihi TYPE timestamp without time zone USING olusturma_tarihi AT TIME ZONE 'Europe/Istanbul';");
            migrationBuilder.Sql("ALTER TABLE kimlik.denetim_kayitlari ALTER COLUMN tarih TYPE timestamp without time zone USING tarih AT TIME ZONE 'Europe/Istanbul';");
        }
    }
}
