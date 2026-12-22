using System.Drawing.Drawing2D;
using Liganta.Core.Asistan;
using Liganta.UI.Ortak;
using Liganta.UI.Tema;

namespace Liganta.UI.Asistan;

public sealed class AsistanMesajListesi : Control
{
    public const string HedefMetni = "Beni oraya götür";

    public const string BekliyorMetni = "Yanıt hazırlanıyor…";

    public const int EnFazlaBalon = 40;

    private const TextFormatFlags Sarmali = TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.TextBoxControl;

    private readonly TemaYoneticisi _tema;
    private readonly List<AsistanBalonu> _balonlar = [];
    private readonly List<(Rectangle Alan, ProgramEkrani Hedef)> _dugmeler = [];
    private Font? _kalinYazi;
    private Font? _kucukYazi;
    private bool _bekliyor;
    private int _ustundeki = -1;

    public AsistanMesajListesi(TemaYoneticisi tema)
    {
        ArgumentNullException.ThrowIfNull(tema);
        _tema = tema;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        Font = new Font("Segoe UI Variable Text", 10f);
    }

    public event EventHandler<ProgramEkrani>? HedefIstendi;

    public int BalonSayisi => _balonlar.Count;

    public IReadOnlyList<AsistanBalonu> Balonlar => _balonlar.AsReadOnly();

    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool Bekliyor
    {
        get => _bekliyor;
        set
        {
            if (_bekliyor == value)
            {
                return;
            }
            _bekliyor = value;
            Invalidate();
        }
    }

    private Font KalinYazi => _kalinYazi ??= new Font(Font, FontStyle.Bold);

    private Font KucukYazi => _kucukYazi ??= new Font(Font.FontFamily, Font.Size - 1f);

    private int Ol(int piksel) => Olcu.Ol(this, piksel);

    private static int Olc(string metin, Font yazi, int genislik) =>
        TextRenderer.MeasureText(metin, yazi, new Size(Math.Max(1, genislik), int.MaxValue), Sarmali).Height;

    public void Ekle(AsistanBalonu balon)
    {
        ArgumentNullException.ThrowIfNull(balon);
        _balonlar.Add(balon);
        if (_balonlar.Count > EnFazlaBalon)
        {
            _balonlar.RemoveRange(0, _balonlar.Count - EnFazlaBalon);
        }
        Invalidate();
    }

    public void Temizle()
    {
        _balonlar.Clear();
        _dugmeler.Clear();
        Invalidate();
    }

    public int IstenenYukseklik(int genislik) => Ciz(null, Math.Max(Ol(120), genislik));

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(_tema.Etkin.Yuzey);
        _dugmeler.Clear();
        Ciz(e.Graphics, Width);
    }

    private int Ciz(Graphics? g, int genislik)
    {
        var palet = _tema.Etkin;
        var ic = Ol(12);
        var aralik = Ol(10);
        var y = 0;
        foreach (var balon in _balonlar)
        {
            y += balon.KullaniciMi ? KullaniciCiz(g, balon, genislik, y, ic) : YanitCiz(g, balon, genislik, y, ic);
            y += aralik;
        }
        if (_bekliyor)
        {
            var yuk = Olcu.SatirYuksekligi(Font);
            if (g is not null)
            {
                TextRenderer.DrawText(g, BekliyorMetni, Font, new Rectangle(0, y, genislik, yuk), palet.IkincilMetin, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
            }
            y += yuk + aralik;
        }
        return Math.Max(0, y - aralik);
    }

    private int KullaniciCiz(Graphics? g, AsistanBalonu balon, int genislik, int y, int ic)
    {
        var palet = _tema.Etkin;
        var enGenis = Math.Max(Ol(80), (int)(genislik * 0.85));
        var metinGen = Math.Min(enGenis - 2 * ic, Olcu.Genislik(balon.Metin, Font) + Ol(4));
        metinGen = Math.Max(Ol(20), metinGen);
        var metinYuk = Olc(balon.Metin, Font, metinGen);
        var alan = new Rectangle(genislik - metinGen - 2 * ic - 1, y, metinGen + 2 * ic, metinYuk + 2 * Ol(8));
        if (g is not null)
        {
            Yuvarlak(g, alan, palet.AnaDugme, null);
            TextRenderer.DrawText(g, balon.Metin, Font, new Rectangle(alan.X + ic, alan.Y + Ol(8), metinGen, metinYuk), Color.White, Sarmali);
        }
        return alan.Height;
    }

    private int YanitCiz(Graphics? g, AsistanBalonu balon, int genislik, int y, int ic)
    {
        var palet = _tema.Etkin;
        var metinGen = Math.Max(Ol(40), genislik - 2 * ic - 1);
        var baslangic = y;
        y += ic;
        var metinYuk = Olc(balon.Metin, Font, metinGen);
        var cizimler = new List<Action<Graphics>>();
        var metinY = y;
        cizimler.Add(gr => TextRenderer.DrawText(gr, balon.Metin, Font, new Rectangle(ic, metinY, metinGen, metinYuk), palet.Metin, Sarmali));
        y += metinYuk;
        if (balon.Maddeler.Count > 0)
        {
            y += Ol(4);
            var onekGen = Olcu.Genislik(balon.Numarali ? $"{balon.Maddeler.Count}." : "•", Font) + Ol(6);
            for (var i = 0; i < balon.Maddeler.Count; i++)
            {
                var onek = balon.Numarali ? $"{i + 1}." : "•";
                var madde = balon.Maddeler[i];
                var maddeGen = Math.Max(Ol(30), metinGen - onekGen);
                var maddeYuk = Olc(madde, Font, maddeGen);
                var maddeY = y;
                cizimler.Add(gr =>
                {
                    TextRenderer.DrawText(gr, onek, Font, new Rectangle(ic, maddeY, onekGen, maddeYuk), palet.IkincilMetin, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                    TextRenderer.DrawText(gr, madde, Font, new Rectangle(ic + onekGen, maddeY, maddeGen, maddeYuk), palet.Metin, Sarmali);
                });
                y += maddeYuk + Ol(2);
            }
        }
        if (balon.Not is { } not)
        {
            y += Ol(4);
            var notYuk = Olc(not, KucukYazi, metinGen);
            var notY = y;
            cizimler.Add(gr => TextRenderer.DrawText(gr, not, KucukYazi, new Rectangle(ic, notY, metinGen, notYuk), palet.IkincilMetin, Sarmali));
            y += notYuk;
        }
        if (balon.Hedef is { } hedef)
        {
            y += Ol(8);
            var dugmeYuk = Olcu.SatirYuksekligi(KalinYazi) + Ol(12);
            var dugme = new Rectangle(ic, y, Math.Min(metinGen, Olcu.Genislik(HedefMetni, KalinYazi) + Ol(28)), dugmeYuk);
            var sira = _dugmeler.Count;
            cizimler.Add(gr =>
            {
                _dugmeler.Add((dugme, hedef));
                var ustunde = sira == _ustundeki;
                var zemin = ustunde ? SvgPaletiUretici.Karistir(palet.Asistan, Color.Black, 0.08) : palet.Asistan;
                Yuvarlak(gr, dugme, zemin, null);
                TextRenderer.DrawText(gr, HedefMetni, KalinYazi, dugme, Color.FromArgb(0x12, 0x33, 0x2F), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
            });
            y += dugmeYuk;
        }
        if (balon.KaynakMetni is { } kaynak)
        {
            y += Ol(8);
            var kaynakYuk = Olc(kaynak, KucukYazi, metinGen);
            var kaynakY = y;
            cizimler.Add(gr => TextRenderer.DrawText(gr, kaynak, KucukYazi, new Rectangle(ic, kaynakY, metinGen, kaynakYuk), palet.IkincilMetin, Sarmali));
            y += kaynakYuk;
        }
        y += ic;
        if (g is not null)
        {
            Yuvarlak(g, new Rectangle(0, baslangic, genislik - 1, y - baslangic), palet.IkinciYuzey, palet.Cizgi);
            foreach (var ciz in cizimler)
            {
                ciz(g);
            }
        }
        return y - baslangic;
    }

    private void Yuvarlak(Graphics g, Rectangle alan, Color zemin, Color? cerceve)
    {
        var yaricap = Ol(10);
        using var yol = new GraphicsPath();
        yol.AddArc(alan.X, alan.Y, yaricap, yaricap, 180, 90);
        yol.AddArc(alan.Right - yaricap, alan.Y, yaricap, yaricap, 270, 90);
        yol.AddArc(alan.Right - yaricap, alan.Bottom - yaricap, yaricap, yaricap, 0, 90);
        yol.AddArc(alan.X, alan.Bottom - yaricap, yaricap, yaricap, 90, 90);
        yol.CloseFigure();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var firca = new SolidBrush(zemin))
        {
            g.FillPath(firca, yol);
        }
        if (cerceve is { } renk)
        {
            using var kalem = new Pen(renk);
            g.DrawPath(kalem, yol);
        }
        g.SmoothingMode = SmoothingMode.None;
    }

    private int DugmeBul(Point nokta) => _dugmeler.FindIndex(d => d.Alan.Contains(nokta));

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var bulunan = DugmeBul(e.Location);
        Cursor = bulunan >= 0 ? Cursors.Hand : Cursors.Default;
        if (bulunan != _ustundeki)
        {
            _ustundeki = bulunan;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_ustundeki >= 0)
        {
            _ustundeki = -1;
            Invalidate();
        }
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (e.Button == MouseButtons.Left && DugmeBul(e.Location) is var bulunan && bulunan >= 0)
        {
            HedefIstendi?.Invoke(this, _dugmeler[bulunan].Hedef);
        }
    }

    protected override void OnFontChanged(EventArgs e)
    {
        _kalinYazi?.Dispose();
        _kalinYazi = null;
        _kucukYazi?.Dispose();
        _kucukYazi = null;
        base.OnFontChanged(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _kalinYazi?.Dispose();
            _kucukYazi?.Dispose();
        }
        base.Dispose(disposing);
    }
}
