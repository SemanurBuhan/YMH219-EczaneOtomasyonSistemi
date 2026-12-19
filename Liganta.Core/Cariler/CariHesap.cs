using Liganta.Core.Urunler;

namespace Liganta.Core.Cariler;

public class CariHesap
{
    public const decimal VarsayilanHastaKrediLimiti = 2000m;
    public const int KurumAdiEnAzUzunluk = 2;
    public const int KurumAdiEnFazlaUzunluk = 200;

    private decimal? _krediLimiti;

    public Guid Id { get; private set; }

    public CariHesapTuru Tur { get; private set; }

    public Guid? HastaId { get; private set; }

    public string? KurumAdi { get; private set; }

    public decimal Bakiye { get; private set; }

    public decimal? KrediLimiti
    {
        get => _krediLimiti;
        private set
        {
            if (value is { } limit)
            {
                var kurus = Para.Kurusa(limit);
                if (kurus < 0 || !Para.SinirdaMi(kurus))
                {
                    throw new CariHatasi("Kredi limiti eksi olamaz. Veresiyeyi kapatmak için 0 yazın.");
                }
                _krediLimiti = kurus;
            }
            else
            {
                _krediLimiti = null;
            }
        }
    }

    public DateTime AcilisZamani { get; private set; }

    public bool Aktif { get; private set; }

    public bool BorcluMu => Bakiye > 0;

    public decimal? KalanLimit => KrediLimiti is { } limit ? Math.Max(0, limit - Bakiye) : null;

    protected CariHesap()
    {
    }

    private CariHesap(CariHesapTuru tur, Guid? hastaId, string? kurumAdi, decimal? krediLimiti, DateTime acilisZamani)
    {
        Id = Guid.NewGuid();
        Tur = tur;
        HastaId = hastaId;
        KurumAdi = kurumAdi;
        KrediLimiti = krediLimiti;
        AcilisZamani = acilisZamani;
        Aktif = true;
    }

    public static CariHesap HastaIcin(Guid hastaId, DateTime acilisZamani, decimal krediLimiti = VarsayilanHastaKrediLimiti)
    {
        if (hastaId == Guid.Empty)
        {
            throw new ArgumentException("Hasta hesabı bir hastaya bağlı olmalıdır.", nameof(hastaId));
        }
        return new CariHesap(CariHesapTuru.Hasta, hastaId, null, krediLimiti, acilisZamani);
    }

    public static CariHesap KurumIcin(string kurumAdi, DateTime acilisZamani, decimal? krediLimiti = null) =>
        new(CariHesapTuru.Kurum, null, KurumAdiDogrula(kurumAdi), krediLimiti, acilisZamani);

    public void KrediLimitiDegistir(decimal? yeniLimit)
    {
        if (Tur == CariHesapTuru.Hasta && yeniLimit is null)
        {
            throw new CariHatasi("Hasta hesabında kredi limiti boş bırakılamaz; veresiyeyi kapatmak için 0 yazın.");
        }
        KrediLimiti = yeniLimit;
    }

    public void KurumAdiDegistir(string kurumAdi)
    {
        if (Tur != CariHesapTuru.Kurum)
        {
            throw new CariHatasi("Hasta hesabının adı hasta kartından değişir.");
        }
        KurumAdi = KurumAdiDogrula(kurumAdi);
    }

    public bool BorcYazilabilirMi(decimal tutar) =>
        Aktif && (KrediLimiti is not { } limit || Bakiye + Para.Kurusa(tutar) <= limit);

    public CariHareket HareketEkle(CariHareketTuru tur, decimal tutar, DateTime zaman, Guid kullaniciId, string? aciklama = null, Guid? satisId = null)
    {
        if (!tur.HesapTuruneUygunMu(Tur))
        {
            throw new CariHatasi($"{tur.Ad()} bu hesap türüne ({(Tur == CariHesapTuru.Hasta ? "hasta" : "kurum")}) yazılamaz.");
        }
        var hareket = new CariHareket(Id, tur, tutar, zaman, kullaniciId, aciklama, satisId);
        if (hareket.Tur.BorcMu())
        {
            if (!Aktif)
            {
                throw new CariHatasi("Hesap pasif; yeni borç yazılamaz. Önce hesabı aktifleştirin.");
            }
            if (KrediLimiti is { } limit && Bakiye + hareket.Tutar > limit)
            {
                throw new CariHatasi($"Kredi limiti aşılıyor: limit {Para.Metin(limit)}, mevcut borç {Para.Metin(Bakiye)}, kalan {Para.Metin(KalanLimit ?? 0)}. Kalanı nakit ya da kartla alın veya eczacıdan limit artışı isteyin.");
            }
        }
        else if (hareket.Tutar > Bakiye)
        {
            throw new CariHatasi($"{hareket.TurAdi} borçtan fazla olamaz. Hesabın borcu {Para.Metin(Bakiye)}.");
        }
        Bakiye += hareket.IsaretliTutar;
        return hareket;
    }

    public void Pasiflestir() => Aktif = false;

    public void Aktiflestir() => Aktif = true;

    private static string KurumAdiDogrula(string? kurumAdi)
    {
        var temiz = string.Join(' ', (kurumAdi ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries));
        if (temiz.Length < KurumAdiEnAzUzunluk || temiz.Length > KurumAdiEnFazlaUzunluk)
        {
            throw new CariHatasi($"Kurum adı {KurumAdiEnAzUzunluk}–{KurumAdiEnFazlaUzunluk} karakter olmalı.");
        }
        return temiz;
    }

    public override string ToString() => $"{KurumAdi ?? "Hasta hesabı"} (bakiye {Para.Metin(Bakiye)})";
}
