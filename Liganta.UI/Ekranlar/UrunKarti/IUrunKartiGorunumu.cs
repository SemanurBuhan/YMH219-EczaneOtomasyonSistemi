using Liganta.Core.Dogrulama;
using Liganta.Core.UrunKarti;

namespace Liganta.UI.Ekranlar.UrunKarti;

public interface IUrunKartiGorunumu
{
    void MesgulGoster(bool mesgul);

    void KartiGoster(UrunKartiBilgisi bilgi, bool yeniUrun, bool fiyatDegistirilebilir);

    UrunKartiBilgisi BilgiOku();

    void DogrulamaGoster(DogrulamaSonucu sonuc);

    void AlanHatasiniTemizle(string alan);

    void GenelHataGoster(string mesaj);

    void KdvOner(int kdvOrani);

    void Kapat(Guid urunId);

    bool OnayIste(string metin, string onayMetni);
}
