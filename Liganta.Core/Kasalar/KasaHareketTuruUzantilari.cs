using Liganta.Core.Stok;

namespace Liganta.Core.Kasalar;

public static class KasaHareketTuruUzantilari
{
    public static HareketYonu Yon(this KasaHareketTuru tur) => tur switch
    {
        KasaHareketTuru.NakitSatis or KasaHareketTuru.KartSatis or KasaHareketTuru.NakitTahsilat or KasaHareketTuru.KartTahsilat
            or KasaHareketTuru.ParaYatirma or KasaHareketTuru.SayimFazlasi => HareketYonu.Giris,
        KasaHareketTuru.Masraf or KasaHareketTuru.ParaCekme or KasaHareketTuru.SayimEksigi => HareketYonu.Cikis,
        _ => throw new ArgumentOutOfRangeException(nameof(tur), tur, "Tanımsız kasa hareket türü.")
    };

    public static int Isaret(this KasaHareketTuru tur) => (int)tur.Yon();

    public static bool GirisMi(this KasaHareketTuru tur) => tur.Yon() == HareketYonu.Giris;

    public static bool NakitMi(this KasaHareketTuru tur) => tur switch
    {
        KasaHareketTuru.KartSatis or KasaHareketTuru.KartTahsilat => false,
        _ when Enum.IsDefined(tur) => true,
        _ => throw new ArgumentOutOfRangeException(nameof(tur), tur, "Tanımsız kasa hareket türü.")
    };

    public static bool SatisMi(this KasaHareketTuru tur) => tur is KasaHareketTuru.NakitSatis or KasaHareketTuru.KartSatis;

    public static bool TahsilatMi(this KasaHareketTuru tur) => tur is KasaHareketTuru.NakitTahsilat or KasaHareketTuru.KartTahsilat;

    public static bool SayimFarkiMi(this KasaHareketTuru tur) => tur is KasaHareketTuru.SayimFazlasi or KasaHareketTuru.SayimEksigi;

    public static bool AciklamaZorunluMu(this KasaHareketTuru tur) => tur is KasaHareketTuru.Masraf;

    public static KasaHareketTuru SayimFarkiTuru(decimal fark) => fark switch
    {
        > 0 => KasaHareketTuru.SayimFazlasi,
        < 0 => KasaHareketTuru.SayimEksigi,
        _ => throw new ArgumentOutOfRangeException(nameof(fark), fark, "Sayım farkı sıfırsa kasa hareketi yazılmaz.")
    };

    public static string Ad(this KasaHareketTuru tur) => tur switch
    {
        KasaHareketTuru.NakitSatis => "Nakit satış",
        KasaHareketTuru.KartSatis => "Kartlı satış",
        KasaHareketTuru.NakitTahsilat => "Nakit tahsilat",
        KasaHareketTuru.KartTahsilat => "Kartla tahsilat",
        KasaHareketTuru.Masraf => "Masraf",
        KasaHareketTuru.ParaCekme => "Kasadan para çekme",
        KasaHareketTuru.ParaYatirma => "Kasaya para koyma",
        KasaHareketTuru.SayimFazlasi => "Gün sonu sayım fazlası",
        KasaHareketTuru.SayimEksigi => "Gün sonu sayım eksiği",
        _ => tur.ToString()
    };
}
