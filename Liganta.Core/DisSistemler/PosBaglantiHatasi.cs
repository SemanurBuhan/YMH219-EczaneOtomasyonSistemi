namespace Liganta.Core.DisSistemler;

public sealed class PosBaglantiHatasi : Exception
{
    public PosBaglantiHatasi(string mesaj)
        : base(mesaj)
    {
    }

    public PosBaglantiHatasi(string mesaj, Exception? icHata)
        : base(mesaj, icHata)
    {
    }
}
