using Liganta.Core.AnaSayfa;
using Liganta.Core.Arayuzler;
using Liganta.Core.GidenKutusu;
using Liganta.Core.Karekod;
using Liganta.Core.Kasalar;
using Liganta.Core.Kimlik;
using Liganta.Core.Raporlar;
using Liganta.Core.Stok;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.AnaSayfa;

public class BekleyenIsTestleri
{
    private static readonly DateTime Simdi = new(2026, 12, 24, 10, 0, 0, DateTimeKind.Utc);

    private sealed record SahteKaynak(Yetki GerekliYetki, IlgilenilecekIs? Is) : IBekleyenIsKaynagi
    {
        public Task<IlgilenilecekIs?> GetirAsync(CancellationToken iptal = default) => Task.FromResult(Is);
    }

    private sealed class SahteRaporlar : IRaporServisi
    {
        public Task<IReadOnlyList<GunlukSatisOzeti>> GunlukSatislariGetirAsync(int gunSayisi, CancellationToken iptal = default) =>
            Task.FromResult<IReadOnlyList<GunlukSatisOzeti>>([
                new(new DateOnly(2026, 12, 24), 3, 1, 90m, 0m, 0m, 0m, 90m),
                new(new DateOnly(2026, 12, 23), 5, 0, 200m, 0m, 0m, 0m, 200m)]);

        public Task<IReadOnlyList<CokSatanUrun>> EnCokSatanlariGetirAsync(int gunSayisi, CancellationToken iptal = default) =>
            Task.FromResult<IReadOnlyList<CokSatanUrun>>([]);
    }

    private static IlgilenilecekIs Is(IlgilenilecekIsTuru tur, IsOnemi onem) => new(tur, onem, 1, tur.ToString(), string.Empty, "Aç");

    private static AnaSayfaOzetServisi Servis(Rol? rol, params IBekleyenIsKaynagi[] kaynaklar)
    {
        var urunler = new SahteUrunRepository();
        var saat = new AyarlanabilirSaat(Simdi);
        var oturum = rol is { } r ? KimlikYardimcisi.OturumAc(r) : new OturumYoneticisi();
        return new AnaSayfaOzetServisi(new StokServisi(urunler, new SahteStokRepository(), new KarekodCozucu(), saat), urunler, saat, null,
            new OturumYetkiDenetleyicisi(oturum), kaynaklar, new SahteRaporlar());
    }

    [Fact]
    public async Task Isler_Onem_Sirasiyla_Ve_Yalnizca_Yetkisi_Olana_Gorunur()
    {
        IBekleyenIsKaynagi[] kaynaklar =
        [
            new SahteKaynak(Yetki.CariVeVeresiye, Is(IlgilenilecekIsTuru.AcikVeresiye, IsOnemi.Dusuk)),
            new SahteKaynak(Yetki.ReceteKarsilama, Is(IlgilenilecekIsTuru.BekleyenRecete, IsOnemi.Yuksek)),
            new SahteKaynak(Yetki.Hastalar, null)
        ];

        var eczaci = await Servis(Rol.Eczaci, kaynaklar).IlgilenilecekIsleriGetirAsync();
        var kalfa = await Servis(Rol.Kalfa, kaynaklar).IlgilenilecekIsleriGetirAsync();
        var girisYok = await Servis(null, kaynaklar).IlgilenilecekIsleriGetirAsync();

        Assert.Equal([IlgilenilecekIsTuru.BekleyenRecete, IlgilenilecekIsTuru.AcikVeresiye], eczaci.Select(i => i.Tur));
        Assert.Equal(IlgilenilecekIsTuru.BekleyenRecete, Assert.Single(kalfa).Tur);
        Assert.Empty(girisYok);
    }

    [Fact]
    public async Task Bugunku_Satis_Rapor_Yetkisi_Olana_Gosterilir()
    {
        var eczaci = await Servis(Rol.Eczaci).OzetGetirAsync();
        var kalfa = await Servis(Rol.Kalfa).OzetGetirAsync();

        Assert.Equal("₺90,00", eczaci.Satis!.TutarMetni);
        Assert.Equal("3 satış, 1 tanesi reçeteli. Dün ₺200,00", eczaci.Satis.AciklamaMetni);
        Assert.Null(kalfa.Satis);
    }

    [Fact]
    public async Task E10_Giden_Kutusunda_Recete_Varsa_Is_Olusur()
    {
        var gidenler = new SahteGidenKutusuRepository();
        var kaynak = new BekleyenReceteIsi(gidenler);
        Assert.Null(await kaynak.GetirAsync());

        await gidenler.EkleAsync(new GidenMesaj(GidenMesajTuru.MedulaReceteKaydi, Guid.NewGuid(), "{}", Simdi));

        var bekleyen = await kaynak.GetirAsync();
        Assert.Equal((IsOnemi.Yuksek, 1), (bekleyen!.Onem, bekleyen.Adet));
    }

    [Fact]
    public async Task E21_Dunden_Kalan_Acik_Kasa_Hatirlatilir_Bugunku_Hatirlatilmaz()
    {
        var saat = new AyarlanabilirSaat(Simdi);
        var oturum = KimlikYardimcisi.OturumAc(Rol.Eczaci);
        var kasa = new KasaServisi(new SahteKasaRepository(), new OturumYetkiDenetleyicisi(oturum), oturum, saat, new SahteDenetimKaydedici());
        var kaynak = new KapanmamisKasaIsi(kasa, saat);
        Assert.Null(await kaynak.GetirAsync());

        await kasa.KasaAcAsync(100m);
        Assert.Null(await kaynak.GetirAsync());

        saat.Ilerlet(TimeSpan.FromDays(1));
        Assert.Equal("Perşembe, 24 Aralık 2026 kasası kapatılmadı", (await kaynak.GetirAsync())!.Baslik);
    }
}
