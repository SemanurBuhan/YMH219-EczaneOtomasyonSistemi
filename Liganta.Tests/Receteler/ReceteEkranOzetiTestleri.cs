using Liganta.Core.Receteler;
using Liganta.Core.Urunler;

namespace Liganta.Tests.Receteler;

public class ReceteEkranOzetiTestleri
{
    private static readonly DateTime Simdi = new(2026, 12, 21, 13, 0, 0, DateTimeKind.Utc);

    private static Recete Recete()
    {
        var recete = new Recete("1MK2601", Guid.NewGuid(), "Dr. Selim Ateş", null, new DateOnly(2026, 12, 21), ReceteTuru.Normal, KatilimStatusu.Calisan, Simdi, Guid.NewGuid());
        recete.KalemEkle("Atorvastatin 20 mg", "Atorvastatin", "C10AA05", "1x1", 1, 30);
        recete.KalemEkle("Metformin 1000 mg", "Metformin hidroklorür", "A10BA02", "2x1", 2, 50, Guid.NewGuid());
        return recete;
    }

    [Fact]
    public void Okutulmayan_Kutular_Sayilir_Ve_Adim_Karekod_Okutmadir()
    {
        var recete = Recete();
        recete.KutuEsle(recete.Kalemler[1].Id, Guid.NewGuid(), Guid.NewGuid(), "Glifor 1000 mg", "k1", 80m, Simdi);

        var ozet = ReceteEkranOzeti.Olustur(recete);

        Assert.Equal(ReceteAdimi.KarekodlariOkut, ozet.Adim);
        Assert.Equal("Okutulmadı", ozet.Satirlar[0].KarekodDurumu);
        Assert.Equal("1/2 okutuldu", ozet.Satirlar[1].KarekodDurumu);
        Assert.Equal("Metformin 1000 mg → Glifor 1000 mg", ozet.Satirlar[1].GorunenAd);
        Assert.Contains("2 kutu daha", ozet.DurumMetni);
        Assert.False(ozet.GonderilebilirMi);
        Assert.True(ozet.Satirlar[1].RaporluMu);
    }

    [Fact]
    public void Kutular_Tamamlaninca_Gonderilebilir_Ve_Hasta_Kurum_Paylari_Satirlara_Dagilir()
    {
        var recete = Recete();
        recete.KutuEsle(recete.Kalemler[0].Id, Guid.NewGuid(), Guid.NewGuid(), "Atorvastatin 20 mg", "a", 100m, Simdi);
        recete.KutuEsle(recete.Kalemler[1].Id, Guid.NewGuid(), Guid.NewGuid(), "Metformin 1000 mg", "m1", 80m, Simdi);
        recete.KutuEsle(recete.Kalemler[1].Id, Guid.NewGuid(), Guid.NewGuid(), "Metformin 1000 mg", "m2", 80m, Simdi);
        recete.KatilimPayiAta(KatilimPayiHesaplayici.Hesapla(recete, []));

        var ozet = ReceteEkranOzeti.Olustur(recete);

        Assert.Equal(ReceteAdimi.KontrolEt, ozet.Adim);
        Assert.True(ozet.GonderilebilirMi);
        Assert.Equal(20m, ozet.Satirlar[0].HastaOder);
        Assert.Equal(80m, ozet.Satirlar[0].KurumOder);
        Assert.Equal(ozet.HastaToplami + ozet.KurumToplami, recete.IlacToplami);
        Assert.Equal(3.76m, ozet.ReceteBasiPay);
    }

    [Fact]
    public void Gonderilen_Recete_Odeme_Adimina_Gecer_Ödenince_Tamamlanir()
    {
        var recete = Recete();
        foreach (var kalem in recete.Kalemler)
        {
            for (var i = 0; i < kalem.KutuAdedi; i++)
            {
                recete.KutuEsle(kalem.Id, Guid.NewGuid(), Guid.NewGuid(), kalem.IlacAdi, $"{kalem.SiraNo}-{i}", 50m, Simdi);
            }
        }
        recete.GidenKutusunaAl(Simdi);

        Assert.Equal(ReceteAdimi.Odeme, ReceteEkranOzeti.Olustur(recete).Adim);
        Assert.Contains("giden kutusunda", ReceteEkranOzeti.Olustur(recete).DurumMetni);

        recete.SatisaBagla(Guid.NewGuid(), Simdi);

        Assert.Equal(ReceteAdimi.Tamamlandi, ReceteEkranOzeti.Olustur(recete).Adim);
    }

    [Theory]
    [InlineData("2x1", "Metformin, günde 2 kez 1, 50 gün")]
    [InlineData("1 X 2", "Metformin, günde 1 kez 2, 50 gün")]
    [InlineData("gerektiğinde", "Metformin, gerektiğinde, 50 gün")]
    public void Doz_Okunur_Metne_Cevrilir(string doz, string beklenen)
    {
        Assert.Equal(beklenen, ReceteEkranOzeti.KullanimMetni("Metformin", doz, 50));
    }
}
