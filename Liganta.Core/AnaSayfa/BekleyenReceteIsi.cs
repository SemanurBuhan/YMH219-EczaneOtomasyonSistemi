using Liganta.Core.Arayuzler;
using Liganta.Core.Kimlik;

namespace Liganta.Core.AnaSayfa;

public sealed class BekleyenReceteIsi : IBekleyenIsKaynagi
{
    private readonly IGidenKutusuRepository _gidenler;

    public BekleyenReceteIsi(IGidenKutusuRepository gidenler)
    {
        ArgumentNullException.ThrowIfNull(gidenler);
        _gidenler = gidenler;
    }

    public Yetki GerekliYetki => Yetki.ReceteKarsilama;

    public async Task<IlgilenilecekIs?> GetirAsync(CancellationToken iptal = default)
    {
        var sayi = await _gidenler.BekleyenSayisiAsync(iptal);
        return sayi == 0 ? null : new IlgilenilecekIs(
            IlgilenilecekIsTuru.BekleyenRecete,
            IsOnemi.Yuksek,
            sayi,
            $"{sayi} reçete MEDULA'ya gönderilmeyi bekliyor",
            "Bağlantı dönünce sırayla kendiliğinden gider. Beklemeden denemek için Şimdi gönder'e basın.",
            "Reçete ekranını aç");
    }
}
