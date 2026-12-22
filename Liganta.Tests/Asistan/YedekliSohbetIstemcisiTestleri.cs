using System.Net;
using Liganta.Core.Asistan;
using Liganta.Tests.Sahteler;
using Microsoft.Extensions.AI;

namespace Liganta.Tests.Asistan;

public class YedekliSohbetIstemcisiTestleri
{
    private readonly AyarlanabilirSaat _saat = new(new DateTime(2026, 12, 22, 9, 0, 0));
    private readonly SahteSohbetIstemcisi _ana = new();
    private readonly SahteSohbetIstemcisi _yedek = new();

    private static readonly ChatMessage[] Soru = [new(ChatRole.User, "Merhaba")];

    private YedekliSohbetIstemcisi Istemci(int dakikalik = 10, int gunluk = 100, bool anaVar = true, bool yedekVar = true) =>
        new(anaVar ? _ana : null, yedekVar ? _yedek : null,
            new AsistanModelAyarlari(anaZamanAsimi: TimeSpan.FromMilliseconds(200), yedekZamanAsimi: TimeSpan.FromMilliseconds(200), dakikalikSinir: dakikalik, gunlukSinir: gunluk),
            _saat);

    [Fact]
    public async Task Ana_Model_Calisirsa_Yedek_Cagrilmaz()
    {
        _ana.Yanit("ana");
        var istemci = Istemci();

        var yanit = await istemci.GetResponseAsync(Soru);

        Assert.Equal("ana", yanit.Text);
        Assert.Equal(YanitKaynagi.AnaModel, istemci.SonKaynak);
        Assert.Equal(0, _yedek.CagriSayisi);
    }

    [Fact]
    public async Task Sinir_Dolarsa_Yedege_Gecer_Ve_Ana_Bir_Sure_Denenmez()
    {
        _ana.Hata(new HttpRequestException("Too Many Requests", null, HttpStatusCode.TooManyRequests));
        _yedek.Yanit("yedek 1").Yanit("yedek 2");
        var istemci = Istemci();

        var birinci = await istemci.GetResponseAsync(Soru);
        var ikinci = await istemci.GetResponseAsync(Soru);

        Assert.Equal("yedek 1", birinci.Text);
        Assert.Equal("yedek 2", ikinci.Text);
        Assert.Equal(YanitKaynagi.YedekModel, istemci.SonKaynak);
        Assert.Equal(1, _ana.CagriSayisi);
    }

    [Fact]
    public async Task Bekleme_Bitince_Ana_Model_Yeniden_Denenir()
    {
        _ana.Hata(new HttpRequestException("Too Many Requests", null, HttpStatusCode.TooManyRequests)).Yanit("ana döndü");
        _yedek.Yanit("yedek");
        var istemci = Istemci();

        await istemci.GetResponseAsync(Soru);
        _saat.Ilerlet(TimeSpan.FromSeconds(61));
        var yanit = await istemci.GetResponseAsync(Soru);

        Assert.Equal("ana döndü", yanit.Text);
        Assert.Equal(YanitKaynagi.AnaModel, istemci.SonKaynak);
    }

    [Fact]
    public async Task Ana_Model_Gecikirse_Yedege_Gecer()
    {
        _ana.Takil();
        _yedek.Yanit("yedek");
        var istemci = Istemci();

        var yanit = await istemci.GetResponseAsync(Soru);

        Assert.Equal("yedek", yanit.Text);
        Assert.Equal(YanitKaynagi.YedekModel, istemci.SonKaynak);
    }

    [Fact]
    public async Task Dakikalik_Sinir_Asilmadan_Yedege_Gecilir()
    {
        _ana.Varsayilan = (_, _) => Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, "ana")));
        _yedek.Varsayilan = (_, _) => Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, "yedek")));
        var istemci = Istemci(dakikalik: 2, gunluk: 100);

        await istemci.GetResponseAsync(Soru);
        await istemci.GetResponseAsync(Soru);
        var ucuncu = await istemci.GetResponseAsync(Soru);

        Assert.Equal(2, _ana.CagriSayisi);
        Assert.Equal("yedek", ucuncu.Text);
    }

    [Fact]
    public async Task Iki_Model_De_Yanit_Vermezse_Ulasilamadi_Hatasi_Verir()
    {
        _ana.Hata(new HttpRequestException("ağ yok"));
        _yedek.Hata(new HttpRequestException("ağ yok"));

        await Assert.ThrowsAsync<AsistanUlasilamadiHatasi>(() => Istemci().GetResponseAsync(Soru));
    }

    [Fact]
    public async Task Ana_Anahtari_Yoksa_Dogrudan_Yedek_Kullanilir()
    {
        _yedek.Yanit("yedek");
        var istemci = Istemci(anaVar: false);

        var yanit = await istemci.GetResponseAsync(Soru);

        Assert.Equal("yedek", yanit.Text);
        Assert.False(istemci.AnaVarMi);
    }

    [Fact]
    public async Task Kullanici_Iptal_Ederse_Yedege_Gecilmez()
    {
        _ana.Takil();
        using var iptal = new CancellationTokenSource();
        iptal.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Istemci().GetResponseAsync(Soru, cancellationToken: iptal.Token));
        Assert.Equal(0, _yedek.CagriSayisi);
    }

    [Theory]
    [InlineData("Status: 429 (Too Many Requests)", true)]
    [InlineData("Rate limit reached for model", true)]
    [InlineData("Service Unavailable", false)]
    public void Sinir_Hatasi_Mesajdan_Taninir(string mesaj, bool beklenen) =>
        Assert.Equal(beklenen, YedekliSohbetIstemcisi.SinirHatasiMi(new InvalidOperationException(mesaj)));
}
