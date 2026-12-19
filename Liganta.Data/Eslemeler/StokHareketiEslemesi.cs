using Liganta.Core.Stok;
using Liganta.Core.Urunler;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Liganta.Data.Eslemeler;

internal sealed class StokHareketiEslemesi : IEntityTypeConfiguration<StokHareketi>
{
    public const string IsaretliMiktarOzelligi = "IsaretliMiktarKolonu";

    public const string IsaretliMiktarKolonu = "isaretli_miktar";

    public static string IsaretliMiktarSql()
    {
        var girisTurleri = Enum.GetValues<StokHareketTuru>()
            .Where(t => t.GirisMi())
            .Select(t => $"'{t}'");
        return $"CASE WHEN tur IN ({string.Join(", ", girisTurleri)}) THEN miktar ELSE -miktar END";
    }

    public void Configure(EntityTypeBuilder<StokHareketi> hareket)
    {
        hareket.ToTable("hareketler", EslemeSabitleri.StokSemasi, tablo =>
            tablo.HasCheckConstraint("ck_hareketler_miktar_pozitif", "miktar > 0"));

        hareket.HasKey(h => h.Id).HasName("pk_hareketler");
        hareket.Property(h => h.Id).ValueGeneratedNever();

        hareket.Property(h => h.UrunId).IsRequired();
        hareket.Property(h => h.StokPartisiId);

        hareket.Property(h => h.Tur)
            .HasConversion<string>()
            .HasMaxLength(EslemeSabitleri.EnumUzunlugu)
            .IsRequired();

        hareket.Property(h => h.Miktar).IsRequired();
        hareket.Property(h => h.Tarih).IsRequired();

        hareket.Property(h => h.Aciklama)
            .HasMaxLength(StokHareketi.AciklamaEnFazlaUzunluk);

        hareket.Property<int>(IsaretliMiktarOzelligi)
            .HasColumnName(IsaretliMiktarKolonu)
            .HasComputedColumnSql(IsaretliMiktarSql(), stored: true);

        hareket.Ignore(h => h.GirisMi);
        hareket.Ignore(h => h.Yon);
        hareket.Ignore(h => h.IsaretliMiktar);

        hareket.HasOne<Urun>()
            .WithMany()
            .HasForeignKey(h => h.UrunId)
            .OnDelete(DeleteBehavior.Restrict);

        hareket.HasOne<StokPartisi>()
            .WithMany()
            .HasForeignKey(h => h.StokPartisiId)
            .OnDelete(DeleteBehavior.Restrict);

        hareket.HasIndex(h => new { h.UrunId, h.Tarih });
    }
}
