namespace Liganta.Core.Hastalar;

public sealed record TelefonNumarasi
{
    public const int Uzunluk = 10;

    public string Deger { get; }

    private TelefonNumarasi(string deger)
    {
        Deger = deger;
    }

    public static TelefonNumarasi Olustur(string? metin)
    {
        var rakamlar = new string((metin ?? string.Empty).Where(char.IsAsciiDigit).ToArray());
        if (rakamlar.StartsWith("90", StringComparison.Ordinal) && rakamlar.Length == Uzunluk + 2)
        {
            rakamlar = rakamlar[2..];
        }
        else if (rakamlar.StartsWith('0') && rakamlar.Length == Uzunluk + 1)
        {
            rakamlar = rakamlar[1..];
        }
        if (rakamlar.Length != Uzunluk || rakamlar[0] is '0' or '1')
        {
            throw new HastaHatasi("Telefon numarası geçersiz. Başında 0 olmadan 10 rakam yazın (ör. 532 123 45 67).");
        }
        return new TelefonNumarasi(rakamlar);
    }

    public bool CepMi => Deger[0] == '5';

    public string Bicimli => $"0({Deger[..3]}) {Deger[3..6]} {Deger[6..8]} {Deger[8..]}";

    public string Maskeli => $"0({Deger[..3]}) *** ** {Deger[8..]}";

    public override string ToString() => Bicimli;
}
