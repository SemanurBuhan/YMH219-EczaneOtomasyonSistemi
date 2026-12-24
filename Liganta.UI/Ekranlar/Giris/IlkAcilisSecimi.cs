using DevExpress.XtraEditors;
using Liganta.UI.Ortak;
using Liganta.UI.Tema;

namespace Liganta.UI.Ekranlar.Giris;

public sealed class IlkAcilisSecimi : UserControl
{
    private const int KartGenisligi = 420;

    private readonly LabelControl _baslik = Etiket("Nasıl başlayalım?", 18F, FontStyle.Bold);
    private readonly LabelControl _altBaslik = Etiket("Bu bilgisayarda henüz kayıt yok. Birini seçerek başlayın.");
    private readonly LabelControl _yeniBasligi = Etiket("Kendi eczaneniz", 12F, FontStyle.Bold);
    private readonly LabelControl _yeniAciklamasi = Etiket("Eczanenizi ve eczacı hesabınızı siz oluşturursunuz. Stok, hasta ve satış boş başlar.");
    private readonly SimpleButton _yeni = new() { Text = "Yeni eczane kur" };
    private readonly LabelControl _ornekBasligi = Etiket("Denemek için", 12F, FontStyle.Bold);
    private readonly LabelControl _ornekAciklamasi = Etiket("Hazır bir eczane açılır: 1.200 ürün, örnek hastalar ve 90 günlük satış. Bütün kişiler uydurmadır.");
    private readonly SimpleButton _ornek = new() { Text = "Örnek verilerle dene" };
    private readonly LabelControl _mesaj = Etiket(string.Empty);
    private TemaPaleti _palet = TemaPaleti.Aydinlik;
    private Rectangle _yeniKart;
    private Rectangle _ornekKart;
    private bool _yerlesiyor;

    public IlkAcilisSecimi()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        _yeni.Click += (_, _) => YeniEczaneSecildi?.Invoke(this, EventArgs.Empty);
        _ornek.Click += (_, _) => OrnekVeriSecildi?.Invoke(this, EventArgs.Empty);
        Controls.AddRange([_baslik, _altBaslik, _yeniBasligi, _yeniAciklamasi, _yeni, _ornekBasligi, _ornekAciklamasi, _ornek, _mesaj]);
    }

    public event EventHandler? YeniEczaneSecildi;

    public event EventHandler? OrnekVeriSecildi;

    public void PaletiUygula(TemaPaleti palet)
    {
        ArgumentNullException.ThrowIfNull(palet);
        _palet = palet;
        BackColor = palet.SayfaZemini;
        foreach (var etiket in new[] { _baslik, _yeniBasligi, _ornekBasligi })
        {
            Boya(etiket, palet.Baslik);
        }
        foreach (var etiket in new[] { _altBaslik, _yeniAciklamasi, _ornekAciklamasi })
        {
            Boya(etiket, palet.IkincilMetin);
        }
        AnaDugmeBicimi.Uygula(_yeni, palet);
        Invalidate();
    }

    public void MesajGoster(string metin, DurumRengi renk)
    {
        _mesaj.Text = metin;
        Boya(_mesaj, _palet.Durum(renk).Yazi);
        Yerlestir();
    }

    public void MesgulGoster(bool mesgul)
    {
        _yeni.Enabled = !mesgul;
        _ornek.Enabled = !mesgul;
    }

    public void Yerlestir()
    {
        if (_yerlesiyor)
        {
            return;
        }
        _yerlesiyor = true;
        try
        {
            var genislik = Olcu.Ol(this, KartGenisligi);
            var y = Koy(_baslik, 0, 0, genislik) + Olcu.Ol(this, 4);
            y = Koy(_altBaslik, 0, y, genislik) + Olcu.Ol(this, 16);
            (_yeniKart, y) = KartYerlestir(_yeniBasligi, _yeniAciklamasi, _yeni, y, genislik);
            y += Olcu.Ol(this, 14);
            (_ornekKart, y) = KartYerlestir(_ornekBasligi, _ornekAciklamasi, _ornek, y, genislik);
            y += Olcu.Ol(this, 10);
            var mesajYuk = Math.Max(Olcu.SatirYuksekligi(Olcu.Yazi(_mesaj)) * 2, Olcu.Yukseklik(_mesaj, genislik));
            _mesaj.SetBounds(0, y, genislik, mesajYuk);
            Size = new Size(genislik, y + mesajYuk);
            Invalidate();
        }
        finally
        {
            _yerlesiyor = false;
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var kalem = new Pen(_palet.Cizgi);
        using var firca = new SolidBrush(_palet.Yuzey);
        foreach (var kart in new[] { _yeniKart, _ornekKart })
        {
            e.Graphics.FillRectangle(firca, kart);
            e.Graphics.DrawRectangle(kalem, kart.X, kart.Y, kart.Width - 1, kart.Height - 1);
        }
    }

    private (Rectangle Kart, int Alt) KartYerlestir(LabelControl baslik, LabelControl aciklama, SimpleButton dugme, int ust, int genislik)
    {
        var ic = Olcu.Ol(this, 18);
        var icGen = genislik - 2 * ic;
        var y = Koy(baslik, ic, ust + ic, icGen) + Olcu.Ol(this, 2);
        y = Koy(aciklama, ic, y, icGen) + Olcu.Ol(this, 12);
        var dugmeYuk = Olcu.DugmeYuksekligi(dugme) + Olcu.Ol(this, 4);
        dugme.SetBounds(ic, y, icGen, dugmeYuk);
        var alt = y + dugmeYuk + ic;
        foreach (var etiket in new[] { baslik, aciklama })
        {
            etiket.BackColor = _palet.Yuzey;
        }
        return (new Rectangle(0, ust, genislik, alt - ust), alt);
    }

    private static int Koy(LabelControl etiket, int x, int y, int genislik)
    {
        var yukseklik = Olcu.Yukseklik(etiket, genislik);
        etiket.SetBounds(x, y, genislik, yukseklik);
        return y + yukseklik;
    }

    private static void Boya(LabelControl etiket, Color renk)
    {
        etiket.Appearance.ForeColor = renk;
        etiket.Appearance.Options.UseForeColor = true;
    }

    private static LabelControl Etiket(string metin, float boyut = 0F, FontStyle stil = FontStyle.Regular)
    {
        var etiket = new LabelControl { Text = metin, AutoSizeMode = LabelAutoSizeMode.None };
        etiket.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        etiket.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Top;
        etiket.Appearance.Options.UseTextOptions = true;
        if (boyut > 0F)
        {
            etiket.Appearance.Font = new Font("Segoe UI Variable Display", boyut, stil);
            etiket.Appearance.Options.UseFont = true;
        }
        return etiket;
    }
}
