using Liganta.Core.Arayuzler;

namespace Liganta.Core.Kimlik;

public sealed class HerkeseIzinVerenYetkiDenetleyici : IYetkiDenetleyici
{
    public static HerkeseIzinVerenYetkiDenetleyici Ornek { get; } = new();

    private HerkeseIzinVerenYetkiDenetleyici()
    {
    }

    public bool YetkisiVarMi(Yetki yetki) => true;

    public void Gerektir(Yetki yetki)
    {
    }
}
