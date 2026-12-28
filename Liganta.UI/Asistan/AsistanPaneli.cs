using DevExpress.Utils;
using DevExpress.XtraEditors;
using Liganta.Core.Asistan;
using Liganta.UI.Ortak;
using Liganta.UI.Tema;

namespace Liganta.UI.Asistan;

public sealed class AsistanPaneli : UserControl, IAsistanGorunumu
{
    public const int VarsayilanGenislik = 380;

    public const string Baslik = "Asistana sorun";

    public const string AciklamaMetni = "Stok, satış ya da bir işin programda nasıl yapılacağını sorabilirsiniz. Kararları program verir; asistan yalnızca açıklar.";

    public const string GizlilikNotu = "Sayılar programın kayıtlarından gelir. Kayıtlı hasta adı, TC ve telefon yapay zekâya gönderilmez.";

    public const string AnahtarsizNotu = "Yapay zekâ anahtarı tanımlı değil; hazır rehber ve hazır sorgular çalışır. Eczacı anahtarı Ayarlar > Asistan'dan ekler.";

    public static IReadOnlyList<string> Oneriler { get; } =
    [
        "Veresiye nasıl kapatılır?",
        "Kritik stokta ne var?",
        "Bugün kaç satış yaptık?",
        "Miadı yaklaşan ürünler hangileri?",
        "Giden kutusunda reçete var mı?"
    ];

    private readonly TemaYoneticisi _tema;
    private readonly EventHandler _temaDegisti;
    private readonly LabelControl _baslik = new() { Text = Baslik };
    private readonly SimpleButton _temizle = new() { Text = "Temizle" };
    private readonly SimpleButton _kapat = new() { Text = "Kapat" };
    private readonly LabelControl _aciklama = new() { Text = AciklamaMetni };
    private readonly LabelControl _durum = new() { Text = AnahtarsizNotu, Visible = false };
    private readonly Panel _kap = new();
    private readonly DevExpress.XtraEditors.VScrollBar _cubuk = new() { Visible = false };
    private readonly AsistanMesajListesi _liste;
    private readonly List<SimpleButton> _oneriDugmeleri = [];
    private readonly TextEdit _soru = new();
    private readonly SimpleButton _sor = new() { Text = "Sor" };
    private readonly LabelControl _not = new() { Text = GizlilikNotu };
    private AsistanSunucusu? _sunucu;
    private bool _yerlesiyor;
    private bool _mesgul;
    private bool _cubukGuncelleniyor;
    private int _kaydirma;
    private int _icerikGenisligi;
    private int _listeUstu;
    private int _listeAlti;

    public AsistanPaneli(TemaYoneticisi tema)
    {
        ArgumentNullException.ThrowIfNull(tema);
        _tema = tema;
        _liste = new AsistanMesajListesi(tema);
        _temaDegisti = (_, _) => RenkleriUygula();
        Font = new Font("Segoe UI Variable Text", 10f);
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

        _baslik.Appearance.Font = new Font("Segoe UI Variable Display", 13F, FontStyle.Bold);
        _baslik.AutoSizeMode = LabelAutoSizeMode.None;
        foreach (var etiket in new[] { _aciklama, _durum, _not })
        {
            etiket.AutoSizeMode = LabelAutoSizeMode.None;
            etiket.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
            etiket.Appearance.TextOptions.VAlignment = VertAlignment.Top;
        }
        _not.Appearance.Font = new Font("Segoe UI Variable Text", 10F);
        _durum.Appearance.Font = new Font("Segoe UI Variable Text", 10F);
        _soru.Properties.MaxLength = AsistanServisi.EnFazlaSoruUzunlugu;
        _soru.Properties.NullValuePrompt = "Örneğin: Bu ay en çok satan ürünler";
        _soru.KeyDown += SoruTusu;
        _sor.Click += (_, _) => Gonder();
        _kapat.Click += (_, _) => KapatIstendi?.Invoke(this, EventArgs.Empty);
        _temizle.Click += (_, _) => _sunucu?.Temizle();
        _liste.HedefIstendi += (_, hedef) => HedefIstendi?.Invoke(this, hedef);
        _kap.Resize += (_, _) => IcerigiYerlestir(false);

        foreach (var oneri in Oneriler)
        {
            var dugme = new SimpleButton { Text = oneri };
            dugme.Appearance.TextOptions.HAlignment = HorzAlignment.Near;
            dugme.Padding = new Padding(Ol(12), Ol(4), Ol(12), Ol(4));
            dugme.Click += (_, _) => _sunucu?.Sor(oneri);
            _oneriDugmeleri.Add(dugme);
        }

        _kap.Controls.AddRange([_aciklama, _durum, _liste, .. _oneriDugmeleri, _cubuk]);
        _cubuk.ValueChanged += (_, _) =>
        {
            if (!_cubukGuncelleniyor)
            {
                _kaydirma = _cubuk.Value;
                IcerikYuksekligi(_icerikGenisligi, true);
            }
        };
        foreach (Control kontrol in _kap.Controls)
        {
            if (kontrol != _cubuk)
            {
                kontrol.MouseWheel += TekerlekDondu;
            }
        }
        _kap.MouseWheel += TekerlekDondu;
        Controls.AddRange([_baslik, _temizle, _kapat, _kap, _soru, _sor, _not]);
        _tema.TemaDegisti += _temaDegisti;
        RenkleriUygula();
    }

    public event EventHandler? KapatIstendi;

    public event EventHandler<ProgramEkrani>? HedefIstendi;

    public AsistanMesajListesi Liste => _liste;

    public bool AcikMi => Visible && !IsDisposed;

    public void SunucuBagla(AsistanSunucusu sunucu, bool yapayZekaVar)
    {
        ArgumentNullException.ThrowIfNull(sunucu);
        _sunucu = sunucu;
        YapayZekaDurumunuAyarla(yapayZekaVar);
    }

    public void YapayZekaDurumunuAyarla(bool yapayZekaVar)
    {
        _durum.Visible = !yapayZekaVar;
        IcerigiYerlestir(false);
    }

    public void SoruKutusunaOdaklan()
    {
        _soru.Focus();
        _soru.SelectAll();
    }

    public void BalonEkle(AsistanBalonu balon)
    {
        _liste.Ekle(balon, !balon.KullaniciMi);
        OnerileriGoster();
        IcerigiYerlestir(true);
    }

    public Task AkisiBekle() => _liste.AkisiBekle();

    public void DusunuyorGoster(bool dusunuyor)
    {
        _liste.Bekliyor = dusunuyor;
        IcerigiYerlestir(true);
    }

    public void BekliyorGoster(bool bekliyor)
    {
        _mesgul = bekliyor;
        _liste.Bekliyor = bekliyor;
        _sor.Enabled = !bekliyor;
        _temizle.Enabled = !bekliyor;
        foreach (var dugme in _oneriDugmeleri)
        {
            dugme.Enabled = !bekliyor;
        }
        IcerigiYerlestir(true);
        if (!bekliyor && ContainsFocus)
        {
            _soru.Focus();
        }
    }

    public void Temizle()
    {
        _liste.Temizle();
        OnerileriGoster();
        IcerigiYerlestir(false);
    }

    private bool OnerilerGorunsunMu => !_liste.Balonlar.Any(b => b.KullaniciMi);

    private void OnerileriGoster()
    {
        var goster = OnerilerGorunsunMu;
        if (_oneriDugmeleri.Count > 0 && _oneriDugmeleri[0].Visible != goster)
        {
            foreach (var dugme in _oneriDugmeleri)
            {
                dugme.Visible = goster;
            }
        }
    }

    private void SoruTusu(object? gonderen, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter)
        {
            e.SuppressKeyPress = true;
            Gonder();
        }
        else if (e.KeyCode == Keys.Escape)
        {
            e.SuppressKeyPress = true;
            KapatIstendi?.Invoke(this, EventArgs.Empty);
        }
    }

    private void Gonder()
    {
        if (_sunucu is null || _mesgul)
        {
            return;
        }
        var soru = _soru.Text;
        if (string.IsNullOrWhiteSpace(soru))
        {
            _soru.Focus();
            return;
        }
        _soru.Text = string.Empty;
        _sunucu.Sor(soru);
    }

    private int Ol(int piksel) => Olcu.Ol(this, piksel);

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        Yerlestir();
    }

    private void Yerlestir()
    {
        if (_yerlesiyor || Width <= 0 || Height <= 0 || _oneriDugmeleri.Count == 0)
        {
            return;
        }
        _yerlesiyor = true;
        SuspendLayout();
        try
        {
            var kenar = Ol(20);
            var x = kenar + Ol(1);
            var genislik = Math.Max(Ol(120), Width - x - kenar);
            var y = Ol(16);

            var kapatGen = Olcu.DugmeGenisligi(_kapat);
            var temizleGen = Olcu.DugmeGenisligi(_temizle);
            var dugmeYuk = Olcu.DugmeYuksekligi(_kapat);
            var baslikGen = Math.Max(Ol(60), genislik - kapatGen - temizleGen - Ol(16));
            var baslikYuk = Olcu.Yukseklik(_baslik, baslikGen);
            var satirYuk = Math.Max(baslikYuk, dugmeYuk);
            _baslik.Bounds = new Rectangle(x, y + (satirYuk - baslikYuk) / 2, baslikGen, baslikYuk);
            _kapat.Bounds = new Rectangle(x + genislik - kapatGen, y + (satirYuk - dugmeYuk) / 2, kapatGen, dugmeYuk);
            _temizle.Bounds = new Rectangle(_kapat.Left - Ol(8) - temizleGen, _kapat.Top, temizleGen, dugmeYuk);
            y += satirYuk + Ol(6);

            y += Ol(4);

            var notYuk = Olcu.Yukseklik(_not, genislik);
            var soruYuk = Math.Max(Olcu.DugmeYuksekligi(_sor), Ol(36));
            var sorGen = Olcu.DugmeGenisligi(_sor);
            var alt = Height - Ol(16);
            _not.Bounds = new Rectangle(x, alt - notYuk, genislik, notYuk);
            alt -= notYuk + Ol(8);
            _soru.Bounds = new Rectangle(x, alt - soruYuk, genislik - sorGen - Ol(8), soruYuk);
            _sor.Bounds = new Rectangle(x + genislik - sorGen, alt - soruYuk, sorGen, soruYuk);
            alt -= soruYuk + Ol(12);

            _kap.Bounds = new Rectangle(x, y, genislik + Ol(1), Math.Max(0, alt - y));
            IcerigiYerlestir(false);
        }
        finally
        {
            ResumeLayout(false);
            _yerlesiyor = false;
        }
    }

    private int IcerikYuksekligi(int genislik, bool yerlestir)
    {
        var kaydirma = -_kaydirma;
        var y = 0;
        void Koy(Control kontrol, int yukseklik, int sonraki)
        {
            if (yerlestir)
            {
                kontrol.Bounds = new Rectangle(0, y + kaydirma, genislik, yukseklik);
            }
            y += yukseklik + sonraki;
        }
        Koy(_aciklama, Olcu.Yukseklik(_aciklama, genislik), Ol(6));
        if (_durum.Visible)
        {
            Koy(_durum, Olcu.Yukseklik(_durum, genislik), Ol(6));
        }
        y += Ol(6);
        _listeUstu = y;
        Koy(_liste, Math.Max(1, _liste.IstenenYukseklik(genislik)), 0);
        _listeAlti = y;
        if (_oneriDugmeleri.Count > 0 && OnerilerGorunsunMu)
        {
            y += Ol(12);
            foreach (var dugme in _oneriDugmeleri)
            {
                Koy(dugme, Olcu.DugmeYuksekligi(dugme), Ol(6));
            }
        }
        return y;
    }

    private void IcerigiYerlestir(bool sonaKaydir)
    {
        if (_kap.Width <= 0 || _oneriDugmeleri.Count == 0)
        {
            return;
        }
        var cubukGen = SystemInformation.GetVerticalScrollBarWidthForDpi(DeviceDpi);
        var genislik = Math.Max(Ol(120), _kap.Width - Ol(1));
        var yukseklik = IcerikYuksekligi(genislik, false);
        var kayar = yukseklik > _kap.Height;
        if (kayar)
        {
            genislik = Math.Max(Ol(120), _kap.Width - cubukGen - Ol(6));
            yukseklik = IcerikYuksekligi(genislik, false);
        }
        var enFazla = Math.Max(0, yukseklik - _kap.Height);
        _kaydirma = Math.Clamp(sonaKaydir ? SonBalonKaydirmasi(genislik) : _kaydirma, 0, enFazla);
        _icerikGenisligi = genislik;
        _cubukGuncelleniyor = true;
        try
        {
            _cubuk.Visible = kayar;
            if (kayar)
            {
                _cubuk.Bounds = new Rectangle(_kap.Width - cubukGen, 0, cubukGen, _kap.Height);
                _cubuk.Minimum = 0;
                _cubuk.LargeChange = Math.Max(1, _kap.Height);
                _cubuk.SmallChange = Ol(40);
                _cubuk.Maximum = Math.Max(0, yukseklik - 1);
                _cubuk.Value = _kaydirma;
            }
        }
        finally
        {
            _cubukGuncelleniyor = false;
        }
        _kap.SuspendLayout();
        IcerikYuksekligi(genislik, true);
        _kap.ResumeLayout(false);
        _liste.Invalidate();
    }

    private int SonBalonKaydirmasi(int genislik) =>
        Math.Min(_listeUstu + _liste.SonBalonUstu(genislik), _listeAlti - _kap.Height);

    private void TekerlekDondu(object? gonderen, MouseEventArgs e)
    {
        if (!_cubuk.Visible)
        {
            return;
        }
        var adim = Math.Max(1, SystemInformation.MouseWheelScrollLines) * Olcu.SatirYuksekligi(Font);
        var yeni = Math.Clamp(_kaydirma - Math.Sign(e.Delta) * adim, 0, Math.Max(0, _cubuk.Maximum - _cubuk.LargeChange + 1));
        if (yeni != _kaydirma)
        {
            _cubuk.Value = yeni;
        }
        if (e is HandledMouseEventArgs islenen)
        {
            islenen.Handled = true;
        }
    }

    public int Kaydirma => _kaydirma;

    public bool KaydirmaCubuguGorunurMu => _cubuk.Visible;

    private void RenkleriUygula()
    {
        var palet = _tema.Etkin;
        BackColor = palet.Yuzey;
        _kap.BackColor = palet.Yuzey;
        _baslik.Appearance.ForeColor = palet.Baslik;
        _aciklama.Appearance.ForeColor = palet.IkincilMetin;
        _not.Appearance.ForeColor = palet.IkincilMetin;
        _durum.Appearance.ForeColor = palet.Durum(DurumRengi.Uyari).Yazi;
        AnaDugmeBicimi.Uygula(_sor, palet);
        _liste.Invalidate();
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var kalem = new Pen(_tema.Etkin.Cizgi);
        e.Graphics.DrawLine(kalem, 0, 0, 0, Height);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _tema.TemaDegisti -= _temaDegisti;
        }
        base.Dispose(disposing);
    }
}
