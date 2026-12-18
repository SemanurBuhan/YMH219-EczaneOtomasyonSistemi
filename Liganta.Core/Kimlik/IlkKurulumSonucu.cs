using Liganta.Core.Dogrulama;

namespace Liganta.Core.Kimlik;

public sealed record IlkKurulumSonucu(bool Basarili, string Mesaj, DogrulamaSonucu Hatalar, OturumBilgisi? Oturum)
{
    public static IlkKurulumSonucu Basariyla(OturumBilgisi oturum, string mesaj)
    {
        ArgumentNullException.ThrowIfNull(oturum);
        return new IlkKurulumSonucu(true, mesaj, DogrulamaSonucu.Gecerli(), oturum);
    }

    public static IlkKurulumSonucu Gecersiz(DogrulamaSonucu hatalar) =>
        new(false, "Kurulum tamamlanmadı. Kırmızı işaretli alanları düzeltip tekrar deneyin.", hatalar, null);

    public static IlkKurulumSonucu Reddedildi(string mesaj) =>
        new(false, mesaj, DogrulamaSonucu.TekHata(DogrulamaSonucu.GenelAlan, mesaj), null);
}
