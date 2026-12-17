using System.Diagnostics.CodeAnalysis;

namespace Liganta.Core.Urunler;

public sealed class Barkod : IEquatable<Barkod>
{
    private static readonly int[] Uzunluklar = [8, 12, 13, 14];

    public static IReadOnlyList<int> GecerliUzunluklar { get; } = Array.AsReadOnly(Uzunluklar);

    public string Deger { get; }

    public string Gtin14 => Deger.PadLeft(14, '0');

    public Barkod(string deger)
    {
        ArgumentNullException.ThrowIfNull(deger);
        var temiz = deger.Trim();
        var hata = HataBul(temiz);
        if (hata is not null)
        {
            throw new ArgumentException(hata, nameof(deger));
        }
        Deger = temiz;
    }

    public static int KontrolHanesiHesapla(string kontrolHanesizRakamlar)
    {
        ArgumentNullException.ThrowIfNull(kontrolHanesizRakamlar);
        if (kontrolHanesizRakamlar.Length == 0 || !SadeceRakamMi(kontrolHanesizRakamlar))
        {
            throw new ArgumentException("Kontrol hanesi için yalnızca rakamlardan oluşan, boş olmayan bir değer gerekir.", nameof(kontrolHanesizRakamlar));
        }

        var toplam = 0;
        var carpanUc = true;
        for (var i = kontrolHanesizRakamlar.Length - 1; i >= 0; i--)
        {
            var rakam = kontrolHanesizRakamlar[i] - '0';
            toplam += carpanUc ? rakam * 3 : rakam;
            carpanUc = !carpanUc;
        }
        return (10 - toplam % 10) % 10;
    }

    public static bool GecerliMi([NotNullWhen(true)] string? deger) => deger is not null && HataBul(deger.Trim()) is null;

    public static bool TryOlustur([NotNullWhen(true)] string? deger, [NotNullWhen(true)] out Barkod? barkod)
    {
        if (GecerliMi(deger))
        {
            barkod = new Barkod(deger);
            return true;
        }
        barkod = null;
        return false;
    }

    public static BarkodSorunu SorunBul(string? deger)
    {
        if (deger is null)
        {
            return BarkodSorunu.Bos;
        }
        var temiz = deger.Trim();
        if (temiz.Length == 0)
        {
            return BarkodSorunu.Bos;
        }
        if (!SadeceRakamMi(temiz))
        {
            return BarkodSorunu.RakamDisiKarakter;
        }
        if (Array.IndexOf(Uzunluklar, temiz.Length) < 0)
        {
            return BarkodSorunu.GecersizUzunluk;
        }
        if (temiz[^1] - '0' != KontrolHanesiHesapla(temiz[..^1]))
        {
            return BarkodSorunu.KontrolHanesiHatali;
        }
        return BarkodSorunu.Yok;
    }

    private static string? HataBul(string deger) => SorunBul(deger) switch
    {
        BarkodSorunu.Yok => null,
        BarkodSorunu.Bos => "Barkod boş olamaz.",
        BarkodSorunu.RakamDisiKarakter => $"Barkod yalnızca rakamlardan oluşmalıdır: '{deger}'.",
        BarkodSorunu.GecersizUzunluk => $"Barkod 8, 12, 13 ya da 14 haneli olmalıdır; girilen değer {deger.Length} haneli.",
        _ => $"Barkodun kontrol hanesi hatalı: '{deger}'. Son hane {KontrolHanesiHesapla(deger[..^1])} olmalıydı."
    };

    private static bool SadeceRakamMi(string deger)
    {
        foreach (var karakter in deger)
        {
            if (karakter is < '0' or > '9')
            {
                return false;
            }
        }
        return true;
    }

    public bool Equals(Barkod? diger) => diger is not null && Deger == diger.Deger;

    public override bool Equals(object? obj) => obj is Barkod diger && Equals(diger);

    public override int GetHashCode() => Deger.GetHashCode(StringComparison.Ordinal);

    public static bool operator ==(Barkod? sol, Barkod? sag) => sol is null ? sag is null : sol.Equals(sag);

    public static bool operator !=(Barkod? sol, Barkod? sag) => !(sol == sag);

    public override string ToString() => Deger;
}
