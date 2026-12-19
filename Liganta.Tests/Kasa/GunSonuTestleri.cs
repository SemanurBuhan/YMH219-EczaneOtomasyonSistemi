using Liganta.Core.Kasalar;

namespace Liganta.Tests.Kasa;

public class GunSonuTestleri
{
    private static readonly DateTime Acilis = new(2026, 12, 19, 6, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Sonra = Acilis.AddHours(8);
    private static readonly Guid Kullanici = Guid.NewGuid();

    private static KasaOturumu HareketliOturum()
    {
        var oturum = new KasaOturumu(100m, Kullanici, Acilis);
        oturum.HareketEkle(KasaHareketTuru.NakitSatis, 400m, Acilis.AddHours(1), Kullanici, null, Guid.NewGuid());
        oturum.HareketEkle(KasaHareketTuru.KartSatis, 250m, Acilis.AddHours(2), Kullanici, null, Guid.NewGuid());
        oturum.HareketEkle(KasaHareketTuru.Masraf, 50m, Acilis.AddHours(3), Kullanici, "kargo");
        return oturum;
    }

    [Fact]
    public void E21_Sayilan_Beklenenle_Esitse_Fark_Yok_Ve_Fark_Hareketi_Yazilmaz()
    {
        var oturum = HareketliOturum();

        var farkHareketi = oturum.Kapat(450m, null, Sonra, Kullanici);

        Assert.Null(farkHareketi);
        Assert.Equal(KasaFarkTuru.Yok, oturum.FarkTuru);
        Assert.Equal(0m, oturum.SayimFarki);
        Assert.False(oturum.AcikMi);
    }

    [Fact]
    public void E21_Sayilan_Fazlaysa_Fark_Fazla_Olur_Ve_Sayim_Fazlasi_Yazilir()
    {
        var oturum = HareketliOturum();

        var farkHareketi = oturum.Kapat(460m, null, Sonra, Kullanici);

        Assert.Equal(KasaFarkTuru.Fazla, oturum.FarkTuru);
        Assert.Equal(10m, oturum.SayimFarki);
        Assert.NotNull(farkHareketi);
        Assert.Equal(KasaHareketTuru.SayimFazlasi, farkHareketi.Tur);
        Assert.Equal(10m, farkHareketi.Tutar);
        Assert.Equal(450m, oturum.BeklenenNakit);
    }

    [Fact]
    public void E21_Sayilan_Eksikse_Fark_Eksik_Olur_Ve_Sayim_Eksigi_Yazilir()
    {
        var oturum = HareketliOturum();

        var farkHareketi = oturum.Kapat(430m, null, Sonra, Kullanici);

        Assert.Equal(KasaFarkTuru.Eksik, oturum.FarkTuru);
        Assert.Equal(-20m, oturum.SayimFarki);
        Assert.Equal(20m, oturum.FarkTutari);
        Assert.NotNull(farkHareketi);
        Assert.Equal(KasaHareketTuru.SayimEksigi, farkHareketi.Tur);
        Assert.Equal(20m, farkHareketi.Tutar);
    }

    [Fact]
    public void E21_Sayim_Farki_Beklenen_Nakdi_Degistirmez()
    {
        var oturum = HareketliOturum();
        var once = oturum.BeklenenNakit;

        oturum.Kapat(0m, null, Sonra, Kullanici);

        Assert.Equal(once, oturum.BeklenenNakit);
        Assert.Equal(-450m, oturum.SayimFarki);
    }

    [Fact]
    public void E21_Pos_Farki_Pos_Toplami_Eksi_Kart_Toplami()
    {
        var oturum = HareketliOturum();

        oturum.Kapat(450m, 260m, Sonra, Kullanici);

        Assert.Equal(10m, oturum.PosFarki);
    }

    [Fact]
    public void E21_Pos_Toplami_Eksikse_Pos_Farki_Eksi_Olur()
    {
        var oturum = HareketliOturum();

        oturum.Kapat(450m, 200m, Sonra, Kullanici);

        Assert.Equal(-50m, oturum.PosFarki);
    }

    [Fact]
    public void E21_Pos_Toplami_Girilmediyse_Pos_Farki_Bos()
    {
        var oturum = HareketliOturum();

        oturum.Kapat(450m, null, Sonra, Kullanici);

        Assert.Null(oturum.PosFarki);
    }

    [Fact]
    public void E21_Eksi_Sayilan_Nakit_Ve_Eksi_Pos_Toplami_Reddedilir()
    {
        var oturum = HareketliOturum();

        Assert.Throws<KasaHatasi>(() => oturum.Kapat(-1m, null, Sonra, Kullanici));
        Assert.Throws<KasaHatasi>(() => oturum.Kapat(450m, -1m, Sonra, Kullanici));
        Assert.True(oturum.AcikMi);
    }

    [Fact]
    public void E21_Acilistan_Once_Gun_Sonu_Yapilamaz()
    {
        var oturum = HareketliOturum();

        Assert.Throws<KasaHatasi>(() => oturum.Kapat(450m, null, Acilis.AddMinutes(-5), Kullanici));
    }

    [Fact]
    public void E21_Gun_Sonu_Ozeti_Toplamlari_Dogru_Verir()
    {
        var oturum = HareketliOturum();
        oturum.HareketEkle(KasaHareketTuru.NakitTahsilat, 30m, Acilis.AddHours(4), Kullanici);
        oturum.HareketEkle(KasaHareketTuru.ParaYatirma, 20m, Acilis.AddHours(5), Kullanici);
        oturum.HareketEkle(KasaHareketTuru.ParaCekme, 10m, Acilis.AddHours(6), Kullanici);
        oturum.Kapat(490m, 250m, Sonra, Kullanici);

        var ozet = GunSonuOzeti.Olustur(oturum);

        Assert.Equal(100m, ozet.AcilisNakdi);
        Assert.Equal(400m, ozet.NakitSatisToplami);
        Assert.Equal(30m, ozet.NakitTahsilatToplami);
        Assert.Equal(20m, ozet.ParaYatirmaToplami);
        Assert.Equal(50m, ozet.MasrafToplami);
        Assert.Equal(10m, ozet.ParaCekmeToplami);
        Assert.Equal(490m, ozet.BeklenenNakit);
        Assert.Equal(490m, ozet.SayilanNakit);
        Assert.Equal(KasaFarkTuru.Yok, ozet.FarkTuru);
        Assert.Equal(250m, ozet.KartToplami);
        Assert.Equal(0m, ozet.PosFarki);
        Assert.True(ozet.KapandiMi);
    }

    [Fact]
    public void E21_Fark_Metni_Turkce_Para_Bicimiyle_Yazilir()
    {
        var fazla = HareketliOturum();
        fazla.Kapat(1234.56m + 450m, null, Sonra, Kullanici);
        var eksik = HareketliOturum();
        eksik.Kapat(449.5m, null, Sonra, Kullanici);
        var tutan = HareketliOturum();
        tutan.Kapat(450m, null, Sonra, Kullanici);
        var sayilmamis = HareketliOturum();

        Assert.Equal("Kasa ₺1.234,56 fazla.", GunSonuOzeti.Olustur(fazla).FarkMetni);
        Assert.Equal("Kasa ₺0,50 eksik.", GunSonuOzeti.Olustur(eksik).FarkMetni);
        Assert.Equal("Kasa tuttu, fark yok.", GunSonuOzeti.Olustur(tutan).FarkMetni);
        Assert.Equal("Henüz sayılmadı.", GunSonuOzeti.Olustur(sayilmamis).FarkMetni);
    }

    [Fact]
    public void E21_Pos_Metni_Fark_Yonune_Gore_Degisir()
    {
        var esit = HareketliOturum();
        esit.Kapat(450m, 250m, Sonra, Kullanici);
        var fazla = HareketliOturum();
        fazla.Kapat(450m, 251.5m, Sonra, Kullanici);
        var az = HareketliOturum();
        az.Kapat(450m, 240m, Sonra, Kullanici);
        var girilmedi = HareketliOturum();
        girilmedi.Kapat(450m, null, Sonra, Kullanici);

        Assert.Contains("POS ile aynı", GunSonuOzeti.Olustur(esit).PosMetni);
        Assert.Contains("₺1,50 fazla", GunSonuOzeti.Olustur(fazla).PosMetni);
        Assert.Contains("₺10,00 az", GunSonuOzeti.Olustur(az).PosMetni);
        Assert.Contains("POS toplamı girilmedi", GunSonuOzeti.Olustur(girilmedi).PosMetni);
    }

    [Fact]
    public void E21_Bos_Oturumdan_Ozet_Olusturulamaz()
    {
        Assert.Throws<ArgumentNullException>(() => GunSonuOzeti.Olustur(null!));
    }
}
