namespace Liganta.Core.Sut.Etkilesimler;

public sealed record EtkilesimBulgusu(
    Guid KalemId,
    string Kod,
    EtkilesimTuru Tur,
    KontrolDurumu Durum,
    string KarsiTaraf,
    string Gerekce,
    string Kaynak)
{
    public bool OrnekKural => Kaynak.StartsWith(SutKurali.OrnekKaynakOneki, StringComparison.OrdinalIgnoreCase);
}
