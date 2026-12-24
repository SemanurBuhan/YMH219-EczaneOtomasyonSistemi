using Liganta.Core.Cariler;
using Liganta.Core.Denetim;
using Liganta.Core.Eczane;
using Liganta.Core.GidenKutusu;
using Liganta.Core.Hastalar;
using Liganta.Core.Its;
using Liganta.Core.Kasalar;
using Liganta.Core.Kimlik;
using Liganta.Core.Receteler;
using Liganta.Core.Satislar;
using Liganta.Core.Sms;
using Liganta.Core.Stok;
using Liganta.Core.Sut;
using Liganta.Core.Sut.Takip;
using Liganta.Core.Urunler;
using Liganta.Data.Eslemeler;
using Liganta.Data.Isler;
using Liganta.Data.Its;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Liganta.Data;

public class LigantaDbContext : DbContext
{
    public const string BaglantiAdi = "Liganta";

    public const string SurumOzelligi = "Surum";

    public LigantaDbContext(DbContextOptions<LigantaDbContext> secenekler)
        : base(secenekler)
    {
        ChangeTracker.DeleteOrphansTiming = CascadeTiming.OnSaveChanges;
    }

    private readonly List<(Guid IslemId, DenetimKaydi Kayit)> _bekleyenDenetimler = [];

    public DbSet<Urun> Urunler => Set<Urun>();

    public DbSet<StokPartisi> StokPartileri => Set<StokPartisi>();

    public DbSet<KarekodKutu> KarekodKutulari => Set<KarekodKutu>();

    public DbSet<StokHareketi> StokHareketleri => Set<StokHareketi>();

    public DbSet<Kullanici> Kullanicilar => Set<Kullanici>();

    public DbSet<DenetimKaydi> DenetimKayitlari => Set<DenetimKaydi>();

    public DbSet<EczaneBilgisi> EczaneBilgileri => Set<EczaneBilgisi>();

    public DbSet<Satis> Satislar => Set<Satis>();

    public DbSet<SatisKalemi> SatisKalemleri => Set<SatisKalemi>();

    public DbSet<Odeme> Odemeler => Set<Odeme>();

    public DbSet<KasaOturumu> KasaOturumlari => Set<KasaOturumu>();

    public DbSet<KasaHareketi> KasaHareketleri => Set<KasaHareketi>();

    public DbSet<Hasta> Hastalar => Set<Hasta>();

    public DbSet<CariHesap> CariHesaplar => Set<CariHesap>();

    public DbSet<CariHareket> CariHareketler => Set<CariHareket>();

    public DbSet<KronikIlac> KronikIlaclar => Set<KronikIlac>();

    public DbSet<SmsMesaji> SmsMesajlari => Set<SmsMesaji>();

    public DbSet<SutKurali> SutKurallari => Set<SutKurali>();

    public DbSet<KesintiKaydi> KesintiKayitlari => Set<KesintiKaydi>();

    public DbSet<SutDuyurusu> SutDuyurulari => Set<SutDuyurusu>();

    public DbSet<Recete> Receteler => Set<Recete>();

    public DbSet<ReceteKalemi> ReceteKalemleri => Set<ReceteKalemi>();

    public DbSet<EslenenKutu> EslenenKutular => Set<EslenenKutu>();

    public DbSet<Rapor> Raporlar => Set<Rapor>();

    public DbSet<GidenMesaj> GidenMesajlar => Set<GidenMesaj>();

    public DbSet<ItsBildirimi> ItsBildirimleri => Set<ItsBildirimi>();

    public DbSet<ItsKarsilastirmaKaydi> ItsKarsilastirmalari => Set<ItsKarsilastirmaKaydi>();

    public DbSet<Deaktivasyon> Deaktivasyonlar => Set<Deaktivasyon>();

    public DbSet<BozukKarekod> BozukKarekodlar => Set<BozukKarekod>();

    public DbSet<ItsSimulatorKutusu> ItsSimulatorKutulari => Set<ItsSimulatorKutusu>();

    public static string TurkceKatla(string metin) => throw new NotSupportedException("TurkceKatla yalnızca veritabanı sorgusunda kullanılır.");

    protected override void OnConfiguring(DbContextOptionsBuilder secenekler)
    {
        secenekler.UseSnakeCaseNamingConvention();
        secenekler.AddInterceptors(DenetimZinciriYazici.Ornek);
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
            model.Entity<Satis>().Property<uint>(SurumOzelligi).IsRowVersion();
            model.Entity<KasaOturumu>().Property<uint>(SurumOzelligi).IsRowVersion();
            model.Entity<Hasta>().ToTable(tablo =>
            {
                tablo.HasCheckConstraint(HastaEslemesi.TcBicimiAdi, HastaEslemesi.TcBicimi);
                tablo.HasCheckConstraint(HastaEslemesi.TelefonBicimiAdi, HastaEslemesi.TelefonBicimi);
            });
            model.Entity<Hasta>().Property<uint>(SurumOzelligi).IsRowVersion();
            model.Entity<CariHesap>().Property<uint>(SurumOzelligi).IsRowVersion();
            model.Entity<Recete>().Property<uint>(SurumOzelligi).IsRowVersion();
            model.Entity<GidenMesaj>().Property<uint>(SurumOzelligi).IsRowVersion();
            model.Entity<SutDuyurusu>().Property<uint>(SurumOzelligi).IsRowVersion();
        }
        else
        {
            model.Entity<Kullanici>().Ignore(k => k.Surum);
            model.Entity<Urun>().Ignore(u => u.Surum);
            model.Entity<StokPartisi>().Ignore(p => p.Surum);
            model.Entity<CariHareket>().ToTable("cari_hareketleri");
        }
    }

    public override int SaveChanges(bool tumunuKabulEt)
    {
        if (ChangeTracker.Entries<DenetimKaydi>().Any(e => e.State == EntityState.Added))
        {
            throw new InvalidOperationException("Denetim kaydı SaveChangesAsync ile kaydedilmelidir.");
        }
        SepettenCikarilanlariAyikla();
        HareketAlanKasalariSurumle();
        return base.SaveChanges(tumunuKabulEt);
    }

    public override async Task<int> SaveChangesAsync(bool tumunuKabulEt, CancellationToken iptal = default)
    {
        SepettenCikarilanlariAyikla();
        HareketAlanKasalariSurumle();
        var denetimler = ChangeTracker.Entries<DenetimKaydi>().Where(e => e.State == EntityState.Added).Select(e => e.Entity).ToList();
        if (denetimler.Count == 0)
        {
            return await base.SaveChangesAsync(tumunuKabulEt, iptal);
        }
        if (Database.CurrentTransaction is { } acikIslem)
        {
            return await DenetimiSirayaAlarakKaydetAsync(denetimler, acikIslem.TransactionId, tumunuKabulEt, iptal);
        }
        await using var islem = await Database.BeginTransactionAsync(iptal);
        var sayi = await DenetimiSirayaAlarakKaydetAsync(denetimler, islem.TransactionId, tumunuKabulEt, iptal);
        await islem.CommitAsync(iptal);
        return sayi;
    }

    internal IReadOnlyList<DenetimKaydi> BekleyenDenetimleriAl(Guid islemId)
    {
        var bekleyenler = _bekleyenDenetimler.Where(b => b.IslemId == islemId).Select(b => b.Kayit).ToList();
        _bekleyenDenetimler.Clear();
        return bekleyenler;
    }

    private async Task<int> DenetimiSirayaAlarakKaydetAsync(List<DenetimKaydi> denetimler, Guid islemId, bool tumunuKabulEt, CancellationToken iptal)
    {
        foreach (var kayit in denetimler)
        {
            Entry(kayit).State = EntityState.Detached;
        }
        try
        {
            var sayi = await base.SaveChangesAsync(tumunuKabulEt, iptal);
            _bekleyenDenetimler.AddRange(denetimler.Select(k => (islemId, k)));
            return sayi + denetimler.Count;
        }
        catch
        {
            foreach (var kayit in denetimler)
            {
                Entry(kayit).State = EntityState.Added;
            }
            throw;
        }
    }

    private void SepettenCikarilanlariAyikla()
    {
        var satislar = ChangeTracker.Entries<Satis>()
            .Where(e => e.State != EntityState.Deleted)
            .Select(e => e.Entity)
            .ToList();
        CikarilanlariAyikla(satislar.Select(s => (s.Id, s.Kalemler)).ToList(), nameof(SatisKalemi.SatisId));
        CikarilanlariAyikla(satislar.Select(s => (s.Id, s.Odemeler)).ToList(), nameof(Odeme.SatisId));
        var kalemler = ChangeTracker.Entries<ReceteKalemi>()
            .Where(e => e.State != EntityState.Deleted)
            .Select(e => (e.Entity.Id, e.Entity.Kutular))
            .ToList();
        CikarilanlariAyikla(kalemler, nameof(EslenenKutu.ReceteKalemiId));
    }

    private void HareketAlanKasalariSurumle()
    {
        var hareketAlanlar = ChangeTracker.Entries<KasaHareketi>()
            .Where(e => e.State == EntityState.Added)
            .Select(e => e.Entity.KasaOturumuId)
            .ToHashSet();
        if (hareketAlanlar.Count == 0)
        {
            return;
        }
        foreach (var oturum in ChangeTracker.Entries<KasaOturumu>())
        {
            if (oturum.State == EntityState.Unchanged && hareketAlanlar.Contains(oturum.Entity.Id))
            {
                oturum.Property(o => o.AcilisZamani).IsModified = true;
            }
        }
    }

    private void CikarilanlariAyikla<T>(IReadOnlyList<(Guid SahipId, IReadOnlyList<T> Mevcutlar)> sahipler, string sahipIdOzelligi)
        where T : class
    {
        if (sahipler.Count == 0)
        {
            return;
        }
        var kalanlar = sahipler.ToDictionary(s => s.SahipId, s => s.Mevcutlar.ToHashSet(ReferenceEqualityComparer.Instance));
        var cikarilanlar = ChangeTracker.Entries<T>()
            .Where(e => e.State != EntityState.Deleted
                && kalanlar.TryGetValue(e.Property<Guid>(sahipIdOzelligi).OriginalValue, out var mevcut)
                && !mevcut.Contains(e.Entity))
            .ToList();
        foreach (var giris in cikarilanlar)
        {
            giris.State = giris.State == EntityState.Added ? EntityState.Detached : EntityState.Deleted;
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
