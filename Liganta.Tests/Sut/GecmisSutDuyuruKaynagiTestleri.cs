using System.Text.RegularExpressions;
using Liganta.Core.DisSistemler;
using Liganta.Core.Kimlik;
using Liganta.Core.Receteler;
using Liganta.Core.Sut;
using Liganta.Core.Sut.Takip;
using Liganta.Core.Urunler;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Sut;

public class GecmisSutDuyuruKaynagiTestleri
{
    private static readonly DateTime Simdi = new(2026, 12, 28, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Bugun = new(2026, 12, 28);

    private readonly SahteSutTakipRepository _depo = new();

    public GecmisSutDuyuruKaynagiTestleri()
    {
        _depo.Kurallar.AddRange(RiskliGrupKurallari.Olustur(new DateOnly(2026, 1, 1), new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)));
    }

    private SutTakipServisi Servis(int tohum = 1, Rol rol = Rol.Eczaci)
    {
        var oturum = KimlikYardimcisi.OturumAc(rol);
        return new SutTakipServisi(new GecmisSutDuyuruKaynagi(new Random(tohum)), _depo, new OturumYetkiDenetleyicisi(oturum), oturum, new SabitSaat(Simdi), new SahteDenetimKaydedici());
    }

    private static async Task<List<SutDuyuruTaslagi>> GecmisDuyurularAsync()
    {
        var kaynak = new GecmisSutDuyuruKaynagi(new Random(1));
        return
        [
            .. (await kaynak.DuyurulariGetirAsync(Bugun)).Where(d => d.KaynakNo.StartsWith("RG-", StringComparison.Ordinal)),
            .. await kaynak.SiradakileriGetirAsync(Bugun)
        ];
    }

    private async Task HepsiniGetirAsync(SutTakipServisi servis)
    {
        await servis.TaraAsync();
        while ((await servis.SimdiTaraAsync()).YeniSayisi > 0)
        {
            Assert.True(_depo.Duyurular.Count <= 12);
        }
    }

    [Fact]
    public async Task E02_Ilk_Taramada_Iki_Gecmis_Duyuru_Ve_Gabapentin_Ornegi_Gelir()
    {
        var sonuc = await Servis().TaraAsync();

        Assert.Equal(3, sonuc.YeniSayisi);
        Assert.Equal(["ORNEK-SGK-202612-1", "RG-33458-1", "RG-33458-2"], _depo.Duyurular.Select(d => d.KaynakNo).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task E02_Ekran_Taramasi_Siradaki_Duyuruyu_Getirmez_Simdi_Tara_Bir_Tane_Getirir()
    {
        var servis = Servis();
        await servis.TaraAsync();

        Assert.Equal(0, (await servis.TaraAsync()).YeniSayisi);
        Assert.Equal(3, _depo.Duyurular.Count);

        Assert.Equal(1, (await servis.SimdiTaraAsync()).YeniSayisi);
        Assert.Equal(4, _depo.Duyurular.Count);
    }

    [Fact]
    public async Task Simdi_Tara_Ilk_Taramada_Once_Yeni_Duyurulari_Getirir()
    {
        Assert.Equal(3, (await Servis().SimdiTaraAsync()).YeniSayisi);
        Assert.Equal(3, _depo.Duyurular.Count);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(2026)]
    public async Task E02_Havuz_Tekrar_Vermez_Ve_Bitince_Yeni_Duyuru_Gelmez(int tohum)
    {
        var servis = Servis(tohum);

        await HepsiniGetirAsync(servis);

        Assert.Equal(12, _depo.Duyurular.Count);
        Assert.Equal(12, _depo.Duyurular.Select(d => d.KaynakNo).Distinct().Count());
        Assert.Equal(0, (await servis.SimdiTaraAsync()).YeniSayisi);
    }

    [Fact]
    public async Task Rastgele_Sira_Tohuma_Baglidir()
    {
        static async Task<string[]> Sira(int tohum) =>
            [.. (await new GecmisSutDuyuruKaynagi(new Random(tohum)).SiradakileriGetirAsync(Bugun)).Select(d => d.KaynakNo)];

        Assert.Equal(await Sira(5), await Sira(5));
        Assert.True((await Task.WhenAll(Enumerable.Range(1, 5).Select(Sira))).Select(s => s[0]).Distinct().Count() > 1);
    }

    [Fact]
    public async Task On_Bir_Gecmis_Duyuru_Okunur_Ve_Sinirlara_Uyar()
    {
        var duyurular = await GecmisDuyurularAsync();

        Assert.Equal(11, duyurular.Count);
        Assert.Equal(2, (await new GecmisSutDuyuruKaynagi().DuyurulariGetirAsync(Bugun)).Count(d => d.KaynakNo.StartsWith("RG-", StringComparison.Ordinal)));
        Assert.All(duyurular, taslak =>
        {
            var kural = taslak.Kural.Olustur(taslak.YururlukTarihi);
            var duyuru = new SutDuyurusu(taslak, kural.Id, null, Simdi);
            Assert.True(kural.OrnekMi);
            Assert.Equal(SutDuyuruMetni.GecmisEtiketi, SutDuyuruMetni.Etiket(duyuru));
            Assert.Matches(new Regex(@"^Resmî Gazete, \d{1,2} \p{L}+ \d{4}, sayı \d{5}$"), SutDuyuruMetni.KaynakSatiri(duyuru));
            Assert.DoesNotContain("bugün", $"{taslak.Baslik} {taslak.NeDegisti} {taslak.AsilMetin}", StringComparison.OrdinalIgnoreCase);
        });
    }

    [Fact]
    public async Task Her_Gecmis_Duyurunun_Kurali_Kendi_Ilacinda_Degerlendirilir()
    {
        var motor = new SutKuralMotoru();
        foreach (var taslak in await GecmisDuyurularAsync())
        {
            var kural = taslak.Kural.Olustur(taslak.YururlukTarihi);
            kural.OnayiSistemdenVer(Simdi);
            var hasta = Guid.NewGuid();
            var rapor = new Rapor(hasta, "RP-1", "Z00", null, Bugun.AddDays(-10), Bugun.AddDays(20));
            foreach (var raporId in new Guid?[] { null, rapor.Id })
            {
                var recete = new Recete("1MK2601", hasta, "Dr. Deneme", "Kardiyoloji", Bugun, ReceteTuru.Normal, KatilimStatusu.Calisan, Simdi, Guid.NewGuid());
                var etken = kural.KapsamTipi == SutKapsamTipi.EtkenMadde ? kural.KapsamDegeri : "Deneme";
                var atc = kural.KapsamTipi == SutKapsamTipi.Atc ? kural.KapsamDegeri : "X99";
                recete.KalemEkle("Deneme 10 mg 30 tablet", etken, atc, "1x1", 1, 30, raporId);

                var sonuc = motor.KontrolEt(new SutKontrolBaglami(recete, [rapor]), [kural]);

                var bulgu = Assert.Single(Assert.Single(sonuc.Kalemler).Bulgular);
                Assert.NotEqual(KontrolDurumu.KontrolEdilemedi, bulgu.Durum);
            }
        }
    }

    [Fact]
    public async Task E02_Onaylanmayan_Gecmis_Duyurular_Recete_Kontrolunu_Degistirmez_Onaylanan_Bugunku_Receteye_Uygulanir()
    {
        var motor = new SutKuralMotoru();
        var recete = new Recete("1MK2601", Guid.NewGuid(), "Dr. Deneme", "Kardiyoloji", Bugun, ReceteTuru.Normal, KatilimStatusu.Calisan, Simdi, Guid.NewGuid());
        recete.KalemEkle("Eliquis 5 mg 56 tablet", "Apiksaban", "B01AF02", "2x1", 1, 28);
        var once = motor.KontrolEt(new SutKontrolBaglami(recete), _depo.Kurallar);
        var servis = Servis();

        await HepsiniGetirAsync(servis);
        var onaysiz = motor.KontrolEt(new SutKontrolBaglami(recete), _depo.Kurallar);
        await servis.OnaylaAsync(_depo.Duyurular.Single(d => d.KaynakNo == "RG-33458-1").Id);
        var onayli = motor.KontrolEt(new SutKontrolBaglami(recete), _depo.Kurallar);

        Assert.Empty(once.Kalemler.Single().Bulgular);
        Assert.Empty(onaysiz.Kalemler.Single().Bulgular);
        Assert.Equal("YOAK-RAPOR", Assert.Single(onayli.Kalemler.Single().Bulgular).KuralKodu);
    }

    [Fact]
    public async Task Gabapentin_Ornek_Olarak_Etiketlenir_Ve_Sayi_Yazmaz()
    {
        await Servis().TaraAsync();
        var gabapentin = _depo.Duyurular.Single(d => d.KaynakNo.StartsWith("ORNEK", StringComparison.Ordinal));

        Assert.Equal(SutDuyuruMetni.OrnekEtiketi, SutDuyuruMetni.Etiket(gabapentin));
        Assert.Equal("SGK duyurusu, 15 Aralık 2026", SutDuyuruMetni.KaynakSatiri(gabapentin));
        Assert.Equal("Resmî Gazete, 12 Aralık 2026, sayı 33458", SutDuyuruMetni.KaynakSatiri(_depo.Duyurular.Single(d => d.KaynakNo == "RG-33458-1")));
    }

    [Fact]
    public async Task Ayni_Anda_Iki_Tarama_Ayni_Duyuruyu_Iki_Kez_Eklemez()
    {
        var kilit = new SutTaramaKilidi();
        var oturum = KimlikYardimcisi.OturumAc(Rol.Eczaci);
        SutTakipServisi Yeni() => new(new GecmisSutDuyuruKaynagi(new Random(1)), _depo, new OturumYetkiDenetleyicisi(oturum), oturum, new SabitSaat(Simdi), new SahteDenetimKaydedici(), kilit);

        await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(() => Yeni().TaraAsync())));

        Assert.Equal(3, _depo.Duyurular.Count);
    }

    [Fact]
    public async Task Kalfa_Ve_Muhasebeci_Simdi_Tara_Yapamaz()
    {
        await Assert.ThrowsAsync<YetkisizIslemHatasi>(() => Servis(rol: Rol.Kalfa).SimdiTaraAsync());
        await Assert.ThrowsAsync<YetkisizIslemHatasi>(() => Servis(rol: Rol.Muhasebeci).SimdiTaraAsync());
        Assert.Empty(_depo.Duyurular);
    }
}
