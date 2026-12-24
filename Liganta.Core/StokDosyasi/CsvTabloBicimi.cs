using System.Text;

namespace Liganta.Core.StokDosyasi;

public sealed class CsvTabloBicimi : ITabloBicimi
{
    private const char Ayirici = ';';

    private const int TurkceKodSayfasi = 1254;

    private static readonly char[] Ayiricilar = [';', '\t', ','];

    static CsvTabloBicimi()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    public string Uzanti => ".csv";

    public IReadOnlyList<TabloSatiri> Oku(Stream akis)
    {
        ArgumentNullException.ThrowIfNull(akis);
        var metin = MetneCevir(akis);
        var ayirici = AyiriciBul(metin);
        var satirlar = new List<TabloSatiri>();
        var hucreler = new List<string>();
        var hucre = new StringBuilder();
        var tirnakta = false;
        var satirNo = 1;
        var baslangic = 1;

        void SatiriBitir()
        {
            hucreler.Add(hucre.ToString());
            hucre.Clear();
            var satir = new TabloSatiri(baslangic, hucreler.ToArray());
            if (!satir.BosMu)
            {
                satirlar.Add(satir);
            }
            hucreler.Clear();
        }

        for (var i = 0; i < metin.Length; i++)
        {
            var karakter = metin[i];
            if (tirnakta)
            {
                if (karakter == '"' && i + 1 < metin.Length && metin[i + 1] == '"')
                {
                    hucre.Append('"');
                    i++;
                }
                else if (karakter == '"')
                {
                    tirnakta = false;
                }
                else
                {
                    satirNo += karakter == '\n' ? 1 : 0;
                    hucre.Append(karakter);
                }
            }
            else if (karakter == '"' && string.IsNullOrWhiteSpace(hucre.ToString()))
            {
                hucre.Clear();
                tirnakta = true;
            }
            else if (karakter == ayirici)
            {
                hucreler.Add(hucre.ToString());
                hucre.Clear();
            }
            else if (karakter == '\n')
            {
                SatiriBitir();
                satirNo++;
                baslangic = satirNo;
                StokDosyasiSinirlari.SatirSayisiDenetle(satirlar.Count);
            }
            else if (karakter != '\r')
            {
                hucre.Append(karakter);
            }
        }
        if (tirnakta)
        {
            throw new StokDosyasiOkunamadiHatasi($"{baslangic}. satırda açılan tırnak kapanmamış. Dosyayı Excel'de açıp yeniden kaydedin.");
        }
        SatiriBitir();
        return satirlar;
    }

    public void Yaz(Stream akis, IEnumerable<IReadOnlyList<string>> satirlar)
    {
        ArgumentNullException.ThrowIfNull(akis);
        ArgumentNullException.ThrowIfNull(satirlar);
        using var yazici = new StreamWriter(akis, new UTF8Encoding(true), leaveOpen: true) { NewLine = "\r\n" };
        foreach (var satir in satirlar)
        {
            yazici.WriteLine(string.Join(Ayirici, satir.Select(Tirnakla)));
        }
    }

    private static string Tirnakla(string deger) =>
        deger.AsSpan().IndexOfAny("\";\n\r") >= 0 ? $"\"{deger.Replace("\"", "\"\"", StringComparison.Ordinal)}\"" : deger;

    private static char AyiriciBul(string metin)
    {
        var ilkSatir = metin.AsSpan();
        var son = ilkSatir.IndexOf('\n');
        if (son >= 0)
        {
            ilkSatir = ilkSatir[..son];
        }
        var bulunan = Ayirici;
        var enCok = 0;
        foreach (var aday in Ayiricilar)
        {
            var sayi = ilkSatir.Count(aday);
            if (sayi > enCok)
            {
                (bulunan, enCok) = (aday, sayi);
            }
        }
        return bulunan;
    }

    private static string MetneCevir(Stream akis)
    {
        using var bellek = new MemoryStream();
        akis.CopyTo(bellek);
        var baytlar = bellek.ToArray();
        try
        {
            return new UTF8Encoding(false, true).GetString(baytlar).TrimStart('\uFEFF');
        }
        catch (DecoderFallbackException)
        {
            return Encoding.GetEncoding(TurkceKodSayfasi).GetString(baytlar);
        }
    }
}
