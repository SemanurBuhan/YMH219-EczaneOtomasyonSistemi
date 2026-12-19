using Liganta.Core.Arayuzler;
using Liganta.Core.Denetim;
using Liganta.Core.Isler;
using Liganta.Core.Zaman;

namespace Liganta.Core.Kimlik;

public sealed class GirisServisi : IGirisServisi
{
    public const string HataliGirisMesaji = GirisMesajlari.KullaniciBulunamadi + " " + GirisMesajlari.EczacidanSifirlama;

    public const string BosAlanMesaji = GirisMesajlari.BosAlan;

    private const string SahteParola = "liganta-sahte-parola-0";

    private readonly IKullaniciRepository _kullanicilar;
    private readonly IParolaOzetleyici _ozetleyici;
    private readonly OturumYoneticisi _oturum;
    private readonly TimeProvider _saat;
    private readonly IDenetimKaydedici _denetim;
    private readonly Lazy<string> _sahteOzet;
    private readonly ISiraliIslem _sira;

    public GirisServisi(IKullaniciRepository kullanicilar, IParolaOzetleyici ozetleyici, OturumYoneticisi oturum, TimeProvider saat)
        : this(kullanicilar, ozetleyici, oturum, saat, KaydetmeyenDenetimKaydedici.Ornek)
    {
    }

    public GirisServisi(IKullaniciRepository kullanicilar, IParolaOzetleyici ozetleyici, OturumYoneticisi oturum, TimeProvider saat, IDenetimKaydedici denetim)
        : this(kullanicilar, ozetleyici, oturum, saat, denetim, DogrudanSiraliIslem.Ornek)
    {
    }

    public GirisServisi(IKullaniciRepository kullanicilar, IParolaOzetleyici ozetleyici, OturumYoneticisi oturum, TimeProvider saat, IDenetimKaydedici denetim, ISiraliIslem sira)
    {
        ArgumentNullException.ThrowIfNull(sira);
        _sira = sira;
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

    private DateTime Simdi => TurkiyeSaati.SimdiUtc(_saat);

    public async Task<GirisSonucu> GirisYapAsync(string kullaniciAdi, string parola, CancellationToken iptal = default)
    {
        var ad = Kullanici.KullaniciAdiNormallestir(kullaniciAdi);
        if (ad.Length == 0 || string.IsNullOrEmpty(parola))
        {
            return GirisSonucu.Basarisiz(GirisHataTuru.BosAlan, BosAlanMesaji);
        }

        return await _sira.OturumsuzSiraylaAsync([SiraAnahtarlari.Giris(ad)], t => GirisiDenetleAsync(ad, parola, t), iptal);
    }

    private async Task<GirisSonucu> GirisiDenetleAsync(string ad, string parola, CancellationToken iptal)
    {
        var kullanici = await _kullanicilar.KullaniciAdiylaBulAsync(ad, iptal);
        var simdi = Simdi;

        if (kullanici is not null && kullanici.Aktif && kullanici.KilitliMi(simdi))
        {
            await _denetim.KullaniciAdinaKaydetAsync(DenetimIslemi.GirisBasarisiz, kullanici.Id, ad, "Kilitli hesaba giriş denendi.", iptal);
            return KilitliSonucu(kullanici, simdi, yeniKilitlendi: false);
        }

        var saklananOzet = kullanici?.ParolaOzeti;
        var parolaDogru = await Task.Run(() => _ozetleyici.Dogrula(parola, saklananOzet ?? _sahteOzet.Value), iptal);

        if (kullanici is null)
        {
            await _denetim.KullaniciAdinaKaydetAsync(DenetimIslemi.GirisBasarisiz, null, ad, "Bu adla kayıtlı kullanıcı yok.", iptal);
            return GirisSonucu.Basarisiz(GirisHataTuru.KullaniciBulunamadi, HataliGirisMesaji);
        }

        if (!kullanici.Aktif)
        {
            await _denetim.KullaniciAdinaKaydetAsync(DenetimIslemi.GirisBasarisiz, kullanici.Id, ad, "Pasif kullanıcı giriş denedi.", iptal);
            return parolaDogru
                ? GirisSonucu.Basarisiz(GirisHataTuru.HesapPasif, GirisMesajlari.HesapPasif)
                : GirisSonucu.Basarisiz(GirisHataTuru.KullaniciBulunamadi, HataliGirisMesaji);
        }

        if (!parolaDogru)
        {
            var kilitlendi = kullanici.HataliGirisKaydet(simdi);
            await _kullanicilar.GuncelleAsync(kullanici, iptal);
            await _kullanicilar.KaydetAsync(iptal);
            await _denetim.KullaniciAdinaKaydetAsync(DenetimIslemi.GirisBasarisiz, kullanici.Id, ad, "Parola hatalı.", iptal);
            if (kilitlendi)
            {
                await _denetim.KullaniciAdinaKaydetAsync(
                    DenetimIslemi.HesapKilitlendi,
                    kullanici.Id,
                    ad,
                    $"Art arda {Kullanici.EnFazlaHataliGiris} yanlış parola; {TurkiyeSaati.Yerel(kullanici.KilitBitisZamani):HH:mm} saatine kadar kilitli.",
                    iptal);
                return KilitliSonucu(kullanici, simdi, yeniKilitlendi: true);
            }
            var kalanHak = kullanici.KalanDenemeHakki(simdi);
            return GirisSonucu.Basarisiz(GirisHataTuru.ParolaYanlis, GirisMesajlari.ParolaYanlisMesaji(kullanici.Rol, kalanHak), kalanHak);
        }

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

    public const string PasifOturumAciklamasi = "Hesap pasifken işlem denendi; işlem yapılmadı, oturum kapatılıp giriş ekranına dönüldü.";

    public async Task PasifOturumuKapatAsync(CancellationToken iptal = default)
    {
        var onceki = _oturum.Kapat();
        if (onceki is not null)
        {
            await _denetim.KullaniciAdinaKaydetAsync(DenetimIslemi.PasifHesapIslemDenedi, onceki.KullaniciId, onceki.KullaniciAdi, PasifOturumAciklamasi, iptal);
        }
    }

    private static GirisSonucu KilitliSonucu(Kullanici kullanici, DateTime simdi, bool yeniKilitlendi)
    {
        var dakika = GirisMesajlari.DakikayaYuvarla(kullanici.KalanKilitSuresi(simdi));
        return GirisSonucu.Basarisiz(
            GirisHataTuru.HesapKilitli,
            GirisMesajlari.KilitliMesaji(kullanici.Rol, dakika, yeniKilitlendi),
            0,
            kullanici.KilitBitisZamani,
            dakika);
    }
}
