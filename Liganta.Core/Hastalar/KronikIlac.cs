namespace Liganta.Core.Hastalar;

public class KronikIlac
{
    public const int IlacAdiEnAzUzunluk = 2;
    public const int IlacAdiEnFazlaUzunluk = 150;
    public const int EnUzunKullanimGunu = 365;
    public const int OncedenAlimGunu = 15;

    private string _ilacAdi = string.Empty;
    private int _kullanimSuresiGun;

    public Guid Id { get; private set; }

    public Guid HastaId { get; private set; }

    public Guid? UrunId { get; private set; }

    public string IlacAdi
    {
        get => _ilacAdi;
        private set
        {
            var temiz = string.Join(' ', (value ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries));
            if (temiz.Length < IlacAdiEnAzUzunluk)
            {
                throw new HastaHatasi("İlacın adını yazın.");
            }
            if (temiz.Length > IlacAdiEnFazlaUzunluk)
            {
                throw new HastaHatasi($"İlaç adı en fazla {IlacAdiEnFazlaUzunluk} karakter olabilir.");
            }
            _ilacAdi = temiz;
        }
    }

    public DateOnly SonAlimTarihi { get; private set; }

    public int KullanimSuresiGun
    {
        get => _kullanimSuresiGun;
        private set
        {
            if (value is < 1 or > EnUzunKullanimGunu)
            {
                throw new HastaHatasi($"Kullanım süresi 1 ile {EnUzunKullanimGunu} gün arasında olmalı. Kutunun kaç gün yettiğini yazın.");
            }
            _kullanimSuresiGun = value;
        }
    }

    public DateOnly? RaporBitisTarihi { get; private set; }

    public bool Aktif { get; private set; }

    public DateOnly TahminiBitis => SonAlimTarihi.AddDays(KullanimSuresiGun);

    protected KronikIlac()
    {
    }

    public KronikIlac(Guid hastaId, string ilacAdi, Guid? urunId, DateOnly sonAlimTarihi, int kullanimSuresiGun, DateOnly? raporBitisTarihi, DateOnly bugun)
    {
        if (hastaId == Guid.Empty)
        {
            throw new HastaHatasi("İlacın hangi hastaya ait olduğu belli değil.");
        }
        Id = Guid.NewGuid();
        HastaId = hastaId;
        UrunId = urunId;
        IlacAdi = ilacAdi;
        AlimTarihiniDogrula(sonAlimTarihi, bugun);
        SonAlimTarihi = sonAlimTarihi;
        KullanimSuresiGun = kullanimSuresiGun;
        RaporBitisTarihi = raporBitisTarihi;
        Aktif = true;
    }

    public int KalanGun(DateOnly bugun) => TahminiBitis.DayNumber - bugun.DayNumber;

    public bool AlinabilirMi(DateOnly bugun) => KalanGun(bugun) <= OncedenAlimGunu;

    public int? RaporKalanGun(DateOnly bugun) => RaporBitisTarihi is { } bitis ? bitis.DayNumber - bugun.DayNumber : null;

    public void YeniAlimKaydet(DateOnly alimTarihi, int kullanimSuresiGun, DateOnly bugun)
    {
        if (!Aktif)
        {
            throw new HastaHatasi($"{IlacAdi} takibi bırakılmış; önce yeniden başlatın.");
        }
        if (alimTarihi < SonAlimTarihi)
        {
            throw new HastaHatasi("Yeni alım tarihi son alımdan önce olamaz.");
        }
        AlimTarihiniDogrula(alimTarihi, bugun);
        KullanimSuresiGun = kullanimSuresiGun;
        SonAlimTarihi = alimTarihi;
    }

    public void RaporBitisiniGuncelle(DateOnly? raporBitisTarihi) => RaporBitisTarihi = raporBitisTarihi;

    public void TakibiBirak() => Aktif = false;

    public void TakibiBaslat() => Aktif = true;

    private static void AlimTarihiniDogrula(DateOnly alim, DateOnly bugun)
    {
        if (alim > bugun)
        {
            throw new HastaHatasi("Alım tarihi bugünden sonra olamaz.");
        }
    }

    public override string ToString() => IlacAdi;
}
