using DevExpress.XtraEditors;
using Liganta.Core.Sut.Takip;

namespace Liganta.UI.Ekranlar.SutTakibi;

public sealed class AsilMetinPenceresi : OlcumluPencere
{
    public AsilMetinPenceresi(SutDuyurusu duyuru) : base("Asıl metin", 620)
    {
        ArgumentNullException.ThrowIfNull(duyuru);
        EtiketEkle(duyuru.Baslik, FontStyle.Bold);
        EtiketEkle($"{SutDuyuruMetni.KaynakSatiri(duyuru)}. Kaynak numarası {duyuru.KaynakNo}.");
        var metin = new MemoEdit { Text = duyuru.AsilMetin };
        metin.Properties.ReadOnly = true;
        metin.Properties.ScrollBars = ScrollBars.Vertical;
        SatirEkle(metin, _ => Ol(240));
        EtiketEkle(NiteligiAcikla(SutDuyuruMetni.Etiket(duyuru)));
        CancelButton = AcceptButton = DugmeEkle("Kapat", DialogResult.OK);
    }

    private static string NiteligiAcikla(string etiket) => etiket switch
    {
        SutDuyuruMetni.OrnekEtiketi => "Bu bir örnek duyurudur; gerçek Resmî Gazete ya da SGK metni değildir.",
        SutDuyuruMetni.GecmisEtiketi => "Bu geçmiş bir duyurudur; metin kısaltılmıştır, bağlayıcı olan Resmî Gazete'deki metindir.",
        _ => "Bağlayıcı olan yayımlanan asıl metindir."
    };
}
