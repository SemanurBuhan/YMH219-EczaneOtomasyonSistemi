using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace Liganta.Data;

public sealed class LigantaDbContextTasarimFabrikasi : IDesignTimeDbContextFactory<LigantaDbContext>
{
    public const string ArayuzUserSecretsId = "116ccdee-dcf6-4389-88d5-e7fd8b589be8";

    public LigantaDbContext CreateDbContext(string[] args)
    {
        var yapilandirma = new ConfigurationBuilder()
            .AddUserSecrets(ArayuzUserSecretsId)
            .AddEnvironmentVariables()
            .Build();

        var baglantiCumlesi = yapilandirma.GetConnectionString(LigantaDbContext.BaglantiAdi);
        if (string.IsNullOrWhiteSpace(baglantiCumlesi))
        {
            throw new InvalidOperationException(
                $"Veritabanı bağlantı cümlesi bulunamadı. Liganta.UI klasöründe 'dotnet user-secrets set \"ConnectionStrings:{LigantaDbContext.BaglantiAdi}\" \"<bağlantı cümlesi>\"' komutuyla ekleyin ya da ConnectionStrings__{LigantaDbContext.BaglantiAdi} ortam değişkenini tanımlayın.");
        }

        var secenekler = new DbContextOptionsBuilder<LigantaDbContext>()
            .UseNpgsql(baglantiCumlesi)
            .Options;

        return new LigantaDbContext(secenekler);
    }
}
