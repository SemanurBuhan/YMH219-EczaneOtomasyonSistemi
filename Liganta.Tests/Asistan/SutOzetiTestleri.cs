using Liganta.Core.Asistan;
using Liganta.Core.DisSistemler;
using Liganta.Core.Sut.Takip;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Asistan;

public class SutOzetiTestleri
{
    private static readonly DateTime Simdi = new(2026, 12, 28, 6, 0, 0, DateTimeKind.Utc);

    private const string IyiOzet = "Rilmenidini artık bütün uzman hekimler raporsuz, ayda en fazla 1 kutu yazabiliyor. Raporu olmayan tansiyon hastalarını etkiliyor.";

    private readonly SahteAsistanSorgulari _sorgular = new();
    private readonly SahteSohbetIstemcisi _istemci = new();

    private AsistanServisi Servis(TimeProvider? saat = null, bool yapayZeka = true) =>
        new(yapayZeka ? _istemci : null, _sorgular, saat ?? new SabitSaat(Simdi));

    private static async Task<IReadOnlyList<SutDuyurusu>> DuyurularAsync() =>
        (await new GecmisSutDuyuruKaynagi(new Random(1)).DuyurulariGetirAsync(new DateOnly(2026, 12, 28)))
            .Select(t => new SutDuyurusu(t, Guid.NewGuid(), null, Simdi)).ToList();

    private static async Task<SutDuyurusu> RilmenidinAsync() =>
        (await DuyurularAsync()).Single(d => d.KaynakNo == "RG-33458-2");

    [Fact]
    public async Task E02_Basarili_Ozet_Kullanilir_Modele_Yalnizca_Baslik_Ve_Asil_Metin_Gider()
    {
        var duyuru = await RilmenidinAsync();
        _sorgular.HastaAdlari.Add("Ayşe Yılmaz");
        _istemci.Yanit(IyiOzet);

        var ozet = await Servis().DuyuruOzetleAsync(duyuru);

        Assert.True(ozet.YapayZekaMi);
        Assert.Equal(IyiOzet, ozet.Metin);
        Assert.Equal($"Başlık: {duyuru.Baslik}\nMetin: {duyuru.AsilMetin}", _istemci.Cagrilar[0][^1].Text);
        Assert.DoesNotContain("Ayşe", _istemci.TumMetin, StringComparison.Ordinal);
        Assert.Empty(_sorgular.Cagrilar);
    }

    [Fact]
    public async Task Anahtar_Yokken_Hazir_Metin_Kullanilir()
    {
        var duyuru = await RilmenidinAsync();

        var ozet = await Servis(yapayZeka: false).DuyuruOzetleAsync(duyuru);

        Assert.Equal(new SutOzeti(duyuru.NeDegisti, false), ozet);
        Assert.Equal(0, _istemci.CagriSayisi);
    }

    [Fact]
    public async Task Hata_Ve_Bos_Cevapta_Hazir_Metin_Kullanilir()
    {
        var duyuru = await RilmenidinAsync();
        _istemci.Hata(new HttpRequestException("Ağa ulaşılamadı")).Yanit("   ").Yanit("{\"tur\":\"genel\"}");

        for (var i = 0; i < 3; i++)
        {
            Assert.Equal(new SutOzeti(duyuru.NeDegisti, false), await Servis().DuyuruOzetleAsync(duyuru));
        }
    }

    [Fact]
    public async Task Sekiz_Saniyede_Cevap_Gelmezse_Hazir_Metin_Kullanilir()
    {
        var duyuru = await RilmenidinAsync();
        var saat = new ZamanlayiciliSahteSaat(Simdi);
        _istemci.Takil();
        var is_ = Servis(saat).DuyuruOzetleAsync(duyuru);

        saat.Ilerlet(TimeSpan.FromSeconds(7));
        Assert.False(is_.IsCompleted);
        saat.Ilerlet(TimeSpan.FromSeconds(1));

        Assert.Equal(new SutOzeti(duyuru.NeDegisti, false), await is_.WaitAsync(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public async Task Iptali_Dinlemeyen_Istemci_De_Sekiz_Saniyede_Birakilir()
    {
        var duyuru = await RilmenidinAsync();
        var saat = new ZamanlayiciliSahteSaat(Simdi);
        _istemci.Varsayilan = (_, _) => new TaskCompletionSource<Microsoft.Extensions.AI.ChatResponse>().Task;
        var is_ = Servis(saat).DuyuruOzetleAsync(duyuru);

        saat.Ilerlet(AsistanServisi.OzetZamanAsimi);

        Assert.False((await is_.WaitAsync(TimeSpan.FromSeconds(5))).YapayZekaMi);
    }

    [Theory]
    [InlineData("Rilmenidin artık ayda en fazla 3 kutu yazılabiliyor.")]
    [InlineData("Rilmenidin ayda en fazla iki kutu yazılabiliyor.")]
    [InlineData("Değişiklik 15 Aralık 2026 tarihinde yayımlandı.")]
    [InlineData("Değişiklik 12 Kasım 2026 tarihinde yayımlandı.")]
    [InlineData("Değişiklik 12.12.2026 tarihinde yayımlandı.")]
    [InlineData("Hastanın katılım payı %20 oldu.")]
    [InlineData("Değişiklik ocak ayında başlıyor.")]
    public async Task Uydurma_Sayi_Ya_Da_Tarih_Varsa_Ozet_Atilir(string uydurma)
    {
        var duyuru = await RilmenidinAsync();
        _istemci.Yanit(uydurma);

        var ozet = await Servis().DuyuruOzetleAsync(duyuru);

        Assert.False(ozet.YapayZekaMi);
        Assert.Equal(duyuru.NeDegisti, ozet.Metin);
    }

    [Theory]
    [InlineData("Uzman hekim 6 ay sonra yazabilir.", "En az altı ay kullanım gerekir.", false)]
    [InlineData("En az iki ay beklenir.", "En az 2 ay beklenir.", true)]
    [InlineData("Üçüncü basamakta yazılır.", "3. basamak hastanelerde yazılır.", true)]
    [InlineData("4.2 maddesi değişti.", "SUT 4.2.15.D maddesi değişti.", false)]
    [InlineData("4.2.15.D maddesi değişti.", "SUT 4.2.15.D maddesi değişti.", true)]
    [InlineData("2 Aralık 2026 günü başladı.", "12 Aralık 2026 günü, 2 gün sonra başladı.", false)]
    public void Sayilar_Kaynakla_Tam_Karsilastirilir(string ozet, string kaynak, bool beklenen) =>
        Assert.Equal(beklenen, SutOzetDenetleyici.SayilarKaynaktaMi(ozet, kaynak));

    [Fact]
    public void Ikiden_Fazla_Cumlenin_Ilk_Ikisi_Alinir_Madde_Numarasi_Cumleyi_Bolmez()
    {
        var ozet = SutOzetDenetleyici.Denetle("- **EK-4/F listesinin 51. Maddesi değişti.** Hastalar rapor almayacak.\nBir cümle daha.", "EK-4/F listesinin 51. maddesi");

        Assert.Equal("EK-4/F listesinin 51. Maddesi değişti. Hastalar rapor almayacak.", ozet);
    }

    [Fact]
    public async Task Basarili_Ozet_Bellekte_Kalir_Ikinci_Istek_Atilmaz()
    {
        var duyuru = await RilmenidinAsync();
        var servis = Servis();
        var depo = new SutOzetDeposu(servis.DuyuruOzetleAsync);
        _istemci.Hata(new HttpRequestException("Ağ yok")).Yanit(IyiOzet);
        Assert.Equal(duyuru.NeDegisti, depo.Getir(duyuru).Metin);

        await depo.HazirlaAsync([duyuru]);
        Assert.False(depo.Getir(duyuru).YapayZekaMi);
        await depo.HazirlaAsync([duyuru]);
        Assert.Equal(new SutOzeti(IyiOzet, true), depo.Getir(duyuru));
        await depo.HazirlaAsync([duyuru, duyuru]);

        Assert.Equal(2, _istemci.CagriSayisi);
    }

    [Fact]
    public async Task Ayni_Anda_Istenen_Ozet_Icin_Tek_Istek_Gider()
    {
        var duyuru = await RilmenidinAsync();
        var bekle = new TaskCompletionSource<SutOzeti>();
        var cagri = 0;
        var depo = new SutOzetDeposu((_, _) =>
        {
            Interlocked.Increment(ref cagri);
            return bekle.Task;
        });

        var ilk = depo.HazirlaAsync([duyuru]);
        var ikinci = depo.HazirlaAsync([duyuru]);
        bekle.SetResult(new SutOzeti(IyiOzet, true));
        await Task.WhenAll(ilk, ikinci).WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal(1, cagri);
    }
}
