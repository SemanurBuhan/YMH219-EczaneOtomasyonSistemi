namespace Liganta.Core.Cariler;

public sealed record VeresiyeDurumu(
    Guid HastaId,
    string HastaKisaAd,
    Guid? CariHesapId,
    decimal Bakiye,
    decimal? KrediLimiti,
    decimal KalanLimit,
    bool VeresiyeYazilabilir,
    string Mesaj);
