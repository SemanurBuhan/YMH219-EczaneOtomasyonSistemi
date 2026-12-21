using Liganta.Core.DisSistemler;

namespace Liganta.Core.Receteler;

public sealed record ReceteSorguSonucu(Recete? Recete, MedulaSonucTuru Tur, string Mesaj, bool YereldenGeldi = false)
{
    public bool BulunduMu => Recete is not null;

    public bool ElleGirilebilirMi => Tur is MedulaSonucTuru.BaglantiYok or MedulaSonucTuru.ZamanAsimi;
}
