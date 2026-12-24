using Liganta.Core.Denetim;
using Liganta.Data.Repolar;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Liganta.Tests.PostgreSql;

[Collection(PostgreSqlKoleksiyonu.Ad)]
[Trait("Kategori", "PostgreSql")]
public sealed class SemaVeGocTestleri
{
    private const string DunkuSonGoc = "20261217143322_KimlikSemasi";
    private static readonly string[] Semalar = ["kimlik", "katalog", "stok"];
    private static readonly string SemaListesi = string.Join(", ", Semalar.Select(s => $"'{s}'"));

    private readonly PostgreSqlVeritabani _vt;

    public SemaVeGocTestleri(PostgreSqlVeritabani vt)
    {
        _vt = vt;
    }

    [Fact]
    public async Task Bos_Veritabanina_Butun_Goclar_Bastan_Uygulanir_Ve_Hepsi_Kayitli_Olur()
    {
        await SemalariSilAsync();
        await using var baglam = _vt.YeniBaglam();

        await baglam.Database.MigrateAsync();

        var uygulanan = (await baglam.Database.GetAppliedMigrationsAsync()).ToList();
        var tanimli = baglam.Database.GetMigrations().ToList();
        Assert.Equal(tanimli, uygulanan);
        Assert.True(tanimli.Count >= 7);
        Assert.Empty(await baglam.Database.GetPendingMigrationsAsync());
    }

    [Fact]
    public async Task Modelle_Veritabani_Arasinda_Bekleyen_Fark_Yok()
    {
        await using var baglam = _vt.YeniBaglam();

        Assert.False(baglam.Database.HasPendingModelChanges(), "Kodda değişip migration'ı eklenmemiş bir model farkı var: dotnet ef migrations add ile ekleyin.");
    }

    [Fact]
    public async Task Dunku_Veritabani_Icindeki_Veriyle_Bugune_Yukseltilir_Ve_Veri_Kaybolmaz()
    {
        await SemalariSilAsync();
        await using (var baglam = _vt.YeniBaglam())
        {
            await baglam.GetService<IMigrator>().MigrateAsync(DunkuSonGoc);
        }
        var urunId = Guid.NewGuid();
        var partiId = Guid.NewGuid();
        await _vt.KomutAsync($"""
            INSERT INTO katalog.urunler (id, ad, barkod, satis_fiyati, kdv_orani, kritik_stok_seviyesi, aktif, tur, etken_madde, receteli)
            VALUES ('{urunId}', 'Parol 500 mg 20 tablet', '8699504010015', 12.50, 10, 5, true, 'ilac', 'Parasetamol', false);
            INSERT INTO stok.partiler (id, urun_id, parti_no, son_kullanma_tarihi, miktar, alis_fiyati, giris_tarihi)
            VALUES ('{partiId}', '{urunId}', 'LOT1', '2027-05-31', 7, 8.40, '2026-12-17 10:00:00');
            INSERT INTO stok.karekod_kutulari (id, gtin, seri_no, parti_no, son_kullanma_tarihi, stok_partisi_id, durum, son_durum_tarihi)
            VALUES ('{Guid.NewGuid()}', '08699504010015', 'SERI1', 'LOT1', '2027-05-31', '{partiId}', 'Stokta', '2026-12-17 10:00:00');
            INSERT INTO stok.hareketler (id, urun_id, stok_partisi_id, tur, miktar, tarih, aciklama) VALUES
            ('{Guid.NewGuid()}', '{urunId}', '{partiId}', 'Giris', 10, '2026-12-17 10:00:00', 'mal kabul'),
            ('{Guid.NewGuid()}', '{urunId}', '{partiId}', 'Satis', -3, '2026-12-17 11:00:00', 'satış'),
            ('{Guid.NewGuid()}', '{urunId}', '{partiId}', 'SayimFarki', -1, '2026-12-17 12:00:00', 'sayım eksiği'),
            ('{Guid.NewGuid()}', '{urunId}', '{partiId}', 'SayimFarki', 2, '2026-12-17 12:05:00', 'sayım fazlası'),
            ('{Guid.NewGuid()}', '{urunId}', '{partiId}', 'Fire', -1, '2026-12-17 13:00:00', 'kırık');
            INSERT INTO kimlik.kullanicilar (id, kullanici_adi, ad_soyad, rol, parola_ozeti, aktif, olusturma_tarihi, son_giris_tarihi)
            VALUES ('{Guid.NewGuid()}', 'eczaci', 'Yakup Buhan', 0, 'PBKDF2-SHA256$600000$x$y', true, '2026-12-17 09:00:00', NULL);
            INSERT INTO kimlik.denetim_kayitlari (id, tarih, kullanici_id, kullanici_adi, islem, aciklama)
            VALUES ('{Guid.NewGuid()}', '2026-12-17 09:30:00', NULL, 'eczaci', 0, 'giriş'),
                   ('{Guid.NewGuid()}', '2026-12-17 09:45:30.123456', NULL, NULL, 5, NULL),
                   ('{Guid.NewGuid()}', '2026-12-17 09:40:00', NULL, 'eczaci', 1, 'çıkış; şğüöçı');
            """);

        await using (var baglam = _vt.YeniBaglam())
        {
            await baglam.Database.MigrateAsync();
            Assert.Empty(await baglam.Database.GetPendingMigrationsAsync());
        }

        Assert.Equal(
            ["Imha|1|-1", "MalKabul|10|10", "Satis|3|-3", "SayimEksigi|1|-1", "SayimFazlasi|2|2"],
            await _vt.SatirlarAsync("SELECT tur, miktar, isaretli_miktar FROM stok.hareketler ORDER BY tur"));
        Assert.Equal(7L, await _vt.TekDegerAsync<long>("SELECT sum(isaretli_miktar) FROM stok.hareketler"));
        Assert.Equal(12.50m, await _vt.TekDegerAsync<decimal>("SELECT satis_fiyati FROM katalog.urunler"));
        Assert.Equal(
            ["2026-12-17 07:00:00"],
            await _vt.SatirlarAsync("SELECT to_char(giris_tarihi AT TIME ZONE 'UTC', 'YYYY-MM-DD HH24:MI:SS') FROM stok.partiler"));
        Assert.Equal(
            ["eczaci|0|"],
            await _vt.SatirlarAsync("SELECT kullanici_adi, hatali_giris_sayisi, kilit_bitis_zamani FROM kimlik.kullanicilar"));
        Assert.Equal(1L, await _vt.TekDegerAsync<long>("SELECT count(*) FROM stok.karekod_kutulari"));
        await using (var baglam = _vt.YeniBaglam())
        {
            var kayitlar = await new DenetimZinciriRepository(baglam).SiraylaGetirAsync();
            var sonuc = new ZincirDogrulayici(new Sha256OzetHesaplayici()).Dogrula(kayitlar, []);
            Assert.True(sonuc.SaglamMi, sonuc.Mesaj);
            Assert.Equal(3, sonuc.KayitSayisi);
        }
        Assert.Equal(0L, await _vt.TekDegerAsync<long>("SELECT count(*) FROM kimlik.eczane"));
    }

    [Fact]
    public async Task Hicbir_Zaman_Sutunu_Saat_Dilimsiz_Degil()
    {
        var saatDilimsiz = await _vt.SatirlarAsync($"""
            SELECT table_schema || '.' || table_name || '.' || column_name FROM information_schema.columns
            WHERE table_schema IN ({SemaListesi}) AND data_type = 'timestamp without time zone'
            """);

        Assert.Empty(saatDilimsiz);
        var olayZamanlari = await _vt.SatirlarAsync($"""
            SELECT table_name || '.' || column_name FROM information_schema.columns
            WHERE table_schema IN ({SemaListesi}) AND data_type = 'timestamp with time zone' ORDER BY 1
            """);
        Assert.Contains("hareketler.tarih", olayZamanlari);
        Assert.Contains("denetim_kayitlari.tarih", olayZamanlari);
        Assert.Contains("kullanicilar.kilit_bitis_zamani", olayZamanlari);
        Assert.Contains("partiler.giris_tarihi", olayZamanlari);
    }

    [Fact]
    public async Task Para_Sutunlari_Numeric_18_2_Ve_Kayan_Noktali_Ya_Da_Money_Sutun_Yok()
    {
        var para = await _vt.SatirlarAsync($"""
            SELECT table_name || '.' || column_name || '|' || data_type || '|' || numeric_precision || '|' || numeric_scale
            FROM information_schema.columns
            WHERE table_schema IN ({SemaListesi}) AND (column_name LIKE '%fiyat%' OR column_name LIKE '%tutar%')
            ORDER BY 1
            """);
        var yasak = await _vt.SatirlarAsync($"""
            SELECT table_name || '.' || column_name || ' ' || data_type FROM information_schema.columns
            WHERE table_schema IN ({SemaListesi}) AND data_type IN ('real', 'double precision', 'money')
            """);

        Assert.Equal(["partiler.alis_fiyati|numeric|18|2", "urunler.satis_fiyati|numeric|18|2"], para);
        Assert.Empty(yasak);
    }

    [Fact]
    public async Task Beklenen_Butun_Check_Kurallari_Veritabaninda_Var()
    {
        var kurallar = await _vt.SatirlarAsync($"""
            SELECT conname || '|' || pg_get_constraintdef(oid) FROM pg_constraint
            WHERE contype = 'c' AND connamespace IN (SELECT oid FROM pg_namespace WHERE nspname IN ({SemaListesi}))
            ORDER BY conname
            """);

        Assert.Contains("ck_hareketler_miktar_pozitif|CHECK ((miktar > 0))", kurallar);
        Assert.Contains("ck_partiler_miktar_negatif_degil|CHECK ((miktar >= 0))", kurallar);
        Assert.Contains("ck_partiler_alis_fiyati_negatif_degil|CHECK ((alis_fiyati >= (0)::numeric))", kurallar);
        Assert.Contains("ck_urunler_satis_fiyati_negatif_degil|CHECK ((satis_fiyati >= (0)::numeric))", kurallar);
        Assert.Contains("ck_urunler_kritik_stok_seviyesi_negatif_degil|CHECK ((kritik_stok_seviyesi >= 0))", kurallar);
        Assert.Contains(kurallar, k => k.StartsWith("ck_kullanicilar_kullanici_adi_kucuk_harf|", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Butun_Yabanci_Anahtarlar_Restrict_Ve_Her_Birinin_Indeksi_Var()
    {
        var anahtarlar = await _vt.SatirlarAsync($"""
            SELECT c.conname || '|' || c.confdeltype::text || '|' ||
                   (EXISTS (SELECT 1 FROM pg_index i WHERE i.indrelid = c.conrelid AND i.indkey[0] = c.conkey[1]))::text
            FROM pg_constraint c
            WHERE c.contype = 'f' AND c.connamespace IN (SELECT oid FROM pg_namespace WHERE nspname IN ({SemaListesi}))
            ORDER BY c.conname
            """);

        Assert.Equal(4, anahtarlar.Count);
        Assert.All(anahtarlar, a => Assert.EndsWith("|r|true", a));
    }

    [Fact]
    public async Task Benzersiz_Indeksler_Veritabaninda_Var()
    {
        var benzersiz = await _vt.SatirlarAsync($"""
            SELECT indexname FROM pg_indexes
            WHERE schemaname IN ({SemaListesi}) AND indexdef LIKE 'CREATE UNIQUE INDEX%' AND indexname NOT LIKE 'pk_%'
            ORDER BY indexname
            """);

        Assert.Equal(
            ["ix_denetim_kayitlari_sira", "ix_karekod_kutulari_gtin_seri_no", "ix_kullanicilar_kullanici_adi", "ix_partiler_urun_id_parti_no_son_kullanma_tarihi", "ix_urunler_barkod"],
            benzersiz);
    }

    [Fact]
    public async Task Isaretli_Miktar_Veritabaninin_Hesapladigi_Kalici_Sutun()
    {
        Assert.Equal(
            ["ALWAYS| CASE WHEN ((tur)::text = ANY ((ARRAY['MalKabul'::character varying, 'IadeAlma'::character varying, 'SayimFazlasi'::character varying, 'TakasGirisi'::character varying])::text[])) THEN miktar ELSE (- miktar) END"],
            await _vt.SatirlarAsync("""
                SELECT is_generated || '|' || regexp_replace(generation_expression, '\s+', ' ', 'g') FROM information_schema.columns
                WHERE table_schema = 'stok' AND table_name = 'hareketler' AND column_name = 'isaretli_miktar'
                """));
    }

    [Fact]
    public async Task Ayni_Anda_Duzenlenen_Kayitlarda_Xmin_Esszamanlilik_Belirteci_Var()
    {
        await using var baglam = _vt.YeniBaglam();

        var belirtecli = baglam.Model.GetEntityTypes()
            .Where(t => t.GetProperties().Any(p => p.IsConcurrencyToken && p.GetColumnName() == "xmin"))
            .Select(t => t.GetTableName())
            .Distinct()
            .OrderBy(a => a)
            .ToList();

        Assert.Equal(["giden_mesajlar", "hastalar", "hesaplar", "kasa_oturumlari", "kullanicilar", "partiler", "receteler", "satislar", "sut_duyurulari", "urunler"], belirtecli);
    }

    private async Task SemalariSilAsync()
    {
        Npgsql.NpgsqlConnection.ClearAllPools();
        await _vt.KomutAsync("DROP SCHEMA IF EXISTS kimlik, katalog, stok, satis, cari, mesaj, kural, recete, its CASCADE; DROP TABLE IF EXISTS public.\"__EFMigrationsHistory\";");
    }
}
