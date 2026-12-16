using System.Globalization;
using Liganta.Core.Urunler;

namespace Liganta.Core.Fiyatlar;

public sealed class FiyatListesiOkuyucu
{
    public const char Ayirici = ';';

    private const NumberStyles FiyatBicimi =
        NumberStyles.AllowLeadingWhite
        | NumberStyles.AllowTrailingWhite
        | NumberStyles.AllowLeadingSign
        | NumberStyles.AllowDecimalPoint;

    private static readonly CultureInfo[] Kulturler = [CultureInfo.GetCultureInfo("tr-TR"), CultureInfo.InvariantCulture];

    public FiyatListesiOkumaSonucu Oku(string metin)
    {
        ArgumentNullException.ThrowIfNull(metin);
        using var okuyucu = new StringReader(metin);
        return Oku(okuyucu);
    }

    public FiyatListesiOkumaSonucu Oku(TextReader okuyucu)
    {
        ArgumentNullException.ThrowIfNull(okuyucu);

        var satirlar = new List<FiyatListesiSatiri>();
        var konumlar = new Dictionary<string, int>(StringComparer.Ordinal);
        var hatalar = new List<FiyatListesiOkumaHatasi>();
        var satirNo = 0;
        var ilkDoluSatir = true;

        string? satir;
        while ((satir = okuyucu.ReadLine()) is not null)
        {
            satirNo++;
            var temiz = satir.Trim().TrimStart('﻿').Trim();
            if (temiz.Length == 0)
            {
                continue;
            }

            var alanlar = temiz.Split(Ayirici).Select(AlanTemizle).ToArray();
            if (ilkDoluSatir)
            {
                ilkDoluSatir = false;
                if (!Barkod.GecerliMi(alanlar[0]))
                {
                    continue;
                }
            }

            var hata = SatirCoz(alanlar, out var fiyatSatiri);
            if (hata is not null || fiyatSatiri is null)
            {
                hatalar.Add(new FiyatListesiOkumaHatasi(satirNo, satir, hata ?? "Satır okunamadı."));
                continue;
            }

            var anahtar = fiyatSatiri.Barkod.Gtin14;
            if (konumlar.TryGetValue(anahtar, out var konum))
            {
                satirlar[konum] = fiyatSatiri;
            }
            else
            {
                konumlar[anahtar] = satirlar.Count;
                satirlar.Add(fiyatSatiri);
            }
        }

        return new FiyatListesiOkumaSonucu(satirlar, hatalar);
    }

    public static decimal? FiyatCoz(string? metin)
    {
        if (string.IsNullOrWhiteSpace(metin))
        {
            return null;
        }
        var temiz = metin.Trim();
        if (temiz.Contains(',') && temiz.Contains('.'))
        {
            return null;
        }
        foreach (var kultur in Kulturler)
        {
            if (decimal.TryParse(temiz, FiyatBicimi, kultur, out var fiyat))
            {
                return fiyat;
            }
        }
        return null;
    }

    private static string? SatirCoz(string[] alanlar, out FiyatListesiSatiri? fiyatSatiri)
    {
        fiyatSatiri = null;
        if (alanlar.Length < 2)
        {
            return $"Satırda en az barkod ve fiyat olmalı; alanlar '{Ayirici}' ile ayrılmalıdır.";
        }

        if (!Barkod.TryOlustur(alanlar[0], out var barkod))
        {
            return $"Barkod geçersiz: '{alanlar[0]}'.";
        }

        var fiyatMetni = alanlar[^1];
        var fiyat = FiyatCoz(fiyatMetni);
        if (fiyat is null)
        {
            return $"Fiyat okunamadı: '{fiyatMetni}'. Örnek: 123,45 ya da 123.45 (binlik ayırıcı kullanılmaz).";
        }
        if (fiyat.Value < 0)
        {
            return "Fiyat negatif olamaz.";
        }

        var urunAdi = alanlar.Length > 2 ? string.Join(Ayirici, alanlar[1..^1]) : null;
        fiyatSatiri = new FiyatListesiSatiri(barkod, fiyat.Value, urunAdi);
        return null;
    }

    private static string AlanTemizle(string alan)
    {
        var temiz = alan.Trim();
        if (temiz.Length >= 2 && temiz[0] == '"' && temiz[^1] == '"')
        {
            temiz = temiz[1..^1].Replace("\"\"", "\"").Trim();
        }
        return temiz;
    }
}
