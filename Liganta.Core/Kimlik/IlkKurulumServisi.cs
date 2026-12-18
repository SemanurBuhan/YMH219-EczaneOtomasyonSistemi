using Liganta.Core.Arayuzler;
using Liganta.Core.Denetim;
using Liganta.Core.Dogrulama;
using Liganta.Core.Eczane;
using Liganta.Core.Isler;
using Liganta.Core.Zaman;

namespace Liganta.Core.Kimlik;

public sealed class IlkKurulumServisi : IIlkKurulumServisi
{
    public const string KurulumYapilmisMesaji = "Kurulum daha önce yapılmış. Yeni kullanıcı eklemek için eczacı hesabıyla girip Ayarlar > Kullanıcılar ve yetkiler bölümünü kullanın.";

    private readonly IKullaniciRepository _kullanicilar;
    private readonly IEczaneBilgisiRepository _eczane;
    private readonly IParolaOzetleyici _ozetleyici;
    private readonly OturumYoneticisi _oturum;
    private readonly TimeProvider _saat;
    private readonly IDenetimKaydedici _denetim;
    private readonly ISiraliIslem _sira;

    public IlkKurulumServisi(
        IKullaniciRepository kullanicilar,
        IEczaneBilgisiRepository eczane,
        IParolaOzetleyici ozetleyici,
        OturumYoneticisi oturum,
        TimeProvider saat,
        IDenetimKaydedici denetim)
        : this(kullanicilar, eczane, ozetleyici, oturum, saat, denetim, DogrudanSiraliIslem.Ornek)
    {
    }

    public IlkKurulumServisi(
        IKullaniciRepository kullanicilar,
        IEczaneBilgisiRepository eczane,
        IParolaOzetleyici ozetleyici,
        OturumYoneticisi oturum,
        TimeProvider saat,
        IDenetimKaydedici denetim,
        ISiraliIslem sira)
    {
        ArgumentNullException.ThrowIfNull(sira);
        _sira = sira;
        ArgumentNullException.ThrowIfNull(kullanicilar);
        ArgumentNullException.ThrowIfNull(eczane);
        ArgumentNullException.ThrowIfNull(ozetleyici);
        ArgumentNullException.ThrowIfNull(oturum);
        ArgumentNullException.ThrowIfNull(saat);
        ArgumentNullException.ThrowIfNull(denetim);
        _kullanicilar = kullanicilar;
        _eczane = eczane;
        _ozetleyici = ozetleyici;
        _oturum = oturum;
        _saat = saat;
        _denetim = denetim;
    }

    private DateTime Simdi => TurkiyeSaati.SimdiUtc(_saat);

    public async Task<bool> KurulumGerekliMiAsync(CancellationToken iptal = default) =>
        (await _kullanicilar.ListeleAsync(false, iptal)).Count == 0;

    public async Task<IlkKurulumSonucu> KurAsync(IlkKurulumBilgisi bilgi, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(bilgi);
        return await _sira.OturumsuzSiraylaAsync([SiraAnahtarlari.KullaniciYonetimi], t => KurIcAsync(bilgi, t), iptal);
    }

    private async Task<IlkKurulumSonucu> KurIcAsync(IlkKurulumBilgisi bilgi, CancellationToken iptal)
    {
        if (!await KurulumGerekliMiAsync(iptal))
        {
            return IlkKurulumSonucu.Reddedildi(KurulumYapilmisMesaji);
        }

        var hatalar = new DogrulamaSonucu();
        hatalar.Ekle(EczaneBilgisi.Dogrula(bilgi.EczaneAdi, bilgi.Il, bilgi.Ilce));
        hatalar.Ekle(KullaniciAlanlari.YeniHesapDogrula(bilgi.AdSoyad, bilgi.KullaniciAdi, bilgi.Parola, bilgi.ParolaTekrar));
        if (!hatalar.GecerliMi)
        {
            return IlkKurulumSonucu.Gecersiz(hatalar);
        }

        var parolaOzeti = await Task.Run(() => _ozetleyici.Ozetle(bilgi.Parola), iptal);
        var simdi = Simdi;

        var eczane = await _eczane.GetirAsync(iptal);
        if (eczane is null)
        {
            eczane = new EczaneBilgisi(bilgi.EczaneAdi, bilgi.Il, bilgi.Ilce, simdi);
            await _eczane.EkleAsync(eczane, iptal);
        }
        else
        {
            eczane.Guncelle(bilgi.EczaneAdi, bilgi.Il, bilgi.Ilce);
            await _eczane.GuncelleAsync(eczane, iptal);
        }

        var eczaci = new Kullanici(bilgi.KullaniciAdi, bilgi.AdSoyad, Rol.Eczaci, parolaOzeti, simdi);
        eczaci.GirisKaydet(simdi);
        await _kullanicilar.EkleAsync(eczaci, iptal);
        await _eczane.KaydetAsync(iptal);
        await _kullanicilar.KaydetAsync(iptal);

        var oturum = _oturum.Baslat(eczaci, simdi);
        await _denetim.KullaniciAdinaKaydetAsync(
            DenetimIslemi.IlkKurulumYapildi,
            oturum.KullaniciId,
            oturum.KullaniciAdi,
            $"{eczane.Ad} ({eczane.KonumMetni}) kuruldu, eczacı hesabı açıldı.",
            iptal);

        return IlkKurulumSonucu.Basariyla(
            oturum,
            $"{eczane.Ad} kuruldu. {eczaci.AdSoyad} eczacı olarak giriş yaptı. Çalışanları Ayarlar > Kullanıcılar ve yetkiler bölümünden ekleyebilirsiniz.");
    }
}
