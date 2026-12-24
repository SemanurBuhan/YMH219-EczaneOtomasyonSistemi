using DevExpress.XtraEditors;
using Liganta.UI.Menu;
using Liganta.UI.Tema;

namespace Liganta.UI.Ortak;

public sealed class SekmeliEkran : UserControl, IEnAzYukseklikBildiren, IEkranKisayollari
{
    private readonly TemaYoneticisi _tema;
    private readonly LabelControl _baslik = new() { AutoSizeMode = LabelAutoSizeMode.None };
    private readonly List<(SimpleButton Dugme, Func<Control> Fabrika)> _sekmeler = [];
    private Control? _bolum;
    private SimpleButton? _secili;
    private bool _yerlesiyor;

    public SekmeliEkran(TemaYoneticisi tema, string baslik, IReadOnlyList<(string Ad, Func<Control> Fabrika)> bolumler)
    {
        ArgumentNullException.ThrowIfNull(tema);
        ArgumentNullException.ThrowIfNull(bolumler);
        ArgumentOutOfRangeException.ThrowIfZero(bolumler.Count);
        _tema = tema;
        Name = "SekmeliEkran";
        _baslik.Text = baslik;
        Size = new Size(1000, 700);
        _baslik.Appearance.Font = new Font("Segoe UI Variable Display", 18F, FontStyle.Bold);
        _baslik.Appearance.Options.UseFont = true;
        Controls.Add(_baslik);
        foreach (var (ad, fabrika) in bolumler)
        {
            var dugme = new SimpleButton { Text = ad, Visible = bolumler.Count > 1 };
            dugme.Click += (_, _) => BolumAc(dugme, fabrika);
            _sekmeler.Add((dugme, fabrika));
            Controls.Add(dugme);
        }
        _tema.TemaDegisti += TemaDegisti;
        BolumAc(_sekmeler[0].Dugme, _sekmeler[0].Fabrika);
    }

    public bool KisayolIsle(Keys tus) => _bolum is IEkranKisayollari kisayollar && kisayollar.KisayolIsle(tus);

    public int EnAzYukseklik(int genislik) => Yerlestir(genislik, 0, false);

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (_yerlesiyor || _sekmeler is null)
        {
            return;
        }
        _yerlesiyor = true;
        try
        {
            Yerlestir(ClientSize.Width, ClientSize.Height, true);
        }
        finally
        {
            _yerlesiyor = false;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _tema.TemaDegisti -= TemaDegisti;
        }
        base.Dispose(disposing);
    }

    private void BolumAc(SimpleButton dugme, Func<Control> fabrika)
    {
        if (_secili == dugme)
        {
            return;
        }
        var yeni = fabrika();
        if (_bolum is { } eski)
        {
            Controls.Remove(eski);
            eski.Dispose();
        }
        _secili = dugme;
        _bolum = yeni;
        Controls.Add(yeni);
        RenkleriUygula();
        PerformLayout();
        Parent?.PerformLayout();
    }

    private int Yerlestir(int genislik, int yukseklik, bool uygula)
    {
        var kenar = Olcu.Ol(this, 32);
        var icGen = Math.Max(Olcu.Ol(this, 240), genislik - 2 * kenar);
        var y = Olcu.Ol(this, 20);
        var baslikYuk = Olcu.SatirYuksekligi(Olcu.Yazi(_baslik));
        Koy(_baslik, uygula, kenar, y, icGen, baslikYuk);
        y += baslikYuk + Olcu.Ol(this, 8);
        if (_sekmeler.Count > 1)
        {
            var x = 0;
            var dugmeYuk = 0;
            foreach (var (dugme, _) in _sekmeler)
            {
                var g = Olcu.DugmeGenisligi(dugme);
                dugmeYuk = Olcu.DugmeYuksekligi(dugme);
                if (x > 0 && x + g > icGen)
                {
                    x = 0;
                    y += dugmeYuk + Olcu.Ol(this, 6);
                }
                Koy(dugme, uygula, kenar + x, y, g, dugmeYuk);
                x += g + Olcu.Ol(this, 6);
            }
            y += dugmeYuk + Olcu.Ol(this, 14);
        }
        var altBosluk = Olcu.Ol(this, 24);
        var enAz = _bolum is IEnAzYukseklikBildiren bildiren ? bildiren.EnAzYukseklik(icGen) : Olcu.Ol(this, 300);
        var bolumYuk = Math.Max(enAz, yukseklik - y - altBosluk);
        if (_bolum is not null)
        {
            Koy(_bolum, uygula, kenar, y, icGen, bolumYuk);
        }
        return y + enAz + altBosluk;
    }

    private static void Koy(Control kontrol, bool uygula, int x, int y, int genislik, int yukseklik)
    {
        if (uygula)
        {
            kontrol.SetBounds(x, y, Math.Max(1, genislik), Math.Max(1, yukseklik));
        }
    }

    private void TemaDegisti(object? gonderen, EventArgs e) => RenkleriUygula();

    private void RenkleriUygula()
    {
        _baslik.Appearance.ForeColor = _tema.Etkin.Baslik;
        _baslik.Appearance.Options.UseForeColor = true;
        foreach (var (dugme, _) in _sekmeler)
        {
            dugme.Appearance.Options.UseFont = true;
            dugme.Appearance.FontStyleDelta = dugme == _secili ? FontStyle.Bold : FontStyle.Regular;
            dugme.ButtonStyle = dugme == _secili ? DevExpress.XtraEditors.Controls.BorderStyles.Default : DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        }
    }
}
