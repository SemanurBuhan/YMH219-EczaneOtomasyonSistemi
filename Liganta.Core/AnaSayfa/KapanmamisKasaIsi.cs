using Liganta.Core.Arayuzler;
using Liganta.Core.Kimlik;
using Liganta.Core.Zaman;

namespace Liganta.Core.AnaSayfa;

public sealed class KapanmamisKasaIsi : IBekleyenIsKaynagi
{
    private readonly IKasaServisi _kasa;
    private readonly TimeProvider _saat;

    public KapanmamisKasaIsi(IKasaServisi kasa, TimeProvider saat)
    {
        ArgumentNullException.ThrowIfNull(kasa);
        ArgumentNullException.ThrowIfNull(saat);
        _kasa = kasa;
        _saat = saat;
    }

    public Yetki GerekliYetki => Yetki.KasaRaporlari;

    public async Task<IlgilenilecekIs?> GetirAsync(CancellationToken iptal = default)
    {
        var acik = await _kasa.AcikKasaGetirAsync(iptal);
        return acik is null || acik.AcilisGunu >= TurkiyeSaati.Bugun(_saat) ? null : new IlgilenilecekIs(
            IlgilenilecekIsTuru.KapanmamisKasa,
            IsOnemi.Yuksek,
            1,
            $"{GunSelami.TarihMetni(TurkiyeSaati.Yerel(acik.AcilisZamani))} kasası kapatılmadı",
            "Çekmecedeki parayı sayıp gün sonu yapın; yoksa bugünün satışları eski güne yazılır.",
            "Kasayı aç");
    }
}
