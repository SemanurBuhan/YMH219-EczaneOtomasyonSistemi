namespace Liganta.Core.Cariler;

public sealed record CariEkstreSatiri(
    Guid HareketId,
    DateTime Tarih,
    CariHareketTuru Tur,
    string TurAdi,
    string? Aciklama,
    Guid? SatisId,
    decimal Borc,
    decimal Alacak,
    decimal Bakiye);
