namespace Liganta.Core.Cariler;

public sealed record CariHesapOzeti(
    Guid Id,
    CariHesapTuru Tur,
    Guid? HastaId,
    string Ad,
    decimal Bakiye,
    decimal? KrediLimiti,
    decimal? KalanLimit,
    bool Aktif,
    DateTime AcilisZamani)
{
    public bool BorcluMu => Bakiye > 0;

    public string TurAdi => Tur == CariHesapTuru.Hasta ? "Hasta" : "Kurum";

    public bool LimitsizMi => KrediLimiti is null;

    public static CariHesapOzeti Olustur(CariHesap hesap, string ad)
    {
        ArgumentNullException.ThrowIfNull(hesap);
        return new(hesap.Id, hesap.Tur, hesap.HastaId, ad, hesap.Bakiye, hesap.KrediLimiti, hesap.KalanLimit, hesap.Aktif, hesap.AcilisZamani);
    }
}
