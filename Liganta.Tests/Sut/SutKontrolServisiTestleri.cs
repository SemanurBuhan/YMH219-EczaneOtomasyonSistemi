using Liganta.Core.Receteler;
using Liganta.Core.Sut;
using Liganta.Core.Urunler;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Sut;

public class SutKontrolServisiTestleri
{
    private static readonly Guid HastaId = Guid.NewGuid();
    private readonly SahteSutKuralRepository _kurallar = new();
    private readonly SahteReceteRepository _receteler = new();
    private readonly SutKontrolServisi _servis;

    public SutKontrolServisiTestleri()
    {
        _servis = new SutKontrolServisi(_kurallar, _receteler, new SutKuralMotoru());
    }

    private static SutKurali DozKurali(int sinirMg, DateOnly baslangic, bool onayli = true)
    {
        var kural = new SutKurali("GABAPENTIN-DOZ", RiskliIlacGrubu.Gabapentin, "Gabapentin günlük doz sınırı", SutKuralTipi.Doz, SutKapsamTipi.EtkenMadde,
            "gabapentin", $$"""{"gunlukEnFazlaMg":{{sinirMg}}}""", SutKuralSonucu.Uyari, baslangic, RiskliGrupKurallari.OrnekKaynak);
        if (onayli)
        {
            kural.OnayiSistemdenVer(DateTime.UtcNow);
        }
        return kural;
    }

    private static Recete Gabapentinli(DateOnly tarih, string no = "1MK2601", string doz = "3x1")
    {
        var recete = new Recete(no, HastaId, "Dr. Ayşe Yılmaz", "Nöroloji", tarih, ReceteTuru.Normal, KatilimStatusu.Calisan, DateTime.UtcNow, Guid.NewGuid());
        recete.KalemEkle("Gabapentin 800 mg 50 tablet", "Gabapentin", "N03AX12", doz, 1, 30);
        return recete;
    }

    private void IkiSurumluKural()
    {
        var eski = DozKurali(3600, new DateOnly(2026, 1, 1));
        eski.Sonlandir(new DateOnly(2026, 6, 30));
        _kurallar.Kurallar.Add(eski);
        _kurallar.Kurallar.Add(DozKurali(2000, new DateOnly(2026, 7, 1)));
    }

    [Fact]
    public async Task E02_Eski_Tarihli_Recete_O_Tarihte_Gecerli_Kural_Surumuyle_Kontrol_Edilir()
    {
        IkiSurumluKural();

        var sonuc = await _servis.KontrolEtAsync(Gabapentinli(new DateOnly(2026, 5, 10)));

        Assert.Equal(KontrolDurumu.Uygun, sonuc.Durum);
        Assert.Contains("3.600 mg", sonuc.Kalemler[0].Bulgular[0].Gerekce);
    }

    [Fact]
    public async Task E02_Yeni_Tarihli_Recete_Yeni_Kural_Surumuyle_Kontrol_Edilir()
    {
        IkiSurumluKural();

        var sonuc = await _servis.KontrolEtAsync(Gabapentinli(new DateOnly(2026, 12, 22)));

        Assert.Equal(KontrolDurumu.Uyari, sonuc.Durum);
        Assert.Contains("2.000 mg", sonuc.Kalemler[0].Bulgular[0].Gerekce);
        Assert.Equal(1, sonuc.UygulananKuralSayisi);
    }

    [Fact]
    public async Task E02_Onaylanmamis_Kural_Recete_Kontrolune_Girmez()
    {
        _kurallar.Kurallar.Add(DozKurali(1000, new DateOnly(2026, 1, 1), onayli: false));

        var sonuc = await _servis.KontrolEtAsync(Gabapentinli(new DateOnly(2026, 12, 22)));

        Assert.Equal(0, sonuc.UygulananKuralSayisi);
        Assert.Equal(KontrolDurumu.Uygun, sonuc.Durum);
    }

    [Fact]
    public void E02_Ayni_Koddan_Iki_Surum_Ayni_Gunde_Gecerliyse_Son_Baslayan_Secilir()
    {
        var eski = DozKurali(3600, new DateOnly(2026, 1, 1));
        var yeni = DozKurali(2000, new DateOnly(2026, 7, 1));

        var secilen = new SutKuralMotoru().GecerliKurallariSec([eski, yeni], new DateOnly(2026, 12, 22));

        Assert.Same(yeni, Assert.Single(secilen));
    }

    [Fact]
    public async Task Hastanin_Gonderilmis_Receteleri_Gecmis_Olarak_Kurallara_Girer()
    {
        _kurallar.Kurallar.Add(new SutKurali("GABA-ARA", null, "Gabapentin aralığı", SutKuralTipi.SureVeAra, SutKapsamTipi.EtkenMadde, "gabapentin",
            """{"enAzGunAraligi":25}""", SutKuralSonucu.Uyari, new DateOnly(2026, 1, 1), RiskliGrupKurallari.OrnekKaynak));
        _kurallar.Kurallar[0].OnayiSistemdenVer(DateTime.UtcNow);
        var onceki = Gabapentinli(new DateOnly(2026, 12, 12), "1MK2500");
        onceki.KutuEsle(onceki.Kalemler[0].Id, Guid.NewGuid(), Guid.NewGuid(), "Gabapentin 800 mg 50 tablet", "010869", 100m, DateTime.UtcNow);
        onceki.GidenKutusunaAl(DateTime.UtcNow);
        var iptalEdilen = Gabapentinli(new DateOnly(2026, 12, 20), "1MK2550");
        iptalEdilen.IptalEt(DateTime.UtcNow);
        _receteler.Receteler.AddRange([onceki, iptalEdilen]);

        var sonuc = await _servis.KontrolEtAsync(Gabapentinli(new DateOnly(2026, 12, 22)));

        Assert.Equal(KontrolDurumu.Uyari, sonuc.Durum);
        Assert.Contains("10 gün", sonuc.Kalemler[0].Bulgular[0].Gerekce);
    }
}
