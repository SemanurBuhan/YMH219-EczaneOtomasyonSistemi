using System.Globalization;
using Liganta.Core.Arayuzler;
using Liganta.Core.Denetim;
using Liganta.Core.Isler;
using Liganta.Core.Zaman;

namespace Liganta.Core.Kimlik;

public sealed class KullaniciYonetimServisi : IKullaniciYonetimServisi
{
    public const string BulunamadiMesaji = "Kullanıcı bulunamadı. Başka bir ekranda silinmiş olabilir; listeyi yenileyip tekrar deneyin.";

    private static readonly StringComparer AdKarsilastirici = StringComparer.Create(CultureInfo.GetCultureInfo("tr-TR"), ignoreCase: true);

    private readonly IKullaniciRepository _kullanicilar;
    private readonly IKullaniciYonetimRepository _yonetim;
    private readonly IParolaOzetleyici _ozetleyici;
    private readonly IYetkiDenetleyici _yetki;
    private readonly IOturum _oturum;
    private readonly TimeProvider _saat;
    private readonly IDenetimKaydedici _denetim;
    private readonly ISiraliIslem _sira;

    public KullaniciYonetimServisi(
        IKullaniciRepository kullanicilar,
        IKullaniciYonetimRepository yonetim,
        IParolaOzetleyici ozetleyici,
        IYetkiDenetleyici yetki,
        IOturum oturum,
        TimeProvider saat,
        IDenetimKaydedici denetim)
        : this(kullanicilar, yonetim, ozetleyici, yetki, oturum, saat, denetim, DogrudanSiraliIslem.Ornek)
    {
    }

    public KullaniciYonetimServisi(
        IKullaniciRepository kullanicilar,
        IKullaniciYonetimRepository yonetim,
        IParolaOzetleyici ozetleyici,
        IYetkiDenetleyici yetki,
        IOturum oturum,
        TimeProvider saat,
        IDenetimKaydedici denetim,
        ISiraliIslem sira)
    {
        ArgumentNullException.ThrowIfNull(sira);
        _sira = sira;
        ArgumentNullException.ThrowIfNull(kullanicilar);
        ArgumentNullException.ThrowIfNull(yonetim);
        ArgumentNullException.ThrowIfNull(ozetleyici);
        ArgumentNullException.ThrowIfNull(yetki);
        ArgumentNullException.ThrowIfNull(oturum);
        ArgumentNullException.ThrowIfNull(saat);
        ArgumentNullException.ThrowIfNull(denetim);
        _kullanicilar = kullanicilar;
        _yonetim = yonetim;
        _ozetleyici = ozetleyici;
        _yetki = yetki;
        _oturum = oturum;
        _saat = saat;
        _denetim = denetim;
    }

    private DateTime Simdi => TurkiyeSaati.SimdiUtc(_saat);

    public async Task<IReadOnlyList<KullaniciListeSatiri>> ListeleAsync(bool pasifleriGoster = true, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.KullaniciYonetimi);
        var kullanicilar = await _kullanicilar.ListeleAsync(!pasifleriGoster, iptal);
        var oturumId = _oturum.KullaniciId;
        return kullanicilar
            .OrderByDescending(k => k.Aktif)
            .ThenBy(k => k.Rol)
            .ThenBy(k => k.AdSoyad, AdKarsilastirici)
            .Select(k => KullaniciListeSatiri.Olustur(k, oturumId))
            .ToList();
    }

    public async Task<KullaniciIslemSonucu> EkleAsync(YeniKullaniciBilgisi bilgi, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.KullaniciYonetimi);
        return await _sira.SiraylaAsync(SiraAnahtarlari.KullaniciYonetimi, t => EkleIcAsync(bilgi, t), iptal);
    }

    private async Task<KullaniciIslemSonucu> EkleIcAsync(YeniKullaniciBilgisi bilgi, CancellationToken iptal)
    {
        ArgumentNullException.ThrowIfNull(bilgi);

        var hatalar = KullaniciAlanlari.YeniHesapDogrula(bilgi.AdSoyad, bilgi.KullaniciAdi, bilgi.Parola, bilgi.ParolaTekrar);
        if (!Enum.IsDefined(bilgi.Rol))
        {
            hatalar.HataEkle(KullaniciAlanlari.Rol, "Rol seçilmedi. Eczacı, kalfa ya da muhasebeci seçin.");
        }
        if (hatalar.AlanGecerliMi(KullaniciAlanlari.KullaniciAdi)
            && await _kullanicilar.KullaniciAdiylaBulAsync(bilgi.KullaniciAdi, iptal) is { } mevcut)
        {
            var ek = mevcut.Aktif
                ? string.Empty
                : " Bu hesap pasif; aynı kişiyse listede Aktifleştir düğmesini kullanın.";
            hatalar.HataEkle(
                KullaniciAlanlari.KullaniciAdi,
                $"Bu kullanıcı adını {mevcut.AdSoyad} kullanıyor. Başka bir ad seçin, örneğin sonuna rakam ekleyin.{ek}");
        }
        if (!hatalar.GecerliMi)
        {
            return KullaniciIslemSonucu.Gecersiz(hatalar);
        }

        var parolaOzeti = await Task.Run(() => _ozetleyici.Ozetle(bilgi.Parola), iptal);
        var kullanici = new Kullanici(bilgi.KullaniciAdi, bilgi.AdSoyad, bilgi.Rol, parolaOzeti, Simdi);
        await _kullanicilar.EkleAsync(kullanici, iptal);
        await _kullanicilar.KaydetAsync(iptal);
        await _denetim.KaydetAsync(DenetimIslemi.KullaniciEklendi, $"{kullanici.AdSoyad} ({kullanici.KullaniciAdi}) {kullanici.RolAdi} olarak eklendi.", iptal);

        return KullaniciIslemSonucu.Basariyla(
            kullanici.Id,
            $"{kullanici.AdSoyad} {kullanici.RolAdi.ToLower(CultureInfo.GetCultureInfo("tr-TR"))} olarak eklendi. Kullanıcı adını ve ilk parolasını kendisine söyleyin; ilk girişte Parola değiştir ile kendi parolasını belirlesin.");
    }

    public async Task<KullaniciSilmeSonucu> SilAsync(Guid kullaniciId, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.KullaniciYonetimi);
        return await _sira.SiraylaAsync(SiraAnahtarlari.KullaniciYonetimi, t => SilIcAsync(kullaniciId, t), iptal);
    }

    private async Task<KullaniciSilmeSonucu> SilIcAsync(Guid kullaniciId, CancellationToken iptal)
    {
        var kullanici = await _kullanicilar.GetirAsync(kullaniciId, iptal);
        if (kullanici is null)
        {
            return Reddet(kullaniciId, BulunamadiMesaji);
        }
        if (kullanici.Id == _oturum.KullaniciId)
        {
            return Reddet(kullaniciId, "Kendi hesabınızı silemez ya da pasifleştiremezsiniz. Gerekirse başka bir eczacı hesabıyla girip yapın.");
        }
        if (await SonAktifEczaciMi(kullanici, iptal))
        {
            return Reddet(kullaniciId, $"{kullanici.AdSoyad} son aktif eczacı; pasifleştirilirse kimse kullanıcı yönetemez. Önce başka bir eczacı hesabı ekleyin.");
        }

        if (!await _yonetim.IslemKaydiVarMiAsync(kullanici.Id, iptal))
        {
            await _yonetim.SilAsync(kullanici, iptal);
            await _kullanicilar.KaydetAsync(iptal);
            await _denetim.KaydetAsync(DenetimIslemi.KullaniciSilindi, $"{kullanici.AdSoyad} ({kullanici.KullaniciAdi}) hiç işlem yapmadığı için silindi.", iptal);
            return new KullaniciSilmeSonucu(
                KullaniciSilmeTuru.Silindi,
                $"{kullanici.AdSoyad} hiç işlem yapmadığı için tamamen silindi.",
                kullanici.Id);
        }

        if (!kullanici.Aktif)
        {
            return Reddet(kullaniciId, $"{kullanici.AdSoyad} zaten pasif. Daha önce işlem yaptığı için tamamen silinemez; geçmiş kayıtlarda adı kalır.");
        }

        kullanici.Pasiflestir();
        await _kullanicilar.GuncelleAsync(kullanici, iptal);
        await _kullanicilar.KaydetAsync(iptal);
        await _denetim.KaydetAsync(DenetimIslemi.KullaniciPasiflestirildi, $"{kullanici.AdSoyad} ({kullanici.KullaniciAdi}) pasifleştirildi.", iptal);
        return new KullaniciSilmeSonucu(
            KullaniciSilmeTuru.Pasiflestirildi,
            $"{kullanici.AdSoyad} daha önce işlem yaptığı için silinmedi, pasifleştirildi. Artık giriş yapamaz; geçmiş kayıtlarda adı kalır. Gerekirse listeden yeniden aktifleştirebilirsiniz.",
            kullanici.Id);
    }

    public async Task<KullaniciIslemSonucu> AktiflestirAsync(Guid kullaniciId, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.KullaniciYonetimi);
        return await _sira.SiraylaAsync(SiraAnahtarlari.KullaniciYonetimi, t => AktiflestirIcAsync(kullaniciId, t), iptal);
    }

    private async Task<KullaniciIslemSonucu> AktiflestirIcAsync(Guid kullaniciId, CancellationToken iptal)
    {
        var kullanici = await _kullanicilar.GetirAsync(kullaniciId, iptal);
        if (kullanici is null)
        {
            return KullaniciIslemSonucu.Reddedildi(BulunamadiMesaji, kullaniciId);
        }
        if (kullanici.Aktif)
        {
            return KullaniciIslemSonucu.Basariyla(kullanici.Id, $"{kullanici.AdSoyad} zaten aktif; giriş yapabilir.");
        }

        kullanici.Aktiflestir();
        kullanici.KilidiAc();
        await _kullanicilar.GuncelleAsync(kullanici, iptal);
        await _kullanicilar.KaydetAsync(iptal);
        await _denetim.KaydetAsync(DenetimIslemi.KullaniciAktiflestirildi, $"{kullanici.AdSoyad} ({kullanici.KullaniciAdi}) yeniden aktifleştirildi.", iptal);
        return KullaniciIslemSonucu.Basariyla(kullanici.Id, $"{kullanici.AdSoyad} yeniden aktif. Eski parolasıyla giriş yapabilir; parolasını unuttuysa Parola sıfırla düğmesini kullanın.");
    }

    public async Task<KullaniciIslemSonucu> ParolaSifirlaAsync(Guid kullaniciId, string yeniParola, string yeniParolaTekrar, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.KullaniciYonetimi);
        return await _sira.SiraylaAsync(SiraAnahtarlari.KullaniciYonetimi, t => ParolaSifirlaIcAsync(kullaniciId, yeniParola, yeniParolaTekrar, t), iptal);
    }

    private async Task<KullaniciIslemSonucu> ParolaSifirlaIcAsync(Guid kullaniciId, string yeniParola, string yeniParolaTekrar, CancellationToken iptal)
    {
        var kullanici = await _kullanicilar.GetirAsync(kullaniciId, iptal);
        if (kullanici is null)
        {
            return KullaniciIslemSonucu.Reddedildi(BulunamadiMesaji, kullaniciId);
        }
        if (kullanici.Id == _oturum.KullaniciId)
        {
            return KullaniciIslemSonucu.Reddedildi("Kendi parolanızı buradan sıfırlayamazsınız. Kenar menünün altındaki Parola değiştir bölümünü kullanın.", kullaniciId);
        }

        var hatalar = KullaniciAlanlari.ParolaVeTekrarDogrula(yeniParola, yeniParolaTekrar);
        if (!hatalar.GecerliMi)
        {
            return KullaniciIslemSonucu.Gecersiz(hatalar);
        }

        var parolaOzeti = await Task.Run(() => _ozetleyici.Ozetle(yeniParola), iptal);
        kullanici.ParolaDegistir(parolaOzeti);
        kullanici.KilidiAc();
        await _kullanicilar.GuncelleAsync(kullanici, iptal);
        await _kullanicilar.KaydetAsync(iptal);
        await _denetim.KaydetAsync(DenetimIslemi.ParolaSifirlandi, $"{kullanici.AdSoyad} ({kullanici.KullaniciAdi}) kullanıcısının parolası sıfırlandı.", iptal);

        return KullaniciIslemSonucu.Basariyla(
            kullanici.Id,
            $"{kullanici.AdSoyad} için geçici parola kaydedildi; hesap kilitliyse kilidi de açıldı. Parolayı kendisine söyleyin; girişten sonra Parola değiştir ile kendi parolasını belirlemesini isteyin.");
    }

    private async Task<bool> SonAktifEczaciMi(Kullanici kullanici, CancellationToken iptal)
    {
        if (kullanici.Rol != Rol.Eczaci || !kullanici.Aktif)
        {
            return false;
        }
        var aktifler = await _kullanicilar.ListeleAsync(true, iptal);
        return aktifler.Count(k => k.Rol == Rol.Eczaci) <= 1;
    }

    private static KullaniciSilmeSonucu Reddet(Guid kullaniciId, string mesaj) =>
        new(KullaniciSilmeTuru.Reddedildi, mesaj, kullaniciId);
}
