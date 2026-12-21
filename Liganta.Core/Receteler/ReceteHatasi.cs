namespace Liganta.Core.Receteler;

public sealed class ReceteHatasi : Exception
{
    public ReceteHatasi(string mesaj)
        : base(mesaj)
    {
    }

    public ReceteHatasi(string mesaj, Exception? icHata)
        : base(mesaj, icHata)
    {
    }
}
