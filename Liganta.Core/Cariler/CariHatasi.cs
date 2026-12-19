namespace Liganta.Core.Cariler;

public sealed class CariHatasi : Exception
{
    public CariHatasi(string mesaj)
        : base(mesaj)
    {
    }

    public CariHatasi(string mesaj, Exception icHata)
        : base(mesaj, icHata)
    {
    }
}
