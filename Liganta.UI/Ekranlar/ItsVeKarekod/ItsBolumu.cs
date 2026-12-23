using System.Globalization;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using Liganta.Core.Gunluk;
using Liganta.Core.Isler;
using Liganta.Core.Its;
using Liganta.Core.Kalicilik;
using Liganta.Core.Kimlik;
using Liganta.Core.Stok.Hatalar;
using Liganta.Core.Zaman;
using Liganta.UI.Ekranlar.SutTakibi;
using Liganta.UI.Ortak;
using Liganta.UI.Tema;
using Liganta.UI.Uygulama;

namespace Liganta.UI.Ekranlar.ItsVeKarekod;

public abstract class ItsBolumu<TSatir> : UserControl, IEnAzYukseklikBildiren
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
    private readonly SimpleButton[] _dugmeler;
    private readonly string _islemAlani;
    private Font? _baglantiYazisi;
    private bool _mesgul;
    private bool _yerlesiyor;

    protected ItsBolumu(TemaYoneticisi tema, SemaphoreSlim kilit, IsTakipcisi isler, string islemAlani, IEnumerable<TabloSutunu> sutunlar, params SimpleButton[] dugmeler)
    {
        ArgumentNullException.ThrowIfNull(tema);
        ArgumentNullException.ThrowIfNull(kilit);
        ArgumentNullException.ThrowIfNull(isler);
        ArgumentNullException.ThrowIfNull(dugmeler);
        _tema = tema;
        _kilit = kilit;
        _isler = isler;
        _islemAlani = islemAlani;
        _dugmeler = dugmeler;
        Size = new Size(1000, 560);
        _tablo.MainView = _gorunum;
        _tablo.ViewCollection.Add(_gorunum);
        _gorunum.GridControl = _tablo;
        TabloSutunlari.Kur(_gorunum, sutunlar);
        _gorunum.RowCellClick += HucreTiklandi;
        _gorunum.RowCellStyle += HucreBicimi;
        _tablo.DataSource = new List<TSatir>();
        _mesaj.Visible = false;
        _bos.Visible = false;
        Controls.AddRange([_aciklama, _mesaj, _bos, _tablo, .. dugmeler]);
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

    protected abstract void IslemTiklandi(TSatir satir);

    protected static string ZamanMetni(DateTime zaman) => TurkiyeSaati.Yerel(zaman).ToString("d MMM yyyy HH:mm", Turkce);

    protected static string SktMetni(DateOnly tarih) => tarih.ToString("MM.yyyy", Turkce);

    protected void SatirlariGoster(IReadOnlyList<TSatir> satirlar, string bosMetni)
    {
        _tablo.DataSource = satirlar.ToList();
        _bos.Text = bosMetni;
        _bos.Visible = satirlar.Count == 0;
        _tablo.Visible = satirlar.Count > 0;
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
            Calistir(YukleAsync, "its-yukle");
        }
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (_yerlesiyor || _dugmeler is null)
        {
            return;
        }
        _yerlesiyor = true;
        try
        {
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
        foreach (var dugme in _dugmeler.Where(d => d.Tag is not false))
        {
            var g = Olcu.DugmeGenisligi(dugme);
            dugmeYuk = Olcu.DugmeYuksekligi(dugme);
            if (x > 0 && x + g > genislik)
            {
                x = 0;
                y += dugmeYuk + Olcu.Ol(this, 8);
            }
            if (uygula)
            {
                dugme.SetBounds(x, y, g, dugmeYuk);
            }
            x += g + Olcu.Ol(this, 8);
        }
        y += dugmeYuk + Olcu.Ol(this, 12);
        if (_mesaj.Visible)
        {
            y = MetinKoy(_mesaj, uygula, y, genislik) + Olcu.Ol(this, 10);
        }
        if (_bos.Visible)
        {
            return MetinKoy(_bos, uygula, y, genislik);
        }
        var tabloYuk = Math.Max(Olcu.Ol(this, TabloEnAz), yukseklik - y);
        if (uygula)
        {
            _tablo.SetBounds(0, y, Math.Max(1, genislik), tabloYuk);
        }
        return y + tabloYuk;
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
        foreach (var dugme in _dugmeler)
        {
            dugme.Enabled = !mesgul;
        }
    }

    private void HatayiGoster(Exception hata)
    {
        var bilinen = hata is ItsHatasi or StokHatasi or YetkisizIslemHatasi or OturumGecersizHatasi or KayitCakismasiHatasi or ArgumentException;
        if (!bilinen)
        {
            HataYoneticisi.Gunluge("İTS ve karekod", hata);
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
