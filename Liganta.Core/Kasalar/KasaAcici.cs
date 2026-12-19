using Liganta.Core.Arayuzler;
using Liganta.Core.Denetim;
using Liganta.Core.Kalicilik;
using Liganta.Core.Zaman;

namespace Liganta.Core.Kasalar;

internal static class KasaAcici
{
    public const int OtomatikAcmaDenemeSayisi = 3;

    public static async Task<KasaOturumu> AcikYaDaOtomatikAcAsync(IKasaRepository kasalar, IDenetimKaydedici denetim, TimeProvider saat, Guid kullaniciId, CancellationToken iptal)
    {
        for (var deneme = 1; ; deneme++)
        {
            if (await kasalar.AcikOturumGetirAsync(iptal) is { } acik)
            {
                return acik;
            }
            var oturum = new KasaOturumu(0, kullaniciId, TurkiyeSaati.SimdiUtc(saat), otomatikAcildi: true);
            await kasalar.EkleAsync(oturum, iptal);
            try
            {
                await kasalar.KaydetAsync(iptal);
                await denetim.KaydetAsync(DenetimIslemi.KasaAcildi, "Kasa açık değilken ödeme alındı; kasa açılış nakdi ₺0,00 ile kendiliğinden açıldı. Çekmecede para varsa Kasaya para koyma ile girin.", iptal);
                return oturum;
            }
            catch (BenzersizlikHatasi hata) when (deneme >= OtomatikAcmaDenemeSayisi)
            {
                throw new KasaHatasi("Kasa şu an açılamadı; başka bir kasa aynı anda açıyor. Birkaç saniye sonra yeniden deneyin.", hata);
            }
            catch (BenzersizlikHatasi)
            {
            }
        }
    }
}
