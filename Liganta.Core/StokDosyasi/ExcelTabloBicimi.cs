using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml;

namespace Liganta.Core.StokDosyasi;

public sealed class ExcelTabloBicimi : ITabloBicimi
{
    private const string Ana = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private const string Iliski = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private const string PaketIliski = "http://schemas.openxmlformats.org/package/2006/relationships";
    private const string OkunamadiMesaji = "Excel dosyası okunamadı. Dosya bozuk olabilir; Excel'de açıp .xlsx olarak yeniden kaydedin.";

    private static readonly XmlReaderSettings OkumaAyari = new()
    {
        DtdProcessing = DtdProcessing.Prohibit,
        XmlResolver = null,
        MaxCharactersInDocument = StokDosyasiSinirlari.EnFazlaAcilmisBayt
    };

    public string Uzanti => ".xlsx";

    public IReadOnlyList<TabloSatiri> Oku(Stream akis)
    {
        ArgumentNullException.ThrowIfNull(akis);
        try
        {
            using var paket = new ZipArchive(akis, ZipArchiveMode.Read, leaveOpen: true);
            if (paket.Entries.Sum(g => g.Length) > StokDosyasiSinirlari.EnFazlaAcilmisBayt)
            {
                throw new StokDosyasiOkunamadiHatasi("Excel dosyası çok büyük. Yalnızca stok sayfasını içeren bir dosya yükleyin.");
            }
            var metinler = OrtakMetinleriOku(paket);
            return SayfayiOku(paket.GetEntry(IlkSayfaYolu(paket)) ?? throw new StokDosyasiOkunamadiHatasi(OkunamadiMesaji), metinler);
        }
        catch (Exception hata) when (hata is InvalidDataException or XmlException or FormatException or OverflowException)
        {
            throw new StokDosyasiOkunamadiHatasi(OkunamadiMesaji, hata);
        }
    }

    public void Yaz(Stream akis, IEnumerable<IReadOnlyList<string>> satirlar)
    {
        ArgumentNullException.ThrowIfNull(akis);
        ArgumentNullException.ThrowIfNull(satirlar);
        using var paket = new ZipArchive(akis, ZipArchiveMode.Create, leaveOpen: true);
        MetinYaz(paket, "[Content_Types].xml",
            "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/><Default Extension=\"xml\" ContentType=\"application/xml\"/>"
            + "<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>"
            + "<Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>"
            + "<Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/></Types>");
        MetinYaz(paket, "_rels/.rels", $"<Relationships xmlns=\"{PaketIliski}\"><Relationship Id=\"rId1\" Type=\"{Iliski}/officeDocument\" Target=\"xl/workbook.xml\"/></Relationships>");
        MetinYaz(paket, "xl/workbook.xml", $"<workbook xmlns=\"{Ana}\" xmlns:r=\"{Iliski}\"><sheets><sheet name=\"Stok\" sheetId=\"1\" r:id=\"rId1\"/></sheets></workbook>");
        MetinYaz(paket, "xl/_rels/workbook.xml.rels", $"<Relationships xmlns=\"{PaketIliski}\"><Relationship Id=\"rId1\" Type=\"{Iliski}/worksheet\" Target=\"worksheets/sheet1.xml\"/><Relationship Id=\"rId2\" Type=\"{Iliski}/styles\" Target=\"styles.xml\"/></Relationships>");
        MetinYaz(paket, "xl/styles.xml",
            $"<styleSheet xmlns=\"{Ana}\"><fonts count=\"2\"><font><sz val=\"11\"/><name val=\"Calibri\"/></font><font><b/><sz val=\"11\"/><name val=\"Calibri\"/></font></fonts>"
            + "<fills count=\"2\"><fill><patternFill patternType=\"none\"/></fill><fill><patternFill patternType=\"gray125\"/></fill></fills><borders count=\"1\"><border/></borders>"
            + "<cellStyleXfs count=\"1\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\"/></cellStyleXfs>"
            + "<cellXfs count=\"2\"><xf numFmtId=\"49\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\"/><xf numFmtId=\"49\" fontId=\"1\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\" applyFont=\"1\"/></cellXfs></styleSheet>");
        SayfayiYaz(paket, satirlar);
    }

    private static void SayfayiYaz(ZipArchive paket, IEnumerable<IReadOnlyList<string>> satirlar)
    {
        using var akis = paket.CreateEntry("xl/worksheets/sheet1.xml", CompressionLevel.Optimal).Open();
        using var yazici = XmlWriter.Create(akis, new XmlWriterSettings { Encoding = new UTF8Encoding(false), CheckCharacters = true });
        yazici.WriteStartDocument(true);
        yazici.WriteStartElement("worksheet", Ana);
        yazici.WriteStartElement("sheetViews", Ana);
        yazici.WriteStartElement("sheetView", Ana);
        yazici.WriteAttributeString("workbookViewId", "0");
        yazici.WriteStartElement("pane", Ana);
        yazici.WriteAttributeString("ySplit", "1");
        yazici.WriteAttributeString("topLeftCell", "A2");
        yazici.WriteAttributeString("activePane", "bottomLeft");
        yazici.WriteAttributeString("state", "frozen");
        yazici.WriteEndElement();
        yazici.WriteEndElement();
        yazici.WriteEndElement();
        yazici.WriteStartElement("cols", Ana);
        yazici.WriteStartElement("col", Ana);
        yazici.WriteAttributeString("min", "1");
        yazici.WriteAttributeString("max", "30");
        yazici.WriteAttributeString("width", "20");
        yazici.WriteAttributeString("style", "0");
        yazici.WriteAttributeString("customWidth", "1");
        yazici.WriteEndElement();
        yazici.WriteEndElement();
        yazici.WriteStartElement("sheetData", Ana);
        var satirNo = 0;
        foreach (var satir in satirlar)
        {
            satirNo++;
            yazici.WriteStartElement("row", Ana);
            yazici.WriteAttributeString("r", satirNo.ToString(CultureInfo.InvariantCulture));
            for (var i = 0; i < satir.Count; i++)
            {
                if (satir[i].Length == 0)
                {
                    continue;
                }
                yazici.WriteStartElement("c", Ana);
                yazici.WriteAttributeString("r", SutunAdi(i) + satirNo.ToString(CultureInfo.InvariantCulture));
                yazici.WriteAttributeString("s", satirNo == 1 ? "1" : "0");
                yazici.WriteAttributeString("t", "inlineStr");
                yazici.WriteStartElement("is", Ana);
                yazici.WriteElementString("t", Ana, satir[i]);
                yazici.WriteEndElement();
                yazici.WriteEndElement();
            }
            yazici.WriteEndElement();
        }
        yazici.WriteEndElement();
        yazici.WriteEndElement();
    }

    private static void MetinYaz(ZipArchive paket, string yol, string xml)
    {
        using var yazici = new StreamWriter(paket.CreateEntry(yol, CompressionLevel.Optimal).Open(), new UTF8Encoding(false));
        yazici.Write("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
        yazici.Write(xml);
    }

    private static string IlkSayfaYolu(ZipArchive paket)
    {
        string? iliskiNo = null;
        using (var okuyucu = Ac(paket, "xl/workbook.xml"))
        {
            while (okuyucu is not null && okuyucu.Read())
            {
                if (okuyucu.NodeType == XmlNodeType.Element && okuyucu.LocalName == "sheet")
                {
                    iliskiNo = okuyucu.GetAttribute("id", Iliski);
                    break;
                }
            }
        }
        using (var okuyucu = Ac(paket, "xl/_rels/workbook.xml.rels"))
        {
            while (okuyucu is not null && okuyucu.Read())
            {
                if (okuyucu.NodeType == XmlNodeType.Element && okuyucu.LocalName == "Relationship" && okuyucu.GetAttribute("Id") == iliskiNo
                    && okuyucu.GetAttribute("Target") is { } hedef)
                {
                    return hedef.StartsWith('/') ? hedef[1..] : "xl/" + hedef;
                }
            }
        }
        throw new StokDosyasiOkunamadiHatasi(OkunamadiMesaji);
    }

    private static XmlReader? Ac(ZipArchive paket, string yol) =>
        paket.GetEntry(yol) is { } girdi ? XmlReader.Create(girdi.Open(), new XmlReaderSettings
        {
            DtdProcessing = OkumaAyari.DtdProcessing,
            XmlResolver = null,
            MaxCharactersInDocument = OkumaAyari.MaxCharactersInDocument,
            CloseInput = true
        }) : null;

    private static List<string> OrtakMetinleriOku(ZipArchive paket)
    {
        var metinler = new List<string>();
        using var okuyucu = Ac(paket, "xl/sharedStrings.xml");
        while (okuyucu is not null && okuyucu.Read())
        {
            if (okuyucu.NodeType == XmlNodeType.Element && okuyucu.LocalName == "si")
            {
                using var alt = okuyucu.ReadSubtree();
                metinler.Add(MetniTopla(alt));
            }
        }
        return metinler;
    }

    private static string MetniTopla(XmlReader okuyucu)
    {
        var metin = new StringBuilder();
        while (okuyucu.Read())
        {
            if (okuyucu.NodeType == XmlNodeType.Element && okuyucu.LocalName == "rPh")
            {
                using var atlanan = okuyucu.ReadSubtree();
                while (atlanan.Read())
                {
                }
            }
            else if (okuyucu.NodeType == XmlNodeType.Element && okuyucu.LocalName == "t" && !okuyucu.IsEmptyElement && okuyucu.Read()
                && okuyucu.NodeType is XmlNodeType.Text or XmlNodeType.SignificantWhitespace or XmlNodeType.Whitespace)
            {
                metin.Append(okuyucu.Value);
            }
        }
        return metin.ToString();
    }

    private static List<TabloSatiri> SayfayiOku(ZipArchiveEntry sayfa, List<string> metinler)
    {
        var satirlar = new List<TabloSatiri>();
        using var okuyucu = XmlReader.Create(sayfa.Open(), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, CloseInput = true });
        var satirNo = 0;
        while (okuyucu.Read())
        {
            if (okuyucu.NodeType != XmlNodeType.Element || okuyucu.LocalName != "row")
            {
                continue;
            }
            satirNo = int.TryParse(okuyucu.GetAttribute("r"), NumberStyles.None, CultureInfo.InvariantCulture, out var no) ? no : satirNo + 1;
            using var alt = okuyucu.ReadSubtree();
            var satir = new TabloSatiri(satirNo, HucreleriOku(alt, metinler));
            if (!satir.BosMu)
            {
                satirlar.Add(satir);
                StokDosyasiSinirlari.SatirSayisiDenetle(satirlar.Count);
            }
        }
        return satirlar;
    }

    private static List<string> HucreleriOku(XmlReader satir, List<string> metinler)
    {
        const int enFazlaSutun = 200;
        var hucreler = new List<string>();
        while (satir.Read())
        {
            if (satir.NodeType != XmlNodeType.Element || satir.LocalName != "c")
            {
                continue;
            }
            var sira = SutunSirasi(satir.GetAttribute("r")) ?? hucreler.Count;
            var tur = satir.GetAttribute("t");
            using var alt = satir.ReadSubtree();
            var deger = HucreDegeri(alt, tur, metinler);
            if (sira >= enFazlaSutun)
            {
                continue;
            }
            while (hucreler.Count <= sira)
            {
                hucreler.Add(string.Empty);
            }
            hucreler[sira] = deger;
        }
        return hucreler;
    }

    private static string HucreDegeri(XmlReader hucre, string? tur, List<string> metinler)
    {
        if (tur == "inlineStr")
        {
            return MetniTopla(hucre);
        }
        var ham = string.Empty;
        while (hucre.Read())
        {
            if (hucre.NodeType == XmlNodeType.Element && hucre.LocalName == "v" && !hucre.IsEmptyElement && hucre.Read())
            {
                ham = hucre.Value;
            }
        }
        if (tur == "s")
        {
            return int.TryParse(ham, NumberStyles.None, CultureInfo.InvariantCulture, out var sira) && sira < metinler.Count ? metinler[sira] : string.Empty;
        }
        if (tur is null or "n" && double.TryParse(ham, NumberStyles.Float, CultureInfo.InvariantCulture, out var sayi) && Math.Abs(sayi) < 1e20)
        {
            return ((decimal)sayi).ToString("0.############", CultureInfo.InvariantCulture);
        }
        return ham;
    }

    private static int? SutunSirasi(string? konum)
    {
        var sira = 0;
        foreach (var harf in konum ?? string.Empty)
        {
            if (harf is < 'A' or > 'Z')
            {
                break;
            }
            sira = sira * 26 + (harf - 'A' + 1);
            if (sira > 20000)
            {
                break;
            }
        }
        return sira == 0 ? null : sira - 1;
    }

    private static string SutunAdi(int sira)
    {
        var ad = string.Empty;
        for (var n = sira + 1; n > 0; n = (n - 1) / 26)
        {
            ad = (char)('A' + (n - 1) % 26) + ad;
        }
        return ad;
    }
}
