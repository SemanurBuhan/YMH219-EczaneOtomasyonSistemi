using System.Globalization;
using Liganta.Core.AnaSayfa;
using Liganta.Core.Isler;
using Liganta.Core.Urunler;
using Liganta.UI.Ekranlar.ItsVeKarekod;
using Liganta.UI.Ekranlar.StokDosyasi;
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
    private IStokDosyasiPenceresi? _dosyaPenceresi;
    private IReadOnlyList<BaslangicAdimi> _adimlar = [];
    private bool _yenilemeIstendi;

    public AnaSayfaEkrani()
        : this(null)
    {
    }

    public AnaSayfaEkrani(TemaYoneticisi? tema)
    {
        _tema = tema;
        InitializeComponent();
        BaslikPaneliYerlesimi.Bagla(baslikPaneli);
        foreach (var alt in new[] { toplamAlt, kritikAlt, miadAlt, toplamDeger, kritikDeger, miadDeger })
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

    public void DosyaPenceresiBagla(IStokDosyasiPenceresi pencere)
    {
        ArgumentNullException.ThrowIfNull(pencere);
        _dosyaPenceresi = pencere;
    }

    public void BaslangiciGoster(IReadOnlyList<BaslangicAdimi> adimlar)
    {
        ArgumentNullException.ThrowIfNull(adimlar);
        _adimlar = adimlar;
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

    public void KartlariGoster(StokOzeti stok, GunSatisi? satis)
    {
        if (IsDisposed)
        {
            return;
        }
        toplamBaslik.Text = satis is null ? "Toplam ürün" : "Bugünkü satış";
        toplamDeger.Text = satis?.TutarMetni ?? stok.ToplamUrunSayisi.ToString("N0", Turkce);
        toplamAlt.Text = satis?.AciklamaMetni ?? "Stok kartı açık ürünler";
        kritikDeger.Text = stok.KritikVeTukenenMetni;
        kritikAlt.Text = "Sipariş verilmesi gereken ürünler";
        miadDeger.Text = $"{stok.MiadiYaklasanKutuSayisi.ToString("N0", Turkce)} kutu";
        miadAlt.Text = $"{stok.MiadiYaklasanPartiSayisi} parti, satış değeri {Para.Metin(stok.MiadiYaklasanToplamDeger)}";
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
        islerBasligi.Text = _adimlar.Count > 0 ? "Eczanenizi hazırlayın" : "Şimdi ilgilenmeniz gerekenler";
        islerAciklamasi.Text = _adimlar.Count > 0
            ? $"{_adimlar.Count} adımdan {_adimlar.Count(a => a.Tamam)} tanesi tamam. İlk satıştan sonra bu liste kaybolur."
            : isler.Count == 0 ? "Şu an ilgilenmeniz gereken bir iş yok." : "Önem sırasına göre";
        foreach (var adim in _adimlar)
        {
            var satir = new IsSatiriKontrolu { Margin = new Padding(0, 0, 0, 8) };
            satir.Doldur(adim, _tema?.Etkin ?? TemaPaleti.Aydinlik);
            satir.GenisligiAyarla(SatirGenisligi());
            satir.BaglantiTikladi += (_, _) => AdimTiklandi(adim);
            islerListesi.Controls.Add(satir);
        }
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
        if (!DesignMode)
        {
            Yenile();
        }
    }

    public void Yenile()
    {
        if (_sunucu is not { } sunucu || _isler is not { } isler || IsDisposed)
        {
            return;
        }
        _yenilemeIstendi = true;
        isler.Baslat(async iptal =>
        {
            while (_yenilemeIstendi && !iptal.IsCancellationRequested)
            {
                _yenilemeIstendi = false;
                await sunucu.YukleAsync(iptal);
            }
        }, "yukle");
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
        var altYuk = new[] { toplamAlt, kritikAlt, miadAlt }.Max(a => Olcu.Yukseklik(a, kartGen));
        var baslikYuk = Olcu.SatirYuksekligi(Olcu.Yazi(toplamBaslik)) + Olcu.Ol(this, 4);
        var degerYuk = new[] { toplamDeger, kritikDeger, miadDeger }.Max(d => Olcu.Yukseklik(d, kartGen)) + Olcu.Ol(this, 2);
        foreach (var baslik in new[] { toplamBaslik, kritikBaslik, miadBaslik })
        {
            baslik.Height = baslikYuk;
        }
        foreach (var deger in new[] { toplamDeger, kritikDeger, miadDeger })
        {
            deger.Height = degerYuk;
        }
        var yukseklik = toplamKarti.Padding.Vertical + baslikYuk + degerYuk + altYuk + Olcu.Ol(this, 6) + kartDuzeni.Padding.Vertical;
        if (kartDuzeni.Height != yukseklik)
        {
            kartDuzeni.Height = yukseklik;
        }
    }

    private void AdimTiklandi(BaslangicAdimi adim)
    {
        switch (adim.Tur)
        {
            case BaslangicAdimiTuru.CalisanEkle:
                EkranAcilmasiIstendi?.Invoke(this, EkranKatalogu.AyarlarBasligi);
                break;
            case BaslangicAdimiTuru.KasaAc:
                EkranAcilmasiIstendi?.Invoke(this, EkranKatalogu.KasaBasligi);
                break;
            case BaslangicAdimiTuru.StokYukle when _isler is { } isler && _dosyaPenceresi?.Goster(FindForm(), isler) is not null:
                Yenile();
                break;
        }
    }

    private void IsBaglantisiTiklandi(IlgilenilecekIs isBilgisi)
    {
        var ekran = isBilgisi.Tur switch
        {
            IlgilenilecekIsTuru.ItsFarki => EkranKatalogu.ItsBasligi,
            IlgilenilecekIsTuru.BekleyenRecete => EkranKatalogu.ReceteBasligi,
            IlgilenilecekIsTuru.BitecekIlac or IlgilenilecekIsTuru.AcikVeresiye => EkranKatalogu.HastalarBasligi,
            IlgilenilecekIsTuru.SutOnayi => EkranKatalogu.SutTakibiBasligi,
            IlgilenilecekIsTuru.KapanmamisKasa => EkranKatalogu.KasaBasligi,
            _ => null
        };
        if (ekran is not null)
        {
            EkranAcilmasiIstendi?.Invoke(this, ekran);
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
        foreach (var kart in new[] { toplamKarti, kritikKarti, miadKarti, islerKarti })
        {
            kart.Appearance.BackColor = palet.Yuzey;
            kart.Appearance.Options.UseBackColor = true;
        }
        foreach (var baslik in new[] { toplamBaslik, kritikBaslik, miadBaslik, toplamAlt, kritikAlt, miadAlt, islerAciklamasi, tarihEtiketi })
        {
            baslik.Appearance.ForeColor = palet.IkincilMetin;
            baslik.Appearance.Options.UseForeColor = true;
        }
        foreach (var deger in new[] { toplamDeger, kritikDeger, miadDeger, selamEtiketi, islerBasligi })
        {
            deger.Appearance.ForeColor = palet.Baslik;
            deger.Appearance.Options.UseForeColor = true;
        }
    }
}
