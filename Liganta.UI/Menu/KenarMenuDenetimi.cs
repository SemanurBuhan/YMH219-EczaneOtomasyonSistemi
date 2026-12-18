using System.ComponentModel;
using System.Drawing.Drawing2D;
using DevExpress.Utils.Svg;
using DevExpress.XtraEditors;
using Liganta.UI.Kaynaklar;
using Liganta.UI.Tema;

namespace Liganta.UI.Menu;

public sealed class KenarMenuDenetimi : Control
{
    private const string SimgeVarsayilanRengi = "#CFE0DA";

    private readonly List<KenarMenuGrubu> _gruplar = [];
    private readonly Dictionary<(string Svg, int Renk, int Boyut), Image> _simgeler = [];
    private readonly Dictionary<(float Boyut, bool Kalin, int Dpi), Font> _yaziTipleri = [];
    private readonly ToolTip _ipucu = new();
    private KenarMenuRenkleri _renkler = KenarMenuRenkleri.Uret(TemaPaleti.Aydinlik);
    private KenarMenuOgesi? _secili;
    private KenarMenuOgesi? _ustunde;
    private bool _cikisUstunde;
    private bool _kullaniciUstunde;
    private string _markaAdi = "Liganta";
    private string _markaAciklamasi = string.Empty;
    private string _kullaniciAdi = string.Empty;
    private string _kullaniciRolu = string.Empty;
    private Image? _markaSimgesi;
    private int _markaSimgesiBoyutu;

    public KenarMenuDenetimi()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.UserPaint |
            ControlStyles.ResizeRedraw,
            true);
        SetStyle(ControlStyles.Selectable, false);
        Size = new Size(248, 800);
    }

    public event EventHandler<KenarMenuOgesi>? OgeTiklandi;

    public event EventHandler? OturumuKapatTiklandi;

    public event EventHandler? KullaniciTiklandi;

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public KenarMenuOgesi? SeciliOge
    {
        get => _secili;
        set
        {
            if (!ReferenceEquals(_secili, value))
            {
                _secili = value;
                Invalidate();
            }
        }
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<KenarMenuGrubu> Gruplar => _gruplar;

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public KenarMenuRenkleri Renkler
    {
        get => _renkler;
        set
        {
            _renkler = value;
            BackColor = value.Zemin;
            Invalidate();
        }
    }

    public void MarkaBilgisiniAyarla(string ad, string aciklama)
    {
        _markaAdi = ad;
        _markaAciklamasi = aciklama;
        Invalidate();
    }

    public void KullaniciBilgisiniAyarla(string adSoyad, string rol)
    {
        _kullaniciAdi = adSoyad;
        _kullaniciRolu = rol;
        Invalidate();
    }

    public void OgeleriKur(IEnumerable<KenarMenuGrubu> gruplar)
    {
        ArgumentNullException.ThrowIfNull(gruplar);
        _gruplar.Clear();
        _gruplar.AddRange(gruplar);
        _secili = null;
        _ustunde = null;
        Invalidate();
    }

    public KenarMenuOgesi? OgeBul(object anahtar) =>
        _gruplar.SelectMany(g => g.Ogeler).FirstOrDefault(o => Equals(o.Anahtar, anahtar));

    private int Ol(float piksel) => (int)Math.Round(piksel * DeviceDpi / 96f);

    private Font YaziTipi(float piksel, bool kalin)
    {
        var anahtar = (piksel, kalin, DeviceDpi);
        if (!_yaziTipleri.TryGetValue(anahtar, out var yazi))
        {
            var aile = WindowsFormsSettings.DefaultFont.FontFamily;
            yazi = new Font(aile, piksel * DeviceDpi / 96f, kalin ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
            _yaziTipleri[anahtar] = yazi;
        }
        return yazi;
    }

    private sealed record Satir(Rectangle Alan, string? Etiket, KenarMenuOgesi? Oge);

    private sealed record Yerlesim(List<Satir> Satirlar, Rectangle Marka, Rectangle AltCizgi, Rectangle Avatar, Rectangle Cikis);

    private Yerlesim YerlesimiHesapla()
    {
        var genislik = Width;
        var yanBosluk = Ol(14);
        var y = Ol(18);
        var marka = new Rectangle(yanBosluk + Ol(6), y, Ol(Simgeler.AmblemBoyutu), Ol(Simgeler.AmblemBoyutu));
        y += Ol(36) + Ol(18);

        var satirlar = new List<Satir>();
        var ogeGenisligi = genislik - 2 * yanBosluk;
        var ilkGrup = true;
        foreach (var grup in _gruplar)
        {
            if (!ilkGrup)
            {
                y += Ol(18);
            }
            ilkGrup = false;
            satirlar.Add(new Satir(new Rectangle(yanBosluk + Ol(10), y, ogeGenisligi - Ol(10), Ol(17)), grup.Baslik, null));
            y += Ol(21) + Ol(2);
            foreach (var oge in grup.Ogeler)
            {
                satirlar.Add(new Satir(new Rectangle(yanBosluk, y, ogeGenisligi, Ol(40)), null, oge));
                y += Ol(40) + Ol(2);
            }
        }

        var avatarY = Height - Ol(20) - Ol(34);
        var avatar = new Rectangle(yanBosluk + Ol(10), avatarY, Ol(34), Ol(34));
        var altCizgi = new Rectangle(yanBosluk, avatarY - Ol(12), genislik - 2 * yanBosluk, 1);
        var cikis = new Rectangle(genislik - yanBosluk - Ol(10) - Ol(30), avatarY + (Ol(34) - Ol(30)) / 2, Ol(30), Ol(30));
        return new Yerlesim(satirlar, marka, altCizgi, avatar, cikis);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(_renkler.Zemin);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        var yerlesim = YerlesimiHesapla();

        MarkaCiz(g, yerlesim.Marka);
        foreach (var satir in yerlesim.Satirlar.Where(s => s.Oge is null))
        {
            MetinCiz(g, satir.Etiket!, YaziTipi(12, false), satir.Alan, _renkler.GrupEtiketi);
        }
        foreach (var satir in yerlesim.Satirlar.Where(s => s.Oge is not null && !ReferenceEquals(s.Oge, _secili)))
        {
            OgeCiz(g, satir.Alan, satir.Oge!, false, ReferenceEquals(satir.Oge, _ustunde));
        }
        foreach (var satir in yerlesim.Satirlar.Where(s => s.Oge is not null && ReferenceEquals(s.Oge, _secili)))
        {
            OgeCiz(g, satir.Alan, satir.Oge!, true, false);
        }

        using (var kalem = new Pen(_renkler.Cizgi))
        {
            g.DrawLine(kalem, yerlesim.AltCizgi.Left, yerlesim.AltCizgi.Top, yerlesim.AltCizgi.Right, yerlesim.AltCizgi.Top);
        }
        KullaniciCiz(g, yerlesim);
    }

    private void MarkaCiz(Graphics g, Rectangle alan)
    {
        if (_markaSimgesi is null || _markaSimgesiBoyutu != alan.Width)
        {
            _markaSimgesi?.Dispose();
            _markaSimgesi = Simgeler.CerceveliAmblem(alan.Width);
            _markaSimgesiBoyutu = alan.Width;
        }
        g.DrawImage(_markaSimgesi, alan);
        var metinX = alan.Right + Ol(10);
        var metinGenisligi = Width - metinX - Ol(14);
        var ust = alan.Top + (alan.Height - Ol(36)) / 2;
        MetinCiz(g, _markaAdi, YaziTipi(15, true), new Rectangle(metinX, ust, metinGenisligi, Ol(20)), _renkler.Vurgu);
        MetinCiz(g, _markaAciklamasi, YaziTipi(12.5f, false), new Rectangle(metinX, ust + Ol(19), metinGenisligi, Ol(17)), _renkler.IkincilYazi);
    }

    private void OgeCiz(Graphics g, Rectangle alan, KenarMenuOgesi oge, bool secili, bool ustunde)
    {
        var yaziRengi = secili ? _renkler.SecimYazisi : _renkler.OgeYazisi;
        if (secili)
        {
            using var yol = SekmeYolu(alan, Ol(10), Ol(12));
            using var firca = new SolidBrush(_renkler.SecimZemini);
            g.FillPath(firca, yol);
        }
        else if (ustunde)
        {
            using var yol = YuvarlakDikdortgen(alan, Ol(10));
            using var firca = new SolidBrush(_renkler.OgeUstunde);
            g.FillPath(firca, yol);
        }

        var simgeBoyutu = Ol(19);
        var simge = SimgeAl(oge.SvgMetni, yaziRengi, simgeBoyutu);
        g.DrawImage(simge, new Rectangle(alan.Left + Ol(10), alan.Top + (alan.Height - simgeBoyutu) / 2, simgeBoyutu, simgeBoyutu));

        var sagKenar = alan.Right - Ol(10);
        var metinSol = alan.Left + Ol(10) + simgeBoyutu + Ol(11);
        if (oge.KisayolMetni is { } kisayol)
        {
            var kisayolFontu = YaziTipi(11.5f, false);
            var olcu = TextRenderer.MeasureText(g, kisayol, kisayolFontu, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding);
            var kutu = new Rectangle(sagKenar - olcu.Width - Ol(10), alan.Top + (alan.Height - Ol(20)) / 2, olcu.Width + Ol(10), Ol(20));
            using (var yol = YuvarlakDikdortgen(kutu, Ol(5)))
            using (var kalem = new Pen(secili ? _renkler.SecimKisayolu : _renkler.KisayolCercevesi))
            {
                g.DrawPath(kalem, yol);
            }
            MetinCiz(g, kisayol, kisayolFontu, kutu, secili ? _renkler.SecimYazisi : _renkler.IkincilYazi, ortala: true);
            sagKenar = kutu.Left - Ol(6);
        }
        MetinCiz(g, oge.Etiket, YaziTipi(14, secili), new Rectangle(metinSol, alan.Top, Math.Max(0, sagKenar - metinSol), alan.Height), yaziRengi);
    }

    private void KullaniciCiz(Graphics g, Yerlesim yerlesim)
    {
        using (var firca = new SolidBrush(_renkler.AvatarZemini))
        {
            g.FillEllipse(firca, yerlesim.Avatar);
        }
        MetinCiz(g, BasHarfler(_kullaniciAdi), YaziTipi(13, true), yerlesim.Avatar, _renkler.Vurgu, ortala: true);

        var metinSol = yerlesim.Avatar.Right + Ol(10);
        var metinGenisligi = Math.Max(0, yerlesim.Cikis.Left - metinSol);
        MetinCiz(g, _kullaniciAdi, YaziTipi(14, true), new Rectangle(metinSol, yerlesim.Avatar.Top - Ol(1), metinGenisligi, Ol(20)), _renkler.Vurgu);
        MetinCiz(g, _kullaniciRolu, YaziTipi(12.5f, false), new Rectangle(metinSol, yerlesim.Avatar.Top + Ol(18), metinGenisligi, Ol(17)), _renkler.IkincilYazi);

        if (_cikisUstunde)
        {
            using var yol = YuvarlakDikdortgen(yerlesim.Cikis, Ol(8));
            using var firca = new SolidBrush(_renkler.OgeUstunde);
            g.FillPath(firca, yol);
        }
        var boyut = Ol(18);
        var simge = SimgeAl(MenuSimgeleri.OturumuKapat, _cikisUstunde ? _renkler.Vurgu : _renkler.IkincilYazi, boyut);
        g.DrawImage(simge, new Rectangle(
            yerlesim.Cikis.Left + (yerlesim.Cikis.Width - boyut) / 2,
            yerlesim.Cikis.Top + (yerlesim.Cikis.Height - boyut) / 2,
            boyut,
            boyut));
    }

    private static string BasHarfler(string adSoyad)
    {
        var parcalar = adSoyad.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return parcalar.Length switch
        {
            0 => string.Empty,
            1 => parcalar[0][..1].ToUpper(),
            _ => (parcalar[0][..1] + parcalar[^1][..1]).ToUpper()
        };
    }

    private static void MetinCiz(Graphics g, string metin, Font yazi, Rectangle alan, Color renk, bool ortala = false)
    {
        var bayraklar = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
        bayraklar |= ortala ? TextFormatFlags.HorizontalCenter : TextFormatFlags.Left;
        TextRenderer.DrawText(g, metin, yazi, alan, renk, bayraklar);
    }

    private Image SimgeAl(string svg, Color renk, int boyut)
    {
        var anahtar = (svg, renk.ToArgb(), boyut);
        if (!_simgeler.TryGetValue(anahtar, out var resim))
        {
            var metin = svg.Replace(SimgeVarsayilanRengi, $"#{renk.R:X2}{renk.G:X2}{renk.B:X2}");
            resim = SimgeCiz(Simgeler.MetindenSvg(metin), new Size(boyut, boyut));
            _simgeler[anahtar] = resim;
        }
        return resim;
    }

    private static Image SimgeCiz(SvgImage svg, Size boyut)
    {
        using var akis = new MemoryStream();
        svg.Save(akis);
        akis.Position = 0;
        return SvgBitmap.FromStream(akis).Render(boyut, null);
    }

    private static GraphicsPath YuvarlakDikdortgen(Rectangle alan, int yaricap)
    {
        var yol = new GraphicsPath();
        var cap = yaricap * 2;
        yol.AddArc(alan.Left, alan.Top, cap, cap, 180, 90);
        yol.AddArc(alan.Right - cap - 1, alan.Top, cap, cap, 270, 90);
        yol.AddArc(alan.Right - cap - 1, alan.Bottom - cap - 1, cap, cap, 0, 90);
        yol.AddArc(alan.Left, alan.Bottom - cap - 1, cap, cap, 90, 90);
        yol.CloseFigure();
        return yol;
    }

    private GraphicsPath SekmeYolu(Rectangle alan, int yaricap, int bukum)
    {
        var yol = new GraphicsPath();
        var cap = yaricap * 2;
        var sag = Width;
        var ust = alan.Top;
        var alt = alan.Bottom;
        yol.AddArc(alan.Left, ust, cap, cap, 180, 90);
        yol.AddLine(alan.Left + yaricap, ust, sag - bukum, ust);
        yol.AddArc(sag - 2 * bukum, ust - 2 * bukum, 2 * bukum, 2 * bukum, 90, -90);
        yol.AddLine(sag, ust - bukum, sag, alt + bukum);
        yol.AddArc(sag - 2 * bukum, alt, 2 * bukum, 2 * bukum, 0, -90);
        yol.AddLine(sag - bukum, alt, alan.Left + yaricap, alt);
        yol.AddArc(alan.Left, alt - cap, cap, cap, 90, 90);
        yol.CloseFigure();
        return yol;
    }

    private static Rectangle KullaniciAlani(Yerlesim yerlesim) =>
        new(yerlesim.Avatar.Left, yerlesim.Avatar.Top, Math.Max(0, yerlesim.Cikis.Left - yerlesim.Avatar.Left), yerlesim.Avatar.Height);

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var yerlesim = YerlesimiHesapla();
        var yeniOge = yerlesim.Satirlar.FirstOrDefault(s => s.Oge is not null && s.Alan.Contains(e.Location))?.Oge;
        var cikis = yerlesim.Cikis.Contains(e.Location);
        var kullanici = KullaniciAlani(yerlesim).Contains(e.Location);
        if (!ReferenceEquals(yeniOge, _ustunde) || cikis != _cikisUstunde || kullanici != _kullaniciUstunde)
        {
            _ustunde = yeniOge;
            _cikisUstunde = cikis;
            _kullaniciUstunde = kullanici;
            Cursor = yeniOge is not null || cikis || kullanici ? Cursors.Hand : Cursors.Default;
            _ipucu.SetToolTip(this, cikis ? "Oturumu kapat" : kullanici ? "Parolamı değiştir" : string.Empty);
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_ustunde is not null || _cikisUstunde || _kullaniciUstunde)
        {
            _ustunde = null;
            _cikisUstunde = false;
            _kullaniciUstunde = false;
            Invalidate();
        }
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (e.Button != MouseButtons.Left)
        {
            return;
        }
        var yerlesim = YerlesimiHesapla();
        if (yerlesim.Cikis.Contains(e.Location))
        {
            OturumuKapatTiklandi?.Invoke(this, EventArgs.Empty);
            return;
        }
        if (KullaniciAlani(yerlesim).Contains(e.Location))
        {
            KullaniciTiklandi?.Invoke(this, EventArgs.Empty);
            return;
        }
        if (yerlesim.Satirlar.FirstOrDefault(s => s.Oge is not null && s.Alan.Contains(e.Location))?.Oge is { } oge)
        {
            OgeTiklandi?.Invoke(this, oge);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            foreach (var resim in _simgeler.Values)
            {
                resim.Dispose();
            }
            foreach (var yazi in _yaziTipleri.Values)
            {
                yazi.Dispose();
            }
            _markaSimgesi?.Dispose();
            _ipucu.Dispose();
        }
        base.Dispose(disposing);
    }
}
