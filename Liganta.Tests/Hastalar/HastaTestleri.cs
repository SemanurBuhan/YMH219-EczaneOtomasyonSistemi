using Liganta.Core.Hastalar;

namespace Liganta.Tests.Hastalar;

public class HastaTestleri
{
    private static readonly DateTime Kayit = new(2026, 12, 19, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Bugun = new(2026, 12, 19);

    private static Hasta Yeni(string ad = "Ayşe Yılmaz", TcKimlikNo? tc = null, TelefonNumarasi? telefon = null, DateOnly? dogum = null)
        => new(ad, tc, telefon, dogum, Kayit);

    [Fact]
    public void F42_Yeni_Hasta_Aktif_Ve_Smssiz_Baslar()
    {
        var hasta = Yeni();

        Assert.True(hasta.Aktif);
        Assert.False(hasta.SmsIzni);
        Assert.False(hasta.KvkkRizasiVarMi);
        Assert.NotEqual(Guid.Empty, hasta.Id);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("A")]
    public void F42_Cok_Kisa_Ya_Da_Bos_Ad_Reddedilir(string ad)
    {
        Assert.Throws<HastaHatasi>(() => Yeni(ad));
    }

    [Fact]
    public void F42_Cok_Uzun_Ad_Reddedilir()
    {
        Assert.Throws<HastaHatasi>(() => Yeni(new string('a', Hasta.AdSoyadEnFazlaUzunluk + 1)));
        Assert.Equal(Hasta.AdSoyadEnFazlaUzunluk, Yeni(new string('a', Hasta.AdSoyadEnFazlaUzunluk)).AdSoyad.Length);
    }

    [Fact]
    public void F42_Ad_Fazla_Bosluklardan_Temizlenir()
    {
        Assert.Equal("Ayşe Yılmaz", Yeni("  Ayşe    Yılmaz ").AdSoyad);
    }

    [Fact]
    public void F42_Gelecek_Dogum_Tarihi_Reddedilir()
    {
        var hata = Assert.Throws<HastaHatasi>(() => Yeni(dogum: Bugun.AddDays(1)));

        Assert.Contains("bugünden sonra", hata.Message);
    }

    [Fact]
    public void F42_Bugun_Dogan_Kabul_Edilir()
    {
        Assert.Equal(0, Yeni(dogum: Bugun).Yas(Bugun));
    }

    [Fact]
    public void F42_Yuz_Otuz_Yildan_Eski_Dogum_Tarihi_Reddedilir_Sinir_Kabul_Edilir()
    {
        Assert.Throws<HastaHatasi>(() => Yeni(dogum: Bugun.AddYears(-130).AddDays(-1)));
        Assert.Equal(130, Yeni(dogum: Bugun.AddYears(-130)).Yas(Bugun));
    }

    [Fact]
    public void F42_Yas_Dogum_Gunu_Gelmeden_Bir_Eksik_Hesaplanir()
    {
        var hasta = Yeni(dogum: new DateOnly(2000, 12, 20));

        Assert.Equal(25, hasta.Yas(Bugun));
        Assert.Equal(26, hasta.Yas(new DateOnly(2026, 12, 20)));
        Assert.Null(Yeni().Yas(Bugun));
    }

    [Fact]
    public void F42_Bilgi_Guncellenirken_Gecersiz_Dogum_Tarihi_Hastayi_Bozmaz()
    {
        var hasta = Yeni(dogum: new DateOnly(1990, 1, 1));

        Assert.Throws<HastaHatasi>(() => hasta.BilgileriGuncelle("Ayşe Yılmaz", null, null, Bugun.AddDays(3), Bugun));

        Assert.Equal(new DateOnly(1990, 1, 1), hasta.DogumTarihi);
    }

    [Fact]
    public void E14_Sms_Izni_Telefon_Olmadan_Verilmez()
    {
        var hasta = Yeni();
        hasta.KvkkRizasiAl(Kayit);

        var hata = Assert.Throws<HastaHatasi>(() => hasta.SmsIzniDegistir(true));

        Assert.Contains("telefon", hata.Message);
        Assert.False(hasta.SmsIzni);
    }

    [Fact]
    public void E14_Sms_Izni_Kvkk_Onayi_Olmadan_Verilmez()
    {
        var hasta = Yeni(telefon: TelefonNumarasi.Olustur("532 123 45 67"));

        var hata = Assert.Throws<HastaHatasi>(() => hasta.SmsIzniDegistir(true));

        Assert.Contains("KVKK", hata.Message);
        Assert.False(hasta.SmsIzni);
    }

    [Fact]
    public void F42_Telefon_Ve_Kvkk_Varsa_Sms_Izni_Verilir_Ve_Geri_Alinir()
    {
        var hasta = Yeni(telefon: TelefonNumarasi.Olustur("532 123 45 67"));
        hasta.KvkkRizasiAl(Kayit);

        hasta.SmsIzniDegistir(true);
        Assert.True(hasta.SmsIzni);
        hasta.SmsIzniDegistir(false);
        Assert.False(hasta.SmsIzni);
    }

    [Fact]
    public void E14_Sms_Izni_Kapatmak_Telefon_Ya_Da_Kvkk_Istemez()
    {
        var hasta = Yeni();

        hasta.SmsIzniDegistir(false);

        Assert.False(hasta.SmsIzni);
    }

    [Fact]
    public void E14_Telefon_Silinince_Sms_Izni_Kalkar()
    {
        var hasta = Yeni(telefon: TelefonNumarasi.Olustur("532 123 45 67"));
        hasta.KvkkRizasiAl(Kayit);
        hasta.SmsIzniDegistir(true);

        hasta.BilgileriGuncelle("Ayşe Yılmaz", null, null, null, Bugun);

        Assert.False(hasta.SmsIzni);
        Assert.Null(hasta.Telefon);
    }

    [Fact]
    public void F42_Kvkk_Riza_Zamani_Ilk_Onayda_Sabit_Kalir()
    {
        var hasta = Yeni();
        var ilk = Kayit.AddHours(1);

        hasta.KvkkRizasiAl(ilk);
        hasta.KvkkRizasiAl(ilk.AddDays(5));

        Assert.Equal(ilk, hasta.KvkkRizaZamani);
        Assert.True(hasta.KvkkRizasiVarMi);
    }

    [Fact]
    public void F42_Pasiflestirilen_Hasta_Yeniden_Aktiflestirilir()
    {
        var hasta = Yeni();

        hasta.Pasiflestir();
        Assert.False(hasta.Aktif);
        hasta.Aktiflestir();
        Assert.True(hasta.Aktif);
    }
}
