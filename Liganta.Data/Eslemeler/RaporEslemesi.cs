using Liganta.Core.Hastalar;
using Liganta.Core.Receteler;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Liganta.Data.Eslemeler;

internal sealed class RaporEslemesi : IEntityTypeConfiguration<Rapor>
{
    public void Configure(EntityTypeBuilder<Rapor> rapor)
    {
        rapor.ToTable("raporlar", EslemeSabitleri.ReceteSemasi, tablo =>
        {
            tablo.HasCheckConstraint("ck_raporlar_tarih_sirasi", "bitis >= baslangic");
        });

        rapor.HasKey(r => r.Id);
        rapor.Property(r => r.Id).ValueGeneratedNever();
        rapor.Property(r => r.HastaId).IsRequired();
        rapor.Property(r => r.RaporNo).HasMaxLength(Rapor.RaporNoEnFazlaUzunluk).IsRequired();
        rapor.Property(r => r.TaniKodu).HasMaxLength(Rapor.TaniKoduEnFazlaUzunluk).IsRequired();
        rapor.Property(r => r.TaniAdi).HasMaxLength(Rapor.TaniAdiEnFazlaUzunluk);
        rapor.Property(r => r.Baslangic).IsRequired();
        rapor.Property(r => r.Bitis).IsRequired();
        rapor.Property(r => r.Doz).HasMaxLength(Rapor.DozEnFazlaUzunluk);

        rapor.HasOne<Hasta>()
            .WithMany()
            .HasForeignKey(r => r.HastaId)
            .OnDelete(DeleteBehavior.Restrict);

        rapor.HasIndex(r => new { r.HastaId, r.RaporNo }).IsUnique();
    }
}
