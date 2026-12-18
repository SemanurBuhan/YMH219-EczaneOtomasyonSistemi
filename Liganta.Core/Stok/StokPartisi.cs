using Liganta.Core.Stok.Hatalar;
using Liganta.Core.Urunler;
using Liganta.Core.Zaman;

namespace Liganta.Core.Stok;

public class StokPartisi
{
    public const int PartiNoEnFazlaUzunluk = 20;

    public Guid Id { get; private set; }

    public uint Surum { get; private set; }

    public Guid UrunId { get; private set; }

    public string PartiNo { get; private set; }

    public DateOnly SonKullanmaTarihi { get; private set; }

    public int Miktar { get; private set; }

    public decimal AlisFiyati { get; private set; }

    public DateTime GirisTarihi { get; private set; }

    public bool TukendiMi => Miktar == 0;

    protected StokPartisi()
    {
        PartiNo = null!;
    }

    public StokPartisi(Guid urunId, string partiNo, DateOnly sonKullanmaTarihi, int miktar, decimal alisFiyati, DateTime girisTarihi)
    {
        if (urunId == Guid.Empty)
        {
            throw new ArgumentException("Stok partisi bir ürüne bağlı olmalıdır.", nameof(urunId));
        }
        if (miktar < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(miktar), miktar, "Parti miktarı negatif olamaz.");
        }
        if (alisFiyati < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(alisFiyati), alisFiyati, "Alış fiyatı negatif olamaz.");
        }
        if (sonKullanmaTarihi < TurkiyeSaati.Gun(girisTarihi))
        {
            throw new ArgumentException($"Son kullanma tarihi ({sonKullanmaTarihi:dd.MM.yyyy}) giriş tarihinden önce olamaz; miadı geçmiş ürün stoğa alınamaz.", nameof(sonKullanmaTarihi));
        }

        Id = Guid.NewGuid();
        UrunId = urunId;
        PartiNo = PartiNoDogrula(partiNo);
        SonKullanmaTarihi = sonKullanmaTarihi;
        Miktar = miktar;
        AlisFiyati = Para.SinirdaMi(alisFiyati) ? Para.Kurusa(alisFiyati) : throw new ArgumentOutOfRangeException(nameof(alisFiyati), alisFiyati, "Alış fiyatı çok büyük; tutarı kontrol edin.");
        GirisTarihi = girisTarihi;
    }

    public void Ekle(int adet)
    {
        AdetDogrula(adet);
        Miktar = checked(Miktar + adet);
    }

    public void Dus(int adet)
    {
        AdetDogrula(adet);
        if (adet > Miktar)
        {
            throw new YetersizStokHatasi(adet, Miktar, $"{PartiNo} partisi");
        }
        Miktar -= adet;
    }

    public bool MiadiDolmusMu(DateOnly bugun) => SonKullanmaTarihi < bugun;

    public int MiadinaKalanGun(DateOnly bugun) => SonKullanmaTarihi.DayNumber - bugun.DayNumber;

    public override string ToString() => $"{PartiNo} (SKT {SonKullanmaTarihi:dd.MM.yyyy}, {Miktar} adet)";

    private static void AdetDogrula(int adet)
    {
        if (adet <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(adet), adet, "Adet sıfırdan büyük olmalıdır.");
        }
    }

    private static string PartiNoDogrula(string partiNo)
    {
        if (string.IsNullOrWhiteSpace(partiNo))
        {
            throw new ArgumentException("Parti numarası boş olamaz.", nameof(partiNo));
        }
        var temiz = partiNo.Trim();
        if (temiz.Length > PartiNoEnFazlaUzunluk)
        {
            throw new ArgumentException($"Parti numarası en fazla {PartiNoEnFazlaUzunluk} karakter olabilir.", nameof(partiNo));
        }
        return temiz;
    }
}
