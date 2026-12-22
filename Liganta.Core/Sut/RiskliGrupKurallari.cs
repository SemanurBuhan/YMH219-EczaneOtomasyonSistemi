namespace Liganta.Core.Sut;

public static class RiskliGrupKurallari
{
    public const string GabapentinTaniKodu = "GABAPENTIN-TANI";

    public const string OrnekKaynak = "Örnek kural: SUT'tan sadeleştirilmiş demo içeriği; gerçek kullanımdan önce güncel SUT metniyle doğrulanır";

    public static IReadOnlyList<SutKurali> Olustur(DateOnly baslangic, DateTime onayZamani)
    {
        var kurallar = new List<SutKurali>
        {
            Yeni("STATIN-LDL", RiskliIlacGrubu.Statin, "Statin için raporda ya da reçetede LDL kolesterol değeri bulunmalı",
                SutKuralTipi.LaboratuvarEsigi, SutKapsamTipi.Atc, "C10AA", """{"test":"LDL","birim":"mg/dL","enAz":130}""", SutKuralSonucu.Uyari, baslangic),
            Yeni("LIPID-RAPOR", RiskliIlacGrubu.EzetimibVeDigerLipid, "Ezetimib ve statin dışı lipid ilaçları raporlu ilaç olarak verilir",
                SutKuralTipi.BelgeSarti, SutKapsamTipi.Atc, "C10AX", """{"belge":"uzman hekim raporu"}""", SutKuralSonucu.Risk, baslangic),
            Yeni("STRIP-MIKTAR", RiskliIlacGrubu.KanSekeriStribi, "Kan şekeri stribi için üç aylık miktar sınırı aşılmamalı",
                SutKuralTipi.MiktarSiniri, SutKapsamTipi.UrunGrubu, "kan-sekeri-stribi", """{"enFazlaAdet":300,"gunAraligi":90}""", SutKuralSonucu.Uyari, baslangic),
            Yeni("IGNE-MIKTAR", RiskliIlacGrubu.IgneUcu, "İğne ucu miktarı insülin kullanımıyla uyumlu olmalı",
                SutKuralTipi.MiktarSiniri, SutKapsamTipi.UrunGrubu, "igne-ucu", """{"enFazlaAdet":200,"gunAraligi":90}""", SutKuralSonucu.Uyari, baslangic),
            Yeni("LABA-LAMA-IKS", RiskliIlacGrubu.LabaLamaIks, "Üçlü inhaler kombinasyonu raporsuz verilmez",
                SutKuralTipi.RaporsuzKombinasyonYasagi, SutKapsamTipi.Atc, "R03AL", """{"raporGerekli":true}""", SutKuralSonucu.Risk, baslangic),
            Yeni("MONTELUKAST-ARA", RiskliIlacGrubu.Montelukast, "Montelukast aynı hastaya belirlenen aralıktan sık verilmemeli",
                SutKuralTipi.SureVeAra, SutKapsamTipi.Atc, "R03DC", """{"enAzGunAraligi":25}""", SutKuralSonucu.Uyari, baslangic),
            Yeni("GABAPENTIN-DOZ", RiskliIlacGrubu.Gabapentin, "Gabapentin günlük doz üst sınırı aşılmamalı",
                SutKuralTipi.Doz, SutKapsamTipi.EtkenMadde, "gabapentin", """{"gunlukEnFazlaMg":3600}""", SutKuralSonucu.Uyari, baslangic),
            Yeni(GabapentinTaniKodu, RiskliIlacGrubu.Gabapentin, "Gabapentin raporunda kabul edilen tanı kodlarından biri bulunmalı",
                SutKuralTipi.TaniEndikasyonEslesmesi, SutKapsamTipi.EtkenMadde, "gabapentin", """{"endikasyonGerekli":true,"taniKodlari":["G63.2","M79.2","G89.2"]}""", SutKuralSonucu.Uyari, baslangic),
            Yeni("DMAH-SURE", RiskliIlacGrubu.DmahHeparin, "DMAH tedavi süresi reçetedeki endikasyona uygun olmalı",
                SutKuralTipi.TaniEndikasyonEslesmesi, SutKapsamTipi.Atc, "B01AB", """{"endikasyonGerekli":true}""", SutKuralSonucu.Uyari, baslangic),
            Yeni("5ARI-BRANS", RiskliIlacGrubu.FinasteridVeDutasterid, "Finasterid ve dutasterid uzman hekim reçetesiyle verilir",
                SutKuralTipi.UzmanHekimBransi, SutKapsamTipi.Atc, "G04CB", """{"branslar":["üroloji"]}""", SutKuralSonucu.Uyari, baslangic),
            Yeni("ENTERAL-RAPOR", RiskliIlacGrubu.EnteralBeslenme, "Enteral beslenme ürünleri için rapor süresi geçerli olmalı",
                SutKuralTipi.RaporGecerlilikSuresi, SutKapsamTipi.UrunGrubu, "enteral-beslenme", """{"enFazlaAy":6}""", SutKuralSonucu.Risk, baslangic),
            Yeni("KIRMIZI-ONKOSUL", RiskliIlacGrubu.KirmiziRecete, "Kırmızı reçeteli ilaçta daha önce verilen miktar ve süre kontrol edilmeli",
                SutKuralTipi.IlacGecmisiOnKosulu, SutKapsamTipi.ReceteTuru, "Kirmizi", """{"gecmisGun":30}""", SutKuralSonucu.Uyari, baslangic)
        };
        foreach (var kural in kurallar)
        {
            kural.OnayiSistemdenVer(onayZamani);
        }
        return kurallar;
    }

    private static SutKurali Yeni(string kod, RiskliIlacGrubu grup, string aciklama, SutKuralTipi tip, SutKapsamTipi kapsam, string deger, string kosul, SutKuralSonucu sonuc, DateOnly baslangic) =>
        new(kod, grup, aciklama, tip, kapsam, deger, kosul, sonuc, baslangic, OrnekKaynak);
}
