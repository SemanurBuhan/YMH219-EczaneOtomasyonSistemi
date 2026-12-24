using System.Globalization;
using Liganta.Core.Fiyatlar;
using Liganta.Core.Stok;
using Liganta.Core.Urunler;

namespace Liganta.Core.StokDosyasi;

public sealed class StokDosyasiCozucu
{
    public const string DevirPartisi = "DEVIR";

    private const int VarsayilanKritikStok = 2;
    private const int EnKucukExcelGunu = 36526;
    private const int EnBuyukExcelGunu = 73415;

    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");
    private static readonly string[] GunBicimleri = ["d.M.yyyy", "d/M/yyyy", "yyyy-M-d", "d-M-yyyy"];
    private static readonly string[] AyBicimleri = ["M.yyyy", "M/yyyy", "yyyy-M", "M-yyyy"];
    private static readonly char[] SeriAyiricilari = [' ', ',', ';', '|', '\n', '\r', '\t'];

    private static readonly Dictionary<string, ReceteTuru> ReceteTurleri = new()
    {
        [""] = ReceteTuru.Normal,
        ["normal"] = ReceteTuru.Normal,
        ["beyaz"] = ReceteTuru.Normal,
        ["kirmizi"] = ReceteTuru.Kirmizi,
        ["yesil"] = ReceteTuru.Yesil,
        ["mor"] = ReceteTuru.Mor,
        ["turuncu"] = ReceteTuru.Turuncu
    };

    private static readonly Dictionary<string, UrunKategorisi> Kategoriler = new()
    {
        [""] = UrunKategorisi.Diger,
        ["diger"] = UrunKategorisi.Diger,
        ["dermokozmetik"] = UrunKategorisi.Dermokozmetik,
        ["medikalmalzeme"] = UrunKategorisi.MedikalMalzeme,
        ["medikal"] = UrunKategorisi.MedikalMalzeme,
        ["besintakviyesi"] = UrunKategorisi.BesinTakviyesi,
        ["bebekurunu"] = UrunKategorisi.BebekUrunu,
        ["bebek"] = UrunKategorisi.BebekUrunu
    };

    public (IReadOnlyList<StokDosyasiSatiri> Satirlar, IReadOnlyList<StokDosyasiHatasi> Hatalar) Coz(IReadOnlyList<TabloSatiri> tablo, DateOnly bugun)
    {
        ArgumentNullException.ThrowIfNull(tablo);
        if (tablo.Count == 0)
        {
            throw new StokDosyasiOkunamadiHatasi("Dosya boş. Boş şablonu indirip doldurun.");
        }
        var konumlar = BasliklariBul(tablo[0]);
        var eksikler = StokDosyasiSutunlari.Zorunlular.Where(z => !konumlar.ContainsKey(z)).ToList();
        if (eksikler.Count > 0)
        {
            throw new StokDosyasiOkunamadiHatasi($"Şu sütunlar bulunamadı: {string.Join(", ", eksikler)}. İlk satırda şablondaki başlıklar olmalı.");
        }
        if (tablo.Count == 1)
        {
            throw new StokDosyasiOkunamadiHatasi("Dosyada başlıktan başka satır yok. Ürünleri yazıp yeniden seçin.");
        }

        var satirlar = new List<StokDosyasiSatiri>();
        var hatalar = new List<StokDosyasiHatasi>();
        foreach (var ham in tablo.Skip(1))
        {
            var okuyucu = new SatirOkuyucu(ham, konumlar);
            var satir = SatiriCoz(okuyucu, bugun);
            if (okuyucu.Hatalar.Count > 0)
            {
                hatalar.AddRange(okuyucu.Hatalar);
            }
            else if (satir is not null)
            {
                satirlar.Add(satir);
            }
        }
        hatalar.AddRange(DosyaIciTekrarlar(satirlar));
        return (satirlar, hatalar.OrderBy(h => h.SatirNo).ToList());
    }

    private static Dictionary<string, int> BasliklariBul(TabloSatiri baslik)
    {
        var bilinen = StokDosyasiSutunlari.Hepsi.ToDictionary(StokDosyasiSutunlari.Sadelestir);
        var konumlar = new Dictionary<string, int>();
        for (var i = 0; i < baslik.Hucreler.Count; i++)
        {
            if (bilinen.TryGetValue(StokDosyasiSutunlari.Sadelestir(baslik.Hucre(i)), out var sutun))
            {
                konumlar.TryAdd(sutun, i);
            }
        }
        return konumlar;
    }

    private static StokDosyasiSatiri? SatiriCoz(SatirOkuyucu o, DateOnly bugun)
    {
        var barkodMetni = o.Metin(StokDosyasiSutunlari.Barkod);
        if (!Barkod.TryOlustur(barkodMetni, out var barkod))
        {
            o.Hata(StokDosyasiSutunlari.Barkod, BarkodNedeni(barkodMetni));
        }
        var ilacMi = TurCoz(o);
        var miktar = o.TamSayi(StokDosyasiSutunlari.Miktar, 0, StokDosyasiSinirlari.EnFazlaMiktar, null);
        var satisFiyati = o.Tutar(StokDosyasiSutunlari.SatisFiyati, null);
        if (satisFiyati == 0)
        {
            o.Hata(StokDosyasiSutunlari.SatisFiyati, "Satış fiyatı sıfırdan büyük olmalı.");
        }
        var receteTuru = o.Secenek(StokDosyasiSutunlari.ReceteTuru, ReceteTurleri, "Normal, Kırmızı, Yeşil, Mor ya da Turuncu yazın.");
        var kategori = o.Secenek(StokDosyasiSutunlari.Kategori, Kategoriler, "Dermokozmetik, Medikal malzeme, Besin takviyesi, Bebek ürünü ya da Diğer yazın.");
        var kdv = o.TamSayi(StokDosyasiSutunlari.Kdv, Urun.KdvOraniEnAz, Urun.KdvOraniEnFazla, null);
        var kritik = o.TamSayi(StokDosyasiSutunlari.KritikStok, 0, StokDosyasiSinirlari.EnFazlaMiktar, VarsayilanKritikStok);
        var alis = o.Tutar(StokDosyasiSutunlari.AlisFiyati, 0m);
        var receteli = ReceteliCoz(o, ilacMi);

        string? partiNo = null;
        DateOnly? skt = null;
        IReadOnlyList<string> seriler = [];
        if (miktar > 0)
        {
            partiNo = PartiCoz(o, ilacMi);
            skt = TarihCoz(o, bugun);
            seriler = SerileriCoz(o, ilacMi, miktar);
        }
        if (o.Hatalar.Count > 0 || barkod is null)
        {
            return null;
        }
        var satir = new StokDosyasiSatiri(o.SatirNo, barkod, o.Metin(StokDosyasiSutunlari.UrunAdi), ilacMi, Bossa(o.Metin(StokDosyasiSutunlari.EtkenMadde)),
            Bossa(o.Metin(StokDosyasiSutunlari.AtcKodu)), receteTuru, receteli, kategori, Bossa(o.Metin(StokDosyasiSutunlari.Marka)),
            satisFiyati, kdv, kritik, miktar, partiNo, skt, alis, seriler);
        try
        {
            satir.UrunOlustur();
            return satir;
        }
        catch (ArgumentException hata)
        {
            o.Hata(SutunBul(hata.ParamName), hata.Message.Split(" (Parameter", 2)[0]);
            return null;
        }
    }

    private static string SutunBul(string? parametre) => parametre switch
    {
        "ad" => StokDosyasiSutunlari.UrunAdi,
        "etkenMadde" => StokDosyasiSutunlari.EtkenMadde,
        "atcKodu" => StokDosyasiSutunlari.AtcKodu,
        "marka" => StokDosyasiSutunlari.Marka,
        "fiyat" => StokDosyasiSutunlari.SatisFiyati,
        _ => "Satır"
    };

    private static string BarkodNedeni(string barkod) => Barkod.SorunBul(barkod) switch
    {
        BarkodSorunu.Bos => "Barkod boş.",
        BarkodSorunu.RakamDisiKarakter => $"Barkodda rakam dışında karakter var: {barkod}",
        BarkodSorunu.GecersizUzunluk => $"Barkod 8, 12, 13 ya da 14 haneli olmalı; burada {barkod.Length} hane var.",
        _ => $"Barkodun son hanesi tutmuyor: {barkod}. Kutudan yeniden okuyun."
    };

    private static bool TurCoz(SatirOkuyucu o)
    {
        switch (StokDosyasiSutunlari.Sadelestir(o.Metin(StokDosyasiSutunlari.Tur)))
        {
            case "ilac":
                return true;
            case "ilacdisi" or "ilacdisiurun":
                return false;
            default:
                o.Hata(StokDosyasiSutunlari.Tur, "İlaç ya da İlaç dışı yazın.");
                return false;
        }
    }

    private static bool ReceteliCoz(SatirOkuyucu o, bool ilacMi)
    {
        switch (StokDosyasiSutunlari.Sadelestir(o.Metin(StokDosyasiSutunlari.Receteli)))
        {
            case "":
                return ilacMi;
            case "evet" or "e" or "1":
                return true;
            case "hayir" or "h" or "0":
                return false;
            default:
                o.Hata(StokDosyasiSutunlari.Receteli, "Evet ya da Hayır yazın.");
                return false;
        }
    }

    private static string? PartiCoz(SatirOkuyucu o, bool ilacMi)
    {
        var parti = o.Metin(StokDosyasiSutunlari.PartiNo);
        if (parti.Length == 0)
        {
            if (ilacMi)
            {
                o.Hata(StokDosyasiSutunlari.PartiNo, "İlacın parti numarası gerekli.");
            }
            return DevirPartisi;
        }
        if (parti.Length > StokPartisi.PartiNoEnFazlaUzunluk)
        {
            o.Hata(StokDosyasiSutunlari.PartiNo, $"Parti numarası en fazla {StokPartisi.PartiNoEnFazlaUzunluk} karakter olabilir.");
        }
        return parti;
    }

    private static DateOnly? TarihCoz(SatirOkuyucu o, DateOnly bugun)
    {
        var metin = o.Metin(StokDosyasiSutunlari.SonKullanma);
        if (metin.Length == 0)
        {
            o.Hata(StokDosyasiSutunlari.SonKullanma, "Stokta olan ürünün son kullanma tarihi gerekli.");
            return null;
        }
        if (TarihOku(metin) is not { } tarih)
        {
            o.Hata(StokDosyasiSutunlari.SonKullanma, $"Tarih okunamadı: {metin}. Örnek: 31.08.2028 ya da 08.2028");
            return null;
        }
        if (tarih < bugun)
        {
            o.Hata(StokDosyasiSutunlari.SonKullanma, $"Miadı geçmiş ({tarih.ToString("dd.MM.yyyy", Turkce)}); stoğa alınamaz.");
        }
        return tarih;
    }

    public static DateOnly? TarihOku(string metin)
    {
        ArgumentNullException.ThrowIfNull(metin);
        var temiz = metin.Trim();
        if (int.TryParse(temiz, NumberStyles.None, CultureInfo.InvariantCulture, out var gun) && gun is >= EnKucukExcelGunu and <= EnBuyukExcelGunu)
        {
            return DateOnly.FromDateTime(DateTime.FromOADate(gun));
        }
        if (DateOnly.TryParseExact(temiz, GunBicimleri, CultureInfo.InvariantCulture, DateTimeStyles.None, out var tarih))
        {
            return tarih;
        }
        if (DateOnly.TryParseExact(temiz, AyBicimleri, CultureInfo.InvariantCulture, DateTimeStyles.None, out var ay))
        {
            return new DateOnly(ay.Year, ay.Month, DateTime.DaysInMonth(ay.Year, ay.Month));
        }
        return null;
    }

    private static string[] SerileriCoz(SatirOkuyucu o, bool ilacMi, int miktar)
    {
        if (!ilacMi)
        {
            return [];
        }
        var seriler = o.Metin(StokDosyasiSutunlari.SeriNumaralari).Split(SeriAyiricilari, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (seriler.Length != miktar)
        {
            o.Hata(StokDosyasiSutunlari.SeriNumaralari, seriler.Length == 0
                ? $"{miktar} kutunun seri numaraları gerekli; ilaçlar karekodla satılır. İTS stok listenizden alabilirsiniz."
                : $"{miktar} kutu yazılmış ama {seriler.Length} seri numarası var.");
        }
        if (seriler.FirstOrDefault(s => s.Length > KarekodKutu.SeriNoEnFazlaUzunluk) is { } uzun)
        {
            o.Hata(StokDosyasiSutunlari.SeriNumaralari, $"Seri numarası en fazla {KarekodKutu.SeriNoEnFazlaUzunluk} karakter olabilir: {uzun}");
        }
        return seriler;
    }

    private static IEnumerable<StokDosyasiHatasi> DosyaIciTekrarlar(IReadOnlyList<StokDosyasiSatiri> satirlar)
    {
        var turler = new Dictionary<string, StokDosyasiSatiri>();
        var partiler = new Dictionary<(string, string, DateOnly), int>();
        var seriler = new Dictionary<(string, string), int>();
        foreach (var satir in satirlar)
        {
            var gtin = satir.Barkod.Gtin14;
            if (turler.TryAdd(gtin, satir) is false && turler[gtin].IlacMi != satir.IlacMi)
            {
                yield return new StokDosyasiHatasi(satir.SatirNo, StokDosyasiSutunlari.Tur, $"Aynı barkod {turler[gtin].SatirNo}. satırda başka türde yazılmış.");
            }
            if (satir.Miktar == 0)
            {
                continue;
            }
            if (!partiler.TryAdd((gtin, satir.PartiNo!, satir.SonKullanmaTarihi!.Value), satir.SatirNo))
            {
                yield return new StokDosyasiHatasi(satir.SatirNo, StokDosyasiSutunlari.PartiNo,
                    $"Aynı ürün ve parti {partiler[(gtin, satir.PartiNo!, satir.SonKullanmaTarihi!.Value)]}. satırda da var. Miktarları tek satırda toplayın.");
            }
            foreach (var seri in satir.SeriNumaralari)
            {
                if (!seriler.TryAdd((gtin, seri), satir.SatirNo))
                {
                    yield return new StokDosyasiHatasi(satir.SatirNo, StokDosyasiSutunlari.SeriNumaralari, $"{seri} seri numarası dosyada iki kez geçiyor ({seriler[(gtin, seri)]}. satır).");
                }
            }
        }
    }

    private static string? Bossa(string metin) => metin.Length == 0 ? null : metin;

    private sealed class SatirOkuyucu(TabloSatiri satir, IReadOnlyDictionary<string, int> konumlar)
    {
        private readonly List<StokDosyasiHatasi> _hatalar = [];

        public int SatirNo => satir.SatirNo;

        public IReadOnlyList<StokDosyasiHatasi> Hatalar => _hatalar;

        public string Metin(string sutun) => konumlar.TryGetValue(sutun, out var sira) ? satir.Hucre(sira) : string.Empty;

        public void Hata(string sutun, string neden) => _hatalar.Add(new StokDosyasiHatasi(SatirNo, sutun, neden));

        public int TamSayi(string sutun, int enAz, int enFazla, int? varsayilan)
        {
            var metin = Metin(sutun).TrimStart('%').TrimEnd('%').Trim();
            if (metin.Length == 0 && varsayilan is { } deger)
            {
                return deger;
            }
            if (!int.TryParse(metin, NumberStyles.None, CultureInfo.InvariantCulture, out var sayi) || sayi < enAz || sayi > enFazla)
            {
                Hata(sutun, metin.Length == 0 ? "Boş bırakılamaz." : $"{enAz} ile {enFazla.ToString("N0", Turkce)} arasında tam sayı olmalı; yazılan: {metin}");
                return enAz;
            }
            return sayi;
        }

        public decimal Tutar(string sutun, decimal? varsayilan)
        {
            var metin = Metin(sutun).Replace("₺", string.Empty, StringComparison.Ordinal).Trim();
            if (metin.Length == 0 && varsayilan is { } deger)
            {
                return deger;
            }
            if (FiyatListesiOkuyucu.FiyatCoz(metin) is not { } tutar || !Para.SinirdaMi(tutar))
            {
                Hata(sutun, metin.Length == 0 ? "Boş bırakılamaz." : $"Tutar okunamadı: {metin}. Örnek: 123,45");
                return -1;
            }
            return Para.Kurusa(tutar);
        }

        public T Secenek<T>(string sutun, IReadOnlyDictionary<string, T> secenekler, string yardim)
            where T : struct
        {
            var metin = Metin(sutun);
            if (secenekler.TryGetValue(StokDosyasiSutunlari.Sadelestir(metin), out var secilen))
            {
                return secilen;
            }
            Hata(sutun, $"Tanınmadı: {metin}. {yardim}");
            return default;
        }
    }
}
