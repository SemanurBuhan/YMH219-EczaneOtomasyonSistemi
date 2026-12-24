using System.Globalization;
using Liganta.Core.AnaSayfa;
using Liganta.Core.Isler;
using Liganta.Core.Urunler;
using Liganta.UI.Ekranlar.ItsVeKarekod;
using Liganta.UI.Ekranlar.StokVeUrunler;
using Liganta.UI.Menu;
using Liganta.UI.Tema;
using Liganta.UI.Ortak;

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
        BaslikPaneliYerlesimi.Bagla(baslikPaneli);
        foreach (var alt in new[] { toplamAlt, kritikAlt, miatAlt, toplamDeger, kritikDeger, miatDeger })
        {
            alt.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
            alt.Appearance.Options.UseTextOptions = true;
        }
        if (_tema is not null)
        {
            _tema.TemaDegisti += TemaDegisti;
            RenkleriUygula();
        }
    }

    public event EventHandler<StokFiltresi>? StokAcilmasiIstendi;

    public event EventHandler<string>? EkranAcilmasiIstendi;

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
        kritikDeger.Text = stok.KritikVeTukenenMetni;
        kritikAlt.Text = "Sipariş verilmesi gereken ürünler";
        miatDeger.Text = $"{stok.MiadiYaklasanKutuSayisi.ToString("N0", Turkce)} kutu";
        miatAlt.Text = $"{stok.MiadiYaklasanPartiSayisi} parti, satış değeri {Para.Metin(stok.MiadiYaklasanToplamDeger)}";
        KartlariYerlestir();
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
            var satir = new IsSatiriKontrolu { Margin = new Padding(0, 0, 0, 8) };
            satir.Doldur(isBilgisi, _tema?.Etkin ?? TemaPaleti.Aydinlik);
            satir.GenisligiAyarla(SatirGenisligi());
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

    private int SatirGenisligi() => Math.Max(Olcu.Ol(this, 160), islerListesi.Width - SystemInformation.VerticalScrollBarWidth - Olcu.Ol(this, 2));

    private void IslerListesiBoyutuDegisti(object? gonderen, EventArgs e)
    {
        var genislik = SatirGenisligi();
        islerListesi.SuspendLayout();
        foreach (var satir in islerListesi.Controls.OfType<IsSatiriKontrolu>())
        {
            satir.GenisligiAyarla(genislik);
        }
        islerListesi.ResumeLayout(true);
        if (islerListesi.HorizontalScroll.Visible)
        {
            islerListesi.AutoScroll = false;
            islerListesi.AutoScroll = true;
        }
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        KartlariYerlestir();
        base.OnLayout(e);
    }

    private void KartlariYerlestir()
    {
        if (kartDuzeni is null || toplamKarti is null)
        {
            return;
        }
        var kartGen = Math.Max(Olcu.Ol(this, 80), (ClientSize.Width - Padding.Horizontal) / 3 - toplamKarti.Margin.Horizontal - toplamKarti.Padding.Horizontal);
        var altYuk = new[] { toplamAlt, kritikAlt, miatAlt }.Max(a => Olcu.Yukseklik(a, kartGen));
        var baslikYuk = Olcu.SatirYuksekligi(Olcu.Yazi(toplamBaslik)) + Olcu.Ol(this, 4);
        var degerYuk = new[] { toplamDeger, kritikDeger, miatDeger }.Max(d => Olcu.Yukseklik(d, kartGen)) + Olcu.Ol(this, 2);
        foreach (var baslik in new[] { toplamBaslik, kritikBaslik, miatBaslik })
        {
            baslik.Height = baslikYuk;
        }
        foreach (var deger in new[] { toplamDeger, kritikDeger, miatDeger })
        {
            deger.Height = degerYuk;
        }
        var yukseklik = toplamKarti.Padding.Vertical + baslikYuk + degerYuk + altYuk + Olcu.Ol(this, 6) + kartDuzeni.Padding.Vertical;
        if (kartDuzeni.Height != yukseklik)
        {
            kartDuzeni.Height = yukseklik;
        }
    }

    private void IsBaglantisiTiklandi(IlgilenilecekIs isBilgisi)
    {
        if (isBilgisi.Tur == IlgilenilecekIsTuru.ItsFarki)
        {
            EkranAcilmasiIstendi?.Invoke(this, EkranKatalogu.ItsBasligi);
            return;
        }
        var filtre = isBilgisi.Tur switch
        {
            IlgilenilecekIsTuru.KritikStok => StokFiltresi.Kritik,
            IlgilenilecekIsTuru.TukenenStok => StokFiltresi.Tukenen,
            _ => StokFiltresi.MiadiYaklasan
        };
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
