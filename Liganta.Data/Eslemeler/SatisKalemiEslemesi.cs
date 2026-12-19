using Liganta.Core.Satislar;
using Liganta.Core.Stok;
using Liganta.Core.Urunler;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Liganta.Data.Eslemeler;

internal sealed class SatisKalemiEslemesi : IEntityTypeConfiguration<SatisKalemi>
{
    public const string KutuTutanKalemIndeksi = "ux_satis_kalemleri_kutuyu_tutan_kalem";

    public void Configure(EntityTypeBuilder<SatisKalemi> kalem)
    {
        kalem.ToTable("satis_kalemleri", EslemeSabitleri.SatisSemasi, tablo =>
        {
            tablo.HasCheckConstraint("ck_satis_kalemleri_miktar_pozitif", "miktar > 0");
            tablo.HasCheckConstraint("ck_satis_kalemleri_birim_fiyat_negatif_degil", "birim_fiyat >= 0");
            tablo.HasCheckConstraint("ck_satis_kalemleri_katilim_payi_negatif_degil", "katilim_payi >= 0");
            tablo.HasCheckConstraint("ck_satis_kalemleri_kdv_orani_aralikta", $"kdv_orani BETWEEN 0 AND {SatisKalemi.KdvOraniEnFazla}");
            tablo.HasCheckConstraint("ck_satis_kalemleri_karekodlu_miktar_bir", "karekod_kutu_id IS NULL OR miktar = 1");
            tablo.HasCheckConstraint("ck_satis_kalemleri_ayrilan_kutu_karekodlu", "NOT kutu_ayrildi OR karekod_kutu_id IS NOT NULL");
        });

        kalem.HasKey(k => k.Id);
        kalem.Property(k => k.Id).ValueGeneratedNever();

        kalem.Property(k => k.SatisId).IsRequired();
        kalem.Property(k => k.UrunId).IsRequired();

        kalem.Property(k => k.UrunAdi)
            .HasMaxLength(SatisKalemi.UrunAdiEnFazlaUzunluk)
            .IsRequired();

        kalem.Property(k => k.KarekodKutuId);
        kalem.Property(k => k.Miktar).IsRequired();

        kalem.Property(k => k.BirimFiyat)
            .HasPrecision(EslemeSabitleri.ParaHassasiyeti, EslemeSabitleri.ParaOndalik)
            .IsRequired();

        kalem.Property(k => k.KdvOrani).IsRequired();

        kalem.Property(k => k.KatilimPayi)
            .HasPrecision(EslemeSabitleri.ParaHassasiyeti, EslemeSabitleri.ParaOndalik)
            .IsRequired();

        kalem.Property(k => k.KutuAyrildi).IsRequired();

        kalem.Ignore(k => k.Tutar);
        kalem.Ignore(k => k.KdvTutari);
        kalem.Ignore(k => k.KarekodluMu);

        kalem.HasOne<Urun>()
            .WithMany()
            .HasForeignKey(k => k.UrunId)
            .OnDelete(DeleteBehavior.Restrict);

        kalem.HasOne<KarekodKutu>()
            .WithMany()
            .HasForeignKey(k => k.KarekodKutuId)
            .OnDelete(DeleteBehavior.Restrict);

        kalem.HasIndex(k => k.SatisId);
        kalem.HasIndex(k => k.UrunId);
        kalem.HasIndex(k => k.KarekodKutuId);
        kalem.HasIndex(k => k.KarekodKutuId, KutuTutanKalemIndeksi)
            .HasDatabaseName(KutuTutanKalemIndeksi)
            .IsUnique()
            .HasFilter("kutu_ayrildi");
    }
}
