using System.Globalization;
using Liganta.Core.AnaSayfa;
using Liganta.Core.Karekod;
using Liganta.Core.Stok;
using Liganta.Core.Urunler;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.AnaSayfa;

public class AnaSayfaOzetServisiTestleri
{
    private static readonly DateTime Simdi = new(2026, 12, 18, 10, 0, 0);
    private static readonly DateOnly Bugun = new(2026, 12, 18);
    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    private readonly SahteUrunRepository _urunler = new();
    private readonly SahteStokRepository _stok = new();
    private readonly AnaSayfaOzetServisi _servis;
    private int _sayac;

    public AnaSayfaOzetServisiTestleri()
    {
        var saat = new SabitSaat(Simdi);
        var stokServisi = new StokServisi(_urunler, _stok, new KarekodCozucu(), saat);
        _servis = new AnaSayfaOzetServisi(stokServisi, _urunler, saat);
    }

    private IlacDisiUrun UrunEkle(string ad, decimal fiyat = 100m, int kritik = 0, bool aktif = true)
    {
        var onEk = (200000000000L + _sayac++).ToString();
        var urun = new IlacDisiUrun(ad, new Barkod(onEk + Barkod.KontrolHanesiHesapla(onEk)), fiyat, 20, kritik, UrunKategorisi.Diger);
        if (!aktif)
        {
            urun.Pasiflestir();
        }
        _urunler.Urunler.Add(urun);
        return urun;
    }

    private void PartiEkle(Urun urun, int miktar, int sktGun, string partiNo = "L1")
        => _stok.Partiler.Add(new StokPartisi(urun.Id, partiNo, Bugun.AddDays(sktGun), miktar, 50m, new DateTime(2026, 1, 1)));

    [Fact]
    public async Task F30_Bos_Eczanede_Ozet_Sifirdir_Ve_Is_Yoktur()
    {
        var ozet = await _servis.OzetGetirAsync();

        Assert.Equal(0, ozet.Stok.ToplamUrunSayisi);
        Assert.Equal(0, ozet.Stok.KritikStokUrunSayisi);
        Assert.Equal(0, ozet.Stok.MiadiYaklasanKutuSayisi);
        Assert.Equal(0m, ozet.Stok.MiadiYaklasanToplamDeger);
        Assert.Empty(ozet.Isler);
        Assert.Equal(0, ozet.IsSayisi);
    }

    [Fact]
    public async Task F30_Isi_Olmayan_Gun_Metni_Bekleyen_Is_Yok_Der()
    {
        var urun = UrunEkle("Sağlam Ürün", kritik: 2);
        PartiEkle(urun, 10, 400);

        var ozet = await _servis.OzetGetirAsync();

        Assert.Equal("Bugün bekleyen iş yok.", ozet.IsSayisiMetni);
    }

    [Fact]
    public async Task F30_Is_Varken_Gun_Metni_Is_Sayisini_Soyler()
    {
        var urun = UrunEkle("Kritik Ürün", kritik: 5);
        PartiEkle(urun, 1, 400);

        var ozet = await _servis.OzetGetirAsync();

        Assert.Equal("Bugün sizi 1 iş bekliyor.", ozet.IsSayisiMetni);
    }

    [Fact]
    public async Task F30_Kritik_Ve_Tukenen_Sayilari_Stok_Ekranindaki_Gibi_Ayri_Sayilir()
    {
        var altinda = UrunEkle("Altında", kritik: 5);
        PartiEkle(altinda, 4, 400);
        var esitte = UrunEkle("Eşitte", kritik: 5);
        PartiEkle(esitte, 5, 400);
        UrunEkle("Stoksuz", kritik: 3);
        UrunEkle("Kritiksiz", kritik: 0);

        var ozet = await _servis.StokOzetiGetirAsync();

        Assert.Equal(1, ozet.KritikStokUrunSayisi);
        Assert.Equal(2, ozet.TukenenUrunSayisi);
        Assert.Equal("1 kritik, 2 tükenmiş", ozet.KritikVeTukenenMetni);
        Assert.Equal(4, ozet.ToplamUrunSayisi);
    }

    [Fact]
    public async Task F30_Toplam_Urun_Sayisi_Pasif_Urunleri_Saymaz()
    {
        UrunEkle("Aktif");
        UrunEkle("Pasif", aktif: false);

        var ozet = await _servis.StokOzetiGetirAsync();

        Assert.Equal(1, ozet.ToplamUrunSayisi);
    }

    [Fact]
    public async Task F30_Miadi_60_Gun_Icinde_Dolan_Kutular_Ve_Degeri_Hesaplanir()
    {
        var a = UrunEkle("A İlacı", fiyat: 100m);
        var b = UrunEkle("B İlacı", fiyat: 25.50m);
        PartiEkle(a, 3, 30);
        PartiEkle(b, 2, 60, "L2");
        PartiEkle(a, 9, 61, "L3");

        var ozet = await _servis.StokOzetiGetirAsync();

        Assert.Equal(5, ozet.MiadiYaklasanKutuSayisi);
        Assert.Equal(2, ozet.MiadiYaklasanPartiSayisi);
        Assert.Equal(351m, ozet.MiadiYaklasanToplamDeger);
        Assert.Equal(60, ozet.MiadGunu);
    }

    [Fact]
    public async Task F30_Miad_Isi_Kutu_Sayisini_Ve_Degeri_Basliga_Ve_Aciklamaya_Yazar()
    {
        var a = UrunEkle("A İlacı", fiyat: 100m);
        PartiEkle(a, 3, 30);

        var isler = await _servis.IlgilenilecekIsleriGetirAsync();

        var is1 = Assert.Single(isler);
        Assert.Equal(IlgilenilecekIsTuru.MiadiYaklasan, is1.Tur);
        Assert.Equal(3, is1.Adet);
        Assert.Contains("3 kutunun miadı 60 gün içinde doluyor", is1.Baslik);
        Assert.Contains(300m.ToString("C2", Turkce), is1.Aciklama);
        Assert.Contains("A İlacı", is1.Aciklama);
        Assert.Contains("miadına 30 gün kaldı", is1.Aciklama);
        Assert.Equal(AnaSayfaOzetServisi.ListeyiAcMetni, is1.BaglantiMetni);
    }

    [Fact]
    public async Task F30_Miadi_15_Gun_Ya_Da_Daha_Az_Kalan_Parti_Yuksek_Onemlidir()
    {
        var a = UrunEkle("A İlacı");
        PartiEkle(a, 1, 15);

        var isler = await _servis.IlgilenilecekIsleriGetirAsync();

        Assert.Equal(IsOnemi.Yuksek, Assert.Single(isler).Onem);
    }

    [Fact]
    public async Task F30_Miadi_16_Gun_Kalan_Parti_Orta_Onemlidir()
    {
        var a = UrunEkle("A İlacı");
        PartiEkle(a, 1, 16);

        var isler = await _servis.IlgilenilecekIsleriGetirAsync();

        Assert.Equal(IsOnemi.Orta, Assert.Single(isler).Onem);
    }

    [Fact]
    public async Task F30_Miadi_Bugun_Dolan_Parti_Aciklamada_Bugun_Doluyor_Der()
    {
        var a = UrunEkle("A İlacı");
        PartiEkle(a, 1, 0);

        var isler = await _servis.IlgilenilecekIsleriGetirAsync();

        Assert.Contains("miadı bugün doluyor", Assert.Single(isler).Aciklama);
    }

    [Fact]
    public async Task F30_Tukenen_Urun_Ayri_Ve_Yuksek_Onemli_Istir()
    {
        UrunEkle("Biten Ürün", kritik: 4);

        var isler = await _servis.IlgilenilecekIsleriGetirAsync();

        var is1 = Assert.Single(isler);
        Assert.Equal(IlgilenilecekIsTuru.TukenenStok, is1.Tur);
        Assert.Equal(IsOnemi.Yuksek, is1.Onem);
        Assert.Equal("1 ürün tükendi", is1.Baslik);
    }

    [Fact]
    public async Task F30_Stogu_Olan_Kritik_Urun_Orta_Onemlidir()
    {
        var u = UrunEkle("Azalan Ürün", kritik: 4);
        PartiEkle(u, 2, 400);

        var isler = await _servis.IlgilenilecekIsleriGetirAsync();

        Assert.Equal(IsOnemi.Orta, Assert.Single(isler).Onem);
    }

    [Fact]
    public async Task F30_Kritik_Aciklama_En_Cok_Eksik_Urunu_Gosterir()
    {
        var az = UrunEkle("Az Eksik", kritik: 5);
        PartiEkle(az, 4, 400);
        var cok = UrunEkle("Çok Eksik", kritik: 10);
        PartiEkle(cok, 1, 400);

        var isler = await _servis.IlgilenilecekIsleriGetirAsync();

        Assert.Contains("Çok Eksik", Assert.Single(isler).Aciklama);
    }

    [Fact]
    public async Task F30_Onem_Sirasi_Yuksek_Once_Gelir()
    {
        var miadli = UrunEkle("Miadı Uzun", kritik: 0);
        PartiEkle(miadli, 2, 40);
        UrunEkle("Biten Ürün", kritik: 3);

        var isler = await _servis.IlgilenilecekIsleriGetirAsync();

        Assert.Equal(2, isler.Count);
        Assert.Equal(IlgilenilecekIsTuru.TukenenStok, isler[0].Tur);
        Assert.Equal(IsOnemi.Yuksek, isler[0].Onem);
        Assert.Equal(IlgilenilecekIsTuru.MiadiYaklasan, isler[1].Tur);
        Assert.Equal(IsOnemi.Orta, isler[1].Onem);
    }

    [Fact]
    public async Task F30_Onem_Esitse_Miad_Isi_Kritik_Stoktan_Once_Gelir()
    {
        var miadli = UrunEkle("Miadı Yakın");
        PartiEkle(miadli, 2, 5);
        UrunEkle("Biten Ürün", kritik: 3);

        var isler = await _servis.IlgilenilecekIsleriGetirAsync();

        Assert.Equal(IlgilenilecekIsTuru.MiadiYaklasan, isler[0].Tur);
        Assert.Equal(IlgilenilecekIsTuru.TukenenStok, isler[1].Tur);
    }

    [Fact]
    public async Task F30_Ozet_Selam_Tarih_Ve_Isleri_Birlikte_Getirir()
    {
        UrunEkle("Biten Ürün", kritik: 3);

        var ozet = await _servis.OzetGetirAsync();

        Assert.Equal("İyi günler", ozet.Selam);
        Assert.Equal("Cuma, 18 Aralık 2026".ToLower(Turkce), ozet.TarihMetni.ToLower(Turkce));
        Assert.Equal(Simdi.AddHours(3), ozet.Zaman);
        Assert.Equal(1, ozet.IsSayisi);
    }

    [Theory]
    [InlineData(0, "İyi akşamlar")]
    [InlineData(4, "İyi akşamlar")]
    [InlineData(5, "Günaydın")]
    [InlineData(11, "Günaydın")]
    [InlineData(12, "İyi günler")]
    [InlineData(17, "İyi günler")]
    [InlineData(18, "İyi akşamlar")]
    [InlineData(23, "İyi akşamlar")]
    public void F30_GunSelami_Saat_Sinirlarina_Gore_Selam_Verir(int saat, string beklenen)
    {
        Assert.Equal(beklenen, GunSelami.Selam(new DateTime(2026, 12, 18, saat, 0, 0)));
    }

    [Fact]
    public void F30_GunSelami_Tarih_Metni_Turkce_Gun_Ve_Ay_Adi_Kullanir()
    {
        var metin = GunSelami.TarihMetni(new DateTime(2026, 12, 18));

        Assert.Contains("Aralık", metin);
        Assert.Contains("Cuma", metin, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("2026", metin);
    }

    [Fact]
    public void F30_GunSelami_Kisiye_Selam_Ilk_Adi_Kullanir()
    {
        var zaman = new DateTime(2026, 12, 18, 9, 0, 0);

        Assert.Equal("Günaydın, Ayşe", GunSelami.KisiyeSelam(zaman, "Ayşe Yılmaz"));
        Assert.Equal("Günaydın", GunSelami.KisiyeSelam(zaman, "  "));
        Assert.Equal("Günaydın", GunSelami.KisiyeSelam(zaman, null));
    }
}
