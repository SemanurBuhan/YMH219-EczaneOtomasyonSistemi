using Liganta.Core.Kimlik;
using Liganta.Core.Sut;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Liganta.Data.Eslemeler;

internal sealed class SutKuraliEslemesi : IEntityTypeConfiguration<SutKurali>
{
    public void Configure(EntityTypeBuilder<SutKurali> kural)
    {
        kural.ToTable("sut_kurallari", EslemeSabitleri.KuralSemasi, tablo =>
        {
            tablo.HasCheckConstraint("ck_sut_kurallari_gecerlilik_araligi", "gecerlilik_bitis IS NULL OR gecerlilik_bitis >= gecerlilik_baslangic");
        });

        kural.HasKey(k => k.Id);
        kural.Property(k => k.Id).ValueGeneratedNever();
        kural.Property(k => k.Kod).HasField("_kod").HasMaxLength(SutKurali.KodEnFazlaUzunluk).IsRequired();

        kural.Property(k => k.RiskliGrup)
            .HasConversion<string>()
            .HasMaxLength(EslemeSabitleri.EnumUzunlugu);

        kural.Property(k => k.Aciklama).HasField("_aciklama").HasMaxLength(SutKurali.AciklamaEnFazlaUzunluk).IsRequired();

        kural.Property(k => k.Tip)
            .HasConversion<string>()
            .HasMaxLength(EslemeSabitleri.EnumUzunlugu)
            .IsRequired();

        kural.Property(k => k.KapsamTipi)
            .HasConversion<string>()
            .HasMaxLength(EslemeSabitleri.EnumUzunlugu)
            .IsRequired();

        kural.Property(k => k.KapsamDegeri).HasField("_kapsamDegeri").HasMaxLength(SutKurali.KapsamDegeriEnFazlaUzunluk).IsRequired();
        kural.Property(k => k.Kosul).HasField("_kosul").HasColumnType("jsonb").IsRequired();

        kural.Property(k => k.Sonuc)
            .HasConversion<string>()
            .HasMaxLength(EslemeSabitleri.EnumUzunlugu)
            .IsRequired();

        kural.Property(k => k.GecerlilikBaslangic).IsRequired();
        kural.Property(k => k.GecerlilikBitis);
        kural.Property(k => k.Kaynak).HasField("_kaynak").HasMaxLength(SutKurali.KaynakEnFazlaUzunluk).IsRequired();
        kural.Property(k => k.OnayZamani);
        kural.Property(k => k.OnaylayanKullaniciId);

        kural.Ignore(k => k.OnayliMi);

        kural.HasOne<Kullanici>()
            .WithMany()
            .HasForeignKey(k => k.OnaylayanKullaniciId)
            .OnDelete(DeleteBehavior.Restrict);

        kural.HasIndex(k => new { k.Kod, k.GecerlilikBaslangic }).IsUnique();
        kural.HasIndex(k => new { k.KapsamTipi, k.KapsamDegeri });
        kural.HasIndex(k => k.OnaylayanKullaniciId);
    }
}
