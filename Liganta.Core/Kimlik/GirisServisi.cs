using Liganta.Core.Arayuzler;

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
    private readonly Lazy<string> _sahteOzet;

    public GirisServisi(IKullaniciRepository kullanicilar, IParolaOzetleyici ozetleyici, OturumYoneticisi oturum, TimeProvider saat)
    {
        ArgumentNullException.ThrowIfNull(kullanicilar);
        ArgumentNullException.ThrowIfNull(ozetleyici);
        ArgumentNullException.ThrowIfNull(oturum);
        ArgumentNullException.ThrowIfNull(saat);
        _kullanicilar = kullanicilar;
        _ozetleyici = ozetleyici;
        _oturum = oturum;
        _saat = saat;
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
            return GirisSonucu.Basarisiz(HataliGirisMesaji);
        }

        var simdi = Simdi;
        kullanici.GirisKaydet(simdi);
        await _kullanicilar.GuncelleAsync(kullanici, iptal);
        await _kullanicilar.KaydetAsync(iptal);

        var bilgi = _oturum.Baslat(kullanici, simdi);
        return GirisSonucu.Basariyla(bilgi);
    }

    public Task CikisYapAsync(CancellationToken iptal = default)
    {
        _oturum.Kapat();
        return Task.CompletedTask;
    }
}
