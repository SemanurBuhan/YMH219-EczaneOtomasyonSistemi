namespace Liganta.Core.Hastalar;

public sealed class HastaHatasi : Exception
{
    public HastaHatasi(string mesaj)
        : base(mesaj)
    {
    }
}
