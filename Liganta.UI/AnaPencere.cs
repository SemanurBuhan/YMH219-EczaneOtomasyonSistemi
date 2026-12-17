using System.IO;
using DevExpress.XtraBars.Navigation;
using DevExpress.Utils.Svg;
using Liganta.UI.Menu;
using Microsoft.Extensions.DependencyInjection;

namespace Liganta.UI;

public partial class AnaPencere : DevExpress.XtraBars.FluentDesignSystem.FluentDesignForm
{
    private readonly IServiceProvider? _hizmetler;
    private readonly IReadOnlyList<EkranKaydi> _ekranlar;
    private readonly Dictionary<AccordionControlElement, EkranKaydi> _menuEkranlari = [];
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
        KeyPreview = true;
        MenuyuKur();
    }

    private void MenuyuKur()
    {
        menu.Elements.Clear();
        _menuEkranlari.Clear();

        foreach (var grup in Enum.GetValues<EkranGrubu>())
        {
            var grubunEkranlari = _ekranlar.Where(e => e.Grup == grup).ToList();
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
                oge.ImageOptions.SvgImage = SvgImage.FromStream(new MemoryStream(System.Text.Encoding.UTF8.GetBytes(ekran.SvgSimge)));
                oge.Click += MenuOgesiTiklandi;
                _menuEkranlari[oge] = ekran;
                grupOgesi.Elements.Add(oge);
            }

            menu.Elements.Add(grupOgesi);
        }

        menu.Visible = menu.Elements.Count > 0;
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

        _etkinKapsam = kapsam;
        ekranKontrolu.Dock = DockStyle.Fill;
        icerikAlani.Controls.Add(ekranKontrolu);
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
        var ekran = _ekranlar.FirstOrDefault(e => e.Kisayol != Keys.None && e.Kisayol == tusKombinasyonu);
        if (ekran is not null)
        {
            EkraniAc(ekran);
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
