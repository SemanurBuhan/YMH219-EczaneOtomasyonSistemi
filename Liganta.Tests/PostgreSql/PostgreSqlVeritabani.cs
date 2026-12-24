using Liganta.Core.Kimlik;
using Liganta.Data;
using Liganta.Data.Demo;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace Liganta.Tests.PostgreSql;

public class PostgreSqlVeritabani : IAsyncLifetime
{
    public const string TestVeritabaniOnEki = "liganta_test";
    public const string OrtamDegiskeni = "LIGANTA_TEST_BAGLANTI";
    private const string ArayuzUserSecretsId = "116ccdee-dcf6-4389-88d5-e7fd8b589be8";

    public PostgreSqlVeritabani()
        : this(string.Empty)
    {
    }

    protected PostgreSqlVeritabani(string adEki)
    {
        VeritabaniAdi = $"{TestVeritabaniOnEki}_{Environment.ProcessId}{adEki}";
        var temel = TemelBaglantiCumlesi();
        var test = new NpgsqlConnectionStringBuilder(temel) { Database = VeritabaniAdi, IncludeErrorDetail = false };
        if (!test.Database.StartsWith(TestVeritabaniOnEki, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Testler yalnızca liganta_test ile başlayan veritabanında çalışır.");
        }
        BaglantiCumlesi = test.ConnectionString;
        YonetimBaglantiCumlesi = new NpgsqlConnectionStringBuilder(temel) { Database = "postgres", Pooling = false }.ConnectionString;
    }

    public string VeritabaniAdi { get; }

    public string BaglantiCumlesi { get; }

    public string YonetimBaglantiCumlesi { get; }

    public async Task InitializeAsync()
    {
        await VeritabaniniSilAsync();
        await KomutCalistirAsync(YonetimBaglantiCumlesi, $"CREATE DATABASE {VeritabaniAdi}");
        await using var baglam = YeniBaglam();
        await baglam.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        await using (var baglanti = new NpgsqlConnection(BaglantiCumlesi))
        {
            NpgsqlConnection.ClearPool(baglanti);
        }
        await VeritabaniniSilAsync();
    }

    public DbContextOptions<LigantaDbContext> Secenekler(string? baglantiCumlesi = null) =>
        new DbContextOptionsBuilder<LigantaDbContext>().UseNpgsql(baglantiCumlesi ?? BaglantiCumlesi).Options;

    public LigantaDbContext YeniBaglam(string? baglantiCumlesi = null) => new(Secenekler(baglantiCumlesi));

    public async Task TemizleAsync()
    {
        await using (var baglam = YeniBaglam())
        {
            await baglam.Database.MigrateAsync();
        }
        await using var baglanti = new NpgsqlConnection(BaglantiCumlesi);
        await baglanti.OpenAsync();
        var tablolar = new List<string>();
        await using (var komut = new NpgsqlCommand(
            "SELECT format('%I.%I', table_schema, table_name) FROM information_schema.tables " +
            "WHERE table_type = 'BASE TABLE' AND table_schema NOT IN ('pg_catalog', 'information_schema') " +
            "AND table_name <> '__EFMigrationsHistory'", baglanti))
        await using (var okuyucu = await komut.ExecuteReaderAsync())
        {
            while (await okuyucu.ReadAsync())
            {
                tablolar.Add(okuyucu.GetString(0));
            }
        }
        if (tablolar.Count > 0)
        {
            var silmeler = string.Join("; ", tablolar.Select(t => $"DELETE FROM {t}"));
            await using var bosalt = new NpgsqlCommand($"BEGIN; SET LOCAL session_replication_role = replica; {silmeler}; COMMIT", baglanti);
            await bosalt.ExecuteNonQueryAsync();
        }
    }

    public async Task DemoYukleAsync(DateTime? simdi = null, DemoVeriBoyutu boyut = DemoVeriBoyutu.Kucuk)
    {
        await using var baglam = YeniBaglam();
        await DemoYukleyici(boyut).YukleAsync(baglam, simdi ?? DateTime.UtcNow);
    }

    public static DemoVeriYukleyici DemoYukleyici(DemoVeriBoyutu boyut = DemoVeriBoyutu.Kucuk) =>
        new(new Pbkdf2ParolaOzetleyici(Pbkdf2ParolaOzetleyici.EnAzTekrar), boyut);

    public async Task<T?> TekDegerAsync<T>(string sql)
    {
        await using var baglanti = new NpgsqlConnection(BaglantiCumlesi);
        await baglanti.OpenAsync();
        await using var komut = new NpgsqlCommand(sql, baglanti);
        var sonuc = await komut.ExecuteScalarAsync();
        return sonuc is null or DBNull ? default : (T)sonuc;
    }

    public async Task<List<string>> SatirlarAsync(string sql)
    {
        await using var baglanti = new NpgsqlConnection(BaglantiCumlesi);
        await baglanti.OpenAsync();
        await using var komut = new NpgsqlCommand(sql, baglanti);
        await using var okuyucu = await komut.ExecuteReaderAsync();
        var satirlar = new List<string>();
        while (await okuyucu.ReadAsync())
        {
            var alanlar = new string[okuyucu.FieldCount];
            for (var i = 0; i < okuyucu.FieldCount; i++)
            {
                alanlar[i] = okuyucu.IsDBNull(i) ? "" : Convert.ToString(okuyucu.GetValue(i), System.Globalization.CultureInfo.InvariantCulture) ?? "";
            }
            satirlar.Add(string.Join("|", alanlar));
        }
        return satirlar;
    }

    public Task KomutAsync(string sql) => KomutCalistirAsync(BaglantiCumlesi, sql);

    public Task KomutAsync(string sql, TimeSpan zamanAsimi) => KomutCalistirAsync(BaglantiCumlesi, sql, zamanAsimi);

    private async Task VeritabaniniSilAsync() =>
        await KomutCalistirAsync(YonetimBaglantiCumlesi, $"DROP DATABASE IF EXISTS {VeritabaniAdi} WITH (FORCE)");

    private static async Task KomutCalistirAsync(string baglantiCumlesi, string sql, TimeSpan? zamanAsimi = null)
    {
        await using var baglanti = new NpgsqlConnection(baglantiCumlesi);
        await baglanti.OpenAsync();
        await using var komut = new NpgsqlCommand(sql, baglanti);
        if (zamanAsimi is { } sure)
        {
            komut.CommandTimeout = (int)Math.Ceiling(sure.TotalSeconds);
        }
        await komut.ExecuteNonQueryAsync();
    }

    private static string TemelBaglantiCumlesi()
    {
        var ortam = Environment.GetEnvironmentVariable(OrtamDegiskeni);
        if (!string.IsNullOrWhiteSpace(ortam))
        {
            return ortam;
        }
        var yapilandirma = new ConfigurationBuilder()
            .AddUserSecrets(ArayuzUserSecretsId)
            .AddEnvironmentVariables()
            .Build();
        var deger = yapilandirma.GetConnectionString(LigantaDbContext.BaglantiAdi);
        if (string.IsNullOrWhiteSpace(deger))
        {
            throw new InvalidOperationException(
                $"PostgreSQL testleri için bağlantı bulunamadı. {OrtamDegiskeni} ortam değişkenini tanımlayın ya da Liganta.UI klasöründe dotnet user-secrets set \"ConnectionStrings:Liganta\" \"<bağlantı cümlesi>\" komutunu çalıştırın. Testler veritabanı adını liganta_test yapar; demo veritabanına dokunmaz.");
        }
        return deger;
    }
}
