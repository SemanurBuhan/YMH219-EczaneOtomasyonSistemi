using System.Globalization;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using Liganta.Core.Gunluk;
using Liganta.Core.Isler;
using Liganta.Core.Zaman;
using Liganta.UI.Ekranlar.SutTakibi;
using Liganta.UI.Tema;
using Liganta.UI.Uygulama;

namespace Liganta.UI.Ortak;

public abstract class TabloBolumu<TSatir> : UserControl, IEnAzYukseklikBildiren
    where TSatir : class
{
    private const int TabloEnAz = 260;

    private readonly TemaYoneticisi _tema;
    private readonly SemaphoreSlim _kilit;
    private readonly IsTakipcisi _isler;
    private readonly LabelControl _aciklama = Etiket();
    private readonly LabelControl _mesaj = Etiket();
    private readonly LabelControl _bos = Etiket();
    private readonly GridControl _tablo = new();
    private readonly GridView _gorunum = new();
    private readonly SimpleButton _olcuDugmesi = new();
    private readonly Control[] _araclar;
    private readonly string _ad;
    private readonly string _islemAlani;
    private DisaAktarmaCubugu? _aktarma;
    private Font? _baglantiYazisi;
    private bool _mesgul;
    private bool _bosMu;
    private bool _yerlesiyor;

    protected TabloBolumu(TemaYoneticisi tema, SemaphoreSlim kilit, IsTakipcisi isler, string ad, string islemAlani, IEnumerable<TabloSutunu> sutunlar, params Control[] araclar)
    {
        ArgumentNullException.ThrowIfNull(tema);
        ArgumentNullException.ThrowIfNull(kilit);
        ArgumentNullException.ThrowIfNull(isler);
        ArgumentNullException.ThrowIfNull(araclar);
        ArgumentException.ThrowIfNullOrWhiteSpace(ad);
        _tema = tema;
        _kilit = kilit;
        _isler = isler;
        _ad = ad;
        _islemAlani = islemAlani;
        _araclar = araclar;
        Size = new Size(1000, 560);
        _tablo.MainView = _gorunum;
        _tablo.ViewCollection.Add(_gorunum);
        _gorunum.GridControl = _tablo;
        TabloSutunlari.Kur(_gorunum, sutunlar);
        _gorunum.RowCellClick += HucreTiklandi;
        _gorunum.RowCellStyle += HucreBicimi;
        _tablo.DataSource = new List<TSatir>();
        _mesaj.Visible = false;
        _bosMu = true;
        _bos.Text = "Yükleniyor…";
        _tablo.Visible = false;
        Controls.AddRange([_aciklama, _mesaj, _bos, _tablo, .. araclar]);
        _tema.TemaDegisti += TemaDegisti;
        RenkleriUygula();
    }

    protected static CultureInfo Turkce { get; } = CultureInfo.GetCultureInfo("tr-TR");

    protected string Aciklama
    {
        get => _aciklama.Text;
        set => _aciklama.Text = value;
    }

    public int EnAzYukseklik(int genislik) => Yerlestir(genislik, 0, false);

    protected abstract Task YukleAsync();

    protected virtual void IslemTiklandi(TSatir satir)
    {
    }

    protected GridView Gorunum => _gorunum;

    public void AktarmayiAc()
    {
        if (_aktarma is null)
        {
            _aktarma = new DisaAktarmaCubugu { Tablo = _tablo, EkranAdi = _ad, Dock = DockStyle.None, Padding = new Padding(0, Olcu.Ol(this, 10), 0, 0), Visible = !_bosMu };
            Controls.Add(_aktarma);
            PerformLayout();
        }
    }

    protected static string ZamanMetni(DateTime zaman) => TurkiyeSaati.Yerel(zaman).ToString("d MMM yyyy HH:mm", Turkce);

    protected static string SktMetni(DateOnly tarih) => tarih.ToString("MM.yyyy", Turkce);

    protected void SatirlariGoster(IReadOnlyList<TSatir> satirlar, string bosMetni)
    {
        _tablo.DataSource = satirlar.ToList();
        _bos.Text = bosMetni;
        _bosMu = satirlar.Count == 0;
        _bos.Visible = _bosMu;
        _tablo.Visible = !_bosMu;
        TabloSutunlari.BolunmeyenGenislikleriAyarla(_gorunum);
        PerformLayout();
    }

    protected void MesajGoster(string metin, DurumRengi renk)
    {
        if (IsDisposed)
        {
            return;
        }
        _mesaj.Text = metin;
        _mesaj.Tag = renk;
        _mesaj.Visible = metin.Length > 0;
        RenkleriUygula();
        PerformLayout();
        Parent?.PerformLayout();
    }

    protected async Task<T> KilitliAsync<T>(Func<Task<T>> islem)
    {
        await _kilit.WaitAsync(_isler.Iptal);
        try
        {
            return await islem();
        }
        finally
        {
            _kilit.Release();
        }
    }

    protected CancellationToken Iptal => _isler.Iptal;

    protected void Calistir(Func<Task> islem, string ad) => _isler.Baslat(async iptal =>
    {
        if (_mesgul)
        {
            return;
        }
        MesgulAyarla(true);
        try
        {
            await islem();
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception hata) when (!iptal.IsCancellationRequested)
        {
            HatayiGoster(hata);
        }
        finally
        {
            if (!IsDisposed)
            {
                MesgulAyarla(false);
            }
        }
    }, ad);

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (!DesignMode)
        {
            Calistir(YukleAsync, "yukle");
        }
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (_yerlesiyor || _araclar is null)
        {
            return;
        }
        _yerlesiyor = true;
        try
        {
            if (_aktarma is not null)
            {
                _aktarma.Visible = !_bosMu && _aktarma.Yetkili;
            }
            Yerlestir(ClientSize.Width, ClientSize.Height, true);
        }
        finally
        {
            _yerlesiyor = false;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _tema.TemaDegisti -= TemaDegisti;
            _baglantiYazisi?.Dispose();
            _olcuDugmesi.Dispose();
        }
        base.Dispose(disposing);
    }

    private static LabelControl Etiket()
    {
        var etiket = new LabelControl { AutoSizeMode = LabelAutoSizeMode.None };
        etiket.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        etiket.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Top;
        return etiket;
    }

    private int Yerlestir(int genislik, int yukseklik, bool uygula)
    {
        var y = MetinKoy(_aciklama, uygula, 0, genislik) + Olcu.Ol(this, 10);
        var x = 0;
        var dugmeYuk = 0;
        foreach (var arac in _araclar)
        {
            var g = Math.Min(genislik, arac is SimpleButton dugme ? Olcu.DugmeGenisligi(dugme) : Math.Max(Olcu.Ol(this, arac.MinimumSize.Width), Olcu.Genislik(arac)));
            dugmeYuk = Olcu.DugmeYuksekligi(arac as SimpleButton ?? _olcuDugmesi);
            if (x > 0 && x + g > genislik)
            {
                x = 0;
                y += dugmeYuk + Olcu.Ol(this, 8);
            }
            if (uygula)
            {
                var h = arac is SimpleButton ? dugmeYuk : Math.Min(dugmeYuk, Math.Max(arac.PreferredSize.Height, Olcu.SatirYuksekligi(Olcu.Yazi(arac))));
                arac.SetBounds(x, y + (dugmeYuk - h) / 2, g, h);
            }
            x += g + Olcu.Ol(this, 8);
        }
        y += dugmeYuk > 0 ? dugmeYuk + Olcu.Ol(this, 12) : 0;
        if (_mesaj.Visible)
        {
            y = MetinKoy(_mesaj, uygula, y, genislik) + Olcu.Ol(this, 10);
        }
        if (_bosMu)
        {
            return MetinKoy(_bos, uygula, y, genislik);
        }
        var aktarmaYuk = _aktarma is null ? 0 : Olcu.DugmeYuksekligi(_olcuDugmesi) + Olcu.Ol(this, 12);
        var tabloYuk = Math.Max(Olcu.Ol(this, TabloEnAz), yukseklik - y - aktarmaYuk);
        if (uygula)
        {
            _tablo.SetBounds(0, y, Math.Max(1, genislik), tabloYuk);
            _aktarma?.SetBounds(0, y + tabloYuk, Math.Max(1, genislik), aktarmaYuk);
        }
        return y + tabloYuk + aktarmaYuk;
    }

    private static int MetinKoy(LabelControl etiket, bool uygula, int y, int genislik)
    {
        var yukseklik = Olcu.Yukseklik(etiket, genislik);
        if (uygula)
        {
            etiket.SetBounds(0, y, Math.Max(1, genislik), yukseklik);
        }
        return y + yukseklik;
    }

    private void MesgulAyarla(bool mesgul)
    {
        _mesgul = mesgul;
        foreach (var arac in _araclar)
        {
            arac.Enabled = !mesgul;
        }
    }

    private void HatayiGoster(Exception hata)
    {
        var bilinen = BilinenHatalar.KullaniciyaAitMi(hata);
        if (!bilinen)
        {
            HataYoneticisi.Gunluge(_ad, hata);
        }
        MesajGoster(bilinen ? hata.Message : KullaniciHataMesaji.Olustur(hata, HataYoneticisi.GunlukKlasoru), DurumRengi.Risk);
    }

    private void HucreTiklandi(object? gonderen, RowCellClickEventArgs e)
    {
        if (!_mesgul && e.Column.FieldName == _islemAlani && e.CellValue is string { Length: > 0 } && _gorunum.GetRow(e.RowHandle) is TSatir satir)
        {
            IslemTiklandi(satir);
        }
    }

    private void HucreBicimi(object? gonderen, RowCellStyleEventArgs e)
    {
        if (e.Column.FieldName != _islemAlani)
        {
            return;
        }
        e.Appearance.ForeColor = _tema.Etkin.Durum(DurumRengi.Bilgi).Yazi;
        if (_baglantiYazisi is null || !_baglantiYazisi.FontFamily.Equals(e.Appearance.Font.FontFamily) || _baglantiYazisi.Size != e.Appearance.Font.Size)
        {
            _baglantiYazisi?.Dispose();
            _baglantiYazisi = new Font(e.Appearance.Font, FontStyle.Underline);
        }
        e.Appearance.Font = _baglantiYazisi;
    }

    private void TemaDegisti(object? gonderen, EventArgs e) => RenkleriUygula();

    private void RenkleriUygula()
    {
        foreach (var etiket in new[] { _aciklama, _bos })
        {
            etiket.Appearance.ForeColor = _tema.Etkin.IkincilMetin;
            etiket.Appearance.Options.UseForeColor = true;
        }
        if (_mesaj.Tag is DurumRengi durum)
        {
            _mesaj.Appearance.ForeColor = _tema.DurumRenginiGetir(durum).Yazi;
            _mesaj.Appearance.Options.UseForeColor = true;
        }
    }
}
