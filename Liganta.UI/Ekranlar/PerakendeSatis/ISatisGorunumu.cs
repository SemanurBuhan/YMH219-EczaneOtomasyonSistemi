using Liganta.Core.Satislar;
using Liganta.UI.Ekranlar.ReceteKarsilama;
using Liganta.UI.Ortak;
using Liganta.UI.Tema;

namespace Liganta.UI.Ekranlar.PerakendeSatis;

public interface ISatisGorunumu
{
    void SepetiGoster(SepetGorunumu sepet);

    void MusteriyiGoster(MusteriGorunumu? musteri);

    Guid? MusteriSec(IReadOnlyList<HastaSecenegi> musteriler);

    void DigerSatislariGoster(IReadOnlyList<YarimKalanSatis> satislar);

    void MesajGoster(string mesaj, DurumRengi renk);

    void MesajiTemizle();

    void ParaUstunuGoster(decimal paraUstu);

    void KartBekleniyorGoster(bool bekleniyor, string? aciklama);

    void OkutmayiTemizle();

    void OkutmayaOdaklan();

    Guid? UrunSec(IReadOnlyList<UrunSecenegi> secenekler);

    bool OnayIste(string metin, string onayMetni);

    YarimSatisKarari YarimSatisSor(IReadOnlyList<YarimKalanSatis> satislar);
}
