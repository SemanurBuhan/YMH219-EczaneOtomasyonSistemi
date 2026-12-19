namespace Liganta.Core.Hastalar;

public sealed record TcKimlikNo
{
    public const int Uzunluk = 11;

    public string Deger { get; }

    private TcKimlikNo(string deger)
    {
        Deger = deger;
    }

    public static TcKimlikNo Olustur(string? metin) =>
        TryOlustur(metin, out var tc, out var sorun) ? tc! : throw new HastaHatasi(sorun!);

    public static bool TryOlustur(string? metin, out TcKimlikNo? tc, out string? sorun)
    {
        tc = null;
        var temiz = (metin ?? string.Empty).Replace(" ", string.Empty).Trim();
        if (temiz.Length != Uzunluk || !temiz.All(char.IsAsciiDigit))
        {
            sorun = $"TC kimlik numarası {Uzunluk} rakam olmalı.";
            return false;
        }
        if (temiz[0] == '0')
        {
            sorun = "TC kimlik numarası 0 ile başlamaz.";
            return false;
        }
        if (!AlgoritmayaUyarMi(temiz))
        {
            sorun = "TC kimlik numarası geçersiz; rakamlardan biri yanlış yazılmış olabilir. Kimlikten tekrar kontrol edin.";
            return false;
        }
        sorun = null;
        tc = new TcKimlikNo(temiz);
        return true;
    }

    public static bool GecerliMi(string? metin) => TryOlustur(metin, out _, out _);

    private static bool AlgoritmayaUyarMi(string tc)
    {
        Span<int> r = stackalloc int[Uzunluk];
        for (var i = 0; i < Uzunluk; i++)
        {
            r[i] = tc[i] - '0';
        }
        var tekler = r[0] + r[2] + r[4] + r[6] + r[8];
        var ciftler = r[1] + r[3] + r[5] + r[7];
        var onuncu = ((tekler * 7 - ciftler) % 10 + 10) % 10;
        if (r[9] != onuncu)
        {
            return false;
        }
        var ilkOnToplami = tekler + ciftler + r[9];
        return r[10] == ilkOnToplami % 10;
    }

    public string Maskeli => $"{Deger[..3]}******{Deger[^2..]}";

    public override string ToString() => Maskeli;
}
