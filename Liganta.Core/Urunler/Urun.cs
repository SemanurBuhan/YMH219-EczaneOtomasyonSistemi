namespace Liganta.Core.Urunler;

public abstract class Urun
{
    public const int AdEnFazlaUzunluk = 200;

    public const int KdvOraniEnAz = 0;

    public const int KdvOraniEnFazla = 100;

    public const decimal SatisFiyatiEnFazla = Para.EnFazla;

    public Guid Id { get; private set; }

    public uint Surum { get; private set; }

    public string Ad { get; private set; }

    public Barkod Barkod { get; private set; }

    public decimal SatisFiyati { get; private set; }

    public int KdvOrani { get; private set; }

    public int KritikStokSeviyesi { get; private set; }

    public bool Aktif { get; private set; }

    public abstract bool KarekodTakibiGerekir { get; }

    public abstract bool ReceteGerekir { get; }

    public abstract string TurAdi { get; }

    protected Urun()
    {
        Ad = null!;
        Barkod = null!;
    }

    protected Urun(string ad, Barkod barkod, decimal satisFiyati, int kdvOrani, int kritikStokSeviyesi)
    {
        ArgumentNullException.ThrowIfNull(barkod);
        Id = Guid.NewGuid();
        Ad = AdDogrula(ad);
        Barkod = barkod;
        SatisFiyati = FiyatDogrula(satisFiyati);
        KdvOrani = KdvOraniDogrula(kdvOrani);
        KritikStokSeviyesi = KritikStokSeviyesiDogrula(kritikStokSeviyesi);
        Aktif = true;
    }

    public void AdDegistir(string yeniAd) => Ad = AdDogrula(yeniAd);

    public void BarkodDegistir(Barkod yeniBarkod)
    {
        ArgumentNullException.ThrowIfNull(yeniBarkod);
        Barkod = yeniBarkod;
    }

    public void FiyatGuncelle(decimal yeniFiyat) => SatisFiyati = FiyatDogrula(yeniFiyat);

    public void KdvOraniGuncelle(int yeniOran) => KdvOrani = KdvOraniDogrula(yeniOran);

    public void KritikStokSeviyesiBelirle(int seviye) => KritikStokSeviyesi = KritikStokSeviyesiDogrula(seviye);

    public void Pasiflestir() => Aktif = false;

    public void Aktiflestir() => Aktif = true;

    public override string ToString() => $"{Ad} ({Barkod})";

    protected static string? IstegeBagliMetin(string? deger, int enFazlaUzunluk, string alanAdi)
    {
        if (string.IsNullOrWhiteSpace(deger))
        {
            return null;
        }
        var temiz = deger.Trim();
        if (temiz.Length > enFazlaUzunluk)
        {
            throw new ArgumentException($"{alanAdi} en fazla {enFazlaUzunluk} karakter olabilir.", alanAdi);
        }
        return temiz;
    }

    private static string AdDogrula(string ad)
    {
        if (string.IsNullOrWhiteSpace(ad))
        {
            throw new ArgumentException("Ürün adı boş olamaz.", nameof(ad));
        }
        var temiz = ad.Trim();
        if (temiz.Length > AdEnFazlaUzunluk)
        {
            throw new ArgumentException($"Ürün adı en fazla {AdEnFazlaUzunluk} karakter olabilir.", nameof(ad));
        }
        return temiz;
    }

    private static decimal FiyatDogrula(decimal fiyat)
    {
        if (fiyat < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(fiyat), fiyat, "Satış fiyatı negatif olamaz.");
        }
        if (fiyat > SatisFiyatiEnFazla)
        {
            throw new ArgumentOutOfRangeException(nameof(fiyat), fiyat, "Satış fiyatı çok büyük; tutarı kontrol edin.");
        }
        return Para.Kurusa(fiyat);
    }

    private static int KdvOraniDogrula(int oran)
    {
        if (oran is < KdvOraniEnAz or > KdvOraniEnFazla)
        {
            throw new ArgumentOutOfRangeException(nameof(oran), oran, $"KDV oranı {KdvOraniEnAz} ile {KdvOraniEnFazla} arasında olmalıdır.");
        }
        return oran;
    }

    private static int KritikStokSeviyesiDogrula(int seviye)
    {
        if (seviye < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(seviye), seviye, "Kritik stok seviyesi negatif olamaz.");
        }
        return seviye;
    }
}
