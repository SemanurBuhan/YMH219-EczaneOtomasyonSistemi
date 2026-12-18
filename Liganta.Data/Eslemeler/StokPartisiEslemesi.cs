using Liganta.Core.Stok;
using Liganta.Core.Urunler;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Liganta.Data.Eslemeler;

internal sealed class StokPartisiEslemesi : IEntityTypeConfiguration<StokPartisi>
{
    public void Configure(EntityTypeBuilder<StokPartisi> parti)
    {
        parti.ToTable("partiler", EslemeSabitleri.StokSemasi, tablo =>
        {
            tablo.HasCheckConstraint("ck_partiler_miktar_negatif_degil", "miktar >= 0");
            tablo.HasCheckConstraint("ck_partiler_alis_fiyati_negatif_degil", "alis_fiyati >= 0");
        });

        parti.HasKey(p => p.Id);
        parti.Property(p => p.Id).ValueGeneratedNever();

        parti.Property(p => p.UrunId).IsRequired();

        parti.Property(p => p.PartiNo)
            .HasMaxLength(StokPartisi.PartiNoEnFazlaUzunluk)
            .IsRequired();

        parti.Property(p => p.SonKullanmaTarihi).IsRequired();
        parti.Property(p => p.Miktar).IsRequired();

        parti.Property(p => p.AlisFiyati)
            .HasPrecision(EslemeSabitleri.ParaHassasiyeti, EslemeSabitleri.ParaOndalik);

        parti.Property(p => p.GirisTarihi).IsRequired();

        parti.Ignore(p => p.TukendiMi);

        parti.HasOne<Urun>()
            .WithMany()
            .HasForeignKey(p => p.UrunId)
            .OnDelete(DeleteBehavior.Restrict);

        parti.HasIndex(p => new { p.UrunId, p.PartiNo, p.SonKullanmaTarihi }).IsUnique();
        parti.HasIndex(p => p.SonKullanmaTarihi);
    }
}
