namespace Liganta.Core.Kimlik;

public sealed record KullaniciSilmeSonucu(KullaniciSilmeTuru Tur, string Mesaj, Guid KullaniciId)
{
    public bool Basarili => Tur != KullaniciSilmeTuru.Reddedildi;
}
