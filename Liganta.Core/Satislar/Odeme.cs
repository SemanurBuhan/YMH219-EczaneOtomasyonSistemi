using Liganta.Core.Urunler;
namespace Liganta.Core.Satislar;

public class Odeme
{
    public const int OnayKoduEnFazlaUzunluk = 30;

    public Guid Id { get; private set; }

    public Guid SatisId { get; private set; }

    public OdemeTipi OdemeTipi { get; private set; }

    public decimal Tutar { get; private set; }

    public DateTime Tarih { get; private set; }

    public string? PosOnayKodu { get; private set; }

    public string OdemeTipiAdi => TipAdi(OdemeTipi);

    protected Odeme()
    {
    }

    internal Odeme(Guid satisId, OdemeTipi odemeTipi, decimal tutar, DateTime tarih, string? posOnayKodu)
    {
        if (!Enum.IsDefined(odemeTipi))
        {
            throw new ArgumentOutOfRangeException(nameof(odemeTipi), odemeTipi, "Tanımsız ödeme tipi.");
        }
        if (tutar <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tutar), tutar, "Ödeme tutarı sıfırdan büyük olmalıdır.");
        }
        var kod = string.IsNullOrWhiteSpace(posOnayKodu) ? null : posOnayKodu.Trim();
        if (kod is { Length: > OnayKoduEnFazlaUzunluk })
        {
            throw new ArgumentException($"POS onay kodu en fazla {OnayKoduEnFazlaUzunluk} karakter olabilir.", nameof(posOnayKodu));
        }
        if (odemeTipi == OdemeTipi.Kart && kod is null)
        {
            throw new ArgumentException("Kartla ödemede POS onay kodu zorunludur.", nameof(posOnayKodu));
        }

        Id = Guid.NewGuid();
        SatisId = satisId;
        OdemeTipi = odemeTipi;
        Tutar = decimal.Round(tutar, 2, MidpointRounding.AwayFromZero);
        Tarih = tarih;
        PosOnayKodu = kod;
    }

    public static string TipAdi(OdemeTipi tip) => tip switch
    {
        OdemeTipi.Nakit => "Nakit",
        OdemeTipi.Kart => "Kart",
        OdemeTipi.Veresiye => "Veresiye",
        OdemeTipi.Kurum => "Kurum",
        _ => tip.ToString()
    };

    public override string ToString() => $"{OdemeTipiAdi} {Para.Metin(Tutar)}";
}
