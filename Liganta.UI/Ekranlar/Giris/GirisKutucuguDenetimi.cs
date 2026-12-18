using System.ComponentModel;
using System.Drawing.Drawing2D;
using Liganta.UI.Tema;

namespace Liganta.UI.Ekranlar.Giris;

public sealed class GirisKutucuguDenetimi : Control
{
    private TemaPaleti _palet = TemaPaleti.Aydinlik;
    private bool _secili;
    private bool _ustunde;

    public GirisKutucuguDenetimi()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        Size = new Size(124, 122);
        Cursor = Cursors.Hand;
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string BasHarfler { get; set; } = string.Empty;

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Ad { get; set; } = string.Empty;

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Alt { get; set; } = string.Empty;

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? Veri { get; set; }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Secili
    {
        get => _secili;
        set
        {
            _secili = value;
            Invalidate();
        }
    }

    public void PaletiUygula(TemaPaleti palet)
    {
        _palet = palet;
        Invalidate();
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        _ustunde = true;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _ustunde = false;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? _palet.SayfaZemini);
        var alan = new Rectangle(1, 1, Width - 3, Height - 3);
        using (var yol = Yuvarlak(alan, 12))
        using (var dolgu = new SolidBrush(_palet.Yuzey))
        using (var kalem = new Pen(_secili ? _palet.AnaDugme : _ustunde ? _palet.IkincilMetin : _palet.Cizgi, _secili ? 2.5f : 1f))
        {
            g.FillPath(dolgu, yol);
            g.DrawPath(kalem, yol);
        }
        var avatar = new Rectangle((Width - 40) / 2, 14, 40, 40);
        using (var dolgu = new SolidBrush(_secili ? _palet.AnaDugme : _palet.SayfaZemini))
        {
            g.FillEllipse(dolgu, avatar);
        }
        var yaziTipi = Font;
        using var kalin = new Font(yaziTipi, FontStyle.Bold);
        using var kucuk = new Font(yaziTipi.FontFamily, yaziTipi.Size * 0.85f);
        var bayrak = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;
        TextRenderer.DrawText(g, BasHarfler, kalin, avatar, _secili ? Color.White : _palet.Baslik, bayrak);
        var adYuksekligi = kalin.Height + 6;
        var altYuksekligi = kucuk.Height + 6;
        TextRenderer.DrawText(g, Ad, kalin, new Rectangle(6, 58, Width - 12, adYuksekligi), _palet.Baslik, bayrak);
        TextRenderer.DrawText(g, Alt, kucuk, new Rectangle(6, 58 + adYuksekligi, Width - 12, altYuksekligi), _palet.IkincilMetin, bayrak);
    }

    private static GraphicsPath Yuvarlak(Rectangle alan, int yaricap)
    {
        var yol = new GraphicsPath();
        var cap = yaricap * 2;
        yol.AddArc(alan.Left, alan.Top, cap, cap, 180, 90);
        yol.AddArc(alan.Right - cap, alan.Top, cap, cap, 270, 90);
        yol.AddArc(alan.Right - cap, alan.Bottom - cap, cap, cap, 0, 90);
        yol.AddArc(alan.Left, alan.Bottom - cap, cap, cap, 90, 90);
        yol.CloseFigure();
        return yol;
    }
}
