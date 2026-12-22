using Liganta.Core.Receteler;
using Liganta.Core.Sut;
using Liganta.Core.Urunler;

namespace Liganta.Tests.Sut;

public class KontrolPaneliIcerigiTestleri
{
    private static readonly DateOnly ReceteTarihi = new(2026, 12, 22);

    private static Recete Recete(string? brans = "Aile hekimliği") =>
        new("1MK2601", Guid.NewGuid(), "Dr. Selin Aydın", brans, ReceteTarihi, ReceteTuru.Normal, KatilimStatusu.Emekli, DateTime.UtcNow, Guid.NewGuid());

    private static ReceteKontrolSonucu Kontrol(Recete recete) =>
        new SutKuralMotoru().KontrolEt(new SutKontrolBaglami(recete), RiskliGrupKurallari.Olustur(new DateOnly(2026, 1, 1), DateTime.UtcNow));

    [Theory]
    [InlineData(1, "İlaç, hastanın son 90 günde aldıklarıyla karşılaştırıldı.")]
    [InlineData(2, "2 ilaç birbiriyle ve hastanın son 90 günde aldıklarıyla karşılaştırıldı.")]
    public void E06_Etkilesim_Yok_Karti_Ilac_Sayisina_Gore_Yazilir(int ilacSayisi, string beklenen)
    {
        var recete = Recete();
        recete.KalemEkle("Pantoprazol 40 mg 28 enterik tablet", "Pantoprazol", "A02BC02", "1x1", 1, 28);
        if (ilacSayisi == 2)
        {
            recete.KalemEkle("Parasetamol 500 mg 20 tablet", "Parasetamol", "N02BE01", "3x1", 1, 6);
        }

        var kart = Assert.Single(KontrolPaneliIcerigi.Olustur(Kontrol(recete)).Kartlar, k => k.Baslik == "İlaç etkileşimi yok");

        Assert.Equal(beklenen, kart.Metin);
    }

    [Fact]
    public void E06_Sorunlu_Kartlar_Once_Gelir_Ve_Rozet_Sorun_Sayisini_Gosterir()
    {
        var recete = Recete();
        recete.KalemEkle("Atorvastatin 20 mg 30 film tablet", "Atorvastatin", "C10AA05", "1x1", 1, 30);
        recete.KalemEkle("Pantoprazol 40 mg 28 enterik tablet", "Pantoprazol", "A02BC02", "1x1", 1, 28);

        var icerik = KontrolPaneliIcerigi.Olustur(Kontrol(recete));

        Assert.Equal(KontrolDurumu.Uyari, icerik.Durum);
        Assert.Equal(2, icerik.SorunSayisi);
        Assert.Equal("2", icerik.RozetMetni);
        Assert.Equal("Atorvastatin 20 mg: Değer eksik", icerik.Kartlar[0].Baslik);
        Assert.Equal("Örnek kural · STATIN-LDL", icerik.Kartlar[0].Kaynak);
        Assert.Contains(icerik.Kartlar, k => k.Baslik == "Besin uyarısı: Atorvastatin 20 mg ve greyfurt suyu");
        Assert.Contains(icerik.Kartlar, k => k.Baslik == "İlaç etkileşimi yok" && k.Durum == KontrolDurumu.Uygun);
        Assert.Contains(icerik.Kartlar, k => k.Baslik == "Örnek kural yok" && k.Metin.StartsWith("Pantoprazol 40 mg"));
        Assert.DoesNotContain(icerik.Kartlar, k => k.Baslik == "SUT kontrolünden geçti");
        Assert.All(icerik.Kartlar.SkipWhile(k => k.Durum != KontrolDurumu.Uygun), k => Assert.Equal(KontrolDurumu.Uygun, k.Durum));
        Assert.Contains("örnek kural", KontrolPaneliIcerigi.OrnekKuralNotu);
    }

    [Fact]
    public void E06_Ayni_Recetedeki_Etkilesim_Tek_Kart_Olarak_Gorunur()
    {
        var recete = Recete();
        recete.KalemEkle("Klopidogrel 75 mg 28 film tablet", "Klopidogrel", "B01AC04", "1x1", 1, 28);
        recete.KalemEkle("Omeprazol 20 mg 28 kapsül", "Omeprazol", "A02BC01", "1x1", 1, 28);

        var icerik = KontrolPaneliIcerigi.Olustur(Kontrol(recete));

        var kart = Assert.Single(icerik.Kartlar, k => k.Baslik.StartsWith("Etkileşim:"));
        Assert.Equal(KontrolDurumu.Uyari, kart.Durum);
        Assert.DoesNotContain(icerik.Kartlar, k => k.Baslik == "İlaç etkileşimi yok");
    }

    [Fact]
    public void E06_Sorun_Yoksa_Rozet_Onay_Isaretidir()
    {
        var recete = Recete();
        recete.KalemEkle("Pantoprazol 40 mg 28 enterik tablet", "Pantoprazol", "A02BC02", "1x1", 1, 28);

        var icerik = KontrolPaneliIcerigi.Olustur(Kontrol(recete));

        Assert.Equal(0, icerik.SorunSayisi);
        Assert.Equal("✓", icerik.RozetMetni);
        Assert.Equal("Sorun bulunmadı", icerik.OzetMetni);
    }

    [Fact]
    public void Kontrol_Edilemeyen_Kural_Elle_Bakin_Etiketiyle_Sorun_Sayilir()
    {
        var recete = Recete();
        recete.KalemEkle("Gabapentin 300 mg 50 kapsül", "Gabapentin", "N03AX12", "gerektikçe", 1, 30);

        var kurallar = RiskliGrupKurallari.Olustur(new DateOnly(2026, 1, 1), DateTime.UtcNow).Where(k => k.Kod != RiskliGrupKurallari.GabapentinTaniKodu).ToList();
        var sonuc = new SutKuralMotoru().KontrolEt(new SutKontrolBaglami(recete), kurallar);
        var icerik = KontrolPaneliIcerigi.Olustur(sonuc);

        Assert.Equal("Elle bakın", KontrolEtiketi.Etiket(sonuc.Kalemler[0]));
        Assert.Equal(1, icerik.SorunSayisi);
        Assert.Equal(KontrolDurumu.KontrolEdilemedi, icerik.Kartlar[0].Durum);
    }

    [Fact]
    public void Kurala_Uyan_Ilac_Sut_Kontrolunden_Gecti_Kartinda_Gorunur()
    {
        var recete = Recete("Üroloji");
        recete.KalemEkle("Finasterid 5 mg 30 tablet", "Finasterid", "G04CB01", "1x1", 1, 30);

        var icerik = KontrolPaneliIcerigi.Olustur(Kontrol(recete));

        Assert.Contains(icerik.Kartlar, k => k.Baslik == "SUT kontrolünden geçti" && k.Metin == "Finasterid 5 mg");
        Assert.DoesNotContain(icerik.Kartlar, k => k.Baslik == "Örnek kural yok");
    }

    [Theory]
    [InlineData("Atorvastatin 20 mg 30 film tablet", "Atorvastatin 20 mg")]
    [InlineData("Kan şekeri stribi 50'li", "Kan şekeri stribi")]
    [InlineData("Levotiroksin sodyum 100 mcg 50 tablet", "Levotiroksin sodyum 100 mcg")]
    [InlineData("Aspirin", "Aspirin")]
    public void Kisa_Ad_Ilac_Adini_Birimine_Kadar_Keser(string ad, string beklenen)
    {
        Assert.Equal(beklenen, KontrolEtiketi.KisaAd(ad));
    }

    [Fact]
    public void Kalem_Etiketi_Sut_Riskini_Besin_Uyarisindan_Once_Gosterir()
    {
        var recete = Recete("Aile hekimliği");
        recete.KalemEkle("Ezetimib 10 mg 28 tablet", "Ezetimib", "C10AX09", "1x1", 1, 28);

        var kalem = Kontrol(recete).Kalemler[0];

        Assert.Equal(KontrolDurumu.Risk, kalem.Durum);
        Assert.Equal("Kesinti riski", KontrolEtiketi.Etiket(kalem));
    }
}
