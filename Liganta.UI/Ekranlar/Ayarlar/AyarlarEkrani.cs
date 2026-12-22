using Liganta.UI.Uygulama;
using Liganta.UI.Menu;
using Liganta.UI.Ortak;

namespace Liganta.UI.Ekranlar.Ayarlar;

public partial class AyarlarEkrani : UserControl, IEkranKisayollari
{
    private IReadOnlyList<AyarBolumu> _bolumler = [];
    private IServiceProvider? _hizmetler;
    private AltIcerikYoneticisi? _icerik;

    public AyarlarEkrani()
    {
        InitializeComponent();
        BaslikPaneliYerlesimi.Bagla(baslikPaneli);
    }

    public void BolumleriBagla(IReadOnlyList<AyarBolumu> bolumler, IServiceProvider hizmetler)
    {
        ArgumentNullException.ThrowIfNull(bolumler);
        ArgumentNullException.ThrowIfNull(hizmetler);
        _bolumler = bolumler;
        _hizmetler = hizmetler;
        _icerik = new AltIcerikYoneticisi(bolumAlani, hizmetler);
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

    public bool KisayolIsle(Keys tus) => _icerik?.Acik is IEkranKisayollari kisayollar && kisayollar.KisayolIsle(tus);

    private void BolumSecildi(object? gonderen, EventArgs e)
    {
        var sira = bolumListesi.SelectedIndex;
        if (_hizmetler is null || sira < 0 || sira >= _bolumler.Count)
        {
            return;
        }
        _icerik?.Goster(_bolumler[sira].Fabrika);
    }
}
