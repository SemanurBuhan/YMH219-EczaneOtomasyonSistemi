using Liganta.Core.Eczane;
using Liganta.Core.Kimlik;
using Liganta.Data.Demo;

namespace Liganta.Tests.Veri;

public sealed class DemoKimlikTestleri
{
    [Fact]
    public void Demo_Eczacisi_Yakup_Buhan_Ve_Bas_Harfleri_YB()
    {
        var eczaci = Assert.Single(DemoVeriYukleyici.DemoHesaplari, h => h.Rol == Rol.Eczaci);

        Assert.Equal("Yakup Buhan", eczaci.AdSoyad);
        Assert.Equal("YB", Kullanici.BasHarfleriGetir(eczaci.AdSoyad));
    }

    [Fact]
    public void Demo_Kullanici_Adlari_Ve_Parolalari_Degismedi()
    {
        Assert.Equal(
            ["eczaci|Eczaci2026", "kalfa|Kalfa2026", "muhasebeci|Muhasebe2026"],
            DemoVeriYukleyici.DemoHesaplari.Select(h => $"{h.KullaniciAdi}|{h.Parola}"));
        Assert.Equal("Oğuzhan Dereköylü", DemoVeriYukleyici.DemoHesaplari.Single(h => h.Rol == Rol.Kalfa).AdSoyad);
        Assert.Equal("Sevgül Ilgaztepe", DemoVeriYukleyici.DemoHesaplari.Single(h => h.Rol == Rol.Muhasebeci).AdSoyad);
    }

    [Fact]
    public void Demo_Eczanesi_Kapitol_Eczanesi_Bismil_Diyarbakir()
    {
        var eczane = DemoVeriYukleyici.DemoEczane;
        var bilgi = new EczaneBilgisi(eczane.Ad, eczane.Il, eczane.Ilce, DateTime.UtcNow);

        Assert.Equal("Kapitol Eczanesi", bilgi.Ad);
        Assert.Equal("Diyarbakır", bilgi.Il);
        Assert.Equal("Bismil", bilgi.Ilce);
        Assert.Equal("Bismil, Diyarbakır", bilgi.KonumMetni);
        Assert.Equal("Kapitol Eczanesi, Bismil/Diyarbakır", new GirisEkraniBilgisi(bilgi, [], false).EczaneMetni);
    }
}
