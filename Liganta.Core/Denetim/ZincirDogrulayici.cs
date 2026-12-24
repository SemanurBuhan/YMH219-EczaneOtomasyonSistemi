using System.Globalization;
using Liganta.Core.Arayuzler;
using Liganta.Core.Zaman;

namespace Liganta.Core.Denetim;

public sealed class ZincirDogrulayici
{
    public const string NeYapmali = "Bu kayda ve sonrasına güvenmeyin; veritabanına kimin eriştiğini araştırın ve son yedekle karşılaştırın.";

    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    private readonly IOzetHesaplayici _hesaplayici;

    public ZincirDogrulayici(IOzetHesaplayici hesaplayici)
    {
        ArgumentNullException.ThrowIfNull(hesaplayici);
        _hesaplayici = hesaplayici;
    }

    public ZincirSonucu Dogrula(IReadOnlyList<DenetimKaydi> kayitlar, IReadOnlyList<GunlukOzet> gunlukOzetler)
    {
        ArgumentNullException.ThrowIfNull(kayitlar);
        ArgumentNullException.ThrowIfNull(gunlukOzetler);
        if (kayitlar.Count == 0)
        {
            return new ZincirSonucu(true, 0, "Henüz işlem kaydı yok.");
        }

        var beklenenSira = DenetimZinciri.IlkSira;
        var beklenenOzet = DenetimZinciri.BaslangicOzeti;
        foreach (var kayit in kayitlar)
        {
            if (kayit.Sira != beklenenSira)
            {
                var eksik = kayit.Sira - beklenenSira;
                return Bozuk(kayitlar.Count, kayit, eksik > 0
                    ? $"{kayit.Sira}. kayıttan önceki {eksik} kayıt silinmiş."
                    : $"{kayit.Sira}. kaydın sırası değiştirilmiş.");
            }
            if (kayit.OncekiOzet != beklenenOzet || kayit.Ozet != _hesaplayici.Hesapla(DenetimZinciri.OzetMetni(kayit)))
            {
                return Bozuk(kayitlar.Count, kayit, $"{kayit.Sira}. kayıt sonradan değiştirilmiş ({Zaman(kayit)}, {kayit.IslemAdi}).");
            }
            beklenenSira++;
            beklenenOzet = kayit.Ozet;
        }

        var ilk = kayitlar[0];
        var ayniZincir = gunlukOzetler.Where(o => o.ZincirBasi == ilk.Ozet).ToList();
        foreach (var gunluk in ayniZincir)
        {
            if (gunluk.Sira < DenetimZinciri.IlkSira || gunluk.Sira > kayitlar.Count)
            {
                return new ZincirSonucu(false, kayitlar.Count, $"{gunluk.Gun.ToString("d MMMM yyyy", Turkce)} gün sonunda {gunluk.Sira} kayıt vardı, şimdi {kayitlar.Count} kayıt var: sondan kayıt silinmiş. {NeYapmali}");
            }
            var kayit = kayitlar[(int)(gunluk.Sira - DenetimZinciri.IlkSira)];
            if (kayit.Ozet != gunluk.Ozet)
            {
                return Bozuk(kayitlar.Count, kayit, $"{kayit.Sira}. kayıt, {gunluk.Gun.ToString("d MMMM yyyy", Turkce)} gün sonunda dosyaya yazılan özetle tutmuyor.");
            }
        }

        var dosya = ayniZincir.Count == 0
            ? "Gün sonu yapılınca son özet ayrıca dosyaya da yazılır."
            : $"Dosyadaki {ayniZincir.Count} günlük özetle de tutuyor.";
        return new ZincirSonucu(true, kayitlar.Count, $"Kayıtlar sağlam: {kayitlar.Count.ToString("N0", Turkce)} kaydın hiçbiri sonradan değiştirilmemiş ya da silinmemiş. {dosya}");
    }

    private static string Zaman(DenetimKaydi kayit) => TurkiyeSaati.Yerel(kayit.Tarih).ToString("dd.MM.yyyy HH:mm", Turkce);

    private static ZincirSonucu Bozuk(int sayi, DenetimKaydi kayit, string neden) => new(false, sayi, $"Kayıtlar bozulmuş: {neden} {NeYapmali}", kayit.Id);
}
