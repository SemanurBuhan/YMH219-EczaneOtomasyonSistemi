using Liganta.Core.Hastalar;
using Liganta.Core.Kimlik;
using Liganta.Core.Receteler;
using Liganta.Core.Satislar;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Liganta.Data.Eslemeler;

internal sealed class ReceteEslemesi : IEntityTypeConfiguration<Recete>
{
    public void Configure(EntityTypeBuilder<Recete> recete)
    {
        recete.ToTable("receteler", EslemeSabitleri.ReceteSemasi, tablo =>
        {
            tablo.HasCheckConstraint("ck_receteler_recete_katilim_payi_negatif_degil", "recete_katilim_payi >= 0");
            tablo.HasCheckConstraint("ck_receteler_karsilanan_provizyonlu", "durum <> 'Karsilandi' OR provizyon_no IS NOT NULL");
            tablo.HasCheckConstraint("ck_receteler_reddedilen_nedenli", "durum <> 'Reddedildi' OR ret_nedeni IS NOT NULL");
        });

        recete.HasKey(r => r.Id);
        recete.Property(r => r.Id).ValueGeneratedNever();

        recete.Property(r => r.EReceteNo).HasMaxLength(Recete.EReceteNoEnFazlaUzunluk).IsRequired();
        recete.HasIndex(r => r.EReceteNo).IsUnique();

        recete.Property(r => r.HastaId).IsRequired();
        recete.Property(r => r.DoktorAdi).HasMaxLength(Recete.DoktorAdiEnFazlaUzunluk).IsRequired();
        recete.Property(r => r.DoktorBransi).HasMaxLength(Recete.DoktorBransiEnFazlaUzunluk);
        recete.Property(r => r.Tarih).IsRequired();

        recete.Property(r => r.ReceteTuru)
            .HasConversion<string>()
            .HasMaxLength(EslemeSabitleri.EnumUzunlugu)
            .IsRequired();

        recete.Property(r => r.Kurum).HasMaxLength(Recete.KurumEnFazlaUzunluk).IsRequired();

        recete.Property(r => r.KatilimStatusu)
            .HasConversion<string>()
            .HasMaxLength(EslemeSabitleri.EnumUzunlugu)
            .IsRequired();

        recete.Property(r => r.ElleGirildi).IsRequired();

        recete.Property(r => r.Durum)
            .HasConversion<string>()
            .HasMaxLength(EslemeSabitleri.EnumUzunlugu)
            .IsRequired();

        recete.Property(r => r.ProvizyonNo).HasMaxLength(Recete.ProvizyonNoEnFazlaUzunluk);
        recete.Property(r => r.RetNedeni).HasMaxLength(Recete.RetNedeniEnFazlaUzunluk);
        recete.Property(r => r.SatisId);

        recete.Property(r => r.ReceteKatilimPayi)
            .HasPrecision(EslemeSabitleri.ParaHassasiyeti, EslemeSabitleri.ParaOndalik)
            .IsRequired();

        recete.Property(r => r.KayitZamani).IsRequired();
        recete.Property(r => r.KaydedenKullaniciId).IsRequired();
        recete.Property(r => r.SonIslemZamani).IsRequired();

        recete.Ignore(r => r.TumKalemlerEslendiMi);
        recete.Ignore(r => r.IlacToplami);
        recete.Ignore(r => r.ToplamKatilimPayi);
        recete.Ignore(r => r.KurumPayi);
        recete.Ignore(r => r.OdenebilirMi);
        recete.Ignore(r => r.DegistirilebilirMi);

        recete.HasMany(r => r.Kalemler)
            .WithOne()
            .HasForeignKey(k => k.ReceteId)
            .OnDelete(DeleteBehavior.Restrict);
        recete.Navigation(r => r.Kalemler)
            .HasField("_kalemler")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        recete.HasOne<Hasta>()
            .WithMany()
            .HasForeignKey(r => r.HastaId)
            .OnDelete(DeleteBehavior.Restrict);

        recete.HasOne<Satis>()
            .WithMany()
            .HasForeignKey(r => r.SatisId)
            .OnDelete(DeleteBehavior.Restrict);

        recete.HasOne<Kullanici>()
            .WithMany()
            .HasForeignKey(r => r.KaydedenKullaniciId)
            .OnDelete(DeleteBehavior.Restrict);

        recete.HasIndex(r => new { r.HastaId, r.Tarih });
        recete.HasIndex(r => r.SatisId);
        recete.HasIndex(r => r.KaydedenKullaniciId);
        recete.HasIndex(r => r.Durum);
    }
}
