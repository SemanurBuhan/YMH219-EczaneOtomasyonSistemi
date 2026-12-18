using DevExpress.XtraEditors;
using Liganta.Core.Arayuzler;
using Liganta.Core.Kimlik;
using Liganta.UI.Ekranlar.Ayarlar;
using Liganta.UI.Ekranlar.SiparisVeAlim;
using Liganta.UI.Ekranlar.StokVeUrunler;
using Liganta.UI.Kaynaklar;
using Liganta.UI.Menu;
using Liganta.UI.Ortak;
using Liganta.UI.Tema;
using Liganta.UI.UstCubuk;
using Microsoft.Extensions.DependencyInjection;

namespace Liganta.UI;

public partial class AnaPencere : DevExpress.XtraBars.FluentDesignSystem.FluentDesignForm, IUstCubukGorunumu
{
    private readonly IServiceProvider? _hizmetler;
    private readonly IReadOnlyList<EkranKaydi> _ekranlar;
    private readonly TemaYoneticisi? _tema;
    private readonly UstCubukSunucusu? _ustCubuk;
    private AsyncServiceScope? _etkinKapsam;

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
        InitializeComponent();
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? Icon;
        KeyPreview = true;
        MenuyuKur();
        _ = EczaneBilgisiniYukleAsync();
        _tema = hizmetler?.GetService<TemaYoneticisi>();
        if (_tema is not null)
        {
            _tema.TemaDegisti += (_, _) => MenuRenkleriniUygula();
            MenuRenkleriniUygula();
            _ustCubuk = new UstCubukSunucusu(this, hizmetler!.GetRequiredService<IDurumKaynagi>(), _tema);
            _ustCubuk.Yenile();
        }
    }

    private bool YetkisiVarMi(EkranKaydi ekran)
    {
        if (ekran.GerekliYetki is not { } yetki)
        {
            return true;
        }
        var oturum = _hizmetler?.GetService<IOturum>();
        return oturum is null || oturum.YetkisiVarMi(yetki);
    }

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

    private void UstCubukElemanTiklandi(object? gonderen, DevExpress.Utils.Html.DxHtmlElementMouseEventArgs e) =>
        _ustCubuk?.ElemanTiklandi(e.ElementId);

    private void MenuRenkleriniUygula()
    {
        if (_tema is null)
        {
            return;
        }
        menu.Renkler = KenarMenuRenkleri.Uret(_tema.Etkin);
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

    private async void OturumuKapatTiklandi(object? gonderen, EventArgs e)
    {
        if (_hizmetler is not null)
        {
            await using var kapsam = _hizmetler.CreateAsyncScope();
            await kapsam.ServiceProvider.GetRequiredService<IHesapServisi>().OturumuKapatAsync();
        }
        OturumKapatildi = true;
        Close();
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
        using var kapsam = _hizmetler.CreateScope();
        var hizmetler = kapsam.ServiceProvider;
        var pencereler = new KullaniciPencereleri(
            hizmetler.GetRequiredService<TemaYoneticisi>(),
            hizmetler.GetRequiredService<IKullaniciYonetimServisi>(),
            hizmetler.GetRequiredService<IHesapServisi>());
        if (pencereler.KendiParolamiDegistirGoster(this))
        {
            XtraMessageBox.Show(this, "Parolanız değiştirildi. Bir sonraki girişte yeni parolayı kullanın.", "Liganta", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    public void EkraniAc(EkranKaydi ekran) => IcerigiGoster(ekran, ekran.Fabrika);

    private void StokEkraniniAc(StokFiltresi filtre)
    {
        var stok = _ekranlar.FirstOrDefault(e => e.Baslik == "Stok ve ürünler" && YetkisiVarMi(e));
        if (stok is null)
        {
            return;
        }
        EkraniAc(stok);
        if (icerikAlani.Controls.Count > 0 && icerikAlani.Controls[0] is StokVeUrunlerEkrani stokEkrani)
        {
            stokEkrani.FiltreSec(filtre);
        }
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (_ekranlar.FirstOrDefault(k => k.Baslik == "Ana sayfa" && YetkisiVarMi(k)) is { } anaSayfa)
        {
            EkraniAc(anaSayfa);
        }
    }

    private async Task EczaneBilgisiniYukleAsync()
    {
        if (_hizmetler is null)
        {
            return;
        }
        try
        {
            await using var kapsam = _hizmetler.CreateAsyncScope();
            var eczane = await kapsam.ServiceProvider.GetRequiredService<IEczaneBilgisiRepository>().GetirAsync();
            if (eczane is not null && !IsDisposed)
            {
                menu.MarkaBilgisiniAyarla(eczane.Ad, eczane.KonumMetni);
            }
        }
        catch (Exception)
        {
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

    private void IcerigiGoster(EkranKaydi menudekiKayit, Func<IServiceProvider, Control> fabrika)
    {
        if (_hizmetler is null)
        {
            return;
        }

        EtkinEkraniKapat();

        var kapsam = _hizmetler.CreateAsyncScope();
        Control ekranKontrolu;
        try
        {
            ekranKontrolu = fabrika(kapsam.ServiceProvider);
        }
        catch
        {
            kapsam.Dispose();
            throw;
        }

        var oturum = _hizmetler.GetService<IOturum>();
        DisaAktarmaCubugu.YetkiyiUygula(ekranKontrolu, oturum is null || oturum.YetkisiVarMi(Yetki.DisaAktarma));

        _etkinKapsam = kapsam;
        menu.SeciliOge = menu.OgeBul(menudekiKayit);
        if (ekranKontrolu is IYonlendirmeIsteyen yonlendirme)
        {
            yonlendirme.StokAcilmasiIstendi += (_, filtre) => BeginInvoke(() => StokEkraniniAc(filtre));
        }
        if (ekranKontrolu is IAltEkranIsteyen altEkranIsteyen)
        {
            altEkranIsteyen.AltEkranIstendi += (_, tur) => BeginInvoke(() => AltEkraniAc(tur, menudekiKayit));
        }
        ekranKontrolu.Dock = DockStyle.Fill;
        icerikAlani.Controls.Add(ekranKontrolu);
        ekranKontrolu.Focus();
        if (ekranKontrolu is SiparisVeAlimEkrani siparisVeAlim)
        {
            siparisVeAlim.MalKabulSekmesiniAc();
        }
    }

    private void EtkinEkraniKapat()
    {
        foreach (Control kontrol in icerikAlani.Controls.Cast<Control>().ToList())
        {
            icerikAlani.Controls.Remove(kontrol);
            kontrol.Dispose();
        }
        _etkinKapsam?.Dispose();
        _etkinKapsam = null;
    }

    protected override bool ProcessCmdKey(ref Message mesaj, Keys tusKombinasyonu)
    {
        var ekran = _ekranlar.FirstOrDefault(e => e.Kisayol != Keys.None && e.Kisayol == tusKombinasyonu && YetkisiVarMi(e));
        if (ekran is not null)
        {
            EkraniAc(ekran);
            return true;
        }
        if (icerikAlani.Controls.Count > 0 && icerikAlani.Controls[0] is IEkranKisayollari kisayollar && kisayollar.KisayolIsle(tusKombinasyonu))
        {
            return true;
        }
        return base.ProcessCmdKey(ref mesaj, tusKombinasyonu);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        EtkinEkraniKapat();
        base.OnFormClosed(e);
    }
}
