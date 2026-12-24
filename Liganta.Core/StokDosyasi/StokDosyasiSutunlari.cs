using Liganta.Core.Metin;

namespace Liganta.Core.StokDosyasi;

public static class StokDosyasiSutunlari
{
    public const string Barkod = "Barkod";
    public const string UrunAdi = "Ürün adı";
    public const string Tur = "Tür";
    public const string EtkenMadde = "Etken madde";
    public const string AtcKodu = "ATC kodu";
    public const string ReceteTuru = "Reçete türü";
    public const string Receteli = "Reçeteli";
    public const string Kategori = "Kategori";
    public const string Marka = "Marka";
    public const string SatisFiyati = "Satış fiyatı";
    public const string Kdv = "KDV";
    public const string KritikStok = "Kritik stok";
    public const string Miktar = "Miktar";
    public const string PartiNo = "Parti no";
    public const string SonKullanma = "Son kullanma tarihi";
    public const string AlisFiyati = "Alış fiyatı";
    public const string SeriNumaralari = "Seri numaraları";

    public static IReadOnlyList<string> Hepsi { get; } =
    [
        Barkod, UrunAdi, Tur, EtkenMadde, AtcKodu, ReceteTuru, Receteli, Kategori, Marka, SatisFiyati, Kdv, KritikStok,
        Miktar, PartiNo, SonKullanma, AlisFiyati, SeriNumaralari
    ];

    public static IReadOnlyList<string> Zorunlular { get; } = [Barkod, UrunAdi, Tur, SatisFiyati, Kdv, Miktar];

    public static string Sadelestir(string baslik)
    {
        ArgumentNullException.ThrowIfNull(baslik);
        return new string(TurkceArama.Katla(baslik).Where(char.IsLetterOrDigit).ToArray());
    }
}
