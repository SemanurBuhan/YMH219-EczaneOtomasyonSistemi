namespace Liganta.Core.Kasalar;

public sealed class KasaHatasi : Exception
{
    public KasaHatasi(string mesaj)
        : base(mesaj)
    {
    }

    public KasaHatasi(string mesaj, Exception icHata)
        : base(mesaj, icHata)
    {
    }
}
