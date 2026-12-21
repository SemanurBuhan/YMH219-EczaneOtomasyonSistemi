using Liganta.Core.Receteler;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Liganta.Data.Eslemeler;

internal sealed class ReceteKalemiEslemesi : IEntityTypeConfiguration<ReceteKalemi>
{
    public void Configure(EntityTypeBuilder<ReceteKalemi> kalem)
    {
        kalem.ToTable("recete_kalemleri", EslemeSabitleri.ReceteSemasi, tablo =>
        {
            tablo.HasCheckConstraint("ck_recete_kalemleri_kutu_adedi_aralikta", $"kutu_adedi BETWEEN 1 AND {ReceteKalemi.EnFazlaKutu}");
            tablo.HasCheckConstraint("ck_recete_kalemleri_kullanim_suresi_aralikta", $"kullanim_suresi_gun BETWEEN 1 AND {ReceteKalemi.EnFazlaKullanimGunu}");
            tablo.HasCheckConstraint("ck_recete_kalemleri_katilim_payi_negatif_degil", "katilim_payi >= 0");
        });

        kalem.HasKey(k => k.Id);
        kalem.Property(k => k.Id).ValueGeneratedNever();
        kalem.Property(k => k.ReceteId).IsRequired();
        kalem.Property(k => k.SiraNo).IsRequired();
        kalem.Property(k => k.IlacAdi).HasMaxLength(ReceteKalemi.IlacAdiEnFazlaUzunluk).IsRequired();
        kalem.Property(k => k.EtkenMadde).HasMaxLength(ReceteKalemi.EtkenMaddeEnFazlaUzunluk).IsRequired();
        kalem.Property(k => k.AtcKodu).HasMaxLength(ReceteKalemi.AtcKoduEnFazlaUzunluk);
        kalem.Property(k => k.Doz).HasMaxLength(ReceteKalemi.DozEnFazlaUzunluk).IsRequired();
        kalem.Property(k => k.KutuAdedi).IsRequired();
        kalem.Property(k => k.KullanimSuresiGun).IsRequired();
        kalem.Property(k => k.RaporId);

        kalem.Property(k => k.KatilimPayi)
            .HasPrecision(EslemeSabitleri.ParaHassasiyeti, EslemeSabitleri.ParaOndalik)
            .IsRequired();

        kalem.Ignore(k => k.EslenenAdet);
        kalem.Ignore(k => k.TamamlandiMi);
        kalem.Ignore(k => k.RaporluMu);
        kalem.Ignore(k => k.IlacTutari);

        kalem.HasMany(k => k.Kutular)
            .WithOne()
            .HasForeignKey(e => e.ReceteKalemiId)
            .OnDelete(DeleteBehavior.Restrict);
        kalem.Navigation(k => k.Kutular)
            .HasField("_kutular")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        kalem.HasOne<Rapor>()
            .WithMany()
            .HasForeignKey(k => k.RaporId)
            .OnDelete(DeleteBehavior.Restrict);

        kalem.HasIndex(k => new { k.ReceteId, k.SiraNo }).IsUnique();
        kalem.HasIndex(k => k.RaporId);
    }
}
