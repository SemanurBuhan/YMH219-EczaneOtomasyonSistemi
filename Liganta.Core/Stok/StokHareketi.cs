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

    public HareketYonu Yon => Tur.Yon();

    public bool GirisMi => Yon == HareketYonu.Giris;

    public int IsaretliMiktar => Tur.Isaret() * Miktar;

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
        if (miktar <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(miktar), miktar, "Stok hareketinin miktarı sıfırdan büyük olmalıdır. Yön hareket türünden çıkar; çıkışlar da artı miktarla yazılır.");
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
}
