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
    private bool _dar;
    private int _kaydirma;
    private string _ipucuMetni = string.Empty;

    public const int GenisGenislik = 248;

    public const int DarGenislik = 68;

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

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Dar
    {
        get => _dar;
        set
        {
            if (_dar == value)
            {
                return;
            }
            _dar = value;
            _kaydirma = 0;
            Width = Ol(value ? DarGenislik : GenisGenislik);
            Invalidate();
        }
    }

    public int IstenenGenislik(bool dar) => Ol(dar ? DarGenislik : GenisGenislik);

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

    private sealed record Yerlesim(List<Satir> Satirlar, Rectangle Marka, Rectangle AltCizgi, Rectangle Avatar, Rectangle Cikis, Rectangle OgeAlani, int IcerikYuksekligi);

    private Yerlesim YerlesimiHesapla()
    {
        var genislik = Width;
        var yanBosluk = _dar ? Ol(10) : Ol(14);
        var amblem = Ol(Simgeler.AmblemBoyutu);
        var marka = new Rectangle(_dar ? (genislik - amblem) / 2 : yanBosluk + Ol(6), Ol(18), amblem, amblem);
        var ogeUst = Ol(18) + Ol(36) + Ol(18);

        Rectangle avatar;
        Rectangle cikis;
        Rectangle altCizgi;
        if (_dar)
        {
            var avatarY = Height - Ol(16) - Ol(34);
            avatar = new Rectangle((genislik - Ol(34)) / 2, avatarY, Ol(34), Ol(34));
            cikis = new Rectangle((genislik - Ol(30)) / 2, avatarY - Ol(8) - Ol(30), Ol(30), Ol(30));
            altCizgi = new Rectangle(yanBosluk, cikis.Top - Ol(10), genislik - 2 * yanBosluk, 1);
        }
        else
        {
            var avatarY = Height - Ol(20) - Ol(34);
            avatar = new Rectangle(yanBosluk + Ol(10), avatarY, Ol(34), Ol(34));
            altCizgi = new Rectangle(yanBosluk, avatarY - Ol(12), genislik - 2 * yanBosluk, 1);
            cikis = new Rectangle(genislik - yanBosluk - Ol(10) - Ol(30), avatarY + (Ol(34) - Ol(30)) / 2, Ol(30), Ol(30));
        }
        var ogeAlani = Rectangle.FromLTRB(0, ogeUst - Ol(6), genislik, Math.Max(ogeUst, altCizgi.Top - Ol(6)));

        var satirlar = new List<Satir>();
        var ogeGenisligi = genislik - 2 * yanBosluk;
        var y = ogeUst;
        var ilkGrup = true;
        foreach (var grup in _gruplar)
        {
            if (!ilkGrup)
            {
                y += _dar ? Ol(6) : Ol(18);
            }
            ilkGrup = false;
            if (_dar)
            {
                satirlar.Add(new Satir(new Rectangle(yanBosluk + Ol(8), y, ogeGenisligi - Ol(16), 1), string.Empty, null));
                y += Ol(8);
            }
            else
            {
                satirlar.Add(new Satir(new Rectangle(yanBosluk + Ol(10), y, ogeGenisligi - Ol(10), Ol(20)), grup.Baslik, null));
                y += Ol(24) + Ol(2);
            }
            foreach (var oge in grup.Ogeler)
            {
                satirlar.Add(new Satir(new Rectangle(yanBosluk, y, ogeGenisligi, Ol(40)), null, oge));
                y += Ol(40) + Ol(2);
            }
        }
        var icerik = y - ogeUst;
        var enFazla = Math.Max(0, icerik - (ogeAlani.Bottom - ogeUst));
        _kaydirma = Math.Clamp(_kaydirma, 0, enFazla);
        if (_kaydirma > 0)
        {
            satirlar = satirlar.Select(s => s with { Alan = s.Alan with { Y = s.Alan.Y - _kaydirma } }).ToList();
        }
        return new Yerlesim(satirlar, marka, altCizgi, avatar, cikis, ogeAlani, icerik);
    }

    private int EnFazlaKaydirma(Yerlesim yerlesim) =>
        Math.Max(0, yerlesim.IcerikYuksekligi - (yerlesim.OgeAlani.Bottom - (yerlesim.OgeAlani.Top + Ol(6))));

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        var yerlesim = YerlesimiHesapla();
        var enFazla = EnFazlaKaydirma(yerlesim);
        if (enFazla == 0)
        {
            return;
        }
        var yeni = Math.Clamp(_kaydirma - Math.Sign(e.Delta) * Ol(42), 0, enFazla);
        if (yeni != _kaydirma)
        {
            _kaydirma = yeni;
            Invalidate();
        }
    }

    protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
    {
        base.SetBoundsCore(x, y, IstenenGenislik(_dar), height, specified | BoundsSpecified.Width);
    }

    protected override void ScaleControl(SizeF factor, BoundsSpecified specified)
    {
        base.ScaleControl(factor, specified & ~BoundsSpecified.Width);
        Width = IstenenGenislik(_dar);
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        Width = IstenenGenislik(_dar);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Width = IstenenGenislik(_dar);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        Invalidate();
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
        var durum = g.Save();
        g.SetClip(yerlesim.OgeAlani);
        foreach (var satir in yerlesim.Satirlar.Where(s => s.Oge is null))
        {
            if (_dar)
            {
                using var ayirac = new Pen(_renkler.Cizgi);
                g.DrawLine(ayirac, satir.Alan.Left, satir.Alan.Top, satir.Alan.Right, satir.Alan.Top);
            }
            else
            {
                MetinCiz(g, satir.Etiket!, YaziTipi(YaziBoyutu.EnAzPiksel, false), satir.Alan, _renkler.GrupEtiketi);
            }
        }
        foreach (var satir in yerlesim.Satirlar.Where(s => s.Oge is not null && !ReferenceEquals(s.Oge, _secili)))
        {
            OgeCiz(g, satir.Alan, satir.Oge!, false, ReferenceEquals(satir.Oge, _ustunde));
        }
        foreach (var satir in yerlesim.Satirlar.Where(s => s.Oge is not null && ReferenceEquals(s.Oge, _secili)))
        {
            OgeCiz(g, satir.Alan, satir.Oge!, true, false);
        }
        g.Restore(durum);
        var enFazla = EnFazlaKaydirma(yerlesim);
        if (enFazla > 0)
        {
            var alanYuk = yerlesim.OgeAlani.Height;
            var tutamakYuk = Math.Max(Ol(24), alanYuk * alanYuk / (alanYuk + enFazla));
            var tutamakY = yerlesim.OgeAlani.Top + (alanYuk - tutamakYuk) * _kaydirma / enFazla;
            using var tutamak = new SolidBrush(Color.FromArgb(110, _renkler.IkincilYazi));
            using var yol = YuvarlakDikdortgen(new Rectangle(Width - Ol(6), tutamakY, Ol(4), tutamakYuk), Ol(2));
            g.FillPath(tutamak, yol);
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
        if (_dar)
        {
            return;
        }
        var metinX = alan.Right + Ol(10);
        var metinGenisligi = Width - metinX - Ol(14);
        var ust = alan.Top + (alan.Height - Ol(36)) / 2;
        MetinCiz(g, _markaAdi, YaziTipi(15, true), new Rectangle(metinX, ust, metinGenisligi, Ol(20)), _renkler.Vurgu);
        MetinCiz(g, _markaAciklamasi, YaziTipi(YaziBoyutu.EnAzPiksel, false), new Rectangle(metinX, ust + Ol(20), metinGenisligi, Ol(20)), _renkler.IkincilYazi);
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
        var simgeX = _dar ? alan.Left + (alan.Width - simgeBoyutu) / 2 : alan.Left + Ol(10);
        g.DrawImage(simge, new Rectangle(simgeX, alan.Top + (alan.Height - simgeBoyutu) / 2, simgeBoyutu, simgeBoyutu));
        if (_dar)
        {
            return;
        }

        var sagKenar = alan.Right - Ol(10);
        var metinSol = alan.Left + Ol(10) + simgeBoyutu + Ol(11);
        if (oge.KisayolMetni is { } kisayol)
        {
            var kisayolFontu = YaziTipi(YaziBoyutu.EnAzPiksel, false);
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
        MetinCiz(g, BasHarfler(_kullaniciAdi), YaziTipi(YaziBoyutu.EnAzPiksel, true), yerlesim.Avatar, _renkler.Vurgu, ortala: true);

        if (!_dar)
        {
            var metinSol = yerlesim.Avatar.Right + Ol(10);
            var metinGenisligi = Math.Max(0, yerlesim.Cikis.Left - metinSol);
            MetinCiz(g, _kullaniciAdi, YaziTipi(14, true), new Rectangle(metinSol, yerlesim.Avatar.Top - Ol(1), metinGenisligi, Ol(20)), _renkler.Vurgu);
            MetinCiz(g, _kullaniciRolu, YaziTipi(YaziBoyutu.EnAzPiksel, false), new Rectangle(metinSol, yerlesim.Avatar.Top + Ol(19), metinGenisligi, Ol(20)), _renkler.IkincilYazi);
        }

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

    private Rectangle KullaniciAlani(Yerlesim yerlesim) => _dar
        ? yerlesim.Avatar
        : new(yerlesim.Avatar.Left, yerlesim.Avatar.Top, Math.Max(0, yerlesim.Cikis.Left - yerlesim.Avatar.Left), yerlesim.Avatar.Height);

    private static KenarMenuOgesi? OgeBul(Yerlesim yerlesim, Point nokta) =>
        yerlesim.OgeAlani.Contains(nokta) ? yerlesim.Satirlar.FirstOrDefault(s => s.Oge is not null && s.Alan.Contains(nokta))?.Oge : null;

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var yerlesim = YerlesimiHesapla();
        var yeniOge = OgeBul(yerlesim, e.Location);
        var cikis = yerlesim.Cikis.Contains(e.Location);
        var kullanici = KullaniciAlani(yerlesim).Contains(e.Location);
        if (!ReferenceEquals(yeniOge, _ustunde) || cikis != _cikisUstunde || kullanici != _kullaniciUstunde)
        {
            _ustunde = yeniOge;
            _cikisUstunde = cikis;
            _kullaniciUstunde = kullanici;
            Cursor = yeniOge is not null || cikis || kullanici ? Cursors.Hand : Cursors.Default;
            var ipucu = cikis ? "Oturumu kapat"
                : kullanici ? (_dar ? $"{_kullaniciAdi} ({_kullaniciRolu}) · Parolamı değiştir" : "Parolamı değiştir")
                : _dar && yeniOge is not null ? (yeniOge.KisayolMetni is { } k ? $"{yeniOge.Etiket} ({k})" : yeniOge.Etiket)
                : string.Empty;
            if (ipucu != _ipucuMetni)
            {
                _ipucuMetni = ipucu;
                _ipucu.SetToolTip(this, ipucu);
            }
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
        if (OgeBul(yerlesim, e.Location) is { } oge)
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
