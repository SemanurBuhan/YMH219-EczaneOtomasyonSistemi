namespace Liganta.Core.Stok;

public class StokHareketi
{
    public const int AciklamaEnFazlaUzunluk = 500;

    public Guid Id { get; private set; }

    public Guid UrunId { get; private set; }

    public Guid? StokPartisiId { get; private set; }

    public StokHareketTuru Tur { get; private set; }

    public int Miktar { get; private set; }

    public DateTime Tarih { get; private set; }

    public string? Aciklama { get; private set; }

    public bool GirisMi => Miktar > 0;

    protected StokHareketi()
    {
    }

    public StokHareketi(Guid urunId, Guid? stokPartisiId, StokHareketTuru tur, int miktar, DateTime tarih, string? aciklama = null)
    {
        if (urunId == Guid.Empty)
        {
            throw new ArgumentException("Stok hareketi bir ürüne bağlı olmalıdır.", nameof(urunId));
        }
        if (stokPartisiId == Guid.Empty)
        {
            throw new ArgumentException("Stok partisi kimliği boş Guid olamaz; parti yoksa null verilmelidir.", nameof(stokPartisiId));
        }
        if (!Enum.IsDefined(tur))
        {
            throw new ArgumentOutOfRangeException(nameof(tur), tur, "Tanımsız stok hareket türü.");
        }
        if (miktar == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(miktar), miktar, "Stok hareketinin miktarı sıfır olamaz.");
        }
        var isaret = BeklenenIsaret(tur);
        if (isaret != 0 && Math.Sign(miktar) != isaret)
        {
            var yon = isaret > 0 ? "artı (stoğa giren)" : "eksi (stoktan çıkan)";
            throw new ArgumentException($"{tur} hareketinin miktarı {yon} olmalıdır.", nameof(miktar));
        }
        string? temizAciklama = null;
        if (!string.IsNullOrWhiteSpace(aciklama))
        {
            temizAciklama = aciklama.Trim();
            if (temizAciklama.Length > AciklamaEnFazlaUzunluk)
            {
                throw new ArgumentException($"Açıklama en fazla {AciklamaEnFazlaUzunluk} karakter olabilir.", nameof(aciklama));
            }
        }

        Id = Guid.NewGuid();
        UrunId = urunId;
        StokPartisiId = stokPartisiId;
        Tur = tur;
        Miktar = miktar;
        Tarih = tarih;
        Aciklama = temizAciklama;
    }

    public static int BeklenenIsaret(StokHareketTuru tur) => tur switch
    {
        StokHareketTuru.Giris or StokHareketTuru.Iade => 1,
        StokHareketTuru.Satis or StokHareketTuru.Fire or StokHareketTuru.MiadImha => -1,
        _ => 0
    };
}
