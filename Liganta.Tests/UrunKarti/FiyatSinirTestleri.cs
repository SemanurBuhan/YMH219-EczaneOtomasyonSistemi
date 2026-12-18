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
        var sonuc = await _servis.YeniUrunEkleAsync(Kart(Urun.SatisFiyatiEnFazla));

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
}
