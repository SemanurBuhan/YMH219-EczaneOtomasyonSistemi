using Liganta.Core.DisSistemler;
using Liganta.Core.Urunler;
using Liganta.Data.Demo;
using Liganta.Tests.Sahteler;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Tests.Veri;

public sealed class DemoVeriBoyutuTestleri : IDisposable
{
    private static readonly DateTime Simdi = new(2026, 12, 23, 9, 0, 0, DateTimeKind.Utc);

    private readonly SqliteBaglami _veri = new();

    public void Dispose() => _veri.Dispose();

    [Fact]
    public async Task Kucuk_Demo_Verisi_Az_Urunle_Gelir_Ama_Demo_Recetelerinin_Ve_Hastalarinin_Butun_Ilaclarini_Icerir()
    {
        await using (var baglam = _veri.YeniBaglam())
        {
            await new DemoVeriYukleyici(KimlikYardimcisi.HizliOzetleyici, DemoVeriBoyutu.Kucuk).YukleAsync(baglam, Simdi);
        }

        await using var kontrol = _veri.YeniBaglam();
        var adlar = (await kontrol.Urunler.Select(u => u.Ad).ToListAsync()).ToHashSet();
        Assert.InRange(adlar.Count, 50, 120);
        Assert.True(await kontrol.Urunler.OfType<IlacDisiUrun>().AnyAsync());
        Assert.True(await kontrol.Satislar.AnyAsync());
        Assert.All(DemoEReceteleri.IlacAdlari, ad => Assert.Contains(ad, adlar));
        Assert.All(await kontrol.KronikIlaclar.Select(k => k.IlacAdi).ToListAsync(), ad => Assert.Contains(ad, adlar));
    }
}
