namespace Liganta.Core.Sut;

public enum KontrolDurumu
{
    Uygun = 0,
    KontrolEdilemedi = 1,
    Uyari = 2,
    Risk = 3
}

public static class KontrolDurumuUzantilari
{
    public static string Ad(this KontrolDurumu durum) => durum switch
    {
        KontrolDurumu.Uygun => "Uygun",
        KontrolDurumu.KontrolEdilemedi => "Kontrol edilemedi",
        KontrolDurumu.Uyari => "Uyarı",
        KontrolDurumu.Risk => "Risk",
        _ => durum.ToString()
    };

    public static KontrolDurumu EnAgiri(this IEnumerable<KontrolDurumu> durumlar) =>
        durumlar.DefaultIfEmpty(KontrolDurumu.Uygun).Max();

    public static KontrolDurumu Durum(this SutKuralSonucu sonuc) =>
        sonuc == SutKuralSonucu.Risk ? KontrolDurumu.Risk : KontrolDurumu.Uyari;
}
