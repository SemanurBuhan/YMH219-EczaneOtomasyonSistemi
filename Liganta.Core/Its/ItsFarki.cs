using Liganta.Core.Stok;

namespace Liganta.Core.Its;

public enum ItsFarkTuru
{
    SatisTusunaBasilmamis = 0,
    DeaktifKutuStokta = 1,
    StokKaydiYok = 2,
    SatisBildirilmemis = 3,
    DeaktivasyonBildirilmemis = 4,
    AlimBildirilmemis = 5
}

public sealed record YerelKutu(Guid KutuId, Guid UrunId, string UrunAdi, string Gtin, string SeriNo, string PartiNo, DateOnly SonKullanmaTarihi, KarekodKutuDurumu Durum);

public sealed record ItsFarki(
    ItsFarkTuru Tur,
    Guid? KutuId,
    Guid? UrunId,
    string UrunAdi,
    string Gtin,
    string SeriNo,
    string PartiNo,
    DateOnly SonKullanmaTarihi,
    bool BildirimSirada = false)
{
    public string ProgramDurumu => Tur switch
    {
        ItsFarkTuru.SatisTusunaBasilmamis or ItsFarkTuru.DeaktifKutuStokta or ItsFarkTuru.AlimBildirilmemis => "Stokta",
        ItsFarkTuru.StokKaydiYok => "Kaydı yok",
        ItsFarkTuru.SatisBildirilmemis => "Satıldı",
        ItsFarkTuru.DeaktivasyonBildirilmemis => "Deaktive edildi",
        _ => string.Empty
    };

    public string ItsDurumu => Tur switch
    {
        ItsFarkTuru.SatisTusunaBasilmamis => "Satıldı",
        ItsFarkTuru.DeaktifKutuStokta => "Deaktif",
        ItsFarkTuru.AlimBildirilmemis => "Kaydı yok",
        _ => "Eczanede"
    };

    public string Aciklama => Tur switch
    {
        _ when BildirimSirada => "Bildirim sırada bekliyor; İTS yanıt verince kendiliğinden gönderilir.",
        ItsFarkTuru.SatisTusunaBasilmamis => "Kutu hastaya verilmiş ama programda satış tuşuna basılmamış olabilir.",
        ItsFarkTuru.DeaktifKutuStokta => "Kutu İTS'de kapatılmış, satılamaz. Raftan ayırın.",
        ItsFarkTuru.StokKaydiYok => "Kutu eczaneye gelmiş ama mal kabulde okutulmamış olabilir.",
        ItsFarkTuru.SatisBildirilmemis => "Satış yapılmış, İTS'ye bildirimi gitmemiş.",
        ItsFarkTuru.DeaktivasyonBildirilmemis => "Kutu programda kapatılmış, İTS'ye bildirimi gitmemiş.",
        ItsFarkTuru.AlimBildirilmemis => "Kutu stoğa alınmış, İTS'ye alım bildirimi gitmemiş.",
        _ => string.Empty
    };

    public string IslemAdi => Tur switch
    {
        ItsFarkTuru.SatisTusunaBasilmamis or ItsFarkTuru.DeaktifKutuStokta => "Stoktan düş",
        ItsFarkTuru.StokKaydiYok => "Stoğa al",
        _ => "İTS'ye bildir"
    };

    public bool StokDegisirMi => Tur is ItsFarkTuru.SatisTusunaBasilmamis or ItsFarkTuru.DeaktifKutuStokta or ItsFarkTuru.StokKaydiYok;
}
