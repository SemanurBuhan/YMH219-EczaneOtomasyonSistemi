using System.Diagnostics.CodeAnalysis;
using Liganta.Core.Stok.Hatalar;
using Liganta.Core.Urunler;
using Liganta.Core.Zaman;

namespace Liganta.Core.Karekod;

public sealed class KarekodCozucu : IKarekodCozucu
{
    public const char GrupAyirici = '\u001D';

    public const int DegiskenAlanEnFazlaUzunluk = 20;

    private static readonly string[] GorunurAyiricilar = ["<GS>", "{GS}", "␝"];

    private readonly TimeProvider _saat;

    public KarekodCozucu()
        : this(TimeProvider.System)
    {
    }

    public KarekodCozucu(TimeProvider saat)
    {
        ArgumentNullException.ThrowIfNull(saat);
        _saat = saat;
    }

    public KarekodBilgisi Coz(string hamVeri)
    {
        var hata = Ayristir(hamVeri, out var bilgi);
        if (hata is not null)
        {
            throw new GecersizKarekodHatasi(hata, hamVeri);
        }
        return YuzyiliBelirle(bilgi!);
    }

    public bool TryCoz(string? hamVeri, [NotNullWhen(true)] out KarekodBilgisi? bilgi)
    {
        if (Ayristir(hamVeri, out var cozulen) is not null)
        {
            bilgi = null;
            return false;
        }
        bilgi = YuzyiliBelirle(cozulen!);
        return true;
    }

    private KarekodBilgisi YuzyiliBelirle(KarekodBilgisi bilgi)
    {
        var buYil = TurkiyeSaati.Gun(TurkiyeSaati.SimdiUtc(_saat)).Year;
        var fark = bilgi.SonKullanmaTarihi.Year - buYil;
        return fark switch
        {
            >= 51 => bilgi with { SonKullanmaTarihi = bilgi.SonKullanmaTarihi.AddYears(-100) },
            <= -50 => bilgi with { SonKullanmaTarihi = bilgi.SonKullanmaTarihi.AddYears(100) },
            _ => bilgi
        };
    }

    private static string? Ayristir(string? hamVeri, out KarekodBilgisi? bilgi)
    {
        bilgi = null;
        if (string.IsNullOrWhiteSpace(hamVeri))
        {
            return "Okutulan veri boş.";
        }

        var veri = Normallestir(hamVeri);
        if (veri.Length == 0)
        {
            return "Okutulan veri boş.";
        }

        var alanlar = new Alanlar();
        var hata = veri[0] == '('
            ? ParantezliAyristir(veri, ref alanlar)
            : HamAyristir(veri, ref alanlar);
        if (hata is not null)
        {
            return hata;
        }

        if (alanlar.Gtin is null)
        {
            return "GTIN (01) alanı eksik.";
        }
        if (alanlar.SeriNo is null)
        {
            return "Seri numarası (21) alanı eksik.";
        }
        if (alanlar.Skt is null)
        {
            return "Son kullanma tarihi (17) alanı eksik.";
        }
        if (alanlar.PartiNo is null)
        {
            return "Parti numarası (10) alanı eksik.";
        }

        bilgi = new KarekodBilgisi(alanlar.Gtin, alanlar.SeriNo, alanlar.PartiNo, alanlar.Skt.Value);
        return null;
    }

    private static string Normallestir(string hamVeri)
    {
        var veri = hamVeri.Trim();
        if (veri.Length >= 3 && veri[0] == ']')
        {
            veri = veri[3..];
        }
        foreach (var ayirici in GorunurAyiricilar)
        {
            if (veri.Contains(ayirici, StringComparison.OrdinalIgnoreCase))
            {
                veri = veri.Replace(ayirici, "\u001D", StringComparison.OrdinalIgnoreCase);
            }
        }
        return veri.Trim(GrupAyirici, ' ', '\r', '\n', '\t');
    }

    private static string? HamAyristir(string veri, ref Alanlar alanlar)
    {
        var konum = 0;
        while (konum < veri.Length)
        {
            if (veri[konum] == GrupAyirici)
            {
                konum++;
                continue;
            }
            if (konum + 2 > veri.Length || !RakamMi(veri[konum]) || !RakamMi(veri[konum + 1]))
            {
                return $"{konum + 1}. karakterde uygulama tanımlayıcısı bekleniyordu.";
            }

            var ai = veri.Substring(konum, 2);
            konum += 2;
            var sabitUzunluk = SabitUzunluk(ai);
            string deger;
            if (sabitUzunluk > 0)
            {
                if (konum + sabitUzunluk > veri.Length)
                {
                    return $"({ai}) alanı {sabitUzunluk} karakter olmalı, veri erken bitti.";
                }
                deger = veri.Substring(konum, sabitUzunluk);
                konum += sabitUzunluk;
            }
            else
            {
                var bitis = veri.IndexOf(GrupAyirici, konum);
                if (bitis < 0)
                {
                    bitis = veri.Length;
                }
                deger = veri[konum..bitis];
                konum = bitis;
            }

            var hata = AlanIsle(ai, deger, ref alanlar);
            if (hata is not null)
            {
                return hata;
            }
        }
        return null;
    }

    private static string? ParantezliAyristir(string veri, ref Alanlar alanlar)
    {
        var konum = 0;
        while (konum < veri.Length)
        {
            if (veri[konum] == GrupAyirici || veri[konum] == ' ')
            {
                konum++;
                continue;
            }
            if (!AiBaslangiciMi(veri, konum))
            {
                return $"{konum + 1}. karakterde (AI) biçiminde uygulama tanımlayıcısı bekleniyordu.";
            }

            var ai = veri.Substring(konum + 1, 2);
            var baslangic = konum + 4;
            var bitis = baslangic;
            while (bitis < veri.Length && veri[bitis] != GrupAyirici && !AiBaslangiciMi(veri, bitis))
            {
                bitis++;
            }

            var hata = AlanIsle(ai, veri[baslangic..bitis].TrimEnd(' '), ref alanlar);
            if (hata is not null)
            {
                return hata;
            }
            konum = bitis;
        }
        return null;
    }

    private static string? AlanIsle(string ai, string deger, ref Alanlar alanlar)
    {
        switch (ai)
        {
            case "01":
                if (alanlar.Gtin is not null)
                {
                    return "GTIN (01) alanı birden fazla kez geçiyor.";
                }
                if (deger.Length != 14 || !Barkod.TryOlustur(deger, out var gtin))
                {
                    return $"GTIN (01) geçersiz: '{deger}'.";
                }
                alanlar.Gtin = gtin;
                return null;

            case "17":
                if (alanlar.Skt is not null)
                {
                    return "Son kullanma tarihi (17) alanı birden fazla kez geçiyor.";
                }
                var skt = TarihCoz(deger);
                if (skt is null)
                {
                    return $"Son kullanma tarihi (17) geçersiz: '{deger}'. YYAAGG biçiminde olmalı.";
                }
                alanlar.Skt = skt;
                return null;

            case "21":
                if (alanlar.SeriNo is not null)
                {
                    return "Seri numarası (21) alanı birden fazla kez geçiyor.";
                }
                var seriHata = DegiskenAlanHatasi("Seri numarası (21)", deger);
                if (seriHata is not null)
                {
                    return seriHata;
                }
                alanlar.SeriNo = deger;
                return null;

            case "10":
                if (alanlar.PartiNo is not null)
                {
                    return "Parti numarası (10) alanı birden fazla kez geçiyor.";
                }
                var partiHata = DegiskenAlanHatasi("Parti numarası (10)", deger);
                if (partiHata is not null)
                {
                    return partiHata;
                }
                alanlar.PartiNo = deger;
                return null;

            default:
                var uzunluk = SabitUzunluk(ai);
                if (uzunluk > 0 && deger.Length == uzunluk)
                {
                    return null;
                }
                return $"Tanınmayan ya da hatalı uygulama tanımlayıcısı: ({ai}).";
        }
    }

    private static int SabitUzunluk(string ai) => ai switch
    {
        "00" => 18,
        "01" or "02" => 14,
        "11" or "12" or "13" or "15" or "16" or "17" => 6,
        "20" => 2,
        _ => 0
    };

    private static string? DegiskenAlanHatasi(string alanAdi, string deger)
    {
        if (deger.Length == 0)
        {
            return $"{alanAdi} boş.";
        }
        if (deger.Length > DegiskenAlanEnFazlaUzunluk)
        {
            return $"{alanAdi} en fazla {DegiskenAlanEnFazlaUzunluk} karakter olabilir.";
        }
        foreach (var karakter in deger)
        {
            if (karakter is < '!' or > '~')
            {
                return $"{alanAdi} geçersiz karakter içeriyor.";
            }
        }
        return null;
    }

    private static DateOnly? TarihCoz(string deger)
    {
        if (deger.Length != 6)
        {
            return null;
        }
        foreach (var karakter in deger)
        {
            if (!RakamMi(karakter))
            {
                return null;
            }
        }
        var yil = 2000 + (deger[0] - '0') * 10 + (deger[1] - '0');
        var ay = (deger[2] - '0') * 10 + (deger[3] - '0');
        var gun = (deger[4] - '0') * 10 + (deger[5] - '0');
        if (ay is < 1 or > 12)
        {
            return null;
        }
        var aydakiGun = DateTime.DaysInMonth(yil, ay);
        if (gun == 0)
        {
            gun = aydakiGun;
        }
        if (gun > aydakiGun)
        {
            return null;
        }
        return new DateOnly(yil, ay, gun);
    }

    private static bool AiBaslangiciMi(string veri, int konum) =>
        konum + 3 < veri.Length
        && veri[konum] == '('
        && RakamMi(veri[konum + 1])
        && RakamMi(veri[konum + 2])
        && veri[konum + 3] == ')';

    private static bool RakamMi(char karakter) => karakter is >= '0' and <= '9';

    private struct Alanlar
    {
        public Barkod? Gtin;
        public string? SeriNo;
        public string? PartiNo;
        public DateOnly? Skt;
    }
}
