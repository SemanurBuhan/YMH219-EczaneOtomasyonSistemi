using Liganta.Core.Isler;
using DevExpress.XtraEditors;
using Liganta.Core.DisSistemler;
using Liganta.UI.Ortak;
using Liganta.UI.Tema;

namespace Liganta.UI.Ekranlar.Ayarlar;

public partial class DemoPaneliBolumu : UserControl, IDemoPaneliGorunumu
{
    private static readonly SimulatorDurumu[] Durumlar = Enum.GetValues<SimulatorDurumu>();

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
        _kutular[DisSistemTuru.EFatura] = eFaturaKutusu;
        foreach (var kutu in _kutular.Values)
        {
            foreach (var durum in Durumlar)
            {
                kutu.Properties.Items.Add(DisSistemAdlari.DurumAdi(durum));
            }
        }
        if (_tema is not null)
        {
            altBaslikEtiketi.Appearance.ForeColor = _tema.Etkin.IkincilMetin;
            altBaslikEtiketi.Appearance.Options.UseForeColor = true;
            sifirlaAciklamasi.Appearance.ForeColor = _tema.Etkin.IkincilMetin;
            sifirlaAciklamasi.Appearance.Options.UseForeColor = true;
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

    public void BildirimGoster(string mesaj, bool hata)
    {
        if (IsDisposed)
        {
            return;
        }
        altBaslikEtiketi.Text = mesaj;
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

    private void VarsayilanaDonTiklandi(object? gonderen, EventArgs e) => _sunucu?.VarsayilanaDon();

    private void SifirlaTiklandi(object? gonderen, EventArgs e)
    {
        if (_sunucu is { } sunucu)
        {
            _isler?.Baslat(iptal => sunucu.VeriyiSifirlaAsync(iptal), "SifirlaTiklandi");
        }
    }
}
