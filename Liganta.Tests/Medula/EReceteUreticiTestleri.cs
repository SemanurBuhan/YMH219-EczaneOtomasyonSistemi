using System.Text.Json;
using Liganta.Core.DisSistemler;
using Liganta.Core.DisSistemler.EReceteUretimi;
using Liganta.Core.Hastalar;
using Liganta.Core.Receteler;
using Liganta.Core.Sut;
using Liganta.Core.Urunler;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Medula;

public class EReceteUreticiTestleri
{
    private static readonly DateOnly Bugun = new(2026, 12, 22);

    private readonly SahteEReceteUretimKaynagi _kaynak = new();
    private readonly EReceteUretici _uretici;

    public EReceteUreticiTestleri()
    {
        _kaynak.Gecmisler[_kaynak.Hastalar[0].Id] =
        [
            new GecmisIlac(Bugun.AddDays(-20), "Varfarin sodyum 5 mg 25 tablet", "Varfarin sodyum", "B01AA03", 1, 25, ReceteTuru.Normal),
            new GecmisIlac(Bugun.AddDays(-10), "Montelukast 10 mg 28 film tablet", "Montelukast sodyum", "R03DC03", 1, 28, ReceteTuru.Normal)
        ];
        _uretici = new EReceteUretici(_kaynak);
    }

    private static IReadOnlyList<string> Numaralar(int adet)
    {
        var zar = new Random(2212);
        const string karakterler = "ABCDEFGHJKLMNPRSTUVYZ0123456789";
        var numaralar = new HashSet<string>();
        while (numaralar.Count < adet)
        {
            var aday = new string(Enumerable.Range(0, 7).Select(_ => karakterler[zar.Next(karakterler.Length)]).ToArray());
            if (EReceteBicimi.UyarMi(aday, out var temiz) && DemoEReceteleri.Bul(temiz, Bugun) is null)
            {
                numaralar.Add(temiz);
            }
        }
        return numaralar.ToList();
    }

    private ReceteSenaryosu Sinif(EReceteBilgisi bilgi) =>
        _uretici.Siniflandir(bilgi, _kaynak.Kurallar, _kaynak.HastaninGecmisi(bilgi.HastaAdSoyad));

    [Theory]
    [InlineData("1MK2601", "1MK2601")]
    [InlineData(" ab12cd3 ", "AB12CD3")]
    [InlineData("7QK3M2X", "7QK3M2X")]
    [InlineData("ABCDEFG", "ABCDEFG")]
    [InlineData("1234567", "1234567")]
    [InlineData("zxzc5kts", "ZXZC5KTS")]
    [InlineData("12345678", "12345678")]
    [InlineData("ZXZC5KTS/3OPLSL7", "3OPLSL7")]
    [InlineData(" zxzc5kts / 3oplsl7 ", "3OPLSL7")]
    public void Bicime_Uyan_Numara_Buyuk_Harfe_Cevrilir(string ham, string beklenen)
    {
        Assert.True(EReceteBicimi.UyarMi(ham, out var temiz));
        Assert.Equal(beklenen, temiz);
    }

    [Theory]
    [InlineData("AB12ŞD3")]
    [InlineData("ab12ıd3")]
    [InlineData("AB12CD")]
    [InlineData("AB12CD345")]
    [InlineData("AB-2CD3")]
    [InlineData("3OPLSL7/ZXZC5KTS")]
    [InlineData("ZXZC5KT/3OPLSL7")]
    [InlineData("ZXZC5KTS/3OPLSL")]
    [InlineData("")]
    public void Bicime_Uymayan_Numara_Reddedilir(string ham)
    {
        Assert.False(EReceteBicimi.UyarMi(ham, out _));
        var hata = Assert.Throws<ReceteHatasi>(() => Recete.EReceteNoDogrula(ham));
        Assert.Contains("7 ya da 8 karakter", hata.Message);
    }

    [Fact]
    public async Task Ayni_Numara_Her_Zaman_Ayni_Receteyi_Verir()
    {
        var ikinci = new EReceteUretici(new SahteEReceteUretimKaynagi { Gecmisler = { [_kaynak.Hastalar[0].Id] = _kaynak.Gecmisler[_kaynak.Hastalar[0].Id] } });
        foreach (var no in Numaralar(20))
        {
            var a = await _uretici.UretAsync(no, Bugun);
            var b = await ikinci.UretAsync(no, Bugun);

            Assert.Equal(JsonSerializer.Serialize(a), JsonSerializer.Serialize(b));
        }
        Assert.Equal(EReceteUretici.Tohum("ab12cd3"), EReceteUretici.Tohum("AB12CD3"));
        Assert.Equal(EReceteUretici.Tohum("ZXZC5KTS/AB12CD3"), EReceteUretici.Tohum("AB12CD3"));
        Assert.Equal(5765394786607924375UL, EReceteUretici.Tohum("AB12CD3"));
    }

    [Fact]
    public async Task Iki_Parcali_Numara_Yedi_Karakterli_Kisimla_Sorgulanir()
    {
        var (simulator, _) = Simulator();

        var sabit = (await simulator.EReceteSorgulaAsync("ZXZC5KTS/1MK2601")).EReceteBilgisi!;
        var uretilen = (await simulator.EReceteSorgulaAsync("zxzc5kts/7qk3m2x")).EReceteBilgisi!;
        var uzun = await simulator.EReceteSorgulaAsync("ZXZC5KTS");

        Assert.Equal("1MK2601", sabit.EReceteNo);
        Assert.Equal("7QK3M2X", uretilen.EReceteNo);
        Assert.True(uzun.OnaylandiMi);
        Assert.Equal("ZXZC5KTS", uzun.EReceteBilgisi!.EReceteNo);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Bes_Yuz_Numarada_Hata_Yok_Bos_Alan_Yok_Renk_Karismaz_Her_Ilac_Stokta(bool titckStogu)
    {
        var _kaynak = titckStogu ? new SahteEReceteUretimKaynagi(true) : this._kaynak;
        if (titckStogu)
        {
            _kaynak.Gecmisler[_kaynak.Hastalar[0].Id] = this._kaynak.Gecmisler[this._kaynak.Hastalar[0].Id];
        }
        var _uretici = new EReceteUretici(_kaynak);
        ReceteSenaryosu Sinif(EReceteBilgisi bilgi) => _uretici.Siniflandir(bilgi, _kaynak.Kurallar, _kaynak.HastaninGecmisi(bilgi.HastaAdSoyad));
        var stok = _kaynak.Ilaclar.ToDictionary(i => i.Ad);
        var kayitliAdlar = _kaynak.Hastalar.Select(h => h.AdSoyad).ToHashSet();
        var siniflar = new List<ReceteSenaryosu>();
        var kayitliSayisi = 0;
        var kardesliSayisi = 0;
        var bolumler = new HashSet<string>();
        var birlesimler = new Dictionary<string, int>();
        var cocukSayisi = 0;
        var prostatSayisi = 0;

        foreach (var no in Numaralar(500))
        {
            var uretilen = await _uretici.UretAsync(no, Bugun);

            Assert.NotNull(uretilen);
            Assert.Equal(no, uretilen.Ana.EReceteNo);
            foreach (var bilgi in uretilen.Tumu)
            {
                Assert.True(EReceteBicimi.UyarMi(bilgi.EReceteNo, out _));
                Assert.False(string.IsNullOrWhiteSpace(bilgi.HastaAdSoyad));
                Assert.StartsWith("Dr. ", bilgi.DoktorAdi);
                Assert.False(string.IsNullOrWhiteSpace(bilgi.DoktorBransi));
                Assert.Equal(Bugun, bilgi.Tarih);
                Assert.InRange(bilgi.Ilaclar.Count, 1, EReceteUretici.EnFazlaKalem);
                Assert.Equal(uretilen.Ana.HastaAdSoyad, bilgi.HastaAdSoyad);
                Assert.Equal(uretilen.Ana.HastaTcKimlikNo, bilgi.HastaTcKimlikNo);
                if (bilgi.HastaTcKimlikNo is { } tc)
                {
                    Assert.True(TcKimlikNo.GecerliMi(tc), tc);
                }
                foreach (var ilac in bilgi.Ilaclar)
                {
                    Assert.True(stok.TryGetValue(ilac.IlacAdi, out var stoktaki), ilac.IlacAdi);
                    Assert.Equal(bilgi.ReceteTuru, stoktaki.ReceteTuru);
                    Assert.False(string.IsNullOrWhiteSpace(ilac.Doz));
                    Assert.InRange(ilac.KutuAdedi, 1, 2);
                    Assert.InRange(ilac.KullanimSuresiGun, 1, 90);
                    if (ilac.Rapor is { } rapor)
                    {
                        Assert.False(string.IsNullOrWhiteSpace(rapor.RaporNo));
                        Assert.False(string.IsNullOrWhiteSpace(rapor.TaniKodu));
                        Assert.InRange(Bugun, rapor.Baslangic, rapor.Bitis);
                    }
                }
                Assert.Equal(bilgi.Ilaclar.Count, bilgi.Ilaclar.Select(i => i.IlacAdi).Distinct().Count());
                Assert.Equal(bilgi.Ilaclar.Count, bilgi.Ilaclar.Select(i => EReceteUretici.IlacSinifi(i.AtcKodu)).Distinct().Count());
                var dogum = Assert.IsType<DateOnly>(bilgi.HastaDogumTarihi);
                var hasta = new UretimHastasi(Guid.Empty, bilgi.HastaAdSoyad, null, dogum);
                var cocukBolumu = bilgi.DoktorBransi == "Çocuk sağlığı ve hastalıkları";
                Assert.True(cocukBolumu == hasta.CocukMu(Bugun), $"{bilgi.DoktorBransi}, {hasta.Yas(Bugun)} yaş");
                cocukSayisi += cocukBolumu ? 1 : 0;
                var yas = hasta.Yas(Bugun)!.Value;
                if (yas >= EReceteUretici.EmeklilikYasi)
                {
                    Assert.True(bilgi.KatilimStatusu != KatilimStatusu.Calisan, $"{yas} yaşında hasta çalışan çıktı");
                }
                else if (yas is >= ReceteBolumu.YetiskinYasi and < 50)
                {
                    Assert.True(bilgi.KatilimStatusu != KatilimStatusu.Emekli, $"{yas} yaşında hasta emekli çıktı");
                }
                Assert.Equal(uretilen.Ana.KatilimStatusu, bilgi.KatilimStatusu);
                if (bilgi.Ilaclar.Any(i => i.AtcKodu!.StartsWith("G04CB")))
                {
                    Assert.Equal(HastaCinsiyeti.Erkek, EReceteUretici.CinsiyetTahmini(bilgi.HastaAdSoyad));
                    prostatSayisi++;
                }
                bolumler.Add(bilgi.DoktorBransi!);
            }
            var birlesim = string.Join("+", uretilen.Ana.Ilaclar.Select(i => i.IlacAdi).Order());
            birlesimler[birlesim] = birlesimler.GetValueOrDefault(birlesim) + 1;
            siniflar.Add(Sinif(uretilen.Ana));
            kayitliSayisi += kayitliAdlar.Contains(uretilen.Ana.HastaAdSoyad) ? 1 : 0;
            kardesliSayisi += uretilen.Kardesler.Count > 0 ? 1 : 0;
        }

        Assert.True(bolumler.Count >= 12, $"{bolumler.Count} bölüm");
        var enSik = birlesimler.MaxBy(b => b.Value);
        Assert.True(enSik.Value <= 25, $"{enSik.Key} {enSik.Value} reçetede");
        Assert.True(birlesimler.Count >= 200, $"{birlesimler.Count} farklı ilaç birleşimi");
        Assert.InRange(siniflar.Count(s => s == ReceteSenaryosu.Uygun), 275, 400);
        Assert.InRange(siniflar.Count(s => s != ReceteSenaryosu.Uygun), 100, 225);
        Assert.InRange(kayitliSayisi, 175, 325);
        Assert.InRange(kardesliSayisi, 60, 140);
        Assert.True(cocukSayisi > 0 && prostatSayisi > 0, $"{cocukSayisi} çocuk, {prostatSayisi} prostat reçetesi");
    }

    [Theory]
    [InlineData(78)]
    [InlineData(65)]
    public void Altmis_Bes_Yas_Ve_Ustu_Hasta_Calisan_Olmaz(int yas)
    {
        var hasta = new UretimHastasi(Guid.Empty, "Mehmet Özkan", null, Bugun.AddYears(-yas));
        var statuler = Enumerable.Range(1, 300).Select(t => EReceteUretici.Statu(new TohumluZar((ulong)t), hasta, Bugun)).ToList();

        Assert.DoesNotContain(KatilimStatusu.Calisan, statuler);
        Assert.Contains(KatilimStatusu.Emekli, statuler);
    }

    [Fact]
    public void Genc_Yetiskin_Emekli_Olmaz_Yasi_Bilinmeyen_Her_Statuyu_Alabilir()
    {
        var genc = new UretimHastasi(Guid.Empty, "Elif Yıldırım", null, Bugun.AddYears(-30));
        var yassiz = new UretimHastasi(Guid.Empty, "Can Yalın", null);
        var gencStatuler = Enumerable.Range(1, 300).Select(t => EReceteUretici.Statu(new TohumluZar((ulong)t), genc, Bugun)).ToList();
        var yassizStatuler = Enumerable.Range(1, 300).Select(t => EReceteUretici.Statu(new TohumluZar((ulong)t), yassiz, Bugun)).ToHashSet();

        Assert.DoesNotContain(KatilimStatusu.Emekli, gencStatuler);
        Assert.Contains(KatilimStatusu.Calisan, gencStatuler);
        Assert.Equal(3, yassizStatuler.Count);
    }

    [Theory]
    [InlineData("M01AE01", "M01AB05", true)]
    [InlineData("J01CA04", "J01FA10", true)]
    [InlineData("J01CR02", "J01MA02", true)]
    [InlineData("C09AA05", "C10AA05", false)]
    [InlineData("A10BA02", "A10BB09", false)]
    [InlineData("C10AA05", "C10AX09", false)]
    public void Ayni_Sinif_Ayni_Gruptan_Ilaci_Tanir(string a, string b, bool ayni)
    {
        Assert.Equal(ayni, EReceteUretici.IlacSinifi(a) == EReceteUretici.IlacSinifi(b));
    }

    [Theory]
    [InlineData("Mehmet Ali Kaya", HastaCinsiyeti.Erkek)]
    [InlineData("Ayşe Demir", HastaCinsiyeti.Kadin)]
    [InlineData("SEMANUR BUHAN", HastaCinsiyeti.Kadin)]
    [InlineData("Deniz", HastaCinsiyeti.Kadin)]
    [InlineData("Xyz Abc", null)]
    [InlineData("", null)]
    public void Cinsiyet_Addan_Tahmin_Edilir_Bilinmeyende_Bos_Kalir(string ad, HastaCinsiyeti? beklenen)
    {
        Assert.Equal(beklenen, EReceteUretici.CinsiyetTahmini(ad));
    }

    [Fact]
    public void Prostat_Ilaci_Yalnizca_Erkege_Cocuk_Bolumu_Yalnizca_Cocuga_Uyar()
    {
        var bugun = Bugun;
        var kadin = new UretimHastasi(Guid.Empty, "Ayşe Demir", null, bugun.AddYears(-60), HastaCinsiyeti.Kadin);
        var cinsiyetsiz = new UretimHastasi(Guid.Empty, "Xyz Abc", null, null, null);
        var cocuk = new UretimHastasi(Guid.Empty, "Ali Demir", null, bugun.AddYears(-8), HastaCinsiyeti.Erkek);
        var prostat = EReceteBolumleri.Tumu.SelectMany(b => b.Gruplar).Single(g => g.AtcOneki == "G04CB");
        var cocukBolumu = EReceteBolumleri.Tumu.Single(b => b.CocukBolumu);

        Assert.False(prostat.HastayaUyarMi(kadin));
        Assert.False(prostat.HastayaUyarMi(cinsiyetsiz));
        Assert.True(prostat.HastayaUyarMi(cocuk with { DogumTarihi = bugun.AddYears(-70) }));
        Assert.Equal([cocukBolumu], EReceteUretici.UyumluBolumler(_kaynak.Ilaclar, cocuk, bugun));
        Assert.DoesNotContain(cocukBolumu, EReceteUretici.UyumluBolumler(_kaynak.Ilaclar, kadin, bugun));
        Assert.DoesNotContain(cocukBolumu, EReceteUretici.UyumluBolumler(_kaynak.Ilaclar, cinsiyetsiz, bugun));
    }

    [Fact]
    public async Task Yalnizca_Prostat_Ilaci_Stoktaysa_Hasta_Erkek_Ve_Yetiskin_Olur()
    {
        var kaynak = new SahteEReceteUretimKaynagi();
        kaynak.Ilaclar.RemoveAll(i => i.AtcKodu is not { } atc || !atc.StartsWith("G04CB"));
        kaynak.Hastalar.Clear();
        var uretici = new EReceteUretici(kaynak);

        foreach (var no in Numaralar(30))
        {
            var bilgi = (await uretici.UretAsync(no, Bugun))!.Ana;
            Assert.Equal(HastaCinsiyeti.Erkek, EReceteUretici.CinsiyetTahmini(bilgi.HastaAdSoyad));
            Assert.False(new UretimHastasi(Guid.Empty, bilgi.HastaAdSoyad, null, bilgi.HastaDogumTarihi).CocukMu(Bugun));
        }
    }

    [Theory]
    [InlineData(ReceteSenaryosu.Uygun, false)]
    [InlineData(ReceteSenaryosu.SutUyarili, false)]
    [InlineData(ReceteSenaryosu.Etkilesimli, false)]
    [InlineData(ReceteSenaryosu.Uygun, true)]
    [InlineData(ReceteSenaryosu.SutUyarili, true)]
    [InlineData(ReceteSenaryosu.Etkilesimli, true)]
    [InlineData(ReceteSenaryosu.SutDegisikligiGabapentin, true)]
    public async Task Her_Senaryo_Istenen_Sonucu_Kural_Motorunda_Gercekten_Uretir(ReceteSenaryosu senaryo, bool titckStogu)
    {
        var kaynak = titckStogu ? new SahteEReceteUretimKaynagi(true) : _kaynak;
        var uretici = new EReceteUretici(kaynak);
        var beklenen = senaryo == ReceteSenaryosu.SutDegisikligiGabapentin ? ReceteSenaryosu.SutUyarili : senaryo;
        foreach (var no in Numaralar(40))
        {
            var uretilen = await uretici.UretAsync(no, Bugun, senaryo);

            Assert.NotNull(uretilen);
            Assert.Empty(uretilen.Kardesler);
            var sonuc = uretici.KontrolEt(uretilen.Ana, kaynak.Kurallar, kaynak.HastaninGecmisi(uretilen.Ana.HastaAdSoyad));
            Assert.True(EReceteUretici.SenaryoyaUyarMi(sonuc, beklenen), $"{no}: {uretici.Siniflandir(uretilen.Ana, kaynak.Kurallar, kaynak.HastaninGecmisi(uretilen.Ana.HastaAdSoyad))}");
        }
    }

    [Fact]
    public async Task Titck_Stogunda_Kullanim_Suresi_Kutudaki_Adetten_Hesaplanir()
    {
        var kaynak = new SahteEReceteUretimKaynagi(true);
        var uretici = new EReceteUretici(kaynak);
        var hesaplanan = 0;
        var toplam = 0;
        foreach (var no in Numaralar(200))
        {
            foreach (var ilac in (await uretici.UretAsync(no, Bugun))!.Ana.Ilaclar)
            {
                toplam++;
                var kutudanHesaplanan = EReceteUretici.KullanimSuresi(ilac.IlacAdi, ilac.Doz, ilac.KutuAdedi);
                Assert.InRange(ilac.KullanimSuresiGun, 1, 90);
                Assert.True(kutudanHesaplanan is not null || ilac.KullanimSuresiGun >= 3, $"{ilac.IlacAdi}, {ilac.Doz}: adet bulunamadı ama {ilac.KullanimSuresiGun} gün yazıldı");
                hesaplanan += kutudanHesaplanan is not null ? 1 : 0;
            }
        }
        Assert.True(hesaplanan * 10 >= toplam * 6, $"{hesaplanan}/{toplam} ilacın kutudaki adedi okunabildi");
    }

    [Fact]
    public async Task Sut_Uyarili_Senaryoda_Kural_Motoru_Bulgu_Verir_Ve_Etkilesimli_Senaryoda_Etkilesim_Bulunur()
    {
        var no = Numaralar(1)[0];
        var sut = (await _uretici.UretAsync(no, Bugun, ReceteSenaryosu.SutUyarili))!.Ana;
        var etkilesim = (await _uretici.UretAsync(no, Bugun, ReceteSenaryosu.Etkilesimli))!.Ana;

        var sutSonucu = _uretici.KontrolEt(sut, _kaynak.Kurallar, _kaynak.HastaninGecmisi(sut.HastaAdSoyad));
        var etkilesimSonucu = _uretici.KontrolEt(etkilesim, _kaynak.Kurallar, _kaynak.HastaninGecmisi(etkilesim.HastaAdSoyad));

        Assert.Contains(sutSonucu.Kalemler.SelectMany(k => k.Bulgular), b => b.Durum != KontrolDurumu.Uygun && b.OrnekKural);
        Assert.Contains(etkilesimSonucu.Kalemler, k => k.Etkilesimler.Count > 0);
    }

    [Fact]
    public async Task E09_Ayni_Hastaya_Birden_Cok_Senaryosunda_Ayni_Hastanin_Kardes_Receteleri_Gelir()
    {
        foreach (var no in Numaralar(20))
        {
            var uretilen = await _uretici.UretAsync(no, Bugun, ReceteSenaryosu.AyniHastayaBirdenCok);

            Assert.NotNull(uretilen);
            Assert.InRange(uretilen.Kardesler.Count, 1, EReceteUretici.EnFazlaKardes);
            Assert.All(uretilen.Kardesler, k =>
            {
                Assert.NotEqual(no, k.EReceteNo);
                Assert.Equal(uretilen.Ana.HastaAdSoyad, k.HastaAdSoyad);
                Assert.Equal(uretilen.Ana.KatilimStatusu, k.KatilimStatusu);
            });
            Assert.Equal(uretilen.Tumu.Count(), uretilen.Tumu.Select(b => b.EReceteNo).Distinct().Count());
        }
    }

    [Fact]
    public async Task Stokta_Karekodlu_Ilac_Yoksa_Recete_Uretilmez()
    {
        _kaynak.Ilaclar.Clear();

        Assert.Null(await _uretici.UretAsync("7QK3M2X", Bugun));
    }

    [Fact]
    public async Task Renkli_Recetede_Yalnizca_O_Rengin_Ilaclari_Olur()
    {
        _kaynak.Ilaclar.RemoveAll(i => i.ReceteTuru == ReceteTuru.Normal);

        foreach (var no in Numaralar(30))
        {
            var bilgi = (await _uretici.UretAsync(no, Bugun))!.Ana;
            var renkler = bilgi.Ilaclar.Select(i => _kaynak.Ilaclar.Single(s => s.Ad == i.IlacAdi).ReceteTuru).Distinct().ToList();

            Assert.NotEqual(ReceteTuru.Normal, bilgi.ReceteTuru);
            Assert.Equal([bilgi.ReceteTuru], renkler);
        }
    }

    [Fact]
    public void Tohumlu_Zar_Ayni_Tohumla_Ayni_Diziyi_Verir_Ve_Sinirda_Kalir()
    {
        var a = new TohumluZar(EReceteUretici.Tohum("7QK3M2X"));
        var b = new TohumluZar(EReceteUretici.Tohum("7QK3M2X"));
        var sayilar = Enumerable.Range(0, 1000).Select(_ => a.Next(14)).ToList();

        Assert.Equal(sayilar, Enumerable.Range(0, 1000).Select(_ => b.Next(14)));
        Assert.All(sayilar, s => Assert.InRange(s, 0, 13));
        Assert.Equal(14, sayilar.Distinct().Count());
        Assert.Throws<ArgumentOutOfRangeException>(() => a.Next(0));
    }

    [Fact]
    public void Uretilen_Tc_Kimlik_Numaralari_Algoritmaya_Uyar()
    {
        var zar = new TohumluZar(7);
        for (var i = 0; i < 200; i++)
        {
            Assert.True(TcKimlikNo.GecerliMi(EReceteUretici.TcUret(zar)));
        }
    }

    [Theory]
    [InlineData("Amoksisilin 1000 mg 16 film tablet", "2x1", 1, 8)]
    [InlineData("Salbutamol 100 mcg inhaler 200 doz", "4x2", 1, 25)]
    [InlineData("Metformin 1000 mg 100 film tablet", "2x1", 2, 90)]
    [InlineData("Enoksaparin sodyum 4000 IU 2 kullanıma hazır enjektör", "1x1", 1, 2)]
    [InlineData("Teofilin 200 mg 30 değiştirilmiş salımlı tablet", "1x1", 1, 30)]
    [InlineData("DIOVAN 160 MG (28 FILM KAPLI TABLET)", "1x1", 1, 28)]
    [InlineData("CORASPIN 100 MG (30 TB)", "1x1", 1, 30)]
    [InlineData("LANSOR 30 MG 28 MİKROPELLET KAPSÜL", "1x1", 1, 28)]
    [InlineData("Majezik 100 mg 15 film kaplı tablet", "2x1", 1, 7)]
    [InlineData("Ventolin şurup 150 ml", "3x1", 1, null)]
    [InlineData("Parol 500 mg", "3x1", 1, null)]
    public void Kullanim_Suresi_Kutudaki_Adet_Ve_Dozdan_Hesaplanir(string ad, string doz, int kutu, int? beklenen)
    {
        Assert.Equal(beklenen, EReceteUretici.KullanimSuresi(ad, doz, kutu));
    }

    [Fact]
    public void Kutudaki_Adet_Bulunamazsa_Sure_Gruba_Gore_Uretilir_Bir_Gun_Yazilmaz()
    {
        var zar = new TohumluZar(5);
        var antibiyotik = EReceteBolumleri.Tumu.SelectMany(b => b.Gruplar).First(g => g.AtcOneki.StartsWith("J01"));
        var raporlu = EReceteBolumleri.Tumu.SelectMany(b => b.Gruplar).First(g => g.Raporlu);
        for (var i = 0; i < 50; i++)
        {
            Assert.InRange(EReceteUretici.TahminiSure(antibiyotik, zar), 5, 10);
            Assert.InRange(EReceteUretici.TahminiSure(raporlu, zar), 30, 90);
        }
    }

    private (MedulaSimulatoru Simulator, SimulatorAyarlari Ayarlar) Simulator()
    {
        var ayarlar = new SimulatorAyarlari { YanitGecikmesi = TimeSpan.Zero };
        var saat = new ZamanlayiciliSahteSaat(new DateTime(2026, 12, 22, 7, 0, 0, DateTimeKind.Utc));
        return (new MedulaSimulatoru(ayarlar, saat, _uretici), ayarlar);
    }

    [Fact]
    public async Task Medula_Bicime_Uymayan_Numarada_Bulunamadi_Yerine_Bicimi_Soyler()
    {
        var (simulator, _) = Simulator();

        var sonuc = await simulator.EReceteSorgulaAsync("AB12ŞD3");

        Assert.False(sonuc.OnaylandiMi);
        Assert.Contains("7 karakter", sonuc.Mesaj);
        Assert.DoesNotContain("bulunamadı", sonuc.Mesaj);
    }

    [Fact]
    public async Task Medula_Bicime_Uyan_Her_Numaraya_Recete_Verir_Ve_Sabit_Demo_Receteleri_Degismez()
    {
        var (simulator, _) = Simulator();

        var uretilen = await simulator.EReceteSorgulaAsync("7qk3m2x");
        var sabit = await simulator.EReceteSorgulaAsync("1MK2601");

        Assert.True(uretilen.OnaylandiMi);
        Assert.Equal("7QK3M2X", uretilen.EReceteBilgisi!.EReceteNo);
        Assert.Equal("Mehmet Kaya", sabit.EReceteBilgisi!.HastaAdSoyad);
        Assert.Equal(2, sabit.EReceteBilgisi.Ilaclar.Count);
    }

    [Fact]
    public async Task Medula_Senaryo_Secimi_Yalnizca_Henuz_Sorgulanmamis_Numarayi_Etkiler()
    {
        var (simulator, ayarlar) = Simulator();
        var numaralar = Numaralar(2);
        ayarlar.SiradakiReceteSenaryosu = ReceteSenaryosu.Uygun;
        var once = (await simulator.EReceteSorgulaAsync(numaralar[0])).EReceteBilgisi!;

        ayarlar.SiradakiReceteSenaryosu = ReceteSenaryosu.Etkilesimli;
        var tekrar = (await simulator.EReceteSorgulaAsync(numaralar[0])).EReceteBilgisi!;
        var yeni = (await simulator.EReceteSorgulaAsync(numaralar[1])).EReceteBilgisi!;

        Assert.Same(once, tekrar);
        Assert.Equal(ReceteSenaryosu.Uygun, Sinif(once));
        Assert.True(EReceteUretici.SenaryoyaUyarMi(_uretici.KontrolEt(yeni, _kaynak.Kurallar, _kaynak.HastaninGecmisi(yeni.HastaAdSoyad)), ReceteSenaryosu.Etkilesimli));
    }

    [Fact]
    public async Task E09_Kayitli_Demo_Hastasina_Uretilen_Recetede_Yalnizca_Birlikte_Uretilen_Kardesler_Gelir()
    {
        var (simulator, _) = Simulator();
        EReceteBilgisi? tek = null;
        EReceteBilgisi? kardesli = null;
        foreach (var no in Numaralar(400))
        {
            var bilgi = (await simulator.EReceteSorgulaAsync(no)).EReceteBilgisi!;
            if (bilgi.HastaAdSoyad != "Mehmet Kaya")
            {
                continue;
            }
            var diger = (await simulator.HastaninEReceteleriniSorgulaAsync(bilgi.HastaAdSoyad, bilgi.HastaTcKimlikNo, no)).EReceteNolari!;
            Assert.DoesNotContain(diger, DemoEReceteleri.Numaralar.Contains);
            if (diger.Count == 1)
            {
                tek ??= bilgi;
                Assert.Equal(no, diger[0]);
            }
            else
            {
                kardesli ??= bilgi;
                Assert.All(diger.Where(n => n != no), n => Assert.True(simulator.UretildiMi(n)));
            }
        }
        Assert.NotNull(tek);
        Assert.NotNull(kardesli);

        var sabit = (await simulator.HastaninEReceteleriniSorgulaAsync("Mehmet Kaya", null, "1MK2601")).EReceteNolari!;
        Assert.Equal(3, sabit.Count);
        Assert.All(sabit, n => Assert.Contains(n, DemoEReceteleri.Numaralar));
    }

    [Fact]
    public async Task E09_Medula_Uretilen_Kardes_Receteleri_Hastanin_Diger_Receteleri_Olarak_Verir()
    {
        var (simulator, ayarlar) = Simulator();
        ayarlar.SiradakiReceteSenaryosu = ReceteSenaryosu.AyniHastayaBirdenCok;
        var ana = (await simulator.EReceteSorgulaAsync("7QK3M2X")).EReceteBilgisi!;

        var diger = await simulator.HastaninEReceteleriniSorgulaAsync(ana.HastaAdSoyad, ana.HastaTcKimlikNo, ana.EReceteNo);

        Assert.True(diger.EReceteNolari!.Count >= 2);
        Assert.Contains("7QK3M2X", diger.EReceteNolari);
        foreach (var no in diger.EReceteNolari.Where(n => n != "7QK3M2X"))
        {
            var kardes = (await simulator.EReceteSorgulaAsync(no)).EReceteBilgisi!;
            Assert.Equal(ana.HastaAdSoyad, kardes.HastaAdSoyad);
        }
    }

    [Fact]
    public async Task Medula_Ureticisiz_Ya_Da_Stoksuz_Bilinmeyen_Numarada_Bulunamadi_Der()
    {
        _kaynak.Ilaclar.Clear();
        var (simulator, _) = Simulator();

        var sonuc = await simulator.EReceteSorgulaAsync("7QK3M2X");

        Assert.False(sonuc.OnaylandiMi);
        Assert.Contains("bulunamadı", sonuc.Mesaj);
    }

    [Fact]
    public void Siradaki_Recete_Senaryosu_Varsayilanda_Rastgeledir_Secilir_Ve_Sifirlanir()
    {
        var ayarlar = new SimulatorAyarlari();
        Assert.Equal(ReceteSenaryosu.Rastgele, ayarlar.SiradakiReceteSenaryosu);

        ayarlar.SiradakiReceteSenaryosu = ReceteSenaryosu.Etkilesimli;
        Assert.Equal(ReceteSenaryosu.Etkilesimli, ayarlar.SiradakiReceteSenaryosu);

        ayarlar.VarsayilanaDon();
        Assert.Equal(ReceteSenaryosu.Rastgele, ayarlar.SiradakiReceteSenaryosu);
    }

    [Fact]
    public void Tanimsiz_Recete_Senaryosu_Reddedilir()
    {
        var ayarlar = new SimulatorAyarlari();

        Assert.Throws<ArgumentOutOfRangeException>(() => ayarlar.SiradakiReceteSenaryosu = (ReceteSenaryosu)99);
        Assert.Equal(ReceteSenaryosu.Rastgele, ayarlar.SiradakiReceteSenaryosu);
    }
}
