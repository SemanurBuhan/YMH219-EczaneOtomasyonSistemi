using System.Diagnostics;
using Liganta.Core.Receteler;
using Liganta.Core.Sut;
using Liganta.Core.Urunler;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Sut;

[CollectionDefinition(Ad, DisableParallelization = true)]
public sealed class HizOlcumuKoleksiyonu
{
    public const string Ad = "Hız ölçümü";
}

[Collection(HizOlcumuKoleksiyonu.Ad)]
public class KontrolHiziTestleri
{
    private static readonly DateOnly ReceteTarihi = new(2026, 12, 22);
    private static readonly Guid HastaId = Guid.NewGuid();

    private static readonly (SutKuralTipi Tip, string Kosul)[] Ornekler =
    [
        (SutKuralTipi.Doz, """{"gunlukEnFazlaMg":3600}"""),
        (SutKuralTipi.RaporGecerlilikSuresi, """{"enFazlaAy":6}"""),
        (SutKuralTipi.TaniEndikasyonEslesmesi, """{"taniKodlari":["I10"]}"""),
        (SutKuralTipi.IlacGecmisiOnKosulu, """{"gecmisGun":60}"""),
        (SutKuralTipi.LaboratuvarEsigi, """{"test":"LDL","enAz":130}"""),
        (SutKuralTipi.RaporsuzKombinasyonYasagi, """{"birlikteAtc":["C09"]}"""),
        (SutKuralTipi.MiktarSiniri, """{"enFazlaAdet":300,"gunAraligi":90}"""),
        (SutKuralTipi.BelgeSarti, """{"belge":"uzman hekim raporu"}"""),
        (SutKuralTipi.UzmanHekimBransi, """{"branslar":["kardiyoloji"]}"""),
        (SutKuralTipi.SureVeAra, """{"enAzGunAraligi":25}""")
    ];

    private static (SutKontrolServisi Servis, Recete Recete) BuyukSenaryo()
    {
        var kurallar = new SahteSutKuralRepository();
        for (var i = 0; i < 500; i++)
        {
            var (tip, kosul) = Ornekler[i % Ornekler.Length];
            var kural = new SutKurali($"HIZ-{i:000}", null, "Hız testi kuralı", tip, SutKapsamTipi.Atc, "C", kosul, SutKuralSonucu.Uyari, new DateOnly(2026, 1, 1), RiskliGrupKurallari.OrnekKaynak);
            kural.OnayiSistemdenVer(DateTime.UtcNow);
            kurallar.Kurallar.Add(kural);
        }
        var receteler = new SahteReceteRepository();
        for (var r = 0; r < 40; r++)
        {
            var eski = new Recete($"ESKI{r:000}", HastaId, "Dr. Test", "Kardiyoloji", ReceteTarihi.AddDays(-2 * r - 1), ReceteTuru.Normal, KatilimStatusu.Calisan, DateTime.UtcNow, Guid.NewGuid());
            for (var k = 0; k < 5; k++)
            {
                var kalem = eski.KalemEkle($"Ilac {k} 10 mg 30 tablet", $"Etken {k}", $"C0{k}AA0{k}", "1x1", 1, 30);
                eski.KutuEsle(kalem.Id, Guid.NewGuid(), Guid.NewGuid(), "Kutu", "karekod", 10m, DateTime.UtcNow);
            }
            eski.GidenKutusunaAl(DateTime.UtcNow);
            receteler.Receteler.Add(eski);
        }
        var recete = new Recete("1MK2601", HastaId, "Dr. Test", "Kardiyoloji", ReceteTarihi, ReceteTuru.Normal, KatilimStatusu.Calisan, DateTime.UtcNow, Guid.NewGuid());
        for (var k = 0; k < 20; k++)
        {
            recete.KalemEkle($"Ilac {k} 20 mg 30 tablet", $"Etken {k}", $"C{k % 10:00}AA{k:00}", "2x1", 2, 30);
        }
        return (new SutKontrolServisi(kurallar, receteler, new SutKuralMotoru()), recete);
    }

    [Fact]
    public async Task E07_Yirmi_Ilac_500_Kural_Ve_200_Gecmis_Ilac_1_Saniyeden_Kisa_Surede_Kontrol_Edilir()
    {
        var (servis, recete) = BuyukSenaryo();
        await servis.KontrolEtAsync(recete);

        var enIyi = long.MaxValue;
        ReceteKontrolSonucu? sonuc = null;
        for (var i = 0; i < 3; i++)
        {
            var sure = Stopwatch.StartNew();
            sonuc = await servis.KontrolEtAsync(recete);
            enIyi = Math.Min(enIyi, sure.ElapsedMilliseconds);
        }

        Assert.Equal(20, sonuc!.Kalemler.Count);
        Assert.Equal(500, sonuc.UygulananKuralSayisi);
        Assert.True(enIyi < 1000, $"Kontrol {enIyi} ms sürdü.");
    }

    [Fact]
    public async Task E07_Iptal_Edilen_Kontrol_Sonuc_Vermeden_Durur()
    {
        var (servis, recete) = BuyukSenaryo();
        using var iptal = new CancellationTokenSource();
        iptal.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => servis.KontrolEtAsync(recete, iptal.Token));
    }
}
