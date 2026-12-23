using System.Data.Common;
using System.Net.Sockets;
using Liganta.Core.Kimlik;

namespace Liganta.Core.Gunluk;

public static class KullaniciHataMesaji
{
    public const string VeritabaniMesaji =
        "Liganta veritabanına ulaşamadı, son işlem kaydedilmemiş olabilir.\n\n" +
        "Yapılacaklar:\n" +
        "1. Birkaç saniye bekleyip aynı ekranı yeniden açın ve işlemi tekrar deneyin.\n" +
        "2. Düzelmezse Liganta'yı kapatıp yeniden açın; veritabanı programla birlikte yeniden başlar.";

    public const string AcilisMesaji =
        "Liganta veritabanını açamadı. Kayıtlarınız silinmedi.\n\n" +
        "Yapılacaklar:\n" +
        "1. \"Yeniden dene\" düğmesine basın.\n" +
        "2. Düzelmezse bilgisayarı yeniden başlatıp Liganta'yı tekrar açın.\n" +
        "3. Yine açılmazsa aşağıdaki ayrıntıyı ve günlük klasörünü destek kişisine iletin.";

    public const string VeritabaniReddettiMesaji =
        "Veritabanı bağlantısı çalışıyor ama işlemi kabul etmedi (hata kodu {0}); kayıtlar arasındaki bir bağ bozulacağı için olabilir.\n\n" +
        "Ekranı yeniden açıp tekrar deneyin. Sorun sürerse günlük dosyasındaki ayrıntıyı eczacıya iletin.";

    public const string BaglantiMesaji =
        "Veritabanı bağlantısı işlem sırasında koptu, son işlem kaydedilmemiş olabilir.\n\n" +
        "Ekranı menüden yeniden açıp işlemi tekrar deneyin. Sorun sürerse Liganta'yı kapatıp yeniden açın.";

    public const string EsZamanlilikMesaji =
        "Bu kaydı siz düzenlerken başka biri değiştirdi. Değişikliğiniz kaydedilmedi.\n\n" +
        "Ekranı yeniden açıp kaydın son halini görün, sonra değişikliğinizi tekrar yapın.";

    public static string Olustur(Exception hata, string? gunlukKlasoru = null)
    {
        ArgumentNullException.ThrowIfNull(hata);
        foreach (var ic in Zincir(hata))
        {
            switch (ic)
            {
                case YetkisizIslemHatasi yetki:
                    return yetki.Message;
                case OturumGecersizHatasi oturum:
                    return oturum.Message;
                case TimeoutException:
                case SocketException:
                case IOException:
                case DbException { SqlState: "57P01" or "57P02" or "57P05" }:
                case DbException { SqlState: { } kod } when kod.StartsWith("08", StringComparison.Ordinal):
                    return BaglantiMesaji;
            }
            if (ic.GetType().Name == "DbUpdateConcurrencyException")
            {
                return EsZamanlilikMesaji;
            }
        }
        if (Zincir(hata).OfType<DbException>().FirstOrDefault(ic => ic.SqlState is { } kod && kod.StartsWith("23", StringComparison.Ordinal)) is { } reddeden)
        {
            return string.Format(System.Globalization.CultureInfo.InvariantCulture, VeritabaniReddettiMesaji, reddeden.SqlState);
        }
        if (Zincir(hata).Any(ic => ic is DbException || ic.GetType().Name is "NpgsqlException" or "PostgresException"))
        {
            return VeritabaniMesaji;
        }
        var yer = string.IsNullOrWhiteSpace(gunlukKlasoru) ? string.Empty : $"\n\nAyrıntı günlük dosyasına yazıldı: {gunlukKlasoru}";
        return "Beklenmeyen bir sorun oldu, son işlem kaydedilmemiş olabilir. Program açık kalıyor.\n\n" +
               "Ekranı menüden yeniden açıp işlemi tekrar deneyin. Sorun tekrarlarsa eczacıya ne yaptığınızı anlatın." + yer;
    }

    private static IEnumerable<Exception> Zincir(Exception hata)
    {
        var sira = 0;
        for (var ic = hata; ic is not null && sira < 16; ic = ic.InnerException, sira++)
        {
            yield return ic;
            if (ic is AggregateException toplu)
            {
                foreach (var alt in toplu.InnerExceptions.Skip(1))
                {
                    yield return alt;
                }
            }
        }
    }
}
