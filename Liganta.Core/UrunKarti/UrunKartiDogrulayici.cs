using Liganta.Core.Dogrulama;
using Liganta.Core.Urunler;

namespace Liganta.Core.UrunKarti;

public static class UrunKartiDogrulayici
{
    private const string BarkodOneri = "Kutunun üstündeki barkodu okutun ya da yazın.";

    public static DogrulamaSonucu Dogrula(UrunKartiBilgisi bilgi)
    {
        ArgumentNullException.ThrowIfNull(bilgi);
        var sonuc = new DogrulamaSonucu();

        if (!Enum.IsDefined(bilgi.Tur))
        {
            sonuc.HataEkle(nameof(UrunKartiBilgisi.Tur), "Ürün türü seçilmedi. Listeden İlaç ya da İlaç dışı ürün seçin.");
        }

        AdDogrula(bilgi.Ad, sonuc);
        BarkodDogrula(bilgi.BarkodMetni, sonuc);

        if (bilgi.SatisFiyati < 0)
        {
            sonuc.HataEkle(nameof(UrunKartiBilgisi.SatisFiyati), "Satış fiyatı eksi olamaz. Fiyatı 0 ya da daha büyük yazın.");
        }
        else if (bilgi.SatisFiyati > Urun.SatisFiyatiEnFazla)
        {
            sonuc.HataEkle(nameof(UrunKartiBilgisi.SatisFiyati), "Satış fiyatı çok büyük; fazladan sıfır yazılmış olabilir. Fiyatı kontrol edip düzeltin.");
        }

        if (bilgi.KdvOrani is < Urun.KdvOraniEnAz or > Urun.KdvOraniEnFazla)
        {
            sonuc.HataEkle(nameof(UrunKartiBilgisi.KdvOrani), $"KDV oranı {Urun.KdvOraniEnAz} ile {Urun.KdvOraniEnFazla} arasında olmalı. Doğru oranı alış faturasından kontrol edin.");
        }

        if (bilgi.KritikStokSeviyesi < 0)
        {
            sonuc.HataEkle(nameof(UrunKartiBilgisi.KritikStokSeviyesi), "Kritik stok seviyesi eksi olamaz. Uyarı istemiyorsanız 0 yazın.");
        }

        if (bilgi.Tur == UrunKartiTuru.Ilac)
        {
            IlacAlanlariniDogrula(bilgi, sonuc);
        }
        else if (bilgi.Tur == UrunKartiTuru.IlacDisi)
        {
            IlacDisiAlanlariniDogrula(bilgi, sonuc);
        }

        return sonuc;
    }

    public static string? BarkodHatasi(string? barkodMetni) => Barkod.SorunBul(barkodMetni) switch
    {
        BarkodSorunu.Yok => null,
        BarkodSorunu.Bos => $"Barkod boş. {BarkodOneri}",
        BarkodSorunu.RakamDisiKarakter => $"Barkodda yalnızca rakam olabilir. {BarkodOneri}",
        BarkodSorunu.GecersizUzunluk => $"Barkod {UzunlukMetni()} haneli olmalı; yazılan {barkodMetni!.Trim().Length} haneli. {BarkodOneri}",
        _ => "Barkodun son hanesi (kontrol hanesi) tutmuyor. Barkodu yeniden okutun ya da rakamları tek tek kontrol edin."
    };

    private static void AdDogrula(string? ad, DogrulamaSonucu sonuc)
    {
        if (string.IsNullOrWhiteSpace(ad))
        {
            sonuc.HataEkle(nameof(UrunKartiBilgisi.Ad), "Ürün adı boş. Kutunun üzerindeki ürün adını yazın.");
        }
        else if (ad.Trim().Length > Urun.AdEnFazlaUzunluk)
        {
            sonuc.HataEkle(nameof(UrunKartiBilgisi.Ad), $"Ürün adı en fazla {Urun.AdEnFazlaUzunluk} karakter olabilir. Adı kısaltın.");
        }
    }

    private static void BarkodDogrula(string? barkodMetni, DogrulamaSonucu sonuc)
    {
        var hata = BarkodHatasi(barkodMetni);
        if (hata is not null)
        {
            sonuc.HataEkle(nameof(UrunKartiBilgisi.BarkodMetni), hata);
        }
    }

    private static void IlacAlanlariniDogrula(UrunKartiBilgisi bilgi, DogrulamaSonucu sonuc)
    {
        if (string.IsNullOrWhiteSpace(bilgi.EtkenMadde))
        {
            sonuc.HataEkle(nameof(UrunKartiBilgisi.EtkenMadde), "Etken madde boş. Prospektüsteki etken maddeyi yazın (ör. Parasetamol).");
        }
        else if (bilgi.EtkenMadde.Trim().Length > Ilac.EtkenMaddeEnFazlaUzunluk)
        {
            sonuc.HataEkle(nameof(UrunKartiBilgisi.EtkenMadde), $"Etken madde en fazla {Ilac.EtkenMaddeEnFazlaUzunluk} karakter olabilir. Metni kısaltın.");
        }

        if (!string.IsNullOrWhiteSpace(bilgi.AtcKodu) && !Ilac.AtcKoduGecerliMi(bilgi.AtcKodu))
        {
            sonuc.HataEkle(nameof(UrunKartiBilgisi.AtcKodu), "ATC kodu geçersiz. Örnek biçim: N02BE01. Bilmiyorsanız boş bırakın.");
        }

        if (!Enum.IsDefined(bilgi.ReceteTuru))
        {
            sonuc.HataEkle(nameof(UrunKartiBilgisi.ReceteTuru), "Reçete türü seçilmedi. Listeden reçete türünü seçin.");
        }
    }

    private static void IlacDisiAlanlariniDogrula(UrunKartiBilgisi bilgi, DogrulamaSonucu sonuc)
    {
        if (!Enum.IsDefined(bilgi.Kategori))
        {
            sonuc.HataEkle(nameof(UrunKartiBilgisi.Kategori), "Kategori seçilmedi. Listeden bir kategori seçin.");
        }

        if (!string.IsNullOrWhiteSpace(bilgi.Marka) && bilgi.Marka.Trim().Length > IlacDisiUrun.MarkaEnFazlaUzunluk)
        {
            sonuc.HataEkle(nameof(UrunKartiBilgisi.Marka), $"Marka en fazla {IlacDisiUrun.MarkaEnFazlaUzunluk} karakter olabilir. Marka adını kısaltın.");
        }
    }

    private static string UzunlukMetni()
    {
        var uzunluklar = Barkod.GecerliUzunluklar;
        return uzunluklar.Count == 1
            ? uzunluklar[0].ToString()
            : $"{string.Join(", ", uzunluklar.Take(uzunluklar.Count - 1))} ya da {uzunluklar[^1]}";
    }
}
