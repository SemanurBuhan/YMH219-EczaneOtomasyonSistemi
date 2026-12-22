using Liganta.Core.Receteler;

namespace Liganta.Core.Sut.Degerlendiriciler;

public sealed class SureVeAraDegerlendirici : SutKuralDegerlendirici
{
    public override SutKuralTipi Tip => SutKuralTipi.SureVeAra;

    protected override KuralBulgusu Degerlendir(KuralKosulu kosul, SutKurali kural, ReceteKalemi kalem, SutKontrolBaglami baglam)
    {
        var enAzAra = kosul.TamSayi("enAzGunAraligi");
        var enFazlaSure = kosul.VarMi("enFazlaGun") ? kosul.TamSayi("enFazlaGun") : (int?)null;
        if (enFazlaSure is { } sure && kalem.KullanimSuresiGun > sure)
        {
            return Ihlal(kural, $"Kullanım süresi {kalem.KullanimSuresiGun} gün; en fazla {sure} gün yazılabilir.");
        }
        var son = AyniKapsamdakiGecmis(kural, baglam).FirstOrDefault();
        if (son is null)
        {
            return Uygun(kural, $"Son {SutKontrolBaglami.GecmisGunSayisi} günde aynı ilaç verilmemiş.");
        }
        var gecen = baglam.Tarih.DayNumber - son.Tarih.DayNumber;
        return gecen < enAzAra
            ? Ihlal(kural, $"Son verilişten bu yana {gecen} gün geçmiş ({Tarih(son.Tarih)}); en az {enAzAra} gün olmalı.")
            : Uygun(kural, $"Son verilişten bu yana {gecen} gün geçmiş; en az {enAzAra} gün yeterli.");
    }
}
