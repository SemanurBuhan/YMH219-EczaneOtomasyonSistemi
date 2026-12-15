namespace Liganta.Core.Stok.Hatalar;

public abstract class StokHatasi : Exception
{
    protected StokHatasi(string mesaj)
        : base(mesaj)
    {
    }

    protected StokHatasi(string mesaj, Exception? icHata)
        : base(mesaj, icHata)
    {
    }
}
