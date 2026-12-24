using System.ComponentModel;
using System.Globalization;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using Liganta.Core.Arayuzler;
using Liganta.Core.Isler;
using Liganta.Core.StokDosyasi;
using Liganta.Data.Demo;
using Liganta.UI.Ekranlar.SutTakibi;
using Liganta.UI.Ortak;
using Liganta.UI.Tema;

namespace Liganta.UI.Ekranlar.StokDosyasi;

public sealed class StokDosyasiFormu : IslemliPencere
{
    private const string KayitSuzgeci = "Excel dosyası (*.xlsx)|*.xlsx|CSV dosyası (*.csv)|*.csv";

    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    private readonly IStokDosyasiServisi _servis;
    private readonly PanelControl _dosyaPaneli = new() { BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
    private readonly SimpleButton _sec = new() { Text = "Dosya seç" };
    private readonly SimpleButton _sablon = new() { Text = "Boş şablon indir" };
    private readonly SimpleButton _ornek = new() { Text = "Örnek dosya indir" };
    private readonly LabelControl _ozet;
    private readonly GridControl _tablo = new() { Visible = false };
    private readonly GridView _gorunum = new();
    private readonly DisaAktarmaCubugu _aktarma;
    private readonly SimpleButton _yukle;
    private StokDosyasiOnizleme? _onizleme;

    public StokDosyasiFormu(TemaYoneticisi tema, IsTakipcisi isler, IStokDosyasiServisi servis)
        : base(tema, isler, "Dosyadan stok yükle", 760)
    {
        ArgumentNullException.ThrowIfNull(servis);
        _servis = servis;
        var aciklama = EtiketEkle("Ürünlerinizi Excel ya da CSV dosyasından toplu ekleyin. Şablonu indirip doldurun, sonra dosyayı seçin. Dosya önce kontrol edilir; siz onaylamadan hiçbir şey yüklenmez.");
        aciklama.Appearance.ForeColor = Palet.IkincilMetin;
        aciklama.Appearance.Options.UseForeColor = true;
        _dosyaPaneli.Controls.AddRange([_sec, _sablon, _ornek]);
        SatirEkle(_dosyaPaneli, DugmeleriYerlestir);
        MesajSatiriEkle();
        _ozet = EtiketEkle(string.Empty);
        _ozet.Visible = false;
        _tablo.MainView = _gorunum;
        _tablo.ViewCollection.Add(_gorunum);
        _gorunum.GridControl = _tablo;
        TabloSutunlari.Kur(_gorunum,
        [
            new TabloSutunu(nameof(StokDosyasiTabloSatiri.Satir), "Satır", 60, 60),
            new TabloSutunu(nameof(StokDosyasiTabloSatiri.Urun), "Ürün", 260, 160),
            new TabloSutunu(nameof(StokDosyasiTabloSatiri.Miktar), "Miktar", 70, 70),
            new TabloSutunu(nameof(StokDosyasiTabloSatiri.Sonuc), "Sonuç", 320, 200)
        ]);
        SatirEkle(_tablo, _ => Ol(280));
        _aktarma = new DisaAktarmaCubugu { Tablo = _tablo, EkranAdi = "Stok dosyası kontrolü", Dock = DockStyle.None, Visible = false };
        SatirEkle(_aktarma, _ => Olcu.DugmeYuksekligi(_sec));
        _yukle = DugmeEkle("Stoğa yükle", DialogResult.None);
        _yukle.Enabled = false;
        AnaDugmeBicimi.Uygula(_yukle, Palet);
        CancelButton = DugmeEkle("Vazgeç", DialogResult.Cancel);
        _sec.Click += (_, _) => DosyaSec();
        _sablon.Click += (_, _) => Kaydet("liganta-stok-sablonu", _servis.SablonYaz);
        _ornek.Click += (_, _) => Kaydet("liganta-ornek-stok-1200", (akis, ad) => StokDosyasiServisi.BicimBul(ad).Yaz(akis, OrnekStokDosyasi.Satirlar()));
        _yukle.Click += (_, _) => Yukle();
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public StokDosyasiSonucu? Sonuc { get; private set; }

    public void DosyayiKontrolEt(string yol) => Calistir(async () =>
    {
        _onizleme = null;
        TabloyuGoster([], string.Empty);
        MesajGoster("Dosya kontrol ediliyor…", DurumRengi.Bilgi);
        try
        {
            await using var akis = new FileStream(yol, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            _onizleme = await _servis.KontrolEtAsync(akis, yol);
        }
        catch (IOException)
        {
            MesajGoster("Dosya açılamadı. Başka bir programda açıksa kapatıp yeniden seçin.", DurumRengi.Risk);
            return;
        }
        OnizlemeyiGoster(_onizleme);
    }, "stok-dosyasi-penceresi");

    protected override void MesgulDegisti(bool mesgul)
    {
        _sec.Enabled = !mesgul;
        _sablon.Enabled = !mesgul;
        _ornek.Enabled = !mesgul;
        _yukle.Enabled = !mesgul && _onizleme is { YuklenebilirMi: true };
    }

    private static string Sayi(int sayi) => sayi.ToString("N0", Turkce);

    private int DugmeleriYerlestir(int genislik)
    {
        var yukseklik = Olcu.DugmeYuksekligi(_sec);
        var x = 0;
        foreach (var dugme in new[] { _sec, _sablon, _ornek })
        {
            var g = Olcu.DugmeGenisligi(dugme);
            dugme.SetBounds(x, 0, g, yukseklik);
            x += g + Ol(8);
        }
        return yukseklik;
    }

    private void DosyaSec()
    {
        using var diyalog = new OpenFileDialog
        {
            Title = "Stok dosyasını seçin",
            Filter = "Stok dosyası (*.xlsx;*.csv)|*.xlsx;*.csv",
            CheckFileExists = true
        };
        if (diyalog.ShowDialog(this) == DialogResult.OK)
        {
            DosyayiKontrolEt(diyalog.FileName);
        }
    }

    private void Kaydet(string ad, Action<Stream, string> yaz)
    {
        using var diyalog = new SaveFileDialog { Title = "Nereye kaydedilsin?", Filter = KayitSuzgeci, FileName = ad, DefaultExt = "xlsx", AddExtension = true };
        if (diyalog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }
        var yol = diyalog.FileName;
        Calistir(async () =>
        {
            try
            {
                await Task.Run(() =>
                {
                    using var bellek = new MemoryStream();
                    yaz(bellek, yol);
                    File.WriteAllBytes(yol, bellek.ToArray());
                });
                MesajGoster($"Kaydedildi: {yol}", DurumRengi.Uygun);
            }
            catch (Exception hata) when (hata is IOException or UnauthorizedAccessException)
            {
                MesajGoster("Dosya kaydedilemedi. Aynı adlı dosya açıksa kapatın ya da başka bir klasör seçin.", DurumRengi.Risk);
            }
        }, "stok-dosyasi-penceresi");
    }

    private void OnizlemeyiGoster(StokDosyasiOnizleme onizleme)
    {
        if (onizleme.Hatalar.Count > 0)
        {
            var urunler = onizleme.Tablo.ToDictionary(t => t.SatirNo);
            var adSutunu = AdSutunu(onizleme.Tablo[0]);
            TabloyuGoster(
                onizleme.Hatalar.Select(h => new StokDosyasiTabloSatiri(h.SatirNo, urunler.TryGetValue(h.SatirNo, out var satir) ? satir.Hucre(adSutunu) : string.Empty, string.Empty, $"{h.Sutun}: {h.Neden}")).ToList(),
                $"{onizleme.DosyaAdi}: {Sayi(onizleme.SatirSayisi)} satır okundu.");
            MesajGoster($"{Sayi(onizleme.HataliSatirSayisi)} satırda hata var, hiçbir şey yüklenmedi. Aşağıdaki satırları dosyada düzeltip yeniden seçin.", DurumRengi.Risk);
            return;
        }
        TabloyuGoster(
            onizleme.Satirlar.Select(s => new StokDosyasiTabloSatiri(s.Satir.SatirNo, s.Satir.UrunAdi, Sayi(s.Satir.Miktar), DurumMetni(s.Durum))).ToList(),
            $"{onizleme.DosyaAdi}: {Sayi(onizleme.SatirSayisi)} satır okundu, {Sayi(onizleme.YeniUrunSayisi)} yeni ürün ve {Sayi(onizleme.KutuSayisi)} kutu eklenecek.");
        MesajGoster((onizleme.YuklenebilirMi, onizleme.ZatenKayitliSayisi) switch
        {
            (false, _) => "Bu dosyadaki ürünler zaten kayıtlı. Stok değişmedi.",
            (true, 0) => "Dosyada hata yok. Yüklemek için \"Stoğa yükle\" düğmesine basın.",
            (true, var kayitli) => $"Dosyada hata yok. {Sayi(kayitli)} satır zaten kayıtlı olduğu için atlanacak."
        }, onizleme.YuklenebilirMi ? DurumRengi.Uygun : DurumRengi.Uyari);
    }

    private static int AdSutunu(TabloSatiri baslik) =>
        Enumerable.Range(0, baslik.Hucreler.Count).FirstOrDefault(i => StokDosyasiSutunlari.Sadelestir(baslik.Hucre(i)) == StokDosyasiSutunlari.Sadelestir(StokDosyasiSutunlari.UrunAdi));

    private static string DurumMetni(StokSatiriDurumu durum) => durum switch
    {
        StokSatiriDurumu.YeniUrun => "Yeni ürün, stoğa eklenecek",
        StokSatiriDurumu.YeniStok => "Kayıtlı ürün, yeni parti eklenecek",
        StokSatiriDurumu.YalnizcaKart => "Yalnızca ürün kartı açılacak",
        _ => "Zaten kayıtlı, atlanacak"
    };

    private void TabloyuGoster(IReadOnlyList<StokDosyasiTabloSatiri> satirlar, string ozet)
    {
        _ozet.Text = ozet;
        _ozet.Visible = ozet.Length > 0;
        _tablo.DataSource = satirlar;
        _tablo.Visible = satirlar.Count > 0;
        _aktarma.Visible = satirlar.Count > 0;
        Yerlestir();
        EkranaSigdir();
    }

    private void EkranaSigdir()
    {
        var alan = Screen.FromControl(this).WorkingArea;
        Location = new Point(
            Math.Clamp(Left, alan.Left, Math.Max(alan.Left, alan.Right - Width)),
            Math.Clamp(Top, alan.Top, Math.Max(alan.Top, alan.Bottom - Height)));
    }

    private void Yukle() => Calistir(async () =>
    {
        if (_onizleme is not { YuklenebilirMi: true } onizleme)
        {
            return;
        }
        MesajGoster("Stok yükleniyor…", DurumRengi.Bilgi);
        Sonuc = await Task.Run(() => _servis.YukleAsync(onizleme));
        DialogResult = DialogResult.OK;
    }, "stok-dosyasi-penceresi");
}
