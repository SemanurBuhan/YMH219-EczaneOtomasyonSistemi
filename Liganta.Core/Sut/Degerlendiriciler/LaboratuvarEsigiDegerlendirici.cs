using Liganta.Core.Receteler;

namespace Liganta.Core.Sut.Degerlendiriciler;

public sealed class LaboratuvarEsigiDegerlendirici : SutKuralDegerlendirici
{
    public override SutKuralTipi Tip => SutKuralTipi.LaboratuvarEsigi;

    protected override KuralBulgusu Degerlendir(KuralKosulu kosul, SutKurali kural, ReceteKalemi kalem, SutKontrolBaglami baglam)
    {
        var test = kosul.Metin("test");
        var birim = kosul.MetinVarsa("birim") ?? string.Empty;
        var enAz = kosul.SayiVarsa("enAz");
        var enFazla = kosul.SayiVarsa("enFazla");
        if (enAz is null && enFazla is null)
        {
            throw new SutHatasi("Kural koşulunda \"enAz\" ya da \"enFazla\" olmalı.");
        }
        var deger = baglam.LaboratuvarDegeri(test);
        if (deger is null)
        {
            return Ihlal(kural, $"{test} değeri reçetede ya da raporda görünmüyor; raporda {test} {Esik(enAz, enFazla, birim)} olmalı.");
        }
        var uygun = (enAz is null || deger >= enAz) && (enFazla is null || deger <= enFazla);
        return uygun
            ? Uygun(kural, $"{test} {Sayi(deger.Value)} {birim}".TrimEnd() + ", eşik sağlanıyor.")
            : Ihlal(kural, $"{test} {Sayi(deger.Value)} {birim}".TrimEnd() + $"; {Esik(enAz, enFazla, birim)} olmalı.");
    }

    private static string Esik(decimal? enAz, decimal? enFazla, string birim) => (enAz, enFazla) switch
    {
        ({ } az, { } fazla) => $"{Sayi(az)}–{Sayi(fazla)} {birim}".TrimEnd(),
        ({ } az, null) => $"en az {Sayi(az)} {birim}".TrimEnd(),
        (null, { } fazla) => $"en fazla {Sayi(fazla)} {birim}".TrimEnd(),
        _ => string.Empty
    };
}
