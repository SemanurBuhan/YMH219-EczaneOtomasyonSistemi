namespace Liganta.Core.Kurulum;

public sealed class SirDeposuHatasi : Exception
{
    public SirDeposuHatasi(string mesaj, Exception? icHata = null)
        : base(mesaj, icHata)
    {
    }
}
