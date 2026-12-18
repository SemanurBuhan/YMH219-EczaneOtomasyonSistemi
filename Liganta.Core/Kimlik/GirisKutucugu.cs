namespace Liganta.Core.Kimlik;

public sealed record GirisKutucugu(
    Guid KullaniciId,
    string KullaniciAdi,
    string AdSoyad,
    string IlkAd,
    string BasHarfler,
    Rol Rol,
    string RolAdi,
    bool KilitliMi)
{
    public string GirisDugmesiMetni => $"{IlkAd} olarak giriş yap";

    public static GirisKutucugu Olustur(Kullanici kullanici, DateTime simdi)
    {
        ArgumentNullException.ThrowIfNull(kullanici);
        var parcalar = kullanici.AdSoyad.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return new GirisKutucugu(
            kullanici.Id,
            kullanici.KullaniciAdi,
            kullanici.AdSoyad,
            parcalar.Length == 0 ? kullanici.AdSoyad : parcalar[0],
            Kullanici.BasHarfleriGetir(kullanici.AdSoyad),
            kullanici.Rol,
            kullanici.RolAdi,
            kullanici.KilitliMi(simdi));
    }
}
