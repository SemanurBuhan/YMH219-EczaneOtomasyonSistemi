using Liganta.Core.Arayuzler;
using Liganta.Core.Kimlik;
using Liganta.UI.Tema;
using Microsoft.Extensions.DependencyInjection;

namespace Liganta.UI.Ekranlar.Ayarlar;

public sealed class KullaniciPencereleri : IKullaniciPencereleri
{
    private readonly TemaYoneticisi _tema;
    private readonly IServiceScopeFactory _kapsamUretici;

    public KullaniciPencereleri(TemaYoneticisi tema, IServiceScopeFactory kapsamUretici)
    {
        _tema = tema ?? throw new ArgumentNullException(nameof(tema));
        _kapsamUretici = kapsamUretici ?? throw new ArgumentNullException(nameof(kapsamUretici));
    }

    public bool KullaniciEkleGoster(IWin32Window? sahip)
    {
        using var kapsam = _kapsamUretici.CreateScope();
        using var pencere = new KullaniciEklePenceresi(_tema);
        pencere.SunucuBagla(new KullaniciEkleSunucusu(pencere, kapsam.ServiceProvider.GetRequiredService<IKullaniciYonetimServisi>()));
        return pencere.ShowDialog(sahip) == DialogResult.OK;
    }

    public bool ParolaSifirlaGoster(IWin32Window? sahip, KullaniciListeSatiri kullanici)
    {
        ArgumentNullException.ThrowIfNull(kullanici);
        using var kapsam = _kapsamUretici.CreateScope();
        using var pencere = new ParolaPenceresi(_tema);
        pencere.Hazirla($"{kullanici.AdSoyad} için yeni parola", "Yeni parolayı iki kez yazın. Parolayı kullanıcıya siz iletirsiniz.", false, "Parolayı sıfırla");
        pencere.SunucuBagla(ParolaSunucusu.BaskasininParolasiniSifirla(pencere, kapsam.ServiceProvider.GetRequiredService<IKullaniciYonetimServisi>(), kullanici.Id));
        return pencere.ShowDialog(sahip) == DialogResult.OK;
    }

    public bool KendiParolamiDegistirGoster(IWin32Window? sahip)
    {
        using var kapsam = _kapsamUretici.CreateScope();
        using var pencere = new ParolaPenceresi(_tema);
        pencere.Hazirla("Parolamı değiştir", "Şimdiki parolanızı ve yeni parolanızı yazın.", true, "Parolamı değiştir");
        pencere.SunucuBagla(ParolaSunucusu.KendiParolasiniDegistir(pencere, kapsam.ServiceProvider.GetRequiredService<IHesapServisi>()));
        return pencere.ShowDialog(sahip) == DialogResult.OK;
    }
}
