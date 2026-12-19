using Liganta.Core.Urunler;
namespace Liganta.Core.Satislar;

public class SatisKalemi
{
    public const int UrunAdiEnFazlaUzunluk = 200;

    public const int KdvOraniEnFazla = 100;

    public Guid Id { get; private set; }

    public Guid SatisId { get; private set; }

    public Guid UrunId { get; private set; }

    public string UrunAdi { get; private set; }

    public Guid? KarekodKutuId { get; private set; }

    public int Miktar { get; private set; }

    public decimal BirimFiyat { get; private set; }

    public int KdvOrani { get; private set; }

    public decimal KatilimPayi { get; private set; }

    public decimal Tutar => decimal.Round(Miktar * BirimFiyat, 2, MidpointRounding.AwayFromZero);

    public decimal KdvTutari => decimal.Round(Tutar * KdvOrani / (100m + KdvOrani), 2, MidpointRounding.AwayFromZero);

    public bool KarekodluMu => KarekodKutuId is not null;

    public bool KutuAyrildi { get; private set; }

    internal void KutuAyrildiOlarakIsaretle(bool ayrildi) => KutuAyrildi = ayrildi && KarekodluMu;

    protected SatisKalemi()
    {
        UrunAdi = null!;
    }

    internal SatisKalemi(Guid satisId, Guid urunId, string urunAdi, int miktar, decimal birimFiyat, int kdvOrani, Guid? karekodKutuId, decimal katilimPayi)
    {
        if (urunId == Guid.Empty)
        {
            throw new ArgumentException("Satış kalemi bir ürüne bağlı olmalıdır.", nameof(urunId));
        }
        if (string.IsNullOrWhiteSpace(urunAdi))
        {
            throw new ArgumentException("Ürün adı boş olamaz.", nameof(urunAdi));
        }
        if (karekodKutuId == Guid.Empty)
        {
            throw new ArgumentException("Karekod kutu kimliği boş Guid olamaz; kutu yoksa null verilmelidir.", nameof(karekodKutuId));
        }
        if (karekodKutuId is not null && miktar != 1)
        {
            throw new ArgumentOutOfRangeException(nameof(miktar), miktar, "Karekodlu her kutu ayrı satırdır; miktarı 1 olmalıdır.");
        }
        if (birimFiyat < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(birimFiyat), birimFiyat, "Birim fiyat negatif olamaz.");
        }
        if (kdvOrani is < 0 or > KdvOraniEnFazla)
        {
            throw new ArgumentOutOfRangeException(nameof(kdvOrani), kdvOrani, $"KDV oranı 0 ile {KdvOraniEnFazla} arasında olmalıdır.");
        }
        if (katilimPayi < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(katilimPayi), katilimPayi, "Katılım payı negatif olamaz.");
        }

        Id = Guid.NewGuid();
        SatisId = satisId;
        UrunId = urunId;
        var ad = urunAdi.Trim();
        UrunAdi = ad.Length <= UrunAdiEnFazlaUzunluk ? ad : ad[..UrunAdiEnFazlaUzunluk];
        KarekodKutuId = karekodKutuId;
        Miktar = MiktarDogrula(miktar);
        BirimFiyat = decimal.Round(birimFiyat, 2, MidpointRounding.AwayFromZero);
        KdvOrani = kdvOrani;
        KatilimPayi = decimal.Round(katilimPayi, 2, MidpointRounding.AwayFromZero);
    }

    internal void MiktarDegistir(int yeniMiktar)
    {
        if (KarekodluMu)
        {
            throw new SatisHatasi("Karekodlu kutunun miktarı değiştirilemez. Bir kutu daha satmak için onun karekodunu okutun.");
        }
        Miktar = MiktarDogrula(yeniMiktar);
    }

    public override string ToString() => $"{UrunAdi} x{Miktar} = {Para.Metin(Tutar)}";

    private static int MiktarDogrula(int miktar)
    {
        if (miktar <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(miktar), miktar, "Miktar sıfırdan büyük olmalıdır.");
        }
        return miktar;
    }
}
