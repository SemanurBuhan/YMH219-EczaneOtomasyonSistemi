using Liganta.UI.Uygulama;
using Liganta.UI.Menu;
using Microsoft.Extensions.DependencyInjection;
using Liganta.UI.Ortak;

namespace Liganta.UI.Ekranlar.Raporlar;

public partial class RaporlarEkrani : UserControl, IEkranKisayollari
{
    private IReadOnlyList<RaporKaydi> _raporlar = [];
    private IServiceProvider? _hizmetler;
    private AltIcerikYoneticisi? _icerik;

    public RaporlarEkrani()
    {
        InitializeComponent();
        BaslikPaneliYerlesimi.Bagla(baslikPaneli);
    }

    public void RaporlariBagla(IReadOnlyList<RaporKaydi> raporlar, IServiceProvider hizmetler)
    {
        ArgumentNullException.ThrowIfNull(raporlar);
        ArgumentNullException.ThrowIfNull(hizmetler);
        _raporlar = raporlar;
        _hizmetler = hizmetler;
        _icerik = new AltIcerikYoneticisi(raporAlani, hizmetler);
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

    public bool KisayolIsle(Keys tus) => _icerik?.Acik is IEkranKisayollari kisayollar && kisayollar.KisayolIsle(tus);

    private void RaporSecildi(object? gonderen, EventArgs e)
    {
        var sira = raporListesi.SelectedIndex;
        if (_hizmetler is null || sira < 0 || sira >= _raporlar.Count)
        {
            return;
        }
        _icerik?.Goster(_raporlar[sira].Fabrika);
    }
}
