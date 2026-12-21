using Liganta.Core.Receteler;
using Liganta.Core.Urunler;

namespace Liganta.Tests.Receteler;

public class KatilimPayiTestleri
{
    private static readonly DateTime Simdi = new(2026, 12, 21, 7, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Bugun = new(2026, 12, 21);
    private static readonly Guid HastaId = Guid.NewGuid();

    private static Recete Recete(KatilimStatusu statu, params (decimal Fiyat, Guid? RaporId)[] kalemler) =>
        KutuluRecete(statu, kalemler.Select(k => (k.Fiyat, k.RaporId, 1, (string?)null)).ToArray());

    private static Recete KutuluRecete(KatilimStatusu statu, params (decimal KutuFiyati, Guid? RaporId, int Kutu, string? Ad)[] kalemler)
    {
        var recete = new Recete("4ZA2601", HastaId, "Dr. Burak Şen", null, Bugun, ReceteTuru.Normal, statu, Simdi, Guid.NewGuid());
        var sira = 0;
        foreach (var (fiyat, raporId, kutu, ad) in kalemler)
        {
            sira++;
            var kalem = recete.KalemEkle(ad ?? $"İlaç {sira}", $"Etken {sira}", null, "1x1", kutu, 30, raporId);
            for (var i = 0; i < kutu; i++)
            {
                recete.KutuEsle(kalem.Id, Guid.NewGuid(), Guid.NewGuid(), kalem.IlacAdi, $"k{sira}-{i}", fiyat, Simdi);
            }
        }
        return recete;
    }

    [Fact]
    public void Calisan_Yuzde_Yirmi_Ve_Uc_Kutuya_Kadar_3_76_Sabit_Pay_Oder()
    {
        var hesap = KatilimPayiHesaplayici.Hesapla(Recete(KatilimStatusu.Calisan, (100m, null), (50.55m, null)), []);

        Assert.Equal(30.11m, hesap.IlacKatilimi);
        Assert.Equal(3.76m, hesap.ReceteBasiPay);
        Assert.Equal(33.87m, hesap.ToplamKatilimPayi);
        Assert.Equal(116.68m, hesap.KurumPayi);
    }

    [Fact]
    public void Emekli_Yuzde_On_Oder_Ucten_Fazla_Kutuda_Her_Ek_Kutu_1_25()
    {
        var hesap = KatilimPayiHesaplayici.Hesapla(KutuluRecete(KatilimStatusu.Emekli, (100m, null, 3, null), (100m, null, 2, null)), []);

        Assert.Equal(50m, hesap.IlacKatilimi);
        Assert.Equal(6.26m, hesap.ReceteBasiPay);
    }

    [Fact]
    public void Enjektabl_Ve_Beslenme_Urunu_Kutu_Sayisina_Bakilmadan_Bir_Kutu_Sayilir()
    {
        var hesap = KatilimPayiHesaplayici.Hesapla(KutuluRecete(KatilimStatusu.Calisan,
            (50m, null, 5, "Enoksaparin sodyum 4000 IU 2 kullanıma hazır enjektör"),
            (40m, null, 4, "Enteral beslenme ürünü 500 ml"),
            (10m, null, 2, "Parasetamol 500 mg 20 tablet")), []);

        Assert.Equal(3.76m + 1.25m, hesap.ReceteBasiPay);
    }

    [Fact]
    public void Recete_Tarihindeki_Donem_Kullanilir_Ve_Kaynagi_Bellidir()
    {
        var donem = KatilimPayiKurallari.DonemBul(new DateOnly(2026, 12, 21));

        Assert.Equal(new DateOnly(2026, 1, 1), donem.GecerlilikBaslangici);
        Assert.Contains("33124", donem.Kaynak);
        Assert.Equal(0m, KatilimPayiKurallari.ReceteBasiPay(KatilimStatusu.Muaf, 10, new DateOnly(2026, 12, 21)));
    }

    [Fact]
    public void Gecerli_Raporlu_Ilacta_Yuzde_Pay_Alinmaz_Suresi_Dolmus_Raporda_Alinir()
    {
        var gecerli = new Rapor(HastaId, "R1", "E11", null, Bugun.AddDays(-30), Bugun.AddDays(30));
        var dolmus = new Rapor(HastaId, "R2", "I10", null, Bugun.AddDays(-400), Bugun.AddDays(-1));
        var recete = Recete(KatilimStatusu.Calisan, (200m, gecerli.Id), (100m, dolmus.Id));

        var hesap = KatilimPayiHesaplayici.Hesapla(recete, [gecerli, dolmus]);

        Assert.True(hesap.Kalemler[0].RaporluMu);
        Assert.Equal(0m, hesap.Kalemler[0].KatilimPayi);
        Assert.False(hesap.Kalemler[1].RaporluMu);
        Assert.Equal(20m, hesap.Kalemler[1].KatilimPayi);
    }

    [Fact]
    public void Muaf_Hasta_Hic_Katilim_Payi_Odemez()
    {
        var hesap = KatilimPayiHesaplayici.Hesapla(Recete(KatilimStatusu.Muaf, (500m, null)), []);

        Assert.Equal(0m, hesap.ToplamKatilimPayi);
        Assert.Equal(500m, hesap.KurumPayi);
    }

    [Fact]
    public void Katilim_Payi_Ilac_Tutarini_Gecmez()
    {
        var hesap = KatilimPayiHesaplayici.Hesapla(Recete(KatilimStatusu.Calisan, (2m, null)), []);

        Assert.Equal(2m, hesap.ToplamKatilimPayi);
        Assert.Equal(0m, hesap.KurumPayi);
    }

    [Fact]
    public void Hesap_Receteye_Yazilir_Ve_Kutu_Degisince_Sifirlanir()
    {
        var recete = Recete(KatilimStatusu.Calisan, (100m, null));
        recete.KatilimPayiAta(KatilimPayiHesaplayici.Hesapla(recete, []));
        Assert.Equal(23.76m, recete.ToplamKatilimPayi);

        recete.KutuEslemesiniKaldir(recete.Kalemler[0].Kutular[0].Id, Simdi);

        Assert.Equal(0m, recete.ToplamKatilimPayi);
    }
}
