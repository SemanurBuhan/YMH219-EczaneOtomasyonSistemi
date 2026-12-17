using System.Globalization;
using Liganta.Core.Arayuzler;
using Liganta.Core.Stok;
using Liganta.Core.Stok.Hatalar;
using Liganta.Core.Urunler;

namespace Liganta.Core.Sayim;

public sealed class StokSayimServisi : IStokSayimServisi
{
    public const string HareketAciklamasi = "Stok sayımı farkı";

    private static readonly StringComparer AdKarsilastirici = StringComparer.Create(CultureInfo.GetCultureInfo("tr-TR"), ignoreCase: true);

    private readonly IUrunRepository _urunler;
    private readonly IStokRepository _stok;
    private readonly TimeProvider _saat;

    public StokSayimServisi(IUrunRepository urunler, IStokRepository stok, TimeProvider saat)
    {
        ArgumentNullException.ThrowIfNull(urunler);
        ArgumentNullException.ThrowIfNull(stok);
        ArgumentNullException.ThrowIfNull(saat);
        _urunler = urunler;
        _stok = stok;
        _saat = saat;
    }

    private DateTime Simdi => _saat.GetLocalNow().DateTime;

    public async Task<StokSayimi> SayimBaslatAsync(IEnumerable<Guid>? urunIdler = null, CancellationToken iptal = default)
    {
        var urunler = await SayilacakUrunleriGetirAsync(urunIdler, iptal);
        var sayim = new StokSayimi(Simdi, SayanKullaniciAdi());

        foreach (var urun in urunler.OrderBy(u => u.Ad, AdKarsilastirici))
        {
            var partiler = await _stok.UrununPartileriniGetirAsync(urun.Id, true, iptal);
            foreach (var parti in partiler.Where(p => p.Miktar > 0).OrderBy(p => p.SonKullanmaTarihi).ThenBy(p => p.PartiNo, StringComparer.Ordinal))
            {
                sayim.SatirEkle(urun.Ad, urun.Barkod.Deger, parti);
            }
        }

        return sayim;
    }

    public async Task<SayimUygulamaSonucu> SayimiUygulaAsync(StokSayimi sayim, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(sayim);
        if (sayim.Uygulandi)
        {
            throw new InvalidOperationException("Bu sayım zaten uygulandı; aynı sayım ikinci kez uygulanamaz. Yeni bir sayım başlatın.");
        }

        var duzeltmeler = new List<(SayimSatiri Satir, StokPartisi Parti)>();
        foreach (var satir in sayim.Satirlar.Where(s => s.FarkVarMi))
        {
            var parti = await _stok.PartiGetirAsync(satir.StokPartisiId, iptal)
                ?? throw new InvalidOperationException($"{satir.UrunAdi} ürününün {satir.PartiNo} partisi bulunamadı. Sayımı yeniden başlatın.");
            if (parti.Miktar + satir.Fark < 0)
            {
                throw new YetersizStokHatasi(-satir.Fark, parti.Miktar, $"{satir.UrunAdi} ({satir.PartiNo} partisi)");
            }
            duzeltmeler.Add((satir, parti));
        }

        var simdi = Simdi;
        var toplamFazla = 0;
        var toplamEksik = 0;
        var tutarFarki = 0m;

        foreach (var (satir, parti) in duzeltmeler)
        {
            var fark = satir.Fark;
            if (fark > 0)
            {
                parti.Ekle(fark);
                toplamFazla += fark;
            }
            else
            {
                parti.Dus(-fark);
                toplamEksik += -fark;
            }
            tutarFarki += fark * parti.AlisFiyati;

            await _stok.PartiGuncelleAsync(parti, iptal);
            await _stok.HareketEkleAsync(new StokHareketi(parti.UrunId, parti.Id, StokHareketTuru.SayimFarki, fark, simdi, HareketAciklamasi), iptal);
        }

        if (duzeltmeler.Count > 0)
        {
            await _stok.KaydetAsync(iptal);
        }

        sayim.UygulandiOlarakIsaretle(simdi);

        return new SayimUygulamaSonucu(duzeltmeler.Count, toplamFazla, toplamEksik, tutarFarki, sayim.SayilmayanSatirSayisi);
    }

    private string? SayanKullaniciAdi() => null;

    private async Task<IReadOnlyList<Urun>> SayilacakUrunleriGetirAsync(IEnumerable<Guid>? urunIdler, CancellationToken iptal)
    {
        if (urunIdler is null)
        {
            return await _urunler.ListeleAsync(true, iptal);
        }

        var urunler = new List<Urun>();
        foreach (var urunId in urunIdler.Distinct())
        {
            var urun = await _urunler.GetirAsync(urunId, iptal)
                ?? throw new UrunBulunamadiHatasi(urunId);
            urunler.Add(urun);
        }
        return urunler;
    }
}
