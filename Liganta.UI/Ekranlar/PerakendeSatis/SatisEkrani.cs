using DevExpress.XtraEditors;
using DevExpress.XtraGrid.Views.Base;
using Liganta.Core.Satislar;
using Liganta.Core.Urunler;
using Liganta.UI.Ekranlar.ReceteKarsilama;
using Liganta.UI.Menu;
using Liganta.UI.Ortak;
using Liganta.UI.Tema;

namespace Liganta.UI.Ekranlar.PerakendeSatis;

public partial class SatisEkrani : UserControl, ISatisGorunumu, IEkranKisayollari
{
    private sealed class AcikSatisSecenegi
    {
        public AcikSatisSecenegi(YarimKalanSatis satis) => Satis = satis;

        public YarimKalanSatis Satis { get; }

        public override string ToString() => $"{Satis.SatisNo}  {Para.Metin(Satis.Toplam)}  {Satis.KalemSayisi} ürün  {Satis.SonIslemMetni}";
    }

    private readonly TemaYoneticisi? _tema;
    private SatisSunucusu? _sunucu;
    private Guid? _acilacakSatis;
    private SepetGorunumu _sepet = SepetGorunumu.Bos;
    private MusteriGorunumu? _musteri;
    private bool _kartBekleniyor;
    private bool _programatik;
    private DurumRengi? _mesajRengi;

    public SatisEkrani()
        : this(null)
    {
    }

    public SatisEkrani(TemaYoneticisi? tema)
    {
        _tema = tema;
        InitializeComponent();
        UrunAdiniSar();
        okutmaKutusu.SizeChanged += (_, _) => IpucunuSigdir();
        if (_tema is not null)
        {
            _tema.TemaDegisti += TemaDegisti;
            RenkleriUygula();
        }
    }

    public void SunucuBagla(SatisSunucusu sunucu, Guid? acilacakSatis = null)
    {
        ArgumentNullException.ThrowIfNull(sunucu);
        _sunucu = sunucu;
        _acilacakSatis = acilacakSatis;
    }

    public void SepetiGoster(SepetGorunumu sepet)
    {
        if (IsDisposed)
        {
            return;
        }
        var oncekiAdet = _sepet.Satirlar.Count;
        if (_sepet.SatisNo is not null && _sepet.SatisNo != sepet.SatisNo)
        {
            nakitDugmesi.Checked = true;
        }
        var oncekiKalem = sepetGorunumu.GetFocusedRow() is SepetSatiri odakli ? odakli.KalemId : (Guid?)null;
        _sepet = sepet;
        _programatik = true;
        try
        {
            sepetGorunumu.CloseEditor();
            sepetTablosu.DataSource = sepet.Satirlar.ToList();
            SutunlariSigdir();
            if (sepet.Satirlar.Count > oncekiAdet || oncekiKalem is null)
            {
                sepetGorunumu.MoveLast();
            }
            else
            {
                var sira = sepet.Satirlar.ToList().FindIndex(s => s.KalemId == oncekiKalem);
                sepetGorunumu.FocusedRowHandle = sira < 0 ? 0 : sira;
            }
        }
        finally
        {
            _programatik = false;
        }
        fisEtiketi.Text = sepet.SatisNo is null ? "Yeni satış" : $"Fiş no {sepet.SatisNo}";
        toplamDegeri.Text = Para.Metin(sepet.Toplam);
        kdvDegeri.Text = Para.Metin(sepet.KdvToplami);
        odenenDegeri.Text = Para.Metin(sepet.Odenen);
        kalanDegeri.Text = Para.Metin(sepet.Kalan);
        tutarKutusu.EditValue = sepet.Kalan;
        EylemleriAyarla();
    }

    public void MusteriyiGoster(MusteriGorunumu? musteri)
    {
        if (IsDisposed)
        {
            return;
        }
        _musteri = musteri;
        musteriEtiketi.Text = musteri is null ? "Müşteri seçilmedi" : $"{musteri.Ad}. {musteri.VeresiyeMetni}";
        musteriSecDugmesi.Text = musteri is null ? "Müşteri seç" : "Değiştir";
        musteriKaldirDugmesi.Visible = musteri is not null;
        EylemleriAyarla();
        PerformLayout();
    }

    public Guid? MusteriSec(IReadOnlyList<HastaSecenegi> musteriler)
    {
        using var pencere = new MusteriSecmePenceresi(musteriler);
        return pencere.ShowDialog(FindForm()) == DialogResult.OK ? pencere.SecilenId : null;
    }

    public void DigerSatislariGoster(IReadOnlyList<YarimKalanSatis> satislar)
    {
        if (IsDisposed)
        {
            return;
        }
        acikSatislarKutusu.Properties.Items.Clear();
        foreach (var satis in satislar)
        {
            acikSatislarKutusu.Properties.Items.Add(new AcikSatisSecenegi(satis));
        }
        uyariPaneli.Visible = satislar.Count > 0;
        if (satislar.Count > 0)
        {
            uyariEtiketi.Text = satislar.Count == 1 ? "Yarım kalan 1 satış var" : $"Yarım kalan {satislar.Count} satış var";
            acikSatislarKutusu.SelectedIndex = 0;
        }
    }

    public void MesajGoster(string mesaj, DurumRengi renk)
    {
        if (IsDisposed)
        {
            return;
        }
        mesajEtiketi.Text = mesaj;
        mesajEtiketi.Visible = true;
        _mesajRengi = renk;
        RenkleriUygula();
    }

    public void MesajiTemizle()
    {
        if (!IsDisposed)
        {
            mesajEtiketi.Text = string.Empty;
            mesajEtiketi.Visible = false;
            _mesajRengi = null;
        }
    }

    public void ParaUstunuGoster(decimal paraUstu)
    {
        if (!IsDisposed)
        {
            paraUstuDegeri.Text = Para.Metin(paraUstu);
        }
    }

    public void KartBekleniyorGoster(bool bekleniyor, string? aciklama)
    {
        if (IsDisposed)
        {
            return;
        }
        _kartBekleniyor = bekleniyor;
        bekleyenEtiketi.Text = aciklama ?? string.Empty;
        bekleyenPanel.Visible = bekleniyor;
        EylemleriAyarla();
        if (bekleniyor)
        {
            vazgecDugmesi.Focus();
        }
    }

    public void OkutmayiTemizle()
    {
        if (!IsDisposed)
        {
            okutmaKutusu.Text = string.Empty;
        }
    }

    public void OkutmayaOdaklan()
    {
        if (!IsDisposed && okutmaKutusu.Enabled && !_kartBekleniyor)
        {
            okutmaKutusu.Focus();
        }
    }

    public Guid? UrunSec(IReadOnlyList<UrunSecenegi> secenekler)
    {
        using var pencere = new UrunSecmePenceresi(_tema, secenekler);
        return pencere.ShowDialog(FindForm()) == DialogResult.OK ? pencere.SecilenUrunId : null;
    }

    public bool OnayIste(string metin, string onayMetni) => OnayPenceresi.Sor(FindForm(), metin, onayMetni);

    public YarimSatisKarari YarimSatisSor(IReadOnlyList<YarimKalanSatis> satislar) => YarimSatisUyarisi.Sor(FindForm(), satislar);

    public bool KisayolIsle(Keys tus)
    {
        switch (tus)
        {
            case Keys.F2 when !_kartBekleniyor:
                okutmaKutusu.Focus();
                okutmaKutusu.SelectAll();
                return true;
            case Keys.F3 when musteriSecDugmesi.Enabled:
                _sunucu?.MusteriSec();
                return true;
            case Keys.F8 when bekletDugmesi.Enabled:
                _sunucu?.Beklet();
                return true;
            case Keys.F9 when odemeDugmesi.Enabled:
                Ode();
                return true;
            case Keys.F12 when iptalDugmesi.Enabled:
                _sunucu?.SatisiIptalEt();
                return true;
            case Keys.Escape when _kartBekleniyor:
                _sunucu?.OdemedenVazgec();
                return true;
            default:
                return false;
        }
    }

    private void MusteriSecTiklandi(object? gonderen, EventArgs e) => _sunucu?.MusteriSec();

    private void MusteriKaldirTiklandi(object? gonderen, EventArgs e) => _sunucu?.MusteriyiKaldir();

    private void DemoDugmesiTiklandi(object? gonderen, EventArgs e) => _sunucu?.DemoKutuOkut();

    private bool _yerlesiyor;

    private int Ol(int piksel) => Olcu.Ol(this, piksel);

    protected override void OnLayout(LayoutEventArgs e)
    {
        Yerlestir();
        base.OnLayout(e);
    }

    private void Yerlestir()
    {
        if (_yerlesiyor || ClientSize.Width < Ol(300) || sagPanel is null)
        {
            return;
        }
        _yerlesiyor = true;
        try
        {
            altBaslikEtiketi.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
            altBaslikEtiketi.Appearance.Options.UseTextOptions = true;
            kisayolEtiketi.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
            var fisGen = Olcu.Genislik(fisEtiketi) + Ol(12);
            if (fisEtiketi.Width != fisGen)
            {
                fisEtiketi.Width = fisGen;
            }
            var baslikMetinGen = Math.Max(Ol(120), ClientSize.Width - baslikPaneli.Padding.Horizontal - fisGen);
            var baslikYuk = baslikPaneli.Padding.Vertical + baslikEtiketi.Height + Olcu.Yukseklik(altBaslikEtiketi, baslikMetinGen) + Ol(4);
            if (baslikPaneli.Height != baslikYuk)
            {
                baslikPaneli.Height = baslikYuk;
            }
            var sagGen = Math.Clamp(ClientSize.Width * 40 / 100, Ol(330), Ol(388));
            if (sagPanel.Width != sagGen)
            {
                sagPanel.Width = sagGen;
            }
            SagPaneliYerlestir();
            OkutmayiYerlestir(ClientSize.Width - sagGen);
            MusteriyiYerlestir(ClientSize.Width - sagGen);
            IpucunuSigdir();
            SutunlariSigdir();
            var kisayolGen = Math.Max(Ol(120), ClientSize.Width - sagGen - kisayolEtiketi.Padding.Horizontal - Ol(8));
            var kisayolYuk = Math.Max(Ol(36), Olcu.Yukseklik(kisayolEtiketi, kisayolGen) + Ol(12));
            if (kisayolEtiketi.Height != kisayolYuk)
            {
                kisayolEtiketi.Height = kisayolYuk;
            }
        }
        finally
        {
            _yerlesiyor = false;
        }
    }

    private static readonly string[] OkutmaIpuclari =
    [
        "Barkodu ya da karekodu okutun ya da ürün adını yazın",
        "Barkod, karekod ya da ürün adı",
        "Barkod ya da ürün adı"
    ];

    private void IpucunuSigdir()
    {
        var yazi = okutmaKutusu.Properties.Appearance.GetFont();
        var alan = okutmaKutusu.Width - Ol(24);
        var ipucu = OkutmaIpuclari.FirstOrDefault(m => Olcu.Genislik(m, yazi) <= alan) ?? OkutmaIpuclari[^1];
        if (okutmaKutusu.Properties.NullValuePrompt != ipucu)
        {
            okutmaKutusu.Properties.NullValuePrompt = ipucu;
        }
    }

    private void UrunAdiniSar()
    {
        var sarilanMetin = new DevExpress.XtraEditors.Repository.RepositoryItemMemoEdit { WordWrap = true };
        sepetTablosu.RepositoryItems.Add(sarilanMetin);
        sutunUrun.ColumnEdit = sarilanMetin;
        sepetGorunumu.OptionsView.RowAutoHeight = true;
    }

    private void SutunlariSigdir()
    {
        var baslikYazisi = sepetGorunumu.Appearance.HeaderPanel.GetFont();
        var hucreYazisi = sepetGorunumu.Appearance.Row.GetFont();
        foreach (var (sutun, ornek) in new[] { (sutunMiktar, "999"), (sutunBirimFiyat, ParaSutunlari.EnUzunTutar(sepetGorunumu, sutunBirimFiyat) is { Length: > 9 } fiyat ? fiyat : "₺9.999,99"), (sutunTutar, ParaSutunlari.EnUzunTutar(sepetGorunumu, sutunTutar) is { Length: > 10 } tutar ? tutar : "₺99.999,99") })
        {
            var enAz = Math.Max(Olcu.Genislik(sutun.GetCaption(), baslikYazisi), Olcu.Genislik(ornek, hucreYazisi)) + Ol(28);
            if (sutun.MinWidth != enAz)
            {
                sutun.MinWidth = enAz;
            }
        }
    }

    private void OkutmayiYerlestir(int genislik)
    {
        var kenar = Ol(24);
        var alan = Math.Max(Ol(200), genislik - kenar - Ol(8));
        var baslikYuk = Olcu.SatirYuksekligi(Olcu.Yazi(okutmaBasligi));
        okutmaBasligi.Location = new Point(kenar, Ol(4));
        var ust = Ol(4) + baslikYuk + Ol(6);
        var kutuYuk = Math.Max(Ol(40), okutmaKutusu.PreferredSize.Height);
        var demoGen = Olcu.DugmeGenisligi(demoDugmesi);
        var altta = alan - demoGen - Ol(8) < Ol(300);
        okutmaKutusu.SetBounds(kenar, ust, altta ? alan : alan - demoGen - Ol(8), kutuYuk);
        var yukseklik = ust + kutuYuk + Ol(10);
        if (altta)
        {
            demoDugmesi.SetBounds(kenar, yukseklik, demoGen, Olcu.DugmeYuksekligi(demoDugmesi));
            yukseklik = demoDugmesi.Bottom + Ol(10);
        }
        else
        {
            demoDugmesi.SetBounds(okutmaKutusu.Right + Ol(8), ust, demoGen, kutuYuk);
        }
        if (girisDuzeni.Height != yukseklik)
        {
            girisDuzeni.Height = yukseklik;
        }
    }

    private void MusteriyiYerlestir(int genislik)
    {
        var kenar = Ol(24);
        var sag = genislik - Ol(8);
        var yuk = Olcu.DugmeYuksekligi(musteriSecDugmesi);
        if (musteriKaldirDugmesi.Visible)
        {
            var gen = Olcu.DugmeGenisligi(musteriKaldirDugmesi);
            musteriKaldirDugmesi.SetBounds(sag - gen, 0, gen, yuk);
            sag -= gen + Ol(8);
        }
        var secGen = Olcu.DugmeGenisligi(musteriSecDugmesi);
        musteriSecDugmesi.SetBounds(sag - secGen, 0, secGen, yuk);
        var yaziGen = Math.Max(Ol(80), musteriSecDugmesi.Left - Ol(12) - kenar);
        var yaziYuk = Math.Max(yuk, Olcu.Yukseklik(musteriEtiketi, yaziGen));
        musteriEtiketi.SetBounds(kenar, 0, yaziGen, yaziYuk);
        var panelYuk = yaziYuk + Ol(10);
        if (musteriPaneli.Height != panelYuk)
        {
            musteriPaneli.Height = panelYuk;
        }
    }

    private void SagPaneliYerlestir()
    {
        var kenar = Ol(16);
        var tam = sagPanel.ClientSize.Width - 2 * kenar;
        var yarim = (tam - Ol(14)) / 2;
        var ikinci = kenar + yarim + Ol(14);
        var ucte = (tam - 2 * Ol(8)) / 3;
        nakitDugmesi.SetBounds(kenar, nakitDugmesi.Top, ucte, nakitDugmesi.Height);
        kartDugmesi.SetBounds(nakitDugmesi.Right + Ol(8), nakitDugmesi.Top, ucte, nakitDugmesi.Height);
        veresiyeDugmesi.SetBounds(kartDugmesi.Right + Ol(8), nakitDugmesi.Top, kenar + tam - kartDugmesi.Right - Ol(8), nakitDugmesi.Height);
        tutarKutusu.SetBounds(kenar, tutarKutusu.Top, yarim, tutarKutusu.Height);
        paraUstuEtiketi.Left = ikinci;
        paraUstuDegeri.SetBounds(ikinci, paraUstuDegeri.Top, tam - yarim - Ol(14), paraUstuDegeri.Height);
        odemeDugmesi.SetBounds(kenar, odemeDugmesi.Top, tam, odemeDugmesi.Height);
        var dugmeUst = odemeDugmesi.Bottom + Ol(12);
        var altAlta = Math.Max(Olcu.DugmeGenisligi(bekletDugmesi), Olcu.DugmeGenisligi(iptalDugmesi)) > tam - yarim - Ol(14);
        if (altAlta)
        {
            bekletDugmesi.SetBounds(kenar, dugmeUst, tam, bekletDugmesi.Height);
            iptalDugmesi.SetBounds(kenar, bekletDugmesi.Bottom + Ol(8), tam, iptalDugmesi.Height);
        }
        else
        {
            bekletDugmesi.SetBounds(kenar, dugmeUst, yarim, bekletDugmesi.Height);
            iptalDugmesi.SetBounds(ikinci, dugmeUst, tam - yarim - Ol(14), iptalDugmesi.Height);
        }
        bekleyenPanel.SetBounds(kenar, iptalDugmesi.Bottom + Ol(14), tam, bekleyenPanel.Height);
        foreach (var deger in new Control[] { toplamDegeri, kdvDegeri, odenenDegeri })
        {
            var gen = Math.Min(Ol(192), tam - Ol(140));
            deger.SetBounds(kenar + tam - gen, deger.Top, gen, deger.Height);
        }
        var kalanGen = Math.Min(Ol(252), tam - Ol(110));
        kalanDegeri.SetBounds(kenar + tam - kalanGen, kalanDegeri.Top, kalanGen, kalanDegeri.Height);
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (_sunucu is not null && !DesignMode)
        {
            _sunucu.Baslat(_acilacakSatis);
            okutmaKutusu.Focus();
        }
    }

    protected override bool ProcessCmdKey(ref Message mesaj, Keys tus) =>
        KisayolIsle(tus) || base.ProcessCmdKey(ref mesaj, tus);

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

    private void EylemleriAyarla()
    {
        var bos = _sepet.BosMu;
        var serbest = !_kartBekleniyor;
        okutmaKutusu.Enabled = serbest;
        sepetTablosu.Enabled = serbest;
        nakitDugmesi.Enabled = serbest;
        kartDugmesi.Enabled = serbest;
        veresiyeDugmesi.Enabled = serbest;
        demoDugmesi.Enabled = serbest;
        musteriSecDugmesi.Enabled = serbest && _musteri is not { Degistirilebilir: false };
        musteriKaldirDugmesi.Enabled = musteriSecDugmesi.Enabled;
        tutarKutusu.Enabled = serbest;
        odemeDugmesi.Enabled = serbest && !bos && _sepet.Kalan > 0;
        bekletDugmesi.Enabled = serbest && _sepet.SatisNo is not null;
        iptalDugmesi.Enabled = serbest && _sepet.SatisNo is not null;
        paraUstuEtiketi.Visible = nakitDugmesi.Checked;
        paraUstuDegeri.Visible = nakitDugmesi.Checked;
        tutarEtiketi.Text = nakitDugmesi.Checked ? "Alınan nakit" : kartDugmesi.Checked ? "Karttan çekilecek tutar" : "Veresiye yazılacak tutar";
        odemeDugmesi.Text = veresiyeDugmesi.Checked ? "Veresiye yaz" : "Ödemeyi al";
    }

    private void RenkleriUygula()
    {
        if (_tema is null)
        {
            return;
        }
        var palet = _tema.Etkin;
        AnaDugmeBicimi.Uygula(odemeDugmesi, palet);
        var secili = _tema.DurumRenginiGetir(DurumRengi.Uygun);
        foreach (var dugme in new[] { nakitDugmesi, kartDugmesi, veresiyeDugmesi })
        {
            dugme.AppearancePressed.BackColor = secili.Zemin;
            dugme.AppearancePressed.ForeColor = secili.Yazi;
            dugme.AppearancePressed.BorderColor = palet.AnaDugme;
            dugme.AppearancePressed.Options.UseBackColor = true;
            dugme.AppearancePressed.Options.UseForeColor = true;
            dugme.AppearancePressed.Options.UseBorderColor = true;
        }
        var uyari = _tema.DurumRenginiGetir(DurumRengi.Uyari);
        uyariPaneli.Appearance.BackColor = uyari.Zemin;
        uyariPaneli.Appearance.Options.UseBackColor = true;
        uyariEtiketi.Appearance.ForeColor = uyari.Yazi;
        uyariEtiketi.Appearance.Options.UseForeColor = true;
        if (_mesajRengi is { } renk)
        {
            var cift = _tema.DurumRenginiGetir(renk);
            mesajEtiketi.Appearance.BackColor = cift.Zemin;
            mesajEtiketi.Appearance.ForeColor = cift.Yazi;
            mesajEtiketi.Appearance.Options.UseBackColor = true;
            mesajEtiketi.Appearance.Options.UseForeColor = true;
        }
        altBaslikEtiketi.Appearance.ForeColor = palet.IkincilMetin;
        altBaslikEtiketi.Appearance.Options.UseForeColor = true;
        kisayolEtiketi.Appearance.ForeColor = palet.IkincilMetin;
        kisayolEtiketi.Appearance.Options.UseForeColor = true;
    }

    private void TemaDegisti(object? gonderen, EventArgs e)
    {
        RenkleriUygula();
        sepetGorunumu.RefreshData();
    }

    private decimal? TutarOku()
    {
        try
        {
            return tutarKutusu.EditValue is null or DBNull or "" ? null : Convert.ToDecimal(tutarKutusu.EditValue, System.Globalization.CultureInfo.GetCultureInfo("tr-TR"));
        }
        catch (FormatException)
        {
            return null;
        }
    }

    private void Ode()
    {
        sepetGorunumu.CloseEditor();
        _sunucu?.OdemeAl(kartDugmesi.Checked ? OdemeTipi.Kart : veresiyeDugmesi.Checked ? OdemeTipi.Veresiye : OdemeTipi.Nakit, TutarOku());
    }

    private void OdemeDugmesiTiklandi(object? gonderen, EventArgs e) => Ode();

    private void BekletDugmesiTiklandi(object? gonderen, EventArgs e) => _sunucu?.Beklet();

    private void IptalDugmesiTiklandi(object? gonderen, EventArgs e) => _sunucu?.SatisiIptalEt();

    private void VazgecDugmesiTiklandi(object? gonderen, EventArgs e) => _sunucu?.OdemedenVazgec();

    private void SepetiAcTiklandi(object? gonderen, EventArgs e)
    {
        if (acikSatislarKutusu.SelectedItem is AcikSatisSecenegi secenek)
        {
            _sunucu?.SatisAc(secenek.Satis.SatisId);
        }
    }

    private void OdemeTipiDegisti(object? gonderen, EventArgs e)
    {
        EylemleriAyarla();
        _sunucu?.TutarDegisti(TutarOku());
    }

    private void TutarDegisti(object? gonderen, EventArgs e) => _sunucu?.TutarDegisti(TutarOku());

    private void TutarTusuBasildi(object? gonderen, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter && odemeDugmesi.Enabled)
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
            Ode();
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
        _sunucu?.Okut(okutmaKutusu.Text);
    }

    private void MiktarDegisti(object? gonderen, CellValueChangedEventArgs e)
    {
        if (!_programatik && e.Column == sutunMiktar && sepetGorunumu.GetRow(e.RowHandle) is SepetSatiri satir)
        {
            _sunucu?.MiktarDegistir(satir.KalemId, satir.Miktar);
        }
    }

    private void DuzenleyiciAciliyor(object? gonderen, System.ComponentModel.CancelEventArgs e)
    {
        if (sepetGorunumu.GetFocusedRow() is SepetSatiri { KarekodluMu: true })
        {
            e.Cancel = true;
        }
    }

    private void SepetTusuBasildi(object? gonderen, KeyEventArgs e)
    {
        if (sepetGorunumu.IsEditing || sepetGorunumu.GetFocusedRow() is not SepetSatiri satir)
        {
            return;
        }
        switch (e.KeyCode)
        {
            case Keys.Delete:
                _sunucu?.KalemCikar(satir.KalemId);
                break;
            case Keys.Add or Keys.Oemplus when !satir.KarekodluMu:
                _sunucu?.MiktarDegistir(satir.KalemId, satir.Miktar + 1);
                break;
            case Keys.Subtract or Keys.OemMinus when !satir.KarekodluMu && satir.Miktar > 1:
                _sunucu?.MiktarDegistir(satir.KalemId, satir.Miktar - 1);
                break;
            default:
                return;
        }
        e.Handled = true;
    }
}
