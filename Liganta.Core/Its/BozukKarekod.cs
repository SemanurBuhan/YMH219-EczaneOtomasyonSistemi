namespace Liganta.Core.Its;

public enum BozukKarekodSorunu
{
    Okunmuyor = 0,
    BilgisiYanlis = 1,
    ItsKabulEtmiyor = 2
}

public enum BozukKarekodDurumu
{
    Bekliyor = 0,
    DepoyaBildirildi = 1,
    Cozuldu = 2
}

public class BozukKarekod
{
    public const int DepoEnFazlaUzunluk = 100;

    public const int NotEnFazlaUzunluk = 300;

    public Guid Id { get; private set; }

    public Guid UrunId { get; private set; }

    public BozukKarekodSorunu Sorun { get; private set; }

    public BozukKarekodDurumu Durum { get; private set; }

    public string? DepoAdi { get; private set; }

    public string? Not { get; private set; }

    public DateTime KayitZamani { get; private set; }

    public DateTime? SonDurumZamani { get; private set; }

    public Guid KullaniciId { get; private set; }

    protected BozukKarekod()
    {
    }

    public BozukKarekod(Guid urunId, BozukKarekodSorunu sorun, string? depoAdi, string? not, DateTime zaman, Guid kullaniciId)
    {
        if (urunId == Guid.Empty)
        {
            throw new ArgumentException("Bozuk karekod bir ürüne bağlı olmalıdır.", nameof(urunId));
        }
        _ = SorunAdi(sorun);
        Id = Guid.NewGuid();
        UrunId = urunId;
        Sorun = sorun;
        Durum = BozukKarekodDurumu.Bekliyor;
        DepoAdi = Temizle(depoAdi, DepoEnFazlaUzunluk, "Depo adı");
        Not = Temizle(not, NotEnFazlaUzunluk, "Not");
        KayitZamani = zaman;
        KullaniciId = kullaniciId;
    }

    public void Ilerlet(DateTime zaman)
    {
        Durum = Durum switch
        {
            BozukKarekodDurumu.Bekliyor => BozukKarekodDurumu.DepoyaBildirildi,
            BozukKarekodDurumu.DepoyaBildirildi => BozukKarekodDurumu.Cozuldu,
            _ => throw new InvalidOperationException("Çözülmüş kayıt ilerletilemez.")
        };
        SonDurumZamani = zaman;
    }

    public static string SorunAdi(BozukKarekodSorunu sorun) => sorun switch
    {
        BozukKarekodSorunu.Okunmuyor => "Karekod okunmuyor",
        BozukKarekodSorunu.BilgisiYanlis => "Karekoddaki bilgi kutuyla tutmuyor",
        BozukKarekodSorunu.ItsKabulEtmiyor => "İTS kabul etmiyor",
        _ => throw new ArgumentOutOfRangeException(nameof(sorun), sorun, "Tanımsız karekod sorunu.")
    };

    public static string DurumAdi(BozukKarekodDurumu durum) => durum switch
    {
        BozukKarekodDurumu.Bekliyor => "Bekliyor",
        BozukKarekodDurumu.DepoyaBildirildi => "Depoya bildirildi",
        BozukKarekodDurumu.Cozuldu => "Çözüldü",
        _ => throw new ArgumentOutOfRangeException(nameof(durum), durum, "Tanımsız kayıt durumu.")
    };

    private static string? Temizle(string? deger, int enFazla, string ad)
    {
        var temiz = string.IsNullOrWhiteSpace(deger) ? null : deger.Trim();
        return temiz is not null && temiz.Length > enFazla ? throw new ArgumentException($"{ad} en fazla {enFazla} karakter olabilir.") : temiz;
    }
}
