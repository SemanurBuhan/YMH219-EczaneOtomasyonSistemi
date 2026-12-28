using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using Liganta.Core.Arayuzler;
using Liganta.Core.Gunluk;
using Liganta.Core.Isler;
using Liganta.Core.Kalicilik;
using Liganta.Core.Kimlik;
using Liganta.Core.Sut;
using Liganta.Core.Sut.Takip;
using Liganta.Core.Urunler;
using Liganta.Core.Zaman;
using Liganta.UI.Ortak;
using Liganta.UI.Tema;
using Liganta.UI.Uygulama;

namespace Liganta.UI.Ekranlar.SutTakibi;

public sealed class SutTakibiEkrani : UserControl, IEnAzYukseklikBildiren
{
    public const string GuvenceNotu = "Onaylamadığınız hiçbir değişiklik reçete kontrolüne girmez. Her kural kaynağıyla ve geçerlilik tarihiyle saklanır; eski reçeteler eski kurala göre kontrol edilir.";

    public const string KaynakAciklamasi = "Programa kaydedilmiş geçmiş SUT duyuruları taranır. Resmî Gazete ve SGK sitelerine henüz bağlanmıyor.";

    public const string YenidenInceleMetni = "Yeniden incele";

    private const int SagSutunGenisligi = 330;
    private const int IkiSutunEnAz = 860;

    private readonly TemaYoneticisi _tema;
    private readonly ISutTakipServisi _servis;
    private readonly IKesintiServisi _kesintiler;
    private readonly IYetkiDenetleyici _yetki;
    private readonly TimeProvider _saat;
    private readonly SemaphoreSlim _kilit;
    private readonly IsTakipcisi _isler;
    private readonly bool _kararVerebilir;

    private readonly LabelControl _baslik = new() { Text = "SUT takibi", AutoSizeMode = LabelAutoSizeMode.None };
    private readonly LabelControl _altBaslik = Etiket();
    private readonly SimpleButton _tara = new() { Text = "Şimdi tara" };
    private readonly LabelControl _mesaj = Etiket();
    private readonly LabelControl _bekleyenBasligi = Etiket(12F, FontStyle.Bold);
    private readonly LabelControl _bekleyenYok = Etiket();
    private readonly LabelControl _guvence = Etiket();
    private readonly LabelControl _sonBasligi = Etiket(12F, FontStyle.Bold);
    private readonly LabelControl _sonYok = Etiket();
    private readonly GridControl _tablo = new();
    private readonly DisaAktarmaCubugu _aktarma = new() { EkranAdi = "SUT değişiklikleri", Dock = DockStyle.None };
    private readonly GridView _gorunum = new();
    private readonly KuralOzetKarti _kuralKarti = new();
    private readonly KesintiOneriKarti _kesintiKarti;
    private readonly List<DegisiklikKarti> _kartlar = [];
    private SutTakipOzeti? _ozet;
    private bool _mesgul;
    private bool _yerlesiyor;
    private Font? _baglantiYazisi;

    public SutTakibiEkrani(TemaYoneticisi tema, ISutTakipServisi servis, IKesintiServisi kesintiler, IYetkiDenetleyici yetki, TimeProvider saat, SemaphoreSlim kilit, IsTakipcisi isler)
    {
        ArgumentNullException.ThrowIfNull(tema);
        ArgumentNullException.ThrowIfNull(servis);
        ArgumentNullException.ThrowIfNull(kesintiler);
        ArgumentNullException.ThrowIfNull(yetki);
        ArgumentNullException.ThrowIfNull(saat);
        ArgumentNullException.ThrowIfNull(kilit);
        ArgumentNullException.ThrowIfNull(isler);
        _tema = tema;
        _servis = servis;
        _kesintiler = kesintiler;
        _yetki = yetki;
        _saat = saat;
        _kilit = kilit;
        _isler = isler;
        _kararVerebilir = yetki.YetkisiVarMi(Yetki.SutTakibi);
        _kesintiKarti = new KesintiOneriKarti(yetki.YetkisiVarMi(Yetki.SutTakibi) || yetki.YetkisiVarMi(Yetki.KesintiTakibi));
        Name = "SutTakibiEkrani";
        Size = new Size(1000, 700);
        Kur();
        _tema.TemaDegisti += TemaDegisti;
        RenkleriUygula();
    }

    public int EnAzYukseklik(int genislik) => Yerlestir(genislik, false);

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (!DesignMode)
        {
            _isler.Baslat(iptal => YukleAsync(_kararVerebilir ? _servis.TaraAsync : null, iptal), "sut-takibi-yukle");
        }
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (_yerlesiyor)
        {
            return;
        }
        _yerlesiyor = true;
        try
        {
            Yerlestir(ClientSize.Width, true);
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

    private static LabelControl Etiket(float boyut = 0, FontStyle stil = FontStyle.Regular)
    {
        var etiket = new LabelControl { AutoSizeMode = LabelAutoSizeMode.None };
        etiket.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        etiket.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Top;
        if (boyut > 0)
        {
            etiket.Appearance.Font = new Font("Segoe UI Variable Display", boyut, stil);
            etiket.Appearance.Options.UseFont = true;
        }
        return etiket;
    }

    private void Kur()
    {
        _baslik.Appearance.Font = new Font("Segoe UI Variable Display", 18F, FontStyle.Bold);
        _baslik.Appearance.Options.UseFont = true;
        _altBaslik.Text = _kararVerebilir
            ? KaynakAciklamasi
            : "Yürürlükteki örnek kuralları ve kesinti önerilerini görürsünüz. Değişiklikleri eczacı onaylar.";
        _tara.Visible = _kararVerebilir;
        _tara.Click += (_, _) => _isler.Baslat(iptal => YukleAsync(_servis.SimdiTaraAsync, iptal, true), "sut-takibi-tara");
        _guvence.Text = GuvenceNotu;
        _sonBasligi.Text = "Son değişiklikler";
        _sonYok.Text = "Henüz karar verilmiş değişiklik yok.";
        _bekleyenYok.Text = "Duyurular yükleniyor…";

        _tablo.MainView = _gorunum;
        _tablo.ViewCollection.Add(_gorunum);
        _gorunum.GridControl = _tablo;
        TabloSutunlari.Kur(_gorunum,
        [
            new(nameof(KararSatiri.Tarih), "Tarih", 120, 90),
            new(nameof(KararSatiri.Degisiklik), "Değişiklik", 320, 140),
            new(nameof(KararSatiri.Onaylayan), "Karar veren", 140, 90),
            new(nameof(KararSatiri.Durum), "Durum", 220, 100),
            new(nameof(KararSatiri.Islem), " ", 120, 90)
        ]);
        _gorunum.Columns[nameof(KararSatiri.Islem)].Visible = _kararVerebilir;
        _gorunum.RowCellClick += SonKararTiklandi;
        _gorunum.RowCellStyle += SonKararBicimi;
        _tablo.DataSource = new List<KararSatiri>();

        _kuralKarti.ListeIstendi += (_, _) => KuralListesiniAc();
        _kesintiKarti.InceleIstendi += (_, _) => OneriyiIncele();
        _kesintiKarti.EkleIstendi += (_, _) => KesintiEkle();
        _aktarma.Tablo = _tablo;
        Controls.AddRange([_aktarma, _baslik, _altBaslik, _tara, _mesaj, _bekleyenBasligi, _bekleyenYok, _guvence, _kuralKarti, _kesintiKarti, _sonBasligi, _sonYok, _tablo]);
        _bekleyenBasligi.Text = "Onayınızı bekleyen değişiklikler";
        _mesaj.Visible = false;
    }

    private int Ol(int piksel) => Olcu.Ol(this, piksel);

    private int Yerlestir(int genislik, bool uygula)
    {
        var kenar = Ol(32);
        var icGen = Math.Max(Ol(240), genislik - 2 * kenar);
        var y = Ol(20);

        var taraGen = _tara.Visible ? Olcu.DugmeGenisligi(_tara) : 0;
        var taraYuk = Olcu.DugmeYuksekligi(_tara);
        var baslikYuk = Olcu.SatirYuksekligi(Olcu.Yazi(_baslik));
        var basGen = _tara.Visible && icGen - taraGen - Ol(16) >= Ol(260) ? icGen - taraGen - Ol(16) : icGen;
        Koy(_baslik, uygula, kenar, y, basGen, baslikYuk);
        var altYuk = Olcu.Yukseklik(_altBaslik, basGen);
        Koy(_altBaslik, uygula, kenar, y + baslikYuk + Ol(2), basGen, altYuk);
        var basAlt = y + baslikYuk + Ol(2) + altYuk;
        if (_tara.Visible)
        {
            if (basGen < icGen)
            {
                Koy(_tara, uygula, kenar + icGen - taraGen, y + Ol(2), taraGen, taraYuk);
                basAlt = Math.Max(basAlt, y + Ol(2) + taraYuk);
            }
            else
            {
                Koy(_tara, uygula, kenar, basAlt + Ol(8), taraGen, taraYuk);
                basAlt += Ol(8) + taraYuk;
            }
        }
        y = basAlt + Ol(14);

        if (_mesaj.Visible)
        {
            var mesajYuk = Olcu.Yukseklik(_mesaj, icGen);
            Koy(_mesaj, uygula, kenar, y, icGen, mesajYuk);
            y += mesajYuk + Ol(10);
        }

        var ikiSutun = icGen >= Ol(IkiSutunEnAz);
        var sagGen = ikiSutun ? Ol(SagSutunGenisligi) : icGen;
        var solGen = ikiSutun ? icGen - sagGen - Ol(20) : icGen;
        var ustY = y;

        var solY = ustY;
        solY = MetinKoy(_bekleyenBasligi, uygula, kenar, solY, solGen) + Ol(10);
        if (_kartlar.Count == 0)
        {
            _bekleyenYok.Visible = true;
            solY = MetinKoy(_bekleyenYok, uygula, kenar, solY, solGen) + Ol(10);
        }
        else
        {
            _bekleyenYok.Visible = false;
        }
        foreach (var kart in _kartlar)
        {
            var kartYuk = kart.Yerlestir(solGen, uygula);
            Koy(kart, uygula, kenar, solY, solGen, kartYuk);
            solY += kartYuk + Ol(14);
        }
        solY = MetinKoy(_guvence, uygula, kenar, solY, solGen);

        var sagX = ikiSutun ? kenar + solGen + Ol(20) : kenar;
        var sagY = ikiSutun ? ustY : solY + Ol(20);
        foreach (SutKarti kart in new SutKarti[] { _kuralKarti, _kesintiKarti })
        {
            var kartYuk = kart.Yerlestir(sagGen, uygula);
            Koy(kart, uygula, sagX, sagY, sagGen, kartYuk);
            sagY += kartYuk + Ol(16);
        }

        y = Math.Max(solY + Ol(20), sagY + Ol(4));
        y = MetinKoy(_sonBasligi, uygula, kenar, y, icGen) + Ol(8);
        var kararSayisi = _ozet?.SonKararlar.Count ?? 0;
        _sonYok.Visible = kararSayisi == 0;
        if (kararSayisi == 0)
        {
            y = MetinKoy(_sonYok, uygula, kenar, y, icGen);
            Koy(_tablo, uygula, kenar, y, icGen, 1);
            _tablo.Visible = false;
            _aktarma.Visible = false;
        }
        else
        {
            _tablo.Visible = true;
            var satirYuk = Olcu.SatirYuksekligi(Olcu.Yazi(_tablo)) * (icGen < Ol(640) ? 3 : 2) + Ol(8);
            var tabloYuk = Ol(40) + satirYuk * kararSayisi;
            Koy(_tablo, uygula, kenar, y, icGen, tabloYuk);
            y += tabloYuk;
            _aktarma.Visible = _aktarma.Yetkili;
            if (_aktarma.Yetkili)
            {
                Koy(_aktarma, uygula, kenar, y, icGen, Ol(48));
                y += Ol(48);
            }
        }
        return y + Ol(28);
    }

    private static void Koy(Control kontrol, bool uygula, int x, int y, int genislik, int yukseklik)
    {
        if (uygula)
        {
            kontrol.SetBounds(x, y, Math.Max(1, genislik), Math.Max(1, yukseklik));
        }
    }

    private static int MetinKoy(LabelControl etiket, bool uygula, int x, int y, int genislik)
    {
        var yukseklik = Olcu.Yukseklik(etiket, genislik);
        Koy(etiket, uygula, x, y, genislik, yukseklik);
        return y + yukseklik;
    }

    private void TemaDegisti(object? gonderen, EventArgs e) => RenkleriUygula();

    private void RenkleriUygula()
    {
        var palet = _tema.Etkin;
        foreach (var (etiket, renk) in new[] { (_baslik, palet.Baslik), (_bekleyenBasligi, palet.Baslik), (_sonBasligi, palet.Baslik), (_altBaslik, palet.IkincilMetin), (_guvence, palet.IkincilMetin), (_bekleyenYok, palet.IkincilMetin), (_sonYok, palet.IkincilMetin) })
        {
            etiket.Appearance.ForeColor = renk;
            etiket.Appearance.Options.UseForeColor = true;
        }
        _kuralKarti.RenkleriUygula(palet);
        _kesintiKarti.RenkleriUygula(palet);
        foreach (var kart in _kartlar)
        {
            kart.RenkleriUygula(palet);
        }
        if (_mesaj.Tag is DurumRengi durum)
        {
            _mesaj.Appearance.ForeColor = _tema.DurumRenginiGetir(durum).Yazi;
            _mesaj.Appearance.Options.UseForeColor = true;
        }
    }

    private void MesajGoster(string metin, DurumRengi renk)
    {
        if (IsDisposed)
        {
            return;
        }
        _mesaj.Text = metin;
        _mesaj.Tag = renk;
        _mesaj.Visible = metin.Length > 0;
        _mesaj.Appearance.ForeColor = _tema.DurumRenginiGetir(renk).Yazi;
        _mesaj.Appearance.Options.UseForeColor = true;
        PerformLayout();
        Parent?.PerformLayout();
    }

    private void HatayiGoster(Exception hata)
    {
        var bilinen = hata is SutHatasi or YetkisizIslemHatasi or OturumGecersizHatasi or KayitCakismasiHatasi or ArgumentException;
        if (!bilinen)
        {
            HataYoneticisi.Gunluge("SUT takibi", hata);
        }
        var mesaj = hata switch
        {
            KayitCakismasiHatasi => "Bu değişiklik için siz bakarken başka bir oturumda karar verildi. Liste yenilendi.",
            _ when bilinen => hata.Message,
            _ => KullaniciHataMesaji.Olustur(hata, HataYoneticisi.GunlukKlasoru)
        };
        MesajGoster(mesaj, DurumRengi.Risk);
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

    private void MesgulAyarla(bool mesgul)
    {
        _mesgul = mesgul;
        _tara.Enabled = !mesgul;
        foreach (var kart in _kartlar)
        {
            kart.Kilitle(mesgul);
        }
    }

    private async Task YukleAsync(Func<CancellationToken, Task<SutTaramaSonucu>>? tara, CancellationToken iptal, bool elleMi = false)
    {
        if (_mesgul)
        {
            return;
        }
        MesgulAyarla(true);
        try
        {
            var (tarama, ozet, oneriler, kesintiSayisi) = await KilitliAsync(async () =>
            {
                var sonuc = tara is not null ? await tara(_isler.Iptal) : null;
                var o = await _servis.OzetGetirAsync(_isler.Iptal);
                var onerilerListesi = await _kesintiler.OnerileriGetirAsync(_isler.Iptal);
                var kesintiler = await _kesintiler.SonKesintileriGetirAsync(_isler.Iptal);
                return (sonuc, o, onerilerListesi, kesintiler.Count);
            });
            if (IsDisposed)
            {
                return;
            }
            Goster(ozet, oneriler, kesintiSayisi);
            if (tarama is not null)
            {
                _altBaslik.Text = $"{KaynakAciklamasi} Son tarama {TurkiyeSaati.Yerel(tarama.Zaman):HH:mm}.";
                if (tarama.YeniSayisi > 0)
                {
                    MesajGoster($"{tarama.YeniSayisi} yeni duyuru geldi. Onaylayana kadar hiçbiri reçete kontrolüne girmez.", DurumRengi.Uyari);
                }
                else if (elleMi)
                {
                    MesajGoster("Yeni duyuru yok.", DurumRengi.Bilgi);
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception hata) when (!iptal.IsCancellationRequested)
        {
            if (_ozet is null)
            {
                _bekleyenYok.Text = "Duyurular yüklenemedi.";
            }
            HatayiGoster(hata);
        }
        finally
        {
            if (!IsDisposed)
            {
                MesgulAyarla(false);
            }
        }
    }

    private void Goster(SutTakipOzeti ozet, IReadOnlyList<KuralOnerisi> oneriler, int kesintiSayisi)
    {
        _ozet = ozet;
        _bekleyenYok.Text = _kararVerebilir ? "Onayınızı bekleyen değişiklik yok. Yeni duyuru gelince burada görünür." : "Eczacının onayını bekleyen değişiklik yok.";
        SuspendLayout();
        try
        {
            foreach (var eski in _kartlar)
            {
                Controls.Remove(eski);
                eski.Dispose();
            }
            _kartlar.Clear();
            foreach (var degisiklik in ozet.Bekleyenler)
            {
                var kart = new DegisiklikKarti(degisiklik, _kararVerebilir);
                kart.OnayIstendi += (_, _) => Onayla(kart.Degisiklik);
                kart.KuralHataliIstendi += (_, _) => KuralHatali(kart.Degisiklik);
                kart.AsilMetinIstendi += (_, _) => AsilMetniAc(kart.Degisiklik);
                kart.RenkleriUygula(_tema.Etkin);
                _kartlar.Add(kart);
                Controls.Add(kart);
            }
            _bekleyenBasligi.Text = ozet.Bekleyenler.Count == 0
                ? "Onay bekleyen değişiklik yok"
                : _kararVerebilir ? $"Onayınızı bekleyen {ozet.Bekleyenler.Count} değişiklik" : $"Eczacının onayını bekleyen {ozet.Bekleyenler.Count} değişiklik";
            _kuralKarti.Goster(ozet);
            _kesintiKarti.Goster(oneriler, kesintiSayisi);
            _tablo.DataSource = ozet.SonKararlar.Select(k => new KararSatiri(
                k.DuyuruId,
                TurkiyeSaati.Yerel(k.KararZamani).ToString("d MMM yyyy HH:mm", System.Globalization.CultureInfo.GetCultureInfo("tr-TR")),
                $"{k.Baslik} ({k.KaynakAdi})",
                k.KararVeren ?? "—",
                SutTakipOzeti.KararDurumMetni(k, ozet.Bugun),
                k.Durum == SutDuyuruDurumu.KuralHatali ? YenidenInceleMetni : string.Empty)).ToList();
        }
        finally
        {
            ResumeLayout(true);
        }
        Parent?.PerformLayout();
    }

    private void Onayla(BekleyenSutDegisikligi degisiklik)
    {
        var metin = $"{degisiklik.Duyuru.Baslik}\n\n{SutKuralMetni.KuralaDonusmusHali(degisiklik.Taslak)}\n\nOnaylarsanız {SutKuralMetni.Tarih(degisiklik.Taslak.GecerlilikBaslangic)} ve sonrasında karşılanan reçeteler bu kurala göre kontrol edilir. Daha önceki reçeteler eski kurala göre kalır.";
        if (!OnayPenceresi.Sor(FindForm(), metin, "Kuralı onayla"))
        {
            return;
        }
        KararVer(() => _servis.OnaylaAsync(degisiklik.Duyuru.Id, _isler.Iptal), $"{degisiklik.Taslak.Kod} kuralı onaylandı; {SutKuralMetni.Tarih(degisiklik.Taslak.GecerlilikBaslangic)} tarihinden itibaren reçete kontrolünde kullanılır.");
    }

    private void KuralHatali(BekleyenSutDegisikligi degisiklik)
    {
        using var pencere = new KuralHataliPenceresi(degisiklik.Duyuru.Baslik);
        if (pencere.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }
        var not = pencere.Not;
        KararVer(() => _servis.KuralHataliBildirAsync(degisiklik.Duyuru.Id, not, _isler.Iptal), "Kural hatalı olarak işaretlendi. SUT değişikliği yürürlükte; bu ilaçlarda asıl metne göre elle kontrol yapın.");
    }

    private void SonKararTiklandi(object? gonderen, DevExpress.XtraGrid.Views.Grid.RowCellClickEventArgs e)
    {
        if (!_kararVerebilir || e.Column.FieldName != nameof(KararSatiri.Islem) || _gorunum.GetRow(e.RowHandle) is not KararSatiri { Islem.Length: > 0 } satir)
        {
            return;
        }
        KararVer(() => _servis.YenidenIncelemeyeAlAsync(satir.DuyuruId, _isler.Iptal), "Kural yeniden onay bekleyenlere alındı.");
    }

    private void SonKararBicimi(object? gonderen, DevExpress.XtraGrid.Views.Grid.RowCellStyleEventArgs e)
    {
        if (e.Column.FieldName != nameof(KararSatiri.Islem))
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

    private void KararVer(Func<Task> karar, string basariMesaji)
    {
        _isler.Baslat(async iptal =>
        {
            if (_mesgul)
            {
                return;
            }
            MesgulAyarla(true);
            Exception? hata = null;
            try
            {
                await KilitliAsync(async () =>
                {
                    await karar();
                    return true;
                });
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception yakalanan) when (!iptal.IsCancellationRequested)
            {
                hata = yakalanan;
            }
            finally
            {
                if (!IsDisposed)
                {
                    MesgulAyarla(false);
                }
            }
            await YukleAsync(null, iptal);
            if (hata is null)
            {
                MesajGoster(basariMesaji, DurumRengi.Uygun);
            }
            else
            {
                HatayiGoster(hata);
            }
        }, "sut-takibi-karar");
    }

    private void AsilMetniAc(BekleyenSutDegisikligi degisiklik)
    {
        using var pencere = new AsilMetinPenceresi(degisiklik.Duyuru);
        pencere.ShowDialog(FindForm());
    }

    private void KuralListesiniAc()
    {
        _isler.Baslat(async iptal =>
        {
            try
            {
                var kurallar = await KilitliAsync(() => _servis.KurallariGetirAsync(_isler.Iptal));
                if (IsDisposed)
                {
                    return;
                }
                var satirlar = kurallar
                    .OrderBy(k => k.Kod).ThenByDescending(k => k.GecerlilikBaslangic)
                    .Select(k => new KuralSatiri(k.Kod, k.Aciklama, SutKuralMetni.Kapsam(k), SutKuralMetni.Gecerlilik(k), k.OnayliMi ? "Onaylı" : "Onaylanmadı, kontrole girmez", k.Kaynak))
                    .ToList();
                using var pencere = new ListePenceresi(
                    "Kural listesi",
                    $"{KuralOzetKarti.OrnekKuralNotu} Aynı koddaki kuralın eski sürümü de listede durur; eski reçeteler eski sürüme göre kontrol edilir.",
                    satirlar,
                    [
                        new(nameof(KuralSatiri.Kod), "Kod", 120),
                        new(nameof(KuralSatiri.Aciklama), "Kural", 260),
                        new(nameof(KuralSatiri.Kapsam), "Kapsam", 150),
                        new(nameof(KuralSatiri.Gecerlilik), "Geçerlilik", 150),
                        new(nameof(KuralSatiri.Durum), "Durum", 90),
                        new(nameof(KuralSatiri.Kaynak), "Kaynak", 200)
                    ],
                    _aktarma.Yetkili);
                pencere.ShowDialog(FindForm());
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception hata) when (!iptal.IsCancellationRequested)
            {
                HatayiGoster(hata);
            }
        }, "sut-kural-listesi");
    }

    private void OneriyiIncele()
    {
        var oneri = _kesintiKarti.Oneriler.FirstOrDefault();
        if (oneri is null)
        {
            return;
        }
        var satirlar = oneri.Kesintiler
            .Select(k => new KesintiListeSatiri(SutKuralMetni.Tarih(k.Tarih), Para.Metin(k.Tutar), k.SgkGerekcesi, k.EReceteNo ?? "—", k.IlgiliKuralKodu ?? "—"))
            .ToList();
        using var pencere = new ListePenceresi(
            "Kesintilerden öneri",
            $"{oneri.Ozet} {oneri.Oneri} Öneri yalnızca bilgi verir; kuralı siz değiştirmedikçe reçete kontrolü değişmez.",
            satirlar,
            [
                new(nameof(KesintiListeSatiri.Tarih), "Tarih", 110),
                new(nameof(KesintiListeSatiri.Tutar), "Tutar", 90),
                new(nameof(KesintiListeSatiri.Gerekce), "SGK gerekçesi", 330),
                new(nameof(KesintiListeSatiri.EReceteNo), "E-reçete", 100),
                new(nameof(KesintiListeSatiri.Kural), "Kural", 120)
            ],
            _aktarma.Yetkili);
        pencere.ShowDialog(FindForm());
    }

    private void KesintiEkle()
    {
        _isler.Baslat(async iptal =>
        {
            try
            {
                var kurallar = await KilitliAsync(() => _servis.KurallariGetirAsync(_isler.Iptal));
                if (IsDisposed)
                {
                    return;
                }
                using var pencere = new KesintiPenceresi(TurkiyeSaati.Bugun(_saat), kurallar);
                if (pencere.ShowDialog(FindForm()) != DialogResult.OK)
                {
                    return;
                }
                var girdi = pencere.Girdi;
                await KilitliAsync(() => _kesintiler.KaydetAsync(girdi, _isler.Iptal));
                await YukleAsync(null, iptal);
                var oneriVar = _kesintiKarti.Oneriler.Any(o => o.Kesintiler.Any(k => k.SgkGerekcesi == girdi.SgkGerekcesi));
                MesajGoster(oneriVar ? "Kesinti kaydedildi. Bu gerekçe tekrar ettiği için kural önerisi çıktı." : "Kesinti kaydedildi.", DurumRengi.Uygun);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception hata) when (!iptal.IsCancellationRequested)
            {
                HatayiGoster(hata);
            }
        }, "sut-kesinti-ekle");
    }

    private sealed record KararSatiri(Guid DuyuruId, string Tarih, string Degisiklik, string Onaylayan, string Durum, string Islem);

    private sealed record KuralSatiri(string Kod, string Aciklama, string Kapsam, string Gecerlilik, string Durum, string Kaynak);

    private sealed record KesintiListeSatiri(string Tarih, string Tutar, string Gerekce, string EReceteNo, string Kural);
}
