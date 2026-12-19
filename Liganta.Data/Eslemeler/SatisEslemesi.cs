using Liganta.Core.Hastalar;
using Liganta.Core.Kimlik;
using Liganta.Core.Satislar;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Liganta.Data.Eslemeler;

internal sealed class SatisEslemesi : IEntityTypeConfiguration<Satis>
{
    public const string AcikDurumKosulu = "durum = 'Acik'";

    public void Configure(EntityTypeBuilder<Satis> satis)
    {
        satis.ToTable("satislar", EslemeSabitleri.SatisSemasi, tablo =>
        {
            tablo.HasCheckConstraint("ck_satislar_toplam_negatif_degil", "toplam >= 0");
            tablo.HasCheckConstraint("ck_satislar_kapanis_durumu", "(durum = 'Acik') = (kapanis_tarihi IS NULL)");
        });

        satis.HasKey(s => s.Id);
        satis.Property(s => s.Id).ValueGeneratedNever();

        satis.Property(s => s.SatisNo)
            .HasMaxLength(Satis.SatisNoEnFazlaUzunluk)
            .IsRequired();
        satis.HasIndex(s => s.SatisNo).IsUnique();

        satis.Property(s => s.Tarih).IsRequired();
        satis.Property(s => s.KullaniciId).IsRequired();
        satis.Property(s => s.HastaId);
        satis.Property(s => s.ReceteId);

        satis.Property(s => s.Toplam)
            .HasPrecision(EslemeSabitleri.ParaHassasiyeti, EslemeSabitleri.ParaOndalik)
            .IsRequired();

        satis.Property(s => s.CevrimdisiOlusturuldu).IsRequired();

        satis.Property(s => s.Durum)
            .HasConversion<string>()
            .HasMaxLength(EslemeSabitleri.EnumUzunlugu)
            .IsRequired();

        satis.Property(s => s.KapanisTarihi);
        satis.Property(s => s.SonIslemZamani).IsRequired();

        satis.Ignore(s => s.OdenenTutar);
        satis.Ignore(s => s.KalanTutar);
        satis.Ignore(s => s.KdvToplami);
        satis.Ignore(s => s.AcikMi);
        satis.Ignore(s => s.TamamenOdendiMi);
        satis.Ignore(s => s.YarimKaldiMi);
        satis.Ignore(s => s.AyrilmisKutusuVarMi);
        satis.Ignore(s => s.KutulariBirakildiMi);
        satis.Ignore(s => s.KartlaOdenenTutar);
        satis.Ignore(s => s.KutuSatiriCikarilabilirMi);

        satis.HasMany(s => s.Kalemler)
            .WithOne()
            .HasForeignKey(k => k.SatisId)
            .OnDelete(DeleteBehavior.Restrict);
        satis.Navigation(s => s.Kalemler)
            .HasField("_kalemler")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        satis.HasMany(s => s.Odemeler)
            .WithOne()
            .HasForeignKey(o => o.SatisId)
            .OnDelete(DeleteBehavior.Restrict);
        satis.Navigation(s => s.Odemeler)
            .HasField("_odemeler")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        satis.HasOne<Kullanici>()
            .WithMany()
            .HasForeignKey(s => s.KullaniciId)
            .OnDelete(DeleteBehavior.Restrict);

        satis.HasOne<Hasta>()
            .WithMany()
            .HasForeignKey(s => s.HastaId)
            .OnDelete(DeleteBehavior.Restrict);

        satis.HasIndex(s => s.Tarih);
        satis.HasIndex(s => new { s.KullaniciId, s.Tarih });
        satis.HasIndex(s => new { s.KullaniciId, s.SonIslemZamani })
            .HasDatabaseName("ix_satislar_acik_kullanici_id_son_islem_zamani")
            .HasFilter(AcikDurumKosulu);
        satis.HasIndex(s => s.HastaId);
        satis.HasIndex(s => s.ReceteId);
    }
}
