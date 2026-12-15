namespace Liganta.Core.Urunler;

public class IlacDisiUrun : Urun
{
    public const int MarkaEnFazlaUzunluk = 100;

    public UrunKategorisi Kategori { get; private set; }

    public string? Marka { get; private set; }

    public override bool KarekodTakibiGerekir => false;

    public override bool ReceteGerekir => false;

    public override string TurAdi => "İlaç dışı ürün";

    protected IlacDisiUrun()
    {
    }

    public IlacDisiUrun(
        string ad,
        Barkod barkod,
        decimal satisFiyati,
        int kdvOrani,
        int kritikStokSeviyesi,
        UrunKategorisi kategori,
        string? marka = null)
        : base(ad, barkod, satisFiyati, kdvOrani, kritikStokSeviyesi)
    {
        Kategori = KategoriDogrula(kategori);
        Marka = IstegeBagliMetin(marka, MarkaEnFazlaUzunluk, nameof(marka));
    }

    public void KategoriDegistir(UrunKategorisi kategori) => Kategori = KategoriDogrula(kategori);

    public void MarkaBelirle(string? marka) => Marka = IstegeBagliMetin(marka, MarkaEnFazlaUzunluk, nameof(marka));

    private static UrunKategorisi KategoriDogrula(UrunKategorisi kategori)
    {
        if (!Enum.IsDefined(kategori))
        {
            throw new ArgumentOutOfRangeException(nameof(kategori), kategori, "Tanımsız ürün kategorisi.");
        }
        return kategori;
    }
}
