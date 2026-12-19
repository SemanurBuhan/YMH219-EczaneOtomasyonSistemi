using Liganta.Core.Denetim;
using Liganta.Core.Eczane;
using Liganta.Core.Kimlik;
using Liganta.Core.Stok;
using Liganta.Core.Urunler;
using Liganta.Data.Eslemeler;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Data;

public class LigantaDbContext : DbContext
{
    public const string BaglantiAdi = "Liganta";

    public LigantaDbContext(DbContextOptions<LigantaDbContext> secenekler)
        : base(secenekler)
    {
    }

    public DbSet<Urun> Urunler => Set<Urun>();

    public DbSet<StokPartisi> StokPartileri => Set<StokPartisi>();

    public DbSet<KarekodKutu> KarekodKutulari => Set<KarekodKutu>();

    public DbSet<StokHareketi> StokHareketleri => Set<StokHareketi>();

    public DbSet<Kullanici> Kullanicilar => Set<Kullanici>();

    public DbSet<DenetimKaydi> DenetimKayitlari => Set<DenetimKaydi>();

    public DbSet<EczaneBilgisi> EczaneBilgileri => Set<EczaneBilgisi>();

    public static string TurkceKatla(string metin) => throw new NotSupportedException("TurkceKatla yalnızca veritabanı sorgusunda kullanılır.");

    protected override void OnConfiguring(DbContextOptionsBuilder secenekler)
    {
        secenekler.UseSnakeCaseNamingConvention();
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.ApplyConfigurationsFromAssembly(typeof(LigantaDbContext).Assembly);
        YabanciAnahtarlariKisitla(model);
        model.HasDbFunction(typeof(LigantaDbContext).GetMethod(nameof(TurkceKatla))!).HasName("turkce_katla").HasSchema("katalog");
        if (Database.IsNpgsql())
        {
            model.Entity<Kullanici>().ToTable(tablo => tablo.HasCheckConstraint(KullaniciEslemesi.KullaniciAdiKuraliAdi, KullaniciEslemesi.KullaniciAdiKurali));
            model.Entity<Kullanici>().Property(k => k.Surum).IsRowVersion();
            model.Entity<Urun>().Property(u => u.Surum).IsRowVersion();
            model.Entity<StokPartisi>().Property(p => p.Surum).IsRowVersion();
        }
        else
        {
            model.Entity<Kullanici>().Ignore(k => k.Surum);
            model.Entity<Urun>().Ignore(u => u.Surum);
            model.Entity<StokPartisi>().Ignore(p => p.Surum);
        }
    }

    private static void YabanciAnahtarlariKisitla(ModelBuilder model)
    {
        var anahtarlar = model.Model.GetEntityTypes()
            .SelectMany(varlik => varlik.GetForeignKeys())
            .Where(anahtar => !anahtar.IsOwnership);

        foreach (var anahtar in anahtarlar)
        {
            anahtar.DeleteBehavior = DeleteBehavior.Restrict;
        }
    }
}
