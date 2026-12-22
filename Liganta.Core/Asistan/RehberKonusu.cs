namespace Liganta.Core.Asistan;

public sealed class RehberKonusu
{
    public RehberKonusu(string kimlik, string baslik, string ozet, ProgramEkrani hedef, IReadOnlyList<string> anahtarlar, IReadOnlyList<string> adimlar)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(kimlik);
        ArgumentException.ThrowIfNullOrWhiteSpace(baslik);
        ArgumentException.ThrowIfNullOrWhiteSpace(ozet);
        ArgumentNullException.ThrowIfNull(anahtarlar);
        ArgumentNullException.ThrowIfNull(adimlar);
        if (anahtarlar.Count == 0)
        {
            throw new ArgumentException("Rehber konusunun en az bir anahtar kelimesi olmalı.", nameof(anahtarlar));
        }
        if (adimlar.Count == 0 || adimlar.Any(string.IsNullOrWhiteSpace))
        {
            throw new ArgumentException("Rehber konusunun boş olmayan adımları olmalı.", nameof(adimlar));
        }
        Kimlik = kimlik;
        Baslik = baslik;
        Ozet = ozet;
        Hedef = hedef;
        Anahtarlar = anahtarlar.Select(AsistanMetni.Duzle).Where(a => a.Length > 0).Distinct().ToList().AsReadOnly();
        Adimlar = adimlar.ToList().AsReadOnly();
    }

    public string Kimlik { get; }

    public string Baslik { get; }

    public string Ozet { get; }

    public ProgramEkrani Hedef { get; }

    public IReadOnlyList<string> Anahtarlar { get; }

    public IReadOnlyList<string> Adimlar { get; }

    public int Puanla(string duzMetin)
    {
        ArgumentNullException.ThrowIfNull(duzMetin);
        return Anahtarlar.Sum(a => AsistanMetni.KokVarMi(duzMetin, a) ? (a.Contains(' ') ? 2 : 1) : 0);
    }
}
