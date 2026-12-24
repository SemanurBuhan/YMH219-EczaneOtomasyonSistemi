namespace Liganta.Core.Raporlar;

public sealed record SatisRaporKaydi(
    DateTime Tarih,
    bool Receteli,
    decimal Toplam,
    decimal Nakit,
    decimal Kart,
    decimal Veresiye,
    decimal Kurum);
