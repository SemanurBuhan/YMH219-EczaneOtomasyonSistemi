using System.Security.Cryptography;
using System.Text;
using Liganta.Core.Arayuzler;
using Liganta.Core.Hastalar;
using Liganta.Core.Kurulum;

namespace Liganta.Tests.Kurulum;

public sealed class SirDeposuTestleri : IDisposable
{
    private readonly string _klasor = Path.Combine(Path.GetTempPath(), "liganta-sir-" + Guid.NewGuid().ToString("N"));

    private string Dosya => Path.Combine(_klasor, "sirlar.dat");

    public void Dispose()
    {
        if (Directory.Exists(_klasor))
        {
            Directory.Delete(_klasor, true);
        }
    }

    private SirDeposu Depo(byte anahtar = 0x5A) => new(Dosya, new XorKoruyucu(anahtar));

    [Fact]
    public void Dosya_Yokken_Deger_Bos_Doner_Ve_Dosya_Olusmaz()
    {
        Assert.Null(Depo().Getir(SirDeposu.GroqAnahtari));
        Assert.False(File.Exists(Dosya));
    }

    [Fact]
    public void Yazilan_Deger_Yeni_Depoda_Okunur_Ve_Dosyada_Acik_Metin_Olarak_Durmaz()
    {
        Depo().Yaz(SirDeposu.GroqAnahtari, "  gizli-deger-123 ");

        Assert.Equal("gizli-deger-123", Depo().Getir(SirDeposu.GroqAnahtari));
        Assert.DoesNotContain("gizli-deger-123", Encoding.Latin1.GetString(File.ReadAllBytes(Dosya)));
    }

    [Fact]
    public void Uretilen_Tc_Anahtari_Kalicidir_Ve_Tc_Sifrelemede_Kullanilabilir()
    {
        var ilk = Depo().GetirYaDaUret(SirDeposu.TcAnahtari);
        var ikinci = Depo().GetirYaDaUret(SirDeposu.TcAnahtari);
        var tc = TcKimlikNo.Olustur("10000000146");

        Assert.Equal(ilk, ikinci);
        Assert.Equal(tc.Deger, TcKoruyucu.Base64Anahtardan(ikinci).Coz(TcKoruyucu.Base64Anahtardan(ilk).Sifrele(tc)).Deger);
        Assert.NotEqual(ilk, Depo().GetirYaDaUret(SirDeposu.VeritabaniParolasi));
    }

    [Fact]
    public void Bos_Deger_Yazmak_Yalnizca_O_Siri_Siler()
    {
        var depo = Depo();
        depo.Yaz(SirDeposu.GroqAnahtari, "a");
        depo.Yaz(SirDeposu.GeminiAnahtari, "b");

        depo.Yaz(SirDeposu.GroqAnahtari, null);

        Assert.Null(Depo().Getir(SirDeposu.GroqAnahtari));
        Assert.Equal("b", Depo().Getir(SirDeposu.GeminiAnahtari));
    }

    [Fact]
    public void Baska_Kullanicinin_Dosyasi_Acilamaz_Ve_Uzerine_Yazilmaz()
    {
        Depo().Yaz(SirDeposu.TcAnahtari, "deger");
        var once = File.ReadAllBytes(Dosya);

        Assert.Equal(SirDeposu.OkunamadiMesaji, Assert.Throws<SirDeposuHatasi>(() => Depo(0x11).Getir(SirDeposu.TcAnahtari)).Message);
        Assert.Throws<SirDeposuHatasi>(() => Depo(0x11).GetirYaDaUret(SirDeposu.TcAnahtari));
        Assert.Equal(once, File.ReadAllBytes(Dosya));
    }

    private sealed class XorKoruyucu(byte anahtar) : ISirKoruyucu
    {
        public byte[] Koru(byte[] acik) => acik.Select(b => (byte)(b ^ anahtar)).Append(anahtar).ToArray();

        public byte[] Coz(byte[] korunan) => korunan[^1] == anahtar
            ? korunan[..^1].Select(b => (byte)(b ^ anahtar)).ToArray()
            : throw new CryptographicException("Anahtar farklı.");
    }
}
