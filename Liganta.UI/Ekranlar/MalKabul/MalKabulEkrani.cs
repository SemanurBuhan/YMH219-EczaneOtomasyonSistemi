using Liganta.Core.Isler;
using System.ComponentModel;
using DevExpress.XtraGrid.Views.Grid;
using Liganta.Core.MalKabul;
using Liganta.UI.Menu;
using Liganta.UI.Tema;
using Liganta.UI.Ortak;

namespace Liganta.UI.Ekranlar.MalKabul;

public partial class MalKabulEkrani : UserControl, IMalKabulGorunumu, IEkranKisayollari
{
    private const char GrupAyiriciTusu = '\u001D';

    private readonly TemaYoneticisi? _tema;
    private readonly BindingList<MalKabulSatirKaydi> _satirlar = [];
    private MalKabulSunucusu? _sunucu;
    private IsTakipcisi? _isler;
    private MalKabulOzeti _sonOzet = MalKabulOzeti.Bos;
    private bool _girisKapali;
    private bool _yerlesiyor;
    private bool? _darSutunlar;

    public MalKabulEkrani()
        : this(null)
    {
    }

    public MalKabulEkrani(TemaYoneticisi? tema)
    {
        _tema = tema;
        InitializeComponent();
        BaslikPaneliYerlesimi.Bagla(baslikPaneli);
        kayitTablosu.DataSource = _satirlar;
        if (_tema is not null)
        {
            _tema.TemaDegisti += TemaDegisti;
            RenkleriUygula();
        }
    }

    public void SekmeIciGorunumunuAyarla() => baslikPaneli.Visible = false;

    public void SunucuBagla(MalKabulSunucusu sunucu, IsTakipcisi isler)
    {
        ArgumentNullException.ThrowIfNull(sunucu);
        ArgumentNullException.ThrowIfNull(isler);
        _sunucu = sunucu;
        _isler = isler;
        isler.KapanisIsiEkle(async () => await sunucu.DisposeAsync());
    }

    public void SatirEkle(MalKabulSatirKaydi satir)
    {
        if (IsDisposed)
        {
            return;
        }
        _satirlar.Add(satir);
        kayitGorunumu.MoveFirst();
    }

    public void SatirGuncelle(MalKabulSatirKaydi satir)
    {
        if (IsDisposed)
        {
            return;
        }
        var sira = _satirlar.ToList().FindIndex(s => s.SiraNo == satir.SiraNo);
        if (sira < 0)
        {
            _satirlar.Add(satir);
            return;
        }
        _satirlar[sira] = satir;
    }

    public void SatirlariGoster(IReadOnlyList<MalKabulSatirKaydi> satirlar)
    {
        if (IsDisposed)
        {
            return;
        }
        _satirlar.RaiseListChangedEvents = false;
        try
        {
            _satirlar.Clear();
            foreach (var satir in satirlar)
            {
                _satirlar.Add(satir);
            }
        }
        finally
        {
            _satirlar.RaiseListChangedEvents = true;
            _satirlar.ResetBindings();
        }
        kayitGorunumu.MoveFirst();
    }

    public void OzetGoster(MalKabulOzeti ozet)
    {
        if (IsDisposed)
        {
            return;
        }
        _sonOzet = ozet;
        okutulanEtiketi.Text = $"Okutulan  {ozet.OkutulanSayisi}";
        kabulEtiketi.Text = $"Kabul edildi  {ozet.KabulSayisi}";
        hataEtiketi.Text = $"Hata  {ozet.HataSayisi}";
        bekleyenEtiketi.Text = $"Bekleyen  {ozet.BekleyenSayisi}";
    }

    public void HataGoster(string mesaj) => MesajGoster(mesaj, DurumRengi.Risk);

    public void BilgiGoster(string mesaj) => MesajGoster(mesaj, DurumRengi.Bilgi);

    public void MesajiTemizle()
    {
        if (!IsDisposed)
        {
            mesajEtiketi.Text = string.Empty;
            mesajEtiketi.Visible = false;
            mesajEtiketi.Appearance.BackColor = Color.Transparent;
        }
    }

    public void BitirMesgulGoster(bool mesgul)
    {
        if (IsDisposed)
        {
            return;
        }
        bitirDugmesi.Enabled = !mesgul && !_girisKapali;
        bitirDugmesi.Text = mesgul ? "Bekleyenler işleniyor..." : "Mal kabulü bitir";
    }

    public void OkutmayiTemizle()
    {
        if (!IsDisposed)
        {
            okutmaKutusu.Text = string.Empty;
        }
    }

    public void OkutmayaYaz(string karekod, decimal alisFiyati)
    {
        if (!IsDisposed)
        {
            okutmaKutusu.Text = karekod;
            alisFiyatiKutusu.Value = alisFiyati;
        }
    }

    public void OkutmayaOdaklan()
    {
        if (!IsDisposed && !_girisKapali)
        {
            okutmaKutusu.Focus();
        }
    }

    public void AlisFiyatinaOdaklan()
    {
        if (!IsDisposed)
        {
            alisFiyatiKutusu.Focus();
            alisFiyatiKutusu.SelectAll();
        }
    }

    public void GirisiKapat(string mesaj)
    {
        if (IsDisposed)
        {
            return;
        }
        _girisKapali = true;
        okutmaKutusu.Enabled = false;
        alisFiyatiKutusu.Enabled = false;
        demoDugmesi.Enabled = false;
        bitirDugmesi.Enabled = false;
        MesajGoster(mesaj, DurumRengi.Risk);
    }

    public bool KisayolIsle(Keys tus)
    {
        if (tus == Keys.F6 && bitirDugmesi.Enabled)
        {
            BitirDugmesiTiklandi(this, EventArgs.Empty);
            return true;
        }
        return false;
    }

    private int Ol(int piksel) => Olcu.Ol(this, piksel);

    protected override void OnLayout(LayoutEventArgs e)
    {
        if (!_yerlesiyor && kayitGorunumu is not null && ClientSize.Width >= Ol(240))
        {
            _yerlesiyor = true;
            try
            {
                SayaclariYerlestir();
                OkutmayiYerlestir();
                SutunlariAyarla();
                if (mesajEtiketi.Visible)
                {
                    mesajEtiketi.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
                    BoyutVer(mesajEtiketi, Olcu.Yukseklik(mesajEtiketi, ClientSize.Width - mesajEtiketi.Padding.Horizontal) + Ol(16));
                }
            }
            finally
            {
                _yerlesiyor = false;
            }
        }
        base.OnLayout(e);
    }

    private static void BoyutVer(Control kontrol, int yukseklik)
    {
        if (kontrol.Height != yukseklik)
        {
            kontrol.Height = yukseklik;
        }
    }

    private void SayaclariYerlestir()
    {
        var kenar = Ol(24);
        var bosluk = Ol(12);
        DevExpress.XtraEditors.LabelControl[] sayaclar = [okutulanEtiketi, kabulEtiketi, hataEtiketi, bekleyenEtiketi];
        var alan = ClientSize.Width - 2 * kenar;
        var enGenis = sayaclar.Max(s => Olcu.Genislik(s)) + Ol(24);
        var sutun = alan >= 4 * enGenis + 3 * bosluk ? 4 : 2;
        var gen = Math.Min(Ol(220), (alan - (sutun - 1) * bosluk) / sutun);
        var yuk = Ol(sutun == 4 ? 44 : 36);
        for (var i = 0; i < sayaclar.Length; i++)
        {
            sayaclar[i].SetBounds(kenar + i % sutun * (gen + bosluk), Ol(8) + i / sutun * (yuk + Ol(8)), gen, yuk);
        }
        BoyutVer(ozetPaneli, sayaclar[^1].Bottom + Ol(8));
    }

    private void OkutmayiYerlestir()
    {
        var kenar = Ol(24);
        var bosluk = Ol(8);
        var alan = ClientSize.Width - 2 * kenar;
        var baslikYuk = Olcu.SatirYuksekligi(Olcu.Yazi(okutmaBasligi));
        var kutuYuk = Math.Max(Ol(40), okutmaKutusu.PreferredSize.Height);
        var ust = Ol(4) + baslikYuk + Ol(6);
        var alisGen = Ol(140);
        var demoGen = Olcu.DugmeGenisligi(demoDugmesi);
        var bitirGen = Olcu.DugmeGenisligi(bitirDugmesi);
        var dugmeler = demoGen + bitirGen + 2 * bosluk;
        var altta = alan - alisGen - bosluk - dugmeler < Ol(320);
        var kutuGen = alan - alisGen - bosluk - (altta ? 0 : dugmeler);
        okutmaBasligi.Text = Olcu.Genislik("Karekod okutma alanı (imleç her zaman burada)", Olcu.Yazi(okutmaBasligi)) <= kutuGen
            ? "Karekod okutma alanı (imleç her zaman burada)"
            : "Karekod okutma alanı";
        okutmaBasligi.Location = new Point(kenar, Ol(4));
        okutmaKutusu.SetBounds(kenar, ust, kutuGen, kutuYuk);
        alisBasligi.Location = new Point(okutmaKutusu.Right + bosluk, Ol(4));
        alisFiyatiKutusu.SetBounds(okutmaKutusu.Right + bosluk, ust, alisGen, kutuYuk);
        var dugmeX = altta ? kenar : alisFiyatiKutusu.Right + bosluk;
        var dugmeY = altta ? ust + kutuYuk + bosluk : ust;
        demoDugmesi.SetBounds(dugmeX, dugmeY, demoGen, kutuYuk);
        bitirDugmesi.SetBounds(demoDugmesi.Right + bosluk, dugmeY, bitirGen, kutuYuk);
        BoyutVer(okutmaDuzeni, bitirDugmesi.Bottom + Ol(12));
    }

    private void SutunlariAyarla()
    {
        var dar = ClientSize.Width < Ol(1000);
        if (_darSutunlar != dar)
        {
            _darSutunlar = dar;
            DevExpress.XtraGrid.Columns.GridColumn[] genisSira = [sutunSira, sutunDurum, sutunUrun, sutunGtin, sutunSeriNo, sutunPartiNo, sutunSonKullanma, sutunAlisFiyati, sutunAciklama];
            DevExpress.XtraGrid.Columns.GridColumn[] darSira = [sutunDurum, sutunUrun, sutunSeriNo, sutunAlisFiyati, sutunAciklama];
            kayitGorunumu.BeginUpdate();
            foreach (var sutun in genisSira)
            {
                sutun.Visible = false;
            }
            var gorunenler = dar ? darSira : genisSira;
            for (var i = 0; i < gorunenler.Length; i++)
            {
                gorunenler[i].VisibleIndex = i;
            }
            sutunUrun.MinWidth = Ol(170);
            sutunUrun.Width = Ol(320);
            sutunAciklama.MinWidth = Ol(120);
            sutunAciklama.Width = Ol(240);
            kayitGorunumu.EndUpdate();
        }
        var baslikYazisi = kayitGorunumu.Appearance.HeaderPanel.GetFont();
        var hucreYazisi = kayitGorunumu.Appearance.Row.GetFont();
        foreach (var (sutun, ornek) in new[]
        {
            (sutunSira, "Sıra 999"),
            (sutunDurum, "Kabul edildi"),
            (sutunGtin, "08699504010015"),
            (sutunSeriNo, dar ? "WWWWWWWW" : "WWWWWWWWWWWW"),
            (sutunPartiNo, "WWWWWWW"),
            (sutunSonKullanma, "31.12.2028"),
            (sutunAlisFiyati, ParaSutunlari.UzunFiyatOrnegi)
        })
        {
            var enAz = Math.Max(Olcu.Genislik(sutun.GetCaption(), baslikYazisi), Olcu.Genislik(ornek, hucreYazisi)) + Ol(24);
            if (sutun.MinWidth != enAz)
            {
                sutun.MinWidth = enAz;
                sutun.Width = enAz;
            }
        }
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (_sunucu is null || DesignMode)
        {
            return;
        }
        alisFiyatiKutusu.Value = MalKabulSunucusu.SonAlisFiyati;
        if (_sunucu.Baslat())
        {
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

    private void MesajGoster(string mesaj, DurumRengi renk)
    {
        if (IsDisposed)
        {
            return;
        }
        mesajEtiketi.Text = mesaj;
        mesajEtiketi.Visible = true;
        PerformLayout();
        if (_tema is not null)
        {
            var cift = _tema.DurumRenginiGetir(renk);
            mesajEtiketi.Appearance.BackColor = cift.Zemin;
            mesajEtiketi.Appearance.ForeColor = cift.Yazi;
        }
    }

    private void RenkleriUygula()
    {
        if (_tema is null)
        {
            return;
        }
        AnaDugmeBicimi.Uygula(bitirDugmesi, _tema.Etkin);
        KartRenkle(okutulanEtiketi, DurumRengi.Bilgi);
        KartRenkle(kabulEtiketi, DurumRengi.Uygun);
        KartRenkle(hataEtiketi, DurumRengi.Risk);
        KartRenkle(bekleyenEtiketi, DurumRengi.Uyari);
        mesajEtiketi.Appearance.Options.UseBackColor = true;
        mesajEtiketi.Appearance.Options.UseForeColor = true;
    }

    private void KartRenkle(DevExpress.XtraEditors.LabelControl kart, DurumRengi renk)
    {
        var cift = _tema!.DurumRenginiGetir(renk);
        kart.Appearance.BackColor = cift.Zemin;
        kart.Appearance.ForeColor = cift.Yazi;
        kart.Appearance.Options.UseBackColor = true;
        kart.Appearance.Options.UseForeColor = true;
    }

    private void TemaDegisti(object? gonderen, EventArgs e)
    {
        RenkleriUygula();
        kayitGorunumu.RefreshData();
    }

    private void OkutmaTusuBasildi(object? gonderen, KeyEventArgs e)
    {
        if (e.KeyCode != Keys.Enter)
        {
            return;
        }
        e.Handled = true;
        e.SuppressKeyPress = true;
        alisFiyatiKutusu.DoValidate();
        _sunucu?.Okut(okutmaKutusu.Text, alisFiyatiKutusu.Value);
    }

    private void OkutmaKarakteriYazildi(object? gonderen, KeyPressEventArgs e)
    {
        if (e.KeyChar != GrupAyiriciTusu)
        {
            return;
        }
        e.Handled = true;
        okutmaKutusu.SelectedText = MalKabulSunucusu.GorunurAyirici;
    }

    private void DemoDugmesiTiklandi(object? gonderen, EventArgs e)
    {
        if (_sunucu is { } sunucu)
        {
            _isler?.Baslat(sunucu.DemoKutuOkutAsync, "demo-kutu");
        }
    }

    private void BitirDugmesiTiklandi(object? gonderen, EventArgs e)
    {
        if (_sunucu is { } sunucu)
        {
            _isler?.Baslat(_ => sunucu.BitirAsync(), "bitir");
        }
    }

    private void TabloOdagaGirdi(object? gonderen, EventArgs e) => BeginInvoke(OkutmayaOdaklan);

    private void SatirBoyaniyor(object? gonderen, RowStyleEventArgs e)
    {
        if (_tema is null || e.RowHandle < 0 || kayitGorunumu.GetRow(e.RowHandle) is not MalKabulSatirKaydi satir)
        {
            return;
        }
        var renk = satir.Durum switch
        {
            MalKabulSatiriDurumu.KabulEdildi => DurumRengi.Uygun,
            MalKabulSatiriDurumu.Hata => DurumRengi.Risk,
            _ => DurumRengi.Bilgi
        };
        var cift = _tema.DurumRenginiGetir(renk);
        e.Appearance.BackColor = cift.Zemin;
        e.Appearance.ForeColor = cift.Yazi;
        e.Appearance.Options.UseBackColor = true;
        e.Appearance.Options.UseForeColor = true;
    }
}
