using Liganta.Core.Arayuzler;
using Liganta.Core.Denetim;
using Liganta.Core.Dogrulama;

namespace Liganta.Core.Kimlik;

public sealed class HesapServisi : IHesapServisi
{
    public const string OturumYokMesaji = "Parola değiştirmek için önce kullanıcı adınız ve parolanızla giriş yapın.";

    public const string EskiParolaYanlisMesaji = "Şu anki parolanız yanlış. Büyük ve küçük harfe dikkat ederek tekrar yazın. Unuttuysanız eczacıdan sıfırlamasını isteyin.";

    private readonly IKullaniciRepository _kullanicilar;
    private readonly IParolaOzetleyici _ozetleyici;
    private readonly IOturum _oturum;
    private readonly IGirisServisi _giris;
    private readonly IDenetimKaydedici _denetim;

    public HesapServisi(
        IKullaniciRepository kullanicilar,
        IParolaOzetleyici ozetleyici,
        IOturum oturum,
        IGirisServisi giris,
        IDenetimKaydedici denetim)
    {
        ArgumentNullException.ThrowIfNull(kullanicilar);
        ArgumentNullException.ThrowIfNull(ozetleyici);
        ArgumentNullException.ThrowIfNull(oturum);
        ArgumentNullException.ThrowIfNull(giris);
        ArgumentNullException.ThrowIfNull(denetim);
        _kullanicilar = kullanicilar;
        _ozetleyici = ozetleyici;
        _oturum = oturum;
        _giris = giris;
        _denetim = denetim;
    }

    public async Task<KullaniciIslemSonucu> ParolaDegistirAsync(string eskiParola, string yeniParola, string yeniParolaTekrar, CancellationToken iptal = default)
    {
        if (_oturum.KullaniciId is not { } kullaniciId)
        {
            return KullaniciIslemSonucu.Reddedildi(OturumYokMesaji);
        }
        var kullanici = await _kullanicilar.GetirAsync(kullaniciId, iptal);
        if (kullanici is null || !kullanici.Aktif)
        {
            return KullaniciIslemSonucu.Reddedildi("Hesabınız bulunamadı ya da kapatılmış. Eczacıyla görüşün.", kullaniciId);
        }

        var hatalar = new DogrulamaSonucu();
        if (string.IsNullOrEmpty(eskiParola))
        {
            hatalar.HataEkle(KullaniciAlanlari.EskiParola, "Şu anki parolanızı yazın.");
        }
        hatalar.Ekle(KullaniciAlanlari.ParolaVeTekrarDogrula(yeniParola, yeniParolaTekrar));
        if (hatalar.AlanGecerliMi(KullaniciAlanlari.EskiParola) && string.Equals(eskiParola, yeniParola, StringComparison.Ordinal))
        {
            hatalar.HataEkle(KullaniciAlanlari.Parola, "Yeni parola şu ankiyle aynı. Farklı bir parola yazın.");
        }
        if (!hatalar.GecerliMi)
        {
            return KullaniciIslemSonucu.Gecersiz(hatalar);
        }

        var eskiDogru = await Task.Run(() => _ozetleyici.Dogrula(eskiParola, kullanici.ParolaOzeti), iptal);
        if (!eskiDogru)
        {
            return KullaniciIslemSonucu.Gecersiz(DogrulamaSonucu.TekHata(KullaniciAlanlari.EskiParola, EskiParolaYanlisMesaji));
        }

        var yeniOzet = await Task.Run(() => _ozetleyici.Ozetle(yeniParola), iptal);
        kullanici.ParolaDegistir(yeniOzet);
        await _kullanicilar.GuncelleAsync(kullanici, iptal);
        await _kullanicilar.KaydetAsync(iptal);
        await _denetim.KaydetAsync(DenetimIslemi.ParolaDegistirildi, "Kullanıcı kendi parolasını değiştirdi.", iptal);

        return KullaniciIslemSonucu.Basariyla(kullanici.Id, "Parolanız değiştirildi. Bir sonraki girişte yeni parolanızı kullanın.");
    }

    public Task OturumuKapatAsync(CancellationToken iptal = default) => _giris.CikisYapAsync(iptal);
}
