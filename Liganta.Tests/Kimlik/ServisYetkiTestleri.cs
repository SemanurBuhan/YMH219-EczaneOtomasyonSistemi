using Liganta.Core.Fiyatlar;
using Liganta.Core.Karekod;
using Liganta.Core.Kimlik;
using Liganta.Core.MalKabul;
using Liganta.Core.Stok;
using Liganta.Core.UrunKarti;
using Liganta.Core.Urunler;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Kimlik;

public class ServisYetkiTestleri
{
    private static readonly DateTime Simdi = new(2026, 12, 17, 10, 0, 0);

    private readonly SahteUrunRepository _urunler = new();
    private readonly SahteDenetimKaydedici _denetim = new();

    private static OturumYetkiDenetleyicisi Denetleyici(Rol rol) => new(KimlikYardimcisi.OturumAc(rol));

    private static UrunKartiBilgisi GecerliKart(string ad = "Yeni Ürün", string barkod = "8699504010015") => new()
    {
        Tur = UrunKartiTuru.IlacDisi,
        Ad = ad,
        BarkodMetni = barkod,
        SatisFiyati = 100m,
        KdvOrani = 20,
        KritikStokSeviyesi = 2,
        Kategori = UrunKategorisi.Diger
    };

    private IlacDisiUrun UrunEkle(decimal fiyat = 100m)
    {
        var urun = new IlacDisiUrun("Kayıtlı Ürün", new Barkod("8699504010015"), fiyat, 20, 0, UrunKategorisi.Diger);
        _urunler.Urunler.Add(urun);
        return urun;
    }

    [Fact]
    public async Task F20_Kalfa_Fiyat_Listesini_Onaylayamaz_Ve_Fiyat_Degismez()
    {
        var urun = UrunEkle(100m);
        var servis = new FiyatListesiServisi(_urunler, Denetleyici(Rol.Kalfa), _denetim);
        var degisiklik = new FiyatDegisikligi(urun.Id, urun.Ad, urun.Barkod, 100m, 120m);

        await Assert.ThrowsAsync<YetkisizIslemHatasi>(() => servis.UygulaAsync([degisiklik]));

        Assert.Equal(100m, urun.SatisFiyati);
        Assert.Empty(_denetim.Kayitlar);
        Assert.Equal(0, _urunler.KaydetSayisi);
    }

    [Fact]
    public async Task F20_Muhasebeci_Fiyat_Listesini_Onaylayamaz()
    {
        var urun = UrunEkle(100m);
        var servis = new FiyatListesiServisi(_urunler, Denetleyici(Rol.Muhasebeci), _denetim);

        await Assert.ThrowsAsync<YetkisizIslemHatasi>(
            () => servis.UygulaAsync([new FiyatDegisikligi(urun.Id, urun.Ad, urun.Barkod, 100m, 130m)]));
    }

    [Fact]
    public async Task F20_Eczaci_Fiyat_Listesini_Onaylayabilir()
    {
        var urun = UrunEkle(100m);
        var servis = new FiyatListesiServisi(_urunler, Denetleyici(Rol.Eczaci), _denetim);

        await servis.UygulaAsync([new FiyatDegisikligi(urun.Id, urun.Ad, urun.Barkod, 100m, 120m)]);

        Assert.Equal(120m, urun.SatisFiyati);
    }

    [Fact]
    public async Task F20_Muhasebeci_Urun_Karti_Ekleyemez()
    {
        var servis = new UrunKartiServisi(_urunler, Denetleyici(Rol.Muhasebeci), _denetim);

        await Assert.ThrowsAsync<YetkisizIslemHatasi>(() => servis.YeniUrunEkleAsync(GecerliKart()));

        Assert.Empty(_urunler.Urunler);
    }

    [Fact]
    public async Task F20_Muhasebeci_Urun_Karti_Guncelleyemez()
    {
        var urun = UrunEkle();
        var servis = new UrunKartiServisi(_urunler, Denetleyici(Rol.Muhasebeci), _denetim);

        await Assert.ThrowsAsync<YetkisizIslemHatasi>(() => servis.GuncelleAsync(urun.Id, GecerliKart("Başka Ad")));

        Assert.Equal("Kayıtlı Ürün", urun.Ad);
    }

    [Fact]
    public async Task F20_Kalfa_Urun_Karti_Ekleyebilir()
    {
        var servis = new UrunKartiServisi(_urunler, Denetleyici(Rol.Kalfa), _denetim);

        var sonuc = await servis.YeniUrunEkleAsync(GecerliKart());

        Assert.True(sonuc.Basarili);
        Assert.Single(_urunler.Urunler);
    }

    [Fact]
    public async Task F20_Kalfa_Urun_Kartindan_Satis_Fiyatini_Degistiremez()
    {
        var urun = UrunEkle(100m);
        var servis = new UrunKartiServisi(_urunler, Denetleyici(Rol.Kalfa), _denetim);
        var bilgi = UrunKartiBilgisi.UrundenOlustur(urun);
        bilgi.SatisFiyati = 80m;

        var sonuc = await servis.GuncelleAsync(urun.Id, bilgi);

        Assert.False(sonuc.Basarili);
        Assert.Equal(UrunKartiServisi.FiyatYetkisiMesaji, sonuc.Dogrulama.IlkHata(nameof(UrunKartiBilgisi.SatisFiyati)));
        Assert.Equal(100m, urun.SatisFiyati);
        Assert.Equal(0, _urunler.GuncelleSayisi);
    }

    [Fact]
    public async Task F20_Kalfa_Fiyata_Dokunmadan_Diger_Alanlari_Degistirebilir()
    {
        var urun = UrunEkle(100m);
        var servis = new UrunKartiServisi(_urunler, Denetleyici(Rol.Kalfa), _denetim);
        var bilgi = UrunKartiBilgisi.UrundenOlustur(urun);
        bilgi.KritikStokSeviyesi = 9;

        var sonuc = await servis.GuncelleAsync(urun.Id, bilgi);

        Assert.True(sonuc.Basarili);
        Assert.Equal(9, urun.KritikStokSeviyesi);
        Assert.Equal(100m, urun.SatisFiyati);
    }

    [Fact]
    public async Task F20_Eczaci_Urun_Kartindan_Satis_Fiyatini_Degistirebilir()
    {
        var urun = UrunEkle(100m);
        var servis = new UrunKartiServisi(_urunler, Denetleyici(Rol.Eczaci), _denetim);
        var bilgi = UrunKartiBilgisi.UrundenOlustur(urun);
        bilgi.SatisFiyati = 90m;

        var sonuc = await servis.GuncelleAsync(urun.Id, bilgi);

        Assert.True(sonuc.Basarili);
        Assert.Equal(90m, urun.SatisFiyati);
    }

    [Fact]
    public async Task F20_Oturum_Yokken_Urun_Karti_Eklenemez()
    {
        var servis = new UrunKartiServisi(_urunler, new OturumYetkiDenetleyicisi(new OturumYoneticisi()), _denetim);

        var hata = await Assert.ThrowsAsync<YetkisizIslemHatasi>(() => servis.YeniUrunEkleAsync(GecerliKart()));

        Assert.False(hata.OturumAcikMi);
    }

    [Fact]
    public async Task F20_Muhasebeci_Mal_Kabul_Oturumu_Acamaz()
    {
        var stok = new SahteStokRepository();
        var cozucu = new KarekodCozucu();
        var servis = new StokServisi(_urunler, stok, cozucu, new SabitSaat(Simdi));

        Assert.Throws<YetkisizIslemHatasi>(() => new MalKabulOturumu(servis, cozucu, new SabitSaat(Simdi), Denetleyici(Rol.Muhasebeci)));
        await Task.CompletedTask;
    }

    [Fact]
    public async Task F20_Kalfa_Mal_Kabul_Oturumu_Acabilir()
    {
        var stok = new SahteStokRepository();
        var cozucu = new KarekodCozucu();
        var servis = new StokServisi(_urunler, stok, cozucu, new SabitSaat(Simdi));

        await using var oturum = new MalKabulOturumu(servis, cozucu, new SabitSaat(Simdi), Denetleyici(Rol.Kalfa));

        Assert.Empty(oturum.Satirlar);
    }
}
