namespace Liganta.Core.Stok;

public static class StokHareketTuruUzantilari
{
    public static HareketYonu Yon(this StokHareketTuru tur) => tur switch
    {
        StokHareketTuru.MalKabul or StokHareketTuru.IadeAlma or StokHareketTuru.TakasGirisi or StokHareketTuru.SayimFazlasi => HareketYonu.Giris,
        StokHareketTuru.Satis or StokHareketTuru.TakasCikisi or StokHareketTuru.Imha or StokHareketTuru.SayimEksigi => HareketYonu.Cikis,
        _ => throw new ArgumentOutOfRangeException(nameof(tur), tur, "Tanımsız stok hareket türü.")
    };

    public static int Isaret(this StokHareketTuru tur) => (int)tur.Yon();

    public static bool GirisMi(this StokHareketTuru tur) => tur.Yon() == HareketYonu.Giris;

    public static StokHareketTuru SayimFarkiTuru(int fark) => fark switch
    {
        > 0 => StokHareketTuru.SayimFazlasi,
        < 0 => StokHareketTuru.SayimEksigi,
        _ => throw new ArgumentOutOfRangeException(nameof(fark), fark, "Sayım farkı sıfırsa stok hareketi yazılmaz.")
    };

    public static string Ad(this StokHareketTuru tur) => tur switch
    {
        StokHareketTuru.MalKabul => "Mal kabul",
        StokHareketTuru.Satis => "Satış",
        StokHareketTuru.IadeAlma => "İade alma",
        StokHareketTuru.SayimFazlasi => "Sayım fazlası",
        StokHareketTuru.Imha => "İmha",
        StokHareketTuru.TakasGirisi => "Takas girişi",
        StokHareketTuru.TakasCikisi => "Takas çıkışı",
        StokHareketTuru.SayimEksigi => "Sayım eksiği",
        _ => tur.ToString()
    };
}
