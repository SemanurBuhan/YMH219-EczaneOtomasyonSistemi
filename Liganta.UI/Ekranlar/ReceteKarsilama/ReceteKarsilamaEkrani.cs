using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using Liganta.Core.Receteler;
using Liganta.Core.Satislar;
using Liganta.Core.Urunler;
using Liganta.UI.Menu;
using Liganta.UI.Ortak;
using Liganta.UI.Tema;

namespace Liganta.UI.Ekranlar.ReceteKarsilama;

public sealed class ReceteKarsilamaEkrani : UserControl, IReceteKarsilamaGorunumu, IEkranKisayollari
{
    private sealed record TabloSatiri(Guid KalemId, string Ilac, string Kullanim, int Adet, string Karekod, string Rapor, decimal HastaOder, decimal KurumOder, bool Tamam, bool Kismi);

    private static readonly string[] AdimAdlari = ["Reçeteyi bul", "Karekodları okut", "Kontrol et", "MEDULA'ya gönder", "Ödeme"];

    private readonly TemaYoneticisi _tema;
    private readonly Font _adimYazisi = new("Segoe UI Variable Text", 9F);
    private readonly Font _etkinAdimYazisi = new("Segoe UI Variable Text", 9F, FontStyle.Bold);
    private Font? _kalinHucreYazisi;
    private ReceteKarsilamaSunucusu? _sunucu;
    private ReceteEkranVerisi? _veri;
    private DurumRengi? _mesajRengi;
    private bool _bekleniyor;
    private bool _vazgecilebilir;
    private bool _programatik;

    private readonly LabelControl _baslik = new() { Text = "Reçete karşıla" };
    private readonly LabelControl[] _adimlar = AdimAdlari.Select(_ => new LabelControl()).ToArray();
    private readonly LabelControl _mesaj = new();
    private readonly TextEdit _okutma = new();
    private readonly SimpleButton _demoKutu = new() { Text = "Demo kutu okut" };
    private readonly LabelControl _gidenOzeti = new();
    private readonly SimpleButton _yarimKalanlar = new() { Text = "Yarım kalanlar" };
    private readonly SimpleButton _gidenKutusu = new() { Text = "Giden kutusu" };
    private readonly SimpleButton _reddedilenler = new() { Text = "Reddedilenler" };
    private readonly SimpleButton _simdiGonder = new() { Text = "Şimdi gönder" };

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

    private readonly KisayolluDugme _gonder = new() { Text = "MEDULA'ya gönder ve ödemeye geç", Kisayol = "F9" };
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

    public ReceteKarsilamaEkrani(TemaYoneticisi tema)
    {
        ArgumentNullException.ThrowIfNull(tema);
        _tema = tema;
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
        _baslik.Location = new Point(32, 20);
        var x = 1068;
        for (var i = AdimAdlari.Length - 1; i >= 0; i--)
        {
            var adim = _adimlar[i];
            adim.Text = $" {i + 1}  {AdimAdlari[i]} ";
            adim.AutoSizeMode = LabelAutoSizeMode.None;
            adim.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
            adim.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
            adim.Appearance.Options.UseTextOptions = true;
            var genislik = TextRenderer.MeasureText(adim.Text, adim.Font).Width + 18;
            x -= genislik + 6;
            adim.SetBounds(x, 26, genislik, 26);
            adim.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        }

        _mesaj.AutoSizeMode = LabelAutoSizeMode.None;
        _mesaj.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _mesaj.Appearance.Options.UseTextOptions = true;
        _mesaj.Padding = new Padding(8, 4, 8, 4);
        _mesaj.SetBounds(32, 62, 1036, 40);
        _mesaj.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

        _okutma.SetBounds(32, 110, 420, 32);
        _okutma.Properties.NullValuePrompt = "E-reçete no ya da kutunun karekodu, sonra Enter";
        _okutma.Properties.NullValuePromptShowForEmptyValue = true;
        _okutma.KeyDown += OkutmaTusuBasildi;
        _demoKutu.SetBounds(460, 110, 130, 32);
        _demoKutu.Click += (_, _) => _sunucu?.DemoKutuOkut();
        _gidenOzeti.AutoSizeMode = LabelAutoSizeMode.None;
        _gidenOzeti.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
        _gidenOzeti.Appearance.Options.UseTextOptions = true;
        _gidenOzeti.SetBounds(598, 92, 470, 18);
        _gidenOzeti.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _yarimKalanlar.SetBounds(640, 112, 106, 30);
        _gidenKutusu.SetBounds(752, 112, 100, 30);
        _reddedilenler.SetBounds(858, 112, 104, 30);
        _simdiGonder.SetBounds(968, 112, 100, 30);
        foreach (var dugme in new[] { _yarimKalanlar, _gidenKutusu, _reddedilenler, _simdiGonder })
        {
            dugme.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        }
        _yarimKalanlar.Click += (_, _) => _sunucu?.YarimKalanlariAc();
        _gidenKutusu.Click += (_, _) => _sunucu?.GidenKutusunuAc();
        _reddedilenler.Click += (_, _) => _sunucu?.ReddedilenleriAc();
        _simdiGonder.Click += (_, _) => _sunucu?.GidenKutusunuSimdiGonder();

        _hastaKarti.BorderStyle = BorderStyles.Simple;
        _hastaKarti.SetBounds(32, 152, 1036, 70);
        _hastaKarti.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _avatar.AutoSizeMode = LabelAutoSizeMode.None;
        _avatar.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        _avatar.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _avatar.Appearance.Font = Baslikli(11F);
        _avatar.Appearance.Options.UseFont = true;
        _avatar.Appearance.Options.UseTextOptions = true;
        _avatar.SetBounds(14, 13, 44, 44);
        _hastaAdi.Appearance.Font = Baslikli(13F);
        _hastaAdi.Appearance.Options.UseFont = true;
        _hastaAdi.AutoSizeMode = LabelAutoSizeMode.None;
        _hastaAdi.SetBounds(70, 12, 300, 24);
        _hastaAyrinti.AutoSizeMode = LabelAutoSizeMode.None;
        _hastaAyrinti.SetBounds(70, 38, 300, 20);
        int[] solKenar = [400, 560, 690, 830];
        int[] genislikler = [150, 120, 130, 200];
        for (var i = 0; i < 4; i++)
        {
            _alanBasliklari[i].AutoSizeMode = LabelAutoSizeMode.None;
            _alanBasliklari[i].SetBounds(solKenar[i], 14, genislikler[i], 18);
            _alanDegerleri[i].AutoSizeMode = LabelAutoSizeMode.None;
            _alanDegerleri[i].Appearance.Font = new Font("Segoe UI Variable Text", 9.5F, FontStyle.Bold);
            _alanDegerleri[i].Appearance.Options.UseFont = true;
            _alanDegerleri[i].SetBounds(solKenar[i], 36, genislikler[i], 20);
        }
        _hastaKarti.Controls.AddRange([_avatar, _hastaAdi, _hastaAyrinti, .. _alanBasliklari, .. _alanDegerleri]);

        _digerBandi.BorderStyle = BorderStyles.NoBorder;
        _digerBandi.SetBounds(32, 230, 1036, 44);
        _digerBandi.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _digerMetni.AutoSizeMode = LabelAutoSizeMode.None;
        _digerMetni.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _digerMetni.Appearance.Options.UseTextOptions = true;
        _digerMetni.SetBounds(14, 6, 860, 32);
        _digerMetni.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _siradakiniAc.SetBounds(892, 6, 130, 32);
        _siradakiniAc.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _siradakiniAc.Click += (_, _) => SiradakiniAc();
        _digerBandi.Controls.AddRange([_digerMetni, _siradakiniAc]);

        _tablo.MainView = _gorunum;
        _tablo.ViewCollection.Add(_gorunum);
        _gorunum.GridControl = _tablo;
        _gorunum.OptionsBehavior.Editable = false;
        _gorunum.OptionsView.ShowGroupPanel = false;
        _gorunum.OptionsView.ShowIndicator = false;
        _gorunum.OptionsView.ColumnAutoWidth = true;
        _gorunum.OptionsSelection.EnableAppearanceFocusedCell = false;
        _gorunum.RowHeight = 40;
        _gorunum.RowCellStyle += HucreyiBoya;
        _gorunum.FocusedRowChanged += (_, _) => { if (!_programatik) { EylemleriAyarla(); } };
        _tablo.KeyDown += TabloTusuBasildi;
        _tablo.SetBounds(32, 282, 680, 300);
        _tablo.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
        _bosMetin.AutoSizeMode = LabelAutoSizeMode.None;
        _bosMetin.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _bosMetin.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        _bosMetin.Appearance.Options.UseTextOptions = true;
        _bosMetin.Text = "Henüz açık reçete yok.\nE-reçete numarasını üstteki kutuya yazıp Enter'a basın. Demo için 1MK2601, 2FS2601, 3AD2601, 4ZA2601, 5HC2601 ya da 6EY2601 deneyebilirsiniz.";
        _bosMetin.SetBounds(32, 300, 680, 80);
        _bosMetin.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _toplamMetni.AutoSizeMode = LabelAutoSizeMode.None;
        _toplamMetni.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
        _toplamMetni.Appearance.Font = new Font("Segoe UI Variable Text", 10F, FontStyle.Bold);
        _toplamMetni.Appearance.Options.UseFont = true;
        _toplamMetni.Appearance.Options.UseTextOptions = true;
        _toplamMetni.SetBounds(32, 588, 680, 22);
        _toplamMetni.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;

        _gonder.SetBounds(32, 618, 300, 40);
        _beklet.SetBounds(340, 618, 170, 40);
        _kutuCikar.SetBounds(518, 618, 140, 40);
        foreach (var dugme in new Control[] { _gonder, _beklet, _kutuCikar })
        {
            dugme.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;
        }
        _gonder.Click += (_, _) => _sunucu?.MedulayaGonder();
        _beklet.Click += (_, _) => _sunucu?.YeniRecete();
        _kutuCikar.Click += (_, _) => KutuCikar();
        _gonderNotu.AutoSizeMode = LabelAutoSizeMode.None;
        _gonderNotu.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _gonderNotu.Appearance.Options.UseTextOptions = true;
        _gonderNotu.SetBounds(32, 664, 680, 36);
        _gonderNotu.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;

        _bekleyenPanel.BorderStyle = BorderStyles.Simple;
        _bekleyenPanel.SetBounds(32, 618, 680, 44);
        _bekleyenPanel.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
        _bekleyenMetni.AutoSizeMode = LabelAutoSizeMode.None;
        _bekleyenMetni.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _bekleyenMetni.Appearance.Options.UseTextOptions = true;
        _bekleyenMetni.SetBounds(12, 4, 540, 36);
        _bekleyenMetni.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _vazgec.SetBounds(560, 7, 110, 30);
        _vazgec.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _vazgec.Click += (_, _) => _sunucu?.OdemedenVazgec();
        _bekleyenPanel.Controls.AddRange([_bekleyenMetni, _vazgec]);
        _bekleyenPanel.Visible = false;

        _odemeKarti.BorderStyle = BorderStyles.Simple;
        _odemeKarti.SetBounds(728, 282, 340, 418);
        _odemeKarti.Anchor = AnchorStyles.Top | AnchorStyles.Right | AnchorStyles.Bottom;
        _odemeBasligi.Appearance.Font = Baslikli(12F);
        _odemeBasligi.Appearance.Options.UseFont = true;
        _odemeBasligi.Location = new Point(16, 14);
        _odemeAciklama.AutoSizeMode = LabelAutoSizeMode.None;
        _odemeAciklama.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _odemeAciklama.Appearance.Options.UseTextOptions = true;
        _odemeAciklama.SetBounds(16, 44, 308, 54);
        _odenecekler.SetBounds(16, 104, 308, 150);
        _odenecekler.CheckOnClick = true;
        _odenecekler.ItemCheck += OdenecekIsaretlendi;
        _odenecekEtiketi.Location = new Point(16, 266);
        _odenecekTutar.Appearance.Font = Baslikli(18F);
        _odenecekTutar.Appearance.Options.UseFont = true;
        _odenecekTutar.Location = new Point(16, 288);
        _nakit.SetBounds(16, 340, 150, 40);
        _kart.SetBounds(174, 340, 150, 40);
        _nakit.Click += (_, _) => _sunucu?.OdemeAl(OdemeTipi.Nakit);
        _kart.Click += (_, _) => _sunucu?.OdemeAl(OdemeTipi.Kart);
        _odemeKarti.Controls.AddRange([_odemeBasligi, _odemeAciklama, _odenecekler, _odenecekEtiketi, _odenecekTutar, _nakit, _kart]);

        Controls.AddRange([_baslik, .. _adimlar, _mesaj, _okutma, _demoKutu, _gidenOzeti, _yarimKalanlar, _gidenKutusu, _reddedilenler, _simdiGonder,
            _hastaKarti, _digerBandi, _bosMetin, _tablo, _toplamMetni, _bekleyenPanel, _gonder, _beklet, _kutuCikar, _gonderNotu, _odemeKarti]);
        _bekleyenPanel.BringToFront();
    }

    public void ReceteyiGoster(ReceteEkranVerisi? veri)
    {
        if (IsDisposed)
        {
            return;
        }
        _veri = veri;
        var acik = veri is not null;
        _hastaKarti.Visible = acik;
        _tablo.Visible = acik;
        _toplamMetni.Visible = acik;
        _bosMetin.Visible = !acik;
        _digerBandi.Visible = acik && veri!.DigerEReceteler.Count > 0;
        if (veri is null)
        {
            _tablo.DataSource = null;
            OdemeyiGoster(null);
            AdimlariBoya(ReceteAdimi.ReceteyiBul);
            EylemleriAyarla();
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
                s.Kullanim,
                s.KutuAdedi,
                s.KarekodDurumu,
                s.RaporluMu ? "Raporlu" : "Raporsuz",
                s.HastaOder,
                s.KurumOder,
                s.TamamlandiMi,
                s.EslenenAdet > 0 && !s.TamamlandiMi)).ToList();
            _tablo.DataSource = satirlar;
            SutunlariKur();
            var sira = satirlar.FindIndex(s => s.KalemId == odakli);
            _gorunum.FocusedRowHandle = sira < 0 ? 0 : sira;
        }
        finally
        {
            _programatik = false;
        }
        var basiMetni = ozet.ReceteBasiPay > 0 ? $"Reçete başı katılım payı {Para.Metin(ozet.ReceteBasiPay)} dahil" : "Reçete başı katılım payı yok";
        _toplamMetni.Text = $"{basiMetni}     Hasta öder {Para.Metin(ozet.HastaToplami)}     Kurum öder {Para.Metin(ozet.KurumToplami)}";
        _gonder.Text = ozet.Durum == ReceteDurumu.Taslak ? "MEDULA'ya gönder ve ödemeye geç" : ReceteKarsilamaSunucusu.DurumAdi(ozet.Durum);
        AdimlariBoya(veri.OdemeKalani is not null ? ReceteAdimi.Odeme : ozet.Adim);
        OdemeyiGoster(veri);
        EylemleriAyarla();
    }

    private void SutunlariKur()
    {
        var tanimlar = new Dictionary<string, (string Baslik, int Genislik, bool Para)>
        {
            [nameof(TabloSatiri.Ilac)] = ("İlaç", 190, false),
            [nameof(TabloSatiri.Kullanim)] = ("Kullanım", 180, false),
            [nameof(TabloSatiri.Adet)] = ("Adet", 44, false),
            [nameof(TabloSatiri.Karekod)] = ("Karekod", 100, false),
            [nameof(TabloSatiri.Rapor)] = ("Rapor", 70, false),
            [nameof(TabloSatiri.HastaOder)] = ("Hasta öder", 80, true),
            [nameof(TabloSatiri.KurumOder)] = ("Kurum öder", 80, true)
        };
        if (_gorunum.Columns.Count == 0)
        {
            _gorunum.PopulateColumns();
        }
        foreach (GridColumn sutun in _gorunum.Columns)
        {
            if (!tanimlar.TryGetValue(sutun.FieldName, out var tanim))
            {
                sutun.Visible = false;
                continue;
            }
            sutun.Caption = tanim.Baslik;
            sutun.Width = tanim.Genislik;
            if (tanim.Para)
            {
                sutun.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
                sutun.DisplayFormat.FormatString = Para.SutunBicimi;
                sutun.AppearanceCell.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
                sutun.AppearanceHeader.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
            }
        }
    }

    private void OdemeyiGoster(ReceteEkranVerisi? veri)
    {
        var odemeAdimi = veri is not null && (veri.OdemeKalani is not null || veri.Odenecekler.Count > 0);
        _odemeKarti.Visible = veri is not null;
        _odenecekler.Visible = false;
        _odenecekEtiketi.Visible = odemeAdimi;
        _odenecekTutar.Visible = odemeAdimi;
        _nakit.Visible = odemeAdimi;
        _kart.Visible = odemeAdimi;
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
                _odenecekler.Items.Add(recete.Id, $"{recete.EReceteNo}  {recete.Durum}  {Para.Metin(recete.KatilimPayi)}", recete.Secili ? CheckState.Checked : CheckState.Unchecked, recete.Id != veri.Ozet.ReceteId);
            }
        }
        finally
        {
            _programatik = false;
        }
        _odenecekler.Visible = true;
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

    public void MesajGoster(string mesaj, DurumRengi renk)
    {
        if (IsDisposed)
        {
            return;
        }
        _mesaj.Text = mesaj;
        _mesajRengi = renk;
        _mesaj.Visible = true;
        MesajRenginiUygula();
    }

    public void MesajiTemizle()
    {
        if (IsDisposed)
        {
            return;
        }
        _mesaj.Text = string.Empty;
        _mesajRengi = null;
        _mesaj.Visible = false;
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
        _vazgec.Visible = _vazgecilebilir;
        _bekleyenPanel.Visible = bekleniyor;
        if (bekleniyor)
        {
            _bekleyenPanel.BringToFront();
        }
        EylemleriAyarla();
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
        var parcalar = new List<string>();
        parcalar.Add(bekleyen == 0 ? "Giden kutusu boş" : $"Giden kutusunda {bekleyen} reçete bekliyor");
        if (reddedilen > 0)
        {
            parcalar.Add($"bugün {reddedilen} ret");
        }
        if (yarimKalan > 0)
        {
            parcalar.Add($"{yarimKalan} yarım kalan reçete");
        }
        _gidenOzeti.Text = string.Join(", ", parcalar);
        var renk = _tema.DurumRenginiGetir(bekleyen > 0 || reddedilen > 0 ? DurumRengi.Uyari : DurumRengi.Uygun);
        _gidenOzeti.Appearance.ForeColor = renk.Yazi;
        _gidenOzeti.Appearance.Options.UseForeColor = true;
        _simdiGonder.Enabled = bekleyen > 0 && !_bekleniyor;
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

    public ElleReceteGirdisi? ElleReceteIste(string eReceteNo, IReadOnlyList<HastaSecenegi> hastalar, DateOnly bugun)
    {
        using var pencere = new ElleRecetePenceresi(eReceteNo, hastalar, bugun);
        return pencere.ShowDialog(FindForm()) == DialogResult.OK ? pencere.Girdi : null;
    }

    public Guid? ReceteSec(string baslik, string aciklama, IReadOnlyList<ReceteListeSatiri> satirlar, string? acmaMetni)
    {
        using var pencere = new ReceteListesiPenceresi(baslik, aciklama, satirlar, acmaMetni);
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
            case Keys.F9 when _gonder.Enabled && _gonder.Visible:
                _sunucu?.MedulayaGonder();
                return true;
            case Keys.F9 when _nakit.Enabled && _nakit.Visible:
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
            _etkinAdimYazisi.Dispose();
            _kalinHucreYazisi?.Dispose();
        }
        base.Dispose(disposing);
    }

    private void EylemleriAyarla()
    {
        var serbest = !_bekleniyor;
        var ozet = _veri?.Ozet;
        var odemeVar = _veri is not null && (_veri.OdemeKalani is not null || _veri.Odenecekler.Count > 0);
        _okutma.Enabled = serbest;
        _demoKutu.Enabled = serbest && ozet is { OkutmaAcikMi: true } && !ozet.GonderilebilirMi;
        _gonder.Enabled = serbest && ozet is { GonderilebilirMi: true };
        _gonder.Visible = !odemeVar;
        _kutuCikar.Enabled = serbest && ozet is { OkutmaAcikMi: true } && _gorunum.GetFocusedRow() is TabloSatiri { Karekod: not "Okutulmadı" };
        _beklet.Enabled = serbest && _veri is not null;
        _beklet.Text = ozet is { OkutmaAcikMi: true } ? "Reçeteyi beklet" : "Yeni reçete";
        _nakit.Enabled = serbest && odemeVar;
        _kart.Enabled = serbest && odemeVar;
        _odenecekler.Enabled = serbest;
        _yarimKalanlar.Enabled = serbest;
        _gidenKutusu.Enabled = serbest;
        _reddedilenler.Enabled = serbest;
        if (!serbest)
        {
            _simdiGonder.Enabled = false;
        }
    }

    private void RenkleriUygula()
    {
        var palet = _tema.Etkin;
        _baslik.Appearance.ForeColor = palet.Baslik;
        _baslik.Appearance.Options.UseForeColor = true;
        foreach (var etiket in new[] { _hastaAyrinti, _gonderNotu, _odemeAciklama, _odenecekEtiketi, _bosMetin, _bekleyenMetni }.Concat(_alanBasliklari))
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
        AnaDugmeBicimi.Uygula(_gonder, palet);
        AnaDugmeBicimi.Uygula(_nakit, palet);
        MesajRenginiUygula();
        AdimlariBoya(_veri is null ? ReceteAdimi.ReceteyiBul : _veri.OdemeKalani is not null ? ReceteAdimi.Odeme : _veri.Ozet.Adim);
    }

    private void MesajRenginiUygula()
    {
        if (_mesajRengi is not { } renk)
        {
            return;
        }
        var cift = _tema.DurumRenginiGetir(renk);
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
        else if (e.Column.FieldName is nameof(TabloSatiri.Kullanim) or nameof(TabloSatiri.Rapor))
        {
            e.Appearance.ForeColor = _tema.Etkin.IkincilMetin;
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

    private void OdenecekIsaretlendi(object? gonderen, DevExpress.XtraEditors.Controls.ItemCheckEventArgs e)
    {
        if (_programatik || _odenecekler.Items[e.Index].Value is not Guid id)
        {
            return;
        }
        _sunucu?.SecimDegisti(id, e.State == CheckState.Checked);
    }
}
