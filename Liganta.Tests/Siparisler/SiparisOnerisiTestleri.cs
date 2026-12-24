using Liganta.Core.Arayuzler;
using Liganta.Core.Kimlik;
using Liganta.Core.Siparisler;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Siparisler;

public class SiparisOnerisiTestleri
{
    private sealed class SahteHizlar : IStokHiziRepository
    {
        public List<StokHizi> Hizlar { get; } = [];

        public (DateTime Baslangic, DateTime Bitis, DateOnly Bugun) Istenen { get; private set; }

        public Task<IReadOnlyList<StokHizi>> HizlariGetirAsync(DateTime baslangicUtc, DateTime bitisUtc, DateOnly bugun, CancellationToken iptal = default)
        {
            Istenen = (baslangicUtc, bitisUtc, bugun);
            return Task.FromResult<IReadOnlyList<StokHizi>>(Hizlar);
        }
    }

    private static StokHizi Hiz(int stok, int satilan, int kritik = 0, string ad = "Ürün") =>
        new(Guid.NewGuid(), ad, "8699504010015", true, stok, kritik, satilan);

    [Theory]
    [InlineData(20, 60, 10)]
    [InlineData(1, 60, 0)]
    [InlineData(0, 60, 0)]
    [InlineData(7, 45, 4)]
    public void Kac_Gun_Yetecegi_Ortalama_Satistan_Hesaplanir(int stok, int satilan, int beklenen) =>
        Assert.Equal(beklenen, new SiparisOnerisi(Hiz(stok, satilan), 15).KacGunYeter);

    [Fact]
    public void Satis_Yoksa_Kac_Gun_Yetecegi_Hesaplanamaz()
    {
        var oneri = new SiparisOnerisi(Hiz(12, 0), 15);

        Assert.Null(oneri.KacGunYeter);
        Assert.Equal("Hesaplanamıyor", oneri.KacGunYeterMetni);
        Assert.False(oneri.SiparisGerekliMi);
    }

    [Fact]
    public void Oneri_Hedef_Gune_Kadar_Eksik_Olan_Miktardir()
    {
        var oneri = new SiparisOnerisi(Hiz(10, 60), 15);

        Assert.Equal(20, oneri.Miktar);
        Assert.Equal("Stok 15 güne yetmiyor", oneri.Neden);
    }

    [Fact]
    public void Kritik_Seviye_Hedeften_Yuksekse_Oneri_Kritik_Seviyeye_Tamamlar()
    {
        var oneri = new SiparisOnerisi(Hiz(4, 3, kritik: 10), 15);

        Assert.Equal(6, oneri.Miktar);
        Assert.Equal("Kritik seviyenin altında", oneri.Neden);
    }

    [Fact]
    public async Task Servis_Son_30_Tam_Gune_Bakar_Ve_En_Once_Biteni_Basa_Koyar()
    {
        var hizlar = new SahteHizlar();
        hizlar.Hizlar.AddRange([Hiz(100, 3, ad: "Yeten"), Hiz(8, 30, ad: "Az kalan"), Hiz(0, 30, ad: "Biten"), Hiz(0, 0, kritik: 2, ad: "Satılmayan")]);
        var servis = new SiparisOnerisiServisi(hizlar, HerkeseIzinVerenYetkiDenetleyici.Ornek, new ZamanlayiciliSahteSaat(new DateTime(2026, 12, 24, 10, 0, 0)));

        var gerekenler = await servis.OnerileriGetirAsync(15);
        var hepsi = await servis.OnerileriGetirAsync(15, false);

        Assert.Equal(["Biten", "Az kalan", "Satılmayan"], gerekenler.Select(o => o.Hiz.UrunAdi));
        Assert.Equal(4, hepsi.Count);
        Assert.Equal(new DateOnly(2026, 12, 24), hizlar.Istenen.Bugun);
        Assert.Equal(TimeSpan.FromDays(30), hizlar.Istenen.Bitis - hizlar.Istenen.Baslangic);
    }

    [Fact]
    public async Task Muhasebeci_Siparis_Onerisini_Goremez()
    {
        var servis = new SiparisOnerisiServisi(new SahteHizlar(), new OturumYetkiDenetleyicisi(KimlikYardimcisi.OturumAc(Rol.Muhasebeci)), TimeProvider.System);

        await Assert.ThrowsAsync<YetkisizIslemHatasi>(() => servis.OnerileriGetirAsync(15));
    }
}
