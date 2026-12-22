namespace Liganta.Core.Sut.Takip;

public sealed record SutDuyuruTaslagi(
    string KaynakNo,
    SutDuyuruTuru Tur,
    DateOnly YayinTarihi,
    string Baslik,
    string NeDegisti,
    string KimiEtkiler,
    DateOnly YururlukTarihi,
    string AsilMetin,
    SutKuralTaslagi Kural,
    string? DegistirdigiKuralKodu = null);

public sealed record SutKuralTaslagi(
    string Kod,
    RiskliIlacGrubu? RiskliGrup,
    string Aciklama,
    SutKuralTipi Tip,
    SutKapsamTipi KapsamTipi,
    string KapsamDegeri,
    string Kosul,
    SutKuralSonucu Sonuc,
    string Kaynak)
{
    public SutKurali Olustur(DateOnly baslangic) =>
        new(Kod, RiskliGrup, Aciklama, Tip, KapsamTipi, KapsamDegeri, Kosul, Sonuc, baslangic, Kaynak);
}
