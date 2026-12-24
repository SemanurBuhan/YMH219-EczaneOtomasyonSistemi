using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Liganta.Data.Migrations
{
    public partial class DenetimZinciri : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "onceki_ozet",
                schema: "kimlik",
                table: "denetim_kayitlari",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ozet",
                schema: "kimlik",
                table: "denetim_kayitlari",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<short>(
                name: "ozet_surumu",
                schema: "kimlik",
                table: "denetim_kayitlari",
                type: "smallint",
                nullable: false,
                defaultValue: (short)0);

            migrationBuilder.AddColumn<long>(
                name: "sira",
                schema: "kimlik",
                table: "denetim_kayitlari",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.Sql("""
                DO $$
                DECLARE
                    kayit record;
                    onceki text := repeat('0', 64);
                    sayac bigint := 0;
                    yeni text;
                BEGIN
                    FOR kayit IN SELECT * FROM kimlik.denetim_kayitlari ORDER BY tarih, id LOOP
                        sayac := sayac + 1;
                        yeni := encode(sha256(convert_to(concat_ws(E'\n',
                            '1',
                            sayac::text,
                            onceki,
                            kayit.id::text,
                            to_char(kayit.tarih AT TIME ZONE 'UTC', 'YYYY-MM-DD"T"HH24:MI:SS.US"Z"'),
                            coalesce(kayit.kullanici_id::text, '-'),
                            kayit.islem::text,
                            coalesce(octet_length(convert_to(kayit.kullanici_adi, 'UTF8')) || ':' || kayit.kullanici_adi, '-1:'),
                            coalesce(octet_length(convert_to(kayit.aciklama, 'UTF8')) || ':' || kayit.aciklama, '-1:')), 'UTF8')), 'hex');
                        UPDATE kimlik.denetim_kayitlari SET sira = sayac, onceki_ozet = onceki, ozet = yeni, ozet_surumu = 1 WHERE id = kayit.id;
                        onceki := yeni;
                    END LOOP;
                END $$;
                ALTER TABLE kimlik.denetim_kayitlari
                    ALTER COLUMN sira DROP DEFAULT,
                    ALTER COLUMN onceki_ozet DROP DEFAULT,
                    ALTER COLUMN ozet DROP DEFAULT,
                    ALTER COLUMN ozet_surumu DROP DEFAULT;
                """);

            migrationBuilder.CreateIndex(
                name: "ix_denetim_kayitlari_sira",
                schema: "kimlik",
                table: "denetim_kayitlari",
                column: "sira",
                unique: true);

            migrationBuilder.Sql("""
                CREATE FUNCTION kimlik.denetim_kaydi_degisikligini_reddet() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    RAISE EXCEPTION 'Denetim kaydı değiştirilemez ve silinemez.' USING ERRCODE = 'restrict_violation';
                END $$;
                CREATE TRIGGER denetim_kaydi_degistirilemez BEFORE UPDATE OR DELETE ON kimlik.denetim_kayitlari
                    FOR EACH ROW EXECUTE FUNCTION kimlik.denetim_kaydi_degisikligini_reddet();
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER denetim_kaydi_degistirilemez ON kimlik.denetim_kayitlari;
                DROP FUNCTION kimlik.denetim_kaydi_degisikligini_reddet();
                """);

            migrationBuilder.DropIndex(
                name: "ix_denetim_kayitlari_sira",
                schema: "kimlik",
                table: "denetim_kayitlari");

            migrationBuilder.DropColumn(
                name: "onceki_ozet",
                schema: "kimlik",
                table: "denetim_kayitlari");

            migrationBuilder.DropColumn(
                name: "ozet",
                schema: "kimlik",
                table: "denetim_kayitlari");

            migrationBuilder.DropColumn(
                name: "ozet_surumu",
                schema: "kimlik",
                table: "denetim_kayitlari");

            migrationBuilder.DropColumn(
                name: "sira",
                schema: "kimlik",
                table: "denetim_kayitlari");
        }
    }
}
