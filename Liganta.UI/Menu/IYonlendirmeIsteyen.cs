using Liganta.UI.Ekranlar.StokVeUrunler;

namespace Liganta.UI.Menu;

public interface IYonlendirmeIsteyen
{
    event EventHandler<StokFiltresi>? StokAcilmasiIstendi;

    event EventHandler<string>? EkranAcilmasiIstendi;
}
