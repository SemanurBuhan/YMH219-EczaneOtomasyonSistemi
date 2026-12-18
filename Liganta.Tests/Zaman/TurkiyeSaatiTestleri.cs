using Liganta.Core.Zaman;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Zaman;

public class TurkiyeSaatiTestleri
{
    [Fact]
    public void F38_Saat_20_59_Utc_Ayni_Gunun_Sonudur()
    {
        var utc = new DateTime(2026, 12, 17, 20, 59, 0, DateTimeKind.Utc);

        Assert.Equal(new DateOnly(2026, 12, 17), TurkiyeSaati.Gun(utc));
        Assert.Equal(new DateTime(2026, 12, 17, 23, 59, 0), TurkiyeSaati.Yerel(utc));
    }

    [Fact]
    public void F38_Saat_21_00_Utc_Ertesi_Gunun_Baslangicidir()
    {
        var utc = new DateTime(2026, 12, 17, 21, 0, 0, DateTimeKind.Utc);

        Assert.Equal(new DateOnly(2026, 12, 18), TurkiyeSaati.Gun(utc));
        Assert.Equal(new DateTime(2026, 12, 18, 0, 0, 0), TurkiyeSaati.Yerel(utc));
    }

    [Fact]
    public void F38_GunBaslangiciUtc_Bir_Onceki_Gunun_21_00_Utc_Degeridir_Ve_Kind_Utc_Olur()
    {
        var sonuc = TurkiyeSaati.GunBaslangiciUtc(new DateOnly(2026, 12, 18));

        Assert.Equal(new DateTime(2026, 12, 17, 21, 0, 0), sonuc);
        Assert.Equal(DateTimeKind.Utc, sonuc.Kind);
    }

    [Fact]
    public void F38_GunBaslangiciUtc_Ardisik_Iki_Gun_24_Saat_Arayla_Gelir()
    {
        var ilk = TurkiyeSaati.GunBaslangiciUtc(new DateOnly(2026, 6, 10));
        var ikinci = TurkiyeSaati.GunBaslangiciUtc(new DateOnly(2026, 6, 11));

        Assert.Equal(TimeSpan.FromHours(24), ikinci - ilk);
    }

    [Fact]
    public void F38_Yerel_Unspecified_Girdiyi_Utc_Sayar()
    {
        var sqliteDan = new DateTime(2026, 12, 18, 10, 0, 0, DateTimeKind.Unspecified);

        Assert.Equal(new DateTime(2026, 12, 18, 13, 0, 0), TurkiyeSaati.Yerel(sqliteDan));
    }

    [Fact]
    public void F38_Yerel_Utc_Girdiyi_Uc_Saat_Ileri_Alir()
    {
        var utc = new DateTime(2026, 12, 18, 10, 0, 0, DateTimeKind.Utc);

        Assert.Equal(new DateTime(2026, 12, 18, 13, 0, 0), TurkiyeSaati.Yerel(utc));
    }

    [Fact]
    public void F38_Yerel_Bos_Deger_Bos_Doner()
    {
        Assert.Null(TurkiyeSaati.Yerel((DateTime?)null));
        Assert.Equal(new DateTime(2026, 12, 18, 13, 0, 0), TurkiyeSaati.Yerel((DateTime?)new DateTime(2026, 12, 18, 10, 0, 0, DateTimeKind.Utc)));
    }

    [Fact]
    public void F38_Utc_Yerel_Saati_Utc_Ye_Ceviren_Ters_Islemdir()
    {
        var yerel = new DateTime(2026, 12, 18, 13, 0, 0);

        var utc = TurkiyeSaati.Utc(yerel);

        Assert.Equal(new DateTime(2026, 12, 18, 10, 0, 0), utc);
        Assert.Equal(DateTimeKind.Utc, utc.Kind);
        Assert.Equal(yerel, TurkiyeSaati.Yerel(utc));
    }

    [Fact]
    public void F38_SimdiUtc_Kind_Utc_Dondurur()
    {
        var saat = new SabitSaat(new DateTime(2026, 12, 18, 10, 0, 0));

        var simdi = TurkiyeSaati.SimdiUtc(saat);

        Assert.Equal(DateTimeKind.Utc, simdi.Kind);
        Assert.Equal(new DateTime(2026, 12, 18, 10, 0, 0), simdi);
    }

    [Fact]
    public void F38_SimdiYerel_Saat_Dilimi_Olarak_Makinenin_Degil_Turkiyenin_Saatini_Kullanir()
    {
        var saat = new SabitSaat(new DateTime(2026, 12, 18, 10, 0, 0));

        Assert.Equal(new DateTime(2026, 12, 18, 13, 0, 0), TurkiyeSaati.SimdiYerel(saat));
    }

    [Fact]
    public void F38_Bugun_Gece_Yarisini_Gecince_Ertesi_Gune_Kayar()
    {
        Assert.Equal(new DateOnly(2026, 12, 18), TurkiyeSaati.Bugun(new SabitSaat(new DateTime(2026, 12, 18, 20, 59, 0))));
        Assert.Equal(new DateOnly(2026, 12, 19), TurkiyeSaati.Bugun(new SabitSaat(new DateTime(2026, 12, 18, 21, 0, 0))));
    }

    [Theory]
    [InlineData(2026, 1, 15)]
    [InlineData(2026, 3, 29)]
    [InlineData(2026, 7, 1)]
    [InlineData(2026, 10, 25)]
    [InlineData(2026, 12, 31)]
    public void F38_Turkiye_Yil_Boyu_Sabit_Arti_Uc_Saattir_Yaz_Saati_Yoktur(int yil, int ay, int gun)
    {
        var utc = new DateTime(yil, ay, gun, 12, 0, 0, DateTimeKind.Utc);

        Assert.Equal(TimeSpan.FromHours(3), TurkiyeSaati.Bolge.GetUtcOffset(utc));
        Assert.Equal(utc.AddHours(3), TurkiyeSaati.Yerel(utc));
    }

    [Fact]
    public void F38_Bos_Zaman_Saglayici_Reddedilir()
    {
        Assert.Throws<ArgumentNullException>(() => TurkiyeSaati.SimdiUtc(null!));
    }
}
