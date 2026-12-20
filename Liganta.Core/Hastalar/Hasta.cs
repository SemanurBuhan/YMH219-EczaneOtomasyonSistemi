using Liganta.Core.Zaman;

namespace Liganta.Core.Hastalar;

public class Hasta
{
    public const int AdSoyadEnAzUzunluk = 2;
    public const int AdSoyadEnFazlaUzunluk = 100;
    public const int EnBuyukYas = 130;
    public const string VarsayilanRizaSekli = "İmzalı form";
    public const int RizaSekliEnFazlaUzunluk = 50;

    private string _adSoyad = string.Empty;

    public Guid Id { get; private set; }

    public string AdSoyad
    {
        get => _adSoyad;
        private set
        {
            var temiz = string.Join(' ', (value ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries));
            if (temiz.Length < AdSoyadEnAzUzunluk)
            {
                throw new HastaHatasi("Hastanın adını ve soyadını yazın.");
            }
            if (temiz.Length > AdSoyadEnFazlaUzunluk)
            {
                throw new HastaHatasi($"Ad soyad en fazla {AdSoyadEnFazlaUzunluk} karakter olabilir.");
            }
            _adSoyad = temiz;
        }
    }

    public TcKimlikNo? TcKimlikNo { get; private set; }

    public string? TcOzeti { get; private set; }

    public string? TcSifreli { get; private set; }

    public TelefonNumarasi? Telefon { get; private set; }

    public DateOnly? DogumTarihi { get; private set; }

    public DateTime KayitZamani { get; private set; }

    public DateTime? KvkkRizaZamani { get; private set; }

    public string? KvkkRizaSekli { get; private set; }

    public bool SmsIzni { get; private set; }

    public bool Aktif { get; private set; }

    public bool KvkkRizasiVarMi => KvkkRizaZamani is not null;

    public string KisaAd
    {
        get
        {
            var parcalar = AdSoyad.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return parcalar.Length < 2 ? AdSoyad : $"{string.Join(' ', parcalar[..^1])} {char.ToUpper(parcalar[^1][0], System.Globalization.CultureInfo.GetCultureInfo("tr-TR"))}.";
        }
    }

    protected Hasta()
    {
    }

    public Hasta(string adSoyad, TcKimlikNo? tcKimlikNo, TelefonNumarasi? telefon, DateOnly? dogumTarihi, DateTime kayitZamani)
    {
        Id = Guid.NewGuid();
        KayitZamani = kayitZamani;
        AdSoyad = adSoyad;
        TcKimlikNo = tcKimlikNo;
        Telefon = telefon;
        DogumTarihiAta(dogumTarihi, TurkiyeSaati.Gun(kayitZamani));
        Aktif = true;
    }

    public int? Yas(DateOnly bugun)
    {
        if (DogumTarihi is not { } dogum)
        {
            return null;
        }
        var yas = bugun.Year - dogum.Year;
        return dogum.AddYears(yas) > bugun ? yas - 1 : yas;
    }

    public void BilgileriGuncelle(string adSoyad, TcKimlikNo? tcKimlikNo, TelefonNumarasi? telefon, DateOnly? dogumTarihi, DateOnly bugun)
    {
        AdSoyad = adSoyad;
        TcKimlikNo = tcKimlikNo;
        Telefon = telefon;
        DogumTarihiAta(dogumTarihi, bugun);
        if (telefon is null)
        {
            SmsIzni = false;
        }
    }

    public void KvkkRizasiAl(DateTime zaman, string sekli = VarsayilanRizaSekli)
    {
        if (KvkkRizaZamani is not null)
        {
            return;
        }
        var temiz = string.IsNullOrWhiteSpace(sekli) ? VarsayilanRizaSekli : sekli.Trim();
        if (temiz.Length > RizaSekliEnFazlaUzunluk)
        {
            throw new HastaHatasi($"Onay şekli en fazla {RizaSekliEnFazlaUzunluk} karakter olabilir.");
        }
        KvkkRizaZamani = zaman;
        KvkkRizaSekli = temiz;
    }

    public void SmsIzniDegistir(bool izin)
    {
        if (izin && Telefon is null)
        {
            throw new HastaHatasi("SMS izni için önce hastanın telefonunu girin.");
        }
        if (izin && !KvkkRizasiVarMi)
        {
            throw new HastaHatasi("SMS izni için önce hastanın KVKK onayını alın.");
        }
        SmsIzni = izin;
    }

    public void TcKorumasiAta(string? ozet, string? sifreli)
    {
        if ((ozet is null) != (sifreli is null))
        {
            throw new HastaHatasi("TC özeti ve şifreli TC birlikte verilmeli.");
        }
        TcOzeti = ozet;
        TcSifreli = sifreli;
    }

    public void TcKimlikNoYukle(TcKimlikNo? tc) => TcKimlikNo = tc;

    public void Pasiflestir() => Aktif = false;

    public void Aktiflestir() => Aktif = true;

    private void DogumTarihiAta(DateOnly? dogumTarihi, DateOnly bugun)
    {
        if (dogumTarihi is { } dogum)
        {
            if (dogum > bugun)
            {
                throw new HastaHatasi("Doğum tarihi bugünden sonra olamaz.");
            }
            if (dogum < bugun.AddYears(-EnBuyukYas))
            {
                throw new HastaHatasi($"Doğum tarihi {EnBuyukYas} yıldan eski olamaz; tarihi kontrol edin.");
            }
        }
        DogumTarihi = dogumTarihi;
    }

    public override string ToString() => AdSoyad;
}
