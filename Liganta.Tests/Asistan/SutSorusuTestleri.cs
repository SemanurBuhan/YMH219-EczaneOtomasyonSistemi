using Liganta.Core.Arayuzler;
using Liganta.Core.Asistan;
using Liganta.Core.DisSistemler;
using Liganta.Core.Kimlik;
using Liganta.Core.Sut.Takip;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Asistan;

public class SutSorusuTestleri
{
    private static readonly DateTime Simdi = new(2026, 12, 28, 6, 0, 0, DateTimeKind.Utc);

    private readonly SahteAsistanSorgulari _sorgular = new();
    private readonly SahteSohbetIstemcisi _istemci = new();
    private readonly AsistanSohbeti _sohbet = new();

    private AsistanServisi Servis(Rol rol = Rol.Eczaci, SutOzetDeposu? ozetler = null) =>
        new(_istemci, _sorgular, new SabitSaat(Simdi), new OturumYetkiDenetleyicisi(KimlikYardimcisi.OturumAc(rol)), ozetler);

    private static async Task<List<SutDuyurusu>> DuyurularAsync(bool hepsi = false)
    {
        var kaynak = new GecmisSutDuyuruKaynagi(new Random(1));
        var gun = new DateOnly(2026, 12, 28);
        var taslaklar = (await kaynak.DuyurulariGetirAsync(gun)).ToList();
        if (hepsi)
        {
            taslaklar.AddRange(await kaynak.SiradakileriGetirAsync(gun));
        }
        return taslaklar.Select(t => new SutDuyurusu(t, Guid.NewGuid(), null, Simdi)).ToList();
    }

    [Theory]
    [InlineData("sut güncellendi mi")]
    [InlineData("SUT güncellendi mi?")]
    [InlineData("sut değişti mi")]
    [InlineData("yeni sut var mı")]
    [InlineData("sut'ta ne değişti")]
    [InlineData("SUT’ta ne değişti?")]
    [InlineData("bugün resmî gazetede sut var mı")]
    [InlineData("bugün resmi gazetede sut var mı?")]
    [InlineData("sgk yeni duyuru yayımladı mı")]
    [InlineData("SGK yeni duyuru yayımladı mı?")]
    [InlineData("sut değişiklikleri nelerdir")]
    [InlineData("yeni sut duyurusu resmî gazetede yayımlandı mı")]
    public async Task E02_Sut_Degisikligi_Sorusu_Bekleyenleri_Yazar(string soru)
    {
        _sorgular.SutDuyurulari.AddRange((await DuyurularAsync()).Where(d => d.KaynakNo.StartsWith("RG-", StringComparison.Ordinal)));

        var yanit = await Servis().SorAsync(soru, _sohbet);

        Assert.Equal("Onayınızı bekleyen 2 SUT değişikliği var.", yanit.Metin);
        Assert.Equal(2, yanit.Maddeler.Count);
        Assert.All(yanit.Maddeler, m => Assert.EndsWith("(Resmî Gazete, 12 Aralık 2026)", m, StringComparison.Ordinal));
        Assert.Equal("Geçmiş duyuru. Onaylayana kadar reçete kontrolüne girmez.", yanit.Not);
        Assert.Equal(ProgramEkrani.SutTakibi, yanit.Hedef);
        Assert.Equal("Programın hazır özeti", yanit.KaynakMetni);
        Assert.DoesNotContain("bugün", yanit.SohbetMetni, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, _istemci.CagriSayisi);
    }

    [Theory]
    [InlineData("SUT nedir")]
    [InlineData("sut")]
    [InlineData("SUT ne demek")]
    [InlineData("Sağlık Uygulama Tebliği nedir?")]
    public async Task Tanim_Sorusu_Sozlukten_Gelir(string soru)
    {
        _sorgular.SutDuyurulari.AddRange(await DuyurularAsync());

        var yanit = await Servis().SorAsync(soru, _sohbet);

        Assert.Equal(YanitKaynagi.Sozluk, yanit.Kaynak);
        Assert.StartsWith(EczaneSozlugu.SutTerimi, yanit.Metin, StringComparison.Ordinal);
        Assert.Equal(ProgramEkrani.SutTakibi, yanit.Hedef);
    }

    [Theory]
    [InlineData("yeni süt var mı")]
    [InlineData("sütun değişti mi")]
    [InlineData("sut uyarısı çıktı")]
    [InlineData("yeni reçete geldi mi")]
    [InlineData("sgk ödemesi geldi mi")]
    [InlineData("its çalışıyor mu")]
    public void Baska_Sorular_Sut_Sorgusuna_Gitmez(string soru) =>
        Assert.NotEqual(HazirSorgu.SutDegisiklikleri, YerelSorguEslestirici.Eslestir(soru)?.Istek.Sorgu);

    [Fact]
    public async Task Nasil_Sorusu_Rehbere_Gider()
    {
        var yanit = await Servis().SorAsync("SUT değişikliğini nasıl onaylarım?", _sohbet);

        Assert.Equal(YanitKaynagi.HazirRehber, yanit.Kaynak);
        Assert.Equal(ProgramEkrani.SutTakibi, yanit.Hedef);
    }

    [Theory]
    [InlineData(Rol.Kalfa)]
    [InlineData(Rol.Muhasebeci)]
    public async Task Yetkisi_Olmayana_Sut_Degisikligi_Soylenmez(Rol rol)
    {
        _sorgular.SutDuyurulari.AddRange(await DuyurularAsync());

        var yanit = await Servis(rol).SorAsync("sut güncellendi mi", _sohbet);

        Assert.Equal(AsistanSorguYanitlayici.YetkiYokMetni, yanit.Metin);
        Assert.DoesNotContain(nameof(IAsistanSorgulari.SutDuyurulariAsync), _sorgular.Cagrilar);
    }

    [Fact]
    public async Task Yapay_Zeka_Ozeti_Hazirsa_O_Yazilir_Kaynagi_Belirtilir()
    {
        var duyurular = await DuyurularAsync();
        _sorgular.SutDuyurulari.AddRange(duyurular);
        var depo = new SutOzetDeposu((d, _) => Task.FromResult(new SutOzeti($"{d.Baslik} özeti.", true)));
        await depo.HazirlaAsync(duyurular.Take(1));

        var karisik = await Servis(ozetler: depo).SorAsync("sut güncellendi mi", _sohbet);
        await depo.HazirlaAsync(duyurular);
        var hepsi = await Servis(ozetler: depo).SorAsync("sut güncellendi mi", _sohbet);

        Assert.StartsWith($"{duyurular[0].Baslik} özeti. (", karisik.Maddeler[0], StringComparison.Ordinal);
        Assert.Contains(duyurular[1].NeDegisti, karisik.Maddeler[1], StringComparison.Ordinal);
        Assert.Equal(YanitKaynagi.SutOzetiKarisik, karisik.Kaynak);
        Assert.Equal("Özeti yapay zekâ çıkardı", hepsi.KaynakMetni);
    }

    [Fact]
    public async Task Ornek_Duyuru_Gecmis_Duyurudan_Ayrilir()
    {
        var duyurular = await DuyurularAsync();
        var ornek = duyurular.Single(d => !d.KaynakNo.StartsWith("RG-", StringComparison.Ordinal));

        var tek = SutMesaji.Bekleyenler([ornek], SutOzeti.Hazir, 3);
        var karisik = SutMesaji.Bekleyenler(duyurular, SutOzeti.Hazir, 3);

        Assert.Equal("Örnek duyuru. Onaylayana kadar reçete kontrolüne girmez.", tek.Not);
        Assert.Equal("Geçmiş ve örnek duyurular. Onaylayana kadar reçete kontrolüne girmez.", karisik.Not);
        Assert.Single(karisik.Maddeler, m => m.StartsWith("Örnek duyuru: ", StringComparison.Ordinal));
        Assert.Equal("Onayınızı bekleyen 3 SUT değişikliği var.", karisik.Metin);
    }

    [Fact]
    public async Task Uctan_Fazla_Duyuruda_Kalan_Sayisi_Yazar()
    {
        var yanit = SutMesaji.Bekleyenler(await DuyurularAsync(hepsi: true), SutOzeti.Hazir, 3);

        Assert.Equal("Onayınızı bekleyen 12 SUT değişikliği var.", yanit.Metin);
        Assert.Equal(4, yanit.Maddeler.Count);
        Assert.Equal("9 duyuru daha var.", yanit.Maddeler[^1]);
    }

    [Fact]
    public async Task Bekleyen_Yoksa_Son_Otuz_Gunun_Kararlari_Yazar()
    {
        var duyurular = (await DuyurularAsync()).Take(3).ToList();
        duyurular[0].Onayla(Simdi.AddDays(-2), Guid.NewGuid());
        duyurular[1].KuralHataliBildir(Simdi.AddDays(-1), Guid.NewGuid(), "Kutu sınırı yanlış");
        duyurular[2].Onayla(Simdi.AddDays(-40), Guid.NewGuid());
        _sorgular.SutDuyurulari.AddRange(duyurular);

        var yanit = await Servis().SorAsync("sut güncellendi mi", _sohbet);

        Assert.Equal("Onayınızı bekleyen SUT değişikliği yok. Son 30 günde karar verilenler:", yanit.Metin);
        Assert.Equal(2, yanit.Maddeler.Count);
        Assert.Contains($"{duyurular[1].Baslik}: kural hatalı bulundu", yanit.Maddeler[0], StringComparison.Ordinal);
        Assert.Contains($"{duyurular[0].Baslik}: onaylandı", yanit.Maddeler[1], StringComparison.Ordinal);
    }

    [Fact]
    public async Task Hic_Duyuru_Yoksa_Bunu_Soyler()
    {
        var yanit = await Servis().SorAsync("sut güncellendi mi", _sohbet);

        Assert.Equal("Son 30 günde yeni SUT duyurusu yok.", yanit.Metin);
        Assert.Equal(ProgramEkrani.SutTakibi, yanit.Hedef);
    }

    [Fact]
    public async Task Model_Sut_Sorgusunu_Secebilir()
    {
        _istemci.Yanit("{\"tur\":\"sorgu\",\"sorgu\":\"SutDegisiklikleri\"}");

        var yanit = await Servis().SorAsync("Tebliğde bir gelişme oldu mu acaba?", _sohbet);

        Assert.Equal("Son 30 günde yeni SUT duyurusu yok.", yanit.Metin);
        Assert.Contains("- SutDegisiklikleri:", _istemci.Cagrilar[0][0].Text, StringComparison.Ordinal);
    }
}
