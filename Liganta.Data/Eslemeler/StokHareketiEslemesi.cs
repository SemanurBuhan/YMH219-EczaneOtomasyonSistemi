using Liganta.Core.Stok;
using Liganta.Core.Urunler;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Liganta.Data.Eslemeler;

internal sealed class StokHareketiEslemesi : IEntityTypeConfiguration<StokHareketi>
{
    public void Configure(EntityTypeBuilder<StokHareketi> hareket)
    {
        hareket.ToTable("hareketler", EslemeSabitleri.StokSemasi);

        hareket.HasKey(h => h.Id);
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

        hareket.Ignore(h => h.GirisMi);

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
