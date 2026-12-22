namespace Liganta.Core.DisSistemler;

public enum ReceteSenaryosu
{
    Rastgele = 0,
    Uygun = 1,
    SutUyarili = 2,
    Etkilesimli = 3,
    AyniHastayaBirdenCok = 4,
    SutDegisikligiGabapentin = 5
}

public static class ReceteSenaryosuAdlari
{
    public static string Ad(this ReceteSenaryosu senaryo) => senaryo switch
    {
        ReceteSenaryosu.Rastgele => "Rastgele",
        ReceteSenaryosu.Uygun => "Uygun",
        ReceteSenaryosu.SutUyarili => "SUT uyarılı",
        ReceteSenaryosu.Etkilesimli => "Etkileşimli",
        ReceteSenaryosu.AyniHastayaBirdenCok => "Aynı hastaya birden çok",
        ReceteSenaryosu.SutDegisikligiGabapentin => "SUT değişikliği (gabapentin)",
        _ => senaryo.ToString()
    };
}
