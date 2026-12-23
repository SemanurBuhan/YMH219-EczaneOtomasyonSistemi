using System.Data.Common;
using System.Net.Sockets;
using Liganta.Core.Gunluk;
using Liganta.Core.Kimlik;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Gunluk;

public sealed class HataGunluguTestleri : IDisposable
{
    private readonly string _klasor = Path.Combine(Path.GetTempPath(), "liganta-gunluk-testi-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_klasor))
        {
            Directory.Delete(_klasor, true);
        }
    }

    [Theory]
    [InlineData("Host=localhost;Port=5433;Database=liganta;Username=liganta;Password=Gizli.123", "Gizli.123")]
    [InlineData("bağlantı: Server=db;User Id=sa;Pwd=cokgizli;", "cokgizli")]
    [InlineData("password=abc123 ile bağlanılamadı", "abc123")]
    [InlineData("Parola: Kalfa.2026! yanlış", "Kalfa.2026!")]
    public void Parola_Ve_Baglanti_Dizesi_Gunluk_Metninden_Silinir(string metin, string gizli)
    {
        var temiz = HassasBilgiTemizleyici.Temizle(metin);

        Assert.DoesNotContain(gizli, temiz);
        Assert.Contains("***", temiz);
    }

    [Fact]
    public void Baglanti_Dizesindeki_Sunucu_Ve_Kullanici_Adi_Da_Silinir()
    {
        var temiz = HassasBilgiTemizleyici.Temizle("Host=10.0.0.5;Port=5433;Database=liganta;Username=liganta;Password=x");

        Assert.DoesNotContain("10.0.0.5", temiz);
        Assert.DoesNotContain("Username=liganta", temiz);
    }

    [Theory]
    [InlineData("Hasta 12345678950 bulunamadı", "12345678950")]
    [InlineData("SMS 0532 123 45 67 numarasına gitmedi", "0532 123 45 67")]
    [InlineData("SMS +905321234567 numarasına gitmedi", "+905321234567")]
    [InlineData("e-posta ayse.yilmaz@ornek.com geçersiz", "ayse.yilmaz@ornek.com")]
    public void Tc_Kimlik_Telefon_Ve_E_Posta_Gunluk_Metninden_Silinir(string metin, string hassas)
    {
        Assert.DoesNotContain(hassas, HassasBilgiTemizleyici.Temizle(metin));
    }

    [Fact]
    public void Hassas_Bilgi_Olmayan_Metin_Degismez()
    {
        const string metin = "Npgsql.NpgsqlException: 23505: duplicate key value violates unique constraint \"ix_kullanicilar_kullanici_adi\" at Liganta.Data.Repolar.KullaniciRepository.EkleAsync() satır 42";

        Assert.Equal(metin, HassasBilgiTemizleyici.Temizle(metin));
    }

    [Fact]
    public void Gunluge_Hata_Turu_Mesaj_Ve_Ic_Hata_Yazilir_Parola_Yazilmaz()
    {
        var saat = new SabitSaat(new DateTime(2026, 12, 18, 20, 30, 0));
        var gunluk = new HataGunlugu(_klasor, saat);
        var hata = new InvalidOperationException("Ekran açılamadı", new IOException("Password=Gizli.123 ile bağlanılamadı"));

        gunluk.Yaz("Ana pencere", hata);

        var dosya = Assert.Single(Directory.GetFiles(_klasor));
        Assert.EndsWith("liganta-20261218.log", dosya);
        var icerik = File.ReadAllText(dosya);
        Assert.Contains("Ana pencere", icerik);
        Assert.Contains("System.InvalidOperationException: Ekran açılamadı", icerik);
        Assert.Contains("System.IO.IOException", icerik);
        Assert.DoesNotContain("Gizli.123", icerik);
    }

    [Fact]
    public void Gunluk_Dosyasi_Turkiye_Gunune_Gore_Adlanir_UTC_21_Ertesi_Gun_Sayilir()
    {
        var saat = new SabitSaat(new DateTime(2026, 12, 18, 21, 0, 0, DateTimeKind.Utc));
        new HataGunlugu(_klasor, saat).Yaz("Test", new Exception("x"));

        Assert.EndsWith("liganta-20261219.log", Assert.Single(Directory.GetFiles(_klasor)));
    }

    [Fact]
    public void Gunluk_Klasoru_Yazilamazsa_Uygulama_Cokmez()
    {
        var dosyaYolu = Path.Combine(Path.GetTempPath(), "liganta-dosya-" + Guid.NewGuid().ToString("N"));
        File.WriteAllText(dosyaYolu, "klasör değil");
        try
        {
            var gunluk = new HataGunlugu(dosyaYolu, TimeProvider.System);
            var hata = Record.Exception(() => gunluk.Yaz("Test", new Exception("x")));
            Assert.Null(hata);
        }
        finally
        {
            File.Delete(dosyaYolu);
        }
    }

    [Fact]
    public void Ayni_Anda_Yazan_Iki_Is_Satirlari_Karistirmaz()
    {
        var gunluk = new HataGunlugu(_klasor, TimeProvider.System);

        Parallel.For(0, 200, i => gunluk.Yaz("İş " + i, new Exception("hata " + i)));

        var icerik = File.ReadAllText(Assert.Single(Directory.GetFiles(_klasor)));
        for (var i = 0; i < 200; i++)
        {
            Assert.Contains($"System.Exception: hata {i}{Environment.NewLine}", icerik);
        }
    }

    [Fact]
    public void Veritabani_Hatasinda_Kullaniciya_Ne_Yapacagi_Soylenir()
    {
        var mesaj = KullaniciHataMesaji.Olustur(new SahteVeritabaniHatasi());

        Assert.Contains("veritabanına", mesaj, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("yeniden açın", mesaj);
        Assert.Contains("tekrar deneyin", mesaj);
    }

    [Theory]
    [InlineData(KullaniciHataMesaji.VeritabaniMesaji)]
    [InlineData(KullaniciHataMesaji.BaglantiMesaji)]
    [InlineData(KullaniciHataMesaji.AcilisMesaji)]
    public void E20_Hata_Mesajlarinda_Gelistirici_Terimi_Gecmez(string mesaj)
    {
        Assert.DoesNotContain("Docker", mesaj, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("postgres", mesaj, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("konteyner", mesaj, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Secrets", mesaj, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Baglanti_Kopmasinda_Kullaniciya_Ne_Yapacagi_Soylenir()
    {
        var mesaj = KullaniciHataMesaji.Olustur(new InvalidOperationException("okuma", new SocketException(10054)));

        Assert.Contains("bağlantı", mesaj, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("tekrar deneyin", mesaj);
    }

    [Fact]
    public void Yetki_Hatasinda_Yetkili_Kisiye_Yonlendirilir()
    {
        var mesaj = KullaniciHataMesaji.Olustur(new YetkisizIslemHatasi(Yetki.Ayarlar, true));

        Assert.Contains("eczacı", mesaj, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Beklenmeyen_Hatada_Teknik_Ayrinti_Gosterilmez_Gunluk_Yeri_Soylenir()
    {
        var mesaj = KullaniciHataMesaji.Olustur(new NullReferenceException("Object reference not set"), @"C:\Gunluk");

        Assert.DoesNotContain("Object reference", mesaj);
        Assert.Contains(@"C:\Gunluk", mesaj);
        Assert.Contains("tekrar", mesaj);
    }

    [Theory]
    [InlineData("57P01")]
    [InlineData("57P02")]
    [InlineData("08006")]
    [InlineData("08003")]
    public void Islem_Sirasinda_Sunucu_Baglantiyi_Kapatirsa_Baglanti_Koptu_Mesaji_Verilir(string kod)
    {
        var mesaj = KullaniciHataMesaji.Olustur(new InvalidOperationException("kayıt", new SahteVeritabaniHatasi(kod)));

        Assert.Equal(KullaniciHataMesaji.BaglantiMesaji, mesaj);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("57P03")]
    public void Baglanti_Kurulamazsa_Ya_Da_Baska_Veritabani_Hatasinda_Veritabani_Mesaji_Verilir(string? kod)
    {
        Assert.Equal(KullaniciHataMesaji.VeritabaniMesaji, KullaniciHataMesaji.Olustur(new SahteVeritabaniHatasi(kod)));
    }

    [Fact]
    public void E20_Veritabani_Kaydi_Reddederse_Baglanti_Sorunu_Denmez()
    {
        var mesaj = KullaniciHataMesaji.Olustur(new SahteVeritabaniHatasi("23503"));

        Assert.Contains("23503", mesaj);
        Assert.DoesNotContain("ulaşamadı", mesaj);
    }

    private sealed class SahteVeritabaniHatasi : DbException
    {
        private readonly string? _kod;

        public SahteVeritabaniHatasi(string? kod = null)
            : base("Failed to connect to 127.0.0.1:5433")
        {
            _kod = kod;
        }

        public override string? SqlState => _kod;
    }
}
