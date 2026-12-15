namespace Liganta.Core.Urunler;

public class Ilac : Urun
{
    public const int EtkenMaddeEnFazlaUzunluk = 300;

    public string EtkenMadde { get; private set; }

    public string? AtcKodu { get; private set; }

    public ReceteTuru ReceteTuru { get; private set; }

    public bool Receteli { get; private set; }

    public override bool KarekodTakibiGerekir => true;

    public override bool ReceteGerekir => Receteli || ReceteTuru != ReceteTuru.Normal;

    public override string TurAdi => "İlaç";

    protected Ilac()
    {
        EtkenMadde = null!;
    }

    public Ilac(
        string ad,
        Barkod barkod,
        decimal satisFiyati,
        int kdvOrani,
        int kritikStokSeviyesi,
        string etkenMadde,
        ReceteTuru receteTuru = ReceteTuru.Normal,
        string? atcKodu = null,
        bool receteli = true)
        : base(ad, barkod, satisFiyati, kdvOrani, kritikStokSeviyesi)
    {
        EtkenMadde = EtkenMaddeDogrula(etkenMadde);
        ReceteTuru = ReceteTuruDogrula(receteTuru);
        AtcKodu = AtcKoduDogrula(atcKodu);
        Receteli = receteli;
    }

    public void EtkenMaddeDegistir(string etkenMadde) => EtkenMadde = EtkenMaddeDogrula(etkenMadde);

    public void AtcKoduBelirle(string? atcKodu) => AtcKodu = AtcKoduDogrula(atcKodu);

    public void ReceteTuruBelirle(ReceteTuru receteTuru) => ReceteTuru = ReceteTuruDogrula(receteTuru);

    public void RecetelilikBelirle(bool receteli) => Receteli = receteli;

    public static bool AtcKoduGecerliMi(string? atcKodu)
    {
        if (string.IsNullOrWhiteSpace(atcKodu))
        {
            return false;
        }
        var kod = atcKodu.Trim().ToUpperInvariant();
        if (kod.Length is not (1 or 3 or 4 or 5 or 7))
        {
            return false;
        }
        for (var i = 0; i < kod.Length; i++)
        {
            var harfOlmali = i is 0 or 3 or 4;
            var karakter = kod[i];
            var uygun = harfOlmali ? karakter is >= 'A' and <= 'Z' : karakter is >= '0' and <= '9';
            if (!uygun)
            {
                return false;
            }
        }
        return true;
    }

    private static string EtkenMaddeDogrula(string etkenMadde)
    {
        if (string.IsNullOrWhiteSpace(etkenMadde))
        {
            throw new ArgumentException("Etken madde boş olamaz.", nameof(etkenMadde));
        }
        var temiz = etkenMadde.Trim();
        if (temiz.Length > EtkenMaddeEnFazlaUzunluk)
        {
            throw new ArgumentException($"Etken madde en fazla {EtkenMaddeEnFazlaUzunluk} karakter olabilir.", nameof(etkenMadde));
        }
        return temiz;
    }

    private static string? AtcKoduDogrula(string? atcKodu)
    {
        if (string.IsNullOrWhiteSpace(atcKodu))
        {
            return null;
        }
        if (!AtcKoduGecerliMi(atcKodu))
        {
            throw new ArgumentException($"ATC kodu geçersiz: '{atcKodu.Trim()}'. Örnek biçim: N02BE01.", nameof(atcKodu));
        }
        return atcKodu.Trim().ToUpperInvariant();
    }

    private static ReceteTuru ReceteTuruDogrula(ReceteTuru receteTuru)
    {
        if (!Enum.IsDefined(receteTuru))
        {
            throw new ArgumentOutOfRangeException(nameof(receteTuru), receteTuru, "Tanımsız reçete türü.");
        }
        return receteTuru;
    }
}
