namespace Liganta.Data.YerelSunucu;

public sealed class YerelSunucuHatasi : Exception
{
    public YerelSunucuHatasi(string mesaj, Exception? icHata = null)
        : base(mesaj, icHata)
    {
    }
}
