namespace Liganta.Core.DisSistemler;

public sealed class MedulaBaglantiHatasi : Exception
{
    public MedulaBaglantiHatasi(string mesaj)
        : base(mesaj)
    {
    }

    public MedulaBaglantiHatasi(string mesaj, Exception? icHata)
        : base(mesaj, icHata)
    {
    }
}
