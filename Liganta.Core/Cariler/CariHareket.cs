using Liganta.Core.Urunler;

namespace Liganta.Core.Cariler;

public class CariHareket
{
    public const int AciklamaEnFazlaUzunluk = 500;

    public Guid Id { get; private set; }

    public Guid CariHesapId { get; private set; }

    public CariHareketTuru Tur { get; private set; }

    public decimal Tutar { get; private set; }

    public DateTime Tarih { get; private set; }

    public Guid KullaniciId { get; private set; }

    public string? Aciklama { get; private set; }

    public Guid? SatisId { get; private set; }

    public CariYon Yon => Tur.Yon();

    public decimal Borc => Tur.BorcMu() ? Tutar : 0;

    public decimal Alacak => Tur.BorcMu() ? 0 : Tutar;

    public decimal IsaretliTutar => Tur.Isaret() * Tutar;

    public string TurAdi => Tur.Ad();

    protected CariHareket()
    {
    }

    internal CariHareket(Guid cariHesapId, CariHareketTuru tur, decimal tutar, DateTime tarih, Guid kullaniciId, string? aciklama, Guid? satisId)
    {
        if (cariHesapId == Guid.Empty)
        {
            throw new ArgumentException("Cari hareket bir hesaba bağlı olmalıdır.", nameof(cariHesapId));
        }
        if (!Enum.IsDefined(tur))
        {
            throw new ArgumentOutOfRangeException(nameof(tur), tur, "Tanımsız cari hareket türü.");
        }
        var kurus = Para.Kurusa(tutar);
        if (kurus <= 0 || !Para.SinirdaMi(kurus))
        {
            throw new CariHatasi("Tutar sıfırdan büyük olmalı. Borç ya da alacak hareket türünden anlaşılır.");
        }
        if (kullaniciId == Guid.Empty)
        {
            throw new ArgumentException("Cari hareketi yapan kullanıcı belli olmalıdır.", nameof(kullaniciId));
        }
        if (satisId == Guid.Empty)
        {
            throw new ArgumentException("Satış kimliği boş Guid olamaz; satış yoksa null verilmelidir.", nameof(satisId));
        }
        if (tur.SatisaBagliMi() && satisId is null)
        {
            throw new CariHatasi($"{tur.Ad()} bir satışa bağlı olmalıdır.");
        }
        if (!tur.SatisaBagliMi() && satisId is not null)
        {
            throw new CariHatasi($"{tur.Ad()} bir satışa bağlanamaz.");
        }
        string? temizAciklama = null;
        if (!string.IsNullOrWhiteSpace(aciklama))
        {
            temizAciklama = aciklama.Trim();
            if (temizAciklama.Length > AciklamaEnFazlaUzunluk)
            {
                throw new CariHatasi($"Açıklama en fazla {AciklamaEnFazlaUzunluk} karakter olabilir.");
            }
        }

        Id = Guid.NewGuid();
        CariHesapId = cariHesapId;
        Tur = tur;
        Tutar = kurus;
        Tarih = tarih;
        KullaniciId = kullaniciId;
        Aciklama = temizAciklama;
        SatisId = satisId;
    }

    public override string ToString() => $"{TurAdi} {Para.Metin(Tutar)}";
}
