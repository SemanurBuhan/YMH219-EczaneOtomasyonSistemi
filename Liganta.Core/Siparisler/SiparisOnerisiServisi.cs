using Liganta.Core.Arayuzler;
using Liganta.Core.Kimlik;
using Liganta.Core.Metin;
using Liganta.Core.Zaman;

namespace Liganta.Core.Siparisler;

public sealed class SiparisOnerisiServisi : ISiparisOnerisiServisi
{
    public static readonly IReadOnlyList<int> HedefGunler = [7, 15, 30, 45];

    public const int VarsayilanHedefGun = 15;

    private readonly IStokHiziRepository _hizlar;
    private readonly IYetkiDenetleyici _yetki;
    private readonly TimeProvider _saat;

    public SiparisOnerisiServisi(IStokHiziRepository hizlar, IYetkiDenetleyici yetki, TimeProvider saat)
    {
        ArgumentNullException.ThrowIfNull(hizlar);
        ArgumentNullException.ThrowIfNull(yetki);
        ArgumentNullException.ThrowIfNull(saat);
        _hizlar = hizlar;
        _yetki = yetki;
        _saat = saat;
    }

    public async Task<IReadOnlyList<SiparisOnerisi>> OnerileriGetirAsync(int hedefGun, bool yalnizcaGerekenler = true, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.SiparisOnerisi);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(hedefGun);
        var bugun = TurkiyeSaati.Bugun(_saat);
        var bitis = TurkiyeSaati.GunBaslangiciUtc(bugun);
        var baslangic = TurkiyeSaati.GunBaslangiciUtc(bugun.AddDays(-SiparisOnerisi.OrtalamaGunu));
        var hizlar = await _hizlar.HizlariGetirAsync(baslangic, bitis, bugun, iptal);
        return hizlar
            .Select(h => new SiparisOnerisi(h, hedefGun))
            .Where(o => !yalnizcaGerekenler || o.SiparisGerekliMi)
            .OrderBy(o => o.KacGunYeter ?? int.MaxValue)
            .ThenByDescending(o => o.GunlukOrtalama)
            .ThenBy(o => o.Hiz.UrunAdi, TurkceArama.Siralayici)
            .ToList();
    }
}
