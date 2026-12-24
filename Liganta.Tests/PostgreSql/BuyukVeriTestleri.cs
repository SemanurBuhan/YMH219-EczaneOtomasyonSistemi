using System.Diagnostics;
using Liganta.Core.AnaSayfa;
using Liganta.Core.Arayuzler;
using Liganta.Core.Denetim;
using Liganta.Core.Urunler;
using Liganta.Data.Repolar;

namespace Liganta.Tests.PostgreSql;

[Collection(PostgreSqlKoleksiyonu.Ad)]
[Trait("Kategori", "PostgreSql")]
public sealed class BuyukVeriTestleri : IAsyncLifetime
{
    private const int UrunSayisi = 100_000;
    private const int HareketSayisi = 1_000_000;
    private static readonly TimeSpan HazirlikZamanAsimi = TimeSpan.FromMinutes(15);
    private const string YuklenenTablolar = "'katalog.urunler'::regclass, 'stok.partiler'::regclass, 'stok.hareketler'::regclass, 'stok.karekod_kutulari'::regclass, 'kimlik.denetim_kayitlari'::regclass";

    private readonly PostgreSqlVeritabani _vt;

    public BuyukVeriTestleri(PostgreSqlVeritabani vt)
    {
        _vt = vt;
    }

    public async Task InitializeAsync()
    {
        if (await _vt.TekDegerAsync<long>("SELECT count(*) FROM stok.hareketler") == HareketSayisi
            && await _vt.TekDegerAsync<long>("SELECT count(*) FROM katalog.urunler") == UrunSayisi)
        {
            return;
        }
        await _vt.TemizleAsync();
        var indeksler = await _vt.SatirlarAsync($"""
            SELECT format('%I.%I', n.nspname, c.relname), pg_get_indexdef(c.oid)
            FROM pg_index x
            JOIN pg_class c ON c.oid = x.indexrelid
            JOIN pg_namespace n ON n.oid = c.relnamespace
            WHERE x.indrelid IN ({YuklenenTablolar})
              AND NOT EXISTS (SELECT 1 FROM pg_constraint k WHERE k.conindid = x.indexrelid)
            ORDER BY 1
            """);
        var anahtarlar = await _vt.SatirlarAsync($"""
            SELECT conrelid::regclass::text, quote_ident(conname), pg_get_constraintdef(oid)
            FROM pg_constraint
            WHERE contype = 'f' AND conrelid IN ({YuklenenTablolar})
            ORDER BY 1, 2
            """);
        var kaldir = string.Concat(
            anahtarlar.Select(s => s.Split('|')).Select(a => $"ALTER TABLE {a[0]} DROP CONSTRAINT {a[1]};\n")
                .Concat(indeksler.Select(s => $"DROP INDEX {s.Split('|')[0]};\n")));
        var kur = string.Concat(
            indeksler.Select(s => $"{s.Split('|', 2)[1]};\n")
                .Concat(anahtarlar.Select(s => s.Split('|', 3)).Select(a => $"ALTER TABLE {a[0]} ADD CONSTRAINT {a[1]} {a[2]};\n")));
        await _vt.KomutAsync(kaldir + $$"""
            INSERT INTO katalog.urunler (id, ad, barkod, satis_fiyati, kdv_orani, kritik_stok_seviyesi, aktif, tur, etken_madde, atc_kodu, recete_turu, receteli)
            SELECT gen_random_uuid(),
                   (ARRAY['Parol','İbuprofen','Arveles','Çörekotu','Şurup','Işık','Ğ Test'])[1 + i % 7] || ' ' || i || ' mg',
                   p || ((10 - (SELECT sum(substr(p, k, 1)::int * CASE WHEN k % 2 = 0 THEN 3 ELSE 1 END) FROM generate_series(1, 12) k) % 10) % 10),
                   (i % 5000) + 0.99, 10, i % 20, true, 'ilac', 'Etken ' || (i % 300), 'N02BE01', 'Normal', i % 2 = 0
            FROM (SELECT i, '869' || lpad(i::text, 9, '0') AS p FROM generate_series(1, {{UrunSayisi}}) i) s;
            CREATE TEMP TABLE u AS SELECT id, row_number() OVER () AS n FROM katalog.urunler;
            INSERT INTO stok.partiler (id, urun_id, parti_no, son_kullanma_tarihi, miktar, alis_fiyati, giris_tarihi)
            SELECT gen_random_uuid(), u.id, 'L' || u.n || '-' || j, current_date + ((u.n * 7 + j * 31) % 900 - 30)::int, 0, 5.50, now() - interval '400 days'
            FROM u CROSS JOIN generate_series(1, 2) j WHERE j = 1 OR u.n % 5 = 0;
            CREATE TEMP TABLE p AS SELECT id, urun_id, row_number() OVER () AS n FROM stok.partiler;
            INSERT INTO stok.hareketler (id, urun_id, stok_partisi_id, tur, miktar, tarih, aciklama)
            SELECT gen_random_uuid(), p.urun_id, p.id,
                   CASE WHEN h.i % 4 = 0 THEN 'Satis' ELSE 'MalKabul' END, 1 + h.i % 3,
                   now() - make_interval(mins => h.i % 525600), 'üretilmiş'
            FROM generate_series(1, {{HareketSayisi}}) h(i)
            JOIN p ON p.n = 1 + (h.i::bigint * 7919) % (SELECT count(*) FROM p);
            UPDATE stok.partiler sp SET miktar = greatest(0, t.toplam) FROM (SELECT stok_partisi_id, sum(isaretli_miktar) AS toplam FROM stok.hareketler GROUP BY stok_partisi_id) t WHERE t.stok_partisi_id = sp.id;
            INSERT INTO stok.karekod_kutulari (id, gtin, seri_no, parti_no, son_kullanma_tarihi, stok_partisi_id, durum)
            SELECT gen_random_uuid(), '0' || x.barkod, 'SN' || p.n, sp.parti_no, sp.son_kullanma_tarihi, sp.id, 'Stokta'
            FROM p JOIN stok.partiler sp ON sp.id = p.id JOIN katalog.urunler x ON x.id = p.urun_id
            WHERE p.n % 2 = 0;
            INSERT INTO kimlik.denetim_kayitlari (id, tarih, kullanici_id, kullanici_adi, islem, aciklama, sira, onceki_ozet, ozet, ozet_surumu)
            SELECT gen_random_uuid(), now() - make_interval(mins => i), NULL, CASE WHEN i % 3 = 0 THEN 'kalfa' ELSE 'eczaci' END, i % 10, 'üretilmiş', i, '', '', 1
            FROM generate_series(1, 200000) i;
            """ + kur + "ANALYZE;", HazirlikZamanAsimi);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private static string OrnekBarkod()
    {
        const string onEk = "869000050000";
        return onEk + Barkod.KontrolHanesiHesapla(onEk);
    }

    private async Task<string> PlanAsync(string sql) => string.Join("\n", await _vt.SatirlarAsync("EXPLAIN " + sql));

    [Fact]
    public async Task Uretilen_Veri_Beklenen_Buyuklukte()
    {
        Assert.Equal((long)UrunSayisi, await _vt.TekDegerAsync<long>("SELECT count(*) FROM katalog.urunler"));
        Assert.Equal((long)HareketSayisi, await _vt.TekDegerAsync<long>("SELECT count(*) FROM stok.hareketler"));
    }

    [Theory]
    [InlineData("SELECT * FROM stok.hareketler WHERE urun_id = '{0}' AND tarih >= now() - interval '30 days' ORDER BY tarih", "ix_hareketler_urun_id_tarih")]
    [InlineData("SELECT * FROM stok.partiler WHERE urun_id = '{0}' AND miktar > 0 ORDER BY son_kullanma_tarihi", "ix_partiler_urun_id_parti_no_son_kullanma_tarihi")]
    [InlineData("SELECT sum(miktar) FROM stok.partiler WHERE urun_id = '{0}'", "ix_partiler_urun_id_parti_no_son_kullanma_tarihi")]
    [InlineData("SELECT * FROM katalog.urunler WHERE barkod = '{1}'", "ix_urunler_barkod")]
    [InlineData("SELECT * FROM stok.karekod_kutulari WHERE gtin = '{2}' AND seri_no = 'SN1'", "ix_karekod_kutulari_gtin_seri_no")]
    [InlineData("SELECT * FROM stok.partiler WHERE miktar > 0 AND son_kullanma_tarihi <= current_date + 3 ORDER BY son_kullanma_tarihi", "ix_partiler_son_kullanma_tarihi")]
    [InlineData("SELECT * FROM kimlik.denetim_kayitlari WHERE tarih >= now() - interval '1 day' ORDER BY tarih DESC LIMIT 500", "ix_denetim_kayitlari_tarih")]
    [InlineData("SELECT * FROM kimlik.denetim_kayitlari WHERE kullanici_adi = 'kalfa' ORDER BY tarih DESC LIMIT 500", "ix_denetim_kayitlari_tarih")]
    public async Task Sik_Kullanilan_Sorgular_Indeks_Kullanir_Ve_Tablo_Taramaz(string sablon, string indeks)
    {
        var urunId = await _vt.TekDegerAsync<Guid>("SELECT urun_id FROM stok.partiler ORDER BY urun_id LIMIT 1 OFFSET 5000");

        var barkod = OrnekBarkod();
        var plan = await PlanAsync(string.Format(System.Globalization.CultureInfo.InvariantCulture, sablon, urunId, barkod, "0" + barkod));

        Assert.Contains(indeks, plan);
        Assert.DoesNotContain("Seq Scan on hareketler", plan);
        Assert.DoesNotContain("Seq Scan on partiler", plan);
    }

    [Fact]
    public async Task Urun_Ekraninin_Ve_Ana_Sayfanin_Veri_Sorgulari_Makul_Surede_Biter()
    {
        var urunId = await _vt.TekDegerAsync<Guid>("SELECT urun_id FROM stok.partiler ORDER BY urun_id LIMIT 1 OFFSET 777");
        await using var baglam = _vt.YeniBaglam();
        var urunler = new UrunRepository(baglam);
        var stok = new StokRepository(baglam);
        var sure = Stopwatch.StartNew();

        var hareketler = await stok.HareketleriGetirAsync(urunId);
        var hareketSuresi = sure.Elapsed;
        sure.Restart();
        var partiler = await stok.UrununPartileriniGetirAsync(urunId);
        var bulunan = await urunler.BarkodlaBulAsync(new Barkod(OrnekBarkod()));
        var noktaSorgulari = sure.Elapsed;
        sure.Restart();
        var miadi = await stok.MiadiYaklasanPartileriGetirAsync(DateOnly.FromDateTime(DateTime.Today).AddDays(30));
        var toplamlar = await stok.UrunlerinToplamMiktarlariniGetirAsync();
        var ozetSorgulari = sure.Elapsed;
        sure.Restart();
        var tumUrunler = await urunler.ListeleAsync(false);
        var listeSuresi = sure.Elapsed;

        Assert.NotEmpty(hareketler);
        Assert.NotNull(bulunan);
        Assert.NotEmpty(miadi);
        Assert.Equal(UrunSayisi, tumUrunler.Count);
        Assert.True(toplamlar.Count > 0);
        Assert.True(hareketSuresi < TimeSpan.FromSeconds(1), $"Ürün hareketleri {hareketSuresi.TotalMilliseconds:N0} ms sürdü.");
        Assert.True(noktaSorgulari < TimeSpan.FromSeconds(1), $"Parti ve barkod sorguları {noktaSorgulari.TotalMilliseconds:N0} ms sürdü.");
        Assert.True(ozetSorgulari < TimeSpan.FromSeconds(5), $"Miadı yaklaşan ve toplam miktar {ozetSorgulari.TotalMilliseconds:N0} ms sürdü.");
        Assert.True(listeSuresi < TimeSpan.FromSeconds(10), $"100.000 ürünlük liste {listeSuresi.TotalMilliseconds:N0} ms sürdü.");
        Assert.NotNull(partiler);
    }

    [Fact]
    public async Task Ana_Sayfa_Ozeti_Yuz_Bin_Urunle_Makul_Surede_Hazirlanir()
    {
        await using var bilgisayar = new Bilgisayar(_vt);
        await bilgisayar.CalistirAsync<IAnaSayfaOzetServisi, AnaSayfaOzeti>(s => s.OzetGetirAsync());
        var sure = Stopwatch.StartNew();

        var ozet = await bilgisayar.CalistirAsync<IAnaSayfaOzetServisi, AnaSayfaOzeti>(s => s.OzetGetirAsync());

        sure.Stop();
        Assert.True(ozet.Stok.MiadiYaklasanPartiSayisi > 1000);
        Assert.True(ozet.Isler.Count > 0);
        Assert.True(sure.Elapsed < TimeSpan.FromSeconds(8), $"Ana sayfa özeti {sure.Elapsed.TotalSeconds:N1} sn sürdü.");
    }
}
