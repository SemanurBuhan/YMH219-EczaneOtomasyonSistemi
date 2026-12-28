using Liganta.Core.DisSistemler;

namespace Liganta.Core.Asistan;

public static class BaglantiMesaji
{
    public const string MedulaYokMetni = "Reçete karşılamaya devam edebilirsiniz; bağlantı gelince bekleyen reçeteler kendiliğinden gönderilir.";

    public static AsistanYaniti Yanit(IReadOnlyList<BaglantiBilgisi> baglantilar, DisSistemTuru? sistem)
    {
        ArgumentNullException.ThrowIfNull(baglantilar);
        if (sistem is { } aranan)
        {
            return baglantilar.FirstOrDefault(b => b.Sistem == aranan) is { } tek
                ? new AsistanYaniti(TekMetin(tek), YanitKaynagi.ProgramKayitlari)
                : new AsistanYaniti(AsistanSorguYanitlayici.BulunamadiMetni, YanitKaynagi.ProgramKayitlari);
        }
        if (baglantilar.Count == 0)
        {
            return new AsistanYaniti(AsistanSorguYanitlayici.BulunamadiMetni, YanitKaynagi.ProgramKayitlari);
        }
        var medulaYok = baglantilar.Any(b => b.Sistem == DisSistemTuru.Medula && !b.BagliMi);
        return new AsistanYaniti(
            baglantilar.All(b => b.Hal == BaglantiHali.Bagli) ? "Bütün bağlantılar çalışıyor:" : "Bağlantıların şu anki durumu:",
            YanitKaynagi.ProgramKayitlari,
            baglantilar.Select(b => $"{b.Ad}: {b.HalMetni}").ToList(),
            not: medulaYok ? MedulaYokMetni : null);
    }

    private static string TekMetin(BaglantiBilgisi baglanti)
    {
        var metin = baglanti.Hal switch
        {
            BaglantiHali.BaglantiYok => $"Hayır, {YonelmeEki(baglanti)} şu an bağlantı yok.",
            BaglantiHali.YanitVermiyor => $"Hayır, {baglanti.Ad} şu an yanıt vermiyor.",
            BaglantiHali.Reddediyor => $"Evet, {baglanti.Ad} bağlı ama işlemleri reddediyor.",
            _ => $"Evet, {baglanti.Ad} bağlı."
        };
        return baglanti.Sistem == DisSistemTuru.Medula && !baglanti.BagliMi ? $"{metin} {MedulaYokMetni}" : metin;
    }

    private static string YonelmeEki(BaglantiBilgisi baglanti) => baglanti.Sistem switch
    {
        DisSistemTuru.Medula => $"{baglanti.Ad}'ya",
        DisSistemTuru.Its => $"{baglanti.Ad}'ye",
        _ => $"{baglanti.Ad}'a"
    };
}
