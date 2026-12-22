using DevExpress.XtraEditors;

namespace Liganta.UI.Ekranlar.SutTakibi;

public sealed class RetPenceresi : OlcumluPencere
{
    private readonly MemoEdit _neden = new();

    public RetPenceresi(string baslik) : base("Değişikliği reddet", 460)
    {
        EtiketEkle(baslik, FontStyle.Bold);
        EtiketEkle("Neden reddettiğinizi kısaca yazın. Gerekçe son değişiklikler listesinde ve denetim kaydında saklanır; kural reçete kontrolüne girmez.");
        _neden.Properties.MaxLength = 300;
        SatirEkle(_neden, _ => Ol(84));
        var reddet = DugmeEkle("Reddet", DialogResult.OK);
        var vazgec = DugmeEkle("Vazgeç", DialogResult.Cancel);
        AcceptButton = reddet;
        CancelButton = vazgec;
    }

    public string Neden => _neden.Text.Trim();

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (DialogResult == DialogResult.OK && Neden.Length < 3)
        {
            e.Cancel = !Uyar("Ret nedeni en az 3 karakter olmalı.");
        }
    }
}
