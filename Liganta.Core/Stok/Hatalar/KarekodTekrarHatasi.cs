namespace Liganta.Core.Stok.Hatalar;

public sealed class KarekodTekrarHatasi : StokHatasi
{
    public string Gtin { get; }

    public string SeriNo { get; }

    public KarekodTekrarHatasi(string gtin, string seriNo)
        : base($"{seriNo} seri numaralı kutu (GTIN {gtin}) zaten stokta. Aynı karekod ikinci kez okutulamaz.")
    {
        Gtin = gtin;
        SeriNo = seriNo;
    }
}
