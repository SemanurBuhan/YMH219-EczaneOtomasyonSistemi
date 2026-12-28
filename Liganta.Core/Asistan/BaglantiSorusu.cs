using System.Text.RegularExpressions;
using Liganta.Core.DisSistemler;

namespace Liganta.Core.Asistan;

public static partial class BaglantiSorusu
{
    private static readonly string[] DurumKokleri =
    [
        "calis", "bagli", "baglan", "kopuk", "koptu", "coktu", "cokuk", "yanit ver", "cevap ver", "durum", "acik mi", "kapali mi",
        "geldi mi", "gitti mi", "ayakta", "sorun var", "sikinti var", "erisil", "ulasil"
    ];

    private static readonly string[] GenelDurumKokleri = ["nasil", "durum", "var mi", "tamam", "calis", "sorun", "iyi mi", "kopuk", "koptu", "ne alemde"];

    private static readonly string[] BaskaKonuKokleri =
    [
        "recete", "giden kutu", "bildirim", "fatura", "odeme", "satis", "kasa", "gun son", "demo", "simulator", "internet", "yapay",
        "sms", "veritabani", "tahsil", "iade", "karekod", "saat"
    ];

    private static readonly string[] IslemKokleri =
    [
        "ne yap", "yapil", "yaparim", "yapmali", "kurul", "kurar", "ayarla", "degistir", "duzelt", "nerede", "nereden", "anlarim", "gorurum",
        "gorebil", "ne demek", "ne ise yar", "ne icin", "hangi ekran"
    ];

    private static readonly HashSet<string> ItsKelimeleri = new(StringComparer.Ordinal) { "its", "itsye", "itsde", "itste", "itsnin", "itsyle" };

    private static readonly HashSet<string> PosKelimeleri = new(StringComparer.Ordinal) { "pos", "posa", "posu", "posun", "posla", "poslar" };

    [GeneratedRegex(@"\b\w+[rzy]s[ae]\b|\bise\b")]
    private static partial Regex KosulDeseni();

    public static SorguIstegi? Eslestir(string? soru)
    {
        var duz = AsistanMetni.Duzle(soru);
        bool Var(IEnumerable<string> kokler) => AsistanMetni.HerhangiKokVarMi(duz, kokler);
        if (duz.Length == 0 || Var(BaskaKonuKokleri) || Var(IslemKokleri) || KosulDeseni().IsMatch(duz))
        {
            return null;
        }
        var sistemler = Sistemler(duz);
        if (sistemler.Count == 0)
        {
            return AsistanMetni.KokVarMi(duz, "baglantilar") || (AsistanMetni.KokVarMi(duz, "baglanti") && Var(GenelDurumKokleri))
                ? new SorguIstegi(HazirSorgu.BaglantiDurumu)
                : null;
        }
        if (!Var(DurumKokleri) || (AsistanMetni.KokVarMi(duz, "nasil") && !Var(["baglanti", "durum"])))
        {
            return null;
        }
        return new SorguIstegi(HazirSorgu.BaglantiDurumu, Sistem: sistemler.Count == 1 ? sistemler[0] : null);
    }

    public static DisSistemTuru? SistemBul(string? metin) =>
        Sistemler(AsistanMetni.Duzle(metin)) is { Count: 1 } sistemler ? sistemler[0] : null;

    private static List<DisSistemTuru> Sistemler(string duzMetin)
    {
        var kelimeler = duzMetin.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var sonuc = new List<DisSistemTuru>();
        if (AsistanMetni.KokVarMi(duzMetin, "medula"))
        {
            sonuc.Add(DisSistemTuru.Medula);
        }
        if (kelimeler.Any(ItsKelimeleri.Contains) || AsistanMetni.KokVarMi(duzMetin, "ilac takip"))
        {
            sonuc.Add(DisSistemTuru.Its);
        }
        if (kelimeler.Any(PosKelimeleri.Contains))
        {
            sonuc.Add(DisSistemTuru.Pos);
        }
        return sonuc;
    }
}
