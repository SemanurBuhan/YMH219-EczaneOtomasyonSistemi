namespace Liganta.Core.MalKabul;

public sealed class MalKabulSatiriOlayBilgisi : EventArgs
{
    public MalKabulSatiri Satir { get; }

    public MalKabulOzeti Ozet { get; }

    public MalKabulSatiriOlayBilgisi(MalKabulSatiri satir, MalKabulOzeti ozet)
    {
        ArgumentNullException.ThrowIfNull(satir);
        ArgumentNullException.ThrowIfNull(ozet);
        Satir = satir;
        Ozet = ozet;
    }
}
