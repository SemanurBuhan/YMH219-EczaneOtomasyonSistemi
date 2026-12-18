using System.Globalization;
using Liganta.Core.AnaSayfa;
using Liganta.Core.Isler;
using Liganta.Core.Urunler;
using Liganta.UI.Ekranlar.StokVeUrunler;
using Liganta.UI.Menu;
using Liganta.UI.Tema;

namespace Liganta.UI.Ekranlar.AnaSayfa;

public partial class AnaSayfaEkrani : UserControl, IAnaSayfaGorunumu, IYonlendirmeIsteyen
{
    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    private readonly TemaYoneticisi? _tema;
    private IsTakipcisi? _isler;
    private AnaSayfaSunucusu? _sunucu;

    public AnaSayfaEkrani()
        : this(null)
    {
    }

    public AnaSayfaEkrani(TemaYoneticisi? tema)
    {
        _tema = tema;
        InitializeComponent();
        if (_tema is not null)
        {
            _tema.TemaDegisti += TemaDegisti;
            RenkleriUygula();
        }
    }

    public event EventHandler<StokFiltresi>? StokAcilmasiIstendi;

    public void SunucuBagla(AnaSayfaSunucusu sunucu, IsTakipcisi isler)
    {
        ArgumentNullException.ThrowIfNull(sunucu);
        ArgumentNullException.ThrowIfNull(isler);
        _sunucu = sunucu;
        _isler = isler;
    }

    public void SelamGoster(string selam, string tarihMetni)
    {
        if (IsDisposed)
        {
            return;
        }
        selamEtiketi.Text = selam;
        tarihEtiketi.Text = tarihMetni;
    }

    public void KartlariGoster(StokOzeti stok)
    {
        if (IsDisposed)
        {
            return;
        }
        toplamDeger.Text = stok.ToplamUrunSayisi.ToString("N0", Turkce);
        toplamAlt.Text = "Stok kartı açık ürünler";
        kritikDeger.Text = stok.KritikStokUrunSayisi.ToString("N0", Turkce);
        kritikAlt.Text = "Siparişe ihtiyaç duyan ürün";
        miatDeger.Text = $"{stok.MiadiYaklasanKutuSayisi.ToString("N0", Turkce)} kutu";
        miatAlt.Text = $"{stok.MiadiYaklasanPartiSayisi} parti, satış değeri {Para.Metin(stok.MiadiYaklasanToplamDeger)}";
    }

    public void IsleriGoster(IReadOnlyList<IlgilenilecekIs> isler)
    {
        if (IsDisposed)
        {
            return;
        }
        foreach (Control eski in islerListesi.Controls.Cast<Control>().ToList())
        {
            islerListesi.Controls.Remove(eski);
            eski.Dispose();
        }
        islerAciklamasi.Text = isler.Count == 0 ? "Şu an ilgilenmeniz gereken bir iş yok." : "Önem sırasına göre";
        foreach (var isBilgisi in isler)
        {
            var satir = new IsSatiriKontrolu { Margin = new Padding(0, 0, 0, 8), Width = SatirGenisligi() };
            satir.Doldur(isBilgisi, _tema?.Etkin ?? TemaPaleti.Aydinlik);
            satir.BaglantiTikladi += (_, _) => IsBaglantisiTiklandi(isBilgisi);
            islerListesi.Controls.Add(satir);
        }
    }

    public void HataGoster(string mesaj)
    {
        if (IsDisposed)
        {
            return;
        }
        islerAciklamasi.Text = mesaj;
        islerAciklamasi.Appearance.ForeColor = _tema?.DurumRenginiGetir(DurumRengi.Risk).Yazi ?? Color.Firebrick;
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (_sunucu is { } sunucu && _isler is not null && !DesignMode)
        {
            _isler.Baslat(sunucu.YukleAsync, "yukle");
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (_tema is not null)
            {
                _tema.TemaDegisti -= TemaDegisti;
            }
            components?.Dispose();
        }
        base.Dispose(disposing);
    }

    private int SatirGenisligi() => Math.Max(300, islerListesi.ClientSize.Width - SystemInformation.VerticalScrollBarWidth);

    private void IslerListesiBoyutuDegisti(object? gonderen, EventArgs e)
    {
        var genislik = SatirGenisligi();
        foreach (Control satir in islerListesi.Controls)
        {
            satir.Width = genislik;
        }
    }

    private void IsBaglantisiTiklandi(IlgilenilecekIs isBilgisi)
    {
        var filtre = isBilgisi.Tur == IlgilenilecekIsTuru.KritikStok ? StokFiltresi.Kritik : StokFiltresi.MiadiYaklasan;
        StokAcilmasiIstendi?.Invoke(this, filtre);
    }

    private void TemaDegisti(object? gonderen, EventArgs e) => RenkleriUygula();

    private void RenkleriUygula()
    {
        if (_tema is null)
        {
            return;
        }
        var palet = _tema.Etkin;
        foreach (var kart in new[] { toplamKarti, kritikKarti, miatKarti, islerKarti })
        {
            kart.Appearance.BackColor = palet.Yuzey;
            kart.Appearance.Options.UseBackColor = true;
        }
        foreach (var baslik in new[] { toplamBaslik, kritikBaslik, miatBaslik, toplamAlt, kritikAlt, miatAlt, islerAciklamasi, tarihEtiketi })
        {
            baslik.Appearance.ForeColor = palet.IkincilMetin;
            baslik.Appearance.Options.UseForeColor = true;
        }
        foreach (var deger in new[] { toplamDeger, kritikDeger, miatDeger, selamEtiketi, islerBasligi })
        {
            deger.Appearance.ForeColor = palet.Baslik;
            deger.Appearance.Options.UseForeColor = true;
        }
    }
}
