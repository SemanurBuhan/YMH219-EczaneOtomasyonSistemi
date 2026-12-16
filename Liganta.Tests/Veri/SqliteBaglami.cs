using Liganta.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Tests.Veri;

public sealed class SqliteBaglami : IDisposable
{
    private readonly SqliteConnection _baglanti;

    public SqliteBaglami()
    {
        _baglanti = new SqliteConnection("DataSource=:memory:");
        _baglanti.Open();
        using var baglam = YeniBaglam();
        baglam.Database.EnsureCreated();
    }

    public LigantaDbContext YeniBaglam()
    {
        var secenekler = new DbContextOptionsBuilder<LigantaDbContext>()
            .UseSqlite(_baglanti)
            .Options;
        return new LigantaDbContext(secenekler);
    }

    public void Dispose() => _baglanti.Dispose();
}
