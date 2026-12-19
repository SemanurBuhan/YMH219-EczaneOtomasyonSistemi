using Liganta.Core.Stok;
using Liganta.Core.Urunler;

namespace Liganta.Core.Kasalar;

public class KasaHareketi
{
    public const int AciklamaEnFazlaUzunluk = 500;

    public Guid Id { get; private set; }

    public Guid KasaOturumuId { get; private set; }

    public KasaHareketTuru Tur { get; private set; }

    public decimal Tutar { get; private set; }

    public DateTime Tarih { get; private set; }

    public Guid KullaniciId { get; private set; }

    public string? Aciklama { get; private set; }

    public Guid? SatisId { get; private set; }

    public Guid? CariHesapId { get; private set; }

    public HareketYonu Yon => Tur.Yon();

    public bool GirisMi => Tur.GirisMi();

    public bool NakitMi => Tur.NakitMi();

    public decimal IsaretliTutar => Tur.Isaret() * Tutar;

    public string TurAdi => Tur.Ad();

    protected KasaHareketi()
    {
    }

    internal KasaHareketi(Guid kasaOturumuId, KasaHareketTuru tur, decimal tutar, DateTime tarih, Guid kullaniciId, string? aciklama, Guid? satisId, Guid? cariHesapId)
    {
        if (kasaOturumuId == Guid.Empty)
        {
            throw new ArgumentException("Kasa hareketi bir kasa gününe bağlı olmalıdır.", nameof(kasaOturumuId));
        }
        if (!Enum.IsDefined(tur))
        {
            throw new ArgumentOutOfRangeException(nameof(tur), tur, "Tanımsız kasa hareket türü.");
        }
        var kurus = Para.Kurusa(tutar);
        if (kurus <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tutar), tutar, "Kasa hareketinin tutarı sıfırdan büyük olmalıdır. Yön hareket türünden çıkar; çıkışlar da artı tutarla yazılır.");
        }
        if (!Para.SinirdaMi(kurus))
        {
            throw new ArgumentOutOfRangeException(nameof(tutar), tutar, "Tutar izin verilen en büyük değeri aşıyor.");
        }
        if (kullaniciId == Guid.Empty)
        {
            throw new ArgumentException("Kasa hareketini yapan kullanıcı belli olmalıdır.", nameof(kullaniciId));
        }
        if (satisId == Guid.Empty || cariHesapId == Guid.Empty)
        {
            throw new ArgumentException("Bağlı kayıt kimliği boş Guid olamaz; bağlı kayıt yoksa null verilmelidir.");
        }
        if (tur.SatisMi() != satisId.HasValue)
        {
            throw new ArgumentException(tur.SatisMi()
                ? "Satıştan gelen kasa hareketi satışa bağlı olmalıdır."
                : "Yalnızca satış hareketleri bir satışa bağlanabilir.", nameof(satisId));
        }
        if (cariHesapId.HasValue && !tur.TahsilatMi())
        {
            throw new ArgumentException("Yalnızca tahsilat hareketleri bir cari hesaba bağlanabilir.", nameof(cariHesapId));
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
        if (tur.AciklamaZorunluMu() && temizAciklama is null)
        {
            throw new KasaHatasi($"{tur.Ad()} için açıklama yazın (ör. \"kargo ücreti\", \"temizlik malzemesi\").");
        }

        Id = Guid.NewGuid();
        KasaOturumuId = kasaOturumuId;
        Tur = tur;
        Tutar = kurus;
        Tarih = tarih;
        KullaniciId = kullaniciId;
        Aciklama = temizAciklama;
        SatisId = satisId;
        CariHesapId = cariHesapId;
    }

    public override string ToString() => $"{TurAdi} {Para.Metin(Tutar)}";
}
