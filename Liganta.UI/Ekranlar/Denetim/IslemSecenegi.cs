using Liganta.Core.Denetim;

namespace Liganta.UI.Ekranlar.Denetim;

public sealed record IslemSecenegi(DenetimIslemi? Islem, string Ad)
{
    public override string ToString() => Ad;
}
