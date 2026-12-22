using DevExpress.XtraEditors;
using Liganta.Core.Sut.Takip;
using Liganta.UI.Tema;

namespace Liganta.UI.Ekranlar.SutTakibi;

public sealed class KesintiOneriKarti : SutKarti
{
    public const string OneriYokMetni = "Henüz tekrar eden kesinti gerekçesi yok. SGK'nın kestiği her reçeteyi gerekçesiyle girin; aynı gerekçe ikinci kez gelince burada kural önerisi çıkar.";

    private readonly LabelControl _baslik = Etiket("Kesintilerden öneri", 12F, FontStyle.Bold);
    private readonly LabelControl _ozet = Etiket(OneriYokMetni);
    private readonly LabelControl _oneri = Etiket();
    private readonly LabelControl _sayi = Etiket();
    private readonly SimpleButton _incele = new() { Text = "Öneriyi incele" };
    private readonly SimpleButton _ekle = new() { Text = "Kesinti ekle" };
    private IReadOnlyList<KuralOnerisi> _oneriler = [];

    public KesintiOneriKarti(bool kesintiGirebilir)
    {
        Name = "KesintiOneriKarti";
        KesintiGirebilir = kesintiGirebilir;
        _incele.Click += (_, _) => InceleIstendi?.Invoke(this, EventArgs.Empty);
        _ekle.Click += (_, _) => EkleIstendi?.Invoke(this, EventArgs.Empty);
        _incele.Visible = false;
        _ekle.Visible = kesintiGirebilir;
        Controls.AddRange([_baslik, _ozet, _oneri, _sayi, _incele, _ekle]);
    }

    public bool KesintiGirebilir { get; }

    public IReadOnlyList<KuralOnerisi> Oneriler => _oneriler;

    public event EventHandler? InceleIstendi;

    public event EventHandler? EkleIstendi;

    public void Goster(IReadOnlyList<KuralOnerisi> oneriler, int kesintiSayisi)
    {
        ArgumentNullException.ThrowIfNull(oneriler);
        _oneriler = oneriler;
        if (oneriler.Count == 0)
        {
            _ozet.Text = OneriYokMetni;
            _oneri.Text = string.Empty;
        }
        else
        {
            var ilk = oneriler[0];
            _ozet.Text = ilk.Ozet;
            _oneri.Text = ilk.Oneri + (oneriler.Count > 1 ? $" ({oneriler.Count - 1} öneri daha var.)" : string.Empty);
        }
        _sayi.Text = $"Son bir yılda {kesintiSayisi} kesinti kaydı var.";
        _incele.Visible = oneriler.Count > 0;
        _oneri.Visible = _oneri.Text.Length > 0;
    }

    public override int Yerlestir(int genislik, bool uygula)
    {
        var ic = Ol(18);
        var icGen = Math.Max(Ol(100), genislik - 2 * ic);
        var y = MetinKoy(_baslik, uygula, ic, ic, icGen) + Ol(8);
        y = MetinKoy(_ozet, uygula, ic, y, icGen) + Ol(4);
        if (_oneri.Text.Length > 0)
        {
            y = MetinKoy(_oneri, uygula, ic, y, icGen) + Ol(4);
        }
        y = MetinKoy(_sayi, uygula, ic, y, icGen) + Ol(12);
        var dugmeler = new List<SimpleButton>();
        if (_oneriler.Count > 0)
        {
            dugmeler.Add(_incele);
        }
        if (KesintiGirebilir)
        {
            dugmeler.Add(_ekle);
        }
        y = DugmeleriDiz(dugmeler, uygula, ic, y, icGen);
        return y + ic;
    }

    public override void RenkleriUygula(TemaPaleti palet)
    {
        ArgumentNullException.ThrowIfNull(palet);
        var zemin = palet.KaranlikMi ? palet.IkinciYuzey : palet.MenuZemini;
        var yazi = palet.KaranlikMi ? palet.Metin : Color.White;
        var ikincil = palet.KaranlikMi ? palet.IkincilMetin : ColorTranslator.FromHtml("#CFE0DA");
        BackColor = zemin;
        CerceveRengi = palet.KaranlikMi ? palet.Asistan : zemin;
        Invalidate();
        Renk(_baslik, palet.KaranlikMi ? palet.Asistan : Color.White, zemin);
        Renk(_ozet, yazi, zemin);
        Renk(_oneri, yazi, zemin);
        Renk(_sayi, ikincil, zemin);
        _incele.Appearance.BackColor = palet.Asistan;
        _incele.Appearance.ForeColor = ColorTranslator.FromHtml("#12332F");
        _incele.Appearance.BorderColor = palet.Asistan;
        _incele.Appearance.Options.UseBackColor = true;
        _incele.Appearance.Options.UseForeColor = true;
        _incele.Appearance.Options.UseBorderColor = true;
        _incele.AppearanceHovered.BackColor = ControlPaint.Light(palet.Asistan, 0.3f);
        _incele.AppearanceHovered.ForeColor = ColorTranslator.FromHtml("#12332F");
        _incele.AppearanceHovered.Options.UseBackColor = true;
        _incele.AppearanceHovered.Options.UseForeColor = true;
        _incele.Appearance.Font = new Font(_incele.Font, FontStyle.Bold);
        _incele.Appearance.Options.UseFont = true;
    }
}
