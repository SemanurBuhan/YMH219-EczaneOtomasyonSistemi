using Liganta.Core.Arayuzler;
using Liganta.Core.Kimlik;

namespace Liganta.UI.Ekranlar.Ayarlar;

public sealed class ParolaSunucusu
{
    private readonly IParolaGorunumu _gorunum;
    private readonly Func<IParolaGorunumu, CancellationToken, Task<KullaniciIslemSonucu>> _islem;

    private ParolaSunucusu(IParolaGorunumu gorunum, Func<IParolaGorunumu, CancellationToken, Task<KullaniciIslemSonucu>> islem)
    {
        _gorunum = gorunum ?? throw new ArgumentNullException(nameof(gorunum));
        _islem = islem;
    }

    public static ParolaSunucusu KendiParolasiniDegistir(IParolaGorunumu gorunum, IHesapServisi servis)
    {
        ArgumentNullException.ThrowIfNull(servis);
        return new ParolaSunucusu(gorunum, (g, iptal) => servis.ParolaDegistirAsync(g.EskiParola, g.YeniParola, g.YeniParolaTekrar, iptal));
    }

    public static ParolaSunucusu BaskasininParolasiniSifirla(IParolaGorunumu gorunum, IKullaniciYonetimServisi servis, Guid kullaniciId)
    {
        ArgumentNullException.ThrowIfNull(servis);
        return new ParolaSunucusu(gorunum, (g, iptal) => servis.ParolaSifirlaAsync(kullaniciId, g.YeniParola, g.YeniParolaTekrar, iptal));
    }

    public async Task<bool> KaydetAsync(CancellationToken iptal)
    {
        _gorunum.HatalariTemizle();
        _gorunum.MesgulGoster(true);
        try
        {
            var sonuc = await _islem(_gorunum, iptal);
            return IslemSonucuGosterici.Isle(_gorunum, sonuc, KullaniciAlanlari.EskiParola, KullaniciAlanlari.Parola, KullaniciAlanlari.ParolaTekrar);
        }
        finally
        {
            _gorunum.MesgulGoster(false);
        }
    }
}
