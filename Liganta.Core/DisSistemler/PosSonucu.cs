using Liganta.Core.Urunler;
namespace Liganta.Core.DisSistemler;

public sealed record PosSonucu(PosSonucTuru Tur, string Mesaj, string? OnayKodu = null)
{
    public bool OnaylandiMi => Tur == PosSonucTuru.Onaylandi;

    public static PosSonucu Onaylandi(string onayKodu, decimal tutar) =>
        new(PosSonucTuru.Onaylandi, $"Kartla {Para.Metin(tutar)} ödeme onaylandı. Onay kodu: {onayKodu}.", onayKodu);

    public static PosSonucu Reddedildi(string neden) =>
        new(PosSonucTuru.Reddedildi, $"Kart reddedildi: {neden}. Müşteriden başka bir kart isteyin ya da nakit alın.");

    public static PosSonucu CihazHatasi(string cihazAdi) =>
        new(PosSonucTuru.CihazHatasi, $"{cihazAdi} cihazına ulaşılamıyor; ödeme alınmadı. Cihazın kablosunu ve açık olduğunu kontrol edip tekrar deneyin ya da nakit alın.");

    public static PosSonucu ZamanAsimi(string cihazAdi, TimeSpan sure) =>
        new(PosSonucTuru.ZamanAsimi, $"{cihazAdi} {(int)sure.TotalSeconds} saniyedir yanıt vermiyor; ödeme alınmadı olarak işaretlendi. Cihazın ekranına bakın: ödeme onaylanmadıysa cihazı kapatıp açın ve tekrar deneyin ya da nakit alın; onaylandıysa slip fişini saklayıp eczacıya haber verin.");

    public static PosSonucu IptalEdildi() =>
        new(PosSonucTuru.IptalEdildi, "Kart ödemesi iptal edildi. Cihazın ekranında işlem sürüyorsa cihazdan da iptal edin ve kartı müşteriye geri verin.");
}
