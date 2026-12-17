using Liganta.Core.Kimlik;

namespace Liganta.Tests.Kimlik;

public class RolYetkileriTestleri
{
    public static TheoryData<Yetki> TumYetkiler()
    {
        var veri = new TheoryData<Yetki>();
        foreach (var yetki in Enum.GetValues<Yetki>())
        {
            veri.Add(yetki);
        }
        return veri;
    }

    [Theory]
    [MemberData(nameof(TumYetkiler))]
    public void F20_Eczaci_Her_Yetkiye_Sahiptir(Yetki yetki)
    {
        Assert.True(RolYetkileri.YetkisiVarMi(Rol.Eczaci, yetki));
    }

    [Theory]
    [InlineData(Yetki.Satis)]
    [InlineData(Yetki.ReceteKarsilama)]
    [InlineData(Yetki.MalKabul)]
    [InlineData(Yetki.StokGoruntuleme)]
    [InlineData(Yetki.Hastalar)]
    [InlineData(Yetki.SiparisOnerisi)]
    public void F20_Kalfa_Gunluk_Is_Yetkilerine_Sahiptir(Yetki yetki)
    {
        Assert.True(RolYetkileri.YetkisiVarMi(Rol.Kalfa, yetki));
    }

    [Theory]
    [InlineData(Yetki.FiyatOnayi)]
    [InlineData(Yetki.KullaniciYonetimi)]
    [InlineData(Yetki.DenetimKaydi)]
    [InlineData(Yetki.DemoPaneli)]
    [InlineData(Yetki.Ayarlar)]
    [InlineData(Yetki.FaturaVeKurumlar)]
    [InlineData(Yetki.CariVeVeresiye)]
    [InlineData(Yetki.KasaRaporlari)]
    [InlineData(Yetki.DisaAktarma)]
    public void F20_Kalfa_Yonetim_Ve_Muhasebe_Yetkilerine_Sahip_Degildir(Yetki yetki)
    {
        Assert.False(RolYetkileri.YetkisiVarMi(Rol.Kalfa, yetki));
    }

    [Theory]
    [InlineData(Yetki.FaturaVeKurumlar)]
    [InlineData(Yetki.CariVeVeresiye)]
    [InlineData(Yetki.KasaRaporlari)]
    [InlineData(Yetki.Raporlar)]
    [InlineData(Yetki.DisaAktarma)]
    public void F20_Muhasebeci_Muhasebe_Yetkilerine_Sahiptir(Yetki yetki)
    {
        Assert.True(RolYetkileri.YetkisiVarMi(Rol.Muhasebeci, yetki));
    }

    [Theory]
    [InlineData(Yetki.Satis)]
    [InlineData(Yetki.MalKabul)]
    [InlineData(Yetki.ReceteKarsilama)]
    [InlineData(Yetki.StokSayimi)]
    [InlineData(Yetki.UrunKarti)]
    [InlineData(Yetki.FiyatOnayi)]
    [InlineData(Yetki.KullaniciYonetimi)]
    [InlineData(Yetki.DenetimKaydi)]
    [InlineData(Yetki.DemoPaneli)]
    [InlineData(Yetki.Ayarlar)]
    public void F20_Muhasebeci_Satis_Stok_Ve_Yonetim_Yetkilerine_Sahip_Degildir(Yetki yetki)
    {
        Assert.False(RolYetkileri.YetkisiVarMi(Rol.Muhasebeci, yetki));
    }

    [Fact]
    public void F20_Tanimsiz_Rolun_Yetkisi_Yoktur()
    {
        Assert.Empty(RolYetkileri.Yetkileri((Rol)99));
        Assert.False(RolYetkileri.YetkisiVarMi((Rol)99, Yetki.Satis));
    }

    [Fact]
    public void F20_Yetkisi_Olan_Roller_Dogru_Listelenir()
    {
        Assert.Equal([Rol.Eczaci], RolYetkileri.YetkisiOlanRoller(Yetki.FiyatOnayi));
        Assert.Equal([Rol.Eczaci, Rol.Kalfa], RolYetkileri.YetkisiOlanRoller(Yetki.Satis));
    }

    [Fact]
    public void F20_Her_Rol_Ve_Yetkinin_Turkce_Adi_Vardir()
    {
        Assert.Equal("Eczacı", RolYetkileri.RolAdi(Rol.Eczaci));
        Assert.Equal("Kalfa", RolYetkileri.RolAdi(Rol.Kalfa));
        Assert.Equal("Muhasebeci", RolYetkileri.RolAdi(Rol.Muhasebeci));
        foreach (var yetki in Enum.GetValues<Yetki>())
        {
            Assert.False(string.IsNullOrWhiteSpace(RolYetkileri.YetkiAdi(yetki)));
        }
    }

    [Fact]
    public void F20_Pasif_Kullanicinin_Yetkisi_Yoktur()
    {
        var kullanici = Liganta.Tests.Sahteler.KimlikYardimcisi.KullaniciOlustur(Rol.Eczaci);
        kullanici.Pasiflestir();

        Assert.False(kullanici.YetkisiVarMi(Yetki.Satis));
    }
}
