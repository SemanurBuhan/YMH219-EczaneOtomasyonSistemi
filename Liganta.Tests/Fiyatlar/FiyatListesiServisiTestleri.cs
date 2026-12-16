using Liganta.Core.Fiyatlar;
using Liganta.Core.Urunler;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Fiyatlar;

public class FiyatListesiServisiTestleri
{
    private const string Barkod13 = "8699504010015";
    private const string Gtin14 = "08699504010015";

    private readonly SahteUrunRepository _urunler = new();
    private readonly FiyatListesiServisi _servis;

    public FiyatListesiServisiTestleri()
    {
        _servis = new FiyatListesiServisi(_urunler);
    }

    private static string BarkodUret(string onEk12)
        => onEk12 + Barkod.KontrolHanesiHesapla(onEk12);

    private IlacDisiUrun UrunEkle(string ad, string barkod, decimal fiyat)
    {
        var urun = new IlacDisiUrun(ad, new Barkod(barkod), fiyat, 20, 0, UrunKategorisi.Diger);
        _urunler.Urunler.Add(urun);
        return urun;
    }

    private static FiyatListesiSatiri Satir(string barkod, decimal fiyat) => new(new Barkod(barkod), fiyat);

    [Fact]
    public async Task E17_Degisen_Fiyatlar_Listelenir()
    {
        var urun = UrunEkle("Krem", Barkod13, 100m);

        var sonuc = await _servis.KarsilastirAsync([Satir(Barkod13, 120m)]);

        var degisiklik = Assert.Single(sonuc.Degisenler);
        Assert.Equal(urun.Id, degisiklik.UrunId);
        Assert.Equal(100m, degisiklik.EskiFiyat);
        Assert.Equal(120m, degisiklik.YeniFiyat);
        Assert.Empty(sonuc.Bulunamayanlar);
        Assert.Equal(0, sonuc.DegismeyenSayisi);
    }

    [Fact]
    public async Task E17_Degismeyen_Fiyatlar_Sayilir_Listelenmez()
    {
        UrunEkle("Krem", Barkod13, 100m);

        var sonuc = await _servis.KarsilastirAsync([Satir(Barkod13, 100m)]);

        Assert.Empty(sonuc.Degisenler);
        Assert.Equal(1, sonuc.DegismeyenSayisi);
    }

    [Fact]
    public async Task E17_Bulunamayan_Barkodlar_Ayri_Listelenir()
    {
        var bilinmeyen = BarkodUret("869950401002");

        var sonuc = await _servis.KarsilastirAsync([Satir(bilinmeyen, 50m)]);

        Assert.Empty(sonuc.Degisenler);
        Assert.Equal(0, sonuc.DegismeyenSayisi);
        Assert.Equal(bilinmeyen, Assert.Single(sonuc.Bulunamayanlar).Barkod.Deger);
    }

    [Fact]
    public async Task E17_Uc_Durum_Birlikte_Dogru_Ayrilir()
    {
        var degisenBarkod = BarkodUret("869950401002");
        var bilinmeyen = BarkodUret("869950401003");
        UrunEkle("Degisen", degisenBarkod, 10m);
        UrunEkle("Ayni", Barkod13, 20m);

        var sonuc = await _servis.KarsilastirAsync([Satir(degisenBarkod, 11m), Satir(Barkod13, 20m), Satir(bilinmeyen, 5m)]);

        Assert.Single(sonuc.Degisenler);
        Assert.Equal(1, sonuc.DegismeyenSayisi);
        Assert.Single(sonuc.Bulunamayanlar);
    }

    [Fact]
    public async Task E17_14_Haneli_Liste_Barkodu_13_Haneli_Urunle_Eslesir()
    {
        UrunEkle("Krem", Barkod13, 100m);

        var sonuc = await _servis.KarsilastirAsync([Satir(Gtin14, 130m)]);

        Assert.Single(sonuc.Degisenler);
        Assert.Empty(sonuc.Bulunamayanlar);
    }

    [Fact]
    public async Task E17_13_Haneli_Liste_Barkodu_14_Haneli_Urunle_Eslesir()
    {
        UrunEkle("Krem", Gtin14, 100m);

        var sonuc = await _servis.KarsilastirAsync([Satir(Barkod13, 130m)]);

        Assert.Single(sonuc.Degisenler);
        Assert.Empty(sonuc.Bulunamayanlar);
    }

    [Fact]
    public async Task E17_Fark_Ve_YuzdeDegisim_Dogru_Hesaplanir()
    {
        UrunEkle("Krem", Barkod13, 80m);

        var sonuc = await _servis.KarsilastirAsync([Satir(Barkod13, 100m)]);

        var degisiklik = Assert.Single(sonuc.Degisenler);
        Assert.Equal(20m, degisiklik.Fark);
        Assert.Equal(25m, degisiklik.YuzdeDegisim);
        Assert.True(degisiklik.ArtisMi);
    }

    [Fact]
    public async Task E17_Fiyat_Dususunde_Fark_Eksi_Olur()
    {
        UrunEkle("Krem", Barkod13, 100m);

        var sonuc = await _servis.KarsilastirAsync([Satir(Barkod13, 75m)]);

        var degisiklik = Assert.Single(sonuc.Degisenler);
        Assert.Equal(-25m, degisiklik.Fark);
        Assert.Equal(-25m, degisiklik.YuzdeDegisim);
        Assert.False(degisiklik.ArtisMi);
    }

    [Fact]
    public async Task E17_Eski_Fiyat_Sifirsa_YuzdeDegisim_Bos_Olur()
    {
        UrunEkle("Krem", Barkod13, 0m);

        var sonuc = await _servis.KarsilastirAsync([Satir(Barkod13, 10m)]);

        Assert.Null(Assert.Single(sonuc.Degisenler).YuzdeDegisim);
    }

    [Fact]
    public async Task E17_Yeni_Fiyat_Iki_Haneye_Yuvarlanarak_Karsilastirilir()
    {
        UrunEkle("Krem", Barkod13, 10.00m);

        var sonuc = await _servis.KarsilastirAsync([Satir(Barkod13, 10.004m)]);

        Assert.Empty(sonuc.Degisenler);
        Assert.Equal(1, sonuc.DegismeyenSayisi);
    }

    [Fact]
    public async Task E17_Degisenler_Urun_Adina_Gore_Siralanir()
    {
        var ikinci = BarkodUret("869950401002");
        UrunEkle("Zeytin Sabunu", Barkod13, 10m);
        UrunEkle("Ağrı Kremi", ikinci, 10m);

        var sonuc = await _servis.KarsilastirAsync([Satir(Barkod13, 11m), Satir(ikinci, 11m)]);

        Assert.Equal(["Ağrı Kremi", "Zeytin Sabunu"], sonuc.Degisenler.Select(d => d.UrunAdi).ToArray());
    }

    [Fact]
    public async Task E17_Bos_Liste_Bos_Sonuc_Verir()
    {
        var sonuc = await _servis.KarsilastirAsync([]);

        Assert.Empty(sonuc.Degisenler);
        Assert.Empty(sonuc.Bulunamayanlar);
        Assert.Equal(0, sonuc.DegismeyenSayisi);
    }

    [Fact]
    public async Task E17_Onaylananlar_Uygulanir_Ve_Kaydet_Bir_Kez_Cagrilir()
    {
        var ikinciBarkod = BarkodUret("869950401002");
        var birinci = UrunEkle("Krem", Barkod13, 100m);
        var ikinci = UrunEkle("Sabun", ikinciBarkod, 50m);
        var karsilastirma = await _servis.KarsilastirAsync([Satir(Barkod13, 110m), Satir(ikinciBarkod, 60m)]);

        var sonuc = await _servis.UygulaAsync(karsilastirma.Degisenler.ToList());

        Assert.Equal(2, sonuc.UygulananSayisi);
        Assert.Empty(sonuc.Atlananlar);
        Assert.Equal(110m, birinci.SatisFiyati);
        Assert.Equal(60m, ikinci.SatisFiyati);
        Assert.Equal(1, _urunler.KaydetSayisi);
    }

    [Fact]
    public async Task E17_Arada_Fiyati_Degismis_Urun_Atlanir()
    {
        var urun = UrunEkle("Krem", Barkod13, 100m);
        var karsilastirma = await _servis.KarsilastirAsync([Satir(Barkod13, 120m)]);
        urun.FiyatGuncelle(105m);

        var sonuc = await _servis.UygulaAsync(karsilastirma.Degisenler.ToList());

        Assert.Equal(0, sonuc.UygulananSayisi);
        Assert.Single(sonuc.Atlananlar);
        Assert.Equal(105m, urun.SatisFiyati);
    }

    [Fact]
    public async Task E17_Atlanan_Varken_Digerleri_Yine_Uygulanir()
    {
        var ikinciBarkod = BarkodUret("869950401002");
        var birinci = UrunEkle("Krem", Barkod13, 100m);
        var ikinci = UrunEkle("Sabun", ikinciBarkod, 50m);
        var karsilastirma = await _servis.KarsilastirAsync([Satir(Barkod13, 110m), Satir(ikinciBarkod, 60m)]);
        birinci.FiyatGuncelle(101m);

        var sonuc = await _servis.UygulaAsync(karsilastirma.Degisenler.ToList());

        Assert.Equal(1, sonuc.UygulananSayisi);
        Assert.Single(sonuc.Atlananlar);
        Assert.Equal(101m, birinci.SatisFiyati);
        Assert.Equal(60m, ikinci.SatisFiyati);
        Assert.Equal(1, _urunler.KaydetSayisi);
    }

    [Fact]
    public async Task E17_Onaylanmayan_Urunun_Fiyati_Degismez()
    {
        var ikinciBarkod = BarkodUret("869950401002");
        var onayli = UrunEkle("Krem", Barkod13, 100m);
        var onaysiz = UrunEkle("Sabun", ikinciBarkod, 50m);
        var karsilastirma = await _servis.KarsilastirAsync([Satir(Barkod13, 110m), Satir(ikinciBarkod, 60m)]);
        var yalnizKrem = karsilastirma.Degisenler.Where(d => d.UrunId == onayli.Id).ToList();

        var sonuc = await _servis.UygulaAsync(yalnizKrem);

        Assert.Equal(1, sonuc.UygulananSayisi);
        Assert.Equal(110m, onayli.SatisFiyati);
        Assert.Equal(50m, onaysiz.SatisFiyati);
    }

    [Fact]
    public async Task E17_Bos_Onay_Listesinde_Kaydet_Cagrilmaz()
    {
        UrunEkle("Krem", Barkod13, 100m);

        var sonuc = await _servis.UygulaAsync([]);

        Assert.Equal(0, sonuc.UygulananSayisi);
        Assert.Equal(0, _urunler.KaydetSayisi);
    }

    [Fact]
    public async Task E17_Silinmis_Urun_Icin_Onay_Atlanir()
    {
        var urun = UrunEkle("Krem", Barkod13, 100m);
        var karsilastirma = await _servis.KarsilastirAsync([Satir(Barkod13, 120m)]);
        _urunler.Urunler.Remove(urun);

        var sonuc = await _servis.UygulaAsync(karsilastirma.Degisenler.ToList());

        Assert.Equal(0, sonuc.UygulananSayisi);
        Assert.Single(sonuc.Atlananlar);
    }

    [Fact]
    public void E17_Servis_Null_Repository_Ile_Olusturulamaz()
    {
        Assert.Throws<ArgumentNullException>(() => new FiyatListesiServisi(null!));
    }
}
