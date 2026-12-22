using DevExpress.XtraEditors;
using Liganta.Core.Sut.Takip;

namespace Liganta.UI.Ekranlar.SutTakibi;

public sealed class KuralHataliPenceresi : OlcumluPencere
{
    public const string UyariMetni = "SUT değişikliği yürürlüktedir ve uyulması gerekir. Burada yalnızca programın hazırladığı kuralın yanlış olduğunu bildirirsiniz. Kural düzeltilene kadar bu ilaçlarda asıl metne göre elle kontrol yapın.";

    private readonly MemoEdit _not = new();

    public KuralHataliPenceresi(string baslik) : base("Kural hatalı", 480)
    {
        EtiketEkle(baslik, FontStyle.Bold);
        EtiketEkle(UyariMetni);
        EtiketEkle("Kuralda neyin yanlış olduğunu kısaca yazın. Not son değişiklikler listesinde ve denetim kaydında saklanır.");
        _not.Properties.MaxLength = SutDuyurusu.HataNotuEnFazlaUzunluk;
        SatirEkle(_not, _ => Ol(84));
        var bildir = DugmeEkle("Kural hatalı", DialogResult.OK);
        var vazgec = DugmeEkle("Vazgeç", DialogResult.Cancel);
        AcceptButton = bildir;
        CancelButton = vazgec;
    }

    public string Not => _not.Text.Trim();

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (DialogResult == DialogResult.OK && Not.Length < SutDuyurusu.HataNotuEnAzUzunluk)
        {
            e.Cancel = !Uyar($"Kuralda neyin yanlış olduğunu en az {SutDuyurusu.HataNotuEnAzUzunluk} karakterle yazın.");
        }
    }
}
