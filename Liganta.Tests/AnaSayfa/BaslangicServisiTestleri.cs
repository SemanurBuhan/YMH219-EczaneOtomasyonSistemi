using Liganta.Core.AnaSayfa;
using Liganta.Core.Arayuzler;
using Liganta.Core.Kimlik;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.AnaSayfa;

public class BaslangicServisiTestleri
{
    private static Task<IReadOnlyList<BaslangicAdimi>> AdimlarAsync(BaslangicDurumu durum, Rol rol = Rol.Eczaci)
    {
        var oturum = new OturumYoneticisi();
        oturum.Baslat(KimlikYardimcisi.KullaniciOlustur(rol, "deneme"), new DateTime(2026, 12, 24, 9, 0, 0, DateTimeKind.Utc));
        return new BaslangicServisi(new SabitDurum(durum), new OturumYetkiDenetleyicisi(oturum)).AdimlariGetirAsync();
    }

    [Fact]
    public async Task Yeni_Eczanede_Uc_Adim_Sirayla_Gosterilir()
    {
        var adimlar = await AdimlarAsync(new BaslangicDurumu(false, false, false, false));

        Assert.Equal([BaslangicAdimiTuru.StokYukle, BaslangicAdimiTuru.CalisanEkle, BaslangicAdimiTuru.KasaAc], adimlar.Select(a => a.Tur));
        Assert.All(adimlar, a => Assert.False(a.Tamam));
    }

    [Fact]
    public async Task Yapilan_Adim_Tamam_Gorunur()
    {
        var adimlar = await AdimlarAsync(new BaslangicDurumu(true, false, true, false));

        Assert.Equal([true, false, true], adimlar.Select(a => a.Tamam));
    }

    [Theory]
    [InlineData(true, true, true, false)]
    [InlineData(false, false, false, true)]
    public async Task Hepsi_Tamamsa_Ya_Da_Satis_Yapildiysa_Liste_Gosterilmez(bool stok, bool calisan, bool kasa, bool satis)
    {
        Assert.Empty(await AdimlarAsync(new BaslangicDurumu(stok, calisan, kasa, satis)));
    }

    [Theory]
    [InlineData(Rol.Kalfa)]
    [InlineData(Rol.Muhasebeci)]
    public async Task Listeyi_Yalnizca_Eczaci_Gorur(Rol rol)
    {
        Assert.Empty(await AdimlarAsync(new BaslangicDurumu(false, false, false, false), rol));
    }

    private sealed class SabitDurum(BaslangicDurumu durum) : IBaslangicDurumuRepository
    {
        public Task<BaslangicDurumu> DurumGetirAsync(CancellationToken iptal = default) => Task.FromResult(durum);
    }
}
