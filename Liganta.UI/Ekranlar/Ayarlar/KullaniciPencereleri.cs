using Liganta.Core.Arayuzler;
using Liganta.Core.Kimlik;
using Liganta.UI.Tema;

namespace Liganta.UI.Ekranlar.Ayarlar;

public sealed class KullaniciPencereleri : IKullaniciPencereleri
{
    private readonly TemaYoneticisi _tema;
    private readonly IKullaniciYonetimServisi _yonetim;
    private readonly IHesapServisi _hesap;

    public KullaniciPencereleri(TemaYoneticisi tema, IKullaniciYonetimServisi yonetim, IHesapServisi hesap)
    {
        _tema = tema ?? throw new ArgumentNullException(nameof(tema));
        _yonetim = yonetim ?? throw new ArgumentNullException(nameof(yonetim));
        _hesap = hesap ?? throw new ArgumentNullException(nameof(hesap));
    }

    public bool KullaniciEkleGoster(IWin32Window? sahip)
    {
        using var pencere = new KullaniciEklePenceresi(_tema);
        pencere.SunucuBagla(new KullaniciEkleSunucusu(pencere, _yonetim));
        return pencere.ShowDialog(sahip) == DialogResult.OK;
    }

    public bool ParolaSifirlaGoster(IWin32Window? sahip, KullaniciListeSatiri kullanici)
    {
        ArgumentNullException.ThrowIfNull(kullanici);
        using var pencere = new ParolaPenceresi(_tema);
        pencere.Hazirla($"{kullanici.AdSoyad} için yeni parola", "Yeni parolayı iki kez yazın. Parolayı kullanıcıya siz iletirsiniz.", false, "Parolayı sıfırla");
        pencere.SunucuBagla(ParolaSunucusu.BaskasininParolasiniSifirla(pencere, _yonetim, kullanici.Id));
        return pencere.ShowDialog(sahip) == DialogResult.OK;
    }

    public bool KendiParolamiDegistirGoster(IWin32Window? sahip)
    {
        using var pencere = new ParolaPenceresi(_tema);
        pencere.Hazirla("Parolamı değiştir", "Şimdiki parolanızı ve yeni parolanızı yazın.", true, "Parolamı değiştir");
        pencere.SunucuBagla(ParolaSunucusu.KendiParolasiniDegistir(pencere, _hesap));
        return pencere.ShowDialog(sahip) == DialogResult.OK;
    }
}
