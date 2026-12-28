using DevExpress.Utils.Menu;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using Liganta.Core.Asistan;
using Liganta.Core.Receteler;
using Liganta.Core.Satislar;
using Liganta.Core.Sut;
using Liganta.Core.Urunler;
using Liganta.UI.Asistan;
using Liganta.UI.Menu;
using Liganta.UI.Ortak;
using Liganta.UI.Tema;

namespace Liganta.UI.Ekranlar.ReceteKarsilama;

public sealed class ReceteKarsilamaEkrani : UserControl, IReceteKarsilamaGorunumu, IEkranKisayollari, IEnAzYukseklikBildiren, IAsistanaSoran
{
    public event EventHandler<UyariAciklamaIstegi>? AciklamaIstendi;

    private sealed record TabloSatiri(Guid KalemId, string Ilac, string Kullanim, int Adet, string Karekod, decimal HastaOder, decimal KurumOder, bool Tamam, bool Kismi, bool Okutuldu);

    private const string GonderMetni = "MEDULA'ya gönder ve ödemeye geç";

    public const string TutarBekleniyorMetni = "Tutar kutular okutulunca hesaplanır";

    private static readonly string[] AdimAdlari = ["Reçeteyi bul", "Karekodları okut", "Kontrol et", "MEDULA'ya gönder", "Ödeme"];

    private readonly TemaYoneticisi _tema;
    private readonly Font _adimYazisi = new("Segoe UI Variable Text", 10F);
    private readonly Font _etkinAdimYazisi = new("Segoe UI Variable Text", 10F, FontStyle.Bold);
    private readonly Font _alanYazisi = new("Segoe UI Variable Text", 10F, FontStyle.Bold);
    private readonly Font _toplamYazisi = new("Segoe UI Variable Text", 10F, FontStyle.Bold);
    private Font? _kalinHucreYazisi;
    private Font? _ilacAdiYazisi;
    private bool _yerlesiyor;
    private int _enAzYukseklik;
    private ReceteKarsilamaSunucusu? _sunucu;
    private ReceteEkranVerisi? _veri;
    private DurumRengi? _mesajRengi;
    private bool _bekleniyor;
    private bool _vazgecilebilir;
    private bool _programatik;
    private readonly KontrolPaneli _kontrolPaneli;
    private ReceteKontrolSonucu? _kontrol;
    private bool _kontrolEdiliyor;

    private readonly bool _listelerAktarilabilir;
    private readonly LabelControl _baslik = new() { Text = "Reçete karşıla" };
    private readonly LabelControl[] _adimlar = AdimAdlari.Select(_ => new LabelControl()).ToArray();
    private readonly PanelControl _mesajKutusu = new();
    private readonly LabelControl _mesaj = new();
    private readonly TextEdit _okutma = new();
    private readonly SimpleButton _demoKutu = new() { Text = "Demo kutu okut" };
    private readonly SimpleButton _elleRecete = new() { Text = "Elle reçete gir" };
    private readonly DropDownButton _listeler = new() { Text = "Listeler" };
    private readonly DXPopupMenu _listeMenusu = new();
    private readonly DXMenuItem _yarimOgesi = new("Yarım kalanlar");
    private readonly DXMenuItem _gidenOgesi = new("Giden kutusu");
    private readonly DXMenuItem _redOgesi = new("Reddedilenler");
    private readonly PanelControl _gidenBandi = new();
    private readonly LabelControl _gidenMetni = new();
    private readonly SimpleButton _simdiGonder = new() { Text = "Şimdi gönder" };
    private readonly DevExpress.XtraWaitForm.ProgressPanel _yukleniyor = new();
    private readonly LabelControl _yukleniyorNotu = new();
    private bool _yukleniyorMu;
    private bool _receteGizli;
    private int _bekleyenSayisi;

    private readonly PanelControl _hastaKarti = new();
    private readonly LabelControl _avatar = new();
    private readonly LabelControl _hastaAdi = new();
    private readonly LabelControl _hastaAyrinti = new();
    private readonly LabelControl[] _alanBasliklari = new[] { "Kurum ve statü", "E-reçete no", "Reçete türü", "Hekim" }.Select(m => new LabelControl { Text = m }).ToArray();
    private readonly LabelControl[] _alanDegerleri = Enumerable.Range(0, 4).Select(_ => new LabelControl()).ToArray();

    private readonly PanelControl _digerBandi = new();
    private readonly LabelControl _digerMetni = new();
    private readonly SimpleButton _siradakiniAc = new() { Text = "Sıradakini aç" };

    private readonly GridControl _tablo = new();
    private readonly GridView _gorunum = new();
    private readonly LabelControl _toplamMetni = new();
    private readonly LabelControl _bosMetin = new();

    private readonly KisayolluDugme _gonder = new() { Text = GonderMetni, Kisayol = "F9" };
    private readonly KisayolluDugme _beklet = new() { Text = "Reçeteyi beklet", Kisayol = "F8" };
    private readonly SimpleButton _kutuCikar = new() { Text = "Son kutuyu çıkar" };
    private readonly LabelControl _gonderNotu = new() { Text = "MEDULA yanıt vermezse reçete sıraya alınır, ilaçları yine verebilirsiniz. Girdiğiniz bilgi kaybolmaz." };

    private readonly PanelControl _bekleyenPanel = new();
    private readonly LabelControl _bekleyenMetni = new();
    private readonly SimpleButton _vazgec = new() { Text = "Vazgeç (Esc)" };

    private readonly PanelControl _odemeKarti = new();
    private readonly LabelControl _odemeBasligi = new() { Text = "Ödeme" };
    private readonly LabelControl _odemeAciklama = new();
    private readonly CheckedListBoxControl _odenecekler = new();
    private readonly LabelControl _odenecekEtiketi = new() { Text = "Hastanın ödeyeceği" };
    private readonly LabelControl _odenecekTutar = new();
    private readonly KisayolluDugme _nakit = new() { Text = "Nakit al", Kisayol = "F9" };
    private readonly SimpleButton _kart = new() { Text = "Kartla al" };

    public ReceteKarsilamaEkrani(TemaYoneticisi tema, bool listelerAktarilabilir)
    {
        ArgumentNullException.ThrowIfNull(tema);
        _tema = tema;
        _listelerAktarilabilir = listelerAktarilabilir;
        _kontrolPaneli = new KontrolPaneli(tema);
        Name = "ReceteKarsilamaEkrani";
        Size = new Size(1100, 720);
        Kur();
        _tema.TemaDegisti += TemaDegisti;
        RenkleriUygula();
        ReceteyiGoster(null);
    }

    public void SunucuBagla(ReceteKarsilamaSunucusu sunucu)
    {
        ArgumentNullException.ThrowIfNull(sunucu);
        _sunucu = sunucu;
    }

    private static Font Baslikli(float punto) => new("Segoe UI Variable Display", punto, FontStyle.Bold);

    private void Kur()
    {
        _baslik.Appearance.Font = Baslikli(18F);
        _baslik.Appearance.Options.UseFont = true;
        _baslik.AutoSizeMode = LabelAutoSizeMode.None;
        for (var i = 0; i < AdimAdlari.Length; i++)
        {
            var adim = _adimlar[i];
            adim.Text = $"{i + 1}  {AdimAdlari[i]}";
            adim.AutoSizeMode = LabelAutoSizeMode.None;
            adim.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
            adim.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
            adim.Appearance.Options.UseTextOptions = true;
        }

        _mesajKutusu.BorderStyle = BorderStyles.NoBorder;
        _mesaj.AutoSizeMode = LabelAutoSizeMode.None;
        _mesaj.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _mesaj.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _mesaj.Appearance.Options.UseTextOptions = true;
        _mesajKutusu.Controls.Add(_mesaj);
        Goster(_mesajKutusu, false);

        _okutma.Properties.NullValuePrompt = "E-reçete no ya da kutunun karekodu, sonra Enter";
        _okutma.Properties.NullValuePromptShowForEmptyValue = true;
        _okutma.KeyDown += OkutmaTusuBasildi;
        _demoKutu.Click += (_, _) => _sunucu?.DemoKutuOkut();
        _elleRecete.Click += (_, _) => _sunucu?.ElleReceteGir(_okutma.Text);
        _yarimOgesi.Click += (_, _) => _sunucu?.YarimKalanlariAc();
        _gidenOgesi.Click += (_, _) => _sunucu?.GidenKutusunuAc();
        _redOgesi.Click += (_, _) => _sunucu?.ReddedilenleriAc();
        _listeMenusu.Items.Add(_yarimOgesi);
        _listeMenusu.Items.Add(_gidenOgesi);
        _listeMenusu.Items.Add(_redOgesi);
        _listeler.DropDownControl = _listeMenusu;
        _listeler.ActAsDropDown = true;
        _gidenBandi.BorderStyle = BorderStyles.NoBorder;
        _gidenMetni.AutoSizeMode = LabelAutoSizeMode.None;
        _gidenMetni.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _gidenMetni.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _gidenMetni.Appearance.Options.UseTextOptions = true;
        _simdiGonder.Click += (_, _) => _sunucu?.GidenKutusunuSimdiGonder();
        _gidenBandi.Controls.AddRange([_gidenMetni, _simdiGonder]);
        Goster(_gidenBandi, false);
        _yukleniyor.Caption = "Hasta bilgileri getiriliyor…";
        _yukleniyor.ShowDescription = false;
        _yukleniyorNotu.AutoSizeMode = LabelAutoSizeMode.None;
        _yukleniyorNotu.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _yukleniyorNotu.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        _yukleniyorNotu.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Top;
        Goster(_yukleniyorNotu, false);
        _yukleniyor.AnimationToTextDistance = 12;
        Goster(_yukleniyor, false);

        _hastaKarti.BorderStyle = BorderStyles.Simple;
        _avatar.AutoSizeMode = LabelAutoSizeMode.None;
        _avatar.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        _avatar.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _avatar.Appearance.Font = Baslikli(11F);
        _avatar.Appearance.Options.UseFont = true;
        _avatar.Appearance.Options.UseTextOptions = true;
        _hastaAdi.Appearance.Font = Baslikli(13F);
        _hastaAdi.Appearance.Options.UseFont = true;
        _hastaAdi.AutoSizeMode = LabelAutoSizeMode.None;
        _hastaAyrinti.AutoSizeMode = LabelAutoSizeMode.None;
        for (var i = 0; i < 4; i++)
        {
            _alanBasliklari[i].AutoSizeMode = LabelAutoSizeMode.None;
            _alanDegerleri[i].AutoSizeMode = LabelAutoSizeMode.None;
            _alanDegerleri[i].Appearance.Font = _alanYazisi;
            _alanDegerleri[i].Appearance.Options.UseFont = true;
            _alanDegerleri[i].Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
            _alanDegerleri[i].Appearance.Options.UseTextOptions = true;
        }
        _hastaKarti.Controls.AddRange([_avatar, _hastaAdi, _hastaAyrinti, .. _alanBasliklari, .. _alanDegerleri]);

        _digerBandi.BorderStyle = BorderStyles.NoBorder;
        _digerMetni.AutoSizeMode = LabelAutoSizeMode.None;
        _digerMetni.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _digerMetni.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _digerMetni.Appearance.Options.UseTextOptions = true;
        _siradakiniAc.Click += (_, _) => SiradakiniAc();
        _digerBandi.Controls.AddRange([_digerMetni, _siradakiniAc]);

        _tablo.MainView = _gorunum;
        _tablo.ViewCollection.Add(_gorunum);
        _gorunum.GridControl = _tablo;
        _gorunum.OptionsBehavior.Editable = false;
        _gorunum.OptionsBehavior.AutoPopulateColumns = false;
        _gorunum.OptionsView.ShowGroupPanel = false;
        _gorunum.OptionsCustomization.AllowFilter = false;
        _gorunum.OptionsView.ShowIndicator = false;
        _gorunum.OptionsView.ColumnAutoWidth = true;
        _gorunum.OptionsView.ColumnHeaderAutoHeight = DevExpress.Utils.DefaultBoolean.True;
        _gorunum.OptionsSelection.EnableAppearanceFocusedCell = false;
        _gorunum.Appearance.HeaderPanel.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _gorunum.Appearance.HeaderPanel.Options.UseTextOptions = true;
        SutunlariKur();
        _gorunum.RowCellStyle += HucreyiBoya;
        _gorunum.CustomDrawCell += HucreCiziliyor;
        _gorunum.CalcRowHeight += SatirYuksekligiHesaplaniyor;
        _gorunum.FocusedRowChanged += (_, _) => { if (!_programatik) { EylemleriAyarla(); } };
        _tablo.KeyDown += TabloTusuBasildi;
        _tablo.SizeChanged += (_, _) => _gorunum.LayoutChanged();
        _bosMetin.AutoSizeMode = LabelAutoSizeMode.None;
        _bosMetin.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _bosMetin.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        _bosMetin.Appearance.Options.UseTextOptions = true;
        _bosMetin.Text = "Henüz açık reçete yok. E-reçete numarasını üstteki kutuya yazıp Enter'a basın.";
        _toplamMetni.AutoSizeMode = LabelAutoSizeMode.None;
        _toplamMetni.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
        _toplamMetni.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _toplamMetni.Appearance.Font = _toplamYazisi;
        _toplamMetni.Appearance.Options.UseFont = true;
        _toplamMetni.Appearance.Options.UseTextOptions = true;

        _gonder.Click += (_, _) => _sunucu?.MedulayaGonder();
        _beklet.Click += (_, _) => _sunucu?.YeniRecete();
        _kutuCikar.Click += (_, _) => KutuCikar();
        _gonderNotu.AutoSizeMode = LabelAutoSizeMode.None;
        _gonderNotu.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _gonderNotu.Appearance.Options.UseTextOptions = true;

        _bekleyenPanel.BorderStyle = BorderStyles.Simple;
        _bekleyenMetni.AutoSizeMode = LabelAutoSizeMode.None;
        _bekleyenMetni.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _bekleyenMetni.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _bekleyenMetni.Appearance.Options.UseTextOptions = true;
        _vazgec.Click += (_, _) => _sunucu?.OdemedenVazgec();
        _bekleyenPanel.Controls.AddRange([_bekleyenMetni, _vazgec]);
        Goster(_bekleyenPanel, false);

        _odemeKarti.BorderStyle = BorderStyles.Simple;
        _odemeBasligi.Appearance.Font = Baslikli(12F);
        _odemeBasligi.Appearance.Options.UseFont = true;
        _odemeBasligi.AutoSizeMode = LabelAutoSizeMode.None;
        _odemeAciklama.AutoSizeMode = LabelAutoSizeMode.None;
        _odemeAciklama.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _odemeAciklama.Appearance.Options.UseTextOptions = true;
        _odenecekler.CheckOnClick = true;
        _odenecekler.ItemCheck += OdenecekIsaretlendi;
        _odenecekler.ItemChecking += OdenecekIsaretleniyor;
        _odenecekEtiketi.AutoSizeMode = LabelAutoSizeMode.None;
        _odenecekTutar.Appearance.Font = Baslikli(18F);
        _odenecekTutar.Appearance.Options.UseFont = true;
        _odenecekTutar.AutoSizeMode = LabelAutoSizeMode.None;
        _nakit.Click += (_, _) => _sunucu?.OdemeAl(OdemeTipi.Nakit);
        _kart.Click += (_, _) => _sunucu?.OdemeAl(OdemeTipi.Kart);
        _odemeKarti.Controls.AddRange([_odemeBasligi, _odemeAciklama, _odenecekler, _odenecekEtiketi, _odenecekTutar, _nakit, _kart]);

        _kontrolPaneli.BoyutDegisti += (_, _) => PerformLayout();
        _kontrolPaneli.AciklamaIstendi += (_, istek) => AciklamaIstendi?.Invoke(this, istek);
        Goster(_kontrolPaneli, false);

        _gorunum.CustomColumnDisplayText += TutarYazisi;
        Controls.AddRange([_baslik, .. _adimlar, _mesajKutusu, _okutma, _demoKutu, _elleRecete, _listeler, _gidenBandi,
            _hastaKarti, _digerBandi, _bosMetin, _tablo, _toplamMetni, _bekleyenPanel, _gonder, _beklet, _kutuCikar, _gonderNotu, _odemeKarti, _kontrolPaneli, _yukleniyor, _yukleniyorNotu]);
        _bekleyenPanel.BringToFront();
        _yukleniyor.BringToFront();
        _yukleniyorNotu.BringToFront();
    }

    private int Ol(int piksel) => Olcu.Ol(this, piksel);

    private readonly Dictionary<Control, bool> _gorunurluk = [];

    private void Goster(Control kontrol, bool gorunur)
    {
        _gorunurluk[kontrol] = gorunur;
        kontrol.Visible = gorunur;
    }

    private bool Gorunur(Control kontrol) => !_gorunurluk.TryGetValue(kontrol, out var gorunur) || gorunur;

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        PerformLayout();
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        Yerlestir();
    }

    private static void Yerlestir(Control kontrol, int x, int y, int genislik, int yukseklik)
    {
        if (kontrol.Bounds != new Rectangle(x, y, genislik, yukseklik))
        {
            kontrol.SetBounds(x, y, genislik, yukseklik);
        }
    }

    private int Akit(IReadOnlyList<(Control Kontrol, int Genislik, int Yukseklik)> ogeler, int x0, int y, int genislik, bool sagaYasla)
    {
        var bosluk = Ol(8);
        var satirlar = new List<List<(Control Kontrol, int Genislik, int Yukseklik)>> { new() };
        var satirGenisligi = 0;
        foreach (var oge in ogeler.Where(o => Gorunur(o.Kontrol)))
        {
            var gerekli = satirlar[^1].Count == 0 ? oge.Genislik : satirGenisligi + bosluk + oge.Genislik;
            if (satirlar[^1].Count > 0 && gerekli > genislik)
            {
                satirlar.Add([]);
                satirGenisligi = 0;
                gerekli = oge.Genislik;
            }
            satirlar[^1].Add(oge);
            satirGenisligi = gerekli;
        }
        foreach (var satir in satirlar.Where(s => s.Count > 0))
        {
            var toplam = satir.Sum(o => Math.Min(o.Genislik, genislik)) + bosluk * (satir.Count - 1);
            var yukseklik = satir.Max(o => o.Yukseklik);
            var x = sagaYasla ? x0 + Math.Max(0, genislik - toplam) : x0;
            foreach (var (kontrol, g, h) in satir)
            {
                var gercek = Math.Min(g, genislik);
                Yerlestir(kontrol, x, y + (yukseklik - h) / 2, gercek, h);
                x += gercek + bosluk;
            }
            y += yukseklik + bosluk;
        }
        return satirlar.Any(s => s.Count > 0) ? y - bosluk : y;
    }

    private void Yerlestir()
    {
        if (_yerlesiyor || IsDisposed)
        {
            return;
        }
        _yerlesiyor = true;
        SuspendLayout();
        try
        {
            var kenar = Ol(32);
            var bosluk = Ol(10);
            var genislik = Math.Max(ClientSize.Width - 2 * kenar, Ol(280));
            var x0 = kenar;
            var y = Ol(20);
            var ust = y;

            var baslikYuk = Olcu.SatirYuksekligi(Olcu.Yazi(_baslik));
            var baslikGen = Olcu.Genislik(_baslik) + Ol(4);
            var adimYuk = Olcu.SatirYuksekligi(_etkinAdimYazisi) + Ol(8);
            var adimlar = _adimlar.Select(a => ((Control)a, Olcu.Genislik(a.Text, _etkinAdimYazisi) + Ol(22), adimYuk)).ToList();
            var adimToplam = adimlar.Sum(a => a.Item2) + Ol(8) * (adimlar.Count - 1);
            if (baslikGen + Ol(24) + adimToplam <= genislik)
            {
                Yerlestir(_baslik, x0, y, baslikGen, baslikYuk);
                Akit(adimlar, x0 + baslikGen + Ol(24), y + (baslikYuk - adimYuk) / 2, genislik - baslikGen - Ol(24), true);
                y += Math.Max(baslikYuk, adimYuk);
            }
            else
            {
                Yerlestir(_baslik, x0, y, Math.Min(baslikGen, genislik), baslikYuk);
                y = Akit(adimlar, x0, y + baslikYuk + Ol(6), genislik, false);
            }
            y += bosluk;

            var dugmeYuk = Olcu.DugmeYuksekligi(_demoKutu);
            var okutmaYuk = Math.Max(_okutma.Height, dugmeYuk);
            var dugmeler = new List<(Control, int, int)>
            {
                (_demoKutu, Olcu.DugmeGenisligi(_demoKutu), dugmeYuk),
                (_elleRecete, Olcu.DugmeGenisligi(_elleRecete), dugmeYuk),
                (_listeler, Olcu.DugmeGenisligi(_listeler) + Ol(28), dugmeYuk)
            };
            var dugmeToplam = dugmeler.Sum(o => o.Item2) + Ol(8) * dugmeler.Count;
            if (genislik - dugmeToplam >= Ol(220))
            {
                Yerlestir(_okutma, x0, y + (okutmaYuk - _okutma.Height) / 2, genislik - dugmeToplam, _okutma.Height);
                Akit(dugmeler, x0 + genislik - dugmeToplam + Ol(8), y + (okutmaYuk - dugmeYuk) / 2, dugmeToplam - Ol(8), true);
                y += okutmaYuk;
            }
            else
            {
                Yerlestir(_okutma, x0, y, genislik, _okutma.Height);
                y = Akit(dugmeler, x0, y + _okutma.Height + Ol(8), genislik, false);
            }
            y += bosluk;

            if (Gorunur(_gidenBandi))
            {
                var ic = Ol(12);
                var gonderGen = Olcu.DugmeGenisligi(_simdiGonder);
                var metinGen = Math.Max(Ol(120), genislik - 2 * ic - gonderGen - Ol(12));
                var metinYuk = Olcu.Yukseklik(_gidenMetni, metinGen);
                var bantYuk = Math.Max(metinYuk, dugmeYuk) + 2 * Ol(6);
                Yerlestir(_gidenBandi, x0, y, genislik, bantYuk);
                Yerlestir(_gidenMetni, ic, (bantYuk - metinYuk) / 2, metinGen, metinYuk);
                Yerlestir(_simdiGonder, genislik - ic - gonderGen, (bantYuk - dugmeYuk) / 2, gonderGen, dugmeYuk);
                y += bantYuk + bosluk;
            }

            if (Gorunur(_mesajKutusu))
            {
                var ic = Ol(12);
                var metinYuk = Olcu.Yukseklik(_mesaj, genislik - 2 * ic);
                Yerlestir(_mesajKutusu, x0, y, genislik, metinYuk + 2 * Ol(6));
                Yerlestir(_mesaj, ic, Ol(6), genislik - 2 * ic, metinYuk);
                y += metinYuk + 2 * Ol(6) + bosluk;
            }

            if (Gorunur(_hastaKarti))
            {
                var yuk = HastaKartiniYerlestir(genislik);
                Yerlestir(_hastaKarti, x0, y, genislik, yuk);
                y += yuk + bosluk;
            }

            if (Gorunur(_digerBandi))
            {
                var ic = Ol(12);
                var dugmeGen = Olcu.DugmeGenisligi(_siradakiniAc);
                var metinGen = Math.Max(Ol(120), genislik - 2 * ic - dugmeGen - Ol(12));
                var metinYuk = Olcu.Yukseklik(_digerMetni, metinGen);
                var bantYuk = Math.Max(metinYuk, dugmeYuk) + 2 * Ol(8);
                Yerlestir(_digerBandi, x0, y, genislik, bantYuk);
                Yerlestir(_digerMetni, ic, (bantYuk - metinYuk) / 2, metinGen, metinYuk);
                Yerlestir(_siradakiniAc, genislik - ic - dugmeGen, (bantYuk - dugmeYuk) / 2, dugmeGen, dugmeYuk);
                y += bantYuk + bosluk;
            }

            var sagVar = Gorunur(_odemeKarti) || Gorunur(_kontrolPaneli);
            var sagSutun = sagVar ? SagSutunGenisligi(genislik) : 0;
            var yanYana = sagVar && genislik - sagSutun - Ol(16) >= Ol(560);
            var solAlan = yanYana ? genislik - sagSutun - Ol(16) : genislik;
            _kontrolPaneli.DarAlanda = sagVar && !yanYana;
            if (!yanYana && Gorunur(_kontrolPaneli))
            {
                var ustPanelYuk = _kontrolPaneli.IstenenYukseklik(genislik);
                Yerlestir(_kontrolPaneli, x0, y, genislik, ustPanelYuk);
                y += ustPanelYuk + bosluk;
            }
            var toplamYuk = Gorunur(_toplamMetni) ? Olcu.Yukseklik(_toplamMetni, solAlan) : 0;
            var altDugmeler = new List<(Control, int, int)>
            {
                (_gonder, Olcu.DugmeGenisligi(_gonder), Olcu.DugmeYuksekligi(_gonder)),
                (_beklet, Olcu.DugmeGenisligi(_beklet), Olcu.DugmeYuksekligi(_beklet)),
                (_kutuCikar, Olcu.DugmeGenisligi(_kutuCikar), Olcu.DugmeYuksekligi(_kutuCikar))
            };
            var altSatirlar = AltSatirSayisi(altDugmeler, solAlan);
            var altDugmeYuk = altSatirlar * (altDugmeler.Where(d => Gorunur(d.Item1)).Select(d => d.Item3).DefaultIfEmpty(0).Max() + Ol(8)) - Ol(8);
            var notYuk = Olcu.Yukseklik(_gonderNotu, solAlan);
            var altBolum = (toplamYuk > 0 ? toplamYuk + Ol(8) : 0) + altDugmeYuk + Ol(8) + notYuk;
            var tabloYuk = Math.Max(Ol(160), ClientSize.Height - y - altBolum - bosluk - Ol(20));
            var anaY = y;

            if (Gorunur(_tablo))
            {
                Yerlestir(_tablo, x0, anaY, solAlan, tabloYuk);
                SutunlariSigdir(solAlan);
            }
            if (Gorunur(_bosMetin))
            {
                var bosYuk = Olcu.Yukseklik(_bosMetin, solAlan - Ol(40));
                Yerlestir(_bosMetin, x0 + Ol(20), anaY + Math.Max(0, (tabloYuk - bosYuk) / 3), solAlan - Ol(40), bosYuk);
            }
            if (Gorunur(_yukleniyor))
            {
                var yGen = Math.Min(solAlan, Ol(420));
                var yYuk = Ol(64);
                var yNotGen = Math.Max(Ol(120), Math.Min(solAlan - Ol(40), Ol(520)));
                var yNotYuk = Gorunur(_yukleniyorNotu) ? Olcu.Yukseklik(_yukleniyorNotu, yNotGen) : 0;
                var yY = anaY + Math.Max(0, (tabloYuk - yYuk - yNotYuk) / 2);
                Yerlestir(_yukleniyor, x0 + (solAlan - yGen) / 2, yY, yGen, yYuk);
                if (Gorunur(_yukleniyorNotu))
                {
                    Yerlestir(_yukleniyorNotu, x0 + (solAlan - yNotGen) / 2, yY + yYuk + Ol(4), yNotGen, yNotYuk);
                }
            }
            var by = anaY + tabloYuk + Ol(8);
            if (Gorunur(_toplamMetni))
            {
                Yerlestir(_toplamMetni, x0, by, solAlan, toplamYuk);
                by += toplamYuk + Ol(8);
            }
            var dugmeUst = by;
            by = Akit(altDugmeler, x0, by, solAlan, false) + Ol(8);
            if (Gorunur(_bekleyenPanel))
            {
                var ic = Ol(12);
                var vazgecGen = Gorunur(_vazgec) ? Olcu.DugmeGenisligi(_vazgec) : 0;
                var vazgecYuk = Olcu.DugmeYuksekligi(_vazgec);
                var metinGen = Math.Max(Ol(120), solAlan - 2 * ic - (vazgecGen > 0 ? vazgecGen + Ol(12) : 0));
                var metinYuk = Olcu.Yukseklik(_bekleyenMetni, metinGen);
                var panelYuk = Math.Max(Math.Max(metinYuk, Gorunur(_vazgec) ? vazgecYuk : 0) + 2 * Ol(8), by - Ol(8) - dugmeUst);
                Yerlestir(_bekleyenPanel, x0, dugmeUst, solAlan, panelYuk);
                Yerlestir(_bekleyenMetni, ic, (panelYuk - metinYuk) / 2, metinGen, metinYuk);
                if (Gorunur(_vazgec))
                {
                    Yerlestir(_vazgec, solAlan - ic - vazgecGen, (panelYuk - vazgecYuk) / 2, vazgecGen, vazgecYuk);
                }
                by = Math.Max(by, dugmeUst + panelYuk + Ol(8));
            }
            Yerlestir(_gonderNotu, x0, by, solAlan, notYuk);
            by += notYuk;

            var solAlt = by;
            var sagDogal = anaY;
            var sagX = yanYana ? x0 + solAlan + Ol(16) : x0;
            var sy = yanYana ? anaY : by + Ol(12);
            if (!yanYana)
            {
                sagSutun = genislik;
            }
            if (Gorunur(_odemeKarti))
            {
                var kartYuk = OdemeKartiniYerlestir(sagSutun);
                sagDogal += kartYuk + Ol(12);
                if (yanYana && !Gorunur(_kontrolPaneli))
                {
                    kartYuk = Math.Max(kartYuk, by - anaY);
                }
                Yerlestir(_odemeKarti, sagX, sy, sagSutun, kartYuk);
                sy += kartYuk + Ol(12);
            }
            if (yanYana && Gorunur(_kontrolPaneli))
            {
                var simge = _kontrolPaneli.Boyut == KontrolPaneliBoyutu.Simge;
                var panelGen = simge ? _kontrolPaneli.SimgeGenisligi : sagSutun;
                var panelYuk = _kontrolPaneli.IstenenYukseklik(panelGen);
                sagDogal += panelYuk;
                if (!simge && yanYana)
                {
                    panelYuk = Math.Max(panelYuk, by - sy);
                }
                Yerlestir(_kontrolPaneli, yanYana ? sagX + sagSutun - panelGen : sagX, sy, panelGen, panelYuk);
                sy += panelYuk;
            }
            by = Math.Max(by, sy);
            var fark = tabloYuk - Ol(160);
            var enAz = (yanYana ? Math.Max(solAlt - fark, sagDogal) : by - fark) + Ol(20);
            if (enAz != _enAzYukseklik)
            {
                _enAzYukseklik = enAz;
                if (IsHandleCreated && Parent is { } kap)
                {
                    BeginInvoke(() => kap.PerformLayout());
                }
            }
        }
        finally
        {
            ResumeLayout(false);
            _yerlesiyor = false;
        }
    }

    public int EnAzYukseklik(int genislik) => _enAzYukseklik;

    private int AltSatirSayisi(IReadOnlyList<(Control Kontrol, int Genislik, int Yukseklik)> ogeler, int genislik)
    {
        var satir = 1;
        var dolu = 0;
        foreach (var oge in ogeler.Where(o => Gorunur(o.Kontrol)))
        {
            var gerekli = dolu == 0 ? oge.Genislik : dolu + Ol(8) + oge.Genislik;
            if (dolu > 0 && gerekli > genislik)
            {
                satir++;
                gerekli = oge.Genislik;
            }
            dolu = gerekli;
        }
        return satir;
    }

    private int HastaKartiniYerlestir(int kartGen)
    {
        var ic = Ol(14);
        var avatar = Ol(44);
        Yerlestir(_avatar, ic, ic, avatar, avatar);
        var adX = ic + avatar + Ol(12);
        var adYuk = Olcu.SatirYuksekligi(Olcu.Yazi(_hastaAdi));
        var ayrintiYuk = Olcu.SatirYuksekligi(Olcu.Yazi(_hastaAyrinti));
        var adGen = Math.Min(Math.Max(Olcu.Genislik(_hastaAdi), Olcu.Genislik(_hastaAyrinti)) + Ol(4), Math.Max(Ol(160), kartGen - adX - ic));
        Yerlestir(_hastaAdi, adX, ic - Ol(2), adGen, adYuk);
        Yerlestir(_hastaAyrinti, adX, ic - Ol(2) + adYuk, adGen, ayrintiYuk);
        var solBlokAlt = Math.Max(ic + avatar, ic - Ol(2) + adYuk + ayrintiYuk);

        var alanX = adX + adGen + Ol(28);
        var alanY = ic - Ol(2);
        var alanSinir = kartGen - ic;
        if (alanSinir - alanX < Ol(220))
        {
            alanX = adX;
            alanY = solBlokAlt + Ol(10);
        }
        var x = alanX;
        var y = alanY;
        var satirYuk = 0;
        var baslikYuk = Olcu.SatirYuksekligi(Olcu.Yazi(_alanBasliklari[0]));
        for (var i = 0; i < 4; i++)
        {
            var dogal = Math.Max(Olcu.Genislik(_alanBasliklari[i]), Olcu.Genislik(_alanDegerleri[i])) + Ol(4);
            var gen = Math.Min(dogal, alanSinir - alanX);
            if (x > alanX && x + gen > alanSinir)
            {
                x = alanX;
                y += satirYuk + Ol(10);
                satirYuk = 0;
            }
            gen = Math.Min(dogal, alanSinir - x);
            var degerYuk = Olcu.Yukseklik(_alanDegerleri[i], gen);
            Yerlestir(_alanBasliklari[i], x, y, gen, baslikYuk);
            Yerlestir(_alanDegerleri[i], x, y + baslikYuk, gen, degerYuk);
            satirYuk = Math.Max(satirYuk, baslikYuk + degerYuk);
            x += gen + Ol(28);
        }
        return Math.Max(solBlokAlt, y + satirYuk) + ic;
    }

    private int SagSutunGenisligi(int genislik)
    {
        var odeme = Gorunur(_odemeKarti) ? OdemeKartiGenisligi(genislik) : 0;
        var panel = !Gorunur(_kontrolPaneli) ? 0
            : _kontrolPaneli.Boyut == KontrolPaneliBoyutu.Simge ? _kontrolPaneli.SimgeGenisligi
            : Math.Clamp(genislik * 3 / 10, Ol(300), Math.Max(Ol(300), genislik * 2 / 5));
        return Math.Max(odeme, panel);
    }

    private int OdemeKartiGenisligi(int genislik)
    {
        var ic = Ol(16);
        var listeFontu = _odenecekler.Appearance.GetFont();
        var gerekli = new[]
        {
            Olcu.Genislik(_odemeBasligi),
            Olcu.Genislik(_odenecekTutar),
            Olcu.DugmeGenisligi(_nakit) + Ol(8) + Olcu.DugmeGenisligi(_kart),
            _odenecekler.Items.Count == 0 ? 0 : _odenecekler.Items.Cast<CheckedListBoxItem>().Max(o => Olcu.Genislik(o.Description, listeFontu)) + Ol(64)
        }.Max() + 2 * ic;
        return Math.Clamp(gerekli, Ol(300), Math.Max(Ol(300), genislik * 2 / 5));
    }

    private int OdemeKartiniYerlestir(int kartGen)
    {
        var ic = Ol(16);
        var gen = kartGen - 2 * ic;
        var y = ic;
        var baslikYuk = Olcu.SatirYuksekligi(Olcu.Yazi(_odemeBasligi));
        Yerlestir(_odemeBasligi, ic, y, gen, baslikYuk);
        y += baslikYuk + Ol(6);
        var aciklamaYuk = Olcu.Yukseklik(_odemeAciklama, gen);
        Yerlestir(_odemeAciklama, ic, y, gen, aciklamaYuk);
        y += aciklamaYuk + Ol(10);
        if (Gorunur(_odenecekler))
        {
            var satirYuk = Olcu.SatirYuksekligi(_odenecekler.Appearance.GetFont()) + Ol(10);
            var listeYuk = Math.Clamp(_odenecekler.Items.Count * satirYuk + Ol(8), satirYuk + Ol(8), satirYuk * 5 + Ol(8));
            _odenecekler.ItemHeight = satirYuk;
            Yerlestir(_odenecekler, ic, y, gen, listeYuk);
            y += listeYuk + Ol(12);
        }
        if (Gorunur(_odenecekEtiketi))
        {
            var etiketYuk = Olcu.SatirYuksekligi(Olcu.Yazi(_odenecekEtiketi));
            Yerlestir(_odenecekEtiketi, ic, y, gen, etiketYuk);
            y += etiketYuk;
            var tutarYuk = Olcu.SatirYuksekligi(Olcu.Yazi(_odenecekTutar));
            Yerlestir(_odenecekTutar, ic, y, gen, tutarYuk);
            y += tutarYuk + Ol(10);
            var nakitGen = Olcu.DugmeGenisligi(_nakit);
            var kartGenisligi = Olcu.DugmeGenisligi(_kart);
            var dugmeYuk = Math.Max(Olcu.DugmeYuksekligi(_nakit), Olcu.DugmeYuksekligi(_kart));
            if (nakitGen + Ol(8) + kartGenisligi <= gen)
            {
                var yarim = (gen - Ol(8)) / 2;
                var solGen = Math.Max(nakitGen, yarim);
                Yerlestir(_nakit, ic, y, solGen, dugmeYuk);
                Yerlestir(_kart, ic + solGen + Ol(8), y, gen - solGen - Ol(8), dugmeYuk);
                y += dugmeYuk;
            }
            else
            {
                Yerlestir(_nakit, ic, y, gen, dugmeYuk);
                Yerlestir(_kart, ic, y + dugmeYuk + Ol(8), gen, dugmeYuk);
                y += 2 * dugmeYuk + Ol(8);
            }
        }
        return y + ic;
    }

    public void ReceteyiGoster(ReceteEkranVerisi? veri)
    {
        if (IsDisposed)
        {
            return;
        }
        _veri = veri;
        _receteGizli = false;
        _yukleniyorMu = false;
        Goster(_yukleniyor, false);
        Goster(_yukleniyorNotu, false);
        var acik = veri is not null;
        Goster(_hastaKarti, acik);
        Goster(_tablo, acik);
        Goster(_toplamMetni, acik);
        Goster(_bosMetin, !acik);
        Goster(_digerBandi, acik && veri!.DigerEReceteler.Count > 0);
        Goster(_kontrolPaneli, acik);
        if (veri is null)
        {
            _tablo.DataSource = null;
            OdemeyiGoster(null);
            AdimlariBoya(ReceteAdimi.ReceteyiBul);
            EylemleriAyarla();
            PerformLayout();
            return;
        }
        var baslik = veri.Baslik;
        _avatar.Text = baslik.BasHarfler;
        _hastaAdi.Text = baslik.HastaAdi;
        _hastaAyrinti.Text = baslik.HastaAyrintisi;
        _alanDegerleri[0].Text = baslik.KurumVeStatu;
        _alanDegerleri[1].Text = baslik.EReceteNo;
        _alanDegerleri[2].Text = baslik.ReceteTuru;
        _alanDegerleri[3].Text = baslik.Hekim;
        if (veri.DigerEReceteler.Count > 0)
        {
            var sayi = veri.DigerEReceteler.Count;
            _digerMetni.Text = $"Bu hastanın bugün {sayi} e-reçetesi daha var ({string.Join(", ", veri.DigerEReceteler)}). Hepsini karşılayıp tek ödemede, tek fişte toplayabilirsiniz.";
        }

        var ozet = veri.Ozet;
        var odakli = _gorunum.GetFocusedRow() is TabloSatiri satir ? satir.KalemId : (Guid?)null;
        _programatik = true;
        try
        {
            var satirlar = ozet.Satirlar.Select(s => new TabloSatiri(
                s.KalemId,
                s.GorunenAd,
                s.RaporluMu ? $"{s.Kullanim} · raporlu" : s.Kullanim,
                s.KutuAdedi,
                s.KarekodDurumu,
                s.HastaOder,
                s.KurumOder,
                s.TamamlandiMi,
                s.EslenenAdet > 0 && !s.TamamlandiMi,
                s.EslenenAdet > 0)).ToList();
            _tablo.DataSource = satirlar;
            var sira = satirlar.FindIndex(s => s.KalemId == odakli);
            _gorunum.FocusedRowHandle = sira < 0 ? 0 : sira;
        }
        finally
        {
            _programatik = false;
        }
        var basiMetni = ozet.ReceteBasiPay > 0 ? $"Reçete başı katılım payı {Para.Metin(ozet.ReceteBasiPay)} dahil" : "Reçete başı katılım payı yok";
        _toplamMetni.Text = ozet.Satirlar.Any(s => s.EslenenAdet > 0)
            ? $"{basiMetni}   ·   Hasta öder {Para.Metin(ozet.HastaToplami)}   ·   Kurum öder {Para.Metin(ozet.KurumToplami)}"
            : $"{TutarBekleniyorMetni}   ·   Hasta öder —   ·   Kurum öder —";
        _gonder.Text = ozet.Durum == ReceteDurumu.Taslak ? GonderMetni : ReceteKarsilamaSunucusu.DurumAdi(ozet.Durum);
        AdimlariBoya(veri.OdemeKalani is not null ? ReceteAdimi.Odeme : ozet.Adim);
        OdemeyiGoster(veri);
        EylemleriAyarla();
        PerformLayout();
    }

    private ReceteEkranVerisi? GorunenVeri => _receteGizli ? null : _veri;

    private void ReceteyiGizle()
    {
        _receteGizli = _veri is not null;
        foreach (var kontrol in new Control[] { _hastaKarti, _digerBandi, _tablo, _toplamMetni, _kontrolPaneli })
        {
            Goster(kontrol, false);
        }
        OdemeyiGoster(null);
        AdimlariBoya(ReceteAdimi.ReceteyiBul);
        _gonder.Text = GonderMetni;
    }

    public void SorguyuBitir(Guid? receteId)
    {
        if (!IsDisposed && (_receteGizli || _yukleniyorMu))
        {
            ReceteyiGoster(_veri?.Ozet.ReceteId == receteId ? _veri : null);
        }
    }

    private void SutunlariKur()
    {
        _gorunum.Columns.Clear();
        var ilac = _gorunum.Columns.AddVisible(nameof(TabloSatiri.Ilac), "İlaç ve kullanım");
        ilac.MinWidth = Ol(180);
        ilac.Width = Ol(360);
        foreach (var (alan, baslik, ornek, para) in new[]
        {
            (nameof(TabloSatiri.Adet), "Adet", "999", false),
            (nameof(TabloSatiri.Karekod), "Karekod", "2/3 okutuldu", false),
            (SutSutunu, "SUT kontrolü", "Branş uygun değil", false),
            (nameof(TabloSatiri.HastaOder), "Hasta öder", "₺99.999,99", true),
            (nameof(TabloSatiri.KurumOder), "Kurum öder", "₺99.999,99", true)
        })
        {
            var sutun = _gorunum.Columns.AddVisible(alan, baslik);
            if (alan == SutSutunu)
            {
                sutun.UnboundDataType = typeof(string);
            }
            var genislik = Math.Max(Olcu.Genislik(baslik, _gorunum.Appearance.HeaderPanel.GetFont()), Olcu.Genislik(ornek, IlacAdiYazisi)) + Ol(alan == SutSutunu ? 40 : 32);
            sutun.MinWidth = genislik;
            sutun.Width = genislik;
            sutun.OptionsColumn.FixedWidth = true;
            if (para)
            {
                sutun.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
                sutun.DisplayFormat.FormatString = Para.SutunBicimi;
                sutun.AppearanceCell.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
                sutun.AppearanceHeader.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
            }
        }
    }

    private void SutunlariSigdir(int tabloGenisligi)
    {
        var paraSutunlari = new[] { nameof(TabloSatiri.HastaOder), nameof(TabloSatiri.KurumOder) }
            .Select(ad => _gorunum.Columns[ad])
            .Where(c => c is not null)
            .ToList();
        if (paraSutunlari.Count == 0)
        {
            return;
        }
        foreach (var sutun in paraSutunlari)
        {
            if (ParaSutunlari.EnUzunTutar(_gorunum, sutun) is { } tutar)
            {
                ParaSutunlari.Genislet(_gorunum, sutun, tutar);
            }
        }
        var kalan = tabloGenisligi - Ol(4) - _gorunum.Columns.Where(c => !paraSutunlari.Contains(c)).Sum(c => c.MinWidth);
        _gorunum.BeginUpdate();
        try
        {
            foreach (var sutun in paraSutunlari)
            {
                var sigar = kalan >= sutun.MinWidth;
                if (sigar)
                {
                    kalan -= sutun.MinWidth;
                }
                if (sutun.Visible != sigar)
                {
                    sutun.Visible = sigar;
                }
            }
            var sira = 0;
            foreach (var sutun in _gorunum.Columns.Where(c => c.Visible).OrderBy(c => _gorunum.Columns.IndexOf(c)))
            {
                sutun.VisibleIndex = sira++;
            }
        }
        finally
        {
            _gorunum.EndUpdate();
        }
    }

    private Font IlacAdiYazisi => _ilacAdiYazisi ??= new Font(_gorunum.Appearance.Row.GetFont(), FontStyle.Bold);

    private const TextFormatFlags IlacBayraklari = TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.TextBoxControl;

    private (int Ad, int Kullanim) IlacHucresiOlcusu(TabloSatiri satir, int genislik)
    {
        var sinir = new Size(Math.Max(Ol(40), genislik), int.MaxValue);
        var ad = TextRenderer.MeasureText(satir.Ilac, IlacAdiYazisi, sinir, IlacBayraklari).Height;
        var kullanim = TextRenderer.MeasureText(satir.Kullanim, _gorunum.Appearance.Row.GetFont(), sinir, IlacBayraklari).Height;
        return (ad, kullanim);
    }

    private const string SutSutunu = "SutKontrolu";

    private (string Metin, KontrolDurumu? Durum) SutHucresi(Guid kalemId)
    {
        if (_kontrol?.KalemSonucu(kalemId) is { } kalem)
        {
            return (KontrolEtiketi.Etiket(kalem), kalem.Durum);
        }
        return (_kontrolEdiliyor ? "Bakılıyor…" : "—", null);
    }

    private void SutHucresiniCiz(RowCellCustomDrawEventArgs e, TabloSatiri satir)
    {
        e.Appearance.FillRectangle(e.Cache, e.Bounds);
        var (metin, durum) = SutHucresi(satir.KalemId);
        var yazi = _gorunum.Appearance.Row.GetFont();
        var ic = Ol(8);
        if (durum is not { } d)
        {
            TextRenderer.DrawText(e.Graphics, metin, yazi, new Rectangle(e.Bounds.X + ic, e.Bounds.Y, e.Bounds.Width - 2 * ic, e.Bounds.Height), _tema.Etkin.IkincilMetin, TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            return;
        }
        var cift = _tema.DurumRenginiGetir(d switch
        {
            KontrolDurumu.Risk => DurumRengi.Risk,
            KontrolDurumu.Uyari => DurumRengi.Uyari,
            KontrolDurumu.Uygun => DurumRengi.Uygun,
            _ => DurumRengi.Bilgi
        });
        var kalin = _kalinHucreYazisi ??= new Font(yazi, FontStyle.Bold);
        var hapYuk = Olcu.SatirYuksekligi(kalin) + Ol(2);
        var hapGen = Math.Min(Olcu.Genislik(metin, kalin) + Ol(16), e.Bounds.Width - 2 * ic);
        var hap = new Rectangle(e.Bounds.X + ic, e.Bounds.Y + (e.Bounds.Height - hapYuk) / 2, hapGen, hapYuk);
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using (var yol = new System.Drawing.Drawing2D.GraphicsPath())
        {
            var cap = hapYuk;
            yol.AddArc(hap.X, hap.Y, cap, cap, 90, 180);
            yol.AddArc(hap.Right - cap, hap.Y, cap, cap, 270, 180);
            yol.CloseFigure();
            using var dolgu = new SolidBrush(cift.Zemin);
            e.Graphics.FillPath(dolgu, yol);
        }
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.None;
        TextRenderer.DrawText(e.Graphics, metin, kalin, hap, cift.Yazi, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
    }

    private void HucreCiziliyor(object? gonderen, RowCellCustomDrawEventArgs e)
    {
        if (e.Column.FieldName == SutSutunu && _gorunum.GetRow(e.RowHandle) is TabloSatiri sutSatiri)
        {
            SutHucresiniCiz(e, sutSatiri);
            e.Handled = true;
            return;
        }
        if (e.Column.FieldName != nameof(TabloSatiri.Ilac) || _gorunum.GetRow(e.RowHandle) is not TabloSatiri satir)
        {
            return;
        }
        e.Appearance.FillRectangle(e.Cache, e.Bounds);
        var ic = Ol(8);
        var genislik = e.Bounds.Width - 2 * ic;
        var (adYuk, kullanimYuk) = IlacHucresiOlcusu(satir, genislik);
        var ust = e.Bounds.Y + Math.Max(Ol(4), (e.Bounds.Height - adYuk - kullanimYuk) / 2);
        TextRenderer.DrawText(e.Graphics, satir.Ilac, IlacAdiYazisi, new Rectangle(e.Bounds.X + ic, ust, genislik, adYuk), _tema.Etkin.Metin, IlacBayraklari);
        TextRenderer.DrawText(e.Graphics, satir.Kullanim, _gorunum.Appearance.Row.GetFont(), new Rectangle(e.Bounds.X + ic, ust + adYuk, genislik, kullanimYuk), _tema.Etkin.IkincilMetin, IlacBayraklari);
        e.Handled = true;
    }

    private void SatirYuksekligiHesaplaniyor(object? gonderen, RowHeightEventArgs e)
    {
        if (_gorunum.GetRow(e.RowHandle) is not TabloSatiri satir || _gorunum.Columns[nameof(TabloSatiri.Ilac)] is not { } sutun)
        {
            return;
        }
        var genislik = sutun.VisibleWidth - 2 * Ol(8);
        var (adYuk, kullanimYuk) = IlacHucresiOlcusu(satir, genislik);
        e.RowHeight = Math.Max(Ol(40), adYuk + kullanimYuk + Ol(12));
    }

    private void OdemeyiGoster(ReceteEkranVerisi? veri)
    {
        var odemeAdimi = veri is not null && (veri.OdemeKalani is not null || veri.Odenecekler.Count > 0);
        Goster(_odemeKarti, odemeAdimi || veri?.Ozet.Adim == ReceteAdimi.Tamamlandi);
        Goster(_odenecekler, false);
        Goster(_odenecekEtiketi, odemeAdimi);
        Goster(_odenecekTutar, odemeAdimi);
        Goster(_nakit, odemeAdimi);
        Goster(_kart, odemeAdimi);
        if (veri is null)
        {
            return;
        }
        if (veri.OdemeKalani is { } kalan)
        {
            _odemeAciklama.Text = "Reçeteler tek satışta toplandı ve kurum payı yazıldı. Kalan tutarı nakit ya da kartla alın.";
            _odenecekTutar.Text = Para.Metin(kalan);
            return;
        }
        if (veri.Odenecekler.Count == 0)
        {
            _odemeAciklama.Text = veri.Ozet.Adim == ReceteAdimi.Tamamlandi
                ? "Bu reçetenin ödemesi alındı."
                : "Bütün kutular okutulup reçete MEDULA'ya gönderilince ödeme burada alınır. Hastanın ödeyeceği tutar tablonun altında görünür.";
            return;
        }
        _odemeAciklama.Text = veri.Odenecekler.Count > 1
            ? "Bu hastanın ödemesi alınmamış reçeteleri. İşaretli olanlar tek ödemede, tek fişte toplanır."
            : "Hastanın ödeyeceği tutarı nakit ya da kartla alın.";
        _programatik = true;
        try
        {
            _odenecekler.Items.Clear();
            foreach (var recete in veri.Odenecekler)
            {
                _odenecekler.Items.Add(recete.Id, $"{recete.EReceteNo}   {Para.Metin(recete.KatilimPayi)}   {recete.Durum}", recete.Secili ? CheckState.Checked : CheckState.Unchecked, true);
            }
        }
        finally
        {
            _programatik = false;
        }
        Goster(_odenecekler, true);
        _odenecekTutar.Text = Para.Metin(veri.Odenecekler.Where(o => o.Secili).Sum(o => o.KatilimPayi));
    }

    private void AdimlariBoya(ReceteAdimi etkin)
    {
        var palet = _tema.Etkin;
        var tamam = _tema.DurumRenginiGetir(DurumRengi.Uygun);
        for (var i = 0; i < _adimlar.Length; i++)
        {
            var adimNo = i + 1;
            var adim = _adimlar[i];
            var etkinMi = adimNo == (int)etkin;
            var gecildiMi = adimNo < (int)etkin;
            adim.Appearance.BackColor = etkinMi ? palet.AnaDugme : gecildiMi ? tamam.Zemin : palet.Yuzey;
            adim.Appearance.ForeColor = etkinMi ? Color.White : gecildiMi ? tamam.Yazi : palet.IkincilMetin;
            adim.Appearance.Font = etkinMi ? _etkinAdimYazisi : _adimYazisi;
            adim.Appearance.Options.UseBackColor = true;
            adim.Appearance.Options.UseForeColor = true;
            adim.Appearance.Options.UseFont = true;
        }
    }

    public void KontrolSonucunuGoster(ReceteKontrolSonucu? sonuc, bool kontrolEdiliyor, string? hata)
    {
        if (IsDisposed)
        {
            return;
        }
        _kontrol = sonuc;
        _kontrolEdiliyor = kontrolEdiliyor;
        _kontrolPaneli.Goster(sonuc is null ? null : KontrolPaneliIcerigi.Olustur(sonuc), kontrolEdiliyor, hata);
        _gorunum.LayoutChanged();
        PerformLayout();
    }

    public void MesajGoster(string mesaj, DurumRengi renk)
    {
        if (IsDisposed)
        {
            return;
        }
        _mesaj.Text = mesaj;
        _mesajRengi = renk;
        Goster(_mesajKutusu, true);
        MesajRenginiUygula();
        PerformLayout();
    }

    public void MesajiTemizle()
    {
        if (IsDisposed)
        {
            return;
        }
        _mesaj.Text = string.Empty;
        _mesajRengi = null;
        Goster(_mesajKutusu, false);
        PerformLayout();
    }

    public void BekleniyorGoster(bool bekleniyor, string? aciklama, bool vazgecilebilir)
    {
        if (IsDisposed)
        {
            return;
        }
        _bekleniyor = bekleniyor;
        _vazgecilebilir = bekleniyor && vazgecilebilir;
        _bekleyenMetni.Text = aciklama ?? string.Empty;
        Goster(_vazgec, _vazgecilebilir);
        Goster(_bekleyenPanel, bekleniyor);
        if (bekleniyor)
        {
            _bekleyenPanel.BringToFront();
        }
        EylemleriAyarla();
        PerformLayout();
        if (_vazgecilebilir)
        {
            _vazgec.Focus();
        }
    }

    public void GidenKutusuOzetiniGoster(int bekleyen, int reddedilen, int yarimKalan)
    {
        if (IsDisposed)
        {
            return;
        }
        _bekleyenSayisi = bekleyen;
        _yarimOgesi.Caption = $"Yarım kalanlar ({yarimKalan})";
        _gidenOgesi.Caption = $"Giden kutusu ({bekleyen})";
        _redOgesi.Caption = $"Reddedilenler ({reddedilen})";
        _gidenMetni.Text = $"Giden kutusunda {bekleyen} reçete MEDULA'ya gönderilmeyi bekliyor. İlaçlar verildi; MEDULA'ya ulaşılınca reçeteler kendiliğinden gönderilir.";
        Goster(_gidenBandi, bekleyen > 0);
        _simdiGonder.Enabled = bekleyen > 0 && !_bekleniyor;
        PerformLayout();
    }

    public void YukleniyorGoster(string? baslik, string? aciklama)
    {
        if (IsDisposed)
        {
            return;
        }
        _yukleniyorMu = baslik is not null;
        _bekleniyor = _yukleniyorMu;
        _vazgecilebilir = false;
        if (baslik is not null)
        {
            _yukleniyor.Caption = baslik;
            _yukleniyorNotu.Text = aciklama ?? string.Empty;
            ReceteyiGizle();
        }
        Goster(_yukleniyor, _yukleniyorMu);
        Goster(_yukleniyorNotu, _yukleniyorMu && !string.IsNullOrWhiteSpace(_yukleniyorNotu.Text));
        Goster(_bosMetin, _veri is null && !_yukleniyorMu);
        if (_yukleniyorMu)
        {
            _yukleniyor.BringToFront();
            _yukleniyorNotu.BringToFront();
        }
        EylemleriAyarla();
        PerformLayout();
    }

    public void OkutmayiTemizle()
    {
        if (!IsDisposed)
        {
            _okutma.Text = string.Empty;
        }
    }

    public void OkutmayaOdaklan()
    {
        if (!IsDisposed && _okutma.Enabled && !_bekleniyor)
        {
            _okutma.Focus();
        }
    }

    public Guid? HastaSec(IReadOnlyList<HastaSecenegi> adaylar)
    {
        using var pencere = new HastaSecmePenceresi("Hastayı seçin", "Bu adla birden çok hasta kayıtlı. E-reçetedeki hastayı T.C. ya da yaşına bakarak seçin.", adaylar);
        return pencere.ShowDialog(FindForm()) == DialogResult.OK ? pencere.SecilenId : null;
    }

    public ElleReceteGirdisi? ElleReceteIste(string? eReceteNo, IReadOnlyList<HastaSecenegi> hastalar, DateOnly bugun, bool medulaYok)
    {
        using var pencere = new ElleRecetePenceresi(eReceteNo, hastalar, bugun, medulaYok);
        return pencere.ShowDialog(FindForm()) == DialogResult.OK ? pencere.Girdi : null;
    }

    public Guid? ReceteSec(string baslik, string aciklama, IReadOnlyList<ReceteListeSatiri> satirlar, string? acmaMetni)
    {
        using var pencere = new ReceteListesiPenceresi(baslik, aciklama, satirlar, acmaMetni, _listelerAktarilabilir);
        return pencere.ShowDialog(FindForm()) == DialogResult.OK ? pencere.SecilenId : null;
    }

    public bool OnayIste(string metin, string onayMetni) => OnayPenceresi.Sor(FindForm(), metin, onayMetni);

    public bool KisayolIsle(Keys tus)
    {
        switch (tus)
        {
            case Keys.Escape when _vazgecilebilir:
                _sunucu?.OdemedenVazgec();
                return true;
            case Keys.F2 when !_bekleniyor:
                _okutma.Focus();
                _okutma.SelectAll();
                return true;
            case Keys.F8 when _beklet.Enabled:
                _sunucu?.YeniRecete();
                return true;
            case Keys.F9 when _gonder.Enabled && Gorunur(_gonder):
                _sunucu?.MedulayaGonder();
                return true;
            case Keys.F9 when _nakit.Enabled && Gorunur(_nakit):
                _sunucu?.OdemeAl(OdemeTipi.Nakit);
                return true;
            default:
                return false;
        }
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (_sunucu is not null && !DesignMode)
        {
            _sunucu.Baslat();
            _okutma.Focus();
        }
    }

    protected override bool ProcessCmdKey(ref Message mesaj, Keys tus) =>
        KisayolIsle(tus) || base.ProcessCmdKey(ref mesaj, tus);

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _tema.TemaDegisti -= TemaDegisti;
            _adimYazisi.Dispose();
            _alanYazisi.Dispose();
            _toplamYazisi.Dispose();
            _ilacAdiYazisi?.Dispose();
            _etkinAdimYazisi.Dispose();
            _kalinHucreYazisi?.Dispose();
        }
        base.Dispose(disposing);
    }

    private void EylemleriAyarla()
    {
        var serbest = !_bekleniyor;
        var veri = GorunenVeri;
        var ozet = veri?.Ozet;
        var odemeVar = veri is not null && (veri.OdemeKalani is not null || veri.Odenecekler.Count > 0);
        _okutma.Enabled = serbest;
        _elleRecete.Enabled = serbest;
        _demoKutu.Enabled = serbest && ozet is { OkutmaAcikMi: true } && !ozet.GonderilebilirMi;
        _gonder.Enabled = serbest && ozet is { GonderilebilirMi: true };
        Goster(_gonder, !odemeVar);
        _kutuCikar.Enabled = serbest && ozet is { OkutmaAcikMi: true } && _gorunum.GetFocusedRow() is TabloSatiri { Karekod: not "Okutulmadı" };
        _beklet.Enabled = serbest && veri is not null;
        _beklet.Text = ozet is { OkutmaAcikMi: true } ? "Reçeteyi beklet" : "Yeni reçete";
        _nakit.Enabled = serbest && odemeVar;
        _kart.Enabled = serbest && odemeVar;
        _odenecekler.Enabled = serbest;
        _listeler.Enabled = serbest;
        _simdiGonder.Enabled = serbest && _bekleyenSayisi > 0;
    }

    private void RenkleriUygula()
    {
        var palet = _tema.Etkin;
        _baslik.Appearance.ForeColor = palet.Baslik;
        _baslik.Appearance.Options.UseForeColor = true;
        foreach (var etiket in new[] { _hastaAyrinti, _gonderNotu, _yukleniyorNotu, _odemeAciklama, _odenecekEtiketi, _bosMetin, _bekleyenMetni }.Concat(_alanBasliklari))
        {
            etiket.Appearance.ForeColor = palet.IkincilMetin;
            etiket.Appearance.Options.UseForeColor = true;
        }
        foreach (var etiket in new[] { _hastaAdi, _odemeBasligi, _odenecekTutar, _toplamMetni }.Concat(_alanDegerleri))
        {
            etiket.Appearance.ForeColor = palet.Baslik;
            etiket.Appearance.Options.UseForeColor = true;
        }
        _avatar.Appearance.BackColor = palet.AnaDugme;
        _avatar.Appearance.ForeColor = Color.White;
        _avatar.Appearance.Options.UseBackColor = true;
        _avatar.Appearance.Options.UseForeColor = true;
        foreach (var kart in new[] { _hastaKarti, _odemeKarti, _bekleyenPanel })
        {
            kart.Appearance.BackColor = palet.Yuzey;
            kart.Appearance.Options.UseBackColor = true;
        }
        var bilgi = _tema.DurumRenginiGetir(DurumRengi.Bilgi);
        _digerBandi.Appearance.BackColor = bilgi.Zemin;
        _digerBandi.Appearance.Options.UseBackColor = true;
        _digerMetni.Appearance.ForeColor = bilgi.Yazi;
        _digerMetni.Appearance.Options.UseForeColor = true;
        var uyari = _tema.DurumRenginiGetir(DurumRengi.Uyari);
        _gidenBandi.Appearance.BackColor = uyari.Zemin;
        _gidenBandi.Appearance.Options.UseBackColor = true;
        _gidenMetni.Appearance.ForeColor = uyari.Yazi;
        _gidenMetni.Appearance.Options.UseForeColor = true;
        _yukleniyor.Appearance.BackColor = palet.SayfaZemini;
        _yukleniyor.Appearance.Options.UseBackColor = true;
        _yukleniyor.AppearanceCaption.ForeColor = palet.Baslik;
        _yukleniyor.AppearanceCaption.Options.UseForeColor = true;
        _yukleniyor.AppearanceDescription.ForeColor = palet.IkincilMetin;
        _yukleniyor.AppearanceDescription.Options.UseForeColor = true;
        AnaDugmeBicimi.Uygula(_gonder, palet);
        AnaDugmeBicimi.Uygula(_nakit, palet);
        _kontrolPaneli.Invalidate();
        MesajRenginiUygula();
        AdimlariBoya(GorunenVeri is not { } veri ? ReceteAdimi.ReceteyiBul : veri.OdemeKalani is not null ? ReceteAdimi.Odeme : veri.Ozet.Adim);
    }

    private void MesajRenginiUygula()
    {
        if (_mesajRengi is not { } renk)
        {
            return;
        }
        var cift = _tema.DurumRenginiGetir(renk);
        _mesajKutusu.Appearance.BackColor = cift.Zemin;
        _mesajKutusu.Appearance.Options.UseBackColor = true;
        _mesaj.Appearance.BackColor = cift.Zemin;
        _mesaj.Appearance.ForeColor = cift.Yazi;
        _mesaj.Appearance.Options.UseBackColor = true;
        _mesaj.Appearance.Options.UseForeColor = true;
    }

    private void TemaDegisti(object? gonderen, EventArgs e)
    {
        RenkleriUygula();
        _gorunum.RefreshData();
    }

    private void HucreyiBoya(object? gonderen, RowCellStyleEventArgs e)
    {
        if (_gorunum.GetRow(e.RowHandle) is not TabloSatiri satir)
        {
            return;
        }
        if (e.Column.FieldName == nameof(TabloSatiri.Karekod))
        {
            var renk = satir.Tamam ? DurumRengi.Uygun : satir.Kismi ? DurumRengi.Uyari : DurumRengi.Risk;
            e.Appearance.ForeColor = _tema.DurumRenginiGetir(renk).Yazi;
            _kalinHucreYazisi ??= new Font(e.Appearance.Font, FontStyle.Bold);
            e.Appearance.Font = _kalinHucreYazisi;
        }
    }

    private void TutarYazisi(object? gonderen, CustomColumnDisplayTextEventArgs e)
    {
        if (e.Column.FieldName is nameof(TabloSatiri.HastaOder) or nameof(TabloSatiri.KurumOder)
            && e.ListSourceRowIndex >= 0 && _tablo.DataSource is List<TabloSatiri> satirlar && e.ListSourceRowIndex < satirlar.Count && !satirlar[e.ListSourceRowIndex].Okutuldu)
        {
            e.DisplayText = "—";
        }
    }

    private void OkutmaTusuBasildi(object? gonderen, KeyEventArgs e)
    {
        if (e.KeyCode != Keys.Enter)
        {
            return;
        }
        e.Handled = true;
        e.SuppressKeyPress = true;
        _sunucu?.Okut(_okutma.Text);
    }

    private void TabloTusuBasildi(object? gonderen, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Delete && _kutuCikar.Enabled)
        {
            e.Handled = true;
            KutuCikar();
        }
    }

    private void KutuCikar()
    {
        if (_gorunum.GetFocusedRow() is TabloSatiri satir)
        {
            _sunucu?.SonKutuyuCikar(satir.KalemId);
        }
    }

    private void SiradakiniAc()
    {
        if (_veri is { DigerEReceteler.Count: > 0 } veri)
        {
            _sunucu?.ReceteAc(veri.DigerEReceteler[0]);
        }
    }

    private void OdenecekIsaretleniyor(object? gonderen, ItemCheckingEventArgs e)
    {
        if (!_programatik && e.NewValue != CheckState.Checked && _veri is { } veri && _odenecekler.Items[e.Index].Value is Guid id && id == veri.Ozet.ReceteId)
        {
            e.Cancel = true;
            MesajGoster("Açık reçete ödemeden çıkarılamaz; yalnızca hastanın diğer reçetelerinin işaretini kaldırabilirsiniz.", DurumRengi.Bilgi);
        }
    }

    private void OdenecekIsaretlendi(object? gonderen, DevExpress.XtraEditors.Controls.ItemCheckEventArgs e)
    {
        if (_programatik || _odenecekler.Items[e.Index].Value is not Guid id)
        {
            return;
        }
        _sunucu?.SecimDegisti(id, e.State == CheckState.Checked);
    }
}
