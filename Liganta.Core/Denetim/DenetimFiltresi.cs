using Liganta.Core.Kimlik;
using Liganta.Core.Zaman;

namespace Liganta.Core.Denetim;

public sealed class DenetimFiltresi
{
    public const int VarsayilanEnFazla = 500;

    public const int EnFazlaSiniri = 10_000;

    public DateTime? Baslangic { get; }

    public DateTime? Bitis { get; }

    public string? KullaniciAdi { get; }

    public DenetimIslemi? Islem { get; }

    public int EnFazla { get; }

    public DenetimFiltresi(
        DateTime? baslangic = null,
        DateTime? bitis = null,
        string? kullaniciAdi = null,
        DenetimIslemi? islem = null,
        int enFazla = VarsayilanEnFazla)
    {
        if (baslangic is { } bas && bitis is { } bit && bit < bas)
        {
            throw new ArgumentException("Bitiş tarihi başlangıç tarihinden önce olamaz.", nameof(bitis));
        }
        if (islem is { } secilen && !Enum.IsDefined(secilen))
        {
            throw new ArgumentOutOfRangeException(nameof(islem), islem, "Tanımsız denetim işlemi.");
        }
        if (enFazla is < 1 or > EnFazlaSiniri)
        {
            throw new ArgumentOutOfRangeException(nameof(enFazla), enFazla, $"Kayıt sayısı 1 ile {EnFazlaSiniri} arasında olmalıdır.");
        }

        Baslangic = baslangic;
        Bitis = bitis;
        var ad = Kullanici.KullaniciAdiNormallestir(kullaniciAdi);
        KullaniciAdi = ad.Length == 0 ? null : ad;
        Islem = islem;
        EnFazla = enFazla;
    }

    public static DenetimFiltresi Tumu { get; } = new();

    public static DenetimFiltresi GunAraligi(
        DateOnly ilkGun,
        DateOnly sonGun,
        string? kullaniciAdi = null,
        DenetimIslemi? islem = null,
        int enFazla = VarsayilanEnFazla) =>
        new(TurkiyeSaati.GunBaslangiciUtc(ilkGun), TurkiyeSaati.GunBaslangiciUtc(sonGun.AddDays(1)), kullaniciAdi, islem, enFazla);

    public bool Uyuyor(DenetimKaydi kayit)
    {
        ArgumentNullException.ThrowIfNull(kayit);
        return (Baslangic is null || kayit.Tarih >= Baslangic)
            && (Bitis is null || kayit.Tarih < Bitis)
            && (KullaniciAdi is null || kayit.KullaniciAdi == KullaniciAdi)
            && (Islem is null || kayit.Islem == Islem);
    }
}
