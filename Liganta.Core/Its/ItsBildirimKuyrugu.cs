using Liganta.Core.Arayuzler;
using Liganta.Core.Stok;
using Liganta.Core.Zaman;

namespace Liganta.Core.Its;

public sealed class ItsBildirimKuyrugu : IItsBildirimKuyrugu
{
    public const int TurBasinaEnFazla = 50;

    private readonly IItsRepository _depo;
    private readonly IItsServisi _its;
    private readonly TimeProvider _saat;

    public ItsBildirimKuyrugu(IItsRepository depo, IItsServisi its, TimeProvider saat)
    {
        ArgumentNullException.ThrowIfNull(depo);
        ArgumentNullException.ThrowIfNull(its);
        ArgumentNullException.ThrowIfNull(saat);
        _depo = depo;
        _its = its;
        _saat = saat;
    }

    public Task EkleAsync(KarekodKutu kutu, ItsBildirimTuru tur, CancellationToken iptal = default) =>
        _depo.BildirimEkleAsync(new ItsBildirimi(kutu, tur, TurkiyeSaati.SimdiUtc(_saat)), iptal);

    public async Task<ItsGonderimSonucu> BekleyenleriGonderAsync(CancellationToken iptal = default)
    {
        var gonderilen = 0;
        var reddedilen = 0;
        foreach (var bildirim in await _depo.BekleyenBildirimleriGetirAsync(TurBasinaEnFazla, iptal))
        {
            try
            {
                var yanit = await _its.BildirAsync(bildirim.Istek, iptal);
                if (yanit.KabulEdildi)
                {
                    bildirim.Gonderildi(TurkiyeSaati.SimdiUtc(_saat));
                    gonderilen++;
                }
                else
                {
                    bildirim.Reddedildi(yanit.Mesaj, TurkiyeSaati.SimdiUtc(_saat));
                    reddedilen++;
                }
                await _depo.KaydetAsync(iptal);
            }
            catch (ItsBaglantiHatasi hata)
            {
                bildirim.DenemeBasarisiz(hata.Message, TurkiyeSaati.SimdiUtc(_saat));
                await _depo.KaydetAsync(iptal);
                return new ItsGonderimSonucu(gonderilen, reddedilen, hata.Message);
            }
        }
        return new ItsGonderimSonucu(gonderilen, reddedilen, null);
    }
}
