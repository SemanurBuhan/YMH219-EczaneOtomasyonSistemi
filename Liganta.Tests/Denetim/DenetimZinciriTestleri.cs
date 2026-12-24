using Liganta.Core.Arayuzler;
using Liganta.Core.Denetim;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Denetim;

public sealed class DenetimZinciriTestleri
{
    private static readonly DateTime Simdi = new(2026, 12, 24, 9, 0, 0, DateTimeKind.Utc);

    private readonly SahteOzet _hesaplayici = new();

    private List<DenetimKaydi> Zincir(int sayi)
    {
        var kayitlar = new List<DenetimKaydi>();
        var onceki = DenetimZinciri.BaslangicOzeti;
        for (var i = 1; i <= sayi; i++)
        {
            var kayit = new DenetimKaydi(Simdi.AddMinutes(i), DenetimIslemi.Cikis, null, "ayse", $"kayıt {i}");
            kayit.ZincireEkle(i, onceki, _hesaplayici);
            onceki = kayit.Ozet;
            kayitlar.Add(kayit);
        }
        return kayitlar;
    }

    private ZincirSonucu Dogrula(IReadOnlyList<DenetimKaydi> kayitlar, params GunlukOzet[] ozetler) =>
        new ZincirDogrulayici(_hesaplayici).Dogrula(kayitlar, ozetler);

    [Fact]
    public void Saglam_Zincir_Dogrulanir()
    {
        var sonuc = Dogrula(Zincir(5));

        Assert.True(sonuc.SaglamMi);
        Assert.Equal(5, sonuc.KayitSayisi);
        Assert.Contains("Kayıtlar sağlam", sonuc.Mesaj);
    }

    [Fact]
    public void Bos_Kayit_Saglam_Sayilir() => Assert.True(Dogrula([]).SaglamMi);

    [Fact]
    public void Araya_Konan_Farkli_Kayit_Bulunur()
    {
        var kayitlar = Zincir(4);
        var sahte = new DenetimKaydi(Simdi, DenetimIslemi.Cikis, null, "ayse", "sahte");
        sahte.ZincireEkle(3, kayitlar[1].Ozet, _hesaplayici);
        kayitlar[2] = sahte;

        var sonuc = Dogrula(kayitlar);

        Assert.False(sonuc.SaglamMi);
        Assert.Equal(kayitlar[3].Id, sonuc.BozukKayitId);
    }

    [Fact]
    public void Aradan_Silinen_Kayit_Bulunur()
    {
        var kayitlar = Zincir(4);
        kayitlar.RemoveAt(1);

        var sonuc = Dogrula(kayitlar);

        Assert.False(sonuc.SaglamMi);
        Assert.Contains("3. kayıttan önceki 1 kayıt silinmiş", sonuc.Mesaj);
    }

    [Fact]
    public void Sondan_Silinen_Kayit_Gunluk_Ozetle_Bulunur()
    {
        var kayitlar = Zincir(4);
        var gunluk = new GunlukOzet(new DateOnly(2026, 12, 24), 4, kayitlar[3].Ozet, kayitlar[0].Ozet);
        kayitlar.RemoveAt(3);

        Assert.True(Dogrula(kayitlar).SaglamMi);
        Assert.Contains("sondan kayıt silinmiş", Dogrula(kayitlar, gunluk).Mesaj);
    }

    [Fact]
    public void Bastan_Yazilan_Zincir_Gunluk_Ozetle_Bulunur()
    {
        var kayitlar = Zincir(3);
        var gunluk = new GunlukOzet(new DateOnly(2026, 12, 24), 2, "baska", kayitlar[0].Ozet);

        Assert.Equal(kayitlar[1].Id, Dogrula(kayitlar, gunluk).BozukKayitId);
    }

    [Fact]
    public void Eski_Zincirin_Gunluk_Ozeti_Dikkate_Alinmaz() =>
        Assert.True(Dogrula(Zincir(2), new GunlukOzet(new DateOnly(2026, 12, 1), 900, "eski", "eski-bas")).SaglamMi);

    [Fact]
    public void Zaman_Mikrosaniyeye_Yuvarlanir()
    {
        var kayit = new DenetimKaydi(Simdi.AddTicks(1234567), DenetimIslemi.Cikis, null, null);

        Assert.Equal(Simdi.AddTicks(1234560), kayit.Tarih);
    }

    [Fact]
    public void Kayit_Zincire_Iki_Kez_Eklenemez()
    {
        var kayit = Zincir(1)[0];

        Assert.Throws<InvalidOperationException>(() => kayit.ZincireEkle(2, "x", _hesaplayici));
    }

    [Fact]
    public void Sha256_Bilinen_Degeri_Verir() =>
        Assert.Equal("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", new Sha256OzetHesaplayici().Hesapla("abc"));

    [Fact]
    public async Task Gunluk_Ozet_Dosyaya_Yazilir_Ve_Okunur()
    {
        var klasor = Directory.CreateTempSubdirectory("liganta-ozet");
        try
        {
            var defter = new DosyaGunlukOzetDefteri(Path.Combine(klasor.FullName, "alt", "ozet.txt"));
            var ozet = new GunlukOzet(new DateOnly(2026, 12, 24), 12, "a", "b");
            Assert.Empty(await defter.OkuAsync());

            await defter.EkleAsync(ozet);
            await defter.EkleAsync(ozet with { Sira = 13 });

            Assert.Equal([ozet, ozet with { Sira = 13 }], await defter.OkuAsync());
        }
        finally
        {
            klasor.Delete(true);
        }
    }

    private sealed class SahteOzet : IOzetHesaplayici
    {
        public string Hesapla(string metin) => "ozet:" + string.GetHashCode(metin, StringComparison.Ordinal);
    }
}
