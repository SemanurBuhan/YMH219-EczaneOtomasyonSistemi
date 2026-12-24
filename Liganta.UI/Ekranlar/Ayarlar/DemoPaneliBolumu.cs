using Liganta.Core.Isler;
using DevExpress.XtraEditors;
using Liganta.Core.DisSistemler;
using Liganta.Core.Receteler;
using Liganta.UI.Ortak;
using Liganta.UI.Tema;

namespace Liganta.UI.Ekranlar.Ayarlar;

public partial class DemoPaneliBolumu : XtraScrollableControl, IDemoPaneliGorunumu
{
    private static readonly SimulatorDurumu[] Durumlar = Enum.GetValues<SimulatorDurumu>();
    private static readonly ReceteSenaryosu[] Senaryolar = Enum.GetValues<ReceteSenaryosu>();

    private readonly TemaYoneticisi? _tema;
    private IsTakipcisi? _isler;
    private readonly Dictionary<DisSistemTuru, ComboBoxEdit> _kutular = [];
    private DemoPaneliSunucusu? _sunucu;
    private bool _kuruluyor;

    public DemoPaneliBolumu()
        : this(null)
    {
    }

    public DemoPaneliBolumu(TemaYoneticisi? tema)
    {
        _tema = tema;
        InitializeComponent();
        _kutular[DisSistemTuru.Medula] = medulaKutusu;
        _kutular[DisSistemTuru.Its] = itsKutusu;
        _kutular[DisSistemTuru.Pos] = posKutusu;
        _kutular[DisSistemTuru.Sms] = smsKutusu;
        foreach (var kutu in _kutular.Values)
        {
            foreach (var durum in Durumlar)
            {
                kutu.Properties.Items.Add(DisSistemAdlari.DurumAdi(durum));
            }
        }
        foreach (var senaryo in Senaryolar)
        {
            senaryoKutusu.Properties.Items.Add(senaryo.Ad());
        }
        numaralarEtiketi.Text = $"Sıradaki reçete seçimi, henüz sorgulanmamış bir e-reçete numarası yazıldığında uygulanır. {EReceteBicimi.Aciklama} Hazır demo reçeteleri: {string.Join(", ", DemoEReceteleri.Numaralar)}.";
        if (_tema is not null)
        {
            numaralarEtiketi.Appearance.ForeColor = _tema.Etkin.IkincilMetin;
            numaralarEtiketi.Appearance.Options.UseForeColor = true;
            altBaslikEtiketi.Appearance.ForeColor = _tema.Etkin.IkincilMetin;
            altBaslikEtiketi.Appearance.Options.UseForeColor = true;
            sifirlaAciklamasi.Appearance.ForeColor = _tema.Etkin.IkincilMetin;
            sifirlaAciklamasi.Appearance.Options.UseForeColor = true;
            kurcalaAciklamasi.Appearance.ForeColor = _tema.Etkin.IkincilMetin;
            kurcalaAciklamasi.Appearance.Options.UseForeColor = true;
        }
    }

    public void SunucuBagla(DemoPaneliSunucusu sunucu, IsTakipcisi isler)
    {
        ArgumentNullException.ThrowIfNull(sunucu);
        ArgumentNullException.ThrowIfNull(isler);
        _sunucu = sunucu;
        _isler = isler;
        sunucu.Yukle();
    }

    public void DurumlariGoster(IReadOnlyDictionary<DisSistemTuru, SimulatorDurumu> durumlar)
    {
        _kuruluyor = true;
        try
        {
            foreach (var (sistem, kutu) in _kutular)
            {
                if (durumlar.TryGetValue(sistem, out var durum))
                {
                    kutu.SelectedIndex = Array.IndexOf(Durumlar, durum);
                }
            }
        }
        finally
        {
            _kuruluyor = false;
        }
    }

    public void SenaryoyuGoster(ReceteSenaryosu senaryo)
    {
        _kuruluyor = true;
        try
        {
            senaryoKutusu.SelectedIndex = Array.IndexOf(Senaryolar, senaryo);
        }
        finally
        {
            _kuruluyor = false;
        }
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        if (numaralarEtiketi is not null)
        {
            Yerlestir();
        }
        base.OnLayout(e);
    }

    private void Yerlestir()
    {
        var kullanilabilir = ClientSize.Width - Olcu.Ol(this, 24);
        var genislik = Math.Max(Olcu.Ol(this, 320), Math.Min(Olcu.Ol(this, 700), kullanilabilir));
        var ust = AutoScrollPosition.Y;
        baslikEtiketi.SetBounds(0, ust, genislik, Olcu.Yukseklik(baslikEtiketi, genislik));
        altBaslikEtiketi.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        altBaslikEtiketi.SetBounds(0, baslikEtiketi.Bottom + Olcu.Ol(this, 2), genislik, Olcu.Yukseklik(altBaslikEtiketi, genislik));
        var etiketSutunu = Olcu.Ol(this, 160);
        var kutuSutunu = Math.Clamp(genislik - etiketSutunu - sistemTablosu.Padding.Horizontal, Olcu.Ol(this, 160), Olcu.Ol(this, 300));
        var satirYuksekligi = Olcu.Ol(this, 46);
        sistemTablosu.AutoSize = false;
        sistemTablosu.ColumnStyles[0].Width = etiketSutunu;
        sistemTablosu.ColumnStyles[1].Width = kutuSutunu;
        foreach (RowStyle satir in sistemTablosu.RowStyles)
        {
            satir.Height = satirYuksekligi;
        }
        sistemTablosu.SetBounds(0, altBaslikEtiketi.Bottom + Olcu.Ol(this, 20), etiketSutunu + kutuSutunu, satirYuksekligi * sistemTablosu.RowCount);
        var y = sistemTablosu.Bottom + Olcu.Ol(this, 8);
        numaralarEtiketi.SetBounds(0, y, genislik, Olcu.Yukseklik(numaralarEtiketi, genislik));
        y = numaralarEtiketi.Bottom + Olcu.Ol(this, 16);
        varsayilanDugmesi.Top = y;
        y = varsayilanDugmesi.Bottom + Olcu.Ol(this, 32);
        y = DugmeyiVeAciklamayiKoy(kurcalaDugmesi, kurcalaAciklamasi, y, genislik, kullanilabilir) + Olcu.Ol(this, 32);
        var altSinir = DugmeyiVeAciklamayiKoy(sifirlaDugmesi, sifirlaAciklamasi, y, genislik, kullanilabilir) - ust + Olcu.Ol(this, 8);
        if (!AutoScroll)
        {
            AutoScroll = true;
        }
        if (AutoScrollMinSize.Height != altSinir)
        {
            AutoScrollMinSize = new Size(0, altSinir);
        }
    }

    private int DugmeyiVeAciklamayiKoy(SimpleButton dugme, LabelControl aciklama, int y, int genislik, int kullanilabilir)
    {
        dugme.Top = y;
        var aciklamaX = dugme.Right + Olcu.Ol(this, 20);
        var aciklamaGen = kullanilabilir - aciklamaX;
        if (aciklamaGen >= Olcu.Ol(this, 240))
        {
            aciklama.SetBounds(aciklamaX, y, aciklamaGen, Olcu.Yukseklik(aciklama, aciklamaGen));
        }
        else
        {
            aciklama.SetBounds(0, dugme.Bottom + Olcu.Ol(this, 8), genislik, Olcu.Yukseklik(aciklama, genislik));
        }
        return Math.Max(dugme.Bottom, aciklama.Bottom);
    }

    public void BildirimGoster(string mesaj, bool hata)
    {
        if (IsDisposed)
        {
            return;
        }
        altBaslikEtiketi.Text = mesaj;
        PerformLayout();
        if (_tema is not null)
        {
            var renk = _tema.DurumRenginiGetir(hata ? DurumRengi.Risk : DurumRengi.Uygun).Yazi;
            altBaslikEtiketi.Appearance.ForeColor = renk;
            altBaslikEtiketi.Appearance.Options.UseForeColor = true;
        }
    }

    public void MesgulGoster(bool mesgul)
    {
        if (!IsDisposed)
        {
            Enabled = !mesgul;
        }
    }

    public bool OnayIste(string metin, string onayMetni) => OnayPenceresi.Sor(FindForm(), metin, onayMetni);

    public void GirisEkraninaDon() => (FindForm() as AnaPencere)?.GirisEkraninaDon();

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            components?.Dispose();
        }
        base.Dispose(disposing);
    }

    private void DurumSecildi(object? gonderen, EventArgs e)
    {
        if (_kuruluyor || gonderen is not ComboBoxEdit kutu || kutu.SelectedIndex < 0)
        {
            return;
        }
        var sistem = _kutular.First(k => ReferenceEquals(k.Value, kutu)).Key;
        _sunucu?.DurumSec(sistem, Durumlar[kutu.SelectedIndex]);
    }

    private void SenaryoSecildi(object? gonderen, EventArgs e)
    {
        if (_kuruluyor || senaryoKutusu.SelectedIndex < 0)
        {
            return;
        }
        _sunucu?.SenaryoSec(Senaryolar[senaryoKutusu.SelectedIndex]);
    }

    private void VarsayilanaDonTiklandi(object? gonderen, EventArgs e) => _sunucu?.VarsayilanaDon();

    private void KurcalaTiklandi(object? gonderen, EventArgs e)
    {
        if (_sunucu is { } sunucu)
        {
            _isler?.Baslat(sunucu.KaydiKurcalaAsync, "KurcalaTiklandi");
        }
    }

    private void SifirlaTiklandi(object? gonderen, EventArgs e)
    {
        if (_sunucu is { } sunucu)
        {
            _isler?.Baslat(iptal => sunucu.VeriyiSifirlaAsync(iptal), "SifirlaTiklandi");
        }
    }
}
