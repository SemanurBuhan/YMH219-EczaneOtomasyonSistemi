using Liganta.Core.Denetim;
using Liganta.Core.UrunKarti;
using Liganta.Core.Urunler;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.UrunKarti;

public class UrunKartiServisiTestleri
{
    private const string Barkod13 = "8699504010015";

    private readonly SahteUrunRepository _urunler = new();
    private readonly SahteDenetimKaydedici _denetim = new();
    private readonly UrunKartiServisi _servis;

    public UrunKartiServisiTestleri()
    {
        _servis = new UrunKartiServisi(_urunler, _denetim);
    }

    private static UrunKartiBilgisi IlacKarti(string barkod = Barkod13) => new()
    {
        Tur = UrunKartiTuru.Ilac,
        Ad = "Parasetamol 500 mg 20 tablet",
        BarkodMetni = barkod,
        SatisFiyati = 45.50m,
        KdvOrani = 10,
        KritikStokSeviyesi = 5,
        EtkenMadde = "Parasetamol",
        AtcKodu = "N02BE01",
        ReceteTuru = ReceteTuru.Normal,
        Receteli = false
    };

    private static UrunKartiBilgisi IlacDisiKarti(string barkod = Barkod13) => new()
    {
        Tur = UrunKartiTuru.IlacDisi,
        Ad = "Nemlendirici krem",
        BarkodMetni = barkod,
        SatisFiyati = 120m,
        KdvOrani = 20,
        KritikStokSeviyesi = 2,
        Kategori = UrunKategorisi.Diger
    };

    private static string BarkodUret(string onEk12) => onEk12 + Barkod.KontrolHanesiHesapla(onEk12);

    [Fact]
    public async Task F23_Gecerli_Ilac_Karti_Kaydedilir_Ve_Denetim_Yazilir()
    {
        var sonuc = await _servis.YeniUrunEkleAsync(IlacKarti());

        Assert.True(sonuc.Basarili);
        var urun = Assert.IsType<Ilac>(Assert.Single(_urunler.Urunler));
        Assert.Equal(sonuc.UrunId, urun.Id);
        Assert.Equal("Parasetamol", urun.EtkenMadde);
        Assert.Equal("N02BE01", urun.AtcKodu);
        Assert.Equal(45.50m, urun.SatisFiyati);
        Assert.Equal(1, _urunler.KaydetSayisi);
        Assert.Equal(DenetimIslemi.UrunEklendi, Assert.Single(_denetim.Kayitlar).Islem);
    }

    [Fact]
    public async Task F23_Gecerli_Ilac_Disi_Karti_Kaydedilir()
    {
        var sonuc = await _servis.YeniUrunEkleAsync(IlacDisiKarti());

        Assert.True(sonuc.Basarili);
        Assert.IsType<IlacDisiUrun>(Assert.Single(_urunler.Urunler));
    }

    [Fact]
    public async Task F23_Gecersiz_Kart_Kaydedilmez_Ve_Hatalar_Doner()
    {
        var bilgi = IlacKarti();
        bilgi.Ad = "";
        bilgi.SatisFiyati = -1m;

        var sonuc = await _servis.YeniUrunEkleAsync(bilgi);

        Assert.False(sonuc.Basarili);
        Assert.Null(sonuc.UrunId);
        Assert.False(sonuc.Dogrulama.AlanGecerliMi(nameof(UrunKartiBilgisi.Ad)));
        Assert.False(sonuc.Dogrulama.AlanGecerliMi(nameof(UrunKartiBilgisi.SatisFiyati)));
        Assert.Empty(_urunler.Urunler);
        Assert.Equal(0, _urunler.KaydetSayisi);
        Assert.Empty(_denetim.Kayitlar);
    }

    [Fact]
    public async Task F23_Baska_Urunde_Kayitli_Barkod_Reddedilir_Ve_Urun_Adi_Mesajda_Gecer()
    {
        await _servis.YeniUrunEkleAsync(IlacKarti());

        var sonuc = await _servis.YeniUrunEkleAsync(IlacDisiKarti());

        Assert.False(sonuc.Basarili);
        var mesaj = sonuc.Dogrulama.IlkHata(nameof(UrunKartiBilgisi.BarkodMetni));
        Assert.Contains("başka bir üründe kayıtlı", mesaj);
        Assert.Contains("Parasetamol 500 mg 20 tablet", mesaj);
        Assert.Single(_urunler.Urunler);
    }

    [Fact]
    public async Task F23_Esdeger_Gtin14_Barkod_Da_Baska_Urunde_Kayitli_Sayilir()
    {
        await _servis.YeniUrunEkleAsync(IlacKarti());

        var sonuc = await _servis.YeniUrunEkleAsync(IlacDisiKarti("0" + Barkod13));

        Assert.False(sonuc.Basarili);
        Assert.False(sonuc.Dogrulama.AlanGecerliMi(nameof(UrunKartiBilgisi.BarkodMetni)));
    }

    [Fact]
    public async Task F23_Urun_Kendi_Barkoduyla_Guncellenebilir()
    {
        var eklenen = await _servis.YeniUrunEkleAsync(IlacKarti());
        var bilgi = (await _servis.KartiGetirAsync(eklenen.UrunId!.Value))!;
        bilgi.KritikStokSeviyesi = 12;

        var sonuc = await _servis.GuncelleAsync(eklenen.UrunId.Value, bilgi);

        Assert.True(sonuc.Basarili);
        Assert.Equal(12, _urunler.Urunler[0].KritikStokSeviyesi);
        Assert.Equal(1, _urunler.GuncelleSayisi);
        Assert.Equal(DenetimIslemi.UrunGuncellendi, _denetim.Kayitlar[^1].Islem);
    }

    [Fact]
    public async Task F23_Guncellemede_Baska_Urunun_Barkodu_Alinamaz()
    {
        await _servis.YeniUrunEkleAsync(IlacKarti());
        var ikinci = await _servis.YeniUrunEkleAsync(IlacDisiKarti(BarkodUret("869950401002")));
        var bilgi = (await _servis.KartiGetirAsync(ikinci.UrunId!.Value))!;
        bilgi.BarkodMetni = Barkod13;

        var sonuc = await _servis.GuncelleAsync(ikinci.UrunId.Value, bilgi);

        Assert.False(sonuc.Basarili);
        Assert.False(sonuc.Dogrulama.AlanGecerliMi(nameof(UrunKartiBilgisi.BarkodMetni)));
        Assert.Equal(BarkodUret("869950401002"), _urunler.Urunler[1].Barkod.Deger);
    }

    [Fact]
    public async Task F23_Urun_Turu_Degistirilemez()
    {
        var eklenen = await _servis.YeniUrunEkleAsync(IlacKarti());
        var bilgi = IlacDisiKarti();

        var sonuc = await _servis.GuncelleAsync(eklenen.UrunId!.Value, bilgi);

        Assert.False(sonuc.Basarili);
        Assert.Contains("türü değiştirilemez", sonuc.Dogrulama.IlkHata(nameof(UrunKartiBilgisi.Tur)));
        Assert.IsType<Ilac>(_urunler.Urunler[0]);
    }

    [Fact]
    public async Task F23_Olmayan_Urun_Guncellenemez_Ve_Genel_Hata_Doner()
    {
        var sonuc = await _servis.GuncelleAsync(Guid.NewGuid(), IlacKarti());

        Assert.False(sonuc.Basarili);
        Assert.Equal(UrunKartiServisi.UrunBulunamadiMesaji, sonuc.Dogrulama.IlkHata(Liganta.Core.Dogrulama.DogrulamaSonucu.GenelAlan));
    }

    [Fact]
    public async Task F23_Karti_Getir_Urunun_Alanlarini_Doner_Olmayan_Icin_Null()
    {
        var eklenen = await _servis.YeniUrunEkleAsync(IlacKarti());

        var bilgi = await _servis.KartiGetirAsync(eklenen.UrunId!.Value);

        Assert.NotNull(bilgi);
        Assert.Equal(UrunKartiTuru.Ilac, bilgi.Tur);
        Assert.Equal("Parasetamol", bilgi.EtkenMadde);
        Assert.Equal(Barkod13, bilgi.BarkodMetni);
        Assert.Null(await _servis.KartiGetirAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task F23_Dogrula_Kayit_Yapmadan_Hatalari_Doner()
    {
        var bilgi = IlacKarti();
        bilgi.EtkenMadde = "";

        var sonuc = await _servis.DogrulaAsync(bilgi);

        Assert.False(sonuc.GecerliMi);
        Assert.Empty(_urunler.Urunler);
    }

    [Fact]
    public async Task F23_Ilac_Disi_Urunde_Ilac_Alanlari_Yok_Sayilir()
    {
        var bilgi = IlacDisiKarti();
        bilgi.EtkenMadde = "Gereksiz";
        bilgi.AtcKodu = "geçersiz!";

        var sonuc = await _servis.YeniUrunEkleAsync(bilgi);

        Assert.True(sonuc.Basarili);
    }
}
