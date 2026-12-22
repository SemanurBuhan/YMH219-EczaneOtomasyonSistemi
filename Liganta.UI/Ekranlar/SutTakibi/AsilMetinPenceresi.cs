using DevExpress.XtraEditors;
using Liganta.Core.Sut.Takip;

namespace Liganta.UI.Ekranlar.SutTakibi;

public sealed class AsilMetinPenceresi : OlcumluPencere
{
    public AsilMetinPenceresi(SutDuyurusu duyuru) : base("Asıl metin", 620)
    {
        ArgumentNullException.ThrowIfNull(duyuru);
        EtiketEkle(duyuru.Baslik, FontStyle.Bold);
        EtiketEkle($"{duyuru.KaynakAdi}, {SutKuralMetni.Tarih(duyuru.YayinTarihi)}. Kaynak numarası {duyuru.KaynakNo}.");
        var metin = new MemoEdit { Text = duyuru.AsilMetin };
        metin.Properties.ReadOnly = true;
        metin.Properties.ScrollBars = ScrollBars.Vertical;
        SatirEkle(metin, _ => Ol(240));
        EtiketEkle("Bu bir örnek duyurudur; gerçek Resmî Gazete ya da SGK metni değildir.");
        CancelButton = AcceptButton = DugmeEkle("Kapat", DialogResult.OK);
    }
}
