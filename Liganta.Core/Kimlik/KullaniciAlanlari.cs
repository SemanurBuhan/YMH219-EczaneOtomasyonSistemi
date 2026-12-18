using Liganta.Core.Dogrulama;

namespace Liganta.Core.Kimlik;

public static class KullaniciAlanlari
{
    public const string AdSoyad = "AdSoyad";

    public const string KullaniciAdi = "KullaniciAdi";

    public const string Rol = "Rol";

    public const string Parola = "Parola";

    public const string ParolaTekrar = "ParolaTekrar";

    public const string EskiParola = "EskiParola";

    public static DogrulamaSonucu YeniHesapDogrula(string? adSoyad, string? kullaniciAdi, string? parola, string? parolaTekrar)
    {
        var sonuc = new DogrulamaSonucu();
        if (Kullanici.AdSoyadHatasi(adSoyad) is { } adHatasi)
        {
            sonuc.HataEkle(AdSoyad, adHatasi);
        }
        if (Kullanici.KullaniciAdiHatasi(kullaniciAdi) is { } kullaniciAdiHatasi)
        {
            sonuc.HataEkle(KullaniciAdi, kullaniciAdiHatasi);
        }
        sonuc.Ekle(ParolaVeTekrarDogrula(parola, parolaTekrar));
        return sonuc;
    }

    public static DogrulamaSonucu ParolaVeTekrarDogrula(string? parola, string? parolaTekrar)
    {
        var sonuc = ParolaKurali.Dogrula(parola, Parola);
        if (sonuc.GecerliMi && !string.Equals(parola, parolaTekrar, StringComparison.Ordinal))
        {
            sonuc.HataEkle(ParolaTekrar, "İki parola aynı değil. Parolayı tekrar alanına aynen yazın.");
        }
        return sonuc;
    }
}
