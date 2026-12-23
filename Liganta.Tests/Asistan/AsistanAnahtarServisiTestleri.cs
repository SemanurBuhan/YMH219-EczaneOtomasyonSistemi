using Liganta.Core.Arayuzler;
using Liganta.Core.Asistan;
using Liganta.Core.Kimlik;
using Liganta.Core.Kurulum;
using Liganta.Tests.Sahteler;
using Microsoft.Extensions.AI;

namespace Liganta.Tests.Asistan;

public sealed class AsistanAnahtarServisiTestleri : IDisposable
{
    private const string Ornek = "ornek-anahtar-0123456789-abcdef";

    private readonly string _klasor = Path.Combine(Path.GetTempPath(), "liganta-anahtar-" + Guid.NewGuid().ToString("N"));
    private readonly SirDeposu _depo;
    private int _yenileme;

    public AsistanAnahtarServisiTestleri()
    {
        _depo = new SirDeposu(Path.Combine(_klasor, "sirlar.dat"), new AcikKoruyucu());
    }

    public void Dispose()
    {
        if (Directory.Exists(_klasor))
        {
            Directory.Delete(_klasor, true);
        }
    }

    private AsistanAnahtarServisi Servis(bool yetkili = true) => new(_depo, new TekYetki(yetkili), () => _yenileme++);

    [Fact]
    public void E18_Kaydedilen_Anahtar_Saklanir_Ve_Asistan_Yenilenir()
    {
        Servis().Kaydet(AsistanSaglayicisi.Groq, $"  {Ornek}\r\n");

        Assert.Equal(Ornek, _depo.Getir(SirDeposu.GroqAnahtari));
        Assert.True(Servis().KayitliMi(AsistanSaglayicisi.Groq));
        Assert.False(Servis().KayitliMi(AsistanSaglayicisi.Gemini));
        Assert.Equal(1, _yenileme);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    [InlineData("kisa")]
    [InlineData("iki parça hâlinde yapıştırılmış metin")]
    public void Anahtara_Benzemeyen_Metin_Kaydedilmez_Ve_Mesajda_Gecmez(string? metin)
    {
        var hata = Assert.Throws<AsistanAnahtarHatasi>(() => Servis().Kaydet(AsistanSaglayicisi.Groq, metin));

        Assert.Null(_depo.Getir(SirDeposu.GroqAnahtari));
        Assert.Equal(0, _yenileme);
        if (!string.IsNullOrWhiteSpace(metin))
        {
            Assert.DoesNotContain(metin, hata.Message);
        }
    }

    [Fact]
    public void Silinen_Anahtar_Depodan_Kalkar()
    {
        Servis().Kaydet(AsistanSaglayicisi.Gemini, Ornek);
        Servis().Sil(AsistanSaglayicisi.Gemini);

        Assert.False(Servis().KayitliMi(AsistanSaglayicisi.Gemini));
        Assert.Equal(2, _yenileme);
    }

    [Fact]
    public void Ayar_Yetkisi_Olmayan_Anahtari_Goremez_Degistiremez()
    {
        var servis = Servis(false);

        Assert.Throws<YetkisizIslemHatasi>(() => servis.KayitliMi(AsistanSaglayicisi.Groq));
        Assert.Throws<YetkisizIslemHatasi>(() => servis.Kaydet(AsistanSaglayicisi.Groq, Ornek));
        Assert.Throws<YetkisizIslemHatasi>(() => servis.Sil(AsistanSaglayicisi.Groq));
        Assert.Equal(0, _yenileme);
    }

    [Fact]
    public async Task Anahtar_Sonradan_Girilince_Program_Kapanmadan_Kullanilir()
    {
        using var istemci = new YedekliSohbetIstemcisi(null, null, new AsistanModelAyarlari(), TimeProvider.System);
        ChatMessage[] soru = [new(ChatRole.User, "Merhaba")];
        await Assert.ThrowsAsync<AsistanUlasilamadiHatasi>(() => istemci.GetResponseAsync(soru));
        var ana = new SahteSohbetIstemcisi();
        ana.Yanit("hazır");

        istemci.IstemcileriDegistir(ana, null);

        Assert.True(istemci.AnaVarMi);
        Assert.Equal("hazır", (await istemci.GetResponseAsync(soru)).Text);
    }

    private sealed class AcikKoruyucu : ISirKoruyucu
    {
        public byte[] Koru(byte[] acik) => acik;

        public byte[] Coz(byte[] korunan) => korunan;
    }

    private sealed class TekYetki(bool yetkili) : IYetkiDenetleyici
    {
        public bool YetkisiVarMi(Yetki yetki) => yetkili && yetki == Yetki.Ayarlar;

        public void Gerektir(Yetki yetki)
        {
            if (!YetkisiVarMi(yetki))
            {
                throw new YetkisizIslemHatasi(yetki, true);
            }
        }
    }
}
