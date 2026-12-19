using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Liganta.Data.Migrations
{
    public partial class TurkceAramaKatlama : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("CREATE EXTENSION IF NOT EXISTS pg_trgm;");
            migrationBuilder.Sql("""
                CREATE FUNCTION katalog.turkce_katla(metin text) RETURNS text
                LANGUAGE sql IMMUTABLE STRICT PARALLEL SAFE
                RETURN lower(translate(metin, 'İIıÇçŞşĞğÜüÖö', 'iiiccssgguuoo'));
                """);
            migrationBuilder.Sql("CREATE INDEX ix_urunler_ad_trgm ON katalog.urunler USING gin (katalog.turkce_katla(ad) gin_trgm_ops);");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP INDEX katalog.ix_urunler_ad_trgm;");
            migrationBuilder.Sql("DROP FUNCTION katalog.turkce_katla(text);");
        }
    }
}
