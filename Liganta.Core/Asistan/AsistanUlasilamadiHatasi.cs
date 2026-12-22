namespace Liganta.Core.Asistan;

public sealed class AsistanUlasilamadiHatasi : Exception
{
    public AsistanUlasilamadiHatasi(string mesaj, Exception? ic = null)
        : base(mesaj, ic)
    {
    }
}
