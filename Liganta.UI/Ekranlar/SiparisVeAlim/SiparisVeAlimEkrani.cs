using Liganta.UI.Ekranlar.MalKabul;
using Liganta.UI.Menu;

namespace Liganta.UI.Ekranlar.SiparisVeAlim;

public partial class SiparisVeAlimEkrani : UserControl, IEkranKisayollari
{
    private MalKabulEkrani? _malKabul;

    public SiparisVeAlimEkrani()
    {
        InitializeComponent();
    }

    public void MalKabulBagla(MalKabulEkrani malKabul)
    {
        ArgumentNullException.ThrowIfNull(malKabul);
        _malKabul = malKabul;
        malKabul.SekmeIciGorunumunuAyarla();
        malKabul.Dock = DockStyle.Fill;
        sekmeMalKabul.Controls.Add(malKabul);
    }

    public void MalKabulSekmesiniAc()
    {
        sekmeler.SelectedTabPage = sekmeMalKabul;
        _malKabul?.OkutmayaOdaklan();
    }

    public bool KisayolIsle(Keys tus) => sekmeler.SelectedTabPage == sekmeMalKabul && _malKabul?.KisayolIsle(tus) == true;
}
