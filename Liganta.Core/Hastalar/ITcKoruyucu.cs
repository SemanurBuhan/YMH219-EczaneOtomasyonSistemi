namespace Liganta.Core.Hastalar;

public interface ITcKoruyucu
{
    string Ozet(TcKimlikNo tc);

    string Sifrele(TcKimlikNo tc);

    TcKimlikNo Coz(string sifreli);
}
