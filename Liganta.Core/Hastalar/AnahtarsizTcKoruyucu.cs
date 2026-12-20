namespace Liganta.Core.Hastalar;

public sealed class AnahtarsizTcKoruyucu : ITcKoruyucu
{
    private static HastaHatasi Hata() =>
        new("TC kimlik numarası şifreleme anahtarı tanımlı değil. README'deki User Secrets komutuyla anahtarı ekleyin; o zamana kadar TC'siz hasta kaydedilebilir.");

    public string Ozet(TcKimlikNo tc) => throw Hata();

    public string Sifrele(TcKimlikNo tc) => throw Hata();

    public TcKimlikNo Coz(string sifreli) => throw Hata();
}
