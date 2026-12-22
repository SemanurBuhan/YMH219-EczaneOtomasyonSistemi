using Liganta.Core.Arayuzler;
using Liganta.Core.Sut;
using Liganta.Core.Sut.Takip;

namespace Liganta.Core.DisSistemler;

public sealed class OrnekSutDuyuruKaynagi : ISutDuyuruKaynagi
{
    public const string OrnekNotu = "Örnek duyuru: gerçek SGK ve Resmî Gazete taraması yerine programla gelen demo içeriğidir.";

    public bool OrnekMi => true;

    public Task<IReadOnlyList<SutDuyuruTaslagi>> DuyurulariGetirAsync(DateOnly bugun, CancellationToken iptal = default)
    {
        var ay = new DateOnly(bugun.Year, bugun.Month, 1);
        var gelecekAy = ay.AddMonths(1);
        var donem = $"{ay:yyyyMM}";
        var statinYayin = Gec(bugun.AddDays(-10), ay);
        var gabapentinYayin = Gec(bugun.AddDays(-13), ay);
        var enteralYayin = Gec(bugun.AddDays(-6), ay);
        IReadOnlyList<SutDuyuruTaslagi> duyurular =
        [
            new($"ORNEK-RG-{donem}-1", SutDuyuruTuru.ResmiGazete, statinYayin,
                "Statinlerde LDL şartının süresi değişti",
                "Raporda yazan LDL değerinin son 6 ay içinde ölçülmüş olması gerekiyor; önceden süre yoktu.",
                "Raporlu statin kullanan hastalar.",
                gelecekAy,
                $"{OrnekNotu} Bu metin gerçek bir SUT maddesine dayanmaz, statin kuralının nasıl değişebileceğini gösteren örnektir: Statin grubu ilaçların raporlu reçetelerinde raporda belirtilen LDL kolesterol değeri, reçete tarihinden en fazla 6 ay önce ölçülmüş olmalıdır. Bu değişiklik {SutKuralMetni.Tarih(gelecekAy)} tarihinden sonra karşılanan reçetelere uygulanır.",
                new("STATIN-LDL", RiskliIlacGrubu.Statin, "Statin için raporda son 6 ay içinde ölçülmüş LDL kolesterol değeri bulunmalı",
                    SutKuralTipi.LaboratuvarEsigi, SutKapsamTipi.Atc, "C10AA", """{"test":"LDL","birim":"mg/dL","enAz":130,"enFazlaGunOnce":180}""",
                    SutKuralSonucu.Uyari, Kaynak(SutDuyuruTuru.ResmiGazete, $"ORNEK-RG-{donem}-1", statinYayin)),
                "STATIN-LDL"),
            new($"ORNEK-SGK-{donem}-1", SutDuyuruTuru.SgkDuyurusu, gabapentinYayin,
                "Gabapentin: rapora 2 yeni tanı kodu eklendi",
                "Gabapentin raporlarında kabul edilen tanı listesine G62.9 (polinöropati) ve B02.2 (zona sonrası sinir ağrısı) eklendi.",
                "Bu tanılarla yazılmış gabapentin reçeteleri; şu an uyarı alanlar bu değişiklikle uygun hale gelir.",
                gabapentinYayin,
                $"{OrnekNotu} SGK duyurusu: Gabapentin etken maddeli ilaçların raporlarında kabul edilen tanılara G62.9 ve B02.2 ICD-10 kodları eklenmiştir. Duyuru yayımı tarihinden itibaren geçerlidir.",
                new(RiskliGrupKurallari.GabapentinTaniKodu, RiskliIlacGrubu.Gabapentin, "Gabapentin raporunda kabul edilen tanı kodlarından biri bulunmalı",
                    SutKuralTipi.TaniEndikasyonEslesmesi, SutKapsamTipi.EtkenMadde, "gabapentin", """{"endikasyonGerekli":true,"taniKodlari":["G62.9","B02.2","G63.2","M79.2","G89.2"]}""",
                    SutKuralSonucu.Uyari, Kaynak(SutDuyuruTuru.SgkDuyurusu, $"ORNEK-SGK-{donem}-1", gabapentinYayin)),
                RiskliGrupKurallari.GabapentinTaniKodu),
            new($"ORNEK-SGK-{donem}-2", SutDuyuruTuru.SgkDuyurusu, enteralYayin,
                "Enteral beslenme: rapor süresi 6 aydan 3 aya indi",
                "Enteral beslenme ürünlerinde rapor en fazla 3 ay geçerli olacak; önceden 6 aydı.",
                "Raporla enteral beslenme ürünü alan hastalar; raporu 3 aydan eski olanlar yeni rapor almalı.",
                gelecekAy,
                $"{OrnekNotu} SGK duyurusu: Enteral beslenme ürünlerinin reçetelenmesinde düzenlenen sağlık raporlarının geçerlilik süresi 3 ay olarak belirlenmiştir. {SutKuralMetni.Tarih(gelecekAy)} tarihinden itibaren uygulanır.",
                new("ENTERAL-RAPOR", RiskliIlacGrubu.EnteralBeslenme, "Enteral beslenme ürünleri için rapor en fazla 3 ay geçerli",
                    SutKuralTipi.RaporGecerlilikSuresi, SutKapsamTipi.UrunGrubu, "enteral-beslenme", """{"enFazlaAy":3}""",
                    SutKuralSonucu.Risk, Kaynak(SutDuyuruTuru.SgkDuyurusu, $"ORNEK-SGK-{donem}-2", enteralYayin)),
                "ENTERAL-RAPOR")
        ];
        return Task.FromResult(duyurular);
    }

    private static DateOnly Gec(DateOnly tarih, DateOnly ayBasi) => tarih < ayBasi ? ayBasi : tarih;

    private static string Kaynak(SutDuyuruTuru tur, string no, DateOnly yayin) =>
        $"{SutKurali.OrnekKaynakOneki}: {tur.Ad()} {no}, {yayin:dd.MM.yyyy}";
}
