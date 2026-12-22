using DevExpress.XtraEditors;
using Liganta.Core.Sut;
using Liganta.Core.Sut.Takip;
using Liganta.UI.Ortak;
using Liganta.UI.Tema;

namespace Liganta.UI.Ekranlar.SutTakibi;

public sealed class KuralOzetKarti : SutKarti
{
    public const string OrnekKuralNotu = "Bütün kurallar örnek kuraldır; gerçek kullanımdan önce güncel SUT metniyle doğrulanır.";

    private readonly LabelControl _baslik = Etiket("Yürürlükteki kurallar", 12F, FontStyle.Bold);
    private readonly (LabelControl Ad, LabelControl Deger)[] _satirlar =
    [
        (Etiket("Toplam kural"), Etiket(stil: FontStyle.Bold)),
        (Etiket("Bu ay değişen"), Etiket(stil: FontStyle.Bold)),
        (Etiket("Riskli ilaç grubu"), Etiket(stil: FontStyle.Bold))
    ];
    private readonly LabelControl _not = Etiket(OrnekKuralNotu);
    private readonly SimpleButton _liste = new() { Text = "Kural listesini aç" };

    public KuralOzetKarti()
    {
        Name = "KuralOzetKarti";
        foreach (var (_, deger) in _satirlar)
        {
            deger.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
            deger.Text = "—";
        }
        _liste.Click += (_, _) => ListeIstendi?.Invoke(this, EventArgs.Empty);
        Controls.Add(_baslik);
        foreach (var (ad, deger) in _satirlar)
        {
            Controls.AddRange([ad, deger]);
        }
        Controls.AddRange([_not, _liste]);
    }

    public event EventHandler? ListeIstendi;

    public void Goster(SutTakipOzeti ozet)
    {
        ArgumentNullException.ThrowIfNull(ozet);
        _satirlar[0].Deger.Text = ozet.ToplamKural.ToString();
        _satirlar[1].Deger.Text = ozet.BuAyDegisen.ToString();
        _satirlar[2].Deger.Text = ozet.RiskliGrupSayisi.ToString();
    }

    public override int Yerlestir(int genislik, bool uygula)
    {
        var ic = Ol(18);
        var icGen = Math.Max(Ol(100), genislik - 2 * ic);
        var y = MetinKoy(_baslik, uygula, ic, ic, icGen) + Ol(8);
        foreach (var (ad, deger) in _satirlar)
        {
            var degerGen = Math.Max(Ol(40), Olcu.Genislik(deger) + Ol(8));
            var adGen = icGen - degerGen - Ol(8);
            var adYuk = Olcu.Yukseklik(ad, adGen);
            Koy(ad, uygula, ic, y, adGen, adYuk);
            Koy(deger, uygula, ic + icGen - degerGen, y, degerGen, Olcu.SatirYuksekligi(Olcu.Yazi(deger)));
            y += Math.Max(adYuk, Olcu.SatirYuksekligi(Olcu.Yazi(deger))) + Ol(4);
        }
        y = MetinKoy(_not, uygula, ic, y + Ol(4), icGen) + Ol(10);
        y = DugmeleriDiz([_liste], uygula, ic, y, icGen);
        return y + ic;
    }

    public override void RenkleriUygula(TemaPaleti palet)
    {
        base.RenkleriUygula(palet);
        Renk(_baslik, palet.Baslik, palet.Yuzey);
        foreach (var (ad, deger) in _satirlar)
        {
            Renk(ad, palet.Metin, palet.Yuzey);
            Renk(deger, palet.Baslik, palet.Yuzey);
        }
        Renk(_not, palet.IkincilMetin, palet.Yuzey);
    }
}
