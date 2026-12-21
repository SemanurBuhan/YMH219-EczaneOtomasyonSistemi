namespace Liganta.Core.GidenKutusu;

public class GidenMesaj
{
    public const int SonucEnFazlaUzunluk = 300;
    public const int HataEnFazlaUzunluk = 300;

    public static TimeSpan IlkBekleme { get; } = TimeSpan.FromSeconds(5);

    public static TimeSpan EnFazlaBekleme { get; } = TimeSpan.FromMinutes(5);

    public Guid Id { get; private set; }

    public GidenMesajTuru Tur { get; private set; }

    public Guid IlgiliKayitId { get; private set; }

    public string Icerik { get; private set; }

    public GidenMesajDurumu Durum { get; private set; }

    public DateTime OlusturmaZamani { get; private set; }

    public int DenemeSayisi { get; private set; }

    public DateTime? SonDenemeZamani { get; private set; }

    public DateTime SiradakiDenemeZamani { get; private set; }

    public string? SonHata { get; private set; }

    public DateTime? GonderimZamani { get; private set; }

    public string? Sonuc { get; private set; }

    public bool BekliyorMu => Durum == GidenMesajDurumu.Bekliyor;

    protected GidenMesaj()
    {
        Icerik = null!;
    }

    public GidenMesaj(GidenMesajTuru tur, Guid ilgiliKayitId, string icerik, DateTime olusturmaZamani)
    {
        if (!Enum.IsDefined(tur))
        {
            throw new ArgumentOutOfRangeException(nameof(tur), tur, "Tanımsız giden mesaj türü.");
        }
        if (ilgiliKayitId == Guid.Empty)
        {
            throw new ArgumentException("Giden mesajın hangi kayda ait olduğu belli olmalı.", nameof(ilgiliKayitId));
        }
        if (string.IsNullOrWhiteSpace(icerik))
        {
            throw new ArgumentException("Giden mesajın içeriği boş olamaz; girilen bilgi kaybolmasın diye içerik saklanır.", nameof(icerik));
        }
        Id = Guid.NewGuid();
        Tur = tur;
        IlgiliKayitId = ilgiliKayitId;
        Icerik = icerik;
        Durum = GidenMesajDurumu.Bekliyor;
        OlusturmaZamani = olusturmaZamani;
        SiradakiDenemeZamani = olusturmaZamani;
    }

    public bool GonderilebilirMi(DateTime simdi) => BekliyorMu && SiradakiDenemeZamani <= simdi;

    public static TimeSpan BeklemeSuresi(int denemeSayisi)
    {
        if (denemeSayisi < 1)
        {
            return TimeSpan.Zero;
        }
        var ussel = IlkBekleme.TotalSeconds * Math.Pow(2, Math.Min(denemeSayisi - 1, 20));
        return TimeSpan.FromSeconds(Math.Min(ussel, EnFazlaBekleme.TotalSeconds));
    }

    public void Gonderildi(string sonuc, DateTime zaman)
    {
        BekliyorOlmali();
        DenemeSayisi++;
        SonDenemeZamani = zaman;
        GonderimZamani = zaman;
        Sonuc = Kisalt(sonuc, SonucEnFazlaUzunluk);
        SonHata = null;
        Durum = GidenMesajDurumu.Gonderildi;
    }

    public void Reddedildi(string neden, DateTime zaman)
    {
        BekliyorOlmali();
        DenemeSayisi++;
        SonDenemeZamani = zaman;
        GonderimZamani = zaman;
        Sonuc = Kisalt(neden, SonucEnFazlaUzunluk);
        Durum = GidenMesajDurumu.Reddedildi;
    }

    public void DenemeBasarisiz(string hata, DateTime zaman)
    {
        BekliyorOlmali();
        DenemeSayisi++;
        SonDenemeZamani = zaman;
        SonHata = Kisalt(hata, HataEnFazlaUzunluk);
        SiradakiDenemeZamani = zaman + BeklemeSuresi(DenemeSayisi);
    }

    public void HemenDenensin(DateTime zaman)
    {
        if (BekliyorMu && SiradakiDenemeZamani > zaman)
        {
            SiradakiDenemeZamani = zaman;
        }
    }

    private void BekliyorOlmali()
    {
        if (!BekliyorMu)
        {
            throw new InvalidOperationException("Bu mesaj zaten sonuçlandı; tekrar gönderilmez.");
        }
    }

    private static string Kisalt(string? metin, int enFazla)
    {
        var temiz = string.IsNullOrWhiteSpace(metin) ? "-" : metin.Trim();
        return temiz.Length <= enFazla ? temiz : temiz[..enFazla];
    }
}
