using System.Globalization;
using Liganta.Core.Urunler;

namespace Liganta.Core.Fiyatlar;

public static class FiyatUyariEsikleri
{
    public const decimal DegisimOraniSiniri = 0.50m;

    public const decimal BirimFiyatSiniri = 250_000m;

    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    public static bool DegisimBuyukMu(decimal? eskiFiyat, decimal yeniFiyat) =>
        eskiFiyat is > 0 && Math.Abs(yeniFiyat - eskiFiyat.Value) / eskiFiyat.Value > DegisimOraniSiniri;

    public static bool FiyatYuksekMi(decimal yeniFiyat) => yeniFiyat > BirimFiyatSiniri;

    public static bool UyariGerekirMi(decimal? eskiFiyat, decimal yeniFiyat) =>
        eskiFiyat != yeniFiyat && (DegisimBuyukMu(eskiFiyat, yeniFiyat) || FiyatYuksekMi(yeniFiyat));

    public static string? UyariMesaji(string urunAdi, decimal? eskiFiyat, decimal yeniFiyat)
    {
        if (!UyariGerekirMi(eskiFiyat, yeniFiyat))
        {
            return null;
        }
        var nedenler = new List<string>();
        if (DegisimBuyukMu(eskiFiyat, yeniFiyat))
        {
            var oran = Math.Abs(yeniFiyat - eskiFiyat!.Value) / eskiFiyat.Value * 100;
            var yon = yeniFiyat > eskiFiyat ? "artıyor" : "azalıyor";
            nedenler.Add($"fiyat {Para.Metin(eskiFiyat.Value)} → {Para.Metin(yeniFiyat)}, %{oran.ToString("0", Turkce)} {yon} (sınır %{(DegisimOraniSiniri * 100).ToString("0", Turkce)})");
        }
        if (FiyatYuksekMi(yeniFiyat))
        {
            nedenler.Add($"birim fiyat {Para.Metin(yeniFiyat)}, {Para.Metin(BirimFiyatSiniri)} sınırını geçiyor");
        }
        return $"{urunAdi}: {string.Join("; ", nedenler)}.";
    }
}
