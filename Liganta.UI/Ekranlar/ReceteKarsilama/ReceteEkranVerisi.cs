using Liganta.Core.Receteler;

namespace Liganta.UI.Ekranlar.ReceteKarsilama;

public sealed record ReceteEkranVerisi(
    ReceteEkranOzeti Ozet,
    ReceteBasligi Baslik,
    IReadOnlyList<string> DigerEReceteler,
    IReadOnlyList<OdenecekRecete> Odenecekler,
    decimal? OdemeKalani);

public sealed record ReceteBasligi(string HastaAdi, string BasHarfler, string HastaAyrintisi, string KurumVeStatu, string EReceteNo, string ReceteTuru, string Hekim);

public sealed record OdenecekRecete(Guid Id, string EReceteNo, string Durum, decimal KatilimPayi, bool Secili);

public sealed record HastaSecenegi(Guid Id, string Ad, string Ayrinti)
{
    public override string ToString() => Ayrinti.Length == 0 ? Ad : $"{Ad}  ({Ayrinti})";
}

public sealed record ReceteListeSatiri(Guid Id, string EReceteNo, string Hasta, string Durum, string Zaman, string Aciklama);
