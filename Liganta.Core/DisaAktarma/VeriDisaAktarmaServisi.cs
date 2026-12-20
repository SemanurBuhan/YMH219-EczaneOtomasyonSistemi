using Liganta.Core.Arayuzler;
using Liganta.Core.Denetim;
using Liganta.Core.Kimlik;

namespace Liganta.Core.DisaAktarma;

public sealed class VeriDisaAktarmaServisi : IVeriDisaAktarmaServisi
{
    private readonly ITumVeriYazici _yazici;
    private readonly IYetkiDenetleyici _yetki;
    private readonly IDenetimKaydedici _denetim;

    public VeriDisaAktarmaServisi(ITumVeriYazici yazici, IYetkiDenetleyici yetki, IDenetimKaydedici denetim)
    {
        ArgumentNullException.ThrowIfNull(yazici);
        ArgumentNullException.ThrowIfNull(yetki);
        ArgumentNullException.ThrowIfNull(denetim);
        _yazici = yazici;
        _yetki = yetki;
        _denetim = denetim;
    }

    public async Task<VeriDisaAktarimOzeti> TumVeriyiAktarAsync(Stream hedef, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.DisaAktarma);
        ArgumentNullException.ThrowIfNull(hedef);
        var ozet = await _yazici.ZipYazAsync(hedef, iptal);
        await _denetim.KaydetAsync(DenetimIslemi.TumVeriDisaAktarildi, $"Tüm veri dışa aktarıldı: {ozet.TabloSayisi} tablo, {ozet.SatirSayisi} satır.", iptal);
        return ozet;
    }
}
