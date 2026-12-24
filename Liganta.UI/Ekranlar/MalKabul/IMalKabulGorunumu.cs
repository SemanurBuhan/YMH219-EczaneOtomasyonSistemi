using Liganta.Core.MalKabul;

namespace Liganta.UI.Ekranlar.MalKabul;

public interface IMalKabulGorunumu
{
    void SatirEkle(MalKabulSatirKaydi satir);

    void SatirGuncelle(MalKabulSatirKaydi satir);

    void SatirlariGoster(IReadOnlyList<MalKabulSatirKaydi> satirlar);

    void OzetGoster(MalKabulOzeti ozet);

    void HataGoster(string mesaj);

    void BilgiGoster(string mesaj);

    void MesajiTemizle();

    void BitirMesgulGoster(bool mesgul);

    void OkutmayiTemizle();

    void OkutmayaYaz(string karekod, decimal alisFiyati);

    void OkutmayaOdaklan();

    void AlisFiyatinaOdaklan();

    void GirisiKapat(string mesaj);
}
