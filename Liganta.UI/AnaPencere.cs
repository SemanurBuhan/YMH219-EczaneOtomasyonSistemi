using DevExpress.XtraEditors;
using Liganta.Core.AnaSayfa;
using Liganta.Core.Arayuzler;
using Liganta.Core.Asistan;
using Liganta.Core.Isler;
using Liganta.Core.Kimlik;
using Liganta.Data;
using Liganta.Data.Repolar;
using Liganta.Core.Sut.Takip;
using Liganta.UI.Asistan;
using Liganta.UI.Ekranlar.AnaSayfa;
using Liganta.UI.Ekranlar.Ayarlar;
using Liganta.UI.Ekranlar.SiparisVeAlim;
using Liganta.UI.Ekranlar.StokVeUrunler;
using Liganta.UI.Kaynaklar;
using Liganta.UI.Menu;
using Liganta.UI.Ortak;
using Liganta.UI.Pencere;
using Liganta.UI.Tema;
using Liganta.UI.Uygulama;
using Liganta.UI.UstCubuk;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Liganta.UI;

public partial class AnaPencere : DevExpress.XtraEditors.XtraForm, IUstCubukGorunumu
{
    private readonly IServiceProvider? _hizmetler;
    private readonly IReadOnlyList<EkranKaydi> _ekranlar;
    private readonly TemaYoneticisi? _tema;
    private readonly PencereCercevesi _cerceve;
    private readonly UstCubukSunucusu? _ustCubuk;
    private readonly IsTakipcisi _pencereIsleri = new();
    private EtkinEkran? _etkinEkran;
    private EkranIstegi? _bekleyenIstek;
    private bool _geciyor;
    private bool _kapaniyor;
    private bool _kapanabilir;
    private bool _yarimSatisSoruldu;
    private bool _temaGeciyor;
    private readonly EventHandler _temaDegisti;
    private AsistanPaneli? _asistan;
    private AsistanSunucusu? _asistanSunucusu;
    private SutBildirimSunucusu? _sutBildirimleri;

    private sealed record EtkinEkran(IsKapsami Kapsam, Control Kontrol, EkranKabi Kap);

    private sealed record EkranIstegi(EkranKaydi MenudekiKayit, Func<IServiceProvider, Control> Fabrika, Action<Control>? Sonra);

    public AnaPencere()
        : this(null, EkranKatalogu.Ekranlar)
    {
    }

    public AnaPencere(IServiceProvider? hizmetler)
        : this(hizmetler, EkranKatalogu.Ekranlar)
    {
    }

    public AnaPencere(IServiceProvider? hizmetler, IReadOnlyList<EkranKaydi> ekranlar)
    {
        _hizmetler = hizmetler;
        _ekranlar = ekranlar;
        _temaDegisti = (_, _) => MenuRenkleriniUygula();
        InitializeComponent();
        _cerceve = new PencereCercevesi(this, anaKap);
        _cerceve.GecirgenYap(menu);
        _cerceve.GecirgenYap(anaKap);
        _cerceve.GecirgenYap(ustCubuk, UstCubukDugmesindeMi);
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? Icon;
        KeyPreview = true;
        _pencereIsleri.HataOlustu += (_, bilgi) => HataYoneticisi.IsHatasiniIsle("Ana pencere", bilgi);
        MenuyuKur();
        _pencereIsleri.Baslat(EczaneBilgisiniYukleAsync);
        _oturum = hizmetler?.GetService<IOturum>();
        if (_oturum is not null)
        {
            _oturum.GecersizKaldi += OturumGecersizKaldi;
        }
        _tema = hizmetler?.GetService<TemaYoneticisi>();
        if (_tema is not null)
        {
            _tema.TemaDegisti += _temaDegisti;
            MenuRenkleriniUygula();
            _ustCubuk = new UstCubukSunucusu(this, hizmetler!.GetRequiredService<IDurumKaynagi>(), _tema);
            _ustCubuk.Yenile();
        }
    }

    private bool UstCubukDugmesindeMi(Point nokta)
    {
        var bilgi = ustCubuk.CalcHitInfo(nokta);
        for (var eleman = bilgi.IsEmpty ? null : bilgi.Element; eleman is not null; eleman = eleman.ParentElement)
        {
            if (eleman.Id is UstCubukSablonu.TemaDugmesiKimligi or UstCubukSablonu.AsistanDugmesiKimligi)
            {
                return true;
            }
        }
        return false;
    }

    private bool YetkisiVarMi(EkranKaydi ekran)
    {
        if (ekran.GerekliYetki is not { } yetki)
        {
            return true;
        }
        var oturum = _hizmetler?.GetService<IOturum>();
        return oturum is null || oturum.YetkisiVarMi(yetki) || (ekran.AlternatifYetki is { } alternatif && oturum.YetkisiVarMi(alternatif));
    }

    public int CubukGenisligi => (int)(ustCubuk.Width * 96f / DeviceDpi);

    public void SablonuUygula(string html, string css, IReadOnlyDictionary<string, string> simgeler)
    {
        if (InvokeRequired)
        {
            BeginInvoke(() => SablonuUygula(html, css, simgeler));
            return;
        }
        var koleksiyon = new DevExpress.Utils.SvgImageCollection();
        foreach (var (ad, svg) in simgeler)
        {
            koleksiyon.Add(ad, Simgeler.MetindenSvg(svg));
        }
        ustCubuk.HtmlImages = koleksiyon;
        ustCubuk.HtmlTemplate.Template = html;
        ustCubuk.HtmlTemplate.Styles = css;
    }

    private void UstCubukElemanTiklandi(object? gonderen, DevExpress.Utils.Html.DxHtmlElementMouseEventArgs e)
    {
        string? kimlik = null;
        for (var eleman = e.Element; eleman is not null; eleman = eleman.ParentElement)
        {
            if (!string.IsNullOrEmpty(eleman.Id))
            {
                kimlik = eleman.Id;
                break;
            }
        }
        kimlik ??= e.ElementId;
        if (kimlik == UstCubukSablonu.AsistanDugmesiKimligi)
        {
            BeginInvoke(AsistaniAcKapat);
            return;
        }
        if (kimlik != UstCubukSablonu.TemaDugmesiKimligi)
        {
            _ustCubuk?.ElemanTiklandi(kimlik);
            return;
        }
        if (_temaGeciyor || _ustCubuk is null)
        {
            return;
        }
        _temaGeciyor = true;
        BeginInvoke(() =>
        {
            var durduruldu = IsHandleCreated && Visible;
            if (durduruldu)
            {
                Yerel.CizimiDurdur(Handle);
            }
            try
            {
                _ustCubuk.ElemanTiklandi(kimlik);
            }
            finally
            {
                if (durduruldu && !IsDisposed)
                {
                    Yerel.CizimiSurdur(Handle);
                }
                _temaGeciyor = false;
            }
        });
    }

    private void MenuRenkleriniUygula()
    {
        if (_tema is null)
        {
            return;
        }
        menu.Renkler = KenarMenuRenkleri.Uret(_tema.Etkin);
        _cerceve.RenkleriAyarla(_tema.Etkin.Yuzey, _tema.Etkin.Metin, _tema.Etkin.KaranlikMi);
        KaydirmaCubuklari.Uygula(icerikAlani, _tema.Etkin.KaranlikMi);
    }

    private void MenuyuKur()
    {
        var gruplar = new List<KenarMenuGrubu>();
        foreach (var grup in Enum.GetValues<EkranGrubu>())
        {
            var ogeler = _ekranlar
                .Where(e => e.Grup == grup && YetkisiVarMi(e))
                .Select(e => new KenarMenuOgesi(e, e.Baslik, e.SvgSimge, e.Kisayol == Keys.None ? null : e.Kisayol.ToString()))
                .ToList();
            if (ogeler.Count > 0)
            {
                gruplar.Add(new KenarMenuGrubu(grup.Baslik(), ogeler));
            }
        }
        menu.OgeleriKur(gruplar);
        menu.MarkaBilgisiniAyarla("Liganta", "Eczane otomasyonu");
        if (_hizmetler?.GetService<IOturum>()?.Bilgi is { } bilgi)
        {
            menu.KullaniciBilgisiniAyarla(bilgi.AdSoyad, bilgi.RolAdi);
        }
    }

    private void MenuOgesiTiklandi(object? gonderen, KenarMenuOgesi oge)
    {
        if (oge.Anahtar is EkranKaydi ekran)
        {
            EkraniAc(ekran);
        }
    }

    public bool OturumKapatildi { get; private set; }

    private void OturumuKapatTiklandi(object? gonderen, EventArgs e) =>
        _pencereIsleri.Baslat(async iptal =>
        {
            if (!await YarimSatisaIzinVerirMiAsync("Oturumu kapatıyorsunuz.", iptal))
            {
                return;
            }
            if (_hizmetler is not null)
            {
                await using var kapsam = _hizmetler.CreateAsyncScope();
                await kapsam.ServiceProvider.GetRequiredService<IHesapServisi>().OturumuKapatAsync(iptal);
            }
            OturumKapatildi = true;
            Close();
        }, "oturum-kapat");

    private readonly IOturum? _oturum;

    private bool _pasifOturumKapaniyor;

    public string? GirisMesaji { get; private set; }

    private void OturumGecersizKaldi(object? gonderen, EventArgs e)
    {
        if (IsDisposed || !IsHandleCreated)
        {
            return;
        }
        BeginInvoke(PasifOturumuKapat);
    }

    private void PasifOturumuKapat()
    {
        if (_pasifOturumKapaniyor || IsDisposed)
        {
            return;
        }
        _pasifOturumKapaniyor = true;
        _yarimSatisSoruldu = true;
        _pencereIsleri.Baslat(async iptal =>
        {
            if (_hizmetler is not null)
            {
                await using var kapsam = _hizmetler.CreateAsyncScope();
                await kapsam.ServiceProvider.GetRequiredService<IGirisServisi>().PasifOturumuKapatAsync(iptal);
            }
            GirisMesaji = OturumGecersizHatasi.Mesaj;
            OturumKapatildi = true;
            Close();
        }, "pasif-oturum-kapat");
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        if (_oturum is not null)
        {
            _oturum.GecersizKaldi -= OturumGecersizKaldi;
        }
        if (_tema is not null)
        {
            _tema.TemaDegisti -= _temaDegisti;
        }
        _sutBildirimleri?.Dispose();
        _ustCubuk?.Dispose();
        base.OnFormClosed(e);
    }

    public void GirisEkraninaDon()
    {
        _hizmetler?.GetService<OturumYoneticisi>()?.Kapat();
        OturumKapatildi = true;
        Close();
    }

    private void KullaniciTiklandi(object? gonderen, EventArgs e)
    {
        if (_hizmetler is null)
        {
            return;
        }
        var pencereler = new KullaniciPencereleri(
            _hizmetler.GetRequiredService<TemaYoneticisi>(),
            _hizmetler.GetRequiredService<IServiceScopeFactory>());
        if (pencereler.KendiParolamiDegistirGoster(this))
        {
            XtraMessageBox.Show(this, "Parolanız değiştirildi. Bir sonraki girişte yeni parolayı kullanın.", "Liganta", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    public void EkraniAc(EkranKaydi ekran) => IcerigiGoster(ekran, ekran.Fabrika);

    public bool EkranDegisiyor => _geciyor;

    public Control? EtkinEkranKontrolu => _etkinEkran?.Kontrol;

    private void EkraniAdiylaAc(string baslik)
    {
        if (_ekranlar.FirstOrDefault(e => e.Baslik == baslik && YetkisiVarMi(e)) is { } ekran)
        {
            EkraniAc(ekran);
        }
    }

    private void StokEkraniniAc(StokFiltresi filtre)
    {
        var stok = _ekranlar.FirstOrDefault(e => e.Baslik == "Stok ve ürünler" && YetkisiVarMi(e));
        if (stok is null)
        {
            return;
        }
        IcerigiGoster(stok, stok.Fabrika, kontrol =>
        {
            if (kontrol is StokVeUrunlerEkrani stokEkrani)
            {
                stokEkrani.FiltreSec(filtre);
            }
        });
    }

    public const int DarMenuSiniri = 1180;

    public static Size EnKucukBoyut(Rectangle calismaAlani, int dpi) => new(
        Math.Min((int)Math.Round(760 * dpi / 96f), calismaAlani.Width / 2),
        Math.Min((int)Math.Round(500 * dpi / 96f), calismaAlani.Height / 2));

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        EnKucukBoyutuAyarla();
    }

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        EnKucukBoyutuAyarla();
    }

    private void EnKucukBoyutuAyarla() =>
        MinimumSize = EnKucukBoyut(Screen.FromControl(this).WorkingArea, DeviceDpi);

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (menu is not null && WindowState != FormWindowState.Minimized)
        {
            menu.Dar = ClientSize.Width < (int)Math.Round(DarMenuSiniri * DeviceDpi / 96f);
            AsistaniYerlestir();
            _ustCubuk?.GenislikDegisti();
        }
    }

    public const Keys AsistanKisayolu = Keys.F1;

    public const int AsistanYanYanaSiniri = 760;

    public static readonly IReadOnlyDictionary<ProgramEkrani, string> EkranBasliklari = new Dictionary<ProgramEkrani, string>
    {
        [ProgramEkrani.AnaSayfa] = "Ana sayfa",
        [ProgramEkrani.ReceteKarsila] = "Reçete karşıla",
        [ProgramEkrani.PerakendeSatis] = "Perakende satış",
        [ProgramEkrani.Kasa] = "Kasa",
        [ProgramEkrani.StokVeUrunler] = "Stok ve ürünler",
        [ProgramEkrani.SiparisVeAlim] = "Sipariş ve alım",
        [ProgramEkrani.ItsVeKarekod] = "İTS ve karekod",
        [ProgramEkrani.HastalarVeVeresiye] = "Hastalar ve veresiye",
        [ProgramEkrani.Raporlar] = "Raporlar",
        [ProgramEkrani.Ayarlar] = "Ayarlar",
        [ProgramEkrani.SutTakibi] = EkranKatalogu.SutTakibiBasligi
    };

    public AsistanPaneli? AsistanPaneli => _asistan;

    public bool AsistanAcikMi => _asistan is { Visible: true };

    private int Olc(int piksel) => (int)Math.Round(piksel * DeviceDpi / 96f);

    public void AsistaniAcKapat()
    {
        if (AsistanAcikMi)
        {
            AsistaniKapat();
        }
        else
        {
            AsistaniAc();
        }
    }

    public void AsistaniAc()
    {
        if (_hizmetler is null || _tema is null || _kapaniyor)
        {
            return;
        }
        var istemci = _hizmetler.GetRequiredService<YedekliSohbetIstemcisi>();
        if (_asistan is null)
        {
            SutBildirimleriniBaslat();
            _asistan = new AsistanPaneli(_tema) { Visible = false };
            _asistanSunucusu = new AsistanSunucusu(
                _asistan,
                _hizmetler.GetRequiredService<IServiceScopeFactory>(),
                _pencereIsleri,
                AsistanAcilisi.SutGorurMu(_hizmetler.GetRequiredService<IYetkiDenetleyici>()) ? _sutBildirimleri : null,
                sutGorur => AsistanAcilisi.Selam(DateTime.Now, _oturum?.Bilgi?.AdSoyad, sutGorur));
            _asistan.SunucuBagla(_asistanSunucusu, istemci.AnaVarMi || istemci.YedekVarMi);
            _asistan.KapatIstendi += (_, _) => AsistaniKapat();
            _asistan.HedefIstendi += (_, hedef) => BeginInvoke(() => HedefeGit(hedef));
            icerikAlani.Controls.Add(_asistan);
        }
        _asistan.Visible = true;
        _asistan.YapayZekaDurumunuAyarla(istemci.AnaVarMi || istemci.YedekVarMi);
        AsistaniYerlestir();
        KaydirmaCubuklari.Uygula(_asistan, _tema.Etkin.KaranlikMi);
        _asistan.SoruKutusunaOdaklan();
        _asistanSunucusu?.AcilisiBaslat();
    }

    public void AsistaniKapat()
    {
        if (_asistan is null || !_asistan.Visible)
        {
            return;
        }
        _asistan.Visible = false;
        AsistaniYerlestir();
        _etkinEkran?.Kontrol.Focus();
    }

    private void AsistaniYerlestir()
    {
        if (_asistan is null || icerikAlani is null)
        {
            return;
        }
        if (!_asistan.Visible)
        {
            _asistan.Dock = DockStyle.None;
            _etkinEkran?.Kap.BringToFront();
            return;
        }
        var genislik = Math.Min(Olc(AsistanPaneli.VarsayilanGenislik), icerikAlani.ClientSize.Width);
        if (icerikAlani.ClientSize.Width - genislik >= Olc(AsistanYanYanaSiniri))
        {
            _asistan.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            _asistan.Dock = DockStyle.Right;
            _asistan.Width = genislik;
            _etkinEkran?.Kap.BringToFront();
        }
        else
        {
            _asistan.Dock = DockStyle.None;
            _asistan.Anchor = AnchorStyles.Top | AnchorStyles.Right | AnchorStyles.Bottom;
            _asistan.Bounds = new Rectangle(icerikAlani.ClientSize.Width - genislik, 0, genislik, icerikAlani.ClientSize.Height);
            _asistan.BringToFront();
        }
    }

    public bool AsistanYanYanaMi => _asistan is { Visible: true, Dock: DockStyle.Right };

    private void HedefeGit(ProgramEkrani hedef)
    {
        var kayit = EkranBasliklari.TryGetValue(hedef, out var baslik)
            ? _ekranlar.FirstOrDefault(e => e.Baslik == baslik)
            : null;
        if (kayit is null || !YetkisiVarMi(kayit))
        {
            _asistan?.BalonEkle(AsistanBalonu.Bilgi("Bu ekranı açma yetkiniz yok. Gerekirse eczacıdan isteyin."));
            return;
        }
        if (!AsistanYanYanaMi)
        {
            AsistaniKapat();
        }
        EkraniAc(kayit);
    }

    private void UyariyiAcikla(UyariAciklamaIstegi istek)
    {
        AsistaniAc();
        _asistanSunucusu?.Acikla(istek);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (_ekranlar.FirstOrDefault(k => k.Baslik == "Ana sayfa" && YetkisiVarMi(k)) is { } anaSayfa)
        {
            EkraniAc(anaSayfa);
        }
        SutBildirimleriniBaslat();
    }

    private void SutBildirimleriniBaslat()
    {
        if (_sutBildirimleri is not null || _hizmetler is null || _oturum is null || _kapaniyor)
        {
            return;
        }
        _sutBildirimleri = new SutBildirimSunucusu(
            _hizmetler.GetRequiredService<IServiceScopeFactory>(),
            _hizmetler.GetRequiredService<IYetkiDenetleyici>(),
            _hizmetler.GetRequiredService<SutDuyuruHabercisi>(),
            _hizmetler.GetRequiredService<SutOzetDeposu>(),
            _hizmetler.GetRequiredService<TimeProvider>(),
            _pencereIsleri);
        _sutBildirimleri.Degisti += (_, _) => SutBildirimleriDegisti();
        _sutBildirimleri.SayiDegisti += (_, _) => RozetiYenile();
        _sutBildirimleri.Baslat();
    }

    private void SutBildirimleriDegisti()
    {
        if (IsDisposed || _kapaniyor)
        {
            return;
        }
        (_etkinEkran?.Kontrol as AnaSayfaEkrani)?.Yenile();
        if (AsistanAcikMi)
        {
            _asistanSunucusu?.AcilisiBaslat();
        }
    }

    private void RozetiYenile()
    {
        if (!IsDisposed && !_kapaniyor && _ustCubuk is { } cubuk && _sutBildirimleri is { } bildirimler)
        {
            cubuk.BildirimSayisi = bildirimler.Sayi;
        }
    }

    private async Task EczaneBilgisiniYukleAsync(CancellationToken iptal)
    {
        if (_hizmetler?.GetService<IDbContextFactory<LigantaDbContext>>() is not { } fabrika)
        {
            return;
        }
        await using var baglam = await fabrika.CreateDbContextAsync(iptal);
        var eczane = await new EczaneBilgisiRepository(baglam).GetirAsync(iptal);
        if (eczane is not null && !IsDisposed)
        {
            menu.MarkaBilgisiniAyarla(eczane.Ad, eczane.KonumMetni);
        }
    }

    private void AltEkraniAc(AltEkranTuru tur, EkranKaydi geriDonulecek) =>
        IcerigiGoster(geriDonulecek, hizmetler =>
        {
            var kabuk = new AltEkranKabugu();
            kabuk.IcerikBagla(EkranKatalogu.AltEkranOlustur(tur, hizmetler), geriDonulecek.Baslik);
            kabuk.GeriIstendi += (_, _) => BeginInvoke(() => EkraniAc(geriDonulecek));
            return kabuk;
        });

    private void IcerigiGoster(EkranKaydi menudekiKayit, Func<IServiceProvider, Control> fabrika, Action<Control>? sonra = null)
    {
        if (_hizmetler is null || _kapaniyor)
        {
            return;
        }
        _bekleyenIstek = new EkranIstegi(menudekiKayit, fabrika, sonra);
        if (_geciyor)
        {
            return;
        }
        _geciyor = true;
        _pencereIsleri.Baslat(GecisleriIsleAsync);
    }

    private async Task GecisleriIsleAsync(CancellationToken iptal)
    {
        try
        {
            while (_bekleyenIstek is { } istek && !_kapaniyor)
            {
                _bekleyenIstek = null;
                await EtkinEkraniKapatAsync();
                if (_bekleyenIstek is not null || _kapaniyor || IsDisposed)
                {
                    continue;
                }
                EkraniOlustur(istek);
            }
        }
        finally
        {
            _geciyor = false;
        }
    }

    private void EkraniOlustur(EkranIstegi istek)
    {
        var kapsam = _hizmetler!.CreateAsyncScope();
        var isler = kapsam.ServiceProvider.GetRequiredService<IsTakipcisi>();
        var baslik = istek.MenudekiKayit.Baslik;
        isler.HataOlustu += (_, bilgi) => HataYoneticisi.IsHatasiniIsle(baslik, bilgi);
        var ekranKapsami = new IsKapsami(kapsam, kapsam.ServiceProvider, isler);
        Control ekranKontrolu;
        try
        {
            ekranKontrolu = istek.Fabrika(kapsam.ServiceProvider);
        }
        catch (Exception hata)
        {
            _pencereIsleri.Baslat(_ => ekranKapsami.KapatAsync());
            HataYoneticisi.Bildir(baslik, hata, this);
            return;
        }

        var oturum = _hizmetler!.GetService<IOturum>();
        DisaAktarmaCubugu.YetkiyiUygula(ekranKontrolu, oturum is null || oturum.YetkisiVarMi(Yetki.DisaAktarma));

        var kap = new EkranKabi(ekranKontrolu) { Dock = DockStyle.Fill };
        _etkinEkran = new EtkinEkran(ekranKapsami, ekranKontrolu, kap);
        menu.SeciliOge = menu.OgeBul(istek.MenudekiKayit);
        if (ekranKontrolu is IYonlendirmeIsteyen yonlendirme)
        {
            yonlendirme.StokAcilmasiIstendi += (_, filtre) => BeginInvoke(() => StokEkraniniAc(filtre));
            yonlendirme.EkranAcilmasiIstendi += (_, ad) => BeginInvoke(() => EkraniAdiylaAc(ad));
        }
        if (ekranKontrolu is IAsistanaSoran soran)
        {
            soran.AciklamaIstendi += (_, istek) => BeginInvoke(() => UyariyiAcikla(istek));
        }
        if (ekranKontrolu is IAltEkranIsteyen altEkranIsteyen)
        {
            var kayit = istek.MenudekiKayit;
            altEkranIsteyen.AltEkranIstendi += (_, tur) => BeginInvoke(() => AltEkraniAc(tur, kayit));
        }
        icerikAlani.Controls.Add(kap);
        AsistaniYerlestir();
        KaydirmaCubuklari.Uygula(ekranKontrolu, _tema?.Etkin.KaranlikMi ?? false);
        ekranKontrolu.Focus();
        if (ekranKontrolu is SiparisVeAlimEkrani siparisVeAlim)
        {
            siparisVeAlim.MalKabulSekmesiniAc();
        }
        istek.Sonra?.Invoke(ekranKontrolu);
    }

    private async Task EtkinEkraniKapatAsync()
    {
        if (_etkinEkran is not { } ekran)
        {
            return;
        }
        _etkinEkran = null;
        icerikAlani.Controls.Remove(ekran.Kap);
        try
        {
            await ekran.Kapsam.Isler.KapatAsync();
            ekran.Kap.Dispose();
        }
        finally
        {
            await ekran.Kapsam.KapatAsync();
        }
    }

    protected override bool ProcessCmdKey(ref Message mesaj, Keys tusKombinasyonu)
    {
        if (tusKombinasyonu == AsistanKisayolu)
        {
            AsistaniAcKapat();
            return true;
        }
        if (tusKombinasyonu == Keys.Escape && _asistan is { Visible: true } asistan && asistan.ContainsFocus)
        {
            AsistaniKapat();
            return true;
        }
        var ekran = _ekranlar.FirstOrDefault(e => e.Kisayol != Keys.None && e.Kisayol == tusKombinasyonu && YetkisiVarMi(e));
        if (ekran is not null)
        {
            EkraniAc(ekran);
            return true;
        }
        if (_etkinEkran?.Kontrol is IEkranKisayollari kisayollar && kisayollar.KisayolIsle(tusKombinasyonu))
        {
            return true;
        }
        return base.ProcessCmdKey(ref mesaj, tusKombinasyonu);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (e.Cancel || _kapanabilir)
        {
            return;
        }
        e.Cancel = true;
        if (_kapaniyor)
        {
            return;
        }
        _kapaniyor = true;
        _ = KapanAsync();
    }

    private async Task<bool> YarimSatisaIzinVerirMiAsync(string baslangic, CancellationToken iptal)
    {
        if (_hizmetler is null || _yarimSatisSoruldu)
        {
            return true;
        }
        var kapsamlar = _hizmetler.GetRequiredService<IServiceScopeFactory>();
        var liste = await YarimSatisUyarisi.GetirAsync(kapsamlar, iptal);
        if (liste.Count == 0)
        {
            _yarimSatisSoruldu = true;
            return true;
        }
        switch (YarimSatisUyarisi.Sor(this, liste, baslangic))
        {
            case YarimSatisKarari.SatisaDon:
                var satisKaydi = _ekranlar.FirstOrDefault(e => e.Baslik == "Perakende satış" && YetkisiVarMi(e));
                if (satisKaydi is not null)
                {
                    var satisId = liste.OrderByDescending(s => s.SonIslemZamani).First().SatisId;
                    IcerigiGoster(satisKaydi, hizmetler => EkranKatalogu.SatisOlustur(hizmetler, satisId));
                }
                return false;
            case YarimSatisKarari.IptalEt:
                await using (var kapsam = _hizmetler.CreateAsyncScope())
                {
                    var sonuc = await YarimSatisUyarisi.IptalEtAsync(kapsam.ServiceProvider, liste, iptal);
                    XtraMessageBox.Show(this, sonuc.Mesaj(), "Yarım kalan satış", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                break;
        }
        _yarimSatisSoruldu = true;
        return true;
    }

    private async Task KapanAsync()
    {
        try
        {
            if (!await YarimSatisaIzinVerirMiAsync("Programı kapatıyorsunuz.", CancellationToken.None))
            {
                _kapaniyor = false;
                return;
            }
        }
        catch (Exception hata)
        {
            HataYoneticisi.Gunluge("Yarım satış denetimi", hata);
        }
        try
        {
            await _pencereIsleri.KapatAsync();
            await EtkinEkraniKapatAsync();
        }
        catch (Exception hata)
        {
            HataYoneticisi.Gunluge("Ana pencere kapanışı", hata);
        }
        _kapanabilir = true;
        if (!IsDisposed)
        {
            Close();
        }
    }
}
