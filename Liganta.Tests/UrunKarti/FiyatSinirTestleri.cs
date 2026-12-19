using Liganta.Core.Fiyatlar;
using Liganta.Core.Stok;
using Liganta.Core.UrunKarti;
using Liganta.Core.Urunler;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.UrunKarti;

public sealed class FiyatSinirTestleri
{
    private readonly SahteUrunRepository _urunler = new();
    private readonly UrunKartiServisi _servis;

    public FiyatSinirTestleri()
    {
        _servis = new UrunKartiServisi(_urunler);
    }

    private static UrunKartiBilgisi Kart(decimal fiyat) => new()
    {
        Tur = UrunKartiTuru.IlacDisi,
        Ad = "Bepanthen Krem 30 g",
        BarkodMetni = "8699504010015",
        SatisFiyati = fiyat,
        KdvOrani = 20,
        Kategori = UrunKategorisi.Diger
    };

    [Theory]
    [InlineData("12.345", "12.35")]
    [InlineData("12.344", "12.34")]
    [InlineData("0.005", "0.01")]
    [InlineData("0.004", "0.00")]
    [InlineData("149911.125", "149911.13")]
    public async Task Kurusun_Altindaki_Haneler_Veritabaniyla_Ayni_Kuralla_Yuvarlanir(string girilen, string beklenen)
    {
        var sonuc = await _servis.YeniUrunEkleAsync(Kart(decimal.Parse(girilen, System.Globalization.CultureInfo.InvariantCulture)));

        Assert.True(sonuc.Basarili);
        Assert.Equal(decimal.Parse(beklenen, System.Globalization.CultureInfo.InvariantCulture), Assert.Single(_urunler.Urunler).SatisFiyati);
    }

    [Fact]
    public async Task Veritabaninin_Tasiyabilecegi_En_Buyuk_Fiyat_Kabul_Edilir()
    {
        var kart = Kart(Urun.SatisFiyatiEnFazla);
        kart.FiyatUyarisiOnaylandi = true;

        var sonuc = await _servis.YeniUrunEkleAsync(kart);

        Assert.True(sonuc.Basarili);
        Assert.Equal(9999999999999999.99m, Urun.SatisFiyatiEnFazla);
    }

    [Theory]
    [InlineData("10000000000000000")]
    [InlineData("79228162514264337593543950335")]
    public async Task Veritabanina_Sigmayacak_Fiyat_Kaydetmeden_Once_Alan_Hatasiyla_Reddedilir(string girilen)
    {
        var sonuc = await _servis.YeniUrunEkleAsync(Kart(decimal.Parse(girilen, System.Globalization.CultureInfo.InvariantCulture)));

        Assert.False(sonuc.Basarili);
        Assert.NotEmpty(sonuc.Dogrulama.AlanHatalari(nameof(UrunKartiBilgisi.SatisFiyati)));
        Assert.Empty(_urunler.Urunler);
    }

    [Fact]
    public void Parti_Alis_Fiyati_Da_Kurusa_Yuvarlanir()
    {
        var parti = new StokPartisi(Guid.NewGuid(), "LOT1", new DateOnly(2028, 1, 31), 1, 8.405m, DateTime.UtcNow);

        Assert.Equal(8.41m, parti.AlisFiyati);
    }

    [Fact]
    public void Uyari_Esikleri_Tek_Yerde_Yuzde_Elli_Ve_250_Bin_Liradir()
    {
        Assert.Equal(0.50m, FiyatUyariEsikleri.DegisimOraniSiniri);
        Assert.Equal(250_000m, FiyatUyariEsikleri.BirimFiyatSiniri);
    }

    [Theory]
    [InlineData("100", "150", false)]
    [InlineData("100", "150.01", true)]
    [InlineData("100", "50", false)]
    [InlineData("100", "49.99", true)]
    [InlineData("100", "100", false)]
    [InlineData("0", "1000", false)]
    [InlineData("250000", "250000", false)]
    [InlineData("200000", "250000", false)]
    [InlineData("200000", "250000.01", true)]
    [InlineData("300000", "300000", false)]
    public void Fiyat_Yuzde_Elliden_Fazla_Degisince_Ya_Da_250_Bini_Gecince_Uyari_Verilir(string eski, string yeni, bool uyari)
    {
        var e = decimal.Parse(eski, System.Globalization.CultureInfo.InvariantCulture);
        var y = decimal.Parse(yeni, System.Globalization.CultureInfo.InvariantCulture);

        Assert.Equal(uyari, FiyatUyariEsikleri.UyariGerekirMi(e, y));
        Assert.Equal(uyari, FiyatUyariEsikleri.UyariMesaji("Krem", e, y) is not null);
    }

    [Fact]
    public void Uyari_Mesaji_Eski_Ve_Yeni_Fiyati_Orani_Ve_Siniri_Turkce_Bicimle_Soyler()
    {
        var mesaj = FiyatUyariEsikleri.UyariMesaji("Krem", 100m, 300_000m)!;

        Assert.Contains("₺100,00 → ₺300.000,00", mesaj);
        Assert.Contains("artıyor", mesaj);
        Assert.Contains("%50", mesaj);
        Assert.Contains("₺250.000,00", mesaj);
    }

    [Fact]
    public async Task Yeni_Urunde_250_Bini_Gecen_Fiyat_Onaysiz_Kaydedilmez_Onaylaninca_Kaydedilir()
    {
        var kart = Kart(250_000.01m);

        var ilk = await _servis.YeniUrunEkleAsync(kart);

        Assert.False(ilk.Basarili);
        Assert.True(ilk.FiyatOnayiGerekli);
        Assert.Contains("Bepanthen Krem 30 g", ilk.FiyatUyarisi);
        Assert.Empty(_urunler.Urunler);

        kart.FiyatUyarisiOnaylandi = true;
        var ikinci = await _servis.YeniUrunEkleAsync(kart);

        Assert.True(ikinci.Basarili);
        Assert.Equal(250_000.01m, Assert.Single(_urunler.Urunler).SatisFiyati);
    }

    [Fact]
    public async Task Yeni_Urunde_250_Bin_Ve_Alti_Fiyat_Uyarisiz_Kaydedilir()
    {
        var sonuc = await _servis.YeniUrunEkleAsync(Kart(250_000m));

        Assert.True(sonuc.Basarili);
        Assert.False(sonuc.FiyatOnayiGerekli);
    }

    [Theory]
    [InlineData("151")]
    [InlineData("49")]
    public async Task Kayitli_Urunun_Fiyati_Yuzde_Elliden_Fazla_Degisince_Onay_Istenir_Fiyat_Degismez(string yeni)
    {
        var kayit = await _servis.YeniUrunEkleAsync(Kart(100m));
        var kart = Kart(decimal.Parse(yeni, System.Globalization.CultureInfo.InvariantCulture));

        var sonuc = await _servis.GuncelleAsync(kayit.UrunId!.Value, kart);

        Assert.True(sonuc.FiyatOnayiGerekli);
        Assert.Equal(100m, Assert.Single(_urunler.Urunler).SatisFiyati);

        kart.FiyatUyarisiOnaylandi = true;
        Assert.True((await _servis.GuncelleAsync(kayit.UrunId!.Value, kart)).Basarili);
        Assert.Equal(kart.SatisFiyati, Assert.Single(_urunler.Urunler).SatisFiyati);
    }

    [Fact]
    public async Task Fiyati_Degismeyen_Pahali_Urunun_Diger_Alanlari_Uyarisiz_Kaydedilir()
    {
        var ilk = Kart(300_000m);
        ilk.FiyatUyarisiOnaylandi = true;
        var kayit = await _servis.YeniUrunEkleAsync(ilk);
        var kart = Kart(300_000m);
        kart.KritikStokSeviyesi = 3;

        var sonuc = await _servis.GuncelleAsync(kayit.UrunId!.Value, kart);

        Assert.True(sonuc.Basarili);
    }

    [Fact]
    public void Fiyat_Listesinde_Esigi_Asan_Degisiklik_Uyari_Tasir()
    {
        var barkod = new Barkod("8699504010015");

        Assert.True(new Core.Fiyatlar.FiyatDegisikligi(Guid.NewGuid(), "A", barkod, 10m, 20m).UyariVar);
        Assert.False(new Core.Fiyatlar.FiyatDegisikligi(Guid.NewGuid(), "B", barkod, 10m, 14m).UyariVar);
        Assert.True(new Core.Fiyatlar.FiyatDegisikligi(Guid.NewGuid(), "C", barkod, 249_000m, 251_000m).UyariVar);
    }
}
