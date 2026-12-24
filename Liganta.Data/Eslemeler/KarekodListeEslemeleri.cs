using Liganta.Core.Its;
using Liganta.Core.Kimlik;
using Liganta.Core.Stok;
using Liganta.Core.Urunler;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Liganta.Data.Eslemeler;

internal sealed class DeaktivasyonEslemesi : IEntityTypeConfiguration<Deaktivasyon>
{
    public void Configure(EntityTypeBuilder<Deaktivasyon> kayit)
    {
        kayit.ToTable("deaktivasyonlar", EslemeSabitleri.ItsSemasi);
        kayit.HasKey(d => d.Id);
        kayit.Property(d => d.Id).ValueGeneratedNever();
        kayit.Property(d => d.Neden).HasConversion<string>().HasMaxLength(EslemeSabitleri.EnumUzunlugu).IsRequired();
        kayit.Property(d => d.Aciklama).HasMaxLength(Deaktivasyon.AciklamaEnFazlaUzunluk);
        kayit.HasOne<KarekodKutu>().WithMany().HasForeignKey(d => d.KarekodKutuId).OnDelete(DeleteBehavior.Restrict);
        kayit.HasOne<Kullanici>().WithMany().HasForeignKey(d => d.KullaniciId).OnDelete(DeleteBehavior.Restrict);
        kayit.HasIndex(d => d.KarekodKutuId).IsUnique();
        kayit.HasIndex(d => d.KullaniciId);
    }
}

internal sealed class BozukKarekodEslemesi : IEntityTypeConfiguration<BozukKarekod>
{
    public void Configure(EntityTypeBuilder<BozukKarekod> kayit)
    {
        kayit.ToTable("bozuk_karekodlar", EslemeSabitleri.ItsSemasi);
        kayit.HasKey(b => b.Id);
        kayit.Property(b => b.Id).ValueGeneratedNever();
        kayit.Property(b => b.Sorun).HasConversion<string>().HasMaxLength(EslemeSabitleri.EnumUzunlugu).IsRequired();
        kayit.Property(b => b.Durum).HasConversion<string>().HasMaxLength(EslemeSabitleri.EnumUzunlugu).IsRequired();
        kayit.Property(b => b.DepoAdi).HasMaxLength(BozukKarekod.DepoEnFazlaUzunluk);
        kayit.Property(b => b.Not).HasMaxLength(BozukKarekod.NotEnFazlaUzunluk);
        kayit.HasOne<Urun>().WithMany().HasForeignKey(b => b.UrunId).OnDelete(DeleteBehavior.Restrict);
        kayit.HasOne<Kullanici>().WithMany().HasForeignKey(b => b.KullaniciId).OnDelete(DeleteBehavior.Restrict);
        kayit.HasIndex(b => b.UrunId);
        kayit.HasIndex(b => b.KullaniciId);
    }
}
