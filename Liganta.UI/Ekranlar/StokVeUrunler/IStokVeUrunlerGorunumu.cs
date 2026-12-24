using Liganta.Core.StokDosyasi;

namespace Liganta.UI.Ekranlar.StokVeUrunler;

public interface IStokVeUrunlerGorunumu
{
    void YukleniyorGoster(bool yukleniyor);

    void SatirlariGoster(IReadOnlyList<UrunSatiri> satirlar, int toplamUrunSayisi, decimal stokDegeri);

    void FiltreSayilariniGoster(int tumu, int miadiYaklasan, int kritik, int tukenen);

    void HataGoster(string mesaj);

    void UrunBilgisiniGoster(UrunSatiri urun);

    void PartileriGoster(string urunAdi, IReadOnlyList<PartiSatiri> partiler);

    void PartiPaneliniTemizle();

    Guid? UrunKartiAc(Guid? urunId);

    void UrunuSec(Guid urunId);

    void UrunKartiDugmeleriniAyarla(bool yetkiVar, string yetkiYokMesaji);

    void AltEkranDugmeleriniAyarla(bool sayimVar, bool fiyatOnayiVar, bool dosyaVar);

    StokDosyasiSonucu? DosyadanYukle();

    void BilgiGoster(string mesaj);
}
