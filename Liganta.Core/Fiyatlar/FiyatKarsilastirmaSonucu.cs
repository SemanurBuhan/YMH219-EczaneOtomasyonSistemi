namespace Liganta.Core.Fiyatlar;

public sealed record FiyatKarsilastirmaSonucu(
    IReadOnlyList<FiyatDegisikligi> Degisenler,
    IReadOnlyList<FiyatListesiSatiri> Bulunamayanlar,
    int DegismeyenSayisi);
