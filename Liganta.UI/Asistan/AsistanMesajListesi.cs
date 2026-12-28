using System.Drawing.Drawing2D;
using DevExpress.Utils.Svg;
using Liganta.Core.Asistan;
using Liganta.UI.Kaynaklar;
using Liganta.UI.Ortak;
using Liganta.UI.Tema;
using Liganta.UI.UstCubuk;

namespace Liganta.UI.Asistan;

public sealed class AsistanMesajListesi : Control
{
    public const string HedefMetni = "Beni oraya götür";

    public const string BekliyorMetni = "Yanıt hazırlanıyor…";

    public const int EnFazlaBalon = 40;

    private const TextFormatFlags Sarmali = TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.TextBoxControl;

    private const int EnUzunAkis = 2300;

    private const int EnKisaAkis = 300;

    private const int KelimeBasinaSure = 70;

    private const int NoktaDongusu = 900;

    private const int EnFazlaOnbellek = 4;

    private readonly TemaYoneticisi _tema;
    private readonly List<AsistanBalonu> _balonlar = [];
    private readonly Dictionary<(int Genislik, int Dpi), BalonYerlesimi[]> _yerlesimler = [];
    private readonly System.Windows.Forms.Timer _zamanlayici = new() { Interval = 30 };
    private Font? _kalinYazi;
    private Font? _kucukYazi;
    private Bitmap? _simge;
    private (TemaPaleti Palet, int Dpi)? _simgeAnahtari;
    private TaskCompletionSource? _akisSonu;
    private long _akisBaslangici;
    private int _akisSuresi;
    private int _toplamKelime;
    private int _gorunenKelime;
    private bool _bekliyor;
    private bool _tiklamaYutuldu;
    private int _ustundeki = -1;

    public AsistanMesajListesi(TemaYoneticisi tema)
    {
        ArgumentNullException.ThrowIfNull(tema);
        _tema = tema;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        Font = new Font("Segoe UI Variable Text", 10f);
        _zamanlayici.Tick += (_, _) => Ilerle();
    }

    public event EventHandler<ProgramEkrani>? HedefIstendi;

    public int BalonSayisi => _balonlar.Count;

    public IReadOnlyList<AsistanBalonu> Balonlar => _balonlar.AsReadOnly();

    public bool AkiyorMu => _akisSonu is not null;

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
            AccessibleDescription = value ? BekliyorMetni : null;
            ZamanlayiciyiAyarla();
            Invalidate();
        }
    }

    private Font KalinYazi => _kalinYazi ??= new Font(Font, FontStyle.Bold);

    private Font KucukYazi => _kucukYazi ??= YaziBoyutu.Kucuk(Font);

    private int Ol(int piksel) => Olcu.Ol(this, piksel);

    private static int Olc(string metin, Font yazi, int genislik) =>
        TextRenderer.MeasureText(metin, yazi, new Size(Math.Max(1, genislik), int.MaxValue), Sarmali).Height;

    public void Ekle(AsistanBalonu balon, bool aksin = false)
    {
        ArgumentNullException.ThrowIfNull(balon);
        AkisiTamamla();
        _balonlar.Add(balon);
        if (_balonlar.Count > EnFazlaBalon)
        {
            _balonlar.RemoveRange(0, _balonlar.Count - EnFazlaBalon);
        }
        ListeDegisti();
        if (aksin && !balon.KullaniciMi && Visible && IsHandleCreated)
        {
            AkisiBaslat(balon);
        }
        Invalidate();
    }

    public void Temizle()
    {
        AkisiTamamla();
        _balonlar.Clear();
        ListeDegisti();
        Invalidate();
    }

    public void AkisiTamamla()
    {
        if (_akisSonu is not { } akis)
        {
            return;
        }
        _akisSonu = null;
        ZamanlayiciyiAyarla();
        SonBalonuYenile();
        akis.TrySetResult();
    }

    public Task AkisiBekle() => _akisSonu?.Task ?? Task.CompletedTask;

    public int SonBalonUstu(int genislik)
    {
        var yerlesimler = Yerlesimler(Math.Max(Ol(120), genislik));
        return yerlesimler.Length == 0 ? 0 : Ust(yerlesimler, yerlesimler.Length - 1);
    }

    public int IstenenYukseklik(int genislik)
    {
        var yerlesimler = Yerlesimler(Math.Max(Ol(120), genislik));
        var y = Ust(yerlesimler, yerlesimler.Length);
        if (_bekliyor)
        {
            y += BekleyisYuksekligi + Aralik;
        }
        return Math.Max(0, y - Aralik) + Ol(2);
    }

    private int Aralik => Ol(10);

    private int BekleyisYuksekligi => Math.Max(Ol(36), Olcu.SatirYuksekligi(Font));

    private int Ust(BalonYerlesimi[] yerlesimler, int sira)
    {
        var y = 0;
        for (var i = 0; i < sira; i++)
        {
            y += yerlesimler[i].Yukseklik + Aralik;
        }
        return y;
    }

    private void ListeDegisti()
    {
        _yerlesimler.Clear();
        _ustundeki = -1;
        Cursor = Cursors.Default;
    }

    private BalonYerlesimi[] Yerlesimler(int genislik)
    {
        var anahtar = (genislik, DeviceDpi);
        if (_yerlesimler.TryGetValue(anahtar, out var hazir))
        {
            return hazir;
        }
        if (_yerlesimler.Count >= EnFazlaOnbellek)
        {
            _yerlesimler.Clear();
        }
        var yeni = _balonlar.Select(b => b.KullaniciMi ? KullaniciYerlestir(b, genislik) : YanitYerlestir(b, genislik)).ToArray();
        _yerlesimler[anahtar] = yeni;
        return yeni;
    }

    private BalonYerlesimi KullaniciYerlestir(AsistanBalonu balon, int genislik)
    {
        var ic = Ol(12);
        var enGenis = Math.Max(Ol(80), (int)(genislik * 0.85));
        var metinGen = Math.Min(enGenis - 2 * ic, Olcu.Genislik(balon.Metin, Font) + Ol(4));
        metinGen = Math.Max(Ol(20), metinGen);
        var metinYuk = Olc(balon.Metin, Font, metinGen);
        var cerceve = new Rectangle(genislik - metinGen - 2 * ic - 1, 0, metinGen + 2 * ic, metinYuk + 2 * Ol(8));
        var metin = new Rectangle(cerceve.X + ic, Ol(8), metinGen, metinYuk);
        return new BalonYerlesimi(cerceve.Height, cerceve, metin, [], null, null, null);
    }

    private BalonYerlesimi YanitYerlestir(AsistanBalonu balon, int genislik)
    {
        var ic = Ol(12);
        var metinGen = Math.Max(Ol(40), genislik - 2 * ic - 1);
        var y = ic;
        var metin = new Rectangle(ic, y, metinGen, Olc(balon.Metin, Font, metinGen));
        y += metin.Height;
        var maddeler = new List<(Rectangle Onek, Rectangle Metin)>();
        if (balon.Maddeler.Count > 0)
        {
            y += Ol(4);
            var onekGen = Olcu.Genislik(balon.Numarali ? $"{balon.Maddeler.Count}." : "•", Font) + Ol(6);
            var maddeGen = Math.Max(Ol(30), metinGen - onekGen);
            foreach (var madde in balon.Maddeler)
            {
                var maddeYuk = Olc(madde, Font, maddeGen);
                maddeler.Add((new Rectangle(ic, y, onekGen, maddeYuk), new Rectangle(ic + onekGen, y, maddeGen, maddeYuk)));
                y += maddeYuk + Ol(2);
            }
        }
        Rectangle? not = null;
        if (balon.Not is { } notMetni)
        {
            y += Ol(4);
            not = new Rectangle(ic, y, metinGen, Olc(notMetni, KucukYazi, metinGen));
            y += not.Value.Height;
        }
        Rectangle? dugme = null;
        if (balon.Hedef is not null)
        {
            y += Ol(8);
            var dugmeYuk = Olcu.SatirYuksekligi(KalinYazi) + Ol(12);
            dugme = new Rectangle(ic, y, Math.Min(metinGen, Olcu.Genislik(HedefMetni, KalinYazi) + Ol(28)), dugmeYuk);
            y += dugmeYuk;
        }
        Rectangle? kaynak = null;
        if (balon.KaynakMetni is { } kaynakMetni)
        {
            y += Ol(8);
            kaynak = new Rectangle(ic, y, metinGen, Olc(kaynakMetni, KucukYazi, metinGen));
            y += kaynak.Value.Height;
        }
        y += ic;
        return new BalonYerlesimi(y, new Rectangle(0, 0, genislik - 1, y), metin, maddeler, not, dugme, kaynak);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (_bekliyor && !_zamanlayici.Enabled)
        {
            ZamanlayiciyiAyarla();
        }
        e.Graphics.Clear(_tema.Etkin.Yuzey);
        var yerlesimler = Yerlesimler(Width);
        var y = 0;
        for (var i = 0; i < yerlesimler.Length; i++)
        {
            var yerlesim = yerlesimler[i];
            if (e.ClipRectangle.IntersectsWith(new Rectangle(0, y, Width, yerlesim.Yukseklik)))
            {
                BalonCiz(e.Graphics, i, yerlesim, y);
            }
            y += yerlesim.Yukseklik + Aralik;
        }
        if (_bekliyor && e.ClipRectangle.IntersectsWith(new Rectangle(0, y, Width, BekleyisYuksekligi)))
        {
            BekleyisCiz(e.Graphics, y);
        }
    }

    private void BalonCiz(Graphics g, int sira, BalonYerlesimi yerlesim, int y)
    {
        var palet = _tema.Etkin;
        var balon = _balonlar[sira];
        Rectangle Kaydir(Rectangle alan) => alan with { Y = alan.Y + y };
        if (balon.KullaniciMi)
        {
            Yuvarlak(g, Kaydir(yerlesim.Cerceve), palet.AnaDugme, null);
            TextRenderer.DrawText(g, balon.Metin, Font, Kaydir(yerlesim.Metin), Color.White, Sarmali);
            return;
        }
        var akiyor = AkiyorMu && sira == _balonlar.Count - 1;
        var kalan = akiyor ? _gorunenKelime : int.MaxValue;
        Yuvarlak(g, Kaydir(yerlesim.Cerceve), palet.IkinciYuzey, palet.Cizgi);
        TextRenderer.DrawText(g, Gorunen(balon.Metin, ref kalan), Font, Kaydir(yerlesim.Metin), palet.Metin, Sarmali);
        for (var i = 0; i < yerlesim.Maddeler.Count; i++)
        {
            var madde = Gorunen(balon.Maddeler[i], ref kalan);
            if (akiyor && madde.Length == 0)
            {
                continue;
            }
            var onek = balon.Numarali ? $"{i + 1}." : "•";
            TextRenderer.DrawText(g, onek, Font, Kaydir(yerlesim.Maddeler[i].Onek), palet.IkincilMetin, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
            TextRenderer.DrawText(g, madde, Font, Kaydir(yerlesim.Maddeler[i].Metin), palet.Metin, Sarmali);
        }
        if (yerlesim.Not is { } not)
        {
            TextRenderer.DrawText(g, balon.Not, KucukYazi, Kaydir(not), palet.IkincilMetin, Sarmali);
        }
        if (akiyor)
        {
            return;
        }
        if (yerlesim.Dugme is { } dugme)
        {
            var zemin = sira == _ustundeki ? SvgPaletiUretici.Karistir(palet.Asistan, Color.Black, 0.08) : palet.Asistan;
            Yuvarlak(g, Kaydir(dugme), zemin, null);
            TextRenderer.DrawText(g, HedefMetni, KalinYazi, Kaydir(dugme), Color.FromArgb(0x12, 0x33, 0x2F), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
        }
        if (yerlesim.Kaynak is { } kaynak)
        {
            TextRenderer.DrawText(g, balon.KaynakMetni, KucukYazi, Kaydir(kaynak), palet.IkincilMetin, Sarmali);
        }
    }

    private void BekleyisCiz(Graphics g, int y)
    {
        var palet = _tema.Etkin;
        var yukseklik = BekleyisYuksekligi;
        var simge = Simge();
        var ic = Ol(10);
        var cap = Ol(6);
        var bosluk = Ol(5);
        var noktaX = ic + simge.Width + Ol(10);
        var alan = new Rectangle(0, y, noktaX + 3 * cap + 2 * bosluk + ic + Ol(2), yukseklik - 1);
        Yuvarlak(g, alan, palet.IkinciYuzey, palet.Cizgi);
        g.DrawImage(simge, new Rectangle(ic, y + (yukseklik - simge.Height) / 2, simge.Width, simge.Height));
        var evre = Environment.TickCount64 % NoktaDongusu / (double)NoktaDongusu;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var firca = new SolidBrush(palet.IkincilMetin))
        {
            for (var i = 0; i < 3; i++)
            {
                var yukselis = (float)(Math.Max(0, Math.Sin((evre - i * 0.15) * 2 * Math.PI)) * Ol(4));
                g.FillEllipse(firca, noktaX + i * (cap + bosluk), y + (yukseklik - cap) / 2f + Ol(2) - yukselis, cap, cap);
            }
        }
        g.SmoothingMode = SmoothingMode.None;
    }

    private Bitmap Simge()
    {
        var anahtar = (_tema.Etkin, DeviceDpi);
        if (_simge is null || _simgeAnahtari != anahtar)
        {
            _simge?.Dispose();
            using var akis = new MemoryStream();
            Simgeler.MetindenSvg(UstCubukSablonu.Simgeler(_tema.Etkin)[UstCubukSablonu.AsistanSimgesi]).Save(akis);
            akis.Position = 0;
            _simge = (Bitmap)SvgBitmap.FromStream(akis).Render(new Size(Ol(20), Ol(20)), null);
            _simgeAnahtari = anahtar;
        }
        return _simge;
    }

    private static int[] KelimeSonlari(string metin)
    {
        var sonlar = new List<int>();
        for (var i = 0; i < metin.Length; i++)
        {
            if (!char.IsWhiteSpace(metin[i]) && (i == metin.Length - 1 || char.IsWhiteSpace(metin[i + 1])))
            {
                sonlar.Add(i + 1);
            }
        }
        return [.. sonlar];
    }

    private static string Gorunen(string metin, ref int kalan)
    {
        if (kalan == int.MaxValue)
        {
            return metin;
        }
        var sonlar = KelimeSonlari(metin);
        if (kalan >= sonlar.Length)
        {
            kalan -= sonlar.Length;
            return metin;
        }
        var gorunen = kalan == 0 ? string.Empty : metin[..sonlar[kalan - 1]];
        kalan = 0;
        return gorunen;
    }

    private void AkisiBaslat(AsistanBalonu balon)
    {
        _toplamKelime = KelimeSonlari(balon.Metin).Length + balon.Maddeler.Sum(m => KelimeSonlari(m).Length);
        if (_toplamKelime == 0)
        {
            return;
        }
        _gorunenKelime = 1;
        _akisSuresi = Math.Clamp(_toplamKelime * KelimeBasinaSure, EnKisaAkis, EnUzunAkis);
        _akisBaslangici = Environment.TickCount64;
        _akisSonu = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        ZamanlayiciyiAyarla();
    }

    private void Ilerle()
    {
        if (!Visible)
        {
            AkisiTamamla();
            _zamanlayici.Stop();
            return;
        }
        if (AkiyorMu)
        {
            var gecen = Environment.TickCount64 - _akisBaslangici;
            if (gecen >= _akisSuresi)
            {
                AkisiTamamla();
            }
            else
            {
                var gorunen = Math.Max(1, (int)(_toplamKelime * gecen / _akisSuresi));
                if (gorunen > _gorunenKelime)
                {
                    _gorunenKelime = gorunen;
                    SonBalonuYenile();
                }
            }
        }
        if (_bekliyor)
        {
            var y = Ust(Yerlesimler(Width), _balonlar.Count);
            Invalidate(new Rectangle(0, y, Width, BekleyisYuksekligi));
        }
    }

    private void SonBalonuYenile()
    {
        if (!IsHandleCreated || _balonlar.Count == 0)
        {
            return;
        }
        var yerlesimler = Yerlesimler(Width);
        Invalidate(new Rectangle(0, Ust(yerlesimler, yerlesimler.Length - 1), Width, yerlesimler[^1].Yukseklik));
    }

    private void ZamanlayiciyiAyarla() =>
        _zamanlayici.Enabled = !IsDisposed && !Disposing && IsHandleCreated && Visible && (AkiyorMu || _bekliyor);

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (!Visible)
        {
            AkisiTamamla();
        }
        ZamanlayiciyiAyarla();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ZamanlayiciyiAyarla();
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        AkisiTamamla();
        _zamanlayici.Stop();
        base.OnHandleDestroyed(e);
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        _yerlesimler.Clear();
        Invalidate();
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

    private (int Sira, Rectangle Alan, ProgramEkrani Hedef)? DugmeBul(Point nokta)
    {
        var yerlesimler = Yerlesimler(Width);
        var y = 0;
        for (var i = 0; i < yerlesimler.Length; i++)
        {
            var akiyor = AkiyorMu && i == yerlesimler.Length - 1;
            if (!akiyor && yerlesimler[i].Dugme is { } dugme && _balonlar[i].Hedef is { } hedef)
            {
                var alan = dugme with { Y = dugme.Y + y };
                if (alan.Contains(nokta))
                {
                    return (i, alan, hedef);
                }
            }
            y += yerlesimler[i].Yukseklik + Aralik;
        }
        return null;
    }

    private void DugmeyiYenile(int sira)
    {
        var yerlesimler = Yerlesimler(Width);
        if (sira >= 0 && sira < yerlesimler.Length)
        {
            Invalidate(new Rectangle(0, Ust(yerlesimler, sira), Width, yerlesimler[sira].Yukseklik));
        }
    }

    private void UstundekiniAyarla(int sira)
    {
        Cursor = sira >= 0 ? Cursors.Hand : Cursors.Default;
        if (sira == _ustundeki)
        {
            return;
        }
        var onceki = _ustundeki;
        _ustundeki = sira;
        DugmeyiYenile(onceki);
        DugmeyiYenile(sira);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        UstundekiniAyarla(DugmeBul(e.Location)?.Sira ?? -1);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        UstundekiniAyarla(-1);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        _tiklamaYutuldu = e.Button == MouseButtons.Left && AkiyorMu;
        if (_tiklamaYutuldu)
        {
            AkisiTamamla();
        }
        base.OnMouseDown(e);
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (!_tiklamaYutuldu && e.Button == MouseButtons.Left && DugmeBul(e.Location) is { } bulunan)
        {
            HedefIstendi?.Invoke(this, bulunan.Hedef);
        }
    }

    protected override void OnFontChanged(EventArgs e)
    {
        _kalinYazi?.Dispose();
        _kalinYazi = null;
        _kucukYazi?.Dispose();
        _kucukYazi = null;
        _yerlesimler.Clear();
        base.OnFontChanged(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            AkisiTamamla();
            _zamanlayici.Dispose();
            _simge?.Dispose();
            _simge = null;
            _kalinYazi?.Dispose();
            _kucukYazi?.Dispose();
        }
        base.Dispose(disposing);
    }

    private sealed record BalonYerlesimi(
        int Yukseklik,
        Rectangle Cerceve,
        Rectangle Metin,
        IReadOnlyList<(Rectangle Onek, Rectangle Metin)> Maddeler,
        Rectangle? Not,
        Rectangle? Dugme,
        Rectangle? Kaynak);
}
