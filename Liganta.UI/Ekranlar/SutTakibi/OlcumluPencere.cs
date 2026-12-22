using DevExpress.XtraEditors;
using Liganta.UI.Ortak;

namespace Liganta.UI.Ekranlar.SutTakibi;

public abstract class OlcumluPencere : XtraForm
{
    private readonly List<(Control Kontrol, Func<int, int> Yukseklik)> _satirlar = [];
    private readonly List<SimpleButton> _dugmeler = [];
    private readonly int _genislik;
    private bool _yerlesiyor;

    protected OlcumluPencere(string baslik, int genislik)
    {
        Text = baslik;
        _genislik = genislik;
        AutoScaleMode = AutoScaleMode.None;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
    }

    protected int Ol(int piksel) => Olcu.Ol(this, piksel);

    protected LabelControl EtiketEkle(string metin, FontStyle stil = FontStyle.Regular)
    {
        var etiket = new LabelControl { Text = metin, AutoSizeMode = LabelAutoSizeMode.None };
        etiket.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        if (stil != FontStyle.Regular)
        {
            etiket.Appearance.Font = new Font(etiket.Font, stil);
            etiket.Appearance.Options.UseFont = true;
        }
        SatirEkle(etiket, g => Olcu.Yukseklik(etiket, g));
        return etiket;
    }

    protected T SatirEkle<T>(T kontrol, Func<int, int> yukseklik) where T : Control
    {
        _satirlar.Add((kontrol, yukseklik));
        Controls.Add(kontrol);
        return kontrol;
    }

    protected T KutuEkle<T>(T kutu) where T : BaseEdit => SatirEkle(kutu, _ => Math.Max(Ol(32), Olcu.SatirYuksekligi(Olcu.Yazi(kutu)) + Ol(12)));

    protected SimpleButton DugmeEkle(string metin, DialogResult sonuc)
    {
        var dugme = new SimpleButton { Text = metin, DialogResult = sonuc };
        _dugmeler.Add(dugme);
        Controls.Add(dugme);
        return dugme;
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        Yerlestir();
    }

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        Yerlestir();
    }

    protected void Yerlestir()
    {
        if (_yerlesiyor)
        {
            return;
        }
        _yerlesiyor = true;
        try
        {
            var kenar = Ol(20);
            var genislik = Ol(_genislik);
            var icGen = genislik - 2 * kenar;
            var y = kenar;
            foreach (var (kontrol, yukseklik) in _satirlar)
            {
                if (!kontrol.Visible && kontrol.IsHandleCreated)
                {
                    continue;
                }
                var h = yukseklik(icGen);
                kontrol.SetBounds(kenar, y, icGen, h);
                y += h + (kontrol is LabelControl ? Ol(4) : Ol(12));
            }
            y += Ol(4);
            var x = kenar + icGen;
            var dugmeYuk = _dugmeler.Select(Olcu.DugmeYuksekligi).DefaultIfEmpty(0).Max();
            foreach (var dugme in Enumerable.Reverse(_dugmeler))
            {
                var g = Olcu.DugmeGenisligi(dugme);
                x -= g;
                dugme.SetBounds(x, y, g, dugmeYuk);
                x -= Ol(8);
            }
            ClientSize = new Size(genislik, y + dugmeYuk + kenar);
        }
        finally
        {
            _yerlesiyor = false;
        }
    }

    protected bool Uyar(string metin)
    {
        XtraMessageBox.Show(this, metin, "Liganta", MessageBoxButtons.OK, MessageBoxIcon.Information);
        return false;
    }
}
