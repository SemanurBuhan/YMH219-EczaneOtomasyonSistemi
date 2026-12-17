using Liganta.Core.Kimlik;

namespace Liganta.Tests.Sahteler;

public static class KimlikYardimcisi
{
    public const string DenemeParolasi = "Deneme1234";

    public static Pbkdf2ParolaOzetleyici HizliOzetleyici { get; } = new(Pbkdf2ParolaOzetleyici.EnAzTekrar);

    public static Kullanici KullaniciOlustur(Rol rol, string kullaniciAdi = "deneme.kullanici", string parola = DenemeParolasi, DateTime? olusturma = null)
        => new(kullaniciAdi, "Deneme Kullanıcı", rol, HizliOzetleyici.Ozetle(parola), olusturma ?? new DateTime(2026, 12, 17, 9, 0, 0));

    public static OturumYoneticisi OturumAc(Rol rol, string kullaniciAdi = "deneme.kullanici")
    {
        var oturum = new OturumYoneticisi();
        oturum.Baslat(KullaniciOlustur(rol, kullaniciAdi), new DateTime(2026, 12, 17, 9, 30, 0));
        return oturum;
    }
}
