using System.Globalization;

namespace Liganta.Core.Sms;

public static class SmsSablonlari
{
    public const string IptalSatiri = "Bu bildirimleri almak istemiyorsanız IPTAL yazıp yanıtlayın.";

    public const string IptalKelimesi = "IPTAL";

    public const int EnFazlaUzunluk = 480;

    private const string IzinliEczaneIfadesi = "dilediğiniz eczaneden";

    private static readonly string[] YasakliKelimeler = ["eczane", "kampanya", "indirim", "fırsat", "gelin", "uğrayın", "borç", "veresiye"];

    public static string Metin(SmsSablonTuru tur, string adSoyad, DateOnly? tarih)
    {
        if (string.IsNullOrWhiteSpace(adSoyad))
        {
            throw new SmsHatasi("Mesaj için hastanın adı gerekli.");
        }
        var ad = adSoyad.Trim();
        var gun = tarih?.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
        var govde = tur switch
        {
            SmsSablonTuru.RaporBitiyor => $"Sayın {ad}, ilaç kullanım raporunuzun süresi {TarihGerektir(gun)} tarihinde doluyor. Tedavinizin aksamaması için raporunuzu yeniletmek üzere hekiminize başvurabilirsiniz.",
            SmsSablonTuru.IlacBitiyor => $"Sayın {ad}, düzenli kullandığınız ilacınızın {TarihGerektir(gun)} civarında biteceği hesaplandı. Tedavinizin aksamaması için yeni reçetenizi zamanında yazdırabilir, ilacınızı dilediğiniz eczaneden alabilirsiniz.",
            SmsSablonTuru.EmanetHazir => $"Sayın {ad}, sizin için bekletilen ilacınız teslime hazırdır.",
            _ => throw new SmsHatasi("Tanımsız mesaj şablonu.")
        };
        return $"{govde} {IptalSatiri}";
    }

    public static void IcerigiDenetle(string metin, string? eczaneAdi = null)
    {
        if (string.IsNullOrWhiteSpace(metin))
        {
            throw new SmsHatasi("Mesaj boş olamaz.");
        }
        if (metin.Length > EnFazlaUzunluk)
        {
            throw new SmsHatasi($"Mesaj en fazla {EnFazlaUzunluk} karakter olabilir.");
        }
        var kucuk = metin.ToLower(CultureInfo.GetCultureInfo("tr-TR")).Replace(IzinliEczaneIfadesi, string.Empty, StringComparison.Ordinal);
        var ihlal = YasakliKelimeler.FirstOrDefault(k => kucuk.Contains(k, StringComparison.Ordinal));
        if (ihlal is not null)
        {
            throw new SmsHatasi($"Mesajda \"{ihlal}\" geçemez. Hastaya giden mesajda eczane adı, reklam ya da yönlendirme olmaz.");
        }
        if (!string.IsNullOrWhiteSpace(eczaneAdi) && metin.Contains(eczaneAdi.Trim(), StringComparison.CurrentCultureIgnoreCase))
        {
            throw new SmsHatasi("Mesajda eczane adı geçemez. Hastaya giden mesajda eczane adı ya da yönlendirme olmaz.");
        }
    }

    private static string TarihGerektir(string? gun) => gun ?? throw new SmsHatasi("Bu mesaj için bir tarih gerekli.");
}
