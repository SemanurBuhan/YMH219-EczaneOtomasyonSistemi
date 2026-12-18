using Liganta.UI.Pencere;
using Liganta.UI.Uygulama;
using Liganta.Core.Isler;
using DevExpress.XtraEditors;
using Liganta.Core.Dogrulama;
using Liganta.Core.Kimlik;
using Liganta.UI.Tema;

namespace Liganta.UI.Ekranlar.Ayarlar;

public partial class ParolaPenceresi : XtraForm, IParolaGorunumu
{
    private readonly TemaYoneticisi? _tema;
    private readonly IsTakipcisi _isler;
    private readonly Dictionary<string, LabelControl> _hatalar = [];
    private ParolaSunucusu? _sunucu;

    public ParolaPenceresi()
        : this(null)
    {
    }

    public ParolaPenceresi(TemaYoneticisi? tema)
    {
        _tema = tema;
        InitializeComponent();
        _isler = FormIsleri.Bagla(this, "Parola");
        DiyalogCercevesi.Uygula(this, duzen, _tema);
        _hatalar[KullaniciAlanlari.EskiParola] = eskiParolaHatasi;
        _hatalar[KullaniciAlanlari.Parola] = yeniParolaHatasi;
        _hatalar[KullaniciAlanlari.ParolaTekrar] = yeniParolaTekrarHatasi;
        _hatalar[DogrulamaSonucu.GenelAlan] = genelHata;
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

    public string EskiParola => eskiParolaKutusu.Text;

    public string YeniParola => yeniParolaKutusu.Text;

    public string YeniParolaTekrar => yeniParolaTekrarKutusu.Text;

    public void Hazirla(string baslik, string aciklama, bool eskiParolaIste, string dugmeMetni)
    {
        Text = baslik;
        baslikEtiketi.Text = baslik;
        altBaslikEtiketi.Text = aciklama;
        eskiParolaEtiketi.Visible = eskiParolaIste;
        eskiParolaKutusu.Visible = eskiParolaIste;
        eskiParolaHatasi.Visible = eskiParolaIste;
        anaDugme.Text = dugmeMetni;
    }

    public void SunucuBagla(ParolaSunucusu sunucu)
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
