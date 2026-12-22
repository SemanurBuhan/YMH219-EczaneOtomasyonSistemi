namespace Liganta.Core.Sut.Etkilesimler;

public sealed class EtkilesimKurali
{
    public EtkilesimKurali(string kod, IReadOnlyList<string> birinciAtc, IReadOnlyList<string> ikinciAtc, KontrolDurumu siddet, string aciklama)
    {
        if (string.IsNullOrWhiteSpace(kod) || string.IsNullOrWhiteSpace(aciklama))
        {
            throw new SutHatasi("Etkileşim kuralının kodu ve açıklaması boş olamaz.");
        }
        if (birinciAtc is not { Count: > 0 } || ikinciAtc is not { Count: > 0 })
        {
            throw new SutHatasi("Etkileşim kuralında iki tarafın ATC kodları olmalı.");
        }
        if (siddet is not (KontrolDurumu.Uyari or KontrolDurumu.Risk))
        {
            throw new SutHatasi("Etkileşimin şiddeti uyarı ya da risk olmalı.");
        }
        Kod = kod.Trim().ToUpperInvariant();
        BirinciAtc = birinciAtc;
        IkinciAtc = ikinciAtc;
        Siddet = siddet;
        Aciklama = aciklama.Trim();
    }

    public string Kod { get; }

    public IReadOnlyList<string> BirinciAtc { get; }

    public IReadOnlyList<string> IkinciAtc { get; }

    public KontrolDurumu Siddet { get; }

    public string Aciklama { get; }

    public bool Eslesir(string? atcA, string? atcB) =>
        (Uyar(BirinciAtc, atcA) && Uyar(IkinciAtc, atcB)) || (Uyar(BirinciAtc, atcB) && Uyar(IkinciAtc, atcA));

    internal static bool Uyar(IEnumerable<string> onekler, string? atc) =>
        !string.IsNullOrWhiteSpace(atc) && onekler.Any(o => atc.Trim().StartsWith(o, StringComparison.OrdinalIgnoreCase));
}
