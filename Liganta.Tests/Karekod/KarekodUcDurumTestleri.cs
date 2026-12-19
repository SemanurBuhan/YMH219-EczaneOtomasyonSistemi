using Liganta.Core.Karekod;
using Liganta.Core.Stok;
using Liganta.Core.Stok.Hatalar;
using Liganta.Core.Urunler;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Karekod;

public sealed class KarekodUcDurumTestleri
{
    private const string GS = "\u001D";
    private const string Gtin14 = "08699504010015";
    private static readonly DateTime Simdi2026 = new(2026, 12, 18, 9, 0, 0, DateTimeKind.Utc);

    private static string Karekod(string skt, string parti = "LOT1", string seri = "SN1") => $"01{Gtin14}17{skt}10{parti}{GS}21{seri}";

    [Theory]
    [InlineData("991231", 1999, 12, 31)]
    [InlineData("770101", 1977, 1, 1)]
    [InlineData("760101", 2076, 1, 1)]
    [InlineData("990200", 1999, 2, 28)]
    [InlineData("000200", 2000, 2, 29)]
    [InlineData("261218", 2026, 12, 18)]
    [InlineData("280200", 2028, 2, 29)]
    public void Iki_Haneli_Yil_GS1_Kayan_Pencereyle_Dogru_Yuzyila_Yerlesir(string skt, int yil, int ay, int gun)
    {
        var cozucu = new KarekodCozucu(new SabitSaat(Simdi2026));

        var bilgi = cozucu.Coz(Karekod(skt));

        Assert.Equal(new DateOnly(yil, ay, gun), bilgi.SonKullanmaTarihi);
    }

    [Theory]
    [InlineData(2026, "770101", 1977)]
    [InlineData(2026, "760101", 2076)]
    [InlineData(2049, "990101", 2099)]
    [InlineData(2049, "000101", 2000)]
    [InlineData(2050, "990101", 2099)]
    [InlineData(2050, "000101", 2100)]
    [InlineData(2051, "010101", 2101)]
    [InlineData(2051, "020101", 2002)]
    [InlineData(2099, "490101", 2149)]
    [InlineData(2099, "500101", 2050)]
    [InlineData(2000, "500101", 2050)]
    [InlineData(2000, "510101", 1951)]
    public void GS1_Penceresi_49_Yil_Gecmisten_50_Yil_Gelecege_Kadardir(int buYil, string skt, int beklenenYil)
    {
        var cozucu = new KarekodCozucu(new SabitSaat(new DateTime(buYil, 6, 1, 9, 0, 0, DateTimeKind.Utc)));

        var yil = cozucu.Coz(Karekod(skt)).SonKullanmaTarihi.Year;

        Assert.Equal(beklenenYil, yil);
        Assert.InRange(yil - buYil, -49, 50);
    }

    [Theory]
    [InlineData(20, 30, 1977)]
    [InlineData(21, 30, 2077)]
    public void Yuzyil_Penceresi_Turkiye_Saatiyle_Yilbasinda_Kayar(int saat, int dakika, int beklenenYil)
    {
        var cozucu = new KarekodCozucu(new SabitSaat(new DateTime(2026, 12, 31, saat, dakika, 0, DateTimeKind.Utc)));

        Assert.Equal(beklenenYil, cozucu.Coz(Karekod("770101")).SonKullanmaTarihi.Year);
    }

    [Fact]
    public void TryCoz_De_Ayni_Yuzyil_Kuralini_Uygular()
    {
        var cozucu = new KarekodCozucu(new SabitSaat(Simdi2026));

        Assert.True(cozucu.TryCoz(Karekod("991231"), out var bilgi));
        Assert.Equal(1999, bilgi.SonKullanmaTarihi.Year);
    }

    [Fact]
    public async Task Yili_99_Olan_Karekodlu_Kutu_Miadi_Gecmis_Sayilip_Stoga_Alinmaz()
    {
        var (servis, _) = Kur(Simdi2026);

        var hata = await Assert.ThrowsAsync<MiadiGecmisUrunHatasi>(() => servis.KarekodlaGirisYapAsync(Karekod("991231"), 10m));

        Assert.Contains("1999", hata.Message);
    }

    [Theory]
    [InlineData(2026, 12, 31, 20, 59, true)]
    [InlineData(2026, 12, 31, 21, 0, false)]
    [InlineData(2026, 12, 31, 21, 1, false)]
    [InlineData(2026, 12, 30, 21, 0, true)]
    public async Task Son_Kullanma_Gunu_Turkiye_Saatiyle_Gece_Yarisina_Kadar_Kabul_Edilir(int yil, int ay, int gun, int saat, int dakika, bool kabulEdilir)
    {
        var (servis, stok) = Kur(new DateTime(yil, ay, gun, saat, dakika, 0, DateTimeKind.Utc));

        var giris = () => servis.KarekodlaGirisYapAsync(Karekod("261231"), 10m);

        if (kabulEdilir)
        {
            var sonuc = await giris();
            Assert.Equal(new DateOnly(2026, 12, 31), sonuc.SonKullanmaTarihi);
            Assert.Single(stok.Kutular);
        }
        else
        {
            await Assert.ThrowsAsync<MiadiGecmisUrunHatasi>(giris);
            Assert.Empty(stok.Kutular);
        }
    }

    [Theory]
    [InlineData("01" + Gtin14 + "1728123110LOT121SN1")]
    [InlineData("01" + Gtin14 + "17281231" + "10" + "LOT1")]
    [InlineData("01" + Gtin14 + "17281331" + "10LOT1" + GS + "21SN1")]
    [InlineData("01" + Gtin14 + "17280230" + "10LOT1" + GS + "21SN1")]
    [InlineData("01" + "08699504010012" + "17281231" + "10LOT1" + GS + "21SN1")]
    public void Eksik_Ayrac_Yanlis_Kontrol_Hanesi_Ya_Da_Gecersiz_Tarih_Yol_Gosteren_Hatayla_Reddedilir(string veri)
    {
        var cozucu = new KarekodCozucu(new SabitSaat(Simdi2026));

        var hata = Assert.Throws<GecersizKarekodHatasi>(() => cozucu.Coz(veri));

        Assert.False(string.IsNullOrWhiteSpace(hata.Message));
        Assert.False(cozucu.TryCoz(veri, out _));
    }

    private static (StokServisi Servis, SahteStokRepository Stok) Kur(DateTime simdiUtc)
    {
        var saat = new SabitSaat(simdiUtc);
        var urunler = new SahteUrunRepository();
        urunler.Urunler.Add(new IlacDisiUrun("Bepanthen Krem 30 g", new Barkod("8699504010015"), 150m, 20, 2, UrunKategorisi.Diger));
        var stok = new SahteStokRepository();
        return (new StokServisi(urunler, stok, new KarekodCozucu(saat), saat), stok);
    }
}
