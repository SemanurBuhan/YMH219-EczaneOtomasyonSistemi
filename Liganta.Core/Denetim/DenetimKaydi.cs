using Liganta.Core.Arayuzler;
using Liganta.Core.Kimlik;
using Liganta.Core.Zaman;

namespace Liganta.Core.Denetim;

public class DenetimKaydi
{
    public const int KullaniciAdiEnFazlaUzunluk = 100;

    public const int AciklamaEnFazlaUzunluk = 500;

    public Guid Id { get; private set; }

    public DateTime Tarih { get; private set; }

    public Guid? KullaniciId { get; private set; }

    public string? KullaniciAdi { get; private set; }

    public DenetimIslemi Islem { get; private set; }

    public string? Aciklama { get; private set; }

    public long Sira { get; private set; }

    public string OncekiOzet { get; private set; } = string.Empty;

    public string Ozet { get; private set; } = string.Empty;

    public short OzetSurumu { get; private set; }

    public string IslemAdi => IslemAdiGetir(Islem);

    protected DenetimKaydi()
    {
    }

    public DenetimKaydi(DateTime tarih, DenetimIslemi islem, Guid? kullaniciId, string? kullaniciAdi, string? aciklama = null)
    {
        if (!Enum.IsDefined(islem))
        {
            throw new ArgumentOutOfRangeException(nameof(islem), islem, "Tanımsız denetim işlemi.");
        }
        if (kullaniciId == Guid.Empty)
        {
            throw new ArgumentException("Kullanıcı kimliği boş Guid olamaz; kullanıcı yoksa null verilmelidir.", nameof(kullaniciId));
        }

        Id = Guid.NewGuid();
        Tarih = DenetimZinciri.MikrosaniyeyeYuvarla(tarih);
        Islem = islem;
        KullaniciId = kullaniciId;
        KullaniciAdi = IstegeBagliMetin(kullaniciAdi, KullaniciAdiEnFazlaUzunluk, "Kullanıcı adı", nameof(kullaniciAdi));
        Aciklama = IstegeBagliMetin(aciklama, AciklamaEnFazlaUzunluk, "Açıklama", nameof(aciklama));
    }

    public void ZincireEkle(long sira, string oncekiOzet, IOzetHesaplayici hesaplayici)
    {
        ArgumentNullException.ThrowIfNull(hesaplayici);
        ArgumentException.ThrowIfNullOrWhiteSpace(oncekiOzet);
        ArgumentOutOfRangeException.ThrowIfLessThan(sira, DenetimZinciri.IlkSira);
        if (Ozet.Length > 0)
        {
            throw new InvalidOperationException("Denetim kaydı zincire zaten eklenmiş.");
        }
        Sira = sira;
        OncekiOzet = oncekiOzet;
        OzetSurumu = DenetimZinciri.OzetSurumu;
        Ozet = hesaplayici.Hesapla(DenetimZinciri.OzetMetni(this));
    }

    public static IReadOnlySet<DenetimIslemi> IslemSayilmayanlar { get; } = new HashSet<DenetimIslemi>
    {
        DenetimIslemi.GirisBasarili,
        DenetimIslemi.GirisBasarisiz,
        DenetimIslemi.Cikis,
        DenetimIslemi.ParolaDegistirildi,
        DenetimIslemi.HesapKilitlendi,
        DenetimIslemi.DemoVerisiSifirlandi,
        DenetimIslemi.PasifHesapIslemDenedi,
        DenetimIslemi.AskidakiKutularBirakildi
    };

    public static bool IslemSayilirMi(DenetimIslemi islem) => !IslemSayilmayanlar.Contains(islem);

    public static string IslemAdiGetir(DenetimIslemi islem) => islem switch
    {
        DenetimIslemi.GirisBasarili => "Giriş yapıldı",
        DenetimIslemi.GirisBasarisiz => "Başarısız giriş",
        DenetimIslemi.Cikis => "Çıkış yapıldı",
        DenetimIslemi.FiyatOnaylandi => "Fiyat onaylandı",
        DenetimIslemi.StokSayimiUygulandi => "Stok sayımı uygulandı",
        DenetimIslemi.MalKabulYapildi => "Mal kabul yapıldı",
        DenetimIslemi.UrunEklendi => "Ürün eklendi",
        DenetimIslemi.UrunGuncellendi => "Ürün güncellendi",
        DenetimIslemi.KullaniciEklendi => "Kullanıcı eklendi",
        DenetimIslemi.KullaniciGuncellendi => "Kullanıcı güncellendi",
        DenetimIslemi.KullaniciPasiflestirildi => "Kullanıcı pasifleştirildi",
        DenetimIslemi.KullaniciAktiflestirildi => "Kullanıcı aktifleştirildi",
        DenetimIslemi.ParolaDegistirildi => "Parola değiştirildi",
        DenetimIslemi.AyarDegistirildi => "Ayar değiştirildi",
        DenetimIslemi.IlkKurulumYapildi => "İlk kurulum yapıldı",
        DenetimIslemi.KullaniciSilindi => "Kullanıcı silindi",
        DenetimIslemi.ParolaSifirlandi => "Parola sıfırlandı",
        DenetimIslemi.HesapKilitlendi => "Hesap geçici olarak kilitlendi",
        DenetimIslemi.DemoVerisiSifirlandi => "Demo verisi sıfırlandı",
        DenetimIslemi.SatisTamamlandi => "Satış tamamlandı",
        DenetimIslemi.SatisIptalEdildi => "Satış iptal edildi",
        DenetimIslemi.PasifHesapIslemDenedi => "Pasif hesapla işlem denendi, oturum kapatıldı",
        DenetimIslemi.AskidakiKutularBirakildi => "Askıda kalan kutular stoğa döndü",
        DenetimIslemi.KasaAcildi => "Kasa açıldı",
        DenetimIslemi.KasaHareketiEklendi => "Kasaya hareket yazıldı",
        DenetimIslemi.GunSonuYapildi => "Kasa gün sonu yapıldı",
        DenetimIslemi.CariHesapAcildi => "Cari hesap açıldı",
        DenetimIslemi.CariTahsilatAlindi => "Cari hesaptan tahsilat alındı",
        DenetimIslemi.CariLimitDegistirildi => "Veresiye limiti değiştirildi",
        DenetimIslemi.CariHesapPasiflestirildi => "Cari hesap pasifleştirildi",
        DenetimIslemi.CariHesapAktiflestirildi => "Cari hesap aktifleştirildi",
        DenetimIslemi.VeresiyeYazildi => "Veresiye yazıldı",
        DenetimIslemi.HastaEklendi => "Hasta eklendi",
        DenetimIslemi.HastaGuncellendi => "Hasta bilgisi güncellendi",
        DenetimIslemi.HastaPasiflestirildi => "Hasta pasifleştirildi",
        DenetimIslemi.HastaAktiflestirildi => "Hasta aktifleştirildi",
        DenetimIslemi.SmsIzniDegistirildi => "SMS izni değiştirildi",
        DenetimIslemi.KronikIlacEklendi => "Kronik ilaç eklendi",
        DenetimIslemi.KronikIlacGuncellendi => "Kronik ilaç güncellendi",
        DenetimIslemi.KronikEsikDegistirildi => "Kronik ilaç bitiş eşiği değiştirildi",
        DenetimIslemi.SmsGonderildi => "SMS gönderildi",
        DenetimIslemi.TumVeriDisaAktarildi => "Bütün veri dışa aktarıldı",
        DenetimIslemi.SutDegisikligiOnaylandi => "SUT kuralı onaylandı",
        DenetimIslemi.SutKuraliHataliBulundu => "SUT kuralı hatalı bulundu",
        DenetimIslemi.SutKuraliYenidenIncelemeyeAlindi => "SUT kuralı yeniden incelemeye alındı",
        DenetimIslemi.KesintiKaydedildi => "SGK kesintisi kaydedildi",
        DenetimIslemi.ItsFarkiGiderildi => "İTS farkı giderildi",
        DenetimIslemi.KutuDeaktiveEdildi => "Kutu deaktive edildi",
        DenetimIslemi.BozukKarekodKaydedildi => "Bozuk karekod kaydedildi",
        DenetimIslemi.StokDosyasiYuklendi => "Stok dosyası yüklendi",
        _ => islem.ToString()
    };

    public static string? Kisalt(string? metin, int enFazlaUzunluk)
    {
        if (string.IsNullOrWhiteSpace(metin))
        {
            return null;
        }
        var temiz = metin.Trim();
        return temiz.Length <= enFazlaUzunluk ? temiz : string.Concat(temiz.AsSpan(0, enFazlaUzunluk - 1), "…");
    }

    public override string ToString() => $"{TurkiyeSaati.Yerel(Tarih):dd.MM.yyyy HH:mm} {KullaniciAdi ?? "-"} {IslemAdi}{(Aciklama is null ? string.Empty : ": " + Aciklama)}";

    private static string? IstegeBagliMetin(string? deger, int enFazlaUzunluk, string alanAdi, string parametreAdi)
    {
        if (string.IsNullOrWhiteSpace(deger))
        {
            return null;
        }
        var temiz = deger.Trim();
        if (temiz.Length > enFazlaUzunluk)
        {
            throw new ArgumentException($"{alanAdi} en fazla {enFazlaUzunluk} karakter olabilir.", parametreAdi);
        }
        return temiz;
    }
}
