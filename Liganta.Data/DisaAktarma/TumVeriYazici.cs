using System.Data.Common;
using System.Globalization;
using System.IO.Compression;
using System.Text;
using Liganta.Core.Arayuzler;
using Liganta.Core.DisaAktarma;
using Liganta.Core.Hastalar;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Data.DisaAktarma;

public sealed class TumVeriYazici : ITumVeriYazici
{
    private static readonly HashSet<string> AtlananSutunlar = ["parola_ozeti", "tc_ozeti", "tc_sifreli", "surum", "xmin"];

    private readonly LigantaDbContext _baglam;
    private readonly ITcKoruyucu _tcKoruyucu;

    public TumVeriYazici(LigantaDbContext baglam, ITcKoruyucu tcKoruyucu)
    {
        ArgumentNullException.ThrowIfNull(baglam);
        ArgumentNullException.ThrowIfNull(tcKoruyucu);
        _baglam = baglam;
        _tcKoruyucu = tcKoruyucu;
    }

    public async Task<VeriDisaAktarimOzeti> ZipYazAsync(Stream hedef, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(hedef);
        var tablolar = _baglam.Model.GetEntityTypes()
            .Where(t => t.GetTableName() is not null)
            .Select(t => (Sema: t.GetSchema() ?? "public", Ad: t.GetTableName()!))
            .Distinct()
            .OrderBy(t => t.Sema, StringComparer.Ordinal)
            .ThenBy(t => t.Ad, StringComparer.Ordinal)
            .ToList();

        var baglanti = _baglam.Database.GetDbConnection();
        var acikTutuldu = baglanti.State == System.Data.ConnectionState.Open;
        if (!acikTutuldu)
        {
            await baglanti.OpenAsync(iptal);
        }
        try
        {
            using var zip = new ZipArchive(hedef, ZipArchiveMode.Create, leaveOpen: true);
            var toplamSatir = 0;
            foreach (var (sema, ad) in tablolar)
            {
                toplamSatir += await TabloYazAsync(zip, baglanti, sema, ad, iptal);
            }
            OkuBeni(zip, tablolar.Count, toplamSatir);
            return new VeriDisaAktarimOzeti(tablolar.Count, toplamSatir);
        }
        finally
        {
            if (!acikTutuldu)
            {
                await baglanti.CloseAsync();
            }
        }
    }

    private async Task<int> TabloYazAsync(ZipArchive zip, DbConnection baglanti, string sema, string ad, CancellationToken iptal)
    {
        await using var komut = baglanti.CreateCommand();
#pragma warning disable CA2100
        komut.CommandText = $"SELECT * FROM \"{sema}\".\"{ad}\"";
#pragma warning restore CA2100
        await using var okuyucu = await komut.ExecuteReaderAsync(iptal);
        var sutunlar = Enumerable.Range(0, okuyucu.FieldCount).Select(okuyucu.GetName).ToList();
        var yazilacak = sutunlar.Select((s, i) => (Ad: s, Sira: i)).Where(s => !AtlananSutunlar.Contains(s.Ad)).ToList();
        var tcSira = sema == "cari" && ad == "hastalar" ? sutunlar.IndexOf("tc_sifreli") : -1;

        var girdi = zip.CreateEntry($"{sema}/{ad}.csv", CompressionLevel.Optimal);
        await using var akis = girdi.Open();
        await using var yazici = new StreamWriter(akis, new UTF8Encoding(true));
        var baslik = yazilacak.Select(s => s.Ad).ToList();
        if (tcSira >= 0)
        {
            baslik.Add("tc_kimlik_no");
        }
        await yazici.WriteLineAsync(string.Join(';', baslik.Select(Kacis)));

        var satirSayisi = 0;
        var degerler = new object[okuyucu.FieldCount];
        while (await okuyucu.ReadAsync(iptal))
        {
            okuyucu.GetValues(degerler);
            var hucreler = yazilacak.Select(s => Kacis(Metin(degerler[s.Sira]))).ToList();
            if (tcSira >= 0)
            {
                hucreler.Add(Kacis(TcCoz(degerler[tcSira])));
            }
            await yazici.WriteLineAsync(string.Join(';', hucreler));
            satirSayisi++;
        }
        return satirSayisi;
    }

    private string TcCoz(object deger)
    {
        if (deger is not string sifreli || sifreli.Length == 0)
        {
            return string.Empty;
        }
        try
        {
            return _tcKoruyucu.Coz(sifreli).Deger;
        }
        catch (HastaHatasi)
        {
            return string.Empty;
        }
    }

    private static string Metin(object deger) => deger switch
    {
        DBNull => string.Empty,
        DateTime zaman => zaman.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
        DateOnly gun => gun.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        bool mantik => mantik ? "evet" : "hayır",
        IFormattable bicimli => bicimli.ToString(null, CultureInfo.InvariantCulture),
        _ => deger.ToString() ?? string.Empty
    };

    private static string Kacis(string metin)
    {
        if (metin.AsSpan().IndexOfAny(";\"\r\n") < 0)
        {
            return metin;
        }
        return "\"" + metin.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
    }

    private static void OkuBeni(ZipArchive zip, int tabloSayisi, int satirSayisi)
    {
        var girdi = zip.CreateEntry("OKUBENI.txt", CompressionLevel.Optimal);
        using var yazici = new StreamWriter(girdi.Open(), new UTF8Encoding(true));
        yazici.WriteLine("Liganta veri dışa aktarımı");
        yazici.WriteLine($"{tabloSayisi} tablo, {satirSayisi} satır. Her tablo bir CSV dosyasıdır (klasör adı şema adıdır).");
        yazici.WriteLine("Ayraç noktalı virgüldür, kodlama UTF-8'dir; Excel'de Veri > Metinden sütunlara ile açılır.");
        yazici.WriteLine("Parola özetleri ve şifreleme anahtarına bağlı alanlar dosyaya konmaz. Hasta TC numarası açık yazılır; dosyayı güvenli saklayın.");
    }
}
