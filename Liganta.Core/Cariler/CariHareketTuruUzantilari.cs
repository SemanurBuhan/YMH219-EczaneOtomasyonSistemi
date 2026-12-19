namespace Liganta.Core.Cariler;

public static class CariHareketTuruUzantilari
{
    public static CariYon Yon(this CariHareketTuru tur) => tur switch
    {
        CariHareketTuru.VeresiyeSatis or CariHareketTuru.KurumSatisi => CariYon.Borc,
        CariHareketTuru.Tahsilat or CariHareketTuru.SatisIadesi => CariYon.Alacak,
        _ => throw new ArgumentOutOfRangeException(nameof(tur), tur, "Tanımsız cari hareket türü.")
    };

    public static int Isaret(this CariHareketTuru tur) => (int)tur.Yon();

    public static bool BorcMu(this CariHareketTuru tur) => tur.Yon() == CariYon.Borc;

    public static bool SatisaBagliMi(this CariHareketTuru tur) => tur is CariHareketTuru.VeresiyeSatis or CariHareketTuru.KurumSatisi or CariHareketTuru.SatisIadesi;

    public static bool HesapTuruneUygunMu(this CariHareketTuru tur, CariHesapTuru hesapTuru) => tur switch
    {
        CariHareketTuru.VeresiyeSatis => hesapTuru == CariHesapTuru.Hasta,
        CariHareketTuru.KurumSatisi => hesapTuru == CariHesapTuru.Kurum,
        _ => true
    };

    public static string Ad(this CariHareketTuru tur) => tur switch
    {
        CariHareketTuru.VeresiyeSatis => "Veresiye satış",
        CariHareketTuru.KurumSatisi => "Kurum payı",
        CariHareketTuru.Tahsilat => "Tahsilat",
        CariHareketTuru.SatisIadesi => "Satış iadesi",
        _ => tur.ToString()
    };
}
