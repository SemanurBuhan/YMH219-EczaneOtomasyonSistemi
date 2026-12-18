using Liganta.UI.Menu;

namespace Liganta.UI.Ekranlar.Ayarlar;

public partial class AyarlarEkrani : UserControl, IEkranKisayollari
{
    private IReadOnlyList<AyarBolumu> _bolumler = [];
    private IServiceProvider? _hizmetler;
    private Control? _acikBolum;

    public AyarlarEkrani()
    {
        InitializeComponent();
    }

    public void BolumleriBagla(IReadOnlyList<AyarBolumu> bolumler, IServiceProvider hizmetler)
    {
        ArgumentNullException.ThrowIfNull(bolumler);
        ArgumentNullException.ThrowIfNull(hizmetler);
        _bolumler = bolumler;
        _hizmetler = hizmetler;
        bolumListesi.Items.Clear();
        foreach (var bolum in bolumler)
        {
            bolumListesi.Items.Add(bolum.Baslik);
        }
        if (bolumler.Count > 0)
        {
            bolumListesi.SelectedIndex = 0;
        }
    }

    public bool KisayolIsle(Keys tus) => _acikBolum is IEkranKisayollari kisayollar && kisayollar.KisayolIsle(tus);

    private void BolumSecildi(object? gonderen, EventArgs e)
    {
        var sira = bolumListesi.SelectedIndex;
        if (_hizmetler is null || sira < 0 || sira >= _bolumler.Count)
        {
            return;
        }
        BolumuKapat();
        _acikBolum = _bolumler[sira].Fabrika(_hizmetler);
        _acikBolum.Dock = DockStyle.Fill;
        bolumAlani.Controls.Add(_acikBolum);
    }

    private void BolumuKapat()
    {
        if (_acikBolum is null)
        {
            return;
        }
        bolumAlani.Controls.Remove(_acikBolum);
        _acikBolum.Dispose();
        _acikBolum = null;
    }
}
