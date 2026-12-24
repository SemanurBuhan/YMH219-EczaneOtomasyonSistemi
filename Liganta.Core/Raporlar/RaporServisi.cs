using Liganta.Core.Arayuzler;
using Liganta.Core.Kimlik;
using Liganta.Core.Zaman;

namespace Liganta.Core.Raporlar;

public sealed class RaporServisi : IRaporServisi
{
    public static readonly IReadOnlyList<int> GunSecenekleri = [1, 7, 30, 90];

    public const int EnFazlaUrun = 50;

    private readonly IRaporRepository _depo;
    private readonly IYetkiDenetleyici _yetki;
    private readonly TimeProvider _saat;

    public RaporServisi(IRaporRepository depo, IYetkiDenetleyici yetki, TimeProvider saat)
    {
        ArgumentNullException.ThrowIfNull(depo);
        ArgumentNullException.ThrowIfNull(yetki);
        ArgumentNullException.ThrowIfNull(saat);
        _depo = depo;
        _yetki = yetki;
        _saat = saat;
    }

    public async Task<IReadOnlyList<GunlukSatisOzeti>> GunlukSatislariGetirAsync(int gunSayisi, CancellationToken iptal = default)
    {
        var (ilkGun, sonGun) = Aralik(gunSayisi);
        var satislar = await _depo.TamamlananSatislariGetirAsync(TurkiyeSaati.GunBaslangiciUtc(ilkGun), TurkiyeSaati.GunBaslangiciUtc(sonGun.AddDays(1)), iptal);
        var gunler = satislar.ToLookup(s => TurkiyeSaati.Gun(s.Tarih));
        return Enumerable.Range(0, gunSayisi)
            .Select(i => sonGun.AddDays(-i))
            .Select(gun => GunlukSatisOzeti.Olustur(gun, gunler[gun].ToList()))
            .ToList();
    }

    public Task<IReadOnlyList<CokSatanUrun>> EnCokSatanlariGetirAsync(int gunSayisi, CancellationToken iptal = default)
    {
        var (ilkGun, sonGun) = Aralik(gunSayisi);
        return _depo.EnCokSatanlariGetirAsync(TurkiyeSaati.GunBaslangiciUtc(ilkGun), TurkiyeSaati.GunBaslangiciUtc(sonGun.AddDays(1)), EnFazlaUrun, iptal);
    }

    private (DateOnly IlkGun, DateOnly SonGun) Aralik(int gunSayisi)
    {
        _yetki.Gerektir(Yetki.Raporlar);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(gunSayisi);
        var bugun = TurkiyeSaati.Bugun(_saat);
        return (bugun.AddDays(1 - gunSayisi), bugun);
    }
}
