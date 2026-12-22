using System.ComponentModel;
using System.Drawing.Drawing2D;
using Liganta.Core.Asistan;
using Liganta.Core.Sut;
using Liganta.UI.Ortak;
using Liganta.UI.Tema;

namespace Liganta.UI.Ekranlar.ReceteKarsilama;

public enum KontrolPaneliBoyutu
{
    Simge = 0,
    Kisa = 1,
    Tam = 2
}

public sealed class KontrolPaneli : Control
{
    private const TextFormatFlags Sarmali = TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.TextBoxControl;
    private const TextFormatFlags TekSatir = TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter;
    private static readonly string[] SegmentAdlari = ["Simge", "Kısa", "Tam"];

    public const string AciklaMetni = "Sade açıkla";

    private readonly TemaYoneticisi _tema;
    private readonly ToolTip _ipucu = new();
    private readonly Rectangle[] _segmentler = new Rectangle[3];
    private readonly List<(Rectangle Alan, KontrolKarti Kart)> _aciklaAlanlari = [];
    private int _ustundekiAcikla = -1;
    private KontrolPaneliIcerigi? _icerik;
    private bool _kontrolEdiliyor;
    private string? _hata;
    private KontrolPaneliBoyutu _boyut = KontrolPaneliBoyutu.Tam;
    private int _ustundeki = -1;
    private bool _darAlanda;
    private bool _dardaTamIstendi;
    private Font? _baslikYazisi;
    private Font? _kalinYazi;
    private Font? _kucukYazi;

    public KontrolPaneli(TemaYoneticisi tema)
    {
        ArgumentNullException.ThrowIfNull(tema);
        _tema = tema;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        Name = "KontrolPaneli";
        IpucunuGuncelle();
    }

    public event EventHandler? BoyutDegisti;

    public event EventHandler<UyariAciklamaIstegi>? AciklamaIstendi;

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public KontrolPaneliBoyutu Boyut
    {
        get => _boyut;
        set
        {
            if (_boyut == value || !Enum.IsDefined(value))
            {
                return;
            }
            _boyut = value;
            _ustundeki = -1;
            IpucunuGuncelle();
            BoyutDegisti?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }
    }

    public int SimgeGenisligi => Ol(64);

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool DarAlanda
    {
        get => _darAlanda;
        set
        {
            if (_darAlanda == value)
            {
                return;
            }
            _darAlanda = value;
            _dardaTamIstendi = false;
            _ustundeki = -1;
            IpucunuGuncelle();
            Invalidate();
        }
    }

    public KontrolPaneliBoyutu GorunenBoyut =>
        _darAlanda && !(_dardaTamIstendi && _boyut == KontrolPaneliBoyutu.Tam) ? KontrolPaneliBoyutu.Kisa : _boyut;

    public void Goster(KontrolPaneliIcerigi? icerik, bool kontrolEdiliyor, string? hata)
    {
        _icerik = icerik;
        _kontrolEdiliyor = kontrolEdiliyor;
        _hata = string.IsNullOrWhiteSpace(hata) ? null : hata;
        IpucunuGuncelle();
        Invalidate();
    }

    public int IstenenYukseklik(int genislik) => Ciz(null, Math.Max(genislik, SimgeGenisligi));

    private int Ol(int piksel) => Olcu.Ol(this, piksel);

    private Font BaslikYazisi => _baslikYazisi ??= new Font("Segoe UI Variable Display", 12F, FontStyle.Bold);

    private Font KalinYazi => _kalinYazi ??= new Font(Font, FontStyle.Bold);

    private Font KucukYazi => _kucukYazi ??= new Font(Font.FontFamily, Math.Max(8F, Font.Size - 1.5F));

    protected override void OnFontChanged(EventArgs e)
    {
        _kalinYazi?.Dispose();
        _kalinYazi = null;
        _kucukYazi?.Dispose();
        _kucukYazi = null;
        base.OnFontChanged(e);
    }

    private Color DurumYazisi(KontrolDurumu durum) => durum switch
    {
        KontrolDurumu.Risk => _tema.DurumRenginiGetir(DurumRengi.Risk).Yazi,
        KontrolDurumu.Uyari => _tema.DurumRenginiGetir(DurumRengi.Uyari).Yazi,
        KontrolDurumu.Uygun => _tema.DurumRenginiGetir(DurumRengi.Uygun).Yazi,
        _ => _tema.Etkin.IkincilMetin
    };

    private DurumRenkCifti DurumCifti(KontrolDurumu durum) => durum switch
    {
        KontrolDurumu.Risk => _tema.DurumRenginiGetir(DurumRengi.Risk),
        KontrolDurumu.Uyari => _tema.DurumRenginiGetir(DurumRengi.Uyari),
        KontrolDurumu.Uygun => _tema.DurumRenginiGetir(DurumRengi.Uygun),
        _ => _tema.DurumRenginiGetir(DurumRengi.Bilgi)
    };

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var palet = _tema.Etkin;
        g.Clear(palet.Yuzey);
        _aciklaAlanlari.Clear();
        using (var cizgi = new Pen(palet.Cizgi))
        {
            g.DrawRectangle(cizgi, 0, 0, Width - 1, Height - 1);
        }
        Ciz(g, Width);
    }

    private static int Yukseklik(string metin, Font yazi, int genislik) =>
        TextRenderer.MeasureText(metin, yazi, new Size(Math.Max(1, genislik), int.MaxValue), Sarmali).Height;

    private int Ciz(Graphics? g, int genislik)
    {
        if (GorunenBoyut == KontrolPaneliBoyutu.Simge)
        {
            return SimgeCiz(g, genislik);
        }
        var palet = _tema.Etkin;
        var ic = Ol(14);
        var y = BaslikCiz(g, genislik, ic);
        var icGen = genislik - 2 * ic;

        if (_hata is not null)
        {
            var yuk = Yukseklik(_hata, Font, icGen);
            if (g is not null)
            {
                TextRenderer.DrawText(g, _hata, Font, new Rectangle(ic, y, icGen, yuk), DurumYazisi(KontrolDurumu.Risk), Sarmali);
            }
            y += yuk + Ol(10);
        }
        if (_kontrolEdiliyor)
        {
            var metin = _icerik is null ? "Kontrol ediliyor…" : "Yeniden kontrol ediliyor…";
            var yuk = Olcu.SatirYuksekligi(Font);
            if (g is not null)
            {
                TextRenderer.DrawText(g, metin, Font, new Rectangle(ic, y, icGen, yuk), palet.IkincilMetin, TekSatir);
            }
            y += yuk + Ol(6);
        }
        if (_icerik is null)
        {
            return y + ic - Ol(6);
        }

        y = GorunenBoyut == KontrolPaneliBoyutu.Kisa ? KisaCiz(g, genislik, ic, y) : TamCiz(g, genislik, ic, y);

        var not = GorunenBoyut == KontrolPaneliBoyutu.Kisa ? "Örnek kurallarla kontrol edildi. Ayrıntı için Tam." : KontrolPaneliIcerigi.OrnekKuralNotu;
        var notYuk = Yukseklik(not, KucukYazi, icGen);
        if (g is not null)
        {
            using var cizgi = new Pen(palet.Cizgi);
            g.DrawLine(cizgi, 1, y, genislik - 2, y);
            TextRenderer.DrawText(g, not, KucukYazi, new Rectangle(ic, y + Ol(10), icGen, notYuk), palet.IkincilMetin, Sarmali);
        }
        return y + Ol(10) + notYuk + ic;
    }

    private int BaslikCiz(Graphics? g, int genislik, int ic)
    {
        var palet = _tema.Etkin;
        const string baslik = "Kontrol sonuçları";
        var baslikGen = Olcu.Genislik(baslik, BaslikYazisi);
        var baslikYuk = Olcu.SatirYuksekligi(BaslikYazisi);
        var segYuk = Olcu.SatirYuksekligi(Font) + Ol(8);
        var segGenler = SegmentAdlari.Select(a => Olcu.Genislik(a, Font) + Ol(18)).ToArray();
        var segToplam = segGenler.Sum();
        var yanYana = baslikGen + Ol(12) + segToplam <= genislik - 2 * ic;
        var segX = genislik - ic - segToplam;
        var segY = yanYana ? ic + (Math.Max(baslikYuk, segYuk) - segYuk) / 2 : ic + baslikYuk + Ol(8);
        if (!yanYana)
        {
            segX = ic;
        }
        for (var i = 0; i < 3; i++)
        {
            _segmentler[i] = new Rectangle(segX, segY, segGenler[i], segYuk);
            segX += segGenler[i];
        }
        if (g is not null)
        {
            var baslikY = yanYana ? ic + (Math.Max(baslikYuk, segYuk) - baslikYuk) / 2 : ic;
            TextRenderer.DrawText(g, baslik, BaslikYazisi, new Rectangle(ic, baslikY, Math.Min(baslikGen, genislik - 2 * ic), baslikYuk), palet.Baslik, TekSatir);
            SegmentleriCiz(g);
        }
        var alt = yanYana ? ic + Math.Max(baslikYuk, segYuk) : segY + segYuk;
        return alt + Ol(12);
    }

    private void SegmentleriCiz(Graphics g)
    {
        var palet = _tema.Etkin;
        var dis = Rectangle.Union(_segmentler[0], _segmentler[2]);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        for (var i = 0; i < 3; i++)
        {
            var secili = i == (int)GorunenBoyut;
            var alan = _segmentler[i];
            if (secili)
            {
                using var dolgu = new SolidBrush(palet.AnaDugme);
                g.FillRectangle(dolgu, alan);
            }
            else if (i == _ustundeki)
            {
                using var dolgu = new SolidBrush(palet.IkinciYuzey);
                g.FillRectangle(dolgu, alan);
            }
            TextRenderer.DrawText(g, SegmentAdlari[i], Font, alan, secili ? Color.White : palet.Metin, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
        }
        g.SmoothingMode = SmoothingMode.None;
        using var cizgi = new Pen(palet.Cizgi);
        g.DrawRectangle(cizgi, dis.X, dis.Y, dis.Width - 1, dis.Height - 1);
    }

    private void NoktaCiz(Graphics g, KontrolDurumu durum, int x, int ortaY)
    {
        var cap = Ol(9);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var dolgu = new SolidBrush(DurumYazisi(durum));
        g.FillEllipse(dolgu, x, ortaY - cap / 2, cap, cap);
        g.SmoothingMode = SmoothingMode.None;
    }

    private int KisaCiz(Graphics? g, int genislik, int ic, int y)
    {
        var palet = _tema.Etkin;
        var tekSatirYuk = Olcu.SatirYuksekligi(KalinYazi);
        var metinX = ic + Ol(18);
        var metinGen = Math.Max(Ol(60), genislik - metinX - ic);
        var kartlar = _icerik!.Kartlar.Where(k => k.Durum != KontrolDurumu.Uygun).ToList();
        if (kartlar.Count == 0)
        {
            kartlar = [new KontrolKarti(KontrolDurumu.Uygun, "Sorun bulunmadı", string.Empty, null)];
        }
        foreach (var kart in kartlar)
        {
            var yuk = Yukseklik(kart.Baslik, KalinYazi, metinGen);
            if (g is not null)
            {
                NoktaCiz(g, kart.Durum, ic, y + tekSatirYuk / 2);
                TextRenderer.DrawText(g, kart.Baslik, KalinYazi, new Rectangle(metinX, y, metinGen, yuk), palet.Metin, Sarmali);
            }
            y += yuk + Ol(6);
        }
        return y + Ol(8);
    }

    private int TamCiz(Graphics? g, int genislik, int ic, int y)
    {
        var palet = _tema.Etkin;
        var metinX = ic + Ol(18);
        var metinGen = Math.Max(Ol(60), genislik - metinX - ic);
        using var cizgi = g is null ? null : new Pen(palet.Cizgi);
        foreach (var kart in _icerik!.Kartlar)
        {
            if (g is not null)
            {
                g.DrawLine(cizgi!, 1, y, genislik - 2, y);
            }
            y += Ol(12);
            var baslikYuk = Yukseklik(kart.Baslik, KalinYazi, metinGen);
            if (g is not null)
            {
                NoktaCiz(g, kart.Durum, ic, y + Olcu.SatirYuksekligi(KalinYazi) / 2 - Ol(2));
                TextRenderer.DrawText(g, kart.Baslik, KalinYazi, new Rectangle(metinX, y, metinGen, baslikYuk), palet.Baslik, Sarmali);
            }
            y += baslikYuk;
            if (kart.Metin.Length > 0)
            {
                var metinYuk = Yukseklik(kart.Metin, Font, metinGen);
                if (g is not null)
                {
                    TextRenderer.DrawText(g, kart.Metin, Font, new Rectangle(metinX, y + Ol(4), metinGen, metinYuk), palet.Metin, Sarmali);
                }
                y += Ol(4) + metinYuk;
            }
            if (kart.Kaynak is { } kaynak)
            {
                var kaynakYuk = Yukseklik(kaynak, KucukYazi, metinGen);
                if (g is not null)
                {
                    TextRenderer.DrawText(g, kaynak, KucukYazi, new Rectangle(metinX, y + Ol(4), metinGen, kaynakYuk), palet.IkincilMetin, Sarmali);
                }
                y += Ol(4) + kaynakYuk;
            }
            if (kart.Durum != KontrolDurumu.Uygun)
            {
                var baglantiYuk = Olcu.SatirYuksekligi(KalinYazi);
                var alan = new Rectangle(metinX, y + Ol(6), Math.Min(metinGen, Olcu.Genislik(AciklaMetni, KalinYazi)), baglantiYuk);
                if (g is not null)
                {
                    var sira = _aciklaAlanlari.Count;
                    _aciklaAlanlari.Add((alan, kart));
                    using var altiCizili = new Font(KalinYazi, sira == _ustundekiAcikla ? FontStyle.Bold | FontStyle.Underline : FontStyle.Bold);
                    TextRenderer.DrawText(g, AciklaMetni, altiCizili, alan, palet.Baglanti, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                }
                y += Ol(6) + baglantiYuk;
            }
            y += Ol(12);
        }
        return y;
    }

    private int SimgeCiz(Graphics? g, int genislik)
    {
        var cap = Ol(40);
        var ust = Ol(12);
        var etiketYuk = Olcu.SatirYuksekligi(KucukYazi);
        var yukseklik = ust + cap + Ol(6) + etiketYuk + Ol(10);
        if (g is null)
        {
            return yukseklik;
        }
        var palet = _tema.Etkin;
        var durum = _icerik?.Durum ?? KontrolDurumu.KontrolEdilemedi;
        var cift = DurumCifti(durum);
        var daire = new Rectangle((genislik - cap) / 2, ust, cap, cap);
        var isaret = _hata is not null ? "!" : _icerik is null ? "…" : _icerik.SorunSayisi == 0 ? "✓" : "!";
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var dolgu = new SolidBrush(_icerik is null ? palet.IkinciYuzey : cift.Zemin))
        using (var kenar = new Pen(_icerik is null ? palet.Cizgi : cift.Yazi, Math.Max(1, Ol(2))))
        {
            g.FillEllipse(dolgu, daire);
            g.DrawEllipse(kenar, daire);
        }
        TextRenderer.DrawText(g, isaret, BaslikYazisi, daire, _icerik is null ? palet.IkincilMetin : cift.Yazi, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        if (_icerik is { SorunSayisi: > 0 } icerik)
        {
            var rozetCap = Ol(20);
            var rozet = new Rectangle(daire.Right - rozetCap + Ol(6), daire.Top - Ol(4), rozetCap, rozetCap);
            using var dolgu = new SolidBrush(DurumYazisi(icerik.Durum));
            g.FillEllipse(dolgu, rozet);
            TextRenderer.DrawText(g, icerik.RozetMetni, KucukYazi, rozet, palet.Yuzey, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
        g.SmoothingMode = SmoothingMode.None;
        TextRenderer.DrawText(g, "Kontrol", KucukYazi, new Rectangle(0, daire.Bottom + Ol(6), genislik, etiketYuk), palet.IkincilMetin, TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
        return yukseklik;
    }

    private int SegmentBul(Point nokta)
    {
        if (GorunenBoyut == KontrolPaneliBoyutu.Simge)
        {
            return -1;
        }
        return Array.FindIndex(_segmentler, s => s.Contains(nokta));
    }

    private int AciklaBul(Point nokta) =>
        GorunenBoyut == KontrolPaneliBoyutu.Tam ? _aciklaAlanlari.FindIndex(a => a.Alan.Contains(nokta)) : -1;

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var bulunan = SegmentBul(e.Location);
        var acikla = AciklaBul(e.Location);
        Cursor = GorunenBoyut == KontrolPaneliBoyutu.Simge || bulunan >= 0 || acikla >= 0 ? Cursors.Hand : Cursors.Default;
        if (bulunan != _ustundeki || acikla != _ustundekiAcikla)
        {
            _ustundeki = bulunan;
            _ustundekiAcikla = acikla;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_ustundeki >= 0 || _ustundekiAcikla >= 0)
        {
            _ustundeki = -1;
            _ustundekiAcikla = -1;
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
        if (GorunenBoyut == KontrolPaneliBoyutu.Simge)
        {
            Boyut = KontrolPaneliBoyutu.Kisa;
            return;
        }
        var bulunan = SegmentBul(e.Location);
        if (bulunan >= 0)
        {
            var istenen = (KontrolPaneliBoyutu)bulunan;
            if (_darAlanda && istenen == KontrolPaneliBoyutu.Tam && !_dardaTamIstendi)
            {
                _dardaTamIstendi = true;
                if (_boyut == istenen)
                {
                    BoyutDegisti?.Invoke(this, EventArgs.Empty);
                    Invalidate();
                    return;
                }
            }
            else if (_darAlanda && istenen != KontrolPaneliBoyutu.Tam)
            {
                _dardaTamIstendi = false;
                if (_boyut == istenen)
                {
                    BoyutDegisti?.Invoke(this, EventArgs.Empty);
                    Invalidate();
                    return;
                }
            }
            Boyut = istenen;
            return;
        }
        if (AciklaBul(e.Location) is var acikla && acikla >= 0)
        {
            var kart = _aciklaAlanlari[acikla].Kart;
            AciklamaIstendi?.Invoke(this, new UyariAciklamaIstegi(kart.Baslik, kart.Metin, kart.Kaynak));
        }
    }

    private void IpucunuGuncelle()
    {
        var metin = GorunenBoyut != KontrolPaneliBoyutu.Simge
            ? string.Empty
            : _hata ?? (_icerik is null ? "Kontrol sonuçları hazırlanıyor." : $"Kontrol sonuçları: {_icerik.OzetMetni}. Büyütmek için tıklayın.");
        _ipucu.SetToolTip(this, metin);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _ipucu.Dispose();
            _baslikYazisi?.Dispose();
            _kalinYazi?.Dispose();
            _kucukYazi?.Dispose();
        }
        base.Dispose(disposing);
    }
}
