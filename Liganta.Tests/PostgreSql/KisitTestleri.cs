using System.Globalization;
using Liganta.Core.Arayuzler;
using Liganta.Core.Kimlik;
using Liganta.Core.Stok;
using Liganta.Core.Urunler;
using Npgsql;

namespace Liganta.Tests.PostgreSql;

[Collection(PostgreSqlKoleksiyonu.Ad)]
[Trait("Kategori", "PostgreSql")]
public sealed class KisitTestleri : IAsyncLifetime
{
    private const string Parola = "Deneme2026";

    private readonly PostgreSqlVeritabani _vt;
    private Guid _urunId;
    private Guid _partiId;

    public KisitTestleri(PostgreSqlVeritabani vt)
    {
        _vt = vt;
    }

    public async Task InitializeAsync()
    {
        await _vt.TemizleAsync();
        await using var baglam = _vt.YeniBaglam();
        var urun = new IlacDisiUrun("Bepanthen Krem 30 g", new Barkod("8699504010015"), 150m, 20, 2, UrunKategorisi.Diger);
        var parti = new StokPartisi(urun.Id, "LOT1", new DateOnly(2028, 1, 31), 5, 90m, DateTime.UtcNow);
        baglam.Urunler.Add(urun);
        baglam.StokPartileri.Add(parti);
        baglam.KarekodKutulari.Add(new KarekodKutu(new Barkod("8699504010015"), "SN1", "LOT1", new DateOnly(2028, 1, 31), parti.Id));
        baglam.StokHareketleri.Add(new StokHareketi(urun.Id, parti.Id, StokHareketTuru.MalKabul, 5, DateTime.UtcNow, "açılış"));
        await baglam.SaveChangesAsync();
        _urunId = urun.Id;
        _partiId = parti.Id;
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task<PostgresException> ReddedilirAsync(string sql)
    {
        var hata = await Assert.ThrowsAsync<PostgresException>(() => _vt.KomutAsync(sql));
        return hata;
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public async Task Stok_Hareketinde_Sifir_Ya_Da_Eksi_Miktar_Veritabaninda_Reddedilir(int miktar)
    {
        var hata = await ReddedilirAsync($"INSERT INTO stok.hareketler (id, urun_id, stok_partisi_id, tur, miktar, tarih) VALUES ('{Guid.NewGuid()}', '{_urunId}', '{_partiId}', 'Satis', {miktar}, now())");

        Assert.Contains(hata.SqlState, new[] { PostgresErrorCodes.CheckViolation, PostgresErrorCodes.NumericValueOutOfRange });
        Assert.Equal(1L, await _vt.TekDegerAsync<long>("SELECT count(*) FROM stok.hareketler"));
    }

    [Fact]
    public async Task Parti_Miktari_Eksiye_Dusurulemez_Ama_Sifir_Olabilir()
    {
        var hata = await ReddedilirAsync($"UPDATE stok.partiler SET miktar = -1 WHERE id = '{_partiId}'");
        await _vt.KomutAsync($"UPDATE stok.partiler SET miktar = 0 WHERE id = '{_partiId}'");

        Assert.Equal("ck_partiler_miktar_negatif_degil", hata.ConstraintName);
        Assert.Equal(0, await _vt.TekDegerAsync<int>("SELECT miktar FROM stok.partiler"));
    }

    [Theory]
    [InlineData("katalog.urunler", "satis_fiyati", "ck_urunler_satis_fiyati_negatif_degil")]
    [InlineData("stok.partiler", "alis_fiyati", "ck_partiler_alis_fiyati_negatif_degil")]
    public async Task Eksi_Fiyat_Veritabaninda_Reddedilir_Sifir_Fiyat_Kabul_Edilir(string tablo, string sutun, string kural)
    {
        var hata = await ReddedilirAsync($"UPDATE {tablo} SET {sutun} = -0.01");
        await _vt.KomutAsync($"UPDATE {tablo} SET {sutun} = 0");

        Assert.Equal(kural, hata.ConstraintName);
        Assert.Equal(0m, await _vt.TekDegerAsync<decimal>($"SELECT {sutun} FROM {tablo}"));
    }

    [Fact]
    public async Task Para_Sutunu_Kurusu_Ikiden_Fazla_Haneyi_Yuvarlar_Ve_En_Buyuk_Tutari_Tasir()
    {
        await _vt.KomutAsync("UPDATE katalog.urunler SET satis_fiyati = 12.345");
        Assert.Equal(12.35m, await _vt.TekDegerAsync<decimal>("SELECT satis_fiyati FROM katalog.urunler"));
        await _vt.KomutAsync("UPDATE katalog.urunler SET satis_fiyati = 12.344");
        Assert.Equal(12.34m, await _vt.TekDegerAsync<decimal>("SELECT satis_fiyati FROM katalog.urunler"));

        await _vt.KomutAsync("UPDATE katalog.urunler SET satis_fiyati = 9999999999999999.99");
        Assert.Equal(9999999999999999.99m, await _vt.TekDegerAsync<decimal>("SELECT satis_fiyati FROM katalog.urunler"));
        var tasma = await ReddedilirAsync("UPDATE katalog.urunler SET satis_fiyati = 10000000000000000.00");
        Assert.Equal(PostgresErrorCodes.NumericValueOutOfRange, tasma.SqlState);
    }

    [Fact]
    public async Task Ayni_Karekodlu_Kutu_Ikinci_Kez_Eklenemez()
    {
        var hata = await ReddedilirAsync($"INSERT INTO stok.karekod_kutulari (id, gtin, seri_no, parti_no, son_kullanma_tarihi, stok_partisi_id, durum) VALUES ('{Guid.NewGuid()}', '08699504010015', 'SN1', 'LOT1', '2028-01-31', '{_partiId}', 'Stokta')");

        Assert.Equal(PostgresErrorCodes.UniqueViolation, hata.SqlState);
        Assert.Equal("ix_karekod_kutulari_gtin_seri_no", hata.ConstraintName);
        Assert.Equal(1L, await _vt.TekDegerAsync<long>("SELECT count(*) FROM stok.karekod_kutulari"));
    }

    [Fact]
    public async Task Ayni_Karekod_Serviste_Ikinci_Kez_Okutulunca_Tekrar_Uyarisi_Verir_Ve_Stok_Artmaz()
    {
        await using var kasa = await EczaciGirmisBilgisayarAsync();
        var karekod = "01086995040100151728013110LOT1\u001D21SN1";

        await Assert.ThrowsAsync<Core.Stok.Hatalar.KarekodTekrarHatasi>(() => kasa.CalistirAsync<IStokServisi, StokGirisSonucu>(s => s.KarekodlaGirisYapAsync(karekod, 90m)));

        Assert.Equal(5, await _vt.TekDegerAsync<int>("SELECT miktar FROM stok.partiler"));
    }

    [Theory]
    [InlineData("DELETE FROM katalog.urunler")]
    [InlineData("DELETE FROM stok.partiler")]
    public async Task Hareketi_Ya_Da_Partisi_Olan_Kayit_Silinemez(string sql)
    {
        var hata = await ReddedilirAsync(sql);

        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, hata.SqlState);
        Assert.Equal(1L, await _vt.TekDegerAsync<long>("SELECT count(*) FROM katalog.urunler"));
        Assert.Equal(1L, await _vt.TekDegerAsync<long>("SELECT count(*) FROM stok.partiler"));
    }

    [Theory]
    [InlineData("Ayse")]
    [InlineData("AYSE")]
    [InlineData("ayşe")]
    [InlineData("i̇smail")]
    [InlineData("ısmail")]
    [InlineData("ayse yilmaz")]
    [InlineData(".ayse")]
    [InlineData("ayse..yilmaz")]
    [InlineData("")]
    public async Task Kurala_Uymayan_Kullanici_Adi_Veritabaninda_Reddedilir(string ad)
    {
        var hata = await ReddedilirAsync($"INSERT INTO kimlik.kullanicilar (id, kullanici_adi, ad_soyad, rol, parola_ozeti, aktif, olusturma_tarihi, hatali_giris_sayisi) VALUES ('{Guid.NewGuid()}', '{ad}', 'Deneme', 1, 'x', true, now(), 0)");

        Assert.Equal(PostgresErrorCodes.CheckViolation, hata.SqlState);
        Assert.Equal("ck_kullanicilar_kullanici_adi_kucuk_harf", hata.ConstraintName);
    }

    [Fact]
    public async Task Ayni_Kullanici_Adi_Veritabaninda_Iki_Kez_Acilamaz()
    {
        await _vt.KomutAsync($"INSERT INTO kimlik.kullanicilar (id, kullanici_adi, ad_soyad, rol, parola_ozeti, aktif, olusturma_tarihi, hatali_giris_sayisi) VALUES ('{Guid.NewGuid()}', 'ayse.yilmaz', 'Ayşe', 1, 'x', true, now(), 0)");

        var hata = await ReddedilirAsync($"INSERT INTO kimlik.kullanicilar (id, kullanici_adi, ad_soyad, rol, parola_ozeti, aktif, olusturma_tarihi, hatali_giris_sayisi) VALUES ('{Guid.NewGuid()}', 'ayse.yilmaz', 'Ayşe 2', 1, 'x', true, now(), 0)");

        Assert.Equal(PostgresErrorCodes.UniqueViolation, hata.SqlState);
    }

    [Theory]
    [InlineData("ayse.yilmaz")]
    [InlineData("AYSE.YILMAZ")]
    [InlineData("Ayse.Yilmaz")]
    [InlineData("  ayse.yilmaz  ")]
    [InlineData("AYSE.YİLMAZ")]
    public async Task Eczaci_Ayni_Kullanici_Adini_Buyuk_Kucuk_Harf_Ya_Da_Turkce_I_Farkiyla_Ikinci_Kez_Acamaz(string ikinciAd)
    {
        await using var eczaneBilgisayari = await EczaciGirmisBilgisayarAsync();
        var ilk = await eczaneBilgisayari.CalistirAsync<IKullaniciYonetimServisi, KullaniciIslemSonucu>(s => s.EkleAsync(new YeniKullaniciBilgisi("Ayşe Yılmaz", "ayse.yilmaz", Rol.Kalfa, Parola, Parola)));
        Assert.True(ilk.Basarili, ilk.Mesaj);

        var ikinci = await eczaneBilgisayari.CalistirAsync<IKullaniciYonetimServisi, KullaniciIslemSonucu>(s => s.EkleAsync(new YeniKullaniciBilgisi("Ayşe Yılmaz 2", ikinciAd, Rol.Kalfa, Parola, Parola)));

        Assert.False(ikinci.Basarili);
        Assert.Contains("Ayşe Yılmaz", string.Join(" ", ikinci.Hatalar.Hatalar.Select(h => h.Mesaj)));
        Assert.Equal(1L, await _vt.TekDegerAsync<long>("SELECT count(*) FROM kimlik.kullanicilar WHERE kullanici_adi = 'ayse.yilmaz'"));
    }

    [Theory]
    [InlineData("Ayşe.Çağlar", "ayse.caglar")]
    [InlineData("ısmail.öztürk", "ismail.ozturk")]
    public async Task Turkce_Harfli_Kullanici_Adi_Sadelestirilerek_Kaydedilir_Ad_Soyad_Degismez(string ad, string kaydedilen)
    {
        await using var eczaneBilgisayari = await EczaciGirmisBilgisayarAsync();

        var sonuc = await eczaneBilgisayari.CalistirAsync<IKullaniciYonetimServisi, KullaniciIslemSonucu>(s => s.EkleAsync(new YeniKullaniciBilgisi("Ayşe Çağlar Öztürk", ad, Rol.Kalfa, Parola, Parola)));

        Assert.True(sonuc.Basarili);
        Assert.Equal(["Ayşe Çağlar Öztürk"], await _vt.SatirlarAsync($"SELECT ad_soyad FROM kimlik.kullanicilar WHERE kullanici_adi = '{kaydedilen}'"));
    }

    [Theory]
    [InlineData("ayşe yılmaz")]
    [InlineData("ayse😀")]
    public async Task Bosluk_Ya_Da_Emoji_Iceren_Kullanici_Adi_Yol_Gosteren_Mesajla_Reddedilir(string ad)
    {
        await using var eczaneBilgisayari = await EczaciGirmisBilgisayarAsync();

        var sonuc = await eczaneBilgisayari.CalistirAsync<IKullaniciYonetimServisi, KullaniciIslemSonucu>(s => s.EkleAsync(new YeniKullaniciBilgisi("Deneme Kişi", ad, Rol.Kalfa, Parola, Parola)));

        Assert.False(sonuc.Basarili);
        Assert.Contains("Örnek", string.Join(" ", sonuc.Hatalar.Hatalar.Select(h => h.Mesaj)));
    }

    [Theory]
    [InlineData("tr-TR")]
    [InlineData("en-US")]
    [InlineData("")]
    public async Task Buyuk_Harfle_Ya_Da_Turkce_Buyuk_I_Ile_Yazilan_Kullanici_Adiyla_Her_Kulturde_Giris_Yapilir(string kultur)
    {
        await using var eczaneBilgisayari = await EczaciGirmisBilgisayarAsync();
        await eczaneBilgisayari.CalistirAsync<IKullaniciYonetimServisi, KullaniciIslemSonucu>(s => s.EkleAsync(new YeniKullaniciBilgisi("İsmail Işık", "ismail.isik", Rol.Kalfa, Parola, Parola)));
        var onceki = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(kultur);
        try
        {
            foreach (var yazilis in new[] { "ismail.isik", "ISMAIL.ISIK", "İSMAİL.ISIK", "Ismail.Isik" })
            {
                await using var kasa = new Bilgisayar(_vt);
                var sonuc = await kasa.CalistirAsync<IGirisServisi, GirisSonucu>(s => s.GirisYapAsync(yazilis, Parola));
                Assert.True(sonuc.Basarili, $"{yazilis} ({kultur}): {sonuc.HataMesaji}");
                Assert.Equal("ismail.isik", sonuc.Oturum!.KullaniciAdi);
            }
        }
        finally
        {
            CultureInfo.CurrentCulture = onceki;
        }
    }

    private async Task<Bilgisayar> EczaciGirmisBilgisayarAsync()
    {
        await using (var baglam = _vt.YeniBaglam())
        {
            var ozet = new Pbkdf2ParolaOzetleyici(Bilgisayar.TestParolaTekrari).Ozetle(Parola);
            baglam.Kullanicilar.Add(new Kullanici("eczaci", "Yakup Buhan", Rol.Eczaci, ozet, DateTime.UtcNow));
            await baglam.SaveChangesAsync();
        }
        var bilgisayar = new Bilgisayar(_vt);
        await bilgisayar.GirisAsync("eczaci", Parola);
        return bilgisayar;
    }
}
