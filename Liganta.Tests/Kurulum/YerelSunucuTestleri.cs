using System.Net;
using System.Net.Sockets;
using Liganta.Data.YerelSunucu;
using Npgsql;

namespace Liganta.Tests.Kurulum;

public sealed class YerelSunucuTestleri
{
    [Fact]
    public void Sunucu_Kilidi_Islem_Numarasini_Ve_Portu_Okur()
    {
        var kilit = SunucuKilidi.Oku(["4321\r", "C:/veri\r", "1766500000\r", "35433\r", "\r", "127.0.0.1\r"]);

        Assert.Equal(new SunucuKilidi(4321, 35433), kilit);
    }

    [Theory]
    [InlineData("")]
    [InlineData("4321|C:/veri|176650")]
    [InlineData("abc|C:/veri|176650|35432")]
    [InlineData("4321|C:/veri|176650|0")]
    [InlineData("4321|C:/veri|176650|70000")]
    public void Yarim_Ya_Da_Bozuk_Kilit_Dosyasi_Calisan_Sunucu_Sayilmaz(string icerik)
    {
        Assert.Null(SunucuKilidi.Oku(icerik.Split('|')));
    }

    [Fact]
    public void Port_Doluysa_Siradaki_Bos_Port_Secilir()
    {
        Assert.Equal(35434, PortSecici.Sec(35432, 10, p => p >= 35434));
        Assert.Throws<YerelSunucuHatasi>(() => PortSecici.Sec(35432, 3, _ => false));
    }

    [Fact]
    public void Baska_Programin_Dinledigi_Port_Bos_Sayilmaz()
    {
        var dinleyici = new TcpListener(IPAddress.Loopback, 0);
        dinleyici.Start();
        try
        {
            Assert.False(PortSecici.BosMu(((IPEndPoint)dinleyici.LocalEndpoint).Port));
        }
        finally
        {
            dinleyici.Stop();
        }
    }

    [Fact]
    public void Kurulu_Program_Docker_Ve_Standart_PostgreSql_Portlarini_Kullanmaz()
    {
        var portlar = Enumerable.Range(YerelSunucuAyarlari.IlkPort, YerelSunucuAyarlari.DenenecekPortSayisi).ToList();

        Assert.DoesNotContain(5432, portlar);
        Assert.DoesNotContain(5433, portlar);
        Assert.All(portlar, p => Assert.InRange(p, 1024, 49151));
    }

    [Fact]
    public void Baglanti_Cumlesi_Yalnizca_Bu_Bilgisayara_Baglanir()
    {
        var cumle = new NpgsqlConnectionStringBuilder(YerelPostgreSql.BaglantiCumlesi(35432, "a;b=c'd", "liganta"));

        Assert.Equal("127.0.0.1", cumle.Host);
        Assert.Equal("a;b=c'd", cumle.Password);
        Assert.Equal("liganta", cumle.Database);
    }

    [Fact]
    public void Surec_Yalnizca_Kendi_Dosya_Yoluyla_Eslesir()
    {
        var yol = SurecBulucu.DosyaYolu(Environment.ProcessId);

        Assert.Equal(Environment.ProcessPath, yol, ignoreCase: true);
        Assert.True(SurecBulucu.ProgramMi(Environment.ProcessId, yol!));
        Assert.False(SurecBulucu.ProgramMi(Environment.ProcessId, Path.Combine(Path.GetTempPath(), "baska", "postgres.exe")));
        Assert.Equal(0, SurecBulucu.Sonlandir(Path.Combine(Path.GetTempPath(), Path.GetFileName(yol!))));
    }

    [Fact]
    public async Task Veritabani_Dosyalari_Eksikse_Baslatma_Hata_Verir()
    {
        var klasor = Path.Combine(Path.GetTempPath(), "liganta-yok-" + Guid.NewGuid().ToString("N"));
        var sunucu = new YerelPostgreSql(new YerelSunucuAyarlari(klasor, Path.Combine(klasor, "veri"), Path.Combine(klasor, "g.log")));

        await Assert.ThrowsAsync<YerelSunucuHatasi>(() => sunucu.BaslatAsync("parola"));
        Assert.False(Directory.Exists(klasor));
    }
}
