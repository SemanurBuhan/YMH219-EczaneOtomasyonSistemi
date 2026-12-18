using Liganta.UI.Pencere;
using Liganta.UI.Uygulama;
using Liganta.Core.Isler;
using DevExpress.XtraEditors;
using Liganta.Core.Dogrulama;
using Liganta.Core.Kimlik;
using Liganta.UI.Tema;

namespace Liganta.UI.Ekranlar.Ayarlar;

public partial class KullaniciEklePenceresi : XtraForm, IKullaniciEkleGorunumu
{
    private static readonly Rol[] Roller = Enum.GetValues<Rol>();

    private readonly TemaYoneticisi? _tema;
    private readonly IsTakipcisi _isler;
    private readonly Dictionary<string, LabelControl> _hatalar = [];
    private KullaniciEkleSunucusu? _sunucu;

    public KullaniciEklePenceresi()
        : this(null)
    {
    }

    public KullaniciEklePenceresi(TemaYoneticisi? tema)
    {
        _tema = tema;
        InitializeComponent();
        _isler = FormIsleri.Bagla(this, "Kullanıcı ekle");
        DiyalogCercevesi.Uygula(this, duzen, _tema);
        _hatalar[KullaniciAlanlari.AdSoyad] = adSoyadHatasi;
        _hatalar[KullaniciAlanlari.KullaniciAdi] = kullaniciAdiHatasi;
        _hatalar[KullaniciAlanlari.Rol] = rolHatasi;
        _hatalar[KullaniciAlanlari.Parola] = parolaHatasi;
        _hatalar[KullaniciAlanlari.ParolaTekrar] = parolaTekrarHatasi;
        _hatalar[DogrulamaSonucu.GenelAlan] = genelHata;
        foreach (var rol in Roller)
        {
            rolKutusu.Properties.Items.Add(RolYetkileri.RolAdi(rol));
        }
        rolKutusu.SelectedIndex = Roller.Length > 1 ? 1 : 0;
        if (_tema is not null)
        {
            AnaDugmeBicimi.Uygula(anaDugme, _tema.Etkin);
            var risk = _tema.DurumRenginiGetir(DurumRengi.Risk).Yazi;
            foreach (var etiket in _hatalar.Values)
            {
                etiket.Appearance.ForeColor = risk;
                etiket.Appearance.Options.UseForeColor = true;
            }
            altBaslikEtiketi.Appearance.ForeColor = _tema.Etkin.IkincilMetin;
            altBaslikEtiketi.Appearance.Options.UseForeColor = true;
        }
    }

    public string AdSoyad => adSoyadKutusu.Text;

    public string KullaniciAdi => kullaniciAdiKutusu.Text;

    public Rol SeciliRol => Roller[Math.Max(0, rolKutusu.SelectedIndex)];

    public string Parola => parolaKutusu.Text;

    public string ParolaTekrar => parolaTekrarKutusu.Text;

    public void SunucuBagla(KullaniciEkleSunucusu sunucu)
    {
        ArgumentNullException.ThrowIfNull(sunucu);
        _sunucu = sunucu;
    }

    public void HatalariTemizle()
    {
        foreach (var etiket in _hatalar.Values)
        {
            etiket.Text = string.Empty;
        }
    }

    public void HataGoster(string alan, string mesaj)
    {
        if (!IsDisposed && _hatalar.TryGetValue(alan, out var etiket))
        {
            etiket.Text = mesaj;
        }
    }

    public void MesgulGoster(bool mesgul)
    {
        if (!IsDisposed)
        {
            duzen.Enabled = !mesgul;
        }
    }

    public void Kapat()
    {
        if (!IsDisposed)
        {
            DialogResult = DialogResult.OK;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            components?.Dispose();
        }
        base.Dispose(disposing);
    }

    private void AnaDugmeTiklandi(object? gonderen, EventArgs e)
    {
        if (_sunucu is { } sunucu)
        {
            _isler.Baslat(iptal => sunucu.KaydetAsync(iptal), "AnaDugmeTiklandi");
        }
    }
}
