namespace Liganta.Core.Satislar;

public sealed class SatisHatasi : Exception
{
    public SatisHatasi(string mesaj)
        : base(mesaj)
    {
    }

    public SatisHatasi(string mesaj, Exception icHata)
        : base(mesaj, icHata)
    {
    }
}
