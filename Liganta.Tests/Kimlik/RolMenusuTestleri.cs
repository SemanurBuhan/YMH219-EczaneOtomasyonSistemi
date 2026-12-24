using Liganta.Core.Kimlik;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Kimlik;

public class RolMenusuTestleri
{
    private static readonly Yetki[] KalfaYetkileri =
    [
        Yetki.Satis, Yetki.ReceteKarsilama, Yetki.MalKabul, Yetki.StokGoruntuleme, Yetki.StokSayimi,
        Yetki.UrunKarti, Yetki.Hastalar, Yetki.SiparisOnerisi
    ];

    private static readonly Yetki[] MuhasebeciYetkileri =
    [
        Yetki.KesintiTakibi, Yetki.CariVeVeresiye, Yetki.KasaRaporlari, Yetki.Raporlar,
        Yetki.DisaAktarma, Yetki.StokGoruntuleme
    ];

    private static readonly Yetki[] SadeceEczaciYetkileri =
    [
        Yetki.KullaniciYonetimi, Yetki.FiyatOnayi, Yetki.Ayarlar, Yetki.DemoPaneli, Yetki.DenetimKaydi
    ];

    [Fact]
    public void F35_Eczaci_Tum_Yetkilere_Sahiptir()
    {
        Assert.Equal(Enum.GetValues<Yetki>().Length, RolYetkileri.Yetkileri(Rol.Eczaci).Count);
    }

    [Fact]
    public void F35_Kalfa_Yetki_Kumesi_Rol_Tanimiyla_Birebir_Eslesir()
    {
        Assert.True(RolYetkileri.Yetkileri(Rol.Kalfa).SetEquals(KalfaYetkileri));
    }

    [Fact]
    public void F35_Muhasebeci_Yetki_Kumesi_Rol_Tanimiyla_Birebir_Eslesir()
    {
        Assert.True(RolYetkileri.Yetkileri(Rol.Muhasebeci).SetEquals(MuhasebeciYetkileri));
    }

    [Theory]
    [InlineData(Rol.Kalfa)]
    [InlineData(Rol.Muhasebeci)]
    public void F35_Kalfa_Ve_Muhasebeci_Eczaciya_Ozel_Yetkilere_Sahip_Degildir(Rol rol)
    {
        foreach (var yetki in SadeceEczaciYetkileri)
        {
            Assert.False(RolYetkileri.YetkisiVarMi(rol, yetki), $"{rol} için {yetki} kapalı olmalı");
        }
    }

    [Fact]
    public void F35_Eczaciya_Ozel_Yetkileri_Yalnizca_Eczaci_Tasir()
    {
        foreach (var yetki in SadeceEczaciYetkileri)
        {
            Assert.Equal([Rol.Eczaci], RolYetkileri.YetkisiOlanRoller(yetki));
        }
    }

    [Fact]
    public void F35_Kalfa_Raporlar_Menusunu_Goremez()
    {
        Assert.False(RolYetkileri.YetkisiVarMi(Rol.Kalfa, Yetki.Raporlar));
    }

    [Theory]
    [InlineData(Yetki.MalKabul)]
    [InlineData(Yetki.StokSayimi)]
    [InlineData(Yetki.UrunKarti)]
    public void F35_Muhasebeci_Stok_Degistiremez_Mal_Kabul_Ve_Sayim_Yapamaz(Yetki yetki)
    {
        Assert.False(RolYetkileri.YetkisiVarMi(Rol.Muhasebeci, yetki));
    }

    [Theory]
    [InlineData(Yetki.Hastalar)]
    [InlineData(Yetki.SiparisOnerisi)]
    [InlineData(Yetki.ReceteKarsilama)]
    [InlineData(Yetki.Satis)]
    public void F35_Muhasebeci_Gunluk_Eczane_Islerine_Girmez(Yetki yetki)
    {
        Assert.False(RolYetkileri.YetkisiVarMi(Rol.Muhasebeci, yetki));
    }

    [Fact]
    public void F35_Muhasebeci_Stogu_Yalnizca_Gorur()
    {
        Assert.True(RolYetkileri.YetkisiVarMi(Rol.Muhasebeci, Yetki.StokGoruntuleme));
    }

    [Fact]
    public void F35_Her_Yetkiyi_En_Az_Bir_Rol_Tasir()
    {
        foreach (var yetki in Enum.GetValues<Yetki>())
        {
            Assert.NotEmpty(RolYetkileri.YetkisiOlanRoller(yetki));
        }
    }

    [Fact]
    public void F35_Kalfa_Ve_Muhasebeci_Ortagi_Yalnizca_Stok_Goruntulemedir()
    {
        var ortak = RolYetkileri.Yetkileri(Rol.Kalfa).Intersect(RolYetkileri.Yetkileri(Rol.Muhasebeci)).ToList();

        Assert.Equal([Yetki.StokGoruntuleme], ortak);
    }

    [Fact]
    public void F35_Eczaci_Aciklamasi_Her_Sey_Der()
    {
        Assert.Equal("Her şey", RolYetkileri.NelerYapabilir(Rol.Eczaci));
    }

    [Fact]
    public void F35_Kalfa_Aciklamasi_Kendi_Islerini_Sayar_Yonetimi_Saymaz()
    {
        var metin = RolYetkileri.NelerYapabilir(Rol.Kalfa);

        Assert.Contains("satış", metin, StringComparison.CurrentCultureIgnoreCase);
        Assert.Contains("mal kabul", metin);
        Assert.Contains("hastalar", metin);
        Assert.DoesNotContain("kullanıcılar", metin);
        Assert.DoesNotContain("fiyat onayı", metin);
        Assert.DoesNotContain("ayarlar", metin);
    }

    [Fact]
    public void F35_Muhasebeci_Aciklamasi_Muhasebe_Islerini_Sayar_Mal_Kabul_Saymaz()
    {
        var metin = RolYetkileri.NelerYapabilir(Rol.Muhasebeci);

        Assert.Contains("SGK kesintileri", metin);
        Assert.DoesNotContain("fatura", metin, StringComparison.CurrentCultureIgnoreCase);
        Assert.All(Enum.GetValues<Yetki>(), y => Assert.DoesNotContain("fatura", RolYetkileri.YetkiAdi(y), StringComparison.CurrentCultureIgnoreCase));
        Assert.Contains("veresiye", metin);
        Assert.Contains("dışa aktarma", metin);
        Assert.DoesNotContain("mal kabul", metin);
        Assert.DoesNotContain("sayım", metin);
    }

    [Theory]
    [InlineData(Rol.Eczaci)]
    [InlineData(Rol.Kalfa)]
    [InlineData(Rol.Muhasebeci)]
    public void F35_Oturum_Bilgisi_Rolun_Yetkilerini_Aynen_Yansitir(Rol rol)
    {
        var oturum = KimlikYardimcisi.OturumAc(rol);

        foreach (var yetki in Enum.GetValues<Yetki>())
        {
            Assert.Equal(RolYetkileri.YetkisiVarMi(rol, yetki), oturum.YetkisiVarMi(yetki));
        }
    }

    [Theory]
    [InlineData(Rol.Kalfa, Yetki.KullaniciYonetimi)]
    [InlineData(Rol.Kalfa, Yetki.DemoPaneli)]
    [InlineData(Rol.Muhasebeci, Yetki.Ayarlar)]
    [InlineData(Rol.Muhasebeci, Yetki.DenetimKaydi)]
    public void F35_Servis_Katmani_Yetkisiz_Rolu_Reddeder(Rol rol, Yetki yetki)
    {
        var denetleyici = new OturumYetkiDenetleyicisi(KimlikYardimcisi.OturumAc(rol));

        Assert.False(denetleyici.YetkisiVarMi(yetki));
        var hata = Assert.Throws<YetkisizIslemHatasi>(() => denetleyici.Gerektir(yetki));
        Assert.Equal(yetki, hata.Yetki);
        Assert.True(hata.OturumAcikMi);
    }

    [Fact]
    public void F35_Oturum_Kapaliyken_Hicbir_Yetki_Yoktur()
    {
        var denetleyici = new OturumYetkiDenetleyicisi(new OturumYoneticisi());

        foreach (var yetki in Enum.GetValues<Yetki>())
        {
            Assert.False(denetleyici.YetkisiVarMi(yetki));
        }
    }
}
