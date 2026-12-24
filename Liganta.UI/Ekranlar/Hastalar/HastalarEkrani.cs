using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using Liganta.Core.Arayuzler;
using Liganta.Core.Cariler;
using Liganta.Core.Gunluk;
using Liganta.Core.Hastalar;
using Liganta.Core.Isler;
using Liganta.Core.Kalicilik;
using Liganta.Core.Kimlik;
using Liganta.Core.Sms;
using Liganta.Core.Urunler;
using Liganta.Core.Zaman;
using Liganta.UI.Ortak;
using Liganta.UI.Tema;
using Liganta.UI.Uygulama;

namespace Liganta.UI.Ekranlar.Hastalar;

public sealed class HastalarEkrani : UserControl, IEnAzYukseklikBildiren
{
    private enum Filtre
    {
        Tumu,
        IlaciBitiyor,
        VeresiyeVar
    }

    private static readonly int[] EsikSecenekleri = [5, 10, 15, 30];

    private readonly TemaYoneticisi _tema;
    private readonly IHastaServisi _hastalar;
    private readonly IKronikIlacServisi _ilaclar;
    private readonly ISmsServisi _sms;
    private readonly ICariServisi _cari;
    private readonly IYetkiDenetleyici _yetki;
    private readonly TimeProvider _saat;
    private readonly SemaphoreSlim _kilit;
    private readonly IsTakipcisi _isler;

    private readonly LabelControl _baslik = new() { Text = "Hastalar ve veresiye" };
    private readonly LabelControl _altBaslik = new();
    private readonly LabelControl _mesaj = new();
    private readonly SimpleButton _hastaEkle = new() { Text = "Hasta ekle" };

    private readonly PanelControl _solKart = new();
    private readonly TextEdit _arama = new();
    private readonly SimpleButton _tumu = new() { Text = "Tümü" };
    private readonly SimpleButton _ilacBitiyor = new() { Text = "İlacı bitiyor" };
    private readonly SimpleButton _veresiyeVar = new() { Text = "Veresiyesi var" };
    private readonly ComboBoxEdit _esik = new();
    private readonly LabelControl _esikEtiketi = new() { Text = "İlacı bitecekleri kaç gün önceden göster" };
    private readonly GridControl _liste = new();
    private readonly DisaAktarmaCubugu _aktarma = new() { EkranAdi = "Hastalar", Dock = DockStyle.None };
    private readonly GridView _listeGorunumu = new();

    private readonly PanelControl _detay = new();
    private readonly LabelControl _avatar = new();
    private readonly LabelControl _ad = new();
    private readonly LabelControl _ayrinti = new();
    private readonly SimpleButton _duzenle = new() { Text = "Bilgileri düzenle" };
    private readonly SimpleButton _pasif = new() { Text = "Pasifleştir" };
    private readonly LabelControl _ilacBasligi = new() { Text = "Düzenli kullandığı ilaçlar" };
    private readonly GridControl _ilacListesi = new();
    private readonly GridView _ilacGorunumu = new();
    private readonly SimpleButton _ilacEkle = new() { Text = "İlaç ekle" };
    private readonly SimpleButton _yeniAlim = new() { Text = "Yeni alım yazıldı" };
    private readonly SimpleButton _takibiBirak = new() { Text = "Takibi bırak" };
    private readonly PanelControl _veresiyeKarti = new();
    private readonly LabelControl _borc = new();
    private readonly LabelControl _borcAyrinti = new();
    private readonly SimpleButton _tahsilEt = new() { Text = "Tahsil et" };
    private readonly SimpleButton _hesapDokumu = new() { Text = "Hesap dökümü" };
    private readonly SimpleButton _hesapAc = new() { Text = "Veresiye hesabı aç" };
    private readonly PanelControl _izinKarti = new();
    private readonly LabelControl _izinDurumu = new();
    private readonly LabelControl _izinAyrinti = new();
    private readonly SimpleButton _izinDegistir = new() { Text = "SMS iznini aç" };
    private readonly SimpleButton _smsGonder = new() { Text = "İlacınız bitiyor SMS'i gönder" };
    private readonly SimpleButton _gonderilenler = new() { Text = "Gönderilenler" };
    private readonly SimpleButton _iptalYaniti = new() { Text = "IPTAL yanıtı (simülatör)" };

    private Filtre _filtre = Filtre.Tumu;
    private List<Hasta> _tumHastalar = [];
    private Dictionary<Guid, CariHesapOzeti> _borclular = [];
    private List<KronikBitisSatiri> _bitenler = [];
    private int _kayitSayisi;
    private Guid? _seciliId;
    private Hasta? _secili;
    private CariHesapOzeti? _seciliHesap;
    private List<KronikIlac> _seciliIlaclar = [];
    private int _esikGun = 15;
    private bool _esikYukleniyor;
    private bool _yukleniyor;
    private System.Windows.Forms.Timer? _aramaZamanlayici;

    public HastalarEkrani(
        TemaYoneticisi tema,
        IHastaServisi hastalar,
        IKronikIlacServisi ilaclar,
        ISmsServisi sms,
        ICariServisi cari,
        IYetkiDenetleyici yetki,
        TimeProvider saat,
        SemaphoreSlim kilit,
        IsTakipcisi isler)
    {
        ArgumentNullException.ThrowIfNull(tema);
        ArgumentNullException.ThrowIfNull(hastalar);
        ArgumentNullException.ThrowIfNull(ilaclar);
        ArgumentNullException.ThrowIfNull(sms);
        ArgumentNullException.ThrowIfNull(cari);
        ArgumentNullException.ThrowIfNull(yetki);
        ArgumentNullException.ThrowIfNull(saat);
        ArgumentNullException.ThrowIfNull(kilit);
        ArgumentNullException.ThrowIfNull(isler);
        _tema = tema;
        _hastalar = hastalar;
        _ilaclar = ilaclar;
        _sms = sms;
        _cari = cari;
        _yetki = yetki;
        _saat = saat;
        _kilit = kilit;
        _isler = isler;
        Name = "HastalarEkrani";
        Size = new Size(1100, 720);
        Kur();
        _tema.TemaDegisti += TemaDegisti;
        RenkleriUygula();
    }

    private bool HastaYetkisiVar => _yetki.YetkisiVarMi(Yetki.Hastalar);

    private bool CariYetkisiVar => _yetki.YetkisiVarMi(Yetki.CariVeVeresiye);

    private DateOnly Bugun => TurkiyeSaati.Gun(TurkiyeSaati.SimdiUtc(_saat));

    private int Ol(int piksel) => Olcu.Ol(this, piksel);

    private const int Kenar = 32;
    private const int UstBaslangic = 116;
    private const int GenisSinir = 900;
    private const int DarListeYuksekligi = 380;
    private const int KartYuksekligi = 254;

    private bool GenisMi(int genislik) => genislik - 2 * Ol(Kenar) >= Ol(GenisSinir);

    private int DetayEnAzYuksekligi(int detayGenisligi)
    {
        var kartlar = KartlarYanYanaMi(detayGenisligi) ? Ol(KartYuksekligi) : 2 * Ol(KartYuksekligi) + Ol(10);
        return Ol(110) + Ol(140) + Ol(48) + kartlar + Ol(16);
    }

    private bool KartlarYanYanaMi(int detayGenisligi) => detayGenisligi - Ol(32) >= Ol(560);

    public int EnAzYukseklik(int genislik)
    {
        var icGen = genislik - 2 * Ol(Kenar);
        if (GenisMi(genislik))
        {
            return Ol(UstBaslangic) + DetayEnAzYuksekligi(icGen - SolGenislik(icGen) - Ol(16)) + Ol(24);
        }
        return Ol(UstBaslangic) + Ol(DarListeYuksekligi) + Ol(16) + DetayEnAzYuksekligi(icGen) + Ol(24);
    }

    private int SolGenislik(int icGen) => Math.Clamp(icGen * 36 / 100, Ol(330), Ol(400));

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        Yerlestir();
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        Yerlestir();
    }

    private bool _yerlesiyor;

    private void Yerlestir()
    {
        if (_yerlesiyor || IsDisposed || ClientSize.Width <= 0)
        {
            return;
        }
        _yerlesiyor = true;
        SuspendLayout();
        try
        {
            var kenar = Ol(Kenar);
            var icGen = ClientSize.Width - 2 * kenar;
            var dugmeYuk = Olcu.DugmeYuksekligi(_hastaEkle);
            var ekleGen = Olcu.DugmeGenisligi(_hastaEkle);
            _hastaEkle.SetBounds(kenar + icGen - ekleGen, Ol(20), ekleGen, dugmeYuk);
            var baslikGen = Math.Max(Ol(120), icGen - (_hastaEkle.Visible ? ekleGen + Ol(16) : 0));
            _baslik.Location = new Point(kenar, Ol(20));
            _altBaslik.SetBounds(kenar, Ol(56), baslikGen, Olcu.SatirYuksekligi(Olcu.Yazi(_altBaslik)));
            _mesaj.SetBounds(kenar, Ol(84), icGen, Math.Max(Ol(24), Olcu.Yukseklik(_mesaj, icGen)));
            var ust = Math.Max(Ol(UstBaslangic), _mesaj.Bottom + Ol(8));
            var alt = ClientSize.Height - Ol(24);
            if (GenisMi(ClientSize.Width))
            {
                var solGen = SolGenislik(icGen);
                _solKart.SetBounds(kenar, ust, solGen, alt - ust);
                _detay.SetBounds(kenar + solGen + Ol(16), ust, icGen - solGen - Ol(16), alt - ust);
            }
            else
            {
                _solKart.SetBounds(kenar, ust, icGen, Ol(DarListeYuksekligi));
                var detayUst = ust + Ol(DarListeYuksekligi) + Ol(16);
                _detay.SetBounds(kenar, detayUst, icGen, Math.Max(alt - detayUst, DetayEnAzYuksekligi(icGen)));
            }
            SolKartiYerlestir();
            DetayiYerlestir();
        }
        finally
        {
            ResumeLayout(false);
            _yerlesiyor = false;
        }
    }

    private int Akit(IEnumerable<Control> kontroller, int x, int y, int genislik)
    {
        var satirX = x;
        var satirY = y;
        var satirYuk = 0;
        foreach (var kontrol in kontroller.Where(k => k.Visible))
        {
            var gen = kontrol is SimpleButton dugme ? Olcu.DugmeGenisligi(dugme) : kontrol.Width;
            var yuk = kontrol is SimpleButton d ? Olcu.DugmeYuksekligi(d) : kontrol.Height;
            if (satirX > x && satirX + gen > x + genislik)
            {
                satirX = x;
                satirY += satirYuk + Ol(6);
                satirYuk = 0;
            }
            kontrol.SetBounds(satirX, satirY, Math.Min(gen, genislik), yuk);
            satirX += gen + Ol(6);
            satirYuk = Math.Max(satirYuk, yuk);
        }
        return satirY + satirYuk;
    }

    private void SolKartiYerlestir()
    {
        var ic = Ol(12);
        var gen = _solKart.ClientSize.Width - 2 * ic;
        _arama.SetBounds(ic, ic, gen, _arama.Height);
        var y = Akit([_tumu, _ilacBitiyor, _veresiyeVar], ic, _arama.Bottom + Ol(10), gen) + Ol(10);
        if (_esik.Visible)
        {
            var esikGen = Ol(110);
            var etiketGen = Math.Max(Ol(80), gen - esikGen - Ol(12));
            var etiketYuk = Math.Max(_esik.Height, Olcu.Yukseklik(_esikEtiketi, etiketGen));
            _esikEtiketi.SetBounds(ic, y, etiketGen, etiketYuk);
            _esik.SetBounds(ic + gen - esikGen, y + (etiketYuk - _esik.Height) / 2, esikGen, _esik.Height);
            y += etiketYuk + Ol(8);
        }
        var aktarmaYuk = _aktarma.Yetkili ? Ol(48) : 0;
        _liste.SetBounds(0, y, _solKart.ClientSize.Width, Math.Max(Ol(80), _solKart.ClientSize.Height - y - aktarmaYuk));
        _aktarma.SetBounds(0, _liste.Bottom, _solKart.ClientSize.Width, Ol(48));
    }

    private void DetayiYerlestir()
    {
        if (!_detay.Visible)
        {
            return;
        }
        var ic = Ol(16);
        var gen = _detay.ClientSize.Width - 2 * ic;
        _avatar.SetBounds(ic, ic, Ol(52), Ol(52));
        var dugmeler = new List<SimpleButton>();
        if (_pasif.Visible)
        {
            dugmeler.Add(_duzenle);
            dugmeler.Add(_pasif);
        }
        var dugmeGen = dugmeler.Sum(d => Olcu.DugmeGenisligi(d) + Ol(6));
        var adX = _avatar.Right + Ol(14);
        var adGen = gen + ic - adX - dugmeGen - Ol(8);
        var y = _avatar.Bottom + Ol(14);
        if (adGen >= Ol(180))
        {
            var dx = ic + gen;
            foreach (var dugme in Enumerable.Reverse(dugmeler))
            {
                var dg = Olcu.DugmeGenisligi(dugme);
                dx -= dg;
                dugme.SetBounds(dx, ic + Ol(8), dg, Olcu.DugmeYuksekligi(dugme));
                dx -= Ol(6);
            }
        }
        else
        {
            adGen = gen + ic - adX;
            y = Akit(dugmeler, ic, y, gen) + Ol(12);
        }
        _ad.SetBounds(adX, ic, adGen, Olcu.SatirYuksekligi(Olcu.Yazi(_ad)) + Ol(2));
        _ayrinti.SetBounds(adX, _ad.Bottom + Ol(4), adGen, Olcu.SatirYuksekligi(Olcu.Yazi(_ayrinti)));

        var yanYana = KartlarYanYanaMi(_detay.ClientSize.Width);
        var kartlar = new[] { _veresiyeKarti, _izinKarti }.Where(k => k.Visible).ToList();
        var kartYuk = Ol(KartYuksekligi);
        var kartAlani = kartlar.Count == 0 ? 0 : yanYana || kartlar.Count == 1 ? kartYuk : 2 * kartYuk + Ol(10);
        var altSinir = _detay.ClientSize.Height - ic;
        if (_ilacListesi.Visible)
        {
            var baslikYuk = Olcu.SatirYuksekligi(Olcu.Yazi(_ilacBasligi)) + Ol(4);
            _ilacBasligi.SetBounds(ic, y, gen, baslikYuk);
            y += baslikYuk + Ol(4);
            var ilacDugmeleri = new Control[] { _ilacEkle, _yeniAlim, _takibiBirak };
            var dugmeSatiri = Olcu.DugmeYuksekligi(_ilacEkle);
            var listeYuk = Math.Max(Ol(120), altSinir - kartAlani - (kartAlani > 0 ? Ol(12) : 0) - dugmeSatiri - Ol(8) - y);
            _ilacListesi.SetBounds(ic, y, gen, listeYuk);
            y = Akit(ilacDugmeleri, ic, _ilacListesi.Bottom + Ol(8), gen) + Ol(12);
        }
        var kartY = _ilacListesi.Visible ? Math.Max(y, altSinir - kartAlani) : y;
        if (kartlar.Count == 2 && yanYana)
        {
            var veresiyeGen = Math.Clamp((gen - Ol(10)) * 45 / 100, Ol(260), Ol(340));
            KartiYerlestir(_veresiyeKarti, ic, kartY, veresiyeGen, kartYuk);
            KartiYerlestir(_izinKarti, ic + veresiyeGen + Ol(10), kartY, gen - veresiyeGen - Ol(10), kartYuk);
        }
        else
        {
            foreach (var kart in kartlar)
            {
                KartiYerlestir(kart, ic, kartY, kartlar.Count == 1 && yanYana ? Math.Min(gen, Ol(400)) : gen, kartYuk);
                kartY += kartYuk + Ol(10);
            }
        }
    }

    private void KartiYerlestir(PanelControl kart, int x, int y, int genislik, int yukseklik)
    {
        kart.SetBounds(x, y, genislik, yukseklik);
        var ic = Ol(14);
        var gen = genislik - 2 * ic;
        if (ReferenceEquals(kart, _veresiyeKarti))
        {
            _borcAyrinti.SetBounds(ic, Ol(84), gen, Ol(80));
            Akit([_tahsilEt, _hesapDokumu, _hesapAc], ic, Ol(188), gen);
            return;
        }
        var ayrintiYuk = Math.Max(Ol(40), Math.Min(Ol(66), Olcu.Yukseklik(_izinAyrinti, gen)));
        _izinAyrinti.SetBounds(ic, Ol(62), gen, ayrintiYuk);
        var dy = Akit([_izinDegistir, _gonderilenler], ic, _izinAyrinti.Bottom + Ol(4), gen) + Ol(6);
        _smsGonder.SetBounds(ic, dy, Math.Min(gen, Math.Max(Ol(274), Olcu.DugmeGenisligi(_smsGonder))), Olcu.DugmeYuksekligi(_smsGonder));
        _iptalYaniti.SetBounds(ic, _smsGonder.Bottom + Ol(6), Math.Min(gen, Math.Max(Ol(274), Olcu.DugmeGenisligi(_iptalYaniti))), Olcu.DugmeYuksekligi(_iptalYaniti));
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (!DesignMode)
        {
            _isler.Baslat(iptal => YenileAsync(iptal, true), "hastalar-yukle");
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _tema.TemaDegisti -= TemaDegisti;
            _aramaZamanlayici?.Dispose();
        }
        base.Dispose(disposing);
    }

    private static Font Baslikli(float punto) => new("Segoe UI Variable Display", punto, FontStyle.Bold);

    private void Kur()
    {
        _baslik.Appearance.Font = Baslikli(18F);
        _baslik.Appearance.Options.UseFont = true;
        _baslik.Location = new Point(32, 20);
        _altBaslik.Location = new Point(32, 56);
        _altBaslik.AutoSizeMode = LabelAutoSizeMode.None;
        _altBaslik.Size = new Size(700, 22);
        _mesaj.AutoSizeMode = LabelAutoSizeMode.None;
        _mesaj.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _mesaj.Location = new Point(32, 84);
        _mesaj.Size = new Size(1030, 24);
        _hastaEkle.SetBounds(940, 20, 120, 38);
        _hastaEkle.Click += (_, _) => HastaEkleIstendi();

        _solKart.BorderStyle = BorderStyles.Simple;
        _solKart.SetBounds(32, 116, 400, 580);
        _arama.SetBounds(12, 12, 376, 30);
        _arama.Properties.NullValuePrompt = "Ad, T.C. veya telefon";
        _arama.Properties.NullValuePromptShowForEmptyValue = true;
        _arama.EditValueChanged += (_, _) => AramaBekle();
        _tumu.SetBounds(12, 52, 76, 32);
        _ilacBitiyor.SetBounds(94, 52, 130, 32);
        _veresiyeVar.SetBounds(230, 52, 158, 32);
        _tumu.Click += (_, _) => FiltreSec(Filtre.Tumu);
        _ilacBitiyor.Click += (_, _) => FiltreSec(Filtre.IlaciBitiyor);
        _veresiyeVar.Click += (_, _) => FiltreSec(Filtre.VeresiyeVar);
        _esikEtiketi.AutoSizeMode = LabelAutoSizeMode.None;
        _esikEtiketi.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _esikEtiketi.SetBounds(12, 94, 250, 34);
        _esik.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        foreach (var gun in EsikSecenekleri)
        {
            _esik.Properties.Items.Add($"{gun} gün");
        }
        _esik.SetBounds(278, 98, 110, 28);
        _esik.SelectedIndexChanged += (_, _) => EsikSecildi();

        _liste.MainView = _listeGorunumu;
        _liste.ViewCollection.Add(_listeGorunumu);
        _listeGorunumu.GridControl = _liste;
        _listeGorunumu.OptionsBehavior.Editable = false;
        _listeGorunumu.OptionsView.ShowGroupPanel = false;
        _listeGorunumu.OptionsView.ShowIndicator = false;
        _listeGorunumu.OptionsView.ShowColumnHeaders = false;
        _listeGorunumu.OptionsView.ColumnAutoWidth = true;
        _listeGorunumu.RowHeight = 44;
        _listeGorunumu.OptionsSelection.EnableAppearanceFocusedCell = false;
        _listeGorunumu.FocusedRowChanged += (_, e) => SatirSecildi(e.FocusedRowHandle);
        _listeGorunumu.RowCellStyle += ListeHucresiniBoya;
        _liste.SetBounds(0, 136, 398, 442);
        _solKart.Controls.AddRange([_arama, _tumu, _ilacBitiyor, _veresiyeVar, _esikEtiketi, _esik, _liste, _aktarma]);
        _aktarma.Tablo = _liste;

        _detay.BorderStyle = BorderStyles.Simple;
        _detay.SetBounds(448, 116, 614, 580);
        _avatar.AutoSizeMode = LabelAutoSizeMode.None;
        _avatar.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        _avatar.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _avatar.Appearance.Font = Baslikli(12F);
        _avatar.Appearance.Options.UseFont = true;
        _avatar.Appearance.Options.UseTextOptions = true;
        _avatar.SetBounds(16, 16, 52, 52);
        _ad.Appearance.Font = Baslikli(14F);
        _ad.Appearance.Options.UseFont = true;
        _ad.AutoSizeMode = LabelAutoSizeMode.None;
        _ad.SetBounds(82, 16, 330, 26);
        _ayrinti.AutoSizeMode = LabelAutoSizeMode.None;
        _ayrinti.SetBounds(82, 46, 330, 22);
        _duzenle.SetBounds(330, 24, 150, 34);
        _pasif.SetBounds(486, 24, 112, 34);
        _duzenle.Click += (_, _) => DuzenleIstendi();
        _pasif.Click += (_, _) => PasifIstendi();

        _ilacBasligi.Appearance.Font = Baslikli(11F);
        _ilacBasligi.Appearance.Options.UseFont = true;
        _ilacBasligi.Location = new Point(16, 84);
        _ilacListesi.MainView = _ilacGorunumu;
        _ilacListesi.ViewCollection.Add(_ilacGorunumu);
        _ilacGorunumu.GridControl = _ilacListesi;
        _ilacGorunumu.OptionsBehavior.Editable = false;
        _ilacGorunumu.OptionsView.ShowGroupPanel = false;
        _ilacGorunumu.OptionsView.ShowIndicator = false;
        _ilacGorunumu.RowHeight = 32;
        _ilacGorunumu.RowCellStyle += IlacHucresiniBoya;
        _ilacListesi.SetBounds(16, 110, 582, 150);
        _ilacEkle.SetBounds(16, 268, 100, 32);
        _yeniAlim.SetBounds(122, 268, 160, 32);
        _takibiBirak.SetBounds(288, 268, 120, 32);
        _ilacEkle.Click += (_, _) => IlacEkleIstendi();
        _yeniAlim.Click += (_, _) => YeniAlimIstendi();
        _takibiBirak.Click += (_, _) => TakibiBirakIstendi();

        _veresiyeKarti.BorderStyle = BorderStyles.Simple;
        _veresiyeKarti.SetBounds(16, 312, 270, 254);
        var veresiyeBasligi = new LabelControl { Text = "Veresiye", Location = new Point(14, 12) };
        veresiyeBasligi.Appearance.Font = Baslikli(11F);
        veresiyeBasligi.Appearance.Options.UseFont = true;
        _borc.Appearance.Font = Baslikli(18F);
        _borc.Appearance.Options.UseFont = true;
        _borc.Location = new Point(14, 42);
        _borcAyrinti.AutoSizeMode = LabelAutoSizeMode.None;
        _borcAyrinti.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _borcAyrinti.SetBounds(14, 84, 242, 80);
        _tahsilEt.SetBounds(14, 188, 90, 36);
        _hesapDokumu.SetBounds(110, 188, 132, 36);
        _hesapAc.SetBounds(14, 188, 180, 36);
        _tahsilEt.Click += (_, _) => TahsilatIstendi();
        _hesapDokumu.Click += (_, _) => DokumIstendi();
        _hesapAc.Click += (_, _) => HesapAcIstendi();
        _veresiyeKarti.Controls.AddRange([veresiyeBasligi, _borc, _borcAyrinti, _tahsilEt, _hesapDokumu, _hesapAc]);

        _izinKarti.BorderStyle = BorderStyles.Simple;
        _izinKarti.SetBounds(296, 312, 302, 254);
        var izinBasligi = new LabelControl { Text = "İzinler ve hatırlatma", Location = new Point(14, 12) };
        izinBasligi.Appearance.Font = Baslikli(11F);
        izinBasligi.Appearance.Options.UseFont = true;
        _izinDurumu.Location = new Point(14, 40);
        _izinAyrinti.AutoSizeMode = LabelAutoSizeMode.None;
        _izinAyrinti.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _izinAyrinti.SetBounds(14, 62, 274, 66);
        _izinDegistir.SetBounds(14, 132, 150, 30);
        _gonderilenler.SetBounds(170, 132, 118, 30);
        _smsGonder.SetBounds(14, 168, 274, 30);
        _iptalYaniti.SetBounds(14, 204, 274, 28);
        _izinDegistir.Click += (_, _) => IzinIstendi();
        _smsGonder.Click += (_, _) => SmsIstendi();
        _gonderilenler.Click += (_, _) => GonderilenlerIstendi();
        _iptalYaniti.Click += (_, _) => IptalYanitiIstendi();
        _izinKarti.Controls.AddRange([izinBasligi, _izinDurumu, _izinAyrinti, _izinDegistir, _gonderilenler, _smsGonder, _iptalYaniti]);

        _detay.Resize += (_, _) => DetayiYerlestir();
        _solKart.Resize += (_, _) => SolKartiYerlestir();
        _detay.Controls.AddRange([_avatar, _ad, _ayrinti, _duzenle, _pasif, _ilacBasligi, _ilacListesi, _ilacEkle, _yeniAlim, _takibiBirak, _veresiyeKarti, _izinKarti]);
        Controls.AddRange([_baslik, _altBaslik, _hastaEkle, _mesaj, _solKart, _detay]);
        _detay.Visible = false;
    }

    private void RenkleriUygula()
    {
        var palet = _tema.Etkin;
        _baslik.Appearance.ForeColor = palet.Baslik;
        _baslik.Appearance.Options.UseForeColor = true;
        foreach (var etiket in new[] { _altBaslik, _ayrinti, _esikEtiketi, _borcAyrinti, _izinAyrinti })
        {
            etiket.Appearance.ForeColor = palet.IkincilMetin;
            etiket.Appearance.Options.UseForeColor = true;
        }
        foreach (var etiket in new[] { _ad, _borc, _izinDurumu, _ilacBasligi })
        {
            etiket.Appearance.ForeColor = palet.Baslik;
            etiket.Appearance.Options.UseForeColor = true;
        }
        _avatar.Appearance.BackColor = palet.AnaDugme;
        _avatar.Appearance.ForeColor = Color.White;
        _avatar.Appearance.Options.UseBackColor = true;
        _avatar.Appearance.Options.UseForeColor = true;
        foreach (var kart in new[] { _solKart, _detay, _veresiyeKarti, _izinKarti })
        {
            kart.Appearance.BackColor = palet.Yuzey;
            kart.Appearance.Options.UseBackColor = true;
        }
        AnaDugmeBicimi.Uygula(_hastaEkle, palet);
        FiltreRenkleri();
    }

    private void FiltreRenkleri()
    {
        var palet = _tema.Etkin;
        foreach (var (dugme, filtre) in new[] { (_tumu, Filtre.Tumu), (_ilacBitiyor, Filtre.IlaciBitiyor), (_veresiyeVar, Filtre.VeresiyeVar) })
        {
            var secili = filtre == _filtre;
            dugme.Appearance.BackColor = secili ? palet.AnaDugme : palet.Yuzey;
            dugme.Appearance.ForeColor = secili ? Color.White : palet.Metin;
            dugme.Appearance.BorderColor = secili ? palet.AnaDugme : palet.Cizgi;
            dugme.Appearance.Options.UseBackColor = true;
            dugme.Appearance.Options.UseForeColor = true;
            dugme.Appearance.Options.UseBorderColor = true;
        }
    }

    private void TemaDegisti(object? gonderen, EventArgs e) => RenkleriUygula();

    private void MesajGoster(string metin, DurumRengi renk)
    {
        if (IsDisposed)
        {
            return;
        }
        var cift = _tema.DurumRenginiGetir(renk);
        _mesaj.Text = metin;
        _mesaj.Appearance.ForeColor = cift.Yazi;
        _mesaj.Appearance.Options.UseForeColor = true;
    }

    private void HatayiGoster(Exception hata)
    {
        var bilinen = hata is HastaHatasi or SmsHatasi or CariHatasi or YetkisizIslemHatasi or OturumGecersizHatasi or ArgumentException;
        if (!bilinen)
        {
            HataYoneticisi.Gunluge("Hastalar", hata);
        }
        MesajGoster(bilinen ? hata.Message : KullaniciHataMesaji.Olustur(hata, HataYoneticisi.GunlukKlasoru), DurumRengi.Risk);
    }

    private async Task<T> KilitliAsync<T>(Func<Task<T>> is_)
    {
        await _kilit.WaitAsync(_isler.Iptal);
        try
        {
            return await is_();
        }
        finally
        {
            _kilit.Release();
        }
    }

    private void Arayuzde(Action eylem)
    {
        if (!IsDisposed && IsHandleCreated)
        {
            BeginInvoke(eylem);
        }
    }

    private void Calistir(string ad, Func<Task> is_, string? basari = null)
    {
        _isler.Baslat(async iptal =>
        {
            try
            {
                await KilitliAsync(async () =>
                {
                    await is_();
                    return 0;
                });
                if (basari is not null)
                {
                    Arayuzde(() => MesajGoster(basari, DurumRengi.Uygun));
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception hata) when (!iptal.IsCancellationRequested)
            {
                Arayuzde(() => HatayiGoster(hata));
            }
        }, ad);
    }

    private async Task YenileAsync(CancellationToken iptal, bool esikOku)
    {
        try
        {
            await KilitliAsync(async () =>
            {
                if (esikOku && HastaYetkisiVar)
                {
                    _esikGun = await _ilaclar.EsikGetirAsync(_isler.Iptal);
                }
                await ListeyiYukleAsync();
                await DetayiYukleKilitsizAsync();
                return 0;
            });
            Arayuzde(() =>
            {
                EsikKutusunuGuncelle();
                ListeyiGoster();
                DetayiGoster();
            });
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception hata) when (!iptal.IsCancellationRequested)
        {
            Arayuzde(() => HatayiGoster(hata));
        }
    }

    private async Task ListeyiYukleAsync()
    {
        _tumHastalar = (await _hastalar.ListeGetirAsync(_arama.Text, 300, _isler.Iptal)).ToList();
        _kayitSayisi = await _hastalar.KayitSayisiAsync(_isler.Iptal);
        _borclular = CariYetkisiVar
            ? (await _cari.BorcluHesaplariGetirAsync(_isler.Iptal)).Where(h => h.HastaId is not null).ToDictionary(h => h.HastaId!.Value)
            : [];
        _bitenler = HastaYetkisiVar ? (await _ilaclar.BitisListesiAsync(_esikGun, _isler.Iptal)).ToList() : [];
        if (_seciliId is null || _tumHastalar.All(h => h.Id != _seciliId))
        {
            _seciliId = _tumHastalar.FirstOrDefault()?.Id;
        }
    }

    private async Task DetayiYukleKilitsizAsync()
    {
        if (_seciliId is not { } id)
        {
            _secili = null;
            return;
        }
        _secili = await _hastalar.GetirAsync(id, _isler.Iptal);
        _seciliIlaclar = HastaYetkisiVar ? (await _ilaclar.HastaninIlaclariAsync(id, _isler.Iptal)).ToList() : [];
        _seciliHesap = CariYetkisiVar ? await _cari.HastaHesabiGetirAsync(id, _isler.Iptal) : null;
    }

    private void EsikKutusunuGuncelle()
    {
        _esikYukleniyor = true;
        _esik.SelectedIndex = Array.IndexOf(EsikSecenekleri, _esikGun);
        _esik.Enabled = HastaYetkisiVar;
        _esikYukleniyor = false;
    }

    private void ListeyiGoster()
    {
        var satirlar = _tumHastalar
            .Where(h => _filtre switch
            {
                Filtre.IlaciBitiyor => _bitenler.Any(b => b.HastaId == h.Id),
                Filtre.VeresiyeVar => _borclular.ContainsKey(h.Id),
                _ => true
            })
            .Select(SatirOlustur)
            .ToList();
        _yukleniyor = true;
        _liste.DataSource = satirlar;
        _listeGorunumu.PopulateColumns();
        foreach (GridColumn sutun in _listeGorunumu.Columns)
        {
            sutun.Visible = sutun.FieldName is nameof(ListeSatiri.Ad) or nameof(ListeSatiri.Not);
            sutun.Width = sutun.FieldName == nameof(ListeSatiri.Ad) ? 120 : 260;
        }
        var secili = satirlar.FindIndex(s => s.Id == _seciliId);
        if (secili < 0 && satirlar.Count > 0)
        {
            secili = 0;
            _seciliId = satirlar[0].Id;
        }
        if (secili >= 0)
        {
            _listeGorunumu.FocusedRowHandle = secili;
        }
        _yukleniyor = false;

        var toplamBorc = _borclular.Values.Sum(b => b.Bakiye);
        _altBaslik.Text = $"{_kayitSayisi:N0} kayıtlı hasta." + (CariYetkisiVar ? $" {_borclular.Count} hastada açık veresiye, toplam {Para.Metin(toplamBorc)}." : string.Empty);
        _ilacBitiyor.Text = $"İlacı bitiyor ({_bitenler.Select(b => b.HastaId).Distinct().Count()})";
        _ilacBitiyor.Visible = _esik.Visible = _esikEtiketi.Visible = HastaYetkisiVar;
        _veresiyeVar.Visible = CariYetkisiVar;
        _veresiyeVar.Text = $"Veresiyesi var ({_borclular.Count})";
        _hastaEkle.Visible = HastaYetkisiVar;
        FiltreRenkleri();
        Yerlestir();
    }

    private ListeSatiri SatirOlustur(Hasta hasta)
    {
        var biten = _bitenler.Where(b => b.HastaId == hasta.Id).OrderBy(b => b.KalanGun).FirstOrDefault();
        _borclular.TryGetValue(hasta.Id, out var hesap);
        var borcMetni = hesap is null ? string.Empty : $"Veresiye {Para.Metin(hesap.Bakiye)}";
        if (!hasta.Aktif)
        {
            return new ListeSatiri(hasta.Id, hasta.KisaAd, "Pasif kayıt", DurumRengi.Bilgi);
        }
        if (biten is not null)
        {
            var metin = (hesap is null ? string.Empty : $"Borç {Para.Metin(hesap.Bakiye)}, ") + $"{KisaIlac(biten.IlacAdi)}: {biten.DurumMetni}";
            return new ListeSatiri(hasta.Id, hasta.KisaAd, metin, biten.KalanGun <= 0 ? DurumRengi.Risk : DurumRengi.Uyari);
        }
        if (borcMetni.Length > 0)
        {
            return new ListeSatiri(hasta.Id, hasta.KisaAd, borcMetni, DurumRengi.Risk);
        }
        return new ListeSatiri(hasta.Id, hasta.KisaAd, hasta.Telefon?.Maskeli ?? "Telefon kayıtlı değil", DurumRengi.Bilgi);
    }

    private static string KisaIlac(string ad) => ad.Split(' ', StringSplitOptions.RemoveEmptyEntries)[0];

    private void ListeHucresiniBoya(object? gonderen, RowCellStyleEventArgs e)
    {
        if (e.Column.FieldName != nameof(ListeSatiri.Not))
        {
            return;
        }
        e.Appearance.ForeColor = _listeGorunumu.GetRow(e.RowHandle) is ListeSatiri { Renk: not DurumRengi.Bilgi } satir
            ? _tema.DurumRenginiGetir(satir.Renk).Yazi
            : _tema.Etkin.IkincilMetin;
    }

    private void IlacHucresiniBoya(object? gonderen, RowCellStyleEventArgs e)
    {
        if (e.Column.FieldName == nameof(IlacSatiri.TahminiBitis) && _ilacGorunumu.GetRow(e.RowHandle) is IlacSatiri satir)
        {
            if (satir.KalanGun <= 0)
            {
                e.Appearance.ForeColor = _tema.DurumRenginiGetir(DurumRengi.Risk).Yazi;
            }
            else if (satir.KalanGun <= _esikGun)
            {
                e.Appearance.ForeColor = _tema.DurumRenginiGetir(DurumRengi.Uyari).Yazi;
            }
        }
    }

    private void AramaBekle()
    {
        if (_aramaZamanlayici is null)
        {
            _aramaZamanlayici = new System.Windows.Forms.Timer { Interval = 350 };
            _aramaZamanlayici.Tick += (_, _) =>
            {
                _aramaZamanlayici.Stop();
                _isler.Baslat(iptal => YenileAsync(iptal, false), "hastalar-ara");
            };
        }
        _aramaZamanlayici.Stop();
        _aramaZamanlayici.Start();
    }

    private void FiltreSec(Filtre filtre)
    {
        _filtre = filtre;
        ListeyiGoster();
        DetayiYenileBaslat();
    }

    private void EsikSecildi()
    {
        if (_esikYukleniyor || _esik.SelectedIndex < 0)
        {
            return;
        }
        var gun = EsikSecenekleri[_esik.SelectedIndex];
        _esikGun = gun;
        var kaydet = _yetki.YetkisiVarMi(Yetki.Ayarlar);
        _isler.Baslat(async iptal =>
        {
            try
            {
                if (kaydet)
                {
                    await KilitliAsync(async () =>
                    {
                        await _ilaclar.EsikDegistirAsync(gun, _isler.Iptal);
                        return 0;
                    });
                }
                await YenileAsync(iptal, false);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception hata) when (!iptal.IsCancellationRequested)
            {
                Arayuzde(() => HatayiGoster(hata));
            }
        }, "hastalar-esik");
    }

    private void SatirSecildi(int satirNo)
    {
        if (_yukleniyor)
        {
            return;
        }
        if (_listeGorunumu.GetRow(satirNo) is ListeSatiri satir && satir.Id != _seciliId)
        {
            _seciliId = satir.Id;
            DetayiYenileBaslat();
        }
    }

    private void DetayiYenileBaslat() =>
        Calistir("hasta-detay", async () =>
        {
            await DetayiYukleKilitsizAsync();
            Arayuzde(DetayiGoster);
        });

    private void DetayiGoster()
    {
        if (_secili is not { } hasta)
        {
            _detay.Visible = false;
            return;
        }
        _detay.Visible = true;
        var bugun = Bugun;
        var parcalar = new List<string>();
        if (hasta.TcKimlikNo is { } tc)
        {
            parcalar.Add("T.C. " + tc.Maskeli);
        }
        if (hasta.Yas(bugun) is { } yas)
        {
            parcalar.Add($"{yas} yaş");
        }
        if (hasta.Telefon is { } telefon)
        {
            parcalar.Add(telefon.Maskeli);
        }
        _avatar.Text = Bas(hasta.AdSoyad);
        _ad.Text = hasta.AdSoyad + (hasta.Aktif ? string.Empty : " (pasif)");
        _ayrinti.Text = parcalar.Count == 0 ? "Kimlik ve telefon bilgisi girilmemiş." : string.Join(" · ", parcalar);
        var yazma = HastaYetkisiVar;
        _duzenle.Visible = _pasif.Visible = yazma;
        _pasif.Text = hasta.Aktif ? "Pasifleştir" : "Aktifleştir";

        _ilacBasligi.Visible = _ilacListesi.Visible = _ilacEkle.Visible = _yeniAlim.Visible = _takibiBirak.Visible = yazma;
        _ilacListesi.DataSource = _seciliIlaclar
            .Select(i => new IlacSatiri(i.Id, i.IlacAdi, i.SonAlimTarihi.ToString("dd.MM.yyyy"), i.TahminiBitis.ToString("dd.MM.yyyy"), i.KalanGun(bugun), i.RaporBitisTarihi is { } r ? $"{r:dd.MM.yyyy}'e kadar" : "Raporsuz"))
            .ToList();
        _ilacGorunumu.PopulateColumns();
        foreach (GridColumn sutun in _ilacGorunumu.Columns)
        {
            switch (sutun.FieldName)
            {
                case nameof(IlacSatiri.Ilac):
                    sutun.Caption = "İlaç";
                    sutun.Width = 200;
                    break;
                case nameof(IlacSatiri.SonAlim):
                    sutun.Caption = "Son alım";
                    sutun.Width = 100;
                    break;
                case nameof(IlacSatiri.TahminiBitis):
                    sutun.Caption = "Tahmini bitiş";
                    sutun.Width = 110;
                    break;
                case nameof(IlacSatiri.Rapor):
                    sutun.Caption = "Rapor";
                    sutun.Width = 160;
                    break;
                default:
                    sutun.Visible = false;
                    break;
            }
        }
        var ilacVar = _seciliIlaclar.Count > 0;
        _yeniAlim.Enabled = _takibiBirak.Enabled = ilacVar && hasta.Aktif;
        _ilacEkle.Enabled = hasta.Aktif;

        _veresiyeKarti.Visible = CariYetkisiVar;
        if (CariYetkisiVar)
        {
            VeresiyeKartiniGoster(hasta);
        }
        _izinKarti.Visible = yazma;
        if (yazma)
        {
            IzinKartiniGoster(hasta);
        }
        Yerlestir();
    }

    private void VeresiyeKartiniGoster(Hasta hasta)
    {
        if (_seciliHesap is not { } hesap)
        {
            _borc.Text = "Hesap yok";
            _borcAyrinti.Text = "Bu hastanın veresiye hesabı açılmamış. Açınca satışta veresiye yazılabilir.";
            _tahsilEt.Visible = _hesapDokumu.Visible = false;
            _hesapAc.Visible = true;
            _hesapAc.Enabled = hasta.Aktif;
            return;
        }
        _hesapAc.Visible = false;
        _tahsilEt.Visible = _hesapDokumu.Visible = true;
        _borc.Text = Para.Metin(hesap.Bakiye);
        var limit = hesap.KrediLimiti is { } l ? $"Limit {Para.Metin(l)}, kalan {Para.Metin(hesap.KalanLimit ?? 0)}." : "Limitsiz hesap.";
        _borcAyrinti.Text = (hesap.BorcluMu ? "Açık borç var." : "Açık borç yok.") + " " + limit + (hesap.Aktif ? string.Empty : " Hesap pasif.");
        _tahsilEt.Enabled = hesap.BorcluMu;
    }

    private void IzinKartiniGoster(Hasta hasta)
    {
        _izinDurumu.Text = "SMS ile ilaç hatırlatma: " + (hasta.SmsIzni ? "izin var" : "izin yok");
        _izinAyrinti.Text = hasta is { SmsIzni: true, KvkkRizaZamani: { } zaman }
            ? $"Açık rıza {TurkiyeSaati.Yerel(zaman):dd.MM.yyyy} tarihinde ({hasta.KvkkRizaSekli}) alındı. Mesajda eczane adı ve yönlendirme olmaz; isteğe bağlıdır."
            : "Hasta onaylarsa SMS iznini açın. Mesajda eczane adı ve yönlendirme olmaz; isteğe bağlıdır.";
        _izinDegistir.Text = hasta.SmsIzni ? "SMS iznini kapat" : "SMS iznini aç";
        _izinDegistir.Enabled = hasta.Aktif;
        _smsGonder.Enabled = hasta.SmsIzni && hasta.Aktif && _seciliIlaclar.Count > 0;
        _iptalYaniti.Enabled = hasta.SmsIzni;
    }

    private static string Bas(string adSoyad)
    {
        var parcalar = adSoyad.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var tr = System.Globalization.CultureInfo.GetCultureInfo("tr-TR");
        return parcalar.Length == 0 ? "?" : string.Concat(parcalar[0][0], parcalar.Length > 1 ? parcalar[^1][0] : string.Empty).ToUpper(tr);
    }

    private async Task TumunuYenileKilitsizAsync()
    {
        await ListeyiYukleAsync();
        await DetayiYukleKilitsizAsync();
        Arayuzde(() =>
        {
            ListeyiGoster();
            DetayiGoster();
        });
    }

    private void HastaEkleIstendi()
    {
        using var pencere = new HastaPenceresi("Hasta ekle", null);
        if (pencere.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }
        var girdi = pencere.Girdi;
        Calistir("hasta-ekle", async () =>
        {
            var yeni = await _hastalar.EkleAsync(girdi, _isler.Iptal);
            _seciliId = yeni.Id;
            Arayuzde(() => _arama.Text = string.Empty);
            await TumunuYenileKilitsizAsync();
            Arayuzde(() => MesajGoster($"{yeni.KisaAd} eklendi.", DurumRengi.Uygun));
        });
    }

    private void DuzenleIstendi()
    {
        if (_secili is not { } hasta)
        {
            return;
        }
        using var pencere = new HastaPenceresi("Bilgileri düzenle", hasta);
        if (pencere.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }
        var girdi = pencere.Girdi;
        Calistir("hasta-duzenle", async () =>
        {
            await _hastalar.GuncelleAsync(hasta.Id, girdi, _isler.Iptal);
            await TumunuYenileKilitsizAsync();
        }, "Bilgiler güncellendi.");
    }

    private void PasifIstendi()
    {
        if (_secili is not { } hasta)
        {
            return;
        }
        var pasiflestir = hasta.Aktif;
        if (pasiflestir && !Ortak.OnayPenceresi.Sor(FindForm(), $"{hasta.KisaAd} pasifleştirilsin mi? Kayıt silinmez; listede pasif görünür ve yeni işlem yazılamaz.", "Pasifleştir"))
        {
            return;
        }
        Calistir("hasta-pasif", async () =>
        {
            if (pasiflestir)
            {
                await _hastalar.PasiflestirAsync(hasta.Id, _isler.Iptal);
            }
            else
            {
                await _hastalar.AktiflestirAsync(hasta.Id, _isler.Iptal);
            }
            await TumunuYenileKilitsizAsync();
        }, pasiflestir ? $"{hasta.KisaAd} pasifleştirildi." : $"{hasta.KisaAd} yeniden aktifleştirildi.");
    }

    private void IlacEkleIstendi()
    {
        if (_secili is not { } hasta)
        {
            return;
        }
        using var pencere = new IlacPenceresi("Düzenli kullandığı ilaç ekle", null);
        if (pencere.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }
        var (ad, alim, sure, rapor) = (pencere.IlacAdi, pencere.AlimTarihi, pencere.SureGun, pencere.RaporBitis);
        Calistir("ilac-ekle", async () =>
        {
            await _ilaclar.EkleAsync(hasta.Id, ad, null, alim, sure, rapor, _isler.Iptal);
            await TumunuYenileKilitsizAsync();
        }, $"{ad} takibe alındı.");
    }

    private KronikIlac? SeciliIlac() =>
        _ilacGorunumu.GetFocusedRow() is IlacSatiri satir ? _seciliIlaclar.FirstOrDefault(i => i.Id == satir.Id) : null;

    private void YeniAlimIstendi()
    {
        if (SeciliIlac() is not { } ilac)
        {
            MesajGoster("Önce tablodan bir ilaç satırı seçin.", DurumRengi.Bilgi);
            return;
        }
        using var pencere = new IlacPenceresi("Yeni alım yazıldı", ilac.IlacAdi);
        if (pencere.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }
        var (alim, sure) = (pencere.AlimTarihi, pencere.SureGun);
        Calistir("ilac-alim", async () =>
        {
            await _ilaclar.YeniAlimKaydetAsync(ilac.Id, alim, sure, _isler.Iptal);
            await TumunuYenileKilitsizAsync();
        }, $"{ilac.IlacAdi} için yeni alım kaydedildi.");
    }

    private void TakibiBirakIstendi()
    {
        if (SeciliIlac() is not { } ilac)
        {
            MesajGoster("Önce tablodan bir ilaç satırı seçin.", DurumRengi.Bilgi);
            return;
        }
        if (!Ortak.OnayPenceresi.Sor(FindForm(), $"{ilac.IlacAdi} takibi bırakılsın mı? Bitiş listesinde görünmez olur.", "Takibi bırak"))
        {
            return;
        }
        Calistir("ilac-birak", async () =>
        {
            await _ilaclar.TakibiBirakAsync(ilac.Id, _isler.Iptal);
            await TumunuYenileKilitsizAsync();
        }, $"{ilac.IlacAdi} takibi bırakıldı.");
    }

    private void IzinIstendi()
    {
        if (_secili is not { } hasta)
        {
            return;
        }
        var ac = !hasta.SmsIzni;
        if (ac && !Ortak.OnayPenceresi.Sor(FindForm(), $"{hasta.KisaAd} SMS ile hatırlatma almak için KVKK açık rızasını verdi mi? Onay tarihi ve şekli kaydedilir.", "Onay alındı"))
        {
            return;
        }
        Calistir("hasta-izin", async () =>
        {
            await _hastalar.SmsIzniAyarlaAsync(hasta.Id, ac, null, _isler.Iptal);
            await TumunuYenileKilitsizAsync();
        }, ac ? "SMS izni açıldı." : "SMS izni kapatıldı.");
    }

    private void SmsIstendi()
    {
        var ilac = SeciliIlac() ?? _seciliIlaclar.OrderBy(i => i.TahminiBitis).FirstOrDefault();
        if (ilac is null)
        {
            return;
        }
        Calistir("sms-gonder", async () =>
        {
            var mesaj = await _sms.KronikIlacHatirlatmasiGonderAsync(ilac.Id, _isler.Iptal);
            var basarili = mesaj.Durum == SmsDurumu.Gonderildi;
            Arayuzde(() => MesajGoster(
                basarili ? "SMS gönderildi. Gönderilenler kutusundan görebilirsiniz." : $"SMS gönderilemedi: {mesaj.HataNedeni}",
                basarili ? DurumRengi.Uygun : DurumRengi.Risk));
        });
    }

    private void GonderilenlerIstendi() =>
        Calistir("sms-kutu", async () =>
        {
            var liste = await _sms.GonderilenleriGetirAsync(100, _isler.Iptal);
            var satirlar = liste
                .Select(g => new GonderilenSatiri(TurkiyeSaati.Yerel(g.Zaman).ToString("dd.MM.yyyy HH:mm"), g.HastaAdi, g.SablonAdi, g.DurumAdi + (g.HataNedeni is null ? string.Empty : $" ({g.HataNedeni})"), g.Metin))
                .ToList();
            Arayuzde(() =>
            {
                using var pencere = new TabloPenceresi(
                    "Gönderilen SMS'ler",
                    satirlar.Count == 0 ? "Henüz SMS gönderilmedi." : $"Son {satirlar.Count} mesaj.",
                    satirlar,
                    new Dictionary<string, (string, int)>
                    {
                        [nameof(GonderilenSatiri.Zaman)] = ("Zaman", 120),
                        [nameof(GonderilenSatiri.Hasta)] = ("Hasta", 120),
                        [nameof(GonderilenSatiri.Sablon)] = ("Şablon", 100),
                        [nameof(GonderilenSatiri.Durum)] = ("Durum", 110),
                        [nameof(GonderilenSatiri.Metin)] = ("Mesaj", 340)
                    },
                    _aktarma.Yetkili);
                pencere.ShowDialog(FindForm());
            });
        });

    private void IptalYanitiIstendi()
    {
        if (_secili is not { Telefon: { } telefon } hasta)
        {
            return;
        }
        Calistir("sms-iptal", async () =>
        {
            var kapandi = await _sms.GelenYanitiIsleAsync(telefon.Deger, SmsSablonlari.IptalKelimesi, _isler.Iptal);
            await TumunuYenileKilitsizAsync();
            Arayuzde(() => MesajGoster(kapandi ? $"{hasta.KisaAd} IPTAL yazdı; SMS izni kapatıldı." : "İzin zaten kapalı.", DurumRengi.Bilgi));
        });
    }

    private void HesapAcIstendi()
    {
        if (_secili is not { } hasta)
        {
            return;
        }
        Calistir("cari-ac", async () =>
        {
            await _cari.HastaHesabiAcAsync(hasta.Id, CariHesap.VarsayilanHastaKrediLimiti, _isler.Iptal);
            await TumunuYenileKilitsizAsync();
        }, $"{hasta.KisaAd} için veresiye hesabı açıldı.");
    }

    private void TahsilatIstendi()
    {
        if (_seciliHesap is not { BorcluMu: true } hesap || _secili is not { } hasta)
        {
            return;
        }
        using var pencere = new TahsilatPenceresi($"{hasta.KisaAd} tahsilat", hesap.Bakiye);
        if (pencere.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }
        var (tutar, tip) = (pencere.Tutar, pencere.Tip);
        Calistir("cari-tahsilat", async () =>
        {
            await _cari.TahsilatAlAsync(hesap.Id, tip, tutar, null, _isler.Iptal);
            await TumunuYenileKilitsizAsync();
        }, $"{Para.Metin(tutar)} tahsil edildi ve kasaya işlendi.");
    }

    private void DokumIstendi()
    {
        if (_seciliHesap is not { } hesap || _secili is not { } hasta)
        {
            return;
        }
        Calistir("cari-ekstre", async () =>
        {
            var ekstre = await _cari.EkstreGetirAsync(hesap.Id, null, null, _isler.Iptal);
            var satirlar = ekstre.Satirlar
                .Select(s => new EkstreSatiri(TurkiyeSaati.Yerel(s.Tarih).ToString("dd.MM.yyyy HH:mm"), s.TurAdi, s.Aciklama ?? string.Empty, s.Borc > 0 ? Para.Metin(s.Borc) : string.Empty, s.Alacak > 0 ? Para.Metin(s.Alacak) : string.Empty, Para.Metin(s.Bakiye)))
                .ToList();
            Arayuzde(() =>
            {
                using var pencere = new TabloPenceresi(
                    $"{hasta.KisaAd} hesap dökümü",
                    $"Güncel bakiye {Para.Metin(ekstre.DonemSonuBakiyesi)}.",
                    satirlar,
                    new Dictionary<string, (string, int)>
                    {
                        [nameof(EkstreSatiri.Tarih)] = ("Tarih", 130),
                        [nameof(EkstreSatiri.Islem)] = ("İşlem", 130),
                        [nameof(EkstreSatiri.Aciklama)] = ("Açıklama", 220),
                        [nameof(EkstreSatiri.Borc)] = ("Borç", 90),
                        [nameof(EkstreSatiri.Alacak)] = ("Alacak", 90),
                        [nameof(EkstreSatiri.Bakiye)] = ("Bakiye", 100)
                    },
                    _aktarma.Yetkili);
                pencere.ShowDialog(FindForm());
            });
        });
    }

    private sealed record ListeSatiri(Guid Id, string Ad, string Not, DurumRengi Renk);

    private sealed record IlacSatiri(Guid Id, string Ilac, string SonAlim, string TahminiBitis, int KalanGun, string Rapor);

    private sealed record GonderilenSatiri(string Zaman, string Hasta, string Sablon, string Durum, string Metin);

    private sealed record EkstreSatiri(string Tarih, string Islem, string Aciklama, string Borc, string Alacak, string Bakiye);
}
