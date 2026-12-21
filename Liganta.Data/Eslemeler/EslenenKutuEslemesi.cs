using Liganta.Core.Receteler;
using Liganta.Core.Stok;
using Liganta.Core.Urunler;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Liganta.Data.Eslemeler;

internal sealed class EslenenKutuEslemesi : IEntityTypeConfiguration<EslenenKutu>
{
    public void Configure(EntityTypeBuilder<EslenenKutu> kutu)
    {
        kutu.ToTable("eslenen_kutular", EslemeSabitleri.ReceteSemasi, tablo =>
        {
            tablo.HasCheckConstraint("ck_eslenen_kutular_birim_fiyat_negatif_degil", "birim_fiyat >= 0");
        });

        kutu.HasKey(k => k.Id);
        kutu.Property(k => k.Id).ValueGeneratedNever();
        kutu.Property(k => k.ReceteKalemiId).IsRequired();
        kutu.Property(k => k.UrunId).IsRequired();
        kutu.Property(k => k.KarekodKutuId).IsRequired();
        kutu.Property(k => k.UrunAdi).HasMaxLength(Urun.AdEnFazlaUzunluk).IsRequired();
        kutu.Property(k => k.HamKarekod).HasMaxLength(EslenenKutu.HamKarekodEnFazlaUzunluk).IsRequired();

        kutu.Property(k => k.BirimFiyat)
            .HasPrecision(EslemeSabitleri.ParaHassasiyeti, EslemeSabitleri.ParaOndalik)
            .IsRequired();

        kutu.Property(k => k.EslemeZamani).IsRequired();

        kutu.HasOne<Urun>()
            .WithMany()
            .HasForeignKey(k => k.UrunId)
            .OnDelete(DeleteBehavior.Restrict);

        kutu.HasOne<KarekodKutu>()
            .WithMany()
            .HasForeignKey(k => k.KarekodKutuId)
            .OnDelete(DeleteBehavior.Restrict);

        kutu.HasIndex(k => k.ReceteKalemiId);
        kutu.HasIndex(k => k.UrunId);
        kutu.HasIndex(k => k.KarekodKutuId);
    }
}
