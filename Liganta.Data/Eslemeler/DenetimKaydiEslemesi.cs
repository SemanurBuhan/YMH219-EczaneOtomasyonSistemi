using Liganta.Core.Denetim;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Liganta.Data.Eslemeler;

internal sealed class DenetimKaydiEslemesi : IEntityTypeConfiguration<DenetimKaydi>
{
    public void Configure(EntityTypeBuilder<DenetimKaydi> kayit)
    {
        kayit.ToTable("denetim_kayitlari", EslemeSabitleri.KimlikSemasi);

        kayit.HasKey(d => d.Id);
        kayit.Property(d => d.Id).ValueGeneratedNever();

        kayit.Property(d => d.Tarih).IsRequired();
        kayit.HasIndex(d => d.Tarih);

        kayit.Property(d => d.KullaniciId);
        kayit.HasIndex(d => d.KullaniciId);

        kayit.Property(d => d.KullaniciAdi)
            .HasMaxLength(DenetimKaydi.KullaniciAdiEnFazlaUzunluk);

        kayit.Property(d => d.Islem)
            .HasConversion<int>()
            .IsRequired();

        kayit.Property(d => d.Aciklama)
            .HasMaxLength(DenetimKaydi.AciklamaEnFazlaUzunluk);

        kayit.Property(d => d.Sira).IsRequired();
        kayit.HasIndex(d => d.Sira).IsUnique();

        kayit.Property(d => d.OncekiOzet)
            .HasMaxLength(DenetimZinciri.OzetUzunlugu)
            .IsRequired();

        kayit.Property(d => d.Ozet)
            .HasMaxLength(DenetimZinciri.OzetUzunlugu)
            .IsRequired();

        kayit.Property(d => d.OzetSurumu).IsRequired();

        kayit.Ignore(d => d.IslemAdi);
    }
}
