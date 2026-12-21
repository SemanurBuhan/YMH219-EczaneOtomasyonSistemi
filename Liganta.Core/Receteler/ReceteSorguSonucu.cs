using Liganta.Core.DisSistemler;
using Liganta.Core.Hastalar;

namespace Liganta.Core.Receteler;

public sealed record ReceteSorguSonucu(Recete? Recete, MedulaSonucTuru Tur, string Mesaj, bool YereldenGeldi = false, IReadOnlyList<Hasta>? HastaAdaylari = null)
{
    public bool BulunduMu => Recete is not null;

    public bool HastaSecilmeliMi => HastaAdaylari is { Count: > 1 };

    public bool ElleGirilebilirMi => Tur is MedulaSonucTuru.BaglantiYok or MedulaSonucTuru.ZamanAsimi;
}
