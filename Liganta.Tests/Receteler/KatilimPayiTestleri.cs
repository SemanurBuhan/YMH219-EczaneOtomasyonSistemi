using Liganta.Core.Receteler;
using Liganta.Core.Urunler;

namespace Liganta.Tests.Receteler;

public class KatilimPayiTestleri
{
    private static readonly DateTime Simdi = new(2026, 12, 21, 7, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Bugun = new(2026, 12, 21);
    private static readonly Guid HastaId = Guid.NewGuid();

    private static Recete Recete(KatilimStatusu statu, params (decimal Fiyat, Guid? RaporId)[] kalemler)
    {
        var recete = new Recete("4ZA2601", HastaId, "Dr. Burak Şen", null, Bugun, ReceteTuru.Normal, statu, Simdi, Guid.NewGuid());
        var sira = 0;
        foreach (var (fiyat, raporId) in kalemler)
        {
            sira++;
            var kalem = recete.KalemEkle($"İlaç {sira}", $"Etken {sira}", null, "1x1", 1, 30, raporId);
            recete.KutuEsle(kalem.Id, Guid.NewGuid(), Guid.NewGuid(), $"İlaç {sira}", $"k{sira}", fiyat, Simdi);
        }
        return recete;
    }

    [Fact]
    public void Calisan_Yuzde_Yirmi_Ve_Uc_Kaleme_Kadar_Sabit_Pay_Oder()
    {
        var hesap = KatilimPayiHesaplayici.Hesapla(Recete(KatilimStatusu.Calisan, (100m, null), (50.55m, null)), []);

        Assert.Equal(30.11m, hesap.IlacKatilimi);
        Assert.Equal(3.00m, hesap.ReceteBasiPay);
        Assert.Equal(33.11m, hesap.ToplamKatilimPayi);
        Assert.Equal(117.44m, hesap.KurumPayi);
    }

    [Fact]
    public void Emekli_Yuzde_On_Oder_Ucten_Fazla_Kalemde_Her_Ek_Kalem_Bir_Lira()
    {
        var hesap = KatilimPayiHesaplayici.Hesapla(Recete(KatilimStatusu.Emekli, (100m, null), (100m, null), (100m, null), (100m, null), (100m, null)), []);

        Assert.Equal(50m, hesap.IlacKatilimi);
        Assert.Equal(5.00m, hesap.ReceteBasiPay);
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
        Assert.Equal(23m, recete.ToplamKatilimPayi);

        recete.KutuEslemesiniKaldir(recete.Kalemler[0].Kutular[0].Id, Simdi);

        Assert.Equal(0m, recete.ToplamKatilimPayi);
    }
}
