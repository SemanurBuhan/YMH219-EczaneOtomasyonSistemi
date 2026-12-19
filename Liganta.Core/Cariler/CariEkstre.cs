namespace Liganta.Core.Cariler;

public sealed record CariEkstre(
    CariHesapOzeti Hesap,
    DateOnly? Baslangic,
    DateOnly? Bitis,
    decimal DevirBakiyesi,
    IReadOnlyList<CariEkstreSatiri> Satirlar)
{
    public decimal BorcToplami => Satirlar.Sum(s => s.Borc);

    public decimal AlacakToplami => Satirlar.Sum(s => s.Alacak);

    public decimal DonemSonuBakiyesi => DevirBakiyesi + BorcToplami - AlacakToplami;
}
