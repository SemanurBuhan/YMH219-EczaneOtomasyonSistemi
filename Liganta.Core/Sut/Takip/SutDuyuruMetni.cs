using System.Text.RegularExpressions;

namespace Liganta.Core.Sut.Takip;

public static partial class SutDuyuruMetni
{
    public const string GecmisEtiketi = "Geçmiş duyuru";

    public const string OrnekEtiketi = "Örnek duyuru";

    public const string GuncelEtiketi = "SUT duyurusu";

    [GeneratedRegex(@"^RG-(?<sayi>\d+)(-\d+)?$")]
    private static partial Regex ResmiGazeteNoDeseni();

    public static string Etiket(SutDuyurusu duyuru)
    {
        ArgumentNullException.ThrowIfNull(duyuru);
        if (duyuru.AsilMetin.StartsWith(OrnekEtiketi, StringComparison.Ordinal))
        {
            return OrnekEtiketi;
        }
        return duyuru.AsilMetin.StartsWith(GecmisEtiketi, StringComparison.Ordinal) ? GecmisEtiketi : GuncelEtiketi;
    }

    public static string KisaKaynak(SutDuyurusu duyuru)
    {
        ArgumentNullException.ThrowIfNull(duyuru);
        return $"{duyuru.KaynakAdi}, {SutKuralMetni.Tarih(duyuru.YayinTarihi)}";
    }

    public static string KaynakSatiri(SutDuyurusu duyuru)
    {
        var kisa = KisaKaynak(duyuru);
        var no = ResmiGazeteNoDeseni().Match(duyuru.KaynakNo);
        return no.Success ? $"{kisa}, sayı {no.Groups["sayi"].Value}" : kisa;
    }
}
