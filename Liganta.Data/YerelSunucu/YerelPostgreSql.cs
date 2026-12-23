using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using Npgsql;

namespace Liganta.Data.YerelSunucu;

public sealed class YerelPostgreSql
{
    public const string IlerlemeKurulum = "Veritabanı ilk kez hazırlanıyor";

    public const string IlerlemeBaslatma = "Veritabanı başlatılıyor";

    private const int BaslatmaSaniyesi = 60;

    private const int DurdurmaSaniyesi = 30;

    private static readonly TimeSpan YanitBeklemesi = TimeSpan.FromSeconds(30);

    private const int BaslatmaDenemesi = 4;

    private const long GunlukSiniri = 5 * 1024 * 1024;

    private readonly YerelSunucuAyarlari _ayarlar;

    public YerelPostgreSql(YerelSunucuAyarlari ayarlar)
    {
        ArgumentNullException.ThrowIfNull(ayarlar);
        _ayarlar = ayarlar;
    }

    public async Task<string> BaslatAsync(string parola, IProgress<string>? ilerleme = null, CancellationToken iptal = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(parola);
        if (!_ayarlar.ProgramVarMi)
        {
            throw new YerelSunucuHatasi("Programla gelen veritabanı dosyaları eksik.");
        }
        if (Path.GetDirectoryName(_ayarlar.GunlukDosyasi) is { Length: > 0 } gunlukKlasoru)
        {
            Directory.CreateDirectory(gunlukKlasoru);
        }
        if (!File.Exists(SurumDosyasi))
        {
            ilerleme?.Report(IlerlemeKurulum);
            await KurAsync(parola, iptal);
        }
        SurumuDenetle();
        ilerleme?.Report(IlerlemeBaslatma);
        var port = await YanitVerenPortAsync(parola, iptal) ?? await SunucuyuBaslatAsync(iptal);
        await VeritabaniniOlusturAsync(port, parola, iptal);
        return BaglantiCumlesi(port, parola, YerelSunucuAyarlari.VeritabaniAdi);
    }

    public async Task DurdurAsync(CancellationToken iptal = default)
    {
        if (CalisanPort() is null)
        {
            KalintilariTemizle();
            return;
        }
        NpgsqlConnection.ClearAllPools();
        var kod = await CalistirAsync("pg_ctl", ["stop", "-D", _ayarlar.VeriKlasoru, "-m", "fast", "-w", "-t", Metin(DurdurmaSaniyesi)], iptal);
        if (kod != 0)
        {
            throw new YerelSunucuHatasi($"Veritabanı düzgün kapatılamadı (kod {kod}).");
        }
        KalintilariTemizle();
    }

    public static string BaglantiCumlesi(int port, string parola, string veritabani) => new NpgsqlConnectionStringBuilder
    {
        Host = "127.0.0.1",
        Port = port,
        Username = YerelSunucuAyarlari.KullaniciAdi,
        Password = parola,
        Database = veritabani,
        SslMode = SslMode.Disable,
        Timeout = 15
    }.ConnectionString;

    private string SurumDosyasi => Path.Combine(_ayarlar.VeriKlasoru, "PG_VERSION");

    private string KilitDosyasi => Path.Combine(_ayarlar.VeriKlasoru, SunucuKilidi.DosyaAdi);

    private void SurumuDenetle()
    {
        var surum = File.ReadAllText(SurumDosyasi).Trim();
        if (surum != YerelSunucuAyarlari.AnaSurum)
        {
            throw new YerelSunucuHatasi($"Kayıtlar PostgreSQL {surum} ile oluşturulmuş, program {YerelSunucuAyarlari.AnaSurum} kullanıyor.");
        }
    }

    private async Task KurAsync(string parola, CancellationToken iptal)
    {
        if (Directory.Exists(_ayarlar.VeriKlasoru) && Directory.EnumerateFileSystemEntries(_ayarlar.VeriKlasoru).Any())
        {
            throw new YerelSunucuHatasi($"Veri klasörü dolu ama içinde veritabanı yok: {_ayarlar.VeriKlasoru}");
        }
        if (Directory.Exists(_ayarlar.KurulumKlasoru))
        {
            Directory.Delete(_ayarlar.KurulumKlasoru, true);
        }
        if (Path.GetDirectoryName(_ayarlar.VeriKlasoru) is { Length: > 0 } ust)
        {
            Directory.CreateDirectory(ust);
        }
        var parolaDosyasi = _ayarlar.KurulumKlasoru + ".parola";
        try
        {
            await File.WriteAllTextAsync(parolaDosyasi, parola, new UTF8Encoding(false), iptal);
            var kod = await CalistirAsync("initdb",
            [
                "-D", _ayarlar.KurulumKlasoru, "-U", YerelSunucuAyarlari.KullaniciAdi, "-E", "UTF8",
                "--locale=C", "--locale-provider=icu", "--icu-locale=en-US", "--auth=scram-sha-256", "--pwfile=" + parolaDosyasi
            ], iptal);
            if (kod != 0)
            {
                throw new YerelSunucuHatasi($"Veritabanı klasörü oluşturulamadı (kod {kod}).");
            }
        }
        finally
        {
            File.Delete(parolaDosyasi);
        }
        await File.AppendAllTextAsync(Path.Combine(_ayarlar.KurulumKlasoru, "postgresql.conf"),
            "\nlisten_addresses = '127.0.0.1'\nmax_connections = 50\ntimezone = 'UTC'\nlog_timezone = 'UTC'\nlog_line_prefix = '%m [%p] '\n", iptal);
        if (Directory.Exists(_ayarlar.VeriKlasoru))
        {
            Directory.Delete(_ayarlar.VeriKlasoru);
        }
        Directory.Move(_ayarlar.KurulumKlasoru, _ayarlar.VeriKlasoru);
    }

    private int? CalisanPort()
    {
        if (!File.Exists(KilitDosyasi))
        {
            return null;
        }
        return SunucuKilidi.Oku(KilidiOku()) is { } kilit && SurecBulucu.ProgramMi(kilit.IslemNo, _ayarlar.Program("postgres")) ? kilit.Port : null;
    }

    private async Task<int?> YanitVerenPortAsync(string parola, CancellationToken iptal)
    {
        var baslangic = Stopwatch.GetTimestamp();
        while (CalisanPort() is { } port)
        {
            try
            {
                await using var baglanti = new NpgsqlConnection(YonetimBaglantisi(port, parola));
                await baglanti.OpenAsync(iptal);
                return port;
            }
            catch (PostgresException hata) when (hata.SqlState != PostgresErrorCodes.CannotConnectNow)
            {
                return port;
            }
            catch (NpgsqlException) when (Stopwatch.GetElapsedTime(baslangic) < YanitBeklemesi)
            {
                await Task.Delay(200, iptal);
            }
            catch (NpgsqlException)
            {
                return null;
            }
        }
        return null;
    }

    private static string YonetimBaglantisi(int port, string parola) =>
        new NpgsqlConnectionStringBuilder(BaglantiCumlesi(port, parola, "postgres")) { Pooling = false, Timeout = 3 }.ConnectionString;

    private string[] KilidiOku()
    {
        using var akis = new FileStream(KilitDosyasi, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var okuyucu = new StreamReader(akis);
        return okuyucu.ReadToEnd().Split('\n');
    }

    private void KalintilariTemizle() => SurecBulucu.Sonlandir(_ayarlar.Program("postgres"));

    private async Task<int> SunucuyuBaslatAsync(CancellationToken iptal)
    {
        KalintilariTemizle();
        File.Delete(KilitDosyasi);
        if (new FileInfo(_ayarlar.GunlukDosyasi) is { Exists: true, Length: > GunlukSiniri })
        {
            File.Delete(_ayarlar.GunlukDosyasi);
        }
        var kod = 0;
        for (var deneme = 1; deneme <= BaslatmaDenemesi; deneme++)
        {
            var port = PortSecici.Sec(YerelSunucuAyarlari.IlkPort, YerelSunucuAyarlari.DenenecekPortSayisi);
            kod = await CalistirAsync("pg_ctl",
                ["start", "-D", _ayarlar.VeriKlasoru, "-l", _ayarlar.GunlukDosyasi, "-o", "-p " + Metin(port), "-w", "-t", Metin(BaslatmaSaniyesi)], iptal);
            if (kod == 0)
            {
                return port;
            }
            if (deneme < BaslatmaDenemesi)
            {
                await Task.Delay(TimeSpan.FromSeconds(deneme), iptal);
            }
        }
        throw new YerelSunucuHatasi($"Veritabanı başlatılamadı (kod {kod}).");
    }

    private static async Task VeritabaniniOlusturAsync(int port, string parola, CancellationToken iptal)
    {
        try
        {
            await using var baglanti = new NpgsqlConnection(YonetimBaglantisi(port, parola));
            await baglanti.OpenAsync(iptal);
            await using var ara = new NpgsqlCommand("SELECT count(*) FROM pg_database WHERE datname = $1", baglanti);
            ara.Parameters.AddWithValue(YerelSunucuAyarlari.VeritabaniAdi);
            if ((long)(await ara.ExecuteScalarAsync(iptal))! > 0)
            {
                return;
            }
            await using var olustur = new NpgsqlCommand($"CREATE DATABASE {YerelSunucuAyarlari.VeritabaniAdi}", baglanti);
            await olustur.ExecuteNonQueryAsync(iptal);
        }
        catch (PostgresException hata) when (hata.SqlState is PostgresErrorCodes.InvalidPassword or PostgresErrorCodes.InvalidAuthorizationSpecification)
        {
            throw new YerelSunucuHatasi("Kayıtlı veritabanı parolası bu bilgisayardaki verilerle eşleşmiyor.", hata);
        }
    }

    private async Task<int> CalistirAsync(string program, IReadOnlyList<string> argumanlar, CancellationToken iptal)
    {
        var bilgi = new ProcessStartInfo(_ayarlar.Program(program))
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = Path.Combine(_ayarlar.ProgramKlasoru, "bin")
        };
        foreach (var arguman in argumanlar)
        {
            bilgi.ArgumentList.Add(arguman);
        }
        foreach (var ad in bilgi.Environment.Keys.Where(a => a.StartsWith("PG", StringComparison.OrdinalIgnoreCase)).ToList())
        {
            bilgi.Environment.Remove(ad);
        }
        bilgi.Environment["LC_MESSAGES"] = "C";
        try
        {
            using var islem = Process.Start(bilgi) ?? throw new YerelSunucuHatasi($"{program} çalıştırılamadı.");
            await islem.WaitForExitAsync(iptal);
            return islem.ExitCode;
        }
        catch (Win32Exception hata)
        {
            throw new YerelSunucuHatasi($"{program} çalıştırılamadı.", hata);
        }
    }

    private static string Metin(int sayi) => sayi.ToString(CultureInfo.InvariantCulture);
}
