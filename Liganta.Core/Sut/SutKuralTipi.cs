namespace Liganta.Core.Sut;

public enum SutKuralTipi
{
    Doz = 0,
    RaporGecerlilikSuresi = 1,
    TaniEndikasyonEslesmesi = 2,
    IlacGecmisiOnKosulu = 3,
    LaboratuvarEsigi = 4,
    RaporsuzKombinasyonYasagi = 5,
    MiktarSiniri = 6,
    BelgeSarti = 7,
    UzmanHekimBransi = 8,
    SureVeAra = 9
}

public static class SutKuralTipiUzantilari
{
    public static string Ad(this SutKuralTipi tip) => tip switch
    {
        SutKuralTipi.Doz => "Doz ve rapor dozu",
        SutKuralTipi.RaporGecerlilikSuresi => "Rapor geçerlilik süresi",
        SutKuralTipi.TaniEndikasyonEslesmesi => "Tanı ve endikasyon eşleşmesi",
        SutKuralTipi.IlacGecmisiOnKosulu => "İlaç geçmişi ön koşulu",
        SutKuralTipi.LaboratuvarEsigi => "Laboratuvar eşiği",
        SutKuralTipi.RaporsuzKombinasyonYasagi => "Raporsuz kombinasyon yasağı",
        SutKuralTipi.MiktarSiniri => "Miktar sınırı",
        SutKuralTipi.BelgeSarti => "Belge şartı",
        SutKuralTipi.UzmanHekimBransi => "Uzman hekim branşı",
        SutKuralTipi.SureVeAra => "Süre ve ara",
        _ => tip.ToString()
    };
}
