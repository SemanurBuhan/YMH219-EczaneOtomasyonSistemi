using Liganta.Core.Dogrulama;

namespace Liganta.Core.Kimlik;

public sealed record KullaniciIslemSonucu(bool Basarili, string Mesaj, DogrulamaSonucu Hatalar, Guid? KullaniciId)
{
    public static KullaniciIslemSonucu Basariyla(Guid kullaniciId, string mesaj) =>
        new(true, mesaj, DogrulamaSonucu.Gecerli(), kullaniciId);

    public static KullaniciIslemSonucu Gecersiz(DogrulamaSonucu hatalar) =>
        new(false, "Kaydedilmedi. Kırmızı işaretli alanları düzeltip tekrar deneyin.", hatalar, null);

    public static KullaniciIslemSonucu Reddedildi(string mesaj, Guid? kullaniciId = null) =>
        new(false, mesaj, DogrulamaSonucu.TekHata(DogrulamaSonucu.GenelAlan, mesaj), kullaniciId);
}
