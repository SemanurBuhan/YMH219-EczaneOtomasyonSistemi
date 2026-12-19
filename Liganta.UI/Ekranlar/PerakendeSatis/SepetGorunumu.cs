using Liganta.Core.Satislar;

namespace Liganta.UI.Ekranlar.PerakendeSatis;

public sealed record SepetGorunumu(
    string? SatisNo,
    IReadOnlyList<SepetSatiri> Satirlar,
    decimal Toplam,
    decimal KdvToplami,
    decimal Odenen,
    decimal Kalan)
{
    public static SepetGorunumu Bos { get; } = new(null, [], 0, 0, 0, 0);

    public bool BosMu => Satirlar.Count == 0;

    public static SepetGorunumu Olustur(Satis satis)
    {
        ArgumentNullException.ThrowIfNull(satis);
        return new SepetGorunumu(
            satis.SatisNo,
            satis.Kalemler.Select(SepetSatiri.Olustur).ToList(),
            satis.Toplam,
            satis.KdvToplami,
            satis.OdenenTutar,
            satis.KalanTutar);
    }
}
