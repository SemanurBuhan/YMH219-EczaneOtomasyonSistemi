using DevExpress.XtraBars.Navigation;
using Liganta.Core.Arayuzler;
using Liganta.Core.Kimlik;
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
    private readonly Dictionary<AccordionControlElement, EkranKaydi> _menuEkranlari = [];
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
        _tema = hizmetler?.GetService<TemaYoneticisi>();
        if (_tema is not null)
        {
            _tema.TemaDegisti += (_, _) => MenuRenkleriniUygula();
            MenuRenkleriniUygula();
            _ustCubuk = new UstCubukSunucusu(this, hizmetler!.GetRequiredService<IDurumKaynagi>(), _tema);
            _ustCubuk.KullaniciAdi = KullaniciMetni(hizmetler!.GetService<IOturum>());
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

    private static string? KullaniciMetni(IOturum? oturum) =>
        oturum?.Bilgi is { } bilgi ? $"{bilgi.AdSoyad} ({bilgi.RolAdi})" : null;

    public void SablonuUygula(string html, string css)
    {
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
        var palet = _tema.Etkin;
        var yazi = TemaPaleti.Karanlik.Metin;
        menu.Appearance.AccordionControl.BackColor = palet.MenuZemini;
        menu.Appearance.Item.Normal.ForeColor = yazi;
        menu.Appearance.Item.Hovered.ForeColor = Color.White;
        menu.Appearance.Item.Pressed.ForeColor = Color.White;
        menu.Appearance.Group.Normal.ForeColor = TemaPaleti.Karanlik.IkincilMetin;
        menu.Appearance.Group.Hovered.ForeColor = Color.White;
        menu.Appearance.Hint.ForeColor = TemaPaleti.Karanlik.IkincilMetin;
    }

    private void MenuyuKur()
    {
        menu.Elements.Clear();
        _menuEkranlari.Clear();

        var marka = new AccordionControlElement(ElementStyle.Item) { Text = "LIGANTA" };
        marka.ImageOptions.SvgImage = Simgeler.LigantaSimgesi();
        marka.ImageOptions.SvgImageSize = new Size(28, 28);
        marka.Appearance.Normal.Font = new Font(Font, FontStyle.Bold);
        menu.Elements.Add(marka);

        foreach (var grup in Enum.GetValues<EkranGrubu>())
        {
            var grubunEkranlari = _ekranlar.Where(e => e.Grup == grup && YetkisiVarMi(e)).ToList();
            if (grubunEkranlari.Count == 0)
            {
                continue;
            }

            var grupOgesi = new AccordionControlElement(ElementStyle.Group)
            {
                Text = grup.Baslik(),
                Expanded = true
            };

            foreach (var ekran in grubunEkranlari)
            {
                var oge = new AccordionControlElement(ElementStyle.Item)
                {
                    Text = ekran.Kisayol == Keys.None ? ekran.Baslik : $"{ekran.Baslik}  ({ekran.Kisayol})"
                };
                oge.ImageOptions.SvgImage = Simgeler.MetindenSvg(ekran.SvgSimge);
                oge.Click += MenuOgesiTiklandi;
                _menuEkranlari[oge] = ekran;
                grupOgesi.Elements.Add(oge);
            }

            menu.Elements.Add(grupOgesi);
        }

    }

    private void MenuOgesiTiklandi(object? gonderen, EventArgs e)
    {
        if (gonderen is AccordionControlElement oge && _menuEkranlari.TryGetValue(oge, out var ekran))
        {
            EkraniAc(ekran);
        }
    }

    public void EkraniAc(EkranKaydi ekran)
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
            ekranKontrolu = ekran.Fabrika(kapsam.ServiceProvider);
        }
        catch
        {
            kapsam.Dispose();
            throw;
        }

        var oturum = _hizmetler.GetService<IOturum>();
        DisaAktarmaCubugu.YetkiyiUygula(ekranKontrolu, oturum is null || oturum.YetkisiVarMi(Yetki.DisaAktarma));

        _etkinKapsam = kapsam;
        ekranKontrolu.Dock = DockStyle.Fill;
        icerikAlani.Controls.Add(ekranKontrolu);
        ekranKontrolu.Focus();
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
