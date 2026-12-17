using Liganta.Core.Arayuzler;
using Liganta.Core.Denetim;

namespace Liganta.Core.Kimlik;

public sealed class GirisServisi : IGirisServisi
{
    public const string HataliGirisMesaji = "Kullanıcı adı ya da parola hatalı.";

    public const string BosAlanMesaji = "Kullanıcı adını ve parolayı yazın.";

    private const string SahteParola = "liganta-sahte-parola-0";

    private readonly IKullaniciRepository _kullanicilar;
    private readonly IParolaOzetleyici _ozetleyici;
    private readonly OturumYoneticisi _oturum;
    private readonly TimeProvider _saat;
    private readonly IDenetimKaydedici _denetim;
    private readonly Lazy<string> _sahteOzet;

    public GirisServisi(IKullaniciRepository kullanicilar, IParolaOzetleyici ozetleyici, OturumYoneticisi oturum, TimeProvider saat)
        : this(kullanicilar, ozetleyici, oturum, saat, KaydetmeyenDenetimKaydedici.Ornek)
    {
    }

    public GirisServisi(IKullaniciRepository kullanicilar, IParolaOzetleyici ozetleyici, OturumYoneticisi oturum, TimeProvider saat, IDenetimKaydedici denetim)
    {
        ArgumentNullException.ThrowIfNull(kullanicilar);
        ArgumentNullException.ThrowIfNull(ozetleyici);
        ArgumentNullException.ThrowIfNull(oturum);
        ArgumentNullException.ThrowIfNull(saat);
        ArgumentNullException.ThrowIfNull(denetim);
        _kullanicilar = kullanicilar;
        _ozetleyici = ozetleyici;
        _oturum = oturum;
        _saat = saat;
        _denetim = denetim;
        _sahteOzet = new Lazy<string>(() => _ozetleyici.Ozetle(SahteParola));
    }

    private DateTime Simdi => _saat.GetLocalNow().DateTime;

    public async Task<GirisSonucu> GirisYapAsync(string kullaniciAdi, string parola, CancellationToken iptal = default)
    {
        var ad = Kullanici.KullaniciAdiNormallestir(kullaniciAdi);
        if (ad.Length == 0 || string.IsNullOrEmpty(parola))
        {
            return GirisSonucu.Basarisiz(BosAlanMesaji);
        }

        var kullanici = await _kullanicilar.KullaniciAdiylaBulAsync(ad, iptal);
        var saklananOzet = kullanici?.ParolaOzeti;
        var parolaDogru = await Task.Run(() => _ozetleyici.Dogrula(parola, saklananOzet ?? _sahteOzet.Value), iptal);

        if (kullanici is null || !kullanici.Aktif || !parolaDogru)
        {
            var neden = kullanici is null
                ? "Bu adla kayıtlı kullanıcı yok."
                : !kullanici.Aktif ? "Pasif kullanıcı giriş denedi." : "Parola hatalı.";
            await _denetim.KullaniciAdinaKaydetAsync(DenetimIslemi.GirisBasarisiz, kullanici?.Id, ad, neden, iptal);
            return GirisSonucu.Basarisiz(HataliGirisMesaji);
        }

        var simdi = Simdi;
        kullanici.GirisKaydet(simdi);
        await _kullanicilar.GuncelleAsync(kullanici, iptal);
        await _kullanicilar.KaydetAsync(iptal);

        var bilgi = _oturum.Baslat(kullanici, simdi);
        await _denetim.KullaniciAdinaKaydetAsync(DenetimIslemi.GirisBasarili, bilgi.KullaniciId, bilgi.KullaniciAdi, null, iptal);
        return GirisSonucu.Basariyla(bilgi);
    }

    public async Task CikisYapAsync(CancellationToken iptal = default)
    {
        var onceki = _oturum.Kapat();
        if (onceki is not null)
        {
            await _denetim.KullaniciAdinaKaydetAsync(DenetimIslemi.Cikis, onceki.KullaniciId, onceki.KullaniciAdi, null, iptal);
        }
    }
}
