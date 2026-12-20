using Liganta.Core.Dogrulama;

namespace Liganta.Core.Eczane;

public class EczaneBilgisi
{
    public const int AdEnAzUzunluk = 2;

    public const int AdEnFazlaUzunluk = 150;

    public const int IlEnFazlaUzunluk = 50;

    public const int IlceEnFazlaUzunluk = 50;

    public const int VarsayilanKronikBitisEsigiGun = 15;

    public static readonly IReadOnlyList<int> GecerliKronikBitisEsikleri = [5, 10, 15, 30];

    public const string AdAlani = "EczaneAdi";

    public const string IlAlani = "Il";

    public const string IlceAlani = "Ilce";

    public Guid Id { get; private set; }

    public string Ad { get; private set; }

    public string Il { get; private set; }

    public string Ilce { get; private set; }

    public DateTime OlusturmaTarihi { get; private set; }

    public int KronikBitisEsigiGun { get; private set; } = VarsayilanKronikBitisEsigiGun;

    public string KonumMetni => $"{Ilce}, {Il}";

    protected EczaneBilgisi()
    {
        Ad = null!;
        Il = null!;
        Ilce = null!;
    }

    public EczaneBilgisi(string ad, string il, string ilce, DateTime olusturmaTarihi)
    {
        HatalariFirlat(Dogrula(ad, il, ilce));
        Id = Guid.NewGuid();
        Ad = Temizle(ad);
        Il = Temizle(il);
        Ilce = Temizle(ilce);
        OlusturmaTarihi = olusturmaTarihi;
    }

    public void Guncelle(string ad, string il, string ilce)
    {
        HatalariFirlat(Dogrula(ad, il, ilce));
        Ad = Temizle(ad);
        Il = Temizle(il);
        Ilce = Temizle(ilce);
    }

    public void KronikBitisEsigiAta(int gun)
    {
        if (!GecerliKronikBitisEsikleri.Contains(gun))
        {
            throw new ArgumentException($"Bitiş eşiği {string.Join(", ", GecerliKronikBitisEsikleri)} günden biri olmalı.", nameof(gun));
        }
        KronikBitisEsigiGun = gun;
    }

    public override string ToString() => $"{Ad} ({KonumMetni})";

    public static DogrulamaSonucu Dogrula(string? ad, string? il, string? ilce)
    {
        var sonuc = new DogrulamaSonucu();
        var temizAd = Temizle(ad);
        if (temizAd.Length == 0)
        {
            sonuc.HataEkle(AdAlani, "Eczane adı boş. Tabeladaki adı yazın. Örnek: Yıldız Eczanesi");
        }
        else if (temizAd.Length is < AdEnAzUzunluk or > AdEnFazlaUzunluk)
        {
            sonuc.HataEkle(AdAlani, $"Eczane adı {AdEnAzUzunluk} ile {AdEnFazlaUzunluk} karakter arasında olmalı.");
        }
        YerAdiDogrula(sonuc, il, IlAlani, "İl", IlEnFazlaUzunluk, "Elazığ");
        YerAdiDogrula(sonuc, ilce, IlceAlani, "İlçe", IlceEnFazlaUzunluk, "Merkez");
        return sonuc;
    }

    private static void YerAdiDogrula(DogrulamaSonucu sonuc, string? deger, string alan, string etiket, int enFazla, string ornek)
    {
        var temiz = Temizle(deger);
        if (temiz.Length == 0)
        {
            sonuc.HataEkle(alan, $"{etiket} boş. Eczanenin bulunduğu {etiket.ToLowerInvariant()} adını yazın. Örnek: {ornek}");
            return;
        }
        if (temiz.Length > enFazla)
        {
            sonuc.HataEkle(alan, $"{etiket} adı en fazla {enFazla} karakter olabilir.");
        }
        if (!temiz.All(k => char.IsLetter(k) || k is ' ' or '-' or '.' or '\''))
        {
            sonuc.HataEkle(alan, $"{etiket} adında yalnızca harf, boşluk ve tire olabilir. Örnek: {ornek}");
        }
    }

    private static string Temizle(string? deger) =>
        string.IsNullOrWhiteSpace(deger)
            ? string.Empty
            : string.Join(' ', deger.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));

    private static void HatalariFirlat(DogrulamaSonucu sonuc)
    {
        if (!sonuc.GecerliMi)
        {
            var ilk = sonuc.Hatalar[0];
            throw new ArgumentException(ilk.Mesaj, ilk.Alan);
        }
    }
}
