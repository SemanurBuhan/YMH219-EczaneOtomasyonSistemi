using System.Globalization;
using Liganta.Core.Arayuzler;
using Liganta.Core.Zaman;

namespace Liganta.Core.Kimlik;

public sealed class GirisEkraniServisi : IGirisEkraniServisi
{
    private static readonly StringComparer AdKarsilastirici = StringComparer.Create(CultureInfo.GetCultureInfo("tr-TR"), ignoreCase: true);

    private readonly IKullaniciRepository _kullanicilar;
    private readonly IEczaneBilgisiRepository _eczane;
    private readonly TimeProvider _saat;

    public GirisEkraniServisi(IKullaniciRepository kullanicilar, IEczaneBilgisiRepository eczane, TimeProvider saat)
    {
        ArgumentNullException.ThrowIfNull(kullanicilar);
        ArgumentNullException.ThrowIfNull(eczane);
        ArgumentNullException.ThrowIfNull(saat);
        _kullanicilar = kullanicilar;
        _eczane = eczane;
        _saat = saat;
    }

    public async Task<GirisEkraniBilgisi> BilgiGetirAsync(CancellationToken iptal = default)
    {
        var tumu = await _kullanicilar.ListeleAsync(false, iptal);
        var eczane = await _eczane.GetirAsync(iptal);
        return new GirisEkraniBilgisi(eczane, Kutucuklar(tumu), tumu.Count == 0);
    }

    public async Task<IReadOnlyList<GirisKutucugu>> KutucuklariGetirAsync(CancellationToken iptal = default) =>
        Kutucuklar(await _kullanicilar.ListeleAsync(true, iptal));

    private List<GirisKutucugu> Kutucuklar(IEnumerable<Kullanici> kullanicilar)
    {
        var simdi = TurkiyeSaati.SimdiUtc(_saat);
        return kullanicilar
            .Where(k => k.Aktif)
            .OrderBy(k => k.Rol)
            .ThenBy(k => k.AdSoyad, AdKarsilastirici)
            .Select(k => GirisKutucugu.Olustur(k, simdi))
            .ToList();
    }
}
