namespace Liganta.Core.Sut.Etkilesimler;

public sealed class BesinEtkilesimi
{
    public BesinEtkilesimi(string kod, IReadOnlyList<string> atc, string besin, KontrolDurumu siddet, string aciklama)
    {
        if (string.IsNullOrWhiteSpace(kod) || string.IsNullOrWhiteSpace(besin) || string.IsNullOrWhiteSpace(aciklama))
        {
            throw new SutHatasi("Besin etkileşiminin kodu, besini ve açıklaması boş olamaz.");
        }
        if (atc is not { Count: > 0 })
        {
            throw new SutHatasi("Besin etkileşiminde ilacın ATC kodu olmalı.");
        }
        if (siddet is not (KontrolDurumu.Uyari or KontrolDurumu.Risk))
        {
            throw new SutHatasi("Etkileşimin şiddeti uyarı ya da risk olmalı.");
        }
        Kod = kod.Trim().ToUpperInvariant();
        Atc = atc;
        Besin = besin.Trim();
        Siddet = siddet;
        Aciklama = aciklama.Trim();
    }

    public string Kod { get; }

    public IReadOnlyList<string> Atc { get; }

    public string Besin { get; }

    public KontrolDurumu Siddet { get; }

    public string Aciklama { get; }

    public bool Eslesir(string? atc) => EtkilesimKurali.Uyar(Atc, atc);
}
