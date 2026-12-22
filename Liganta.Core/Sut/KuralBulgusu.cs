namespace Liganta.Core.Sut;

public sealed record KuralBulgusu(
    string KuralKodu,
    string KuralAciklamasi,
    SutKuralTipi Tip,
    KontrolDurumu Durum,
    string Gerekce,
    string Kaynak,
    bool OrnekKural)
{
    public static KuralBulgusu Olustur(SutKurali kural, KontrolDurumu durum, string gerekce)
    {
        ArgumentNullException.ThrowIfNull(kural);
        if (string.IsNullOrWhiteSpace(gerekce))
        {
            throw new SutHatasi("Kural bulgusunun gerekçesi boş olamaz.");
        }
        return new KuralBulgusu(kural.Kod, kural.Aciklama, kural.Tip, durum, gerekce.Trim(), kural.Kaynak, kural.OrnekMi);
    }
}
