using Liganta.Core.DisSistemler;
using Liganta.Core.Kimlik;
using Liganta.Core.Sut.Takip;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Sut;

public class SutTaramaGorevlisiTestleri
{
    private readonly ZamanlayiciliSahteSaat _saat = new(new DateTime(2026, 12, 28, 6, 0, 0));
    private readonly List<string> _gunluk = [];
    private readonly SemaphoreSlim _tarandi = new(0);
    private int _tarama;

    private SutTaramaGorevlisi Gorevli(Rol rol, Func<int, Task>? tara = null) =>
        new(new OturumYetkiDenetleyicisi(KimlikYardimcisi.OturumAc(rol)), async _ =>
        {
            var sira = Interlocked.Increment(ref _tarama);
            _tarandi.Release();
            if (tara is not null)
            {
                await tara(sira);
            }
        }, _saat, (kaynak, _) => _gunluk.Add(kaynak));

    [Theory]
    [InlineData(Rol.Kalfa)]
    [InlineData(Rol.Muhasebeci)]
    public async Task Yetkisi_Olmayan_Kullanicida_Tarama_Yapilmaz(Rol rol)
    {
        await Gorevli(rol).CalistirAsync(CancellationToken.None);

        Assert.Equal(0, _tarama);
    }

    [Fact]
    public async Task E02_Eczacida_Giriste_Bir_Kez_Sonra_On_Iki_Saatte_Bir_Taranir()
    {
        using var iptal = new CancellationTokenSource();
        var is_ = Gorevli(Rol.Eczaci).CalistirAsync(iptal.Token);
        Assert.True(await _tarandi.WaitAsync(TimeSpan.FromSeconds(5)));

        _saat.Ilerlet(TimeSpan.FromHours(11));
        Assert.Equal(1, _tarama);
        _saat.Ilerlet(TimeSpan.FromHours(1));
        Assert.True(await _tarandi.WaitAsync(TimeSpan.FromSeconds(5)));

        Assert.Equal(2, _tarama);
        await iptal.CancelAsync();
        await is_.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(0, _saat.BekleyenZamanlayiciSayisi);
    }

    [Fact]
    public async Task Hata_Gunluge_Yazilir_Sonraki_Tarama_Yine_Calisir()
    {
        using var iptal = new CancellationTokenSource();
        var is_ = Gorevli(Rol.Eczaci, sira => sira == 1 ? Task.FromException(new InvalidOperationException("Bağlantı yok")) : Task.CompletedTask).CalistirAsync(iptal.Token);
        Assert.True(await _tarandi.WaitAsync(TimeSpan.FromSeconds(5)));

        _saat.Ilerlet(SutTaramaGorevlisi.VarsayilanAralik);

        Assert.True(await _tarandi.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Equal("SUT duyuru taraması", Assert.Single(_gunluk));
        await iptal.CancelAsync();
        await is_.WaitAsync(TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task Yeni_Duyuru_Ve_Karar_Haber_Verilir_Bos_Tarama_Verilmez()
    {
        var haberci = new SutDuyuruHabercisi();
        var haber = 0;
        haberci.Degisti += (_, _) => haber++;
        var depo = new SahteSutTakipRepository();
        var oturum = KimlikYardimcisi.OturumAc(Rol.Eczaci);
        var servis = new SutTakipServisi(new GecmisSutDuyuruKaynagi(new Random(1)), depo, new OturumYetkiDenetleyicisi(oturum), oturum, _saat, new SahteDenetimKaydedici(), haberci: haberci);

        await servis.TaraAsync();
        await servis.TaraAsync();
        Assert.Equal(1, haber);
        await servis.SimdiTaraAsync();
        await servis.OnaylaAsync(depo.Duyurular[0].Id);
        await servis.KuralHataliBildirAsync(depo.Duyurular[1].Id, "Tanı kodu eksik");
        await servis.YenidenIncelemeyeAlAsync(depo.Duyurular[1].Id);

        Assert.Equal(5, haber);
    }
}
