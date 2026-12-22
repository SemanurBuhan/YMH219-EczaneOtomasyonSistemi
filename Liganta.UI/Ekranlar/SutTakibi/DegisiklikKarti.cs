using DevExpress.XtraEditors;
using Liganta.Core.Sut.Takip;
using Liganta.UI.Ortak;
using Liganta.UI.Tema;

namespace Liganta.UI.Ekranlar.SutTakibi;

public sealed class DegisiklikKarti : SutKarti
{
    public const string OzetNotu = "Örnek duyuru. Özet programla birlikte gelir; onaylamadan önce asıl metni okuyarak doğrulayın.";

    private readonly LabelControl _baslik = Etiket(boyut: 12F, stil: FontStyle.Bold);
    private readonly LabelControl _kaynak = Etiket();
    private readonly LabelControl _neDegisti = Etiket();
    private readonly LabelControl _kimiEtkiler = Etiket();
    private readonly LabelControl _neZaman = Etiket();
    private readonly LabelControl _not = Etiket();
    private readonly LabelControl _kural = Etiket();
    private readonly SimpleButton _onayla = new() { Text = "Kuralı onayla" };
    private readonly SimpleButton _asilMetin = new() { Text = "Asıl metni aç" };
    private readonly SimpleButton _kuralHatali = new() { Text = "Kural hatalı" };
    private readonly bool _kararVerebilir;
    private Rectangle _ozetAlani;
    private Rectangle _kuralAlani;
    private TemaPaleti? _palet;

    public DegisiklikKarti(BekleyenSutDegisikligi degisiklik, bool kararVerebilir)
    {
        ArgumentNullException.ThrowIfNull(degisiklik);
        Degisiklik = degisiklik;
        _kararVerebilir = kararVerebilir;
        var duyuru = degisiklik.Duyuru;
        Name = "DegisiklikKarti";
        _baslik.Text = duyuru.Baslik;
        _kaynak.Text = $"{duyuru.KaynakAdi}, {SutKuralMetni.Tarih(duyuru.YayinTarihi)}";
        _neDegisti.Text = "Ne değişti: " + duyuru.NeDegisti;
        _kimiEtkiler.Text = "Kimi etkiler: " + duyuru.KimiEtkiler;
        _neZaman.Text = $"Ne zaman: {SutKuralMetni.Tarih(duyuru.YururlukTarihi)} ve sonrasında karşılanan reçeteler.";
        _not.Text = OzetNotu;
        _kural.Text = "Kurala dönüşmüş hali (örnek kural): " + SutKuralMetni.KuralaDonusmusHali(degisiklik.Taslak);
        _onayla.Click += (_, _) => OnayIstendi?.Invoke(this, EventArgs.Empty);
        _asilMetin.Click += (_, _) => AsilMetinIstendi?.Invoke(this, EventArgs.Empty);
        _kuralHatali.Click += (_, _) => KuralHataliIstendi?.Invoke(this, EventArgs.Empty);
        _onayla.Visible = _kuralHatali.Visible = kararVerebilir;
        Controls.AddRange([_baslik, _kaynak, _neDegisti, _kimiEtkiler, _neZaman, _not, _kural, _onayla, _asilMetin, _kuralHatali]);
    }

    public BekleyenSutDegisikligi Degisiklik { get; }

    public event EventHandler? OnayIstendi;

    public event EventHandler? AsilMetinIstendi;

    public event EventHandler? KuralHataliIstendi;

    public void Kilitle(bool kilitli)
    {
        _onayla.Enabled = _kuralHatali.Enabled = !kilitli;
    }

    public override int Yerlestir(int genislik, bool uygula)
    {
        var ic = Ol(18);
        var icGen = Math.Max(Ol(120), genislik - 2 * ic);
        var y = ic;
        var kaynakGen = Olcu.Genislik(_kaynak) + Ol(4);
        if (kaynakGen + Ol(160) <= icGen)
        {
            var baslikGen = icGen - kaynakGen - Ol(12);
            var baslikAlt = MetinKoy(_baslik, uygula, ic, y, baslikGen);
            var kaynakYuk = Olcu.Yukseklik(_kaynak, kaynakGen);
            Koy(_kaynak, uygula, ic + icGen - kaynakGen, y + Math.Max(0, Olcu.SatirYuksekligi(Olcu.Yazi(_baslik)) - kaynakYuk), kaynakGen, kaynakYuk);
            y = baslikAlt;
        }
        else
        {
            y = MetinKoy(_baslik, uygula, ic, y, icGen);
            y = MetinKoy(_kaynak, uygula, ic, y, icGen);
        }
        y += Ol(10);

        var kutuIc = Ol(12);
        var kutuGen = icGen - 2 * kutuIc;
        var kutuUst = y;
        y += kutuIc;
        y = MetinKoy(_neDegisti, uygula, ic + kutuIc, y, kutuGen) + Ol(2);
        y = MetinKoy(_kimiEtkiler, uygula, ic + kutuIc, y, kutuGen) + Ol(2);
        y = MetinKoy(_neZaman, uygula, ic + kutuIc, y, kutuGen) + Ol(4);
        y = MetinKoy(_not, uygula, ic + kutuIc, y, kutuGen) + kutuIc;
        if (uygula)
        {
            _ozetAlani = new Rectangle(ic, kutuUst, icGen, y - kutuUst);
        }
        y += Ol(10);

        var kuralUst = y;
        y = MetinKoy(_kural, uygula, ic + kutuIc, y + Ol(10), kutuGen) + Ol(10);
        if (uygula)
        {
            _kuralAlani = new Rectangle(ic, kuralUst, icGen, y - kuralUst);
        }
        y += Ol(14);

        List<SimpleButton> dugmeler = _kararVerebilir ? [_onayla, _asilMetin, _kuralHatali] : [_asilMetin];
        y = DugmeleriDiz(dugmeler, uygula, ic, y, icGen);
        return y + ic;
    }

    public override void RenkleriUygula(TemaPaleti palet)
    {
        base.RenkleriUygula(palet);
        _palet = palet;
        Renk(_baslik, palet.Baslik, palet.Yuzey);
        Renk(_kaynak, palet.IkincilMetin, palet.Yuzey);
        foreach (var etiket in new[] { _neDegisti, _kimiEtkiler, _neZaman })
        {
            Renk(etiket, palet.Metin, palet.IkinciYuzey);
        }
        Renk(_not, palet.IkincilMetin, palet.IkinciYuzey);
        Renk(_kural, palet.Metin, palet.Yuzey);
        AnaDugmeBicimi.Uygula(_onayla, palet);
        var risk = palet.Durum(DurumRengi.Risk).Yazi;
        _kuralHatali.Appearance.ForeColor = risk;
        _kuralHatali.Appearance.Options.UseForeColor = true;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (_palet is null)
        {
            return;
        }
        using (var dolgu = new SolidBrush(_palet.IkinciYuzey))
        {
            e.Graphics.FillRectangle(dolgu, _ozetAlani);
        }
        using var kalem = new Pen(_palet.Cizgi) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dash };
        e.Graphics.DrawRectangle(kalem, _kuralAlani.X, _kuralAlani.Y, _kuralAlani.Width - 1, _kuralAlani.Height - 1);
    }
}
