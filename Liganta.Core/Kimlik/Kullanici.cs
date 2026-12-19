using System.Globalization;
using Liganta.Core.Metin;
using Liganta.Core.Zaman;

namespace Liganta.Core.Kimlik;

public class Kullanici
{
    public const int KullaniciAdiEnAzUzunluk = 3;

    public const int KullaniciAdiEnFazlaUzunluk = 30;

    public const int AdSoyadEnFazlaUzunluk = 100;

    public const int ParolaOzetiEnFazlaUzunluk = 200;

    public const int EnFazlaHataliGiris = 5;

    public const int KilitDakikasi = 5;

    public static TimeSpan KilitSuresi { get; } = TimeSpan.FromMinutes(KilitDakikasi);

    public Guid Id { get; private set; }

    public uint Surum { get; private set; }

    public string KullaniciAdi { get; private set; }

    public string AdSoyad { get; private set; }

    public Rol Rol { get; private set; }

    public string ParolaOzeti { get; private set; }

    public bool Aktif { get; private set; }

    public DateTime OlusturmaTarihi { get; private set; }

    public DateTime? SonGirisTarihi { get; private set; }

    public int HataliGirisSayisi { get; private set; }

    public DateTime? KilitBitisZamani { get; private set; }

    public string RolAdi => RolYetkileri.RolAdi(Rol);

    protected Kullanici()
    {
        KullaniciAdi = null!;
        AdSoyad = null!;
        ParolaOzeti = null!;
    }

    public Kullanici(string kullaniciAdi, string adSoyad, Rol rol, string parolaOzeti, DateTime olusturmaTarihi)
    {
        Id = Guid.NewGuid();
        KullaniciAdi = KullaniciAdiDogrula(kullaniciAdi);
        AdSoyad = AdSoyadDogrula(adSoyad);
        Rol = RolDogrula(rol);
        ParolaOzeti = ParolaOzetiDogrula(parolaOzeti);
        Aktif = true;
        OlusturmaTarihi = olusturmaTarihi;
    }

    public bool YetkisiVarMi(Yetki yetki) => Aktif && RolYetkileri.YetkisiVarMi(Rol, yetki);

    public void AdSoyadDegistir(string adSoyad) => AdSoyad = AdSoyadDogrula(adSoyad);

    public void RolDegistir(Rol yeniRol) => Rol = RolDogrula(yeniRol);

    public void ParolaDegistir(string yeniParolaOzeti) => ParolaOzeti = ParolaOzetiDogrula(yeniParolaOzeti);

    public void Pasiflestir() => Aktif = false;

    public void Aktiflestir() => Aktif = true;

    public void GirisKaydet(DateTime girisZamani)
    {
        if (!Aktif)
        {
            throw new InvalidOperationException($"{KullaniciAdi} kullanıcısı pasif; giriş kaydedilemez.");
        }
        if (KilitliMi(girisZamani))
        {
            throw new InvalidOperationException($"{KullaniciAdi} kullanıcısı {TurkiyeSaati.Yerel(KilitBitisZamani):HH:mm} saatine kadar kilitli; giriş kaydedilemez.");
        }
        SonGirisTarihi = girisZamani;
        KilidiAc();
    }

    public bool KilitliMi(DateTime simdi) => KilitBitisZamani is { } bitis && bitis > simdi;

    public TimeSpan KalanKilitSuresi(DateTime simdi) =>
        KilitBitisZamani is { } bitis && bitis > simdi ? bitis - simdi : TimeSpan.Zero;

    public int KalanDenemeHakki(DateTime simdi)
    {
        if (KilitliMi(simdi))
        {
            return 0;
        }
        return KilitSuresiDolduMu(simdi) ? EnFazlaHataliGiris : Math.Max(0, EnFazlaHataliGiris - HataliGirisSayisi);
    }

    public bool HataliGirisKaydet(DateTime simdi)
    {
        if (KilitliMi(simdi))
        {
            return false;
        }
        if (KilitSuresiDolduMu(simdi))
        {
            KilidiAc();
        }
        HataliGirisSayisi++;
        if (HataliGirisSayisi < EnFazlaHataliGiris)
        {
            return false;
        }
        KilitBitisZamani = simdi + KilitSuresi;
        return true;
    }

    public void KilidiAc()
    {
        HataliGirisSayisi = 0;
        KilitBitisZamani = null;
    }

    private bool KilitSuresiDolduMu(DateTime simdi) => KilitBitisZamani is { } bitis && bitis <= simdi;

    public override string ToString() => $"{AdSoyad} ({KullaniciAdi}, {RolAdi})";

    public static string BasHarfleriGetir(string? adSoyad)
    {
        if (string.IsNullOrWhiteSpace(adSoyad))
        {
            return string.Empty;
        }
        var parcalar = adSoyad.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var turkce = CultureInfo.GetCultureInfo("tr-TR");
        var ilk = char.ToUpper(parcalar[0][0], turkce);
        return parcalar.Length == 1
            ? ilk.ToString()
            : string.Concat(ilk, char.ToUpper(parcalar[^1][0], turkce));
    }

    public static string KullaniciAdiNormallestir(string? kullaniciAdi) =>
        string.IsNullOrWhiteSpace(kullaniciAdi) ? string.Empty : TurkceArama.Katla(kullaniciAdi.Trim());

    public static string? KullaniciAdiHatasi(string? kullaniciAdi)
    {
        var ad = KullaniciAdiNormallestir(kullaniciAdi);
        if (ad.Length == 0)
        {
            return "Kullanıcı adı boş. Örneğin ayse.yilmaz biçiminde bir ad yazın.";
        }
        if (ad.Length is < KullaniciAdiEnAzUzunluk or > KullaniciAdiEnFazlaUzunluk)
        {
            return $"Kullanıcı adı {KullaniciAdiEnAzUzunluk} ile {KullaniciAdiEnFazlaUzunluk} karakter arasında olmalı. Örnek: ayse.yilmaz";
        }
        foreach (var karakter in ad)
        {
            if (karakter is not ((>= 'a' and <= 'z') or (>= '0' and <= '9') or '.'))
            {
                return "Kullanıcı adında yalnızca harf, rakam ve nokta olabilir; Türkçe harfler kendiliğinden sadeleşir (ş → s, ı → i). Örnek: ayse.yilmaz";
            }
        }
        if (ad[0] == '.' || ad[^1] == '.' || ad.Contains("..", StringComparison.Ordinal))
        {
            return "Kullanıcı adı nokta ile başlayamaz, bitemez ve iki nokta yan yana olamaz. Örnek: ayse.yilmaz";
        }
        return null;
    }

    private static string KullaniciAdiDogrula(string kullaniciAdi)
    {
        var hata = KullaniciAdiHatasi(kullaniciAdi);
        if (hata is not null)
        {
            throw new ArgumentException(hata, nameof(kullaniciAdi));
        }
        return KullaniciAdiNormallestir(kullaniciAdi);
    }

    public static string? AdSoyadHatasi(string? adSoyad)
    {
        if (string.IsNullOrWhiteSpace(adSoyad))
        {
            return "Ad soyad boş olamaz. Çalışanın adını ve soyadını yazın. Örnek: Ayşe Yılmaz";
        }
        if (adSoyad.Trim().Length > AdSoyadEnFazlaUzunluk)
        {
            return $"Ad soyad en fazla {AdSoyadEnFazlaUzunluk} karakter olabilir.";
        }
        return null;
    }

    private static string AdSoyadDogrula(string adSoyad)
    {
        var hata = AdSoyadHatasi(adSoyad);
        if (hata is not null)
        {
            throw new ArgumentException(hata, nameof(adSoyad));
        }
        return adSoyad.Trim();
    }

    private static Rol RolDogrula(Rol rol)
    {
        if (!Enum.IsDefined(rol))
        {
            throw new ArgumentOutOfRangeException(nameof(rol), rol, "Tanımsız rol.");
        }
        return rol;
    }

    private static string ParolaOzetiDogrula(string parolaOzeti)
    {
        if (!Pbkdf2ParolaOzetleyici.BicimGecerliMi(parolaOzeti) || parolaOzeti.Length > ParolaOzetiEnFazlaUzunluk)
        {
            throw new ArgumentException("Parola özeti geçersiz. Kullanıcıya düz parola verilemez; parola önce IParolaOzetleyici ile özetlenmelidir.", nameof(parolaOzeti));
        }
        return parolaOzeti;
    }
}
