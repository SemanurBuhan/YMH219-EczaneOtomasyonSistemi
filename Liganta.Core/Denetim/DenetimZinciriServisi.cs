using Liganta.Core.Arayuzler;
using Liganta.Core.Kimlik;
using Liganta.Core.Zaman;

namespace Liganta.Core.Denetim;

public sealed class DenetimZinciriServisi : IDenetimZinciriServisi
{
    private readonly IDenetimZinciriRepository _kayitlar;
    private readonly IGunlukOzetDefteri _defter;
    private readonly IYetkiDenetleyici _yetki;
    private readonly TimeProvider _saat;
    private readonly ZincirDogrulayici _dogrulayici;

    public DenetimZinciriServisi(IDenetimZinciriRepository kayitlar, IGunlukOzetDefteri defter, IYetkiDenetleyici yetki, TimeProvider saat, IOzetHesaplayici hesaplayici)
    {
        ArgumentNullException.ThrowIfNull(kayitlar);
        ArgumentNullException.ThrowIfNull(defter);
        ArgumentNullException.ThrowIfNull(yetki);
        ArgumentNullException.ThrowIfNull(saat);
        _kayitlar = kayitlar;
        _defter = defter;
        _yetki = yetki;
        _saat = saat;
        _dogrulayici = new ZincirDogrulayici(hesaplayici);
    }

    public async Task<ZincirSonucu> DogrulaAsync(CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.DenetimKaydi);
        var gunlukOzetler = await _defter.OkuAsync(iptal);
        var kayitlar = await _kayitlar.SiraylaGetirAsync(iptal);
        return _dogrulayici.Dogrula(kayitlar, gunlukOzetler);
    }

    public async Task<bool> GunlukOzetiYazAsync(CancellationToken iptal = default)
    {
        if (await _kayitlar.IlkKaydiGetirAsync(iptal) is not { } ilk || await _kayitlar.SonKaydiGetirAsync(iptal) is not { } son)
        {
            return false;
        }
        try
        {
            await _defter.EkleAsync(new GunlukOzet(TurkiyeSaati.Bugun(_saat), son.Sira, son.Ozet, ilk.Ozet), iptal);
            return true;
        }
        catch (Exception hata) when (hata is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
