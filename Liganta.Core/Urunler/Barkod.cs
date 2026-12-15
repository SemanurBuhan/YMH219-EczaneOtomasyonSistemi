using System.Diagnostics.CodeAnalysis;

namespace Liganta.Core.Urunler;

public sealed class Barkod : IEquatable<Barkod>
{
    private static readonly int[] GecerliUzunluklar = [8, 12, 13, 14];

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

    private static string? HataBul(string deger)
    {
        if (deger.Length == 0)
        {
            return "Barkod boş olamaz.";
        }
        if (!SadeceRakamMi(deger))
        {
            return $"Barkod yalnızca rakamlardan oluşmalıdır: '{deger}'.";
        }
        if (Array.IndexOf(GecerliUzunluklar, deger.Length) < 0)
        {
            return $"Barkod 8, 12, 13 ya da 14 haneli olmalıdır; girilen değer {deger.Length} haneli.";
        }
        var beklenen = KontrolHanesiHesapla(deger[..^1]);
        if (deger[^1] - '0' != beklenen)
        {
            return $"Barkodun kontrol hanesi hatalı: '{deger}'. Son hane {beklenen} olmalıydı.";
        }
        return null;
    }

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
