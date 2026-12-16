using Liganta.Core.Urunler;

namespace Liganta.Core.Fiyatlar;

public sealed record FiyatListesiSatiri
{
    public Barkod Barkod { get; }

    public decimal YeniFiyat { get; }

    public string? UrunAdi { get; }

    public FiyatListesiSatiri(Barkod barkod, decimal yeniFiyat, string? urunAdi = null)
    {
        ArgumentNullException.ThrowIfNull(barkod);
        if (yeniFiyat < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(yeniFiyat), yeniFiyat, "Fiyat negatif olamaz.");
        }

        Barkod = barkod;
        YeniFiyat = yeniFiyat;
        UrunAdi = string.IsNullOrWhiteSpace(urunAdi) ? null : urunAdi.Trim();
    }
}
