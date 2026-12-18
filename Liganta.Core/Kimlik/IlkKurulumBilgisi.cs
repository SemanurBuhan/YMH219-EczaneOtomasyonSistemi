namespace Liganta.Core.Kimlik;

public sealed record IlkKurulumBilgisi(
    string EczaneAdi,
    string Il,
    string Ilce,
    string AdSoyad,
    string KullaniciAdi,
    string Parola,
    string ParolaTekrar)
{
    public override string ToString() => $"{EczaneAdi} ({Il}, {Ilce}), {AdSoyad} ({KullaniciAdi})";
}
