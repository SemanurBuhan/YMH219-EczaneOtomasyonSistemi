using Liganta.Core.DisSistemler;
using Liganta.Core.Sut.Takip;

namespace Liganta.Tests.Sut;

public class SutBildirimleriTestleri
{
    private static readonly DateTime Simdi = new(2026, 12, 28, 6, 0, 0, DateTimeKind.Utc);

    private static async Task<List<SutDuyurusu>> DuyurularAsync() =>
        (await new GecmisSutDuyuruKaynagi(new Random(1)).DuyurulariGetirAsync(new DateOnly(2026, 12, 28)))
            .Select(t => new SutDuyurusu(t, Guid.NewGuid(), null, Simdi)).ToList();

    [Theory]
    [InlineData(-1, "")]
    [InlineData(0, "")]
    [InlineData(1, "1")]
    [InlineData(3, "3")]
    [InlineData(9, "9")]
    [InlineData(10, "9+")]
    [InlineData(12, "9+")]
    public void Rozet_Metni_Sifirda_Bos_Dokuzdan_Fazlada_Artili(int sayi, string beklenen) =>
        Assert.Equal(beklenen, SutBildirimleri.RozetMetni(sayi));

    [Fact]
    public async Task Gosterilen_Duyuru_Sayidan_Duser_Yeni_Gelen_Sayilir()
    {
        var duyurular = await DuyurularAsync();
        var bildirimler = new SutBildirimleri();
        bildirimler.Guncelle(duyurular.Take(2).ToList());
        Assert.Equal(2, bildirimler.Sayi);

        bildirimler.GosterildiIsaretle(bildirimler.Okunmamislar);
        Assert.Equal(0, bildirimler.Sayi);

        bildirimler.Guncelle(duyurular);
        Assert.Equal(1, bildirimler.Sayi);
        Assert.Equal(duyurular[2].Id, Assert.Single(bildirimler.Okunmamislar).Id);
    }

    [Fact]
    public async Task Soru_Cevabinda_Gosterilenler_Sonradan_Yuklense_De_Yeni_Sayilmaz()
    {
        var eskiler = await DuyurularAsync();
        var yeni = new SutDuyurusu((await new GecmisSutDuyuruKaynagi(new Random(1)).SiradakileriGetirAsync(new DateOnly(2026, 12, 28)))[0], Guid.NewGuid(), null, Simdi.AddMinutes(5));
        var bildirimler = new SutBildirimleri();

        bildirimler.GosterildiIsaretle(Simdi.AddMinutes(1));
        bildirimler.Guncelle([.. eskiler, yeni]);

        Assert.Equal(1, bildirimler.Sayi);
        Assert.Equal(yeni.Id, Assert.Single(bildirimler.Okunmamislar).Id);
    }

    [Fact]
    public async Task Karar_Verilen_Duyuru_Sayilmaz()
    {
        var duyurular = await DuyurularAsync();
        duyurular[0].Onayla(Simdi, Guid.NewGuid());
        var bildirimler = new SutBildirimleri();

        bildirimler.Guncelle(duyurular);

        Assert.Equal(2, bildirimler.Sayi);
    }
}
