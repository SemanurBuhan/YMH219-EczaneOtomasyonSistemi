namespace Liganta.Core.Sut.Takip;

public sealed record BekleyenSutDegisikligi(SutDuyurusu Duyuru, SutKurali Taslak);

public sealed record SutKarari(
    Guid DuyuruId,
    DateTime KararZamani,
    string Baslik,
    string KaynakAdi,
    DateOnly YururlukTarihi,
    SutDuyuruDurumu Durum,
    string? KararVeren,
    string? HataNotu);

public sealed record SutTaramaSonucu(int YeniSayisi, DateTime Zaman, bool OrnekKaynak);

public sealed record SutTakipOzeti(
    int ToplamKural,
    int BuAyDegisen,
    int RiskliGrupSayisi,
    IReadOnlyList<BekleyenSutDegisikligi> Bekleyenler,
    IReadOnlyList<SutKarari> SonKararlar,
    DateOnly Bugun)
{
    public static string KararDurumMetni(SutKarari karar, DateOnly bugun) => karar.Durum switch
    {
        SutDuyuruDurumu.KuralHatali => $"Kural hatalı bulundu: {karar.HataNotu}. Elle kontrol edin.",
        SutDuyuruDurumu.Onaylandi when karar.YururlukTarihi > bugun => $"{SutKuralMetni.Tarih(karar.YururlukTarihi)} tarihinde başlar",
        SutDuyuruDurumu.Onaylandi => "Yürürlükte",
        _ => "Onay bekliyor"
    };
}
