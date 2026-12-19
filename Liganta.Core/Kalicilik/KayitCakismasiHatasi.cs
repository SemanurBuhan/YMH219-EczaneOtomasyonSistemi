namespace Liganta.Core.Kalicilik;

public abstract class KayitCakismasiHatasi : Exception
{
    protected KayitCakismasiHatasi(string mesaj, Exception? icHata)
        : base(mesaj, icHata)
    {
    }
}
