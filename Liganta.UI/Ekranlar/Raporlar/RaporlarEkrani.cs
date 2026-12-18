using Liganta.UI.Menu;
using Microsoft.Extensions.DependencyInjection;

namespace Liganta.UI.Ekranlar.Raporlar;

public partial class RaporlarEkrani : UserControl, IEkranKisayollari
{
    private IReadOnlyList<RaporKaydi> _raporlar = [];
    private IServiceProvider? _hizmetler;
    private Control? _acikRapor;

    public RaporlarEkrani()
    {
        InitializeComponent();
    }

    public void RaporlariBagla(IReadOnlyList<RaporKaydi> raporlar, IServiceProvider hizmetler)
    {
        ArgumentNullException.ThrowIfNull(raporlar);
        ArgumentNullException.ThrowIfNull(hizmetler);
        _raporlar = raporlar;
        _hizmetler = hizmetler;
        var gruplar = raporlar.Select(r => r.Grup).Distinct().ToList();
        grupEtiketi.Text = gruplar.Count == 1 ? gruplar[0] : "Raporlar";
        raporListesi.Items.Clear();
        foreach (var rapor in raporlar)
        {
            raporListesi.Items.Add(rapor.Baslik);
        }
        if (raporlar.Count > 0)
        {
            raporListesi.SelectedIndex = 0;
        }
    }

    public bool KisayolIsle(Keys tus) => _acikRapor is IEkranKisayollari kisayollar && kisayollar.KisayolIsle(tus);

    private void RaporSecildi(object? gonderen, EventArgs e)
    {
        var sira = raporListesi.SelectedIndex;
        if (_hizmetler is null || sira < 0 || sira >= _raporlar.Count)
        {
            return;
        }
        RaporuKapat();
        var rapor = _raporlar[sira];
        _acikRapor = rapor.Fabrika(_hizmetler);
        _acikRapor.Dock = DockStyle.Fill;
        raporAlani.Controls.Add(_acikRapor);
    }

    private void RaporuKapat()
    {
        if (_acikRapor is null)
        {
            return;
        }
        raporAlani.Controls.Remove(_acikRapor);
        _acikRapor.Dispose();
        _acikRapor = null;
    }
}
