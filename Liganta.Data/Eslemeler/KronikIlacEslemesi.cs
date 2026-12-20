using Liganta.Core.Hastalar;
using Liganta.Core.Urunler;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Liganta.Data.Eslemeler;

internal sealed class KronikIlacEslemesi : IEntityTypeConfiguration<KronikIlac>
{
    public void Configure(EntityTypeBuilder<KronikIlac> ilac)
    {
        ilac.ToTable("kronik_ilaclar", EslemeSabitleri.CariSemasi, tablo =>
        {
            tablo.HasCheckConstraint("ck_kronik_ilaclar_kullanim_suresi", $"kullanim_suresi_gun BETWEEN 1 AND {KronikIlac.EnUzunKullanimGunu}");
        });

        ilac.HasKey(i => i.Id);
        ilac.Property(i => i.Id).ValueGeneratedNever();
        ilac.Property(i => i.HastaId).IsRequired();
        ilac.Property(i => i.UrunId);

        ilac.Property(i => i.IlacAdi)
            .HasField("_ilacAdi")
            .HasMaxLength(KronikIlac.IlacAdiEnFazlaUzunluk)
            .IsRequired();

        ilac.Property(i => i.SonAlimTarihi).IsRequired();

        ilac.Property(i => i.KullanimSuresiGun)
            .HasField("_kullanimSuresiGun")
            .IsRequired();

        ilac.Property(i => i.RaporBitisTarihi);
        ilac.Property(i => i.Aktif).IsRequired();

        ilac.Ignore(i => i.TahminiBitis);

        ilac.HasOne<Hasta>()
            .WithMany()
            .HasForeignKey(i => i.HastaId)
            .OnDelete(DeleteBehavior.Restrict);

        ilac.HasOne<Urun>()
            .WithMany()
            .HasForeignKey(i => i.UrunId)
            .OnDelete(DeleteBehavior.Restrict);

        ilac.HasIndex(i => i.HastaId);
        ilac.HasIndex(i => i.UrunId);
        ilac.HasIndex(i => i.SonAlimTarihi)
            .HasDatabaseName("ix_kronik_ilaclar_aktif_son_alim")
            .HasFilter("aktif");
    }
}
