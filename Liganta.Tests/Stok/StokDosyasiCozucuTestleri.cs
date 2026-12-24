using System.IO.Compression;
using System.Text;
using Liganta.Core.StokDosyasi;
using Liganta.Core.Urunler;
using Liganta.Data.Demo;

namespace Liganta.Tests.Stok;

public class StokDosyasiCozucuTestleri
{
    private static readonly DateOnly Bugun = new(2026, 12, 24);
    private const string Baslik = "Barkod;Ürün adı;Tür;Etken madde;Satış fiyatı;KDV;Miktar;Parti no;Son kullanma tarihi;Alış fiyatı;Seri numaraları";
    private const string Ilac = "8699504010015;Parol 500 mg;İlaç;Parasetamol;45,50;10;2;P1;31.08.2028;30,25;SN1 SN2";

    private static (IReadOnlyList<StokDosyasiSatiri> Satirlar, IReadOnlyList<StokDosyasiHatasi> Hatalar) Coz(params string[] satirlar) =>
        new StokDosyasiCozucu().Coz(new CsvTabloBicimi().Oku(new MemoryStream(Encoding.UTF8.GetBytes(string.Join("\r\n", satirlar)))), Bugun);

    [Fact]
    public void Dogru_Satir_Butun_Alanlariyla_Okunur()
    {
        var (satirlar, hatalar) = Coz(Baslik, Ilac, "8690000000012;Krem;İlaç dışı;;99,90;20;3;;08.2028;;");

        Assert.Empty(hatalar);
        var ilac = satirlar[0];
        Assert.True(ilac.IlacMi && ilac.Receteli);
        Assert.Equal(45.50m, ilac.SatisFiyati);
        Assert.Equal(new DateOnly(2028, 8, 31), ilac.SonKullanmaTarihi);
        Assert.Equal(["SN1", "SN2"], ilac.SeriNumaralari);
        Assert.Equal(StokDosyasiCozucu.DevirPartisi, satirlar[1].PartiNo);
        Assert.Equal(new DateOnly(2028, 8, 31), satirlar[1].SonKullanmaTarihi);
    }

    [Theory]
    [InlineData("8699504010016;Parol;İlaç;Parasetamol;45,50;10;1;P1;08.2028;1;SN1", "Barkod")]
    [InlineData(";Parol;İlaç;Parasetamol;45,50;10;1;P1;08.2028;1;SN1", "Barkod")]
    [InlineData("8699504010015;;İlaç;Parasetamol;45,50;10;1;P1;08.2028;1;SN1", "Ürün adı")]
    [InlineData("8699504010015;Parol;Bilinmez;Parasetamol;45,50;10;1;P1;08.2028;1;SN1", "Tür")]
    [InlineData("8699504010015;Parol;İlaç;;45,50;10;1;P1;08.2028;1;SN1", "Etken madde")]
    [InlineData("8699504010015;Parol;İlaç;Parasetamol;abc;10;1;P1;08.2028;1;SN1", "Satış fiyatı")]
    [InlineData("8699504010015;Parol;İlaç;Parasetamol;0;10;1;P1;08.2028;1;SN1", "Satış fiyatı")]
    [InlineData("8699504010015;Parol;İlaç;Parasetamol;45,50;150;1;P1;08.2028;1;SN1", "KDV")]
    [InlineData("8699504010015;Parol;İlaç;Parasetamol;45,50;10;-1;P1;08.2028;1;SN1", "Miktar")]
    [InlineData("8699504010015;Parol;İlaç;Parasetamol;45,50;10;1;;08.2028;1;SN1", "Parti no")]
    [InlineData("8699504010015;Parol;İlaç;Parasetamol;45,50;10;1;P1;01.01.2026;1;SN1", "Son kullanma tarihi")]
    [InlineData("8699504010015;Parol;İlaç;Parasetamol;45,50;10;1;P1;31.02.2028;1;SN1", "Son kullanma tarihi")]
    [InlineData("8699504010015;Parol;İlaç;Parasetamol;45,50;10;2;P1;08.2028;1;SN1", "Seri numaraları")]
    [InlineData("8699504010015;Parol;İlaç;Parasetamol;45,50;10;1;P1;08.2028;1;", "Seri numaraları")]
    public void Hatali_Satir_Numarasi_Sutunu_Ve_Nedeniyle_Bildirilir(string satir, string sutun)
    {
        var (satirlar, hatalar) = Coz(Baslik, satir);

        Assert.Empty(satirlar);
        var hata = Assert.Single(hatalar);
        Assert.Equal(2, hata.SatirNo);
        Assert.Equal(sutun, hata.Sutun);
        Assert.DoesNotContain("Parameter", hata.Neden);
        Assert.True(hata.Neden.Length > 5);
    }

    [Fact]
    public void Ayni_Parti_Ya_Da_Seri_No_Iki_Kez_Yazilirsa_Hata_Verir()
    {
        var (_, hatalar) = Coz(Baslik, Ilac, Ilac);

        Assert.Equal(3, hatalar.Count);
        Assert.All(hatalar, h => Assert.Equal(3, h.SatirNo));
    }

    [Fact]
    public void Eksik_Sutun_Bos_Dosya_Ve_Kapanmayan_Tirnak_Aciklanir()
    {
        Assert.Contains("Miktar", Assert.Throws<StokDosyasiOkunamadiHatasi>(() => Coz("Barkod;Ürün adı;Tür;Satış fiyatı;KDV", "1;2;3;4;5")).Message);
        Assert.Throws<StokDosyasiOkunamadiHatasi>(() => Coz(string.Empty));
        Assert.Throws<StokDosyasiOkunamadiHatasi>(() => Coz(Baslik));
        Assert.Throws<StokDosyasiOkunamadiHatasi>(() => Coz(Baslik, "\"açık"));
    }

    [Fact]
    public void Windows_1254_Ile_Kaydedilen_Csv_Dosyasinda_Turkce_Harfler_Bozulmaz()
    {
        var bicim = new CsvTabloBicimi();
        var baytlar = Encoding.GetEncoding(1254).GetBytes("Ürün adı;Tür\r\nÖksürük Şurubu;İlaç");

        var tablo = bicim.Oku(new MemoryStream(baytlar));

        Assert.Equal("Öksürük Şurubu", tablo[1].Hucre(0));
        Assert.Equal("İlaç", tablo[1].Hucre(1));
    }

    [Theory]
    [InlineData("a.xlsx")]
    [InlineData("a.csv")]
    public void Yazilan_Dosya_Ayni_Degerlerle_Geri_Okunur(string ad)
    {
        var bicim = StokDosyasiServisi.BicimBul(ad);
        IReadOnlyList<string>[] satirlar = [["Barkod", "Ürün \"adı\"", "A & B; <c>"], ["08699504010015", "", "İğne\nucu"]];
        using var akis = new MemoryStream();

        bicim.Yaz(akis, satirlar);
        akis.Position = 0;
        var okunan = bicim.Oku(akis);

        Assert.Equal(2, okunan.Count);
        for (var i = 0; i < 2; i++)
        {
            for (var j = 0; j < 3; j++)
            {
                Assert.Equal(satirlar[i][j], okunan[i].Hucre(j));
            }
        }
    }

    [Fact]
    public void Excelin_Kendi_Kaydettigi_Ortak_Metin_Sayi_Ve_Tarih_Hucreleri_Okunur()
    {
        using var akis = new MemoryStream();
        using (var paket = new ZipArchive(akis, ZipArchiveMode.Create, true))
        {
            Yaz(paket, "xl/workbook.xml", "<workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\"><sheets><sheet name=\"S\" sheetId=\"1\" r:id=\"rId3\"/></sheets></workbook>");
            Yaz(paket, "xl/_rels/workbook.xml.rels", "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId3\" Type=\"x\" Target=\"worksheets/sheet1.xml\"/></Relationships>");
            Yaz(paket, "xl/sharedStrings.xml", "<sst xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"><si><t>Ürün</t></si><si><r><t>Pa</t></r><r><t>rol</t></r></si></sst>");
            Yaz(paket, "xl/worksheets/sheet1.xml", "<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"><sheetData><row r=\"1\"><c r=\"A1\" t=\"s\"><v>0</v></c></row><row r=\"5\"><c r=\"A5\" t=\"s\"><v>1</v></c><c r=\"C5\"><v>8.699504010015E12</v></c><c r=\"D5\"><v>46996</v></c><c r=\"E5\"><v>45.5</v></c></row></sheetData></worksheet>");
        }
        akis.Position = 0;

        var tablo = new ExcelTabloBicimi().Oku(akis);

        Assert.Equal(5, tablo[1].SatirNo);
        Assert.Equal("Parol", tablo[1].Hucre(0));
        Assert.Equal(string.Empty, tablo[1].Hucre(1));
        Assert.Equal("8699504010015", tablo[1].Hucre(2));
        Assert.Equal(new DateOnly(2028, 8, 31), StokDosyasiCozucu.TarihOku(tablo[1].Hucre(3)));
        Assert.Equal("45.5", tablo[1].Hucre(4));

        static void Yaz(ZipArchive paket, string yol, string xml)
        {
            using var yazici = new StreamWriter(paket.CreateEntry(yol).Open());
            yazici.Write(xml);
        }
    }

    [Fact]
    public void Excel_Olmayan_Dosya_Ve_Bilinmeyen_Uzanti_Anlasilir_Mesajla_Reddedilir()
    {
        Assert.Contains("okunamadı", Assert.Throws<StokDosyasiOkunamadiHatasi>(() => new ExcelTabloBicimi().Oku(new MemoryStream([1, 2, 3]))).Message);
        Assert.Contains(".xls", Assert.Throws<StokDosyasiOkunamadiHatasi>(() => StokDosyasiServisi.BicimBul("stok.xls")).Message);
    }

    [Fact]
    public void Ornek_Dosya_1200_Urun_Icerir_Her_Uretimde_Aynidir_Ve_Hatasizdir()
    {
        var bicim = new ExcelTabloBicimi();
        using var akis = new MemoryStream();
        bicim.Yaz(akis, OrnekStokDosyasi.Satirlar());
        akis.Position = 0;

        var (satirlar, hatalar) = new StokDosyasiCozucu().Coz(bicim.Oku(akis), Bugun);

        Assert.Empty(hatalar);
        Assert.Equal(OrnekStokDosyasi.UrunSayisi, satirlar.Count);
        Assert.Equal(1000, satirlar.Count(s => s.IlacMi));
        Assert.Equal(12, satirlar.Count(s => s.ReceteTuru == ReceteTuru.Kirmizi));
        Assert.Equal(OrnekStokDosyasi.Satirlar().SelectMany(s => s), OrnekStokDosyasi.Satirlar().SelectMany(s => s));
    }
}
